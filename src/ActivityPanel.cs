using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pilot
{
    internal enum ScanStep { Registry, Packages, WinGet, Folder, Feeds, Safety, History }

    // Only the phase is a live region. A ticking clock must not interrupt a screen reader.
    internal sealed class ActivityPanel : StackPanel
    {
        internal readonly TextBlock Heading=new TextBlock{FontSize=19,FontWeight=FontWeights.SemiBold,
            TextWrapping=TextWrapping.Wrap};
        internal readonly TextBlock Detail=new TextBlock{Margin=new Thickness(0,3,0,0),FontSize=13,
            TextWrapping=TextWrapping.Wrap};
        readonly Stopwatch total=new Stopwatch(),phase=new Stopwatch();
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
        bool german;
        internal TimeSpan Elapsed=>total.Elapsed;
        internal ActivityPanel()
        {
            Children.Add(Heading);Children.Add(Detail);
            AutomationProperties.SetLiveSetting(Heading,AutomationLiveSetting.Polite);
            timer.Tick+=(_,e)=>Tick();
            Unloaded+=(_,e)=>timer.Stop();
            Loaded+=(_,e)=>{if(total.IsRunning)timer.Start();};
        }

        internal static string Clock(TimeSpan time)=>
            ((long)time.TotalHours).ToString("00")+":"+time.Minutes.ToString("00")+":"+time.Seconds.ToString("00");

        void Tick()
        {
            Detail.Text=(german?"Gesamt  ":"Elapsed  ")+Clock(total.Elapsed)+
                (german?"     ·     Schritt  ":"     ·     This step  ")+Clock(phase.Elapsed);
        }
        internal void Begin(string title,bool de)
        {
            german=de;total.Restart();timer.Start();Step(title);
        }
        internal void Step(string title)
        {
            Heading.Text=title;phase.Restart();Tick();
            if(UIElementAutomationPeer.FromElement(Heading) is AutomationPeer peer)
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        internal void End(string title,string detail)
        {
            timer.Stop();phase.Stop();total.Stop();
            Heading.Text=title;Detail.Text=detail;
        }
        internal static string ScanLabel(ScanStep step,bool de)
        {
            switch(step)
            {
                case ScanStep.Registry:return de?"Installierte Programme lesen":"Reading installed applications";
                case ScanStep.Packages:return de?"Windows-Pakete prüfen":"Checking Windows packages";
                case ScanStep.WinGet:return de?"WinGet nach Updates fragen":"Checking WinGet for updates";
                case ScanStep.Folder:return de?"Portablen Ordner prüfen":"Scanning portable folder";
                case ScanStep.Feeds:return de?"Herstellerquellen prüfen":"Checking publisher feeds";
                case ScanStep.Safety:return de?"Prozesse und Neustarts prüfen":"Checking active apps and restart signals";
                case ScanStep.History:return de?"Prüfergebnis speichern":"Saving scan results";
                default:throw new ArgumentOutOfRangeException(nameof(step));
            }
        }
    }
}
