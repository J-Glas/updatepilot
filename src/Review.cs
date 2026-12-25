using System;
using System.Collections.Generic;
using System.Linq;

namespace Pilot
{
    internal enum Decision
    {
        AllowAutomatic, AllowManual, DeferRunning, DeferDependency, DeferBusy, DeferRebootPending,
        DeferMeteredNetwork, DeferLowBattery, DeferLowDiskSpace, RequireConfirmation, RequireMaintenance,
        BlockUntrustedSource, BlockUnknownInstaller, BlockScopeConflict, BlockVersionConflict,
        BlockPolicy, BlockInsufficientInformation
    }

    // Only an independent verifier can supply positive evidence. A missing check denies approval.
    internal sealed class Evidence
    {
        public string Package {get;set;}
        public string Version {get;set;}
        public string Target {get;set;}
        public string Scope {get;set;}
        public string Technology {get;set;}
        public string Digest {get;set;}
        public bool SourceTrusted {get;set;}
        public bool ProfileVerified {get;set;}
        public bool WinGetHashRequired {get;set;}
        public bool ArtifactVerified {get;set;}
        public bool ScopeMatches {get;set;}
        public bool UpgradeVerified {get;set;}
        public bool Allowed {get;set;}
        public bool Visible {get;set;}
        public bool Running {get;set;}
        public bool Dependency {get;set;}
        public bool Idle {get;set;}
        public bool Restart {get;set;}
        public bool Online {get;set;}
        public bool Metered {get;set;}
        public bool PowerOk {get;set;}
        public bool SpaceOk {get;set;}
        public bool WindowOpen {get;set;}
        public bool Automatic {get;set;}
        public bool Confirmed {get;set;}
    }

    internal static class Review
    {
        internal static Decision Assess(Evidence e)
        {
            if(e==null || !e.Visible || !e.Online ||
               new[]{e.Package,e.Version,e.Target,e.Scope,e.Technology,e.Digest}.Any(x=>
                   string.IsNullOrWhiteSpace(x) || x.Equals("Unknown",StringComparison.OrdinalIgnoreCase)))
                return Decision.BlockInsufficientInformation;
            if(!e.SourceTrusted || (!e.ArtifactVerified && !e.WinGetHashRequired))return Decision.BlockUntrustedSource;
            if(!e.ScopeMatches)return Decision.BlockScopeConflict;
            if(!e.UpgradeVerified || e.Version==e.Target)return Decision.BlockVersionConflict;
            if(!e.ProfileVerified)return Decision.BlockUnknownInstaller;
            var restriction=CheckRestrictions(e);
            if(restriction.HasValue)return restriction.Value;
            if(e.Automatic)return Decision.AllowAutomatic;
            return e.Confirmed ? Decision.AllowManual : Decision.RequireConfirmation;
        }

        internal static Decision? CheckRestrictions(Evidence e)
        {
            if(!e.Allowed)return Decision.BlockPolicy;
            if(e.Running)return Decision.DeferRunning;
            if(e.Dependency)return Decision.DeferDependency;
            if(e.Restart)return Decision.DeferRebootPending;
            if(!e.Idle)return Decision.DeferBusy;
            if(e.Metered)return Decision.DeferMeteredNetwork;
            if(!e.PowerOk)return Decision.DeferLowBattery;
            if(!e.SpaceOk)return Decision.DeferLowDiskSpace;
            if(!e.WindowOpen)return Decision.RequireMaintenance;
            return null;
        }

        internal static Decision Recheck(Evidence original,Evidence current)
        {
            var first=Assess(original);
            if(first!=Decision.AllowAutomatic && first!=Decision.AllowManual)return first;
            if(current==null || original.Package!=current.Package || original.Version!=current.Version ||
               original.Target!=current.Target || original.Scope!=current.Scope ||
               original.Technology!=current.Technology || original.Digest!=current.Digest ||
               original.WinGetHashRequired!=current.WinGetHashRequired || original.Automatic!=current.Automatic)return Decision.BlockInsufficientInformation;
            return Assess(current);
        }
    }

    internal sealed class Outcome
    {
        public int ExitCode {get;}
        public bool RestartRequired => ExitCode==3010;
        public bool Verified {get;}
        public string Reason {get;}

        public Outcome(Evidence plan,int exitCode,Item observed)
        {
            ExitCode=exitCode;
            var decision=Review.Assess(plan);
            Verified=(decision==Decision.AllowManual || decision==Decision.AllowAutomatic)
                && (exitCode==0 || RestartRequired) && observed!=null && observed.Id==plan.Package
                && observed.Scope==plan.Scope && observed.Version==plan.Target && observed.Kind==plan.Technology;
            Reason=exitCode==1603 ? "MSI installation failed. Inspect the installer log for the cause." :
                exitCode!=0 && !RestartRequired ? "Installer failed." :
                Verified ? "Installed version verified." : "Installation could not be verified.";
        }
    }
}
