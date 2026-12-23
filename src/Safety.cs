using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Pilot
{
    [Flags]
    internal enum RebootSignal { None=0, Cbs=1, WindowsUpdate=2 }

    // This snapshot has no authority to approve an installation.
    internal static class Safety
    {
        internal sealed class Activity
        {
            public string Name = "", Path = "";
            public uint Id, Parent;
        }

        internal sealed class Snapshot
        {
            public readonly List<Activity> Processes = new List<Activity>();
            public readonly HashSet<uint> Services = new HashSet<uint>();
            public bool Partial;
            public RebootSignal RebootSignals;
            public bool Reboot => RebootSignals!=RebootSignal.None;

            internal void AddProcess(Activity process)
            {
                Processes.Add(process);
                if(process.Name.Length==0 && process.Path.Length==0)Partial=true;
            }
        }

        private static void Read(string query, Action<ManagementObject> visit)
        {
            using (var search = new ManagementObjectSearcher(query))
            {
                search.Options.Timeout = TimeSpan.FromSeconds(5);
                using (var results = search.Get())
                    foreach (ManagementObject row in results)
                        using (row) visit(row);
            }
        }

        private static bool Pending(string path)
        {
            using (var key = Registry.LocalMachine.OpenSubKey(path))
                return key != null;
        }

        static bool InspectionFailed(Exception e) => e is ManagementException || e is COMException ||
            e is UnauthorizedAccessException || e is System.Security.SecurityException ||
            e is InvalidOperationException || e is TimeoutException;

        internal static void ReadRebootSignals(Snapshot state,Func<string,bool> keyExists)
        {
            state.RebootSignals=RebootSignal.None;
            void ReadKey(RebootSignal signal,string path)
            {
                try
                {
                    if(keyExists(path))state.RebootSignals|=signal;
                }
                catch(Exception e) when(InspectionFailed(e)){state.Partial=true;}
            }
            ReadKey(RebootSignal.Cbs,@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
            ReadKey(RebootSignal.WindowsUpdate,@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
        }

        public static void Apply(List<Item> items)
        {
            Evaluate(items, Capture());
        }

        internal static Snapshot Capture()
        {
            var state = new Snapshot();
            try
            {
                Read("SELECT ProcessId,ParentProcessId,Name,ExecutablePath FROM Win32_Process", row =>
                {
                    var process = new Activity
                    {
                        Id = (uint)row["ProcessId"],
                        Parent = (uint)row["ParentProcessId"],
                        Name = (string)row["Name"] ?? "",
                        Path = (string)row["ExecutablePath"] ?? ""
                    };
                    state.AddProcess(process);
                });
                Read("SELECT ProcessId FROM Win32_Service WHERE State = 'Running'",
                    row => state.Services.Add((uint)row["ProcessId"]));
                ReadRebootSignals(state,Pending);
            }
            catch (Exception e) when (InspectionFailed(e))
            {
                state.Partial = true;
            }
            return state;
        }

        private static bool Is(Item item, string label, string package)
        {
            return item.PackageId.Equals(package, StringComparison.OrdinalIgnoreCase)
                || item.Id.Equals(package, StringComparison.OrdinalIgnoreCase)
                || item.Id.StartsWith(package + "_", StringComparison.OrdinalIgnoreCase)
                || item.Name.Equals(label, StringComparison.OrdinalIgnoreCase)
                || item.Name.StartsWith(label + " ", StringComparison.OrdinalIgnoreCase);
        }

        private static bool Shell(Item item) =>
            Is(item, "PowerShell", "Microsoft.PowerShell") || Is(item, "Microsoft PowerShell", "Microsoft.PowerShell");

        // Name matches only add restrictions. They never establish package identity.
        private static IEnumerable<string> Aliases(Item item)
        {
            if (Shell(item)) yield return "pwsh";
            if (Is(item, "WordCraft", "ArtCraft.WordCraft")) yield return "WordCraft";
            if (Is(item, "Ollama", "Ollama.Ollama"))
            {
                yield return "ollama";
                yield return "ollama app";
            }
            if (Is(item, "Kopia", "Kopia.KopiaUI") || Is(item, "KopiaUI", "Kopia.KopiaUI"))
            {
                yield return "KopiaUI";
                yield return "kopia";
            }
            if (Is(item, "Windows Terminal", "Microsoft.WindowsTerminal")) yield return "WindowsTerminal";
            if (Is(item, "Microsoft Visual Studio Code", "Microsoft.VisualStudioCode")) yield return "Code";
            if (ReviewedPackages.Same(item.PackageId,ReviewedPackages.Local)) yield return "localsend_app";
            if (Is(item, "Google Chrome", "Google.Chrome")) yield return "chrome";
            if (Is(item, "Microsoft Teams", "Microsoft.Teams")) yield return "ms-teams";
            if (Is(item, "OpenCode", "Anomaly.OpenCode.Desktop"))
            {
                yield return "opencode";
                yield return "opencode-desktop";
            }
            if (Is(item, "Mozilla Firefox", "Mozilla.Firefox")) yield return "firefox";
            if (Is(item, "Microsoft Edge", "Microsoft.Edge")) yield return "msedge";
            if (Is(item, "Microsoft OneDrive", "Microsoft.OneDrive")) yield return "OneDrive";
            if (Is(item, "Oracle VirtualBox", "Oracle.VirtualBox")) yield return "VirtualBoxVM";
            if (Is(item, "Node.js", "OpenJS.NodeJS")) yield return "node";
            if (Is(item, "GitHub CLI", "GitHub.cli")) yield return "gh";
            if (Is(item, "Git", "Git.Git")) yield return "git";
            if (Is(item, "Codex", "OpenAI.Codex")) yield return "codex";
            if (Is(item, "ChatGPT", "OpenAI.ChatGPT")) yield return "ChatGPT";
            if (!string.IsNullOrWhiteSpace(item.Process)) yield return item.Process;
            if (!string.IsNullOrWhiteSpace(item.Name)) yield return item.Name;
        }

        private static void Mark(Item item, string status, string en, string de)
        {
            item.Status = status;
            item.Reason = en;
            item.ReasonDe = de;
        }

        static List<Activity> Running(Item item, Snapshot state, IEnumerable<string> profileNames)
        {
            var names = new HashSet<string>(Aliases(item).Concat(profileNames).Select(n => n + ".exe"), StringComparer.OrdinalIgnoreCase);
            string folder = item.Path.Trim().TrimEnd('\\') + "\\";
            return state.Processes.Where(p => names.Contains(p.Name) ||
                (folder.Length > 3 && p.Path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        internal static bool IsRunning(Item item, Snapshot state, IEnumerable<string> profileNames) =>
            Running(item,state,profileNames).Count>0;

        internal static bool NeedsMaintenance(Item item) => Is(item, "Ollama", "Ollama.Ollama");

        static bool MixedShell(IEnumerable<Item> items) => items.Any(i => Shell(i) && ReviewedPackages.Same(i.Kind,"MSIX"))
                && items.Any(i => Shell(i) && ReviewedPackages.Same(i.Scope,"Machine") && !ReviewedPackages.Same(i.Kind,"MSIX"));

        static bool MachineWordCraft(Item item) => Is(item, "WordCraft", "ArtCraft.WordCraft") &&
            item.Scope.Equals("Machine",StringComparison.OrdinalIgnoreCase);

        internal static bool ScopeConflict(Item item,IEnumerable<Item> items,bool reviewedAllUsers) =>
            (Shell(item) && MixedShell(items)) || (MachineWordCraft(item) && !reviewedAllUsers);

        internal static void Evaluate(List<Item> items, Snapshot state)
        {
            bool mixedShell=MixedShell(items);
            var parents = new HashSet<uint>(state.Processes.Select(p => p.Parent));
            foreach (var item in items)
            {
                item.RebootSignals=state.RebootSignals;
                var matches = Running(item,state,Array.Empty<string>());
                if (mixedShell && Shell(item))
                    Mark(item, "Conflict",
                        "PowerShell has both a machine registration and an MSIX registration. Check which one you use. Keep both until review.",
                        "PowerShell ist systemweit und als MSIX registriert. Prüfen Sie, welche Version Sie nutzen. Behalten Sie bis dahin beide.");
                else if (MachineWordCraft(item))
                    Mark(item, "Conflict",
                        "WordCraft is installed for all users. Check the MSI scope and ALLUSERS=1 before an update. Error 1603 alone does not prove a scope error.",
                        "WordCraft ist für alle Benutzer installiert. Prüfen Sie den MSI-Geltungsbereich und ALLUSERS=1. Fehler 1603 allein belegt keinen Konflikt.");
                else if (matches.Count > 0)
                {
                    if (NeedsMaintenance(item))
                        Mark(item, "Running", "Ollama may be running a model. Wait for approved maintenance.",
                            "Ollama führt möglicherweise ein Modell aus. Warten Sie auf eine genehmigte Wartung.");
                    else if (matches.Any(p => state.Services.Contains(p.Id)))
                        Mark(item, "Running", "A matching Windows service is active. Leave it running.",
                            "Ein zugehöriger Windows-Dienst ist aktiv. Lassen Sie ihn laufen.");
                    else if (ReviewedPackages.Same(item.PackageId,ReviewedPackages.Local))
                        Mark(item,"Running","Finish transfers. Exit LocalSend from the system tray. Then select Check updates.",
                            "Übertragungen abschließen. LocalSend im Infobereich beenden. Dann Updates suchen wählen.");
                    else if (matches.Any(p => parents.Contains(p.Id)))
                        Mark(item, "Running", "A matching process has child processes. Wait for all tasks to finish.",
                            "Ein passender Prozess hat Unterprozesse. Warten Sie, bis alle Aufgaben beendet sind.");
                    else
                        Mark(item, "Running", "A process matches this app. Wait for it to finish.",
                            "Ein Prozess passt zu dieser App. Warten Sie, bis er beendet ist.");
                }
                else if (state.Reboot)
                    Mark(item, "Deferred",
                        UpdateText.Explanation(Decision.DeferRebootPending,false,state.RebootSignals),
                        UpdateText.Explanation(Decision.DeferRebootPending,true,state.RebootSignals));
                else if (NeedsMaintenance(item))
                    Mark(item, "Deferred", "Ollama needs approved maintenance to protect model workloads.",
                        "Zum Schutz laufender Modelle benötigt Ollama eine genehmigte Wartung.");
                else if (string.IsNullOrWhiteSpace(item.Version) || item.Version.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                    Mark(item, "Review", "The installed version is unknown. Check it manually.",
                        "Die installierte Version ist unbekannt. Prüfen Sie diese manuell.");
                else if (state.Partial || state.Processes.Count == 0)
                    Mark(item, "Review", "Some processes or services could not be checked. No installation is approved.",
                        "Einige Prozesse oder Dienste konnten nicht geprüft werden. Keine Installation ist freigegeben.");
                else if(ReviewedPackages.Resolve(item)!=null)
                    Mark(item,"Review","Manual update. Verify the installer and confirm before installation.",
                        "Manuelles Update. Installer prüfen und vor der Installation bestätigen.");
                else
                    Mark(item, "Review", "No approved installer profile. Check the source, scope and installer behavior.",
                        "Kein freigegebenes Installationsprofil. Prüfen Sie Quelle, Geltungsbereich und Installationsverhalten.");

                if (matches.Count > 0 && item.Status == "Conflict")
                {
                    item.Reason += " A matching process is active.";
                    item.ReasonDe += " Ein passender Prozess ist aktiv.";
                }
            }
        }
    }
}
