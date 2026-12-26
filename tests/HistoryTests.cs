using System;
using System.IO;

namespace Pilot
{
    internal static class HistoryTests
    {
        static void Expect(bool condition,string message)
        {
            if(!condition)throw new Exception("History: "+message);
        }

        internal static void Run()
        {
            foreach(string corrupt in new[]{
                "", "not a record", "-1\t2\t0\tchecked\tlocal", "2026-12-25T00:00:00.0000000Z\t-1\t0\tchecked\tlocal",
                "2026-12-25T00:00:00.0000000Z\t1\t2\tchecked\tlocal",
                "2026-12-25T00:00:00.0000000Z\t1\t0\tunknown\tlocal",
                "2026-12-25T00:00:00.0000000Z\t1\t0\tchecked\tunknown"})
                Expect(History.Parse(corrupt)==null,"corrupt check record accepted");

            var result=new ManualResult{
                Package="Example.Editor",OldVersion="1\nprivate-version",TargetVersion="2",
                ObservedVersion="2",State=UpdateState.Completed,Detail=UpdateDetail.None,
                Decision=Decision.AllowManual,ExitCode=0,Duration=TimeSpan.FromMilliseconds(12),Verified=true
            };
            string line=History.UpdateLine(result);
            Expect(!line.Contains("private-name") && !line.Contains("private-version") &&
                History.ParseUpdate(line,false).Contains("Example.Editor"),"unsafe fields were not redacted");
            result.Package="Example.Editor\tprivate-name";
            line=History.UpdateLine(result);
            Expect(!line.Contains("private-name") && History.ParseUpdate(line,false)!=null,
                "unsafe package identity was not redacted");
            Expect(History.ParseUpdate(line.Replace("\tCompleted\t","\tNotAState\t"),false)==null,
                "corrupt update state accepted");
            Expect(History.ParseUpdate(line.Replace("\tverified","\tunknown"),false)==null,
                "corrupt verification marker accepted");

            string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Updatenheimer-history-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                string path=Path.Combine(folder,"checks.tsv");
                File.WriteAllText(path,new string('x',65537));
                History.CheckLog(path,true,folder);
                Expect(!File.Exists(path),"oversized log was not rotated");
                File.WriteAllText(path,"keep");
                History.CheckLog(path,false,folder);
                Expect(File.Exists(path) && File.ReadAllText(path)=="keep","read-only check modified the log");
            }
            finally{Directory.Delete(folder,true);}
        }
    }
}
