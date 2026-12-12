using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace Pilot
{
    internal sealed class Desktop : Window
    {
        internal static bool German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de";
        static string T(string en,string de) => German ? de : en;
        bool dark, busy, online;
        string folder="";
        List<Item> rows = new List<Item>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval=TimeSpan.FromHours(6) };
        readonly TextBox search = new TextBox { Width=220, Padding=new Thickness(9,6,9,6) };
        readonly TextBlock note = new TextBlock {TextWrapping=TextWrapping.Wrap};
        readonly TextBlock details = new TextBlock {TextWrapping=TextWrapping.Wrap, LineHeight=23};
        readonly DataGrid grid = new DataGrid {
            AutoGenerateColumns=false, IsReadOnly=true, CanUserReorderColumns=true,
            SelectionMode=DataGridSelectionMode.Single, HeadersVisibility=DataGridHeadersVisibility.Column,
            BorderThickness=new Thickness(0), GridLinesVisibility=DataGridGridLinesVisibility.None,
            RowHeight=37,ColumnHeaderHeight=38,EnableRowVirtualization=true
        };
        readonly WrapPanel tools=new WrapPanel(), filters=new WrapPanel();
        readonly DockPanel root = new DockPanel {Margin=new Thickness(26,20,26,20)};
        readonly Border footer=new Border {Padding=new Thickness(16,10,16,10),CornerRadius=new CornerRadius(8)};
        int mode;
        string[] warnings=Array.Empty<string>();
        DateTime scanned;
        Brush ColorOf(string hex) => (Brush)new BrushConverter().ConvertFromString(hex);
        Brush Accent => SystemParameters.HighContrast ? SystemColors.HighlightBrush : ColorOf("#1555BA");
        void Place(UIElement view,Dock side)
        {
            DockPanel.SetDock(view,side);
            root.Children.Add(view);
        }

        public Desktop()
        {
            Title="UpdatePilot";
            Width=Math.Min(1150,SystemParameters.WorkArea.Width);
            Height=Math.Min(750,SystemParameters.WorkArea.Height);
            MinWidth=660; MinHeight=520;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            FontFamily=new FontFamily("Segoe UI"); FontSize=14;
            Content=root;
            var brand=new TextBlock {Text="◈  UpdatePilot",FontSize=26,FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,12)};
            Place(brand,Dock.Top);
            Place(tools,Dock.Top);
            Place(filters,Dock.Top);
            note.Margin=new Thickness(0,4,0,14);
            Place(note,Dock.Top);
            footer.Child=new ScrollViewer {Content=details,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=108};
            footer.Margin=new Thickness(0,12,0,0);
            Place(footer,Dock.Bottom);
            root.Children.Add(grid);
            search.TextChanged+=(_,e)=>Filter();
            grid.SelectionChanged+=(_,e)=>Describe();
            timer.Tick+=async (_,e)=>await Scan(true);
            Render();
            Loaded+=async (_,e)=>await Scan(false);
        }

        Button ActionButton(Panel panel,string title,Action click,bool primary=false)
        {
            var b=new Button {Content=title,Padding=new Thickness(12,7,12,7),
                Margin=new Thickness(0,0,8,8),BorderThickness=new Thickness(0)};
            if(primary) {b.Background=Accent; b.Foreground=SystemParameters.HighContrast ? SystemColors.HighlightTextBrush : Brushes.White;}
            b.Click+=(_,e)=>click();
            panel.Children.Add(b);
            return b;
        }

        void Render()
        {
            var hc=SystemParameters.HighContrast;
            Background=hc ? SystemColors.WindowBrush : ColorOf(dark?"#101928":"#F1F5FB");
            Foreground=hc ? SystemColors.WindowTextBrush : ColorOf(dark?"#EDF5FF":"#13294A");
            grid.Background=footer.Background=hc?Background:ColorOf(dark?"#1D2C41":"#FFFFFF");
            grid.Foreground=Foreground;
            grid.AlternatingRowBackground=hc?Background:ColorOf(dark?"#22334C":"#F7FAFF");
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
            header.Setters.Add(new Setter(Control.BackgroundProperty,Background));
            header.Setters.Add(new Setter(Control.ForegroundProperty,Foreground));
            header.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));
            grid.ColumnHeaderStyle=header;
            tools.Children.Clear();
            ActionButton(tools,T("Check updates","Updates suchen"),async ()=>await Scan(true),true)
                .ToolTip=T("Query Microsoft WinGet online","Microsoft WinGet online abfragen");
            ActionButton(tools,T("Local scan","Lokal prüfen"),async ()=>await Scan(false));
            ActionButton(tools,folder==""?T("Portable folder","Portabler Ordner"):T("Remove folder","Ordner abwählen"),async ()=>{
                if(folder=="")
                {
                    using(var picker=new System.Windows.Forms.FolderBrowserDialog())
                    {
                        if(picker.ShowDialog()!=System.Windows.Forms.DialogResult.OK) return;
                        folder=picker.SelectedPath;
                    }
                }
                else folder="";
                Render(); await Scan(false);
            });
            ActionButton(tools,timer.IsEnabled?T("Pause checks","Prüfung pausieren"):T("Check every 6 h","Alle 6 Std. prüfen"),()=>{
                timer.IsEnabled=!timer.IsEnabled; Render();
            }).ToolTip=T("Online while this window is open","Online bei geöffnetem Fenster");
            ActionButton(tools,dark?T("Light","Hell"):T("Dark","Dunkel"),()=>{dark=!dark;Render();});
            ActionButton(tools,German?"English":"Deutsch",()=>{German=!German;Render();});
            AutomationProperties.SetName(search,T("Search registrations","Einträge suchen"));
            AutomationProperties.SetName(grid,T("Software inventory","Softwarebestand"));
            grid.Columns.Clear();
            void Column(string title,string field,int width) {
                grid.Columns.Add(new DataGridTextColumn {Header=title, Binding=new Binding(field),
                    Width=new DataGridLength(width,DataGridLengthUnitType.Star),MinWidth=105});
            }
            Column(T("Application","Anwendung"),"Name",30);
            Column(T("Installed","Installiert"),"Version",15);
            Column(T("Available","Verfügbar"),"Available",15);
            Column(T("Source","Quelle"),"Source",14);
            Column(T("Protection","Schutz"),"Label",18);
            Filters(); Filter(); Summary();
        }
        void Filters()
        {
            filters.Children.Clear();
            var labels=new[]{T("All","Alle"),"Updates",T("Running","Aktiv"),T("Conflicts","Konflikte"),T("Deferred","Zurückgestellt")};
            search.Margin=new Thickness(0,0,14,8);
            filters.Children.Add(new TextBlock {Text=T("Search  ","Suche  "),Margin=new Thickness(0,7,0,0)});
            filters.Children.Add(search);
            for(int i=0;i<labels.Length;i++){
                int k=i;
                ActionButton(filters,labels[i]+"  "+rows.Count(x=>Matches(x,k)),()=>{mode=k;Filters();Filter();},mode==k);
            }
        }
        internal static bool Matches(Item x,int k) => k==0 || k==1 && !string.IsNullOrEmpty(x.Available)
           || k==2 && x.Status=="Running" || k==3 && x.Status=="Conflict" || k==4 && x.Status=="Deferred";
        internal static bool Contains(Item x,string term) =>
           (x.Name+" "+x.Id+" "+x.Publisher+" "+x.Source).IndexOf(term.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0;
        void Filter()
        {
            grid.ItemsSource=rows.Where(x=>Matches(x,mode)&&Contains(x,search.Text))
                .OrderByDescending(x=>Matches(x,1)).ThenBy(x=>x.Name).ToList();
            grid.SelectedIndex=grid.Items.Count>0?0:-1;
            Describe();
        }
        void Describe()
        {
            var x=grid.SelectedItem as Item;
            details.Text=x==null?T("No matching entries.","Keine passenden Einträge."):
              x.Name+"   ·   "+x.Kind+"   ·   "+x.Scope+"   ·   "+x.Publisher+"\n"+
              x.Label+"   "+(German?x.ReasonDe:x.Reason)+"\n"+x.Id+"   "+x.Path;
        }
        void Summary()
        {
            note.Text=T("◈  Monitor only   ·   No installation","◈  Nur überwachen   ·   Keine Installation")+"   ·   "+
                (busy?T("Scanning…","Prüfung läuft…"):(online?"WinGet":T("Local inventory","Lokaler Bestand"))+"   "+scanned.ToString("t"))+
                (timer.IsEnabled?T("   ·   Every 6 h while open","   ·   Alle 6 Std. bei geöffnetem Fenster"):"")+
                (warnings.Length==0?"":T("   ⚠  Incomplete scan — ","   ⚠  Unvollständig — ")+string.Join(", ",warnings));
        }
        async Task Scan(bool web)
        {
            if(busy)return;
            busy=true; tools.IsEnabled=false; Summary();
            var errors=new List<string>();
            try
            {
                rows=await Task.Run(()=>{
                    var data=Program.Scan(web,errors.Add);
                    if(folder!=""){
                        var extra=Inventory.Portable(folder).ToList();
                        Safety.Apply(extra);
                        data.AddRange(extra);
                    }
                    return data;
                });
                online=web; scanned=DateTime.Now;
                if(!web && mode==1)mode=0;
            }
            catch(Exception){errors.Add(T("Scan failed. Check access and retry.","Prüfung fehlgeschlagen. Zugriff prüfen und erneut versuchen."));}
            finally {warnings=errors.Distinct().ToArray(); busy=false;tools.IsEnabled=true;Filters();Filter();Summary();}
        }
    }
}
