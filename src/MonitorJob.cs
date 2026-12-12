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
                Directory.CreateDirectory(dir);
                string log=Path.Combine(dir,"checks.tsv");
                if(File.Exists(log)&&new FileInfo(log).Length>65536)File.Delete(log);
                File.AppendAllText(log,$"{DateTime.UtcNow:O}\t{rows.Count}\t{rows.Count(x=>Desktop.Matches(x,1))}\t{(partial?"partial":"checked")}\n");
                return partial?5:0;
            }
            catch(Exception){return 1;}
        }
    }
}
