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
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                if(History.Parse("invalid")!=null || History.Parse("2026-12-12T12:00:00.0000000Z\t2\t1\tchecked\tonline")==null)
                    throw new Exception("History validation");
                PrivateAlphaTests.Run();
                var now=DateTime.UtcNow;
                if(!Pause.Active("damaged",now) || !Pause.Active(now.AddHours(1).ToString("O"),now)
                    || Pause.Active(now.AddSeconds(-1).ToString("O"),now))throw new Exception("Pause");
                SafetyTests.Run();
                ReviewTests.Run();
                HistoryTests.Run();
                RenameTests.Run();
                QueueTests.Run();
                VendorMetadataTests.Run();
                InventoryTests.Run();
                ManualUpdateTests.Run();
                ManualUpdateTests.GuiAndScheduled();
                var x=new Item{Name="Äpfel",Available="2"};
                if(!Desktop.Matches(x,1)||Desktop.Matches(x,2)||!Desktop.Contains(x,"äpf"))throw new Exception("Filter");
                if(Automation.OwnAction("other","--scheduled","pilot") || Automation.OwnAction("pilot","--install","pilot"))throw new Exception("Task identity");
                var win=new Desktop { TestMode=true };
                if(win.Title!="Updatenheimer")throw new Exception("Window title");
                win.WindowStartupLocation=WindowStartupLocation.Manual;
                win.Left=-20000;
                win.ShowActivated=false;
                win.ShowInTaskbar=false;
                win.Show();
                PrivateAlphaTests.Gui(win);
                win.Arrange(new Rect(0,0,1080,690));
                win.UpdateLayout();
                if(win.ActualWidth<660)throw new Exception("Layout");
                var panel=(System.Windows.Controls.DockPanel)win.Content;
                var buttons=(System.Windows.Controls.WrapPanel)panel.Children[1];
                void Click(int index) => ((System.Windows.Controls.Button)buttons.Children[index]).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                bool language=Desktop.German;
                Click(6);
                if(Desktop.German==language)throw new Exception("Language");
                void Choose(Theme theme)
                {
                    var menu=((System.Windows.Controls.Button)buttons.Children[5]).ContextMenu;
                    var entry=(System.Windows.Controls.MenuItem)menu.Items[(int)theme];
                    entry.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.MenuItem.ClickEvent));
                }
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
                Click(6);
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
                var bitmap=new RenderTargetBitmap(1080,690,96,96,PixelFormats.Pbgra32);
                bitmap.Render(panel);
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using(var file=File.Create("out/layout.png"))encoder.Save(file);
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
