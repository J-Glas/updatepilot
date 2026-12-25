using System;
using System.IO;

namespace Pilot
{
    internal static class QueueTests
    {
        internal static void Run()
        {
            void Check(bool ok){if(!ok)throw new Exception("Queue safety");}
            Check(ManualUpdates.DefaultCatalog.Length==0 &&
                ManualUpdates.ResolveProfile(new Item{PackageId="Test.Editor",Available="2"})==null);
            var policy=new AppPolicy{Permission=Permission.Automatic,Approval=false};
            foreach(UpdateMode mode in Enum.GetValues(typeof(UpdateMode)))
            {
                var e=ReviewTests.Fixture();
                Decision Plan()=>policy.Plan(mode,e,true,false,2,23,4,false,true,true);
                var actual=Plan();
                Check(actual==(mode==UpdateMode.Monitor?Decision.BlockPolicy:
                    mode==UpdateMode.Manual?Decision.RequireConfirmation:Decision.AllowAutomatic));
                e.Running=true;
                Check(Plan()!=Decision.AllowAutomatic);
            }
            policy.Pin="3";Check(!policy.Allows("2"));
            string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var app=new Item{PackageId="Test.Editor",Available="2"};
                var now=DateTime.UtcNow;
                using(var q=new PolicyQueue(dir))
                {
                    var j=q.Get(app);
                    Check(q.Get(app)==j && q.Data.Jobs.Count==1);
                    try{using(var second=new PolicyQueue(dir))throw new Exception("Concurrent queue");}
                    catch(IOException){}
                    q.Finish(j,new ManualResult{State=UpdateState.Deferred},now);
                    Check(!q.Ready(j,now) && q.Ready(j,now.AddMinutes(5)));
                    int calls=0,probes=0;
                    q.Data.Mode=UpdateMode.SafeAutomatic;
                    j.Policy.Permission=Permission.Automatic;j.Policy.Approval=false;
                    Decision Dispatch()=>q.Dispatch(j,()=>{
                        var e=ReviewTests.Fixture();e.Running=++probes==2;return e;
                    },e=>j.Policy.Plan(q.Data.Mode,e,true,false,2,1,5,false,true,true),
                    ()=>{calls++;return new ManualResult{Verified=true};},now.AddHours(1));
                    Check(Dispatch()==Decision.DeferRunning && calls==0);
                    Check(Dispatch()==Decision.AllowAutomatic && calls==1 && j.State==JobState.Done);
                    var other=q.Get(new Item{PackageId="Test.Other",Available="2"});
                    other.State=JobState.Installing;q.Save();
                }
                using(var q=new PolicyQueue(dir))
                {
                    app.PackageId="Test.Other";app.Available="3";
                    Check(q.Get(app).State==JobState.Review && !q.Ready(q.Get(app),now.AddDays(1)));
                }
                using(var q=new PolicyQueue(dir))
                {
                    Check(q.Get(app).State==JobState.Review);
                }
                foreach(string corrupt in new[]{"{}","{\"Schema\":1,\"Mode\":3,\"Start\":1,\"End\":5,\"Jobs\":null}"})
                {
                    File.WriteAllText(Path.Combine(dir,"queue.json"),corrupt);
                    try{using(var broken=new PolicyQueue(dir))throw new Exception("Corrupt queue");}
                    catch(InvalidDataException){}
                }
            }
            finally{Directory.Delete(dir,true);}
        }
    }
}
