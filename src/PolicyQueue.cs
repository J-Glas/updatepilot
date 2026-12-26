using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Pilot
{
    internal enum UpdateMode { Monitor, SafeAutomatic, Maintenance, Manual, Custom }
    internal enum Permission { Manual, Automatic, Never }
    internal enum Protection { None, Development, AI, Backup, Meetings, Gaming, University }
    internal enum JobState { Waiting, Installing, Review, Done }

    internal sealed class AppPolicy
    {
        public Permission Permission {get;set;}
        public Protection Group {get;set;}
        public string Pin {get;set;}="";
        public string Ignore {get;set;}="";
        public string Channel {get;set;}="stable";
        public bool Approval {get;set;}=true;

        internal bool Allows(string target)=>Permission!=Permission.Never && Channel=="stable" &&
            (Pin=="" || Pin==target) && Ignore!=target && ManualProfile.SafeToken(target);

        internal Decision Plan(UpdateMode mode,Evidence e,bool reviewed,bool paused,int hour,int start,int end,
            bool activeHours,bool ac,bool dependencyChecked)
        {
            if(e==null || !Allows(e.Target) || paused || mode==UpdateMode.Monitor ||
                !Enum.IsDefined(typeof(UpdateMode),mode))return Decision.BlockPolicy;
            if(!reviewed || !e.ProfileVerified)return Decision.BlockUnknownInstaller;
            if(!dependencyChecked || Group!=Protection.None || e.Dependency)return Decision.DeferDependency;
            if(!ac)return Decision.DeferLowBattery;
            if(activeHours || hour<0 || hour>23)return Decision.DeferBusy;
            if(mode==UpdateMode.Maintenance || mode==UpdateMode.Custom)
            {
                if(start<0 || start>23 || end<0 || end>23 || start==end ||
                    !(start<end?hour>=start && hour<end:hour>=start || hour<end))return Decision.RequireMaintenance;
            }
            e.Automatic=mode!=UpdateMode.Manual && Permission==Permission.Automatic && !Approval;
            return Review.Assess(e);
        }
    }

    internal sealed class QueueJob
    {
        public string Package {get;set;}
        public string Target {get;set;}
        public Decision? LastDecision {get;set;}
        public JobState State {get;set;}
        public int Attempts {get;set;}
        public long Next {get;set;}
        public AppPolicy Policy {get;set;}=new AppPolicy();
    }

    internal sealed class QueueData
    {
        public int Schema {get;set;}=1;
        public UpdateMode Mode {get;set;}=UpdateMode.Manual;
        public int Start {get;set;}=1;
        public int End {get;set;}=5;
        public List<QueueJob> Jobs {get;set;}=new List<QueueJob>();
    }

    // One writer holds the lease from selection through post-install verification.
    internal sealed class PolicyQueue : IDisposable
    {
        internal static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Updatenheimer");
        readonly FileStream lease;
        readonly string directory;
        readonly string file;
        readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=131072,RecursionLimit=8};
        internal QueueData Data {get;}
        static void Check(string path)
        {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
        }
        internal PolicyQueue(string directory)
        {
            this.directory=directory;
            Directory.CreateDirectory(directory);
            Check(directory);
            file=Path.Combine(directory,"queue.json");
            if(File.Exists(file+".lock"))Check(file+".lock");
            lease=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            try
            {
                if(File.Exists(file))
                {
                    Check(file);
                    if(new FileInfo(file).Length>131072)throw new InvalidDataException();
                    string text=File.ReadAllText(file);
                    Data=json.Deserialize<QueueData>(text);
                    if(Data==null || json.Serialize(Data)!=text)throw new InvalidDataException();
                }
                else
                {
                    if(lease.Length!=0)throw new InvalidDataException();
                    Data=new QueueData();
                    Save();
                }
                if(lease.Length==0){lease.WriteByte(1);lease.Flush(true);}
                Validate();
                bool recovered=false;
                foreach(var job in Data.Jobs.Where(j=>j.State==JobState.Installing))
                {
                    job.State=JobState.Review;
                    recovered=true;
                }
                if(recovered)Save();
            }
            catch{lease.Dispose();throw;}
        }
        void Validate()
        {
            if(Data==null || Data.Jobs==null || Data.Schema!=1 || !Enum.IsDefined(typeof(UpdateMode),Data.Mode) ||
                Data.Start<0 || Data.End<0 || Data.Start>23 || Data.End>23 || Data.Start==Data.End ||
                Data.Jobs.Count>256 || Data.Jobs.Any(j=>j==null || j.Policy==null) ||
                Data.Jobs.Select(j=>j.Package).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=Data.Jobs.Count)
                throw new InvalidDataException();
            foreach(var j in Data.Jobs)
                if(!ManualProfile.SafeToken(j.Package) || !ManualProfile.SafeToken(j.Target) ||
                    j.Attempts<0 || j.Attempts>3 || j.Next<0 || !Enum.IsDefined(typeof(JobState),j.State) ||
                    (j.LastDecision.HasValue && !Enum.IsDefined(typeof(Decision),j.LastDecision.Value)) ||
                    !Enum.IsDefined(typeof(Permission),j.Policy.Permission) || !Enum.IsDefined(typeof(Protection),j.Policy.Group) ||
                    j.Policy.Channel!="stable" || j.Policy.Pin==null || j.Policy.Ignore==null ||
                    new[]{j.Policy.Pin,j.Policy.Ignore}.Any(v=>v!="" && !ManualProfile.SafeToken(v)))
                    throw new InvalidDataException();
        }
        internal void Save()
        {
            Validate();
            Check(directory);
            if(File.Exists(file))Check(file);
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            byte[] bytes=System.Text.Encoding.UTF8.GetBytes(json.Serialize(Data));
            if(bytes.Length>131072)throw new InvalidDataException();
            try
            {
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
                if(File.Exists(file))File.Replace(temp,file,null);
                else File.Move(temp,file);
            }
            catch
            {
                try{if(File.Exists(temp))File.Delete(temp);}catch{}
                throw;
            }
        }
        internal QueueJob Get(Item item)
        {
            var job=Data.Jobs.SingleOrDefault(j=>string.Equals(j.Package,item.PackageId,StringComparison.OrdinalIgnoreCase));
            if(job==null)
            {
                job=new QueueJob{Package=item.PackageId,Target=item.Available};
                Data.Jobs.Add(job);
            }
            if(job.Target!=item.Available && job.State!=JobState.Review)
            {
                job.Target=item.Available;job.State=JobState.Waiting;job.Attempts=0;job.Next=0;
            }
            return job;
        }
        internal bool Ready(QueueJob job,DateTime now)=>Data.Mode!=UpdateMode.Monitor &&
            job.State==JobState.Waiting && job.Attempts<3 && job.Next<=now.Ticks && job.Policy.Allows(job.Target);

        internal Decision Dispatch(QueueJob job,Func<Evidence> inspect,Func<Evidence,Decision> plan,
            Func<ManualResult> install,DateTime now)
        {
            if(!Ready(job,now))return Decision.BlockPolicy;
            var first=inspect();
            var decision=plan(first);
            if(decision!=Decision.AllowAutomatic)return decision;
            if(first.Package!=job.Package || first.Target!=job.Target)return Decision.BlockVersionConflict;
            var current=inspect();
            decision=plan(current);
            if(decision!=Decision.AllowAutomatic)return decision;
            decision=Review.Recheck(first,current);
            if(decision!=Decision.AllowAutomatic)return decision;
            job.State=JobState.Installing;
            Save();
            var result=install();
            Finish(job,result,now);
            return decision;
        }

        internal void Finish(QueueJob job,ManualResult result,DateTime now)
        {
            if(result.Verified)job.State=JobState.Done;
            else if(job.State==JobState.Installing)job.State=JobState.Review;
            else if(result.State==UpdateState.Deferred)
            {
                job.Next=now.AddMinutes(5<<job.Attempts).Ticks;
                if(++job.Attempts>=3)job.State=JobState.Review;
            }
            Save();
        }
        public void Dispose()=>lease.Dispose();
    }
}
