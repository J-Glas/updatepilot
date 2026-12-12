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
        static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UpdatePilot");
        static readonly string Log=Path.Combine(Folder,"checks.tsv");
        static string T(string en,string de)=>Desktop.German?de:en;

        internal static void Record(int entries,int updates,bool partial,bool online)
        {
            Directory.CreateDirectory(Folder);
            if((File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            if(File.Exists(Log))
            {
                if((File.GetAttributes(Log)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                if(new FileInfo(Log).Length>65536)File.Delete(Log);
            }
            File.AppendAllText(Log,$"{DateTime.UtcNow:O}\t{entries}\t{updates}\t{(partial?"partial":"checked")}\t{(online?"online":"local")}\n");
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
                    var picker=new SaveFileDialog{FileName="UpdatePilot.txt",Filter="Text|*.txt"};
                    if(picker.ShowDialog(window)==true)File.WriteAllLines(picker.FileName,rows);
                });
                Add(T("Clear history","Verlauf löschen"),()=>{
                    if(MessageBox.Show(window,T("Delete all check records?","Alle Prüfungen löschen?"),window.Title,
                        MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                        File.Delete(Log);window.Close();
                    }
                });
                DockPanel.SetDock(bar,Dock.Top);
                panel.Children.Add(bar);
                panel.Children.Add(list);
                window.ShowDialog();
            }
            catch(Exception){MessageBox.Show(owner,T("Cannot read history.","Verlauf nicht lesbar."));}
        }
    }
}
