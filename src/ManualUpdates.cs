using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;

namespace Pilot
{
    internal enum UpdateState
    {
        Checking, Downloading, Verifying, Installing, VerifyingInstallation,
        Completed, AlreadyUpToDate, Deferred, Failed, RestartRequired, Cancelled,
        Inspecting, SafetyCheck, AwaitingConsent, Rechecking
    }

    internal enum UpdateDetail
    {
        None, UnknownVersion, SourceUnavailable, MsiFailure, InstallerFailure, NotVerified, ScopeMismatch, NoApplicableInstaller
    }

    internal sealed class ManualProfile
    {
        public string Package {get;}
        public string Target {get;}
        public string Scope {get;}
        public string Technology {get;}
        public string Digest {get;}
        public string Publisher {get;}
        public string InstalledId {get;}
        public string TargetId {get;}
        public string Architecture {get;}
        public IReadOnlyList<string> ProcessNames {get;}
        public long MinimumFreeBytes {get;}
        public bool Silent {get;}
        public bool AllUsers {get;}
        public bool MayNeedRestart {get;}
        public Func<string,Action<UpdateState>,CancellationToken,bool> VerifyArtifact {get;}

        internal static bool SafeToken(string text) =>
            text!=null && Regex.IsMatch(text,@"\A[A-Za-z0-9][A-Za-z0-9._+-]{0,127}\z");

        internal ManualProfile(string package,string target,string scope,string technology,string digest,string publisher,
            string installedId,string targetId,string architecture,string[] processNames,long minimumFreeBytes,bool silent,
            bool allUsers,bool mayNeedRestart,Func<string,Action<UpdateState>,CancellationToken,bool> verifyArtifact)
        {
            bool delegated=(technology=="inno" && package==ReviewedPackages.Local ||
                technology=="portable" && package==ReviewedPackages.Code && scope=="User") && architecture=="x64" &&
                silent && digest==null && verifyArtifact==null;
            if(!SafeToken(package) || !SafeToken(target) || (scope!="User" && scope!="Machine") ||
                (!delegated && ((technology!="MSI" && technology!="MSIX") || digest==null ||
                !Regex.IsMatch(digest,@"\A[0-9A-Fa-f]{64}\z"))) || string.IsNullOrWhiteSpace(publisher) ||
                string.IsNullOrWhiteSpace(installedId) || string.IsNullOrWhiteSpace(targetId) ||
                (architecture!="x64" && architecture!="x86" && architecture!="arm64") ||
                processNames==null || processNames.Length==0 || processNames.Any(string.IsNullOrWhiteSpace) ||
                minimumFreeBytes<=0 || (allUsers && (!ReviewedPackages.Same(package,"ArtCraft.WordCraft") || scope!="Machine" || technology!="MSI")) || (!delegated && verifyArtifact==null))
                throw new ArgumentException("Invalid reviewed profile");
            Package=package;Target=target;Scope=scope;Technology=technology;Digest=digest;
            Publisher=publisher;InstalledId=installedId;TargetId=targetId;Architecture=architecture;
            ProcessNames=Array.AsReadOnly((string[])processNames.Clone());MinimumFreeBytes=minimumFreeBytes;
            Silent=silent;AllUsers=allUsers;MayNeedRestart=mayNeedRestart;VerifyArtifact=verifyArtifact;
        }

        internal bool Delegated => Digest==null;
        internal string Selection =>
            "--id "+Package+" --exact --source winget --version "+Target+
            " --scope "+Scope.ToLowerInvariant()+" --architecture "+Architecture+
            " --installer-type "+Technology.ToLowerInvariant();
        internal string Arguments => "upgrade "+Selection+" --skip-dependencies"+
            (Silent?" --silent --disable-interactivity":" --interactive")+
            (Technology=="inno"?ReviewedPackages.LocalOverride(Scope):"")+
            (AllUsers?" --custom ALLUSERS=1":"");
    }

    internal sealed class ManualInspection
    {
        internal IReadOnlyList<Item> Items=Array.Empty<Item>();
        internal bool SourceTrusted, SourceUnavailable, InventoryComplete;
        internal string Cli, ManifestHash;
    }

    internal sealed class ManualConditions
    {
        internal Safety.Snapshot Activity;
        internal bool Online, Metered, PowerOk, SpaceOk, PolicyAllowed;
    }

    internal interface IManualWinGet
    {
        ManualInspection Inspect();
        ManualConditions Conditions(Item item,ManualProfile profile);
        bool Verify(ManualInspection inspection,ManualProfile profile,Action<UpdateState> progress,CancellationToken cancel);
        int Upgrade(ManualInspection inspection,ManualProfile profile);
        IReadOnlyList<Item> Reinventory();
    }

    internal sealed class ManualResult
    {
        internal UpdateState State;
        internal UpdateDetail Detail;
        internal Decision? Decision;
        internal RebootSignal RebootSignals;
        internal string Package="", OldVersion="", TargetVersion="", ObservedVersion="";
        internal bool Verified;
        internal int? ExitCode;
        internal TimeSpan Duration;
    }

    internal sealed class ManualUpdates
    {
        readonly IManualWinGet winget;
        readonly ManualProfile[] profiles;
        readonly bool catalog;
        int active;
        readonly string storage;
        internal static ManualUpdates Create() => new ManualUpdates(new WindowsManualWinGet(),Array.Empty<ManualProfile>(),true,PolicyQueue.Root);
        internal ManualUpdates(IManualWinGet winget,IEnumerable<ManualProfile> profiles,bool catalog=false,string storage=null)
        {
            this.winget=winget;this.catalog=catalog;this.storage=storage;
            this.profiles=profiles.ToArray();
        }

        static bool Same(string a,string b) => string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
        static bool Known(string v) => !string.IsNullOrWhiteSpace(v) && !Same(v,"Unknown");
        static bool Local(Item item) => item.Source=="Registry" || item.Source=="Store" || item.Source=="MSIX";
        static bool Identity(Item item, ManualProfile p, string id) =>
            Local(item) && Same(item.Id,id) && Same(item.Publisher,p.Publisher) && Same(item.Kind,p.Technology);

        static bool Ambiguous(IReadOnlyList<Item> items,ManualProfile p)
        {
            string key=p.InstalledId.Substring(p.InstalledId.LastIndexOf('/'));
            return items.Count(i=>Same(i.PackageId,p.Package))>1 ||
                items.Count(i=>i.Source=="Registry" && i.Id.EndsWith(key,StringComparison.OrdinalIgnoreCase))!=1;
        }

        static Evidence Assess(Item item,ManualProfile profile,ManualInspection inspection,ManualConditions c,bool artifact,bool confirmed)
        {
            bool running=c.Activity!=null && Safety.IsRunning(item,c.Activity,profile.ProcessNames);
            return new Evidence {
                Package=profile.Package,Version=item.Version,Target=profile.Target,Scope=profile.Scope,
                Technology=profile.Technology,Digest=profile.Digest??inspection.ManifestHash,ProfileVerified=true,
                ArtifactVerified=artifact && !profile.Delegated,WinGetHashRequired=profile.Delegated && artifact,
                SourceTrusted=inspection.SourceTrusted,ScopeMatches=Same(item.Scope,profile.Scope),
                UpgradeVerified=item.WinGetCandidate && item.Available==profile.Target,
                Allowed=c.PolicyAllowed,Visible=inspection.InventoryComplete && c.Activity!=null &&
                    !c.Activity.Partial && c.Activity.Processes.Count>0,Running=running,
                Idle=true,Restart=c.Activity?.Reboot==true,Online=c.Online,Metered=c.Metered,PowerOk=c.PowerOk,
                SpaceOk=c.SpaceOk,WindowOpen=!Safety.NeedsMaintenance(item),Confirmed=confirmed
            };
        }

        internal ManualResult Run(Item selected,Func<ManualProfile,bool> confirm,Action<UpdateState> progress,CancellationToken cancel)
        {
            if(storage==null || ReviewedPackages.Resolve(selected)==null)return Execute(selected,confirm,progress,cancel);
            var blocked=new ManualResult{Package=selected.PackageId,OldVersion=selected.Version,TargetVersion=selected.Available,
                State=UpdateState.Failed,Decision=Decision.BlockPolicy};
            try
            {
                using(var queue=new PolicyQueue(storage))
                {
                    var job=queue.Get(selected);
                    if(!queue.Ready(job,DateTime.UtcNow))return blocked;
                    queue.Save();
                    var result=Execute(selected,confirm,state=>{
                        if(state==UpdateState.Installing)
                        {
                            job.State=JobState.Installing;
                            queue.Save();
                        }
                        progress(state);
                    },cancel);
                    try{queue.Finish(job,result,DateTime.UtcNow);}
                    catch(Exception){result.State=UpdateState.Failed;result.Detail=UpdateDetail.NotVerified;}
                    return result;
                }
            }
            catch(Exception){return blocked;}
        }

        ManualResult Execute(Item selected,Func<ManualProfile,bool> confirm,Action<UpdateState> progress,CancellationToken cancel)
        {
            var watch=Stopwatch.StartNew();
            var result=new ManualResult{Package=selected.PackageId,OldVersion=selected.Version,TargetVersion=selected.Available};
            ManualResult Stop(Decision decision)
            {
                result.Decision=decision;
                result.State=decision.ToString().StartsWith("Block",StringComparison.Ordinal)?UpdateState.Failed:UpdateState.Deferred;
                return result;
            }
            ManualResult End(UpdateState state,UpdateDetail detail=UpdateDetail.None)
            {
                result.State=state;result.Detail=detail;return result;
            }
            if(Interlocked.CompareExchange(ref active,1,0)!=0)
            {result.Duration=watch.Elapsed;return Stop(Decision.DeferBusy);}
            bool handedOff=false;
            try
            {
                cancel.ThrowIfCancellationRequested();
                progress(UpdateState.Checking);
                if(!Known(selected.Version) || !Known(selected.Available))
                    return End(UpdateState.Failed,UpdateDetail.UnknownVersion);
                if(!selected.WinGetCandidate || !ManualProfile.SafeToken(selected.PackageId))
                    return Stop(Decision.BlockUntrustedSource);
                if(!Known(selected.Scope))return Stop(Decision.BlockScopeConflict);
                if(!Local(selected))return Stop(Decision.BlockUnknownInstaller);
                var resolved=catalog?ReviewedPackages.Resolve(selected):null;
                var candidates=(resolved==null?profiles:new[]{resolved}).Where(p=>Same(p.Package,selected.PackageId) && p.Target==selected.Available &&
                    Identity(selected,p,p.InstalledId)).ToList();
                var eligible=candidates.Where(p=>Same(p.Scope,selected.Scope)).ToList();
                if(eligible.Count!=1)
                {
                    var activity=winget.Conditions(null,null).Activity;
                    if(activity!=null && Safety.IsRunning(selected,activity,Array.Empty<string>()))
                        return Stop(Decision.DeferRunning);
                    if(candidates.Count>0 && eligible.Count==0)return Stop(Decision.BlockScopeConflict);
                    if(activity?.Reboot==true)
                    {result.RebootSignals=activity.RebootSignals;return Stop(Decision.DeferRebootPending);}
                    return Stop(Decision.BlockUnknownInstaller);
                }
                var profile=eligible[0];
                result.Package=profile.Package;

                Evidence Check(bool confirmed,out ManualInspection inspection,out Decision reason)
                {
                    cancel.ThrowIfCancellationRequested();
                    progress(confirmed?UpdateState.Rechecking:UpdateState.Inspecting);
                    inspection=winget.Inspect();
                    if(inspection.SourceUnavailable){reason=Decision.BlockUntrustedSource;result.Detail=UpdateDetail.SourceUnavailable;return null;}
                    if(!inspection.SourceTrusted){reason=Decision.BlockUntrustedSource;return null;}
                    if(!inspection.InventoryComplete){reason=Decision.BlockInsufficientInformation;return null;}
                    if(profile.Delegated && Ambiguous(inspection.Items,profile))
                    {reason=Decision.BlockScopeConflict;return null;}
                    var local=inspection.Items.Where(x=>Identity(x,profile,profile.InstalledId) ||
                        Identity(x,profile,profile.TargetId)).ToList();
                    var installed=local.Where(x=>Same(x.Scope,profile.Scope)).ToList();
                    if(local.Count!=installed.Count || installed.Count>1 ||
                        inspection.Items.Any(x=>x.WinGetCandidate && Same(x.PackageId,profile.Package) &&
                            !Same(x.Scope,profile.Scope)))
                    {reason=Decision.BlockScopeConflict;return null;}
                    var item=installed.SingleOrDefault();
                    if(item==null){reason=Decision.BlockInsufficientInformation;return null;}
                    if(Safety.ScopeConflict(item,inspection.Items,profile.AllUsers))
                    {reason=Decision.BlockScopeConflict;return null;}
                    if(item.Version==profile.Target && Same(item.Id,profile.TargetId))
                    {
                        result.Verified=true;result.ObservedVersion=item.Version;
                        reason=Decision.BlockVersionConflict;return null;
                    }
                    if(!Known(item.Version))
                    {reason=Decision.BlockVersionConflict;result.Detail=UpdateDetail.UnknownVersion;return null;}
                    if(item.Version!=result.OldVersion || !Same(item.Id,profile.InstalledId) || !Same(item.PackageId,profile.Package))
                    {reason=Decision.BlockVersionConflict;return null;}
                    progress(UpdateState.SafetyCheck);
                    var conditions=winget.Conditions(item,profile);
                    var evidence=Assess(item,profile,inspection,conditions,false,confirmed);
                    var restriction=Review.CheckRestrictions(evidence);
                    if(restriction.HasValue)
                    {
                        reason=restriction.Value;
                        if(reason==Decision.DeferRebootPending)result.RebootSignals=conditions.Activity.RebootSignals;
                        return evidence;
                    }
                    if(!evidence.Visible || !evidence.Online)
                    {reason=Decision.BlockInsufficientInformation;return evidence;}
                    if(!evidence.UpgradeVerified || evidence.Version==evidence.Target)
                    {reason=Decision.BlockVersionConflict;return evidence;}
                    progress(UpdateState.Verifying);
                    bool artifact=winget.Verify(inspection,profile,progress,cancel);
                    cancel.ThrowIfCancellationRequested();
                    progress(UpdateState.SafetyCheck);
                    conditions=winget.Conditions(item,profile);
                    evidence=Assess(item,profile,inspection,conditions,artifact,confirmed);
                    reason=Review.Assess(evidence);
                    if(reason==Decision.DeferRebootPending)result.RebootSignals=conditions.Activity.RebootSignals;
                    return evidence;
                }

                var original=Check(false,out _,out var decision);
                if(result.Verified)return End(UpdateState.AlreadyUpToDate);
                if(decision!=Decision.RequireConfirmation)return Stop(decision);
                progress(UpdateState.AwaitingConsent);
                cancel.ThrowIfCancellationRequested();
                if(!confirm(profile))return End(UpdateState.Cancelled);
                original.Confirmed=true;
                var current=Check(true,out var approvedInspection,out decision);
                if(result.Verified)return End(UpdateState.AlreadyUpToDate);
                if(decision!=Decision.AllowManual)return Stop(decision);
                decision=Review.Recheck(original,current);
                if(decision!=Decision.AllowManual)return Stop(decision);
                result.Decision=decision;
                cancel.ThrowIfCancellationRequested();
                handedOff=true;
                progress(UpdateState.Installing);
                result.ExitCode=winget.Upgrade(approvedInspection,profile);
                int code=result.ExitCode.Value;
                bool restart=code==3010 || code==unchecked((int)0x8A150109) || code==unchecked((int)0x8A15010A) ||
                    code==unchecked((int)0x8A15010B);
                var failure=UpdateDetail.None;
                if(code==1603 || code==unchecked((int)0x8A150049))failure=UpdateDetail.MsiFailure;
                else if(code==unchecked((int)0x8A15000B) || code==unchecked((int)0x8A150045) ||
                    code==unchecked((int)0x8A15004B) || code==unchecked((int)0x8A15003F))
                    failure=UpdateDetail.SourceUnavailable;
                else if(code==unchecked((int)0x8A150010))failure=UpdateDetail.NoApplicableInstaller;
                bool notApplicable=code==unchecked((int)0x8A15002B);
                if(code!=0 && !restart && !notApplicable && failure==UpdateDetail.None)failure=UpdateDetail.InstallerFailure;
                progress(UpdateState.VerifyingInstallation);
                try
                {
                    var inventory=winget.Reinventory();
                    if(profile.Delegated && Ambiguous(inventory,profile))return End(UpdateState.Failed,UpdateDetail.ScopeMismatch);
                    var found=inventory.Where(x=>Identity(x,profile,profile.TargetId) ||
                        Identity(x,profile,profile.InstalledId)).ToList();
                    if(found.Count==1)result.ObservedVersion=found[0].Version;
                    if(failure==UpdateDetail.None && found.Any(x=>!Same(x.Scope,profile.Scope)))
                        return End(restart?UpdateState.RestartRequired:UpdateState.Failed,UpdateDetail.ScopeMismatch);
                    result.Verified=failure==UpdateDetail.None && found.Count==1 &&
                        Same(found[0].Id,profile.TargetId) && found[0].Version==profile.Target;
                }
                catch(Exception){result.Verified=false;}
                if(failure!=UpdateDetail.None)return End(UpdateState.Failed,failure);
                if(!result.Verified)return End(restart?UpdateState.RestartRequired:UpdateState.Failed,UpdateDetail.NotVerified);
                return End(restart?UpdateState.RestartRequired:notApplicable?UpdateState.AlreadyUpToDate:UpdateState.Completed);
            }
            catch(OperationCanceledException) when(!handedOff){return End(UpdateState.Cancelled);}
            catch(Exception){return handedOff?End(UpdateState.Failed,UpdateDetail.InstallerFailure):Stop(Decision.BlockInsufficientInformation);}
            finally {result.Duration=watch.Elapsed;Volatile.Write(ref active,0);}
        }
    }
}
