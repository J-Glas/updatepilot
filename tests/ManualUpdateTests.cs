using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Pilot
{
    internal static class ManualUpdateTests
    {
        sealed class FakeWinGet : IManualWinGet
        {
            internal ManualInspection Inspection=new ManualInspection{SourceTrusted=true,InventoryComplete=true};
            internal ManualConditions Host=new ManualConditions{Online=true,PowerOk=true,SpaceOk=true,PolicyAllowed=true,
                Activity=new Safety.Snapshot()};
            internal IReadOnlyList<Item> Installed;
            internal bool Artifact=true;
            internal int ExitCode, Calls, Inspections, Reinventories, Verifications;
            internal string Arguments;
            internal Action BeforeVerify;

            internal FakeWinGet(Item selected)
            {
                Inspection.Items=new[]{selected};
                Installed=new[]{Candidate("2")};
                Host.Activity.AddProcess(new Safety.Activity{Id=1,Name="unrelated.exe"});
            }

            public ManualInspection Inspect(){Inspections++;return Inspection;}
            public ManualConditions Conditions(Item item,ManualProfile profile)=>Host;
            public bool Verify(ManualInspection inspection,ManualProfile profile,Action<UpdateState> progress,CancellationToken cancel)
            {
                Verifications++;
                if(profile.Delegated)inspection.ManifestHash=new string('A',64);
                progress(UpdateState.Downloading);
                BeforeVerify?.Invoke();
                return Artifact;
            }
            public int Upgrade(ManualInspection inspection,ManualProfile profile)
            {Calls++;Arguments=profile.Arguments;return ExitCode;}
            public IReadOnlyList<Item> Reinventory(){Reinventories++;return Installed;}
        }

        static Item Candidate(string version="1",string scope="User") => new Item {
            Id="test registration",Name="Test Editor",PackageId="example.editor",Scope=scope,Kind="MSI",
            Publisher="Test Publisher",Source="Registry",Version=version,Available="2",WinGetCandidate=true,
            Path=@"C:\Programs\Test Editor"
        };

        static ManualProfile Profile(string scope="User",bool allUsers=false,string package="Example.Editor",string process="EditorHost",
            bool silent=true) => new ManualProfile(package,"2",scope,"MSI",new string('0',64),"Test Publisher",
            "test registration","test registration","x64",new[]{process},1024,silent,allUsers,false,(_,__,___)=>false);

        static void Expect(bool check,string message){if(!check)throw new Exception("Manual update: "+message);}

        static ManualResult Execute(Item item,FakeWinGet winget,Func<ManualProfile,bool> confirm=null,
            Action<UpdateState> progress=null,CancellationToken cancel=default,ManualProfile profile=null) =>
            new ManualUpdates(winget,new[]{profile??Profile()}).Run(item,confirm??(_=>true),progress??(_=>{}),cancel);

        static void RunningIsDeferred()
        {
            foreach(var activity in new[]{
                new Safety.Activity{Id=2,Name="OPENcode.exe"},
                new Safety.Activity{Id=3,Name="ElEcTrOn.exe",Parent=2,Path=@"c:\programs\TEST EDITOR\background\electron.exe"},
                new Safety.Activity{Id=4,Name="ollama app.EXE"}})
            {
                var item=Candidate();
                item.PackageId=activity.Id==4?"Ollama.Ollama":"Anomaly.OpenCode.Desktop";
                var fake=new FakeWinGet(item);
                fake.Host.Activity.Processes.Add(activity);
                var result=Execute(item,fake,_=>throw new Exception("Unexpected confirmation"),
                    profile:Profile(package:item.PackageId));
                Expect(result.State==UpdateState.Deferred && result.Decision==Decision.DeferRunning &&
                    fake.Calls==0 && fake.Host.Activity.Processes.Contains(activity),"running process was not preserved");
            }
        }

        static void OutcomesAndExactArguments()
        {
            var item=Candidate();
            var fake=new FakeWinGet(item);
            var states=new List<UpdateState>();
            var completed=Execute(item,fake,progress:states.Add);
            Expect(completed.State==UpdateState.Completed && completed.Verified && completed.ObservedVersion=="2" &&
                completed.ExitCode==0 && fake.Calls==1 && fake.Inspections==2 && fake.Verifications==2 &&
                fake.Reinventories==1,"exact upgrade and unrelated pathless process");
            Expect(fake.Arguments=="upgrade --id Example.Editor --exact --source winget --version 2 --scope user "+
                "--architecture x64 --installer-type msi --skip-dependencies --silent --disable-interactivity","fixed user arguments");
            Expect(states.IndexOf(UpdateState.Inspecting)>0 && states.Contains(UpdateState.SafetyCheck) &&
                states.IndexOf(UpdateState.AwaitingConsent)>states.IndexOf(UpdateState.Verifying) &&
                states.IndexOf(UpdateState.Rechecking)>states.IndexOf(UpdateState.AwaitingConsent) &&
                states.IndexOf(UpdateState.Installing)>states.IndexOf(UpdateState.Rechecking),"progress follows approval");
            int install=states.IndexOf(UpdateState.Installing);
            Expect(states.Contains(UpdateState.Downloading) && states.Contains(UpdateState.Verifying) &&
                install>states.IndexOf(UpdateState.Checking) && states.IndexOf(UpdateState.VerifyingInstallation)>install,"real queue phases");
            try{Profile("Machine",true);throw new Exception("ALLUSERS scope leak");}
            catch(ArgumentException){}
            var machine=Profile("Machine",true,package:"ArtCraft.WordCraft",silent:false);
            Expect(machine.Arguments.Contains("--scope machine") && machine.Arguments.Contains("--interactive --custom ALLUSERS=1") &&
                !machine.Arguments.Contains("--silent") && !Profile("Machine").Arguments.Contains("ALLUSERS"),"profile-only scope and switches");
            try{Profile(package:"Example.Editor --all");throw new Exception("Injection accepted");}
            catch(ArgumentException){}

            fake=new FakeWinGet(item){Installed=new[]{Candidate()}};
            var falseSuccess=Execute(item,fake);
            Expect(falseSuccess.State==UpdateState.Failed && falseSuccess.Detail==UpdateDetail.NotVerified &&
                !falseSuccess.Verified && falseSuccess.ObservedVersion=="1" && fake.Calls==1,"misleading exit zero");
            fake=new FakeWinGet(item){ExitCode=1603};
            var msi=Execute(item,fake);
            Expect(msi.State==UpdateState.Failed && msi.Detail==UpdateDetail.MsiFailure &&
                !msi.Verified && msi.ExitCode==1603 && fake.Calls==1,"1603 not retried or mistaken for scope");
            fake=new FakeWinGet(item){ExitCode=3010};
            var restart=Execute(item,fake);
            Expect(restart.State==UpdateState.RestartRequired && restart.Verified && restart.ExitCode==3010,"3010 verified");
            fake.Installed=new[]{Candidate()};
            restart=Execute(item,fake);
            Expect(restart.State==UpdateState.RestartRequired && !restart.Verified &&
                restart.Detail==UpdateDetail.NotVerified,"3010 without version confirmation");
            fake=new FakeWinGet(item){ExitCode=unchecked((int)0x8A150045)};
            Expect(Execute(item,fake).Detail==UpdateDetail.SourceUnavailable && fake.Calls==1,"source failure not retried");
            fake=new FakeWinGet(item){ExitCode=unchecked((int)0x8A15002B)};
            Expect(Execute(item,fake).State==UpdateState.AlreadyUpToDate,"already current confirmed by inventory");
            fake.Installed=new[]{Candidate()};
            Expect(Execute(item,fake).State==UpdateState.Failed,"not applicable is not proof of version");
            fake=new FakeWinGet(item){Installed=new[]{Candidate("2","Machine")}};
            Expect(Execute(item,fake).Detail==UpdateDetail.ScopeMismatch,"wrong scope after handoff");
            Expect(History.ParseUpdate(History.UpdateLine(completed),false).Contains("Example.Editor") &&
                History.ParseUpdate(History.UpdateLine(restart),true).Contains("3010") &&
                History.ParseUpdate("not a record",false)==null,"bounded history format");
        }

        static void RechecksAndConsent()
        {
            var item=Candidate();
            void Deferred(Action<FakeWinGet> change,Decision decision)
            {
                var fake=new FakeWinGet(item);
                var result=Execute(item,fake,_=>{change(fake);return true;});
                Expect(fake.Calls==0 && result.Decision==decision,"final safety recheck: "+decision);
            }
            Deferred(f=>f.Host.Activity.Processes.Add(new Safety.Activity{Name="editorHOST.exe"}),Decision.DeferRunning);
            foreach(var signal in new[]{RebootSignal.Cbs,RebootSignal.WindowsUpdate})
            {
                var rebootFake=new FakeWinGet(item);
                var result=Execute(item,rebootFake,_=>{rebootFake.Host.Activity.RebootSignals=signal;return true;});
                string key=signal==RebootSignal.Cbs?"RebootPending":"RebootRequired";
                Expect(result.State==UpdateState.Deferred && result.Decision==Decision.DeferRebootPending &&
                    result.RebootSignals==signal && rebootFake.Calls==0 &&
                    UpdateText.Result(result,false).Contains(key) && UpdateText.Result(result,true).Contains(key) &&
                    History.ParseUpdate(History.UpdateLine(result),false).Contains(key),"named restart signal after confirmation: "+signal);
            }
            Deferred(f=>f.Host.Metered=true,Decision.DeferMeteredNetwork);
            Deferred(f=>f.Host.SpaceOk=false,Decision.DeferLowDiskSpace);
            Deferred(f=>f.Host.PowerOk=false,Decision.DeferLowBattery);
            Deferred(f=>f.Host.Online=false,Decision.BlockInsufficientInformation);
            Deferred(f=>f.Host.PolicyAllowed=false,Decision.BlockPolicy);
            Deferred(f=>f.Host.Activity.Partial=true,Decision.BlockInsufficientInformation);
            Deferred(f=>f.Inspection.SourceTrusted=false,Decision.BlockUntrustedSource);
            Deferred(f=>f.Inspection.SourceUnavailable=true,Decision.BlockUntrustedSource);
            Deferred(f=>f.Artifact=false,Decision.BlockUntrustedSource);
            Deferred(f=>f.Inspection.Items=new[]{Candidate(scope:"Machine")},Decision.BlockScopeConflict);
            var wordCraft=Candidate(scope:"Machine");
            wordCraft.PackageId="ArtCraft.WordCraft";
            var wordCraftRunner=new FakeWinGet(wordCraft);
            Expect(Execute(wordCraft,wordCraftRunner,profile:Profile("Machine",package:wordCraft.PackageId)).Decision==
                Decision.BlockScopeConflict && wordCraftRunner.Calls==0,"existing per-package MSI scope protection");
            wordCraftRunner.ExitCode=1603;
            var failure=Execute(wordCraft,wordCraftRunner,profile:Profile("Machine",true,wordCraft.PackageId));
            Expect(failure.Detail==UpdateDetail.MsiFailure && !failure.Verified &&
                History.UpdateLine(failure).Contains("1603"),"B preserve actual MSI result");
            var unknown=Candidate("Unknown");
            var runner=new FakeWinGet(unknown);
            Expect(Execute(unknown,runner).Detail==UpdateDetail.UnknownVersion && runner.Calls==0,"unknown version");
            runner=new FakeWinGet(item);
            Expect(new ManualUpdates(runner,Array.Empty<ManualProfile>()).Run(item,_=>true,_=>{},default).Decision==
                Decision.BlockUnknownInstaller && runner.Calls==0 && runner.Inspections==0,"no reviewed profile");
            Expect(Execute(item,runner,_=>false).State==UpdateState.Cancelled && runner.Calls==0,"declined confirmation");
            using(var cancel=new CancellationTokenSource())
            {
                runner.BeforeVerify=cancel.Cancel;
                Expect(Execute(item,runner,cancel:cancel.Token).State==UpdateState.Cancelled && runner.Calls==0,"safe cancellation");
            }
        }

        internal static void GuiAndScheduled()
        {
            var item=Candidate();
            var fake=new FakeWinGet(item);
            fake.Host.Activity.Processes.Add(new Safety.Activity{Name="EditorHost.exe"});
            var desktop=new Desktop(new ManualUpdates(fake,new[]{Profile()}))
            {
                TestMode=true,WindowStartupLocation=WindowStartupLocation.Manual,
                Left=-20000,ShowActivated=false,ShowInTaskbar=false
            };
            desktop.Show();
            var advisory=new Item{Name="Vendor advisory",Version="1.0.0"};
            VendorMetadata.Suggest(advisory,new Version(1,1,0),"Vendor");
            var trayApp=Candidate("1.19.0","Machine");
            trayApp.PackageId=ReviewedPackages.Local;trayApp.Status="Running";
            desktop.Display(new List<Item>{advisory});
            Expect(advisory.HasUpdate && desktop.SelectedUpdates()==null,"vendor advisory entered the WinGet queue");
            var root=(DockPanel)desktop.Content;
            var grid=root.Children.OfType<DataGrid>().Single();
            var footer=(DockPanel)root.Children.OfType<Border>().Single(b=>System.Windows.Automation.AutomationProperties.GetAutomationId(b)=="SelectionDetails").Child;
            var actions=footer.Children.OfType<StackPanel>().Single().Children.OfType<Button>().ToArray();
            Expect(!actions[0].IsEnabled && actions[1].Visibility==Visibility.Visible,"vendor advisory guide is not available");
            desktop.Display(new List<Item>{trayApp});
            Expect(!actions[0].IsEnabled,"running LocalSend button");
            trayApp.Status="Review";
            desktop.Display(new List<Item>{trayApp});
            Expect(actions[0].IsEnabled,"LocalSend button after rescan");
            var noUpdate=new Item{Name="No available update"};
            desktop.Display(new List<Item>{item,noUpdate});
            grid.SelectedItem=noUpdate;
            grid.SelectedItems.Add(item);
            Expect(grid.SelectedItem==noUpdate && actions[0].IsEnabled &&
                actions[1].Visibility==Visibility.Collapsed,"mixed selection shows a guide for a row with no update");
            desktop.Display(new List<Item>{item});
            var queue=desktop.SelectedUpdates();
            Expect(queue!=null && queue.RunItem(0,_=>true,_=>{},default).Decision==Decision.DeferRunning &&
                fake.Calls==0,"GUI route bypassed safety");
            TimedQueue(desktop);
            desktop.Close();
            int scheduled=0;
            int Schedule()=>MonitorJob.Run(()=>false,_=>new List<Item>{item},
                (entries,updates,partial)=>{if(entries==1 && updates==1 && !partial)scheduled++;});
            Expect(Program.Dispatch(new[]{"--install","Example.Editor"},()=>9,Schedule)==3 && scheduled==0,
                "CLI unexpectedly accepted installer arguments");
            Expect(Program.Dispatch(new[]{"--scheduled"},()=>9,Schedule)==0 && scheduled==1 && fake.Calls==0,
                "scheduled action must remain a scan");
        }

        static void TimedQueue(Window owner)
        {
            var app=Candidate();
            var fake=new FakeWinGet(app){Artifact=false};
            var engine=new ManualUpdates(fake,new[]{Profile()});
            var frame=new System.Windows.Threading.DispatcherFrame();
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var release=new System.Threading.ManualResetEventSlim();
            fake.BeforeVerify=()=>release.Wait(TimeSpan.FromSeconds(8));
            ManualResult recorded=null;
            var queue=new ManualQueue(owner,new[]{app},engine,r=>recorded=r){
                WindowStartupLocation=WindowStartupLocation.Manual,Left=-20000,ShowActivated=false,ShowInTaskbar=false};
            var panel=(DockPanel)queue.Content;
            var activity=panel.Children.OfType<ActivityPanel>().Single();
            var progress=panel.Children.OfType<ProgressBar>().Single();
            var log=(ListBox)panel.Children.OfType<Expander>().Single().Content;
            bool advanced=false;
            var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
            timer.Tick+=(_,e)=>{
                if(!advanced && log.Items.Count>0 && activity.Elapsed.TotalSeconds>=1 &&
                    !activity.Detail.Text.Contains("00:00:00"))
                {
                    advanced=true;
                    Tests.Snapshot(panel,"active");
                    release.Set();
                }
                if(progress.Value==1 && activity.Heading.Text.Contains(Desktop.German?"beendet":"finished") ||
                    watch.Elapsed.TotalSeconds>12)frame.Continue=false;
            };
            queue.Show();timer.Start();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            timer.Stop();release.Set();
            Expect(advanced && recorded!=null && recorded.State==UpdateState.Failed && fake.Calls==0 &&
                progress.Value==1 && log.Items.Count>=5,"live queue clock and failure log");
            Expect(UpdateText.Result(recorded,false).Contains("Duration ") && UpdateText.Result(recorded,true).Contains("Dauer "),"duration language");
            Tests.Snapshot(panel,"queue");
            queue.Close();release.Dispose();
        }

        static void MachineLocalSend()
        {
            var app=Candidate("1.19.0","Machine");
            app.Id="Machine/Registry64/"+ReviewedPackages.LocalKey;
            app.PackageId=ReviewedPackages.Local;app.Publisher="Tien Do Nam";app.Kind="inno";
            app.Available="1.19.1";
            var fake=new FakeWinGet(app);
            var engine=new ManualUpdates(fake,Array.Empty<ManualProfile>(),true);
            var process=new Safety.Activity{Id=9,Name="localsend_app.exe"};
            fake.Host.Activity.AddProcess(process);
            Safety.Evaluate(new List<Item>{app},fake.Host.Activity);
            Expect(app.Status=="Running" && app.Reason.Contains("system tray") && app.ReasonDe.Contains("Infobereich"),"tray guidance");
            Expect(engine.Run(app,p=>throw new Exception("running"),_=>{},default).Decision==Decision.DeferRunning &&
                fake.Calls==0,"LocalSend in tray");
            fake.Host.Activity.Processes.Remove(process);
            var other=new Item{Source="Registry",Id="User/Registry64/"+ReviewedPackages.LocalKey,Scope="User"};
            fake.Inspection.Items=new[]{app,other};
            Expect(engine.Run(app,p=>true,_=>{},default).Decision==Decision.BlockScopeConflict && fake.Calls==0,"two scopes");
            fake.Inspection.Items=new[]{app};
            fake.Installed=new[]{new Item{Source="Registry",Id=app.Id,Scope="Machine",Publisher=app.Publisher,
                Kind="inno",Version=app.Available}};
            Expect(engine.Run(app,p=>false,_=>{},default).State==UpdateState.Cancelled && fake.Calls==0,"machine consent");
            Expect(engine.Run(app,p=>p.Scope=="Machine",_=>{},default).Verified && fake.Calls==1,"machine confirmation");
            Expect(fake.Arguments.Contains("--scope machine --architecture x64 --installer-type inno") &&
                fake.Arguments.Contains("--override ") && fake.Arguments.Contains("/ALLUSERS") &&
                !fake.Arguments.Contains("/CURRENTUSER") && !fake.Arguments.Contains("/FORCECLOSEAPPLICATIONS") &&
                fake.Arguments.Contains("/NOCLOSEAPPLICATIONS") && fake.Arguments.Contains("/NORESTART "),"machine flags");
            app.Scope="User";
            Expect(ReviewedPackages.Resolve(app)==null,"scope and key disagree");
            app.Scope="Machine";app.PackageId=ReviewedPackages.Code;app.Id="Machine/Registry64/"+ReviewedPackages.CodeKey;
            app.Kind="portable";app.Publisher="OpenCode";
            Expect(ReviewedPackages.Resolve(app)==null,"OpenCode remains user only");
        }

        internal static void Run()
        {
            foreach(bool local in new[]{true,false})
            {
                var app=Candidate("1.2.3");
                app.PackageId=local?ReviewedPackages.Local:ReviewedPackages.Code;
                app.Id="User/Registry64/"+(local?ReviewedPackages.LocalKey:ReviewedPackages.CodeKey);
                app.Kind=local?"inno":"portable";
                app.Publisher=local?"Tien Do Nam":"OpenCode";
                app.Available="1.3.0";
                var fake=new FakeWinGet(app);
                var after=new Item{Source="Registry",Id=app.Id,Kind=app.Kind,Publisher=app.Publisher,Scope="User",Version=app.Available};
                fake.Installed=new[]{after};
                var engine=new ManualUpdates(fake,Array.Empty<ManualProfile>(),true);
                Expect(engine.Run(app,p=>false,_=>{},default).State==UpdateState.Cancelled && fake.Calls==0,"consent");
                Expect(engine.Run(app,p=>true,_=>{},default).Verified && fake.Calls==1,"catalog handoff");
                Expect(fake.Arguments.Contains("--version 1.3.0 --scope user") &&
                    (!local || fake.Arguments.Contains("/CURRENTUSER") && !fake.Arguments.Contains("/ALLUSERS") && fake.Arguments.Contains("/NOCLOSEAPPLICATIONS") && !fake.Arguments.Contains("/FORCECLOSEAPPLICATIONS")),"switches");
                app.Available="1.2.2";
                Expect(ReviewedPackages.Resolve(app)==null,"downgrade");
                app.Available="1.4.0";
                Expect(ReviewedPackages.Resolve(app)!=null,"next release");
                app.Publisher="Other";
                Expect(ReviewedPackages.Resolve(app)==null,"publisher drift");
            }
            MachineLocalSend();
            RunningIsDeferred();
            OutcomesAndExactArguments();
            RechecksAndConsent();
            foreach(UpdateState state in Enum.GetValues(typeof(UpdateState)))
            {
                string en=UpdateText.Label(state,false), de=UpdateText.Label(state,true);
                Expect(en!=de && en[0]==de[0] && !char.IsLetterOrDigit(en[0]),"localized icon and text: "+state);
            }
            foreach(Decision decision in Enum.GetValues(typeof(Decision)))
                Expect(UpdateText.Explanation(decision,false)!=UpdateText.Explanation(decision,true),"localized explanation: "+decision);
            Expect(UpdateText.Warning(UpdateState.Failed) && UpdateText.Warning(UpdateState.Deferred) &&
                UpdateText.Warning(UpdateState.RestartRequired) && !UpdateText.Warning(UpdateState.Completed),"orange and blue status classes");
        }
    }
}
