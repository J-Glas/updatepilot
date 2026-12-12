using System;
using System.Collections.Generic;
using System.Linq;
namespace Pilot
{
    internal static class MonitorJob
    {
        public static int Run() => Run(Pause.Current,warning=>Program.Scan(true,warning),
            (entries,updates,partial)=>History.Record(entries,updates,partial,true));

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
