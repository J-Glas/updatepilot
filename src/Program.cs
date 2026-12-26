using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Reflection;
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-preview.3")]
[assembly: AssemblyTitle("Updatenheimer")]
[assembly: AssemblyProduct("Updatenheimer")]
namespace Pilot
{
    internal sealed class Item
    {
        public string PackageId {get;set;} = "";
        public bool WinGetCandidate {get;set;}
        public string Feed {get;set;} = "";
        public string Name { get; set; } = "";
        public string Id { get; set; } = "";
        public string Version { get; set; } = "";
        public string Available { get; set; } = "";
        public string Source { get; set; } = "";
        public string Scope { get; set; } = "";
        public string Path { get; set; } = "";
        public string Publisher { get; set; } = "";
        public string Kind { get; set; } = "";
        public string Process { get; set; } = "";
        public string Status { get; set; } = "";
        public string Reason { get; set; } = "";
        public string ReasonDe { get; set; } = "";
        public RebootSignal RebootSignals {get;set;}
        public bool RestartPending => RebootSignals!=RebootSignal.None;
        public bool HasUpdate => !string.IsNullOrWhiteSpace(Available);
        public bool OnHold => HasUpdate && Status=="Deferred";
        public string Label
        {
            get
            {
                bool de=Desktop.German;
                if(Status=="Running")return de?"▶  Aktiv":"▶  Running";
                if(Status=="Conflict")return de?"⚠  Konflikt":"⚠  Conflict";
                if(!HasUpdate)return de?"◇  Erfasst":"◇  Listed";
                if(OnHold && RestartPending)return de?"↻  Neustart ausstehend":"↻  Restart pending";
                if(OnHold)return de?"Ⅱ  Wartung nötig":"Ⅱ  Maintenance";
                return de?"◇  Manuell prüfen":"◇  Manual review";
            }
        }
    }
    internal static class Program
    {
        internal static int Dispatch(string[] args, Func<int> desktop, Func<int> scheduled) =>
            args.Length==0 ? desktop() : args.Length==1 && args[0]=="--scheduled" ? scheduled() : 3;

        public static List<Item> Scan(bool online, Action<string> warning)
        {
            var list = Inventory.Scan(online, warning);
            Safety.Apply(list);
            return list;
        }

        [STAThread]
        static int Main(string[] args)
        {
            using(var gate = new Mutex(true, @"Local\Updatenheimer.Monitor.1", out bool first))
            {
                if(!first) return 2;
                return Dispatch(args,()=>new Application().Run(new Desktop()),MonitorJob.Run);
            }
        }
    }
}
