using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;

namespace Pilot
{
    internal static class History
    {
        static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Updatenheimer");
        static readonly string Log=Path.Combine(Folder,"checks.tsv");
        static readonly string Updates=Path.Combine(Folder,"updates.tsv");
        static string T(string en,string de)=>Desktop.German?de:en;

        static void CheckLog(string path,bool write) => CheckLog(path,write,Folder);

        internal static void CheckLog(string path,bool write,string folder)
        {
            if(write)Directory.CreateDirectory(folder);
            if(!Directory.Exists(folder))return;
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            if(File.Exists(path))
            {
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                if(write && new FileInfo(path).Length>65536)File.Delete(path);
            }
        }

        internal static void Record(int entries,int updates,bool partial,bool online)
        {
            CheckLog(Log,true);
            File.AppendAllText(Log,$"{DateTime.UtcNow:O}\t{entries}\t{updates}\t{(partial?"partial":"checked")}\t{(online?"online":"local")}\n");
        }

        static string Safe(string value) => ManualProfile.SafeToken(value)?value:"";

        internal static string UpdateLine(ManualResult result)
        {
            var invariant=CultureInfo.InvariantCulture;
            string line=string.Join("\t",DateTime.UtcNow.ToString("O",invariant),Safe(result.Package),Safe(result.OldVersion),
                Safe(result.TargetVersion),Safe(result.ObservedVersion),result.State.ToString(),result.Detail.ToString(),
                result.Decision?.ToString()??"",result.ExitCode?.ToString(invariant)??"",
                ((long)result.Duration.TotalMilliseconds).ToString(invariant),result.Verified?"verified":"unverified");
            return result.RebootSignals==RebootSignal.None ? line : line+"\t"+((int)result.RebootSignals).ToString(invariant);
        }

        internal static void RecordUpdate(ManualResult result)
        {
            CheckLog(Updates,true);
            File.AppendAllText(Updates,UpdateLine(result)+"\n");
        }

        internal static string ParseUpdate(string line,bool de)
        {
            var f=line.Split('\t');
            var invariant=CultureInfo.InvariantCulture;
            if((f.Length!=11 && f.Length!=12) || !DateTime.TryParseExact(f[0],"O",invariant,DateTimeStyles.RoundtripKind,out var stamp) ||
                f.Skip(1).Take(4).Any(x=>x!="" && !ManualProfile.SafeToken(x)) ||
                !Enum.TryParse(f[5],out UpdateState state) || !Enum.IsDefined(typeof(UpdateState),state) ||
                !Enum.TryParse(f[6],out UpdateDetail detail) || !Enum.IsDefined(typeof(UpdateDetail),detail) ||
                !long.TryParse(f[9],NumberStyles.None,invariant,out var millis) || millis>TimeSpan.MaxValue.TotalMilliseconds-1 ||
                (f[10]!="verified" && f[10]!="unverified"))return null;
            var result=new ManualResult{Package=f[1],OldVersion=f[2],TargetVersion=f[3],ObservedVersion=f[4],
                State=state,Detail=detail,Duration=TimeSpan.FromMilliseconds(millis),Verified=f[10]=="verified"};
            if(f[7]!="")
            {
                if(!Enum.TryParse(f[7],out Decision decision) || !Enum.IsDefined(typeof(Decision),decision))return null;
                result.Decision=decision;
            }
            if(f[8]!="")
            {
                if(!int.TryParse(f[8],NumberStyles.Integer,invariant,out var code))return null;
                result.ExitCode=code;
            }
            if(f.Length==12)
            {
                if(result.Decision!=Decision.DeferRebootPending || !int.TryParse(f[11],NumberStyles.None,invariant,out var signals) ||
                    signals<1 || (signals & ~(int)(RebootSignal.Cbs|RebootSignal.WindowsUpdate))!=0)return null;
                result.RebootSignals=(RebootSignal)signals;
            }
            return stamp.ToLocalTime().ToString("g")+"  ·  "+result.Package+"\n"+UpdateText.Result(result,de);
        }

        internal static string Redact(string line)
        {
            if(ParseUpdate(line,false)==null)return null;
            var fields=line.Split('\t');
            return string.Join(" ",Enum.Parse(typeof(UpdateState),fields[5]),Enum.Parse(typeof(UpdateDetail),fields[6]),
                fields[7]==""?"":Enum.Parse(typeof(Decision),fields[7]),fields[10]);
        }

        static void OpenUpdates(Window owner)
        {
            CheckLog(Updates,false);
            var rows=Array.Empty<string>();
            var records=Array.Empty<string>();
            if(File.Exists(Updates))
            {
                if(new FileInfo(Updates).Length>70000)throw new IOException();
                records=File.ReadAllLines(Updates);
                rows=records.Select(x=>ParseUpdate(x,Desktop.German)).Where(x=>x!=null).Reverse().ToArray();
            }
            var panel=new DockPanel{Margin=new Thickness(16)};
            var window=new Window{Owner=owner,Title=T("Manual update history","Manueller Update-Verlauf"),Width=650,Height=440,
                Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=owner.Background};
            var clear=new Button{Content=T("Clear update history","Update-Verlauf löschen"),HorizontalAlignment=HorizontalAlignment.Left};
            clear.Click+=(_,e)=>{
                if(MessageBox.Show(window,T("Delete local update records?","Lokale Update-Einträge löschen?"),window.Title,
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                try{CheckLog(Updates,false);File.Delete(Updates);window.Close();}
                catch(Exception){MessageBox.Show(window,T("Check file access.","Dateizugriff prüfen."));}
            };
            var bar=new WrapPanel();
            var search=new TextBox{Width=160,Padding=new Thickness(4)};
            AutomationProperties.SetName(search,T("Search updates","Updates suchen"));
            var export=new Button{Content=T("Export outcomes only","Nur Ergebnisse exportieren")};
            export.Click+=(_,e)=>{
                try
                {
                    var save=new SaveFileDialog{FileName="outcomes.txt",Filter="Text|*.txt"};
                    if(save.ShowDialog(window)==true)File.WriteAllLines(save.FileName,records.Select(Redact).Where(x=>x!=null));
                }
                catch(Exception){MessageBox.Show(window,T("Export failed.","Export fehlgeschlagen."));}
            };
            bar.Children.Add(search);bar.Children.Add(export);bar.Children.Add(clear);
            DockPanel.SetDock(bar,Dock.Top);panel.Children.Add(bar);
            var list=new ListBox{ItemsSource=rows,Margin=new Thickness(0,12,0,0)};
            AutomationProperties.SetName(list,window.Title);
            search.TextChanged+=(_,e)=>list.ItemsSource=rows.Where(x=>x.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0);
            panel.Children.Add(list);
            window.ShowDialog();
        }

        internal static string Parse(string line)
        {
            var fields=line.Split('\t');
            if(fields.Length!=5 || !DateTime.TryParseExact(fields[0],"O",CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,out var stamp) || !int.TryParse(fields[1],out var count)
                || !int.TryParse(fields[2],out var updates) || count<0 || updates<0 || updates>count ||
                (fields[3]!="checked" && fields[3]!="partial") || (fields[4]!="online" && fields[4]!="local"))return null;
            return stamp.ToLocalTime().ToString("g")+"   ·   "+count+T(" entries"," Einträge")+"   ·   "+
                (fields[4]=="online"?updates+" Updates":T("Local","Lokal"))+"   ·   "+
                (fields[3]=="partial"?T("⚠ Partial","⚠ Unvollständig"):T("◇ Checked","◇ Geprüft"));
        }

        internal static void Open(Window owner)
        {
            try
            {
                CheckLog(Log,false);
                string[] rows=Array.Empty<string>();
                if(File.Exists(Log)){
                    if(new FileInfo(Log).Length>70000)throw new IOException();
                    var lines=File.ReadAllLines(Log);
                    rows=lines.Select(Parse).Where(x=>x!=null).Reverse().ToArray();
                    if(lines.Length!=rows.Length)MessageBox.Show(owner,T("Skipped invalid records.","Ungültige Einträge übersprungen."));
                }
                var panel=new DockPanel{Margin=new Thickness(16)};
                var window=new Window{Owner=owner,Title=T("Check history","Prüfverlauf"),Width=625,Height=440,
                    Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=owner.Background};
                var bar=new WrapPanel();
                var filter=new TextBox{Width=200,Padding=new Thickness(6)};
                AutomationProperties.SetName(filter,T("Search checks","Prüfungen suchen"));
                var list=new ListBox{ItemsSource=rows,Margin=new Thickness(0,12,0,0)};
                AutomationProperties.SetName(list,window.Title);
                filter.TextChanged+=(_,e)=>list.ItemsSource=rows.Where(x=>x.IndexOf(filter.Text,StringComparison.CurrentCultureIgnoreCase)>=0);
                bar.Children.Add(filter);
                void Add(string name,Action action){
                    var button=new Button{Content=name,Padding=new Thickness(10,6,10,6),Margin=new Thickness(8,0,0,0)};
                    button.Click+=(_,e)=>{try{action();}catch(Exception){MessageBox.Show(window,T("Check file access.","Dateizugriff prüfen."));}};
                    bar.Children.Add(button);
                }
                Add(T("Export counts","Zahlen exportieren"),()=>{
                    var picker=new SaveFileDialog{FileName="Updatenheimer.txt",Filter="Text|*.txt"};
                    if(picker.ShowDialog(window)==true)File.WriteAllLines(picker.FileName,rows);
                });
                Add(T("Clear history","Verlauf löschen"),()=>{
                    if(MessageBox.Show(window,T("Delete all check records?","Alle Prüfungen löschen?"),window.Title,
                        MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                        CheckLog(Log,false);
                        File.Delete(Log);window.Close();
                    }
                });
                Add(T("Manual updates","Manuelle Updates"),()=>OpenUpdates(window));
                DockPanel.SetDock(bar,Dock.Top);
                panel.Children.Add(bar);
                panel.Children.Add(list);
                window.ShowDialog();
            }
            catch(Exception){MessageBox.Show(owner,T("Cannot read history.","Verlauf nicht lesbar."));}
        }
    }
}
