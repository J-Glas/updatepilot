using System;
using System.IO;
using System.Linq;
namespace Pilot
{
    internal static class MonitorJob
    {
        public static int Run()
        {
            try
            {
                var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UpdatePilot");
                if(File.Exists(Path.Combine(dir,"paused")))return 4;
                bool partial=false;
                var rows=Program.Scan(true,_=>partial=true);
                History.Record(rows.Count,rows.Count(x=>Desktop.Matches(x,1)),partial,true);
                return partial?5:0;
            }
            catch(Exception){return 1;}
        }
    }
}
