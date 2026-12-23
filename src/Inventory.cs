using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Pilot
{
    internal static class Inventory
    {
        const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        const string AppInstaller = "Microsoft.DesktopAppInstaller_8wekyb3d8bbwe";

        public static List<Item> Scan(bool online, Action<string> warning)
        {
            return Scan(online,warning,out _);
        }

        internal static List<Item> Scan(bool online, Action<string> warning, out string cli, Action<ScanStep> report=null)
        {
            var items = new List<Item>();
            var failures = new HashSet<string>();
            foreach (RegistryHive hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try { ReadRegistry(items, hive, view, failures); }
                catch (Exception) { failures.Add("Registry"); }
            }
            report?.Invoke(ScanStep.Packages);
            try { Providers.DiscoverManagers(items); }
            catch(Exception){failures.Add("Managers");}
            cli = null;
            try { ReadPackages(items, failures, ref cli); }
            catch (Exception) { failures.Add("MSIX"); }
            if (online)
            {
                report?.Invoke(ScanStep.WinGet);
                try { ParseDetails(QueryUpdates(cli), items); }
                catch (Exception) { failures.Add("WinGet"); }
            }
            foreach (string provider in failures) warning(provider);
            return items.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static string Read(RegistryKey key, string name) =>
            Convert.ToString(key.GetValue(name, "", RegistryValueOptions.DoNotExpandEnvironmentNames)).Trim();

        [DllImport("msi.dll", CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern uint MsiGetProductInfoEx(string product, string sid, int context,
            string property, StringBuilder value, ref uint length);

        static string MsiLocation(string product, bool machine)
        {
            if (!Guid.TryParseExact(product, "B", out _)) return "";
            var buffer = new StringBuilder(2048);
            // Machine, or current user unmanaged and managed contexts.
            foreach (int context in machine ? new[] { 4 } : new[] { 2, 1 })
            {
                uint length = (uint)buffer.Capacity;
                if (MsiGetProductInfoEx(product, null, context, "InstallLocation", buffer, ref length) == 0)
                    return buffer.ToString();
            }
            return "";
        }

        static void ReadRegistry(List<Item> items, RegistryHive hive, RegistryView view, HashSet<string> failures)
        {
            bool machine = hive == RegistryHive.LocalMachine;
            string scope = machine ? "Machine" : "User";
            using (var root = RegistryKey.OpenBaseKey(hive, view))
            using (var entries = root.OpenSubKey(Uninstall))
            {
                if (entries == null) return;
                foreach (string key in entries.GetSubKeyNames())
                {
                    try
                    {
                        using (var entry = entries.OpenSubKey(key))
                        {
                            if (entry == null || Read(entry, "SystemComponent") == "1") continue;
                            string name = Read(entry, "DisplayName");
                            if (name.Length == 0) continue;
                            var row = new Item {
                                Id = scope + "/" + view + "/" + key, Scope = scope, Name = name,
                                Publisher = Read(entry, "Publisher"), Version = Read(entry, "DisplayVersion"),
                                Path = Read(entry, "InstallLocation").Trim('"'), Source = "Registry",
                                Kind = Read(entry, "WindowsInstaller") == "1" ? "MSI" : "Unknown"
                            };
                            if(row.Kind=="Unknown" && ReviewedPackages.Same(key,ReviewedPackages.LocalKey) &&
                                Version.TryParse(Read(entry,"Inno Setup: Setup Version"),out _))row.Kind="inno";
                            if(row.Kind=="Unknown" && ReviewedPackages.Same(key,ReviewedPackages.CodeKey) &&
                                Read(entry,"WinGetInstallerType")=="portable" &&
                                ReviewedPackages.Same(Read(entry,"WinGetPackageIdentifier"),ReviewedPackages.Code) &&
                                ReviewedPackages.Same(Read(entry,"WinGetSourceIdentifier"),ReviewedPackages.Source))row.Kind="portable";
                            // HKCU shares this key across views. Keep distinct versions and locations.
                            if (!machine && view == RegistryView.Registry32 && items.Any(i =>
                                ReviewedPackages.Same(i.Id,"User/Registry64/" + key) && i.Version == row.Version &&
                                i.Name == name && i.Publisher == row.Publisher && i.Kind == row.Kind &&
                                (i.Path == row.Path || row.Path == ""))) continue;
                            if (row.Kind == "MSI" && row.Path == "") row.Path = MsiLocation(key, machine);
                            var icon = Regex.Replace(Read(entry, "DisplayIcon"), @",\s*-?\d+$", "").Trim('"');
                            if (Regex.IsMatch(icon, @"^[A-Za-z]:\\[^""<>|?*]+\.exe$", RegexOptions.IgnoreCase))
                                row.Process = Path.GetFileNameWithoutExtension(icon);
                            items.Add(row);
                        }
                    }
                    catch (Exception) { failures.Add("Registry"); }
                }
            }
        }

        static void ReadPackages(List<Item> items, HashSet<string> failures, ref string cli)
        {
            var type = Type.GetType("Windows.Management.Deployment.PackageManager, Windows.Management.Deployment, ContentType=WindowsRuntime", true);
            dynamic manager = Activator.CreateInstance(type);
            foreach (dynamic package in manager.FindPackagesForUser(""))
            {
                try
                {
                    if (package.IsFramework || package.IsResourcePackage || package.IsBundle) continue;
                    dynamic id = package.Id;
                    dynamic version = id.Version;
                    bool store = package.SignatureKind.ToString() == "Store";
                    string folder = package.InstalledLocation.Path;
                    if (id.FamilyName == AppInstaller && store && !package.IsDevelopmentMode)
                        cli = Path.Combine(folder, "winget.exe");
                    items.Add(new Item {
                        Id = id.FamilyName, Name = id.Name, Publisher = id.Publisher,
                        Version = $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}",
                        Path = folder, Source = store ? "Store" : "MSIX", Scope = "User", Kind = "MSIX"
                    });
                }
                catch (Exception) { failures.Add("MSIX"); }
            }
        }

        public static List<Item> Portable(string approvedFolder)
        {
            if (string.IsNullOrEmpty(approvedFolder) || !Regex.IsMatch(approvedFolder, @"^[A-Za-z]:\\"))
                throw new InvalidDataException();
            var folder = new DirectoryInfo(approvedFolder);
            if (new DriveInfo(folder.Root.FullName).DriveType != DriveType.Fixed)
                throw new InvalidDataException();
            for (var current = folder; current != null; current = current.Parent)
                if ((current.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException();

            var result = new List<Item>();
            foreach (var file in folder.EnumerateFiles("*.exe", SearchOption.TopDirectoryOnly))
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    !file.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                var info = FileVersionInfo.GetVersionInfo(file.FullName);
                result.Add(new Item {
                    Id = file.FullName, Source = "Portable", Kind = "Portable", Scope = "Unknown",
                    Name = file.Name, Process = Path.GetFileNameWithoutExtension(file.Name),
                    Publisher = info.CompanyName ?? "", Version = info.FileVersion ?? "", Path = folder.FullName
                });
            }
            return result;
        }

        internal static bool IsDefaultSource(string json)
        {
            var source = new JavaScriptSerializer { MaxJsonLength = 8192, RecursionLimit = 3 }
                .Deserialize<Dictionary<string, object>>(json);
            return source != null && source.TryGetValue("Name", out var name) && (name as string) == "winget"
                && source.TryGetValue("Arg", out var url) && (url as string) == "https://cdn.winget.microsoft.com/cache"
                && source.TryGetValue("Identifier", out var id) && (id as string) == "Microsoft.Winget.Source_8wekyb3d8bbwe"
                && source.TryGetValue("Type", out var type) && (type as string) == "Microsoft.PreIndexed.Package";
        }

        static string QueryUpdates(string cli)
        {
            if (string.IsNullOrEmpty(cli)) throw new FileNotFoundException();
            if (!TrustedWinGet(cli))
                throw new InvalidDataException();
            return ReadUpdates(cli);
        }

        internal static string ReadUpdates(string cli) =>
            ReadCli(cli, "list --upgrade-available --source winget --disable-interactivity --output-locale en-US --details");

        internal static bool TrustedWinGet(string cli) =>
            !string.IsNullOrEmpty(cli) && IsDefaultSource(ReadCli(cli, "source export --name winget --disable-interactivity"));

        internal static string ReadCli(string cli, string arguments)
        {
            var start = new ProcessStartInfo(cli, arguments) {
                WorkingDirectory = Path.GetDirectoryName(cli), UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
            };
            using (var child = Process.Start(start))
            {
                var output = child.StandardOutput.ReadToEndAsync();
                var errors = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit(60000) || !output.Wait(2000) || !errors.Wait(2000))
                    throw new TimeoutException();
                if (child.ExitCode == unchecked((int)0x8A150014)) return "";
                if (child.ExitCode != 0 || output.Result.Length == 0) throw new InvalidDataException();
                return output.Result;
            }
        }

        // The CLI has no JSON option for list. Read complete records, never console columns.
        // These are review hints. They cannot establish installer identity or authorize execution.
        internal static void ParseDetails(string text, List<Item> items)
        {
            if (text == "") return;
            if(text.Length>4194304 || text.Any(c=>char.IsControl(c) && c!='\r' && c!='\n' && c!='\t'))
                throw new InvalidDataException();
            var pending=new List<Action>();
            var claimed=new HashSet<Item>();
            var records = Regex.Matches(text.Replace("\r\n","\n").Replace('\r','\n'),
                @"(?m)^\((\d+)/(\d+)\) (.+) \[([^\]\n]+)\]\n([\s\S]*?)(?=^\(\d+/\d+\) |\z)");
            if (records.Count == 0) throw new InvalidDataException();
            int index = 0;
            foreach (Match record in records)
            {
                var g = record.Groups;
                if (g[1].Value != (++index).ToString() || g[2].Value != records.Count.ToString())
                    throw new InvalidDataException();
                string body = g[5].Value;
                string Field(string label)
                {
                    var fields=Regex.Matches(body,"(?m)^"+label+":(.*)$");
                    if(fields.Count>1)throw new InvalidDataException();
                    return fields.Count==0?"":fields[0].Groups[1].Value.Trim();
                }
                if(!ManualProfile.SafeToken(g[4].Value) || Regex.Matches(body,@"(?m)^Available Upgrades:").Count!=1 ||
                    Regex.Matches(body,@"(?m)^[ \t]+\S+ \[[^\n]*\]$").Count!=1)throw new InvalidDataException();
                string available = Regex.Match(body, @"(?m)^Available Upgrades:\s+winget \[([^\]\n]+)\]$").Groups[1].Value;
                string version = Field("Version");
                if (available == "" || version == "" || record.Value.Contains("…")) throw new InvalidDataException();
                string scope = Field("Installed Scope");
                string code = Field("Product Code");
                string family = Field("Package Family Name");
                if((code!="" && family!="") || code.Contains("/") || code.Contains("\\"))throw new InvalidDataException();
                var matches = items.Where(i => i.Version == version && (
                    (family != "" && i.Kind == "MSIX" && string.Equals(i.Id,family,StringComparison.OrdinalIgnoreCase) &&
                        (scope=="" || string.Equals(i.Scope,scope,StringComparison.OrdinalIgnoreCase))) ||
                    (code != "" && i.Source == "Registry" && string.Equals(i.Scope,scope,StringComparison.OrdinalIgnoreCase) &&
                        i.Id.EndsWith("/" + code, StringComparison.OrdinalIgnoreCase)))).ToList();
                if (matches.Count == 1 && matches[0].Available == "")
                {
                    var row=matches[0];
                    if(!claimed.Add(row))throw new InvalidDataException();
                    pending.Add(()=>{
                        row.Available=available;
                        row.PackageId=g[4].Value;
                        row.WinGetCandidate=true;
                    });
                    continue;
                }
                string kind = Field("Installer Category").ToUpperInvariant();
                var advisory=new Item {
                    Id = g[4].Value, PackageId = g[4].Value, Name = g[3].Value, Version = version, Available = available,
                    WinGetCandidate = true,
                    Source = "WinGet", Scope = scope == "" ? "Unknown" : scope,
                    Kind = kind == "" ? "Unknown" : kind, Publisher = Field("Publisher"), Path = Field("Installed Location")
                };
                pending.Add(()=>items.Add(advisory));
            }
            foreach(var apply in pending)apply();
        }
    }
}
