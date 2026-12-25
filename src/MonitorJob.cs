using System;
using System.Collections.Generic;
using System.Linq;
namespace Pilot
{
    internal static class MonitorJob
    {
        public static int Run() => Run(Pause.Current,warning=>{
            bool complete=true;
            var rows=Program.Scan(true,source=>{complete=false;warning(source);});
            if(complete && !Pause.Current())Plan(rows);
            return rows;
        },
            (entries,updates,partial)=>History.Record(entries,updates,partial,true));

        static void Plan(List<Item> rows)
        {
            using(var queue=new PolicyQueue(PolicyQueue.Root))
            {
                var data=queue.Data;
                if(data.Mode==UpdateMode.Monitor || data.Mode==UpdateMode.Manual)return;
                foreach(var item in rows.Where(i=>ManualUpdates.ResolveProfile(i)!=null))
                {
                    var job=queue.Get(item);
                    if(!queue.Ready(job,DateTime.UtcNow))continue;
                    // Manual profiles provide no automatic approval or workload evidence.
                    var evidence=new Evidence{Package=item.PackageId,Version=item.Version,Target=item.Available};
                    job.LastDecision=job.Policy.Plan(data.Mode,evidence,false,Pause.Current(),DateTime.Now.Hour,
                        data.Start,data.End,true,false,false);
                }
                queue.Save();
            }
        }

        internal static int Run(Func<bool> paused,Func<Action<string>,List<Item>> scan,Action<int,int,bool> record)
        {
            try
            {
                if(paused())return 4;
                bool partial=false;
                var rows=scan(_=>partial=true);
                record(rows.Count,rows.Count(x=>Desktop.Matches(x,1)),partial);
                return partial?5:0;
            }
            catch(Exception){return 1;}
        }
    }
}
