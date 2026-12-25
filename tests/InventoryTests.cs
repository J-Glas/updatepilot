using System;
using System.Collections.Generic;
using System.IO;

namespace Pilot
{
    internal static class InventoryTests
    {
        internal static void Run()
        {
            const string source = @"{""TrustLevel"":[""Trusted""],""Name"":""winget"",""Arg"":""https://cdn.winget.microsoft.com/cache"",
                ""Identifier"":""Microsoft.Winget.Source_8wekyb3d8bbwe"",""Type"":""Microsoft.PreIndexed.Package""}";
            if (!Inventory.IsDefaultSource(source) || Inventory.IsDefaultSource(source.Replace("https:", "http:")))
                throw new Exception("Source validation failed.");
            if (Inventory.UpdateArguments.IndexOf("--output-locale en-US", StringComparison.Ordinal)<0)
                throw new Exception("WinGet output locale is not pinned.");

            const string fixture = @"(1/1) Beispiel Anwendung [Example.Tool]
Version: 1.0
Product Code: Example
Installed Scope: Machine
Available Upgrades:
  winget [2.0]
";
            var user = new Item { Name = "Beispiel Anwendung", Id = "User/Registry64/Example",
                Version = "1.0", Scope = "User", Source = "Registry" };
            var items = new List<Item> { user };
            Inventory.ParseDetails(fixture, items);
            if (items.Count != 2 || user.Available != "" || items[1].Available != "2.0")
                throw new Exception("A scope mismatch must prevent a merge.");

            items.Clear();
            items.Add(user);
            Inventory.ParseDetails(fixture.Replace("Machine", "User"), items);
            if (items.Count != 1 || user.Available != "2.0" || user.PackageId != "Example.Tool")
                throw new Exception("Product match failed.");

            const string teams = @"(1/1) Microsoft Teams [MICROSOFT.TEAMS]
Version: 1.0
Package Family Name: MSTEAMS_8WEKYB3D8BBWE
Installed Scope: user
Available Upgrades:
  winget [2.0]
";
            var msix=new Item{Id="MSTeams_8wekyb3d8bbwe",Kind="MSIX",Source="Store",Scope="User",Version="1.0"};
            items.Clear();
            items.Add(msix);
            Inventory.ParseDetails(teams,items);
            if(items.Count!=1 || !msix.WinGetCandidate || msix.Available!="2.0" ||
                !UpdateGuide.Steps(msix,false).Contains("After all calls end"))
                throw new Exception("Teams package identity must be case-insensitive.");

            foreach (string invalid in new[] { "Name Id Version", fixture.Replace("1/1", "1/2"),
                fixture.Replace("Example.Tool", "Example…"), fixture.Replace("winget", "other") })
            {
                try { Inventory.ParseDetails(invalid, new List<Item>()); }
                catch (InvalidDataException) { continue; }
                throw new Exception("Unsupported metadata was accepted.");
            }
            const string localizedFields = @"(1/1) Beispiel Anwendung [Example.Tool]
Version: 1.0
Produktcode: Example
Installationsbereich: User
Verfügbare Upgrades:
  winget [2.0]
";
            bool localizedRejected=false;
            try { Inventory.ParseDetails(localizedFields, new List<Item>()); }
            catch (InvalidDataException) { localizedRejected=true; }
            if(!localizedRejected)throw new Exception("Unexpectedly localized field labels were accepted.");
            var local = new Item { Source = "Registry", Id = "User/Registry64/Example", Scope = "user", Version = "1.0" };
            string first = fixture.Replace("Machine", "User").Replace("\r\n", "\n");
            foreach (string malformed in new[] {
                first.Replace("Version:", "Version: 0\nVersion:"),
                first.Replace("Product Code:", "Product Code: Other\nProduct Code:"),
                first + "  other [3.0]\n",
                first.Replace("1/1", "1/2") + first.Replace("1/1", "2/2").Replace("winget", "other"),
                first.Replace("1/1", "1/2") + first.Replace("1/1", "2/2") })
            {
                var registrations = new List<Item> { local };
                try { Inventory.ParseDetails(malformed, registrations); throw new Exception("Ambiguous scan accepted"); }
                catch (InvalidDataException) { }
                if (local.WinGetCandidate || local.HasUpdate || registrations.Count != 1)
                    throw new Exception("Partial scan escaped");
            }
            var system = new Item { Source = "Registry", Id = "Machine/Registry64/Example", Scope = "Machine", Version = "1.0" };
            Inventory.ParseDetails(first, new List<Item> { local, system });
            if (!local.WinGetCandidate || system.WinGetCandidate)
                throw new Exception("D scope isolation");
            var commaRows = new List<Item>();
            Inventory.ParseDetails(fixture.Replace("Example.Tool", "IDMComputerSolutions,Inc.UltraEdit"), commaRows);
            if (commaRows.Count != 1 || commaRows[0].PackageId != "IDMComputerSolutions,Inc.UltraEdit")
                throw new Exception("Valid comma WinGet ID rejected");
            var withExplicit = new List<Item>();
            Inventory.ParseDetails(fixture + "\nThe following packages have an upgrade available, but require explicit targeting for upgrade:\n  Explicit App [Explicit.App]\n  winget [9.0]\n", withExplicit);
            if (withExplicit.Count != 1 || withExplicit[0].PackageId != "Example.Tool")
                throw new Exception("Explicit-only footer broke ordinary upgrades");
            string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var managers = new List<Item>();
                Providers.Detect(managers, folder, "shim.cmd", "Test", "User");
                if (managers.Count != 0) throw new Exception("Missing manager");
                File.WriteAllText(Path.Combine(folder, "shim.cmd"), "");
                Providers.Detect(managers, folder, "shim.cmd", "Test", "User");
                if (managers.Count != 1 || managers[0].WinGetCandidate || managers[0].HasUpdate ||
                    !Providers.Label(managers[0], false).Contains("Externally managed") ||
                    !Providers.Label(managers[0], true).Contains("Extern verwaltet"))
                    throw new Exception("Manager trust");
            }
            finally { Directory.Delete(folder, true); }
            try { Inventory.Portable(@"\\invalid\share"); }
            catch (InvalidDataException) { return; }
            throw new Exception("Network folder accepted.");
        }
    }
}
