using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pilot
{
    internal sealed class WindowsManualWinGet : IManualWinGet
    {
        public ManualInspection Inspect()
        {
            bool complete=true;
            var items=Inventory.Scan(false,_=>complete=false,out var cli);
            var inspection=new ManualInspection{Items=items,InventoryComplete=complete,Cli=cli};
            try
            {
                if(string.IsNullOrEmpty(cli)){inspection.SourceUnavailable=true;return inspection;}
                inspection.SourceTrusted=Inventory.TrustedWinGet(cli);
                if(inspection.SourceTrusted)Inventory.ParseDetails(Inventory.ReadUpdates(cli),items);
            }
            catch(Exception){inspection.SourceUnavailable=true;}
            return inspection;
        }

        static bool PolicyAllows()
        {
            using(var identity=WindowsIdentity.GetCurrent())
                if(new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))return false;
            if(Pause.Current())return false;
            using(var policy=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\AppInstaller"))
                foreach(string key in new[]{"EnableAppInstaller","EnableDefaultSource","EnableWindowsPackageManagerCommandLineInterfaces"})
                {
                    var value=policy?.GetValue(key);
                    if(value!=null && !object.Equals(value,1))return false;
                }
            return true;
        }

        static bool SpaceAvailable(Item item,long minimum)
        {
            if(string.IsNullOrWhiteSpace(item.Path) || !Path.IsPathRooted(item.Path))return false;
            foreach(string path in new[]{Environment.SystemDirectory,Path.GetTempPath(),item.Path})
            {
                var drive=new DriveInfo(Path.GetPathRoot(path));
                if(drive.DriveType!=DriveType.Fixed || drive.AvailableFreeSpace<minimum)return false;
            }
            return true;
        }

        public ManualConditions Conditions(Item item,ManualProfile profile)
        {
            var conditions=new ManualConditions();
            if(profile!=null)
            {
                var type=Type.GetType("Windows.Networking.Connectivity.NetworkInformation, Windows.Networking.Connectivity, ContentType=WindowsRuntime",true);
                dynamic connection=type.GetMethod("GetInternetConnectionProfile").Invoke(null,null);
                if(connection!=null)
                {
                    conditions.Online=connection.GetNetworkConnectivityLevel().ToString()=="InternetAccess";
                    dynamic cost=connection.GetConnectionCost();
                    conditions.Metered=cost.NetworkCostType.ToString()!="Unrestricted" || cost.Roaming || cost.OverDataLimit;
                }
                var power=SystemInformation.PowerStatus;
                conditions.PowerOk=power.PowerLineStatus==PowerLineStatus.Online ||
                    power.PowerLineStatus==PowerLineStatus.Offline && power.BatteryLifePercent>=0.4;
                conditions.SpaceOk=SpaceAvailable(item,profile.MinimumFreeBytes);
                conditions.PolicyAllowed=PolicyAllows();
            }
            conditions.Activity=Safety.Capture();
            return conditions;
        }

        public bool Verify(ManualInspection inspection,ManualProfile profile,Action<UpdateState> progress,CancellationToken cancel)
        {
            if(profile.Delegated)
                inspection.ManifestHash=ReviewedPackages.Inspect(inspection.Cli,profile,cancel);
            else if(!profile.VerifyArtifact(inspection.Cli,progress,cancel))return false;
            return (!profile.Delegated || inspection.ManifestHash!=null) && Inventory.TrustedWinGet(inspection.Cli);
        }

        public int Upgrade(ManualInspection inspection,ManualProfile profile)
        {
            var start=new ProcessStartInfo(inspection.Cli,profile.Arguments){
                WorkingDirectory=Path.GetDirectoryName(inspection.Cli),UseShellExecute=false,CreateNoWindow=profile.Silent
            };
            using(var child=Process.Start(start))
            {
                child.WaitForExit();
                return child.ExitCode;
            }
        }

        public IReadOnlyList<Item> Reinventory()
        {
            bool complete=true;
            var items=Inventory.Scan(false,_=>complete=false);
            if(!complete)throw new InvalidDataException();
            return items;
        }
    }
}
