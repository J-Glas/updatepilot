using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.IO;
namespace Pilot
{
    internal static class Tests
    {
        internal static void Snapshot(FrameworkElement view,string name)
        {
            view.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            view.UpdateLayout();
            int w=(int)Math.Ceiling(view.ActualWidth+view.Margin.Left+view.Margin.Right);
            int h=(int)Math.Ceiling(view.ActualHeight+view.Margin.Top+view.Margin.Bottom);
            var visual=new DrawingVisual();
            using(var drawing=visual.RenderOpen())
            {
                var bounds=new Rect(0,0,w,h);
                drawing.DrawRectangle(Window.GetWindow(view).Background,null,bounds);
                var brush=new VisualBrush(view){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=bounds,Stretch=Stretch.Fill};
                drawing.DrawRectangle(brush,null,bounds);
            }
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var file=File.Create("out/"+name+".png"))encoder.Save(file);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                if(History.Parse("invalid")!=null || History.Parse("2026-12-12T12:00:00.0000000Z\t2\t1\tchecked\tonline")==null)
                    throw new Exception("History validation");
                var now=DateTime.UtcNow;
                if(!Pause.Active("damaged",now) || !Pause.Active(now.AddHours(1).ToString("O"),now)
                    || Pause.Active(now.AddSeconds(-1).ToString("O"),now))throw new Exception("Pause");
                var preferences=new Preferences{German=true,Theme=Theme.Dark,Feeds=false};
                if(Preferences.Parse(preferences.Encode()).Encode()!=preferences.Encode())throw new Exception("Options");
                try{Preferences.Parse(preferences.Encode()+"|approve");throw new Exception("Unexpected preference");}
                catch(InvalidDataException){}
                var record=History.UpdateLine(new ManualResult{Package="Private.Test",TargetVersion="23.4",State=UpdateState.Failed});
                if(History.Redact(record)!="Failed None  unverified" || History.Redact("broken")!=null)throw new Exception("Redaction");
                if(Automation.PreviewValue("1\\nOther")!="—" || Automation.PreviewValue(1)!="1" ||
                    Automation.PreviewValue(null)!="—")throw new Exception("Unsafe preview");
                SafetyTests.Run();
                ReviewTests.Run();
                QueueTests.Run();
                VendorMetadataTests.Run();
                InventoryTests.Run();
                ManualUpdateTests.Run();
                ManualUpdateTests.GuiAndScheduled();
                var x=new Item{Name="Äpfel",Available="2"};
                if(!Desktop.Matches(x,1)||Desktop.Matches(x,2)||!Desktop.Contains(x,"äpf"))throw new Exception("Filter");
                if(Automation.OwnAction("other","--scheduled","pilot") || Automation.OwnAction("pilot","--install","pilot"))throw new Exception("Task identity");
                var timing=System.Diagnostics.Stopwatch.StartNew();
                var win=new Desktop { TestMode=true };
                win.WindowStartupLocation=WindowStartupLocation.Manual;
                win.Left=-20000;
                win.ShowActivated=false;
                win.ShowInTaskbar=false;
                win.Show();
                win.Arrange(new Rect(0,0,1080,690));
                win.UpdateLayout();
                var windowMs=timing.ElapsedMilliseconds;
                var cached=Enumerable.Range(0,500).Select(i=>new Item{Name="Example "+i,Version="1.0",Source="Registry"}).ToList();
                timing.Restart();
                win.Display(cached);win.UpdateLayout();
                using(var current=System.Diagnostics.Process.GetCurrentProcess())
                    Console.WriteLine($"Synthetic WPF window {windowMs} ms, 500 cached rows {timing.ElapsedMilliseconds} ms, test process {current.WorkingSet64/1048576} MiB");
                if(win.ActualWidth<660)throw new Exception("Layout");
                var panel=(System.Windows.Controls.DockPanel)win.Content;
                if(ActivityPanel.Clock(TimeSpan.FromHours(25)+TimeSpan.FromSeconds(7))!="25:00:07")
                    throw new Exception("Elapsed clock");
                foreach(ScanStep step in Enum.GetValues(typeof(ScanStep)))
                    if(ActivityPanel.ScanLabel(step,true)==ActivityPanel.ScanLabel(step,false))throw new Exception("Scan language");
                bool language=Desktop.German;
                void Choose(Theme theme)=>win.ApplyPreferences(new Preferences{German=Desktop.German,Theme=theme});
                void Toggle()=>win.ApplyPreferences(new Preferences{German=!Desktop.German,Theme=Theme.Dark});
                Toggle();
                if(Desktop.German==language)throw new Exception("Language");
                if(Appearance.Parse("invalid")!=Theme.System || Appearance.Parse("Dark")!=Theme.Dark)
                    throw new Exception("Theme settings");
                Choose(Theme.System);
                win.RefreshTheme(false);
                var light=win.Background.ToString();
                win.RefreshTheme(true);
                if(!SystemParameters.HighContrast && win.Background.ToString()==light)throw new Exception("System theme");
                Choose(Theme.Light);
                win.RefreshTheme(true);
                if(win.Background.ToString()!=light)throw new Exception("Light override");
                Choose(Theme.Dark);
                win.RefreshTheme(false);
                if(!SystemParameters.HighContrast && win.Background.ToString()==light)throw new Exception("Dark override");
                var package=new Item{PackageId="Anomaly.OpenCode.Desktop"};
                if(!UpdateGuide.Steps(package,true).Contains("gesperrt") || UpdateGuide.Steps(package,false).Contains("winget upgrade"))throw new Exception("Desktop guide");
                package.PackageId="Other";
                if(UpdateGuide.Steps(package,false).Contains("winget upgrade"))throw new Exception("Unexpected command");
                Toggle();
                if(Desktop.German!=language)throw new Exception("Language restore");
                win.UpdateLayout();
                var fixture=new System.Collections.Generic.List<Item>{
                    new Item{PackageId="Google.Chrome.EXE",Name="Example Editor",Version="1.2",Available="1.3",Source="WinGet",Status="Running",Reason="A process matches this app. Wait for it to finish."},
                    new Item{Name="Example Browser",Version="2.1",Source="Registry",Status="Review"}
                };
                var snapshot=new Safety.Snapshot{RebootSignals=RebootSignal.Cbs|RebootSignal.WindowsUpdate};
                Safety.Evaluate(fixture,snapshot);
                if(fixture.Count(i=>Desktop.Matches(i,4))!=1 || !fixture[0].Label.Contains(language?"Neustart":"Restart")
                   || fixture[1].OnHold)throw new Exception("Only real candidates can be deferred");
                win.Display(fixture);
                if(!panel.Children.OfType<System.Windows.Controls.TextBlock>().Any(text=>
                    text.Text.Contains("CBS: RebootPending") && text.Text.Contains("Windows Update (RebootRequired)")))
                    throw new Exception("Restart banner does not show both signals");
                win.UpdateLayout();
                win.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                Snapshot(panel,"layout");
                var options=Preferences.Create(win,new Preferences{Theme=Theme.Dark},_=>throw new Exception("Unexpected save"));
                options.WindowStartupLocation=WindowStartupLocation.Manual;options.Left=-20000;
                options.ShowInTaskbar=false;options.ShowActivated=false;
                options.Show();options.UpdateLayout();
                var settingsRoot=(System.Windows.Controls.DockPanel)options.Content;
                var settingsPanel=(System.Windows.Controls.StackPanel)((System.Windows.Controls.ScrollViewer)settingsRoot.Children[1]).Content;
                var choices=settingsPanel.Children.OfType<System.Windows.Controls.Border>()
                    .SelectMany(c=>((System.Windows.Controls.StackPanel)c.Child).Children.OfType<System.Windows.Controls.DockPanel>())
                    .SelectMany(r=>r.Children.OfType<System.Windows.Controls.ListBox>()).ToArray();
                if(choices.Length!=4 || choices[1].SelectedIndex!=2 || choices.Any(c=>c.SelectedIndex<0))
                    throw new Exception("Settings selections");
                Snapshot(settingsRoot,"settings");
                options.Close();
                var sample=new System.Collections.Generic.List<Item>{
                    new Item{Name="Example Studio",Version="1.8.0",Available="1.9.0",Source="Registry",Status="Running",
                        Reason="Finish your work and exit the app before updating.",ReasonDe="Arbeit abschließen und die App vor dem Update beenden."},
                    new Item{Name="Photo Library",Version="4.3",Available="4.5",Source="Store",Status="Review"},
                    new Item{Name="Calendar",Version="2.1.0",Source="MSIX"},
                    new Item{Name="Document Viewer",Version="10.0",Source="Registry"},
                    new Item{Name="Notes",Version="3.15",Source="Store"},
                    new Item{Name="Project Tools",Version="7.0",Source="Registry"},
                    new Item{Name="Sound Recorder",Version="5.6",Source="Store"}
                };
                win.Display(sample);
                Snapshot(panel,"inventory");
                Choose(Theme.Light);win.Display(sample);Snapshot(panel,"light");
                win.Display(fixture);
                foreach(bool de in new[]{true,false})
                {
                    if(Desktop.German!=de)Toggle();
                    win.Width=660;win.Height=520;
                    win.UpdateLayout();
                    var grid=panel.Children.OfType<System.Windows.Controls.DataGrid>().Single();
                    Snapshot(panel,de?"compact-de":"compact-en");
                    if(grid.ActualHeight<65 || string.IsNullOrEmpty(System.Windows.Automation.AutomationProperties.GetName(grid)))
                        throw new Exception("Compact inventory accessibility "+grid.ActualHeight);
                }
                if(Desktop.German!=language)Toggle();
                snapshot.RebootSignals=RebootSignal.None;
                Safety.Evaluate(fixture,snapshot);
                if(fixture.Any(i=>i.OnHold || i.RestartPending))throw new Exception("Stale restart warning");
                win.Close();
                Console.WriteLine("PASS themes, update guides, rechecks, outcomes, safety, inventory, filters and window layout");
                Console.WriteLine("PASS fake WinGet manual updates, GUI safety, scheduled scan only and bilingual states");
                if(args.Contains("--live")){
                    LiveWindow.Verify();
                    if(!Automation.Preview(false).Contains("SafeUpdates"))return 1;
                    var list=Program.Scan(true,w=>Console.WriteLine("Warning "+w));
                    Console.WriteLine($"Entries {list.Count}, updates {list.Count(i=>Desktop.Matches(i,1))}, on hold {list.Count(i=>i.OnHold)}, restart pending {list.Any(i=>i.RestartPending)}");
                    if(args.Contains("--feeds")){
                        bool failed=false;
                        VendorMetadata.Check(list,w=>{failed=true; Console.WriteLine("Feed warning "+w);});
                        if(failed)return 1;
                        Console.WriteLine("PASS public feeds");
                    }
                    if(list.Count==0 || list.Any(i=>string.IsNullOrEmpty(i.Reason)))return 1;
                }
                return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
