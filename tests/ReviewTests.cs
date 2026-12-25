using System;
namespace Pilot
{
    internal static class ReviewTests
    {
        internal static Evidence Fixture() => new Evidence {
            Package="Test.Editor",Version="1",Target="2",Scope="User",Technology="MSI",Digest="test digest",
            SourceTrusted=true,ArtifactVerified=true,ScopeMatches=true,UpgradeVerified=true,Allowed=true,
            Visible=true,Idle=true,Online=true,PowerOk=true,SpaceOk=true,WindowOpen=true,Automatic=true,
            ProfileVerified=true
        };

        public static void Run()
        {
            void Check(Action<Evidence> change,Decision expected)
            {
                var current=Fixture();
                change(current);
                if(Review.Recheck(Fixture(),current)!=expected)throw new Exception(expected.ToString());
            }
            Check(e=>e.Running=true,Decision.DeferRunning);
            Check(e=>e.Dependency=true,Decision.DeferDependency);
            Check(e=>e.Idle=false,Decision.DeferBusy);
            Check(e=>e.Restart=true,Decision.DeferRebootPending);
            Check(e=>e.Metered=true,Decision.DeferMeteredNetwork);
            Check(e=>e.PowerOk=false,Decision.DeferLowBattery);
            Check(e=>e.SpaceOk=false,Decision.DeferLowDiskSpace);
            Check(e=>e.WindowOpen=false,Decision.RequireMaintenance);
            Check(e=>e.SourceTrusted=false,Decision.BlockUntrustedSource);
            Check(e=>e.ArtifactVerified=false,Decision.BlockUntrustedSource);
            Check(e=>e.ProfileVerified=false,Decision.BlockUnknownInstaller);
            Check(e=>e.ScopeMatches=false,Decision.BlockScopeConflict);
            Check(e=>e.UpgradeVerified=false,Decision.BlockVersionConflict);
            Check(e=>e.Allowed=false,Decision.BlockPolicy);
            Check(e=>e.Visible=false,Decision.BlockInsufficientInformation);
            Check(e=>e.Version="Unknown",Decision.BlockInsufficientInformation);
            Check(e=>e.Digest="changed",Decision.BlockInsufficientInformation);
            Check(e=>e.Online=false,Decision.BlockInsufficientInformation);
            Check(e=>e.Scope="Machine",Decision.BlockInsufficientInformation);
            var plan=Fixture();
            if(Review.Assess(plan)!=Decision.AllowAutomatic)throw new Exception("Simulation");
            plan.Automatic=false;
            if(Review.Assess(plan)!=Decision.RequireConfirmation)throw new Exception("Consent");
            plan.Confirmed=true;
            var item=new Item{Id=plan.Package,Scope=plan.Scope,Version=plan.Target,Kind=plan.Technology};
            var restart=new Outcome(plan,3010,item);
            if(!restart.RestartRequired || !restart.Verified)throw new Exception("Reboot");
            var failure=new Outcome(plan,1603,item);
            if(failure.Verified || failure.ExitCode!=1603)throw new Exception("MSI");
            item.Version="1";
            if(new Outcome(plan,0,item).Verified)throw new Exception("False success");
            item.Version="2";item.Scope="Machine";
            if(new Outcome(plan,0,item).Verified)throw new Exception("Scope");
        }
    }
}
