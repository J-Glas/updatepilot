using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Reflection;
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-preview.2")]
namespace Pilot
{
    internal sealed class Item
    {
        public string PackageId {get;set;} = "";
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
        public string Label => Desktop.German
            ? Status=="Running" ? "▶  Aktiv" : Status=="Conflict" ? "⚠  Konflikt" : Status=="Deferred" ? "Ⅱ  Zurückgestellt" : "◇  Prüfen"
            : Status=="Running" ? "▶  Running" : Status=="Conflict" ? "⚠  Conflict" : Status=="Deferred" ? "Ⅱ  Deferred" : "◇  Review";
    }
    internal static class Program
    {
        public static List<Item> Scan(bool online, Action<string> warning)
        {
            var list = Inventory.Scan(online, warning);
            Safety.Apply(list);
            return list;
        }

        [STAThread]
        static int Main(string[] args)
        {
            using(var gate = new Mutex(true, @"Local\UpdatePilot.Monitor.1", out bool first))
            {
                if(!first) return 2;
                if(args.Length != 0)
                    return args.Length==1 && args[0]=="--scheduled" ? MonitorJob.Run() : 3;
                return new Application().Run(new Desktop());
            }
        }
    }
}
