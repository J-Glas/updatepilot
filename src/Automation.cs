using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Security.Principal;
using Microsoft.Win32;

namespace Pilot
{
    internal static class Automation
    {
        static dynamic Scheduler()
        {
            dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
            service.Connect();
            return service;
        }

        static string TaskName => "UpdatePilot-Check-"+WindowsIdentity.GetCurrent().User.Value;
        static string Binary => Process.GetCurrentProcess().MainModule.FileName;
        internal static bool OwnAction(string path,string arguments,string expected) =>
            string.Equals(path,expected,StringComparison.OrdinalIgnoreCase) && arguments=="--scheduled";

        internal static int State()
        {
            dynamic root=Scheduler().GetFolder("\\");
            foreach(dynamic task in root.GetTasks(1))
            {
                if(!string.Equals(task.Name,TaskName,StringComparison.OrdinalIgnoreCase))continue;
                dynamic def=task.Definition;
                if(def.Actions.Count!=1 || def.Actions[1].Type!=0 ||
                   !OwnAction(def.Actions[1].Path,def.Actions[1].Arguments,Binary) ||
                   def.Principal.RunLevel!=0 || def.Principal.LogonType!=3 ||
                   def.Principal.UserId!=WindowsIdentity.GetCurrent().User.Value)
                    throw new InvalidOperationException();
                return task.Enabled ? 1 : 2;
            }
            return 0;
        }

        internal static void Change(int previous, bool remove)
        {
            if(new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)
                || State()!=previous)throw new InvalidOperationException();
            dynamic service=Scheduler();
            dynamic root=service.GetFolder("\\");
            if(previous>0)
            {
                if(remove)root.DeleteTask(TaskName,0);
                else root.GetTask(TaskName).Enabled=previous==2;
                return;
            }
            if(remove)throw new InvalidOperationException();
            dynamic def=service.NewTask(0);
            string user=WindowsIdentity.GetCurrent().User.Value;
            def.Principal.UserId=user;
            def.Principal.LogonType=3;
            def.Principal.RunLevel=0;
            def.Settings.MultipleInstances=2;
            def.Settings.ExecutionTimeLimit="PT0S";
            def.Settings.StopIfGoingOnBatteries=false;
            def.Settings.WakeToRun=false;
            dynamic trigger=def.Triggers.Create(2);
            trigger.StartBoundary=DateTime.Today.AddDays(1).AddHours(10).ToString("yyyy-MM-dd'T'HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
            trigger.DaysInterval=1;
            dynamic action=def.Actions.Create(0);
            action.Path=Binary;
            action.Arguments="--scheduled";
            root.RegisterTaskDefinition(TaskName,def,2,user,null,3);
        }

        internal static string PreviewValue(object value)
        {
            if(value is int number && number>=0)return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if(value is string text && System.Text.RegularExpressions.Regex.IsMatch(text,@"\A[0-9]{1,9}\z"))return text;
            return "—";
        }

        internal static string Preview(bool de)
        {
            var report=new StringBuilder();
            dynamic service=Scheduler();
            bool risk=false;
            foreach(string path in new[]{@"\WAU\Winget-AutoUpdate",@"\WAU\Winget-AutoUpdate-UserContext",
                @"\WAU\Winget-AutoUpdate-Notify",@"\WAU\Winget-AutoUpdate-Policies",@"\SafeUpdates-Check"})
            {
                string state;
                try
                {
                    var i=path.LastIndexOf('\\');
                    dynamic task=service.GetFolder(i==0?"\\":path.Substring(0,i)).GetTask(path.Substring(i+1));
                    state=task.Enabled ? (de?"aktiv":"enabled") : (de?"deaktiviert":"disabled");
                    if(task.Enabled || task.State==4)risk=true;
                    if(task.State==4)state+=de?" ▶ läuft":" ▶ running";
                }
                catch(Exception){risk=true;state=de?"fehlt oder unbekannt":"missing or unknown";}
                report.AppendLine(path+"   "+state);
            }
            using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Romanitho\Winget-AutoUpdate"))
                foreach(string field in new[]{"UserContext","NotificationLevel","UpdatesInterval","UpdatesAtLogon","MaxLogFiles","MaxLogSize"})
                    report.AppendLine(field+"   "+PreviewValue(key?.GetValue("WAU_"+field,null,RegistryValueOptions.DoNotExpandEnvironmentNames)));
            if(risk)report.AppendLine(de?"⚠ Aktiver oder unbekannter Zeitplan. Migration gesperrt.":
                "⚠ Active or unknown schedule. Migration blocked.");
            report.AppendLine(de?"Keine Änderungen. Vor der Migration alle Zeitpläne prüfen.":"No changes. Review all schedules before migration.");
            return report.ToString();
        }
    }
}
