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

        public ManualQueue(Window owner,IReadOnlyList<Item> packages,ManualUpdates updates)
        {
            this.packages=packages;this.updates=updates;
            Owner=owner;Title=T("Manual update queue","Manuelle Update-Warteschlange");
            Background=owner.Background;Foreground=owner.Foreground;
            Width=Math.Min(675,SystemParameters.WorkArea.Width);Height=Math.Min(475,SystemParameters.WorkArea.Height);
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var panel=new DockPanel{Margin=new Thickness(18)};
            Content=panel;
            cancel.Content=T("Cancel safely","Sicher abbrechen");
            DockPanel.SetDock(cancel,Dock.Bottom);
            panel.Children.Add(cancel);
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
                for(int i=0;i<packages.Count;i++)
                {
                    var item=packages[i];var entry=entries[i];
                    int index=i;
                    var result=await Task.Run(()=>RunItem(index,
                        profile=>Dispatcher.Invoke(()=>Confirm(item,profile)),
                        state=>Dispatcher.Invoke(()=>{
                            canCancel=state!=UpdateState.Installing && state!=UpdateState.VerifyingInstallation;
                            InstallAttempted|=state==UpdateState.Installing;
                            cancel.IsEnabled=canCancel && !cancellation.IsCancellationRequested;
                            Set(entry,item.Name,UpdateText.Label(state,de),state);
                        }),cancellation.Token));
                    Set(entry,item.Name,UpdateText.Result(result,de),result.State);
                    try{await Task.Run(()=>History.RecordUpdate(result));}
                    catch(Exception){entry.Text+="\n"+T("⚠ Could not save update history.","⚠ Update-Verlauf nicht gespeichert.");}
                    if(result.State==UpdateState.RestartRequired)
                    {
                        cancellation.Cancel();
                        cancel.IsEnabled=false;
                    }
                }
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
