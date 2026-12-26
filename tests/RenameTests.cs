using System;
using System.IO;
using System.Reflection;
using System.Security.Principal;

namespace Pilot
{
    internal static class RenameTests
    {
        static void Expect(bool condition,string message)
        {
            if(!condition)throw new Exception("Rename: "+message);
        }

        internal static void Run()
        {
            var assembly=typeof(Program).Assembly;
            Expect(assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title=="Updatenheimer","assembly title");
            Expect(assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product=="Updatenheimer","assembly product");
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Expect(LocalData.Folder==Path.Combine(local,"Updatenheimer"),"local data path");
            Expect(PolicyQueue.Root==LocalData.Folder,"queue data path");
            var taskName=(string)typeof(Automation).GetProperty("TaskName",BindingFlags.Static|BindingFlags.NonPublic)
                .GetValue(null);
            Expect(taskName=="Updatenheimer-Check-"+WindowsIdentity.GetCurrent().User.Value,"scheduled task identity");
        }
    }
}
