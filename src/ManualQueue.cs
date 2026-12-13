using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pilot
{
    internal sealed class ManualQueue : Window
    {
        readonly StackPanel rows=new StackPanel();
        readonly Button cancel=new Button{MinWidth=110,Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Right};
        readonly IReadOnlyList<Item> packages;
        readonly ManualUpdates updates;
        bool finished;
        bool canCancel=true;
        internal bool InstallAttempted {get;private set;}
        readonly bool de=Desktop.German;
        string T(string en,string german) => de?german:en;

        public ManualQueue(Window owner,IReadOnlyList<Item> packages,ManualUpdates updates,Action<ManualResult> record=null)
        {
            if(record==null)record=History.RecordUpdate;
            this.packages=packages;this.updates=updates;
            Owner=owner;Title=T("Manual update queue","Manuelle Update-Warteschlange");
            Background=owner.Background;Foreground=owner.Foreground;FontSize=14;FontFamily=owner.FontFamily;
            if(!SystemParameters.HighContrast)
            {
                cancel.Template=Desktop.Rounded;
                cancel.BorderBrush=Brushes.Transparent;cancel.Background=new SolidColorBrush(Color.FromRgb(21,85,186));
                cancel.Foreground=Brushes.White;
            }
            Width=Math.Min(675,SystemParameters.WorkArea.Width);Height=Math.Min(475,SystemParameters.WorkArea.Height);
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var panel=new DockPanel{Background=Background,Margin=new Thickness(20)};
            Content=panel;
            cancel.Content=T("Cancel safely","Sicher abbrechen");
            DockPanel.SetDock(cancel,Dock.Bottom);
            panel.Children.Add(cancel);
            var activity=new ActivityPanel{Margin=new Thickness(0,0,0,12)};
            DockPanel.SetDock(activity,Dock.Top);panel.Children.Add(activity);
            var position=new ProgressBar{Minimum=0,Maximum=Math.Max(1,packages.Count),Height=5,Margin=new Thickness(0,0,0,16),
                Foreground=SystemParameters.HighContrast?SystemColors.HighlightBrush:System.Windows.Media.Brushes.DodgerBlue};
            AutomationProperties.SetName(position,T("Items processed","Bearbeitete Einträge"));
            DockPanel.SetDock(position,Dock.Top);panel.Children.Add(position);
            var hint=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,10)};
            DockPanel.SetDock(hint,Dock.Bottom);panel.Children.Add(hint);
            var log=new ListBox{BorderThickness=new Thickness(0),Background=Background,Foreground=Foreground,
                MaxHeight=112,FontSize=13};
            var timeline=new Expander{Header=T("Activity log","Aktivitätsverlauf"),Content=log,Foreground=Foreground,
                Margin=new Thickness(0,6,0,12),IsExpanded=true};
            DockPanel.SetDock(timeline,Dock.Bottom);panel.Children.Add(timeline);
            void Record(string text)
            {
                var line=new TextBlock{Text=ActivityPanel.Clock(activity.Elapsed)+"    "+text,Foreground=Foreground,TextWrapping=TextWrapping.Wrap};
                log.Items.Add(line);log.ScrollIntoView(line);
            }
            panel.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            var entries=new TextBlock[packages.Count];
            for(int i=0;i<packages.Count;i++)
            {
                var entry=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,16)};
                entries[i]=entry;
                rows.Children.Add(entry);
                entry.Text=packages[i].Name+"\n"+T("◇ Waiting","◇ Wartet");
                AutomationProperties.SetLiveSetting(entry,AutomationLiveSetting.Polite);
            }
            var cancellation=new CancellationTokenSource();
            cancel.Click+=(_,e)=>{
                if(finished)Close();
                else if(canCancel){cancellation.Cancel();cancel.IsEnabled=false;}
            };
            Closing+=(_,e)=>{
                if(finished)return;
                e.Cancel=true;
                if(canCancel){cancellation.Cancel();cancel.IsEnabled=false;}
            };
            Loaded+=async (_,e)=>{
                activity.Begin(T("Starting queue","Warteschlange starten"),de);
                int verified=0;
                for(int i=0;i<packages.Count;i++)
                {
                    var item=packages[i];var entry=entries[i];
                    int index=i;
                    string prefix=(index+1)+" / "+packages.Count+"   ·   "+item.Name;
                    entry.BringIntoView();
                    activity.Step(prefix);
                    hint.Text="";
                    var result=await Task.Run(()=>RunItem(index,
                        profile=>Dispatcher.Invoke(()=>Confirm(item,profile)),
                        state=>Dispatcher.Invoke(()=>{
                            canCancel=state!=UpdateState.Installing && state!=UpdateState.VerifyingInstallation;
                            InstallAttempted|=state==UpdateState.Installing;
                            cancel.IsEnabled=canCancel && !cancellation.IsCancellationRequested;
                            activity.Step(prefix+"   ·   "+UpdateText.Label(state,de));
                            Record(item.Name+"   ·   "+UpdateText.Label(state,de));
                            hint.Text=state==UpdateState.Installing?
                                T("WinGet does not report time remaining. Check for a Windows approval prompt.",
                                  "WinGet meldet keine Restzeit. Prüfen Sie, ob Windows eine Bestätigung anfordert."):"";
                            Set(entry,item.Name+"   "+item.Version+" → "+item.Available,UpdateText.Label(state,de),state);
                        }),cancellation.Token));
                    Record(item.Name+"   ·   "+UpdateText.Label(result.State,de));
                    if(result.Verified)verified++;
                    position.Value=i+1;
                    hint.Text="";
                    Set(entry,item.Name,UpdateText.Result(result,de),result.State);
                    try{await Task.Run(()=>record(result));}
                    catch(Exception){entry.Text+="\n"+T("⚠ Could not save update history.","⚠ Update-Verlauf nicht gespeichert.");}
                    if(result.State==UpdateState.RestartRequired)
                    {
                        cancellation.Cancel();
                        cancel.IsEnabled=false;
                    }
                }
                hint.Text="";
                activity.End(T("Queue finished","Warteschlange beendet"),
                    verified+" / "+packages.Count+T(" verified    ·    Total  "," bestätigt    ·    Gesamt  ")+ActivityPanel.Clock(activity.Elapsed));
                finished=true;
                canCancel=false;
                cancel.IsEnabled=true;
                cancel.Content=T("Close","Schließen");
                cancellation.Dispose();
            };
        }

        internal ManualResult RunItem(int index,Func<ManualProfile,bool> confirm,Action<UpdateState> progress,CancellationToken cancellation) =>
            updates.Run(packages[index],confirm,progress,cancellation);

        bool Confirm(Item item,ManualProfile p)
        {
            var scope=p.Scope=="User"?T("Current user","Aktueller Benutzer"):T("Machine","Computer");
            string description=item.Name+"\n"+item.Version+" → "+p.Target+"\n"+p.Package+
                "\n"+T("Source: WinGet","Quelle: WinGet")+"\n"+T("Scope: ","Bereich: ")+scope+"\n"+
                (p.Scope=="Machine"?T("This update affects all users. Windows may ask for administrator approval.",
                    "Dieses Update betrifft alle Benutzer. Windows kann eine Administratorbestätigung anfordern.")+"\n":"")+
                (p.MayNeedRestart?T("A restart may be required afterward.","Danach kann ein Neustart erforderlich sein."):
                    T("The reviewed profile does not expect a restart.","Das geprüfte Profil erwartet keinen Neustart."))+"\n\n"+
                T("Save work before continuing. Installers can interrupt open apps. UpdatePilot will not close apps or restart Windows.",
                    "Vorher Arbeit speichern. Installer können offene Apps unterbrechen. UpdatePilot schließt keine Apps und startet Windows nicht neu.");
            return MessageBox.Show(this,description,T("Confirm this update","Dieses Update bestätigen"),
                MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
        }

        void Set(TextBlock entry,string name,string text,UpdateState state)
        {
            entry.Text=name+"\n"+text;
            if(!SystemParameters.HighContrast)
            {
                bool dark=Background is SolidColorBrush brush && brush.Color.R<128;
                var color=(Color)ColorConverter.ConvertFromString(UpdateText.Warning(state)?
                    (dark?"#FFB870":"#9B4600"):(dark?"#9FC5FF":"#1555BA"));
                entry.Foreground=new SolidColorBrush(color);
            }
            if(UIElementAutomationPeer.FromElement(entry) is AutomationPeer peer)
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
