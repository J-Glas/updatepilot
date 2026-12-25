using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Pilot
{
    internal static class PolicyWindow
    {
        static string T(string en,string de)=>Desktop.German?de:en;
        internal static void Open(Window owner,Item item)
        {
            try
            {
                using(var queue=new PolicyQueue(PolicyQueue.Root))
                {
                    var panel=new StackPanel{Margin=new Thickness(20)};
                    var window=new Window{Owner=owner,Title=T("Queue and policy","Warteschlange und Regeln"),
                        Width=500,Height=Math.Min(650,SystemParameters.WorkArea.Height),Background=owner.Background,
                        Foreground=owner.Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                        Content=new ScrollViewer{Content=panel}};
                    void Label(string s)=>panel.Children.Add(new TextBlock{Text=s,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,4)});
                    ComboBox Choose(string title,string options,int index)
                    {
                        Label(title);
                        var list=new ComboBox{ItemsSource=options.Split('|'),SelectedIndex=index};
                        AutomationProperties.SetName(list,title);panel.Children.Add(list);return list;
                    }
                    TextBox Input(string title,string value)
                    {
                        Label(title);
                        var box=new TextBox{Text=value,MaxLength=128};
                        AutomationProperties.SetName(box,title);panel.Children.Add(box);return box;
                    }
                    Label(T("⚠ Scheduled checks only. No package has automatic approval. Manual updates require confirmation.",
                        "⚠ Nur geplante Prüfungen. Kein Paket ist für automatische Updates freigegeben. Manuelle Updates erfordern eine Bestätigung."));
                    var data=queue.Data;
                    var mode=Choose(T("Mode","Modus"),T("Monitor only|Safe automatic|Maintenance|Manual|Custom",
                        "Nur überwachen|Sicher automatisch|Wartung|Manuell|Benutzerdefiniert"),(int)data.Mode);
                    var start=Input(T("Start hour (0–23)","Startstunde (0–23)"),data.Start.ToString());
                    var end=Input(T("End hour (0–23)","Endstunde (0–23)"),data.End.ToString());
                    Action apply=()=>{};
                    if(item!=null && ManualUpdates.ResolveProfile(item)!=null)
                    {
                        var job=queue.Get(item);
                        Label(job.Package+" → "+job.Target);
                        var policy=job.Policy;
                        var permission=Choose(T("Stable channel","Stabiler Kanal"),T("Manual|Automatic|Never","Manuell|Automatisch|Nie"),(int)policy.Permission);
                        var group=Choose(T("Protection","Schutz"),T("None|Development|AI|Backup|Meetings|Gaming|University",
                            "Kein Schutz|Entwicklung|KI|Sicherung|Besprechungen|Spiele|Universität"),(int)policy.Group);
                        var approval=Choose(T("Require approval","Bestätigung erforderlich"),T("Yes|No","Ja|Nein"),policy.Approval?0:1);
                        var pin=Input(T("Only allow version","Nur diese Version erlauben"),policy.Pin);
                        var ignore=Input(T("Ignore version","Version ignorieren"),policy.Ignore);
                        apply=()=>{
                            policy.Permission=(Permission)permission.SelectedIndex;policy.Group=(Protection)group.SelectedIndex;
                            policy.Approval=approval.SelectedIndex==0;policy.Pin=pin.Text;policy.Ignore=ignore.Text;
                        };
                    }
                    else Label(T("Select a reviewed update to edit its policy.","Für Paketregeln ein geprüftes Update auswählen."));
                    foreach(var j in data.Jobs)
                    {
                        var labels=T("Waiting|Installing|Check installation before retry|Verified",
                            "Wartet|Installation|Installation vor erneutem Versuch prüfen|Bestätigt").Split('|');
                        Label(j.Package+" → "+j.Target+" · "+labels[(int)j.State]);
                        if(j.LastDecision.HasValue)Label(UpdateText.Explanation(j.LastDecision.Value,Desktop.German));
                        if(j.State==JobState.Review)
                        {
                            var reset=new Button{Content=T("I checked the installation. Allow a new manual check.",
                                "Installation geprüft. Neue manuelle Prüfung erlauben.")};
                            reset.Click+=(_,e)=>{
                                j.State=JobState.Waiting;j.Attempts=0;j.Next=0;reset.IsEnabled=false;
                            };
                            panel.Children.Add(reset);
                        }
                    }
                    var save=new Button{Content=T("Save","Speichern"),Margin=new Thickness(0,12,0,0)};
                    save.Click+=(_,e)=>{
                        try
                        {
                            data.Mode=(UpdateMode)mode.SelectedIndex;
                            data.Start=int.Parse(start.Text);data.End=int.Parse(end.Text);
                            apply();queue.Save();window.Close();
                        }
                        catch(Exception){MessageBox.Show(window,T("Check the values and storage.","Werte und Speicher prüfen."));}
                    };
                    panel.Children.Add(save);
                    window.ShowDialog();
                }
            }
            catch(Exception){MessageBox.Show(owner,T("Queue locked or invalid.","Warteschlange gesperrt oder ungültig."));}
        }
    }
}
