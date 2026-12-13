using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Pilot
{
    internal sealed class Desktop : Window
    {
        internal static bool German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de";
        internal static CultureInfo DisplayCulture=>CultureInfo.GetCultureInfo(German?"de-DE":"en-US");
        static string T(string en,string de) => German ? de : en;
        bool dark, busy, online, notified;
        bool updating;
        readonly ManualUpdates manualUpdates;
        Button updateNow, howToUpdate;
        Tray tray;
        Preferences preferences=Preferences.Load(German);
        Theme choice=Appearance.Load();
        bool contrast;
        readonly StackPanel guidePanel=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
        readonly DockPanel bottom=new DockPanel();
        string folder="";
        List<Item> rows = new List<Item>();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval=TimeSpan.FromHours(6) };
        readonly TextBox search = new TextBox { Width=220, Padding=new Thickness(9,6,9,6) };
        readonly TextBlock note = new TextBlock {TextWrapping=TextWrapping.Wrap};
        readonly TextBlock details = new TextBlock {TextWrapping=TextWrapping.Wrap, LineHeight=23};
        readonly DataGrid grid = new DataGrid {
            AutoGenerateColumns=false, IsReadOnly=true, CanUserReorderColumns=true,
            SelectionMode=DataGridSelectionMode.Extended, HeadersVisibility=DataGridHeadersVisibility.Column,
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

        internal bool TestMode {get;set;}
        public Desktop() : this(ManualUpdates.Create()) {}

        internal Desktop(ManualUpdates manualUpdates)
        {
            this.manualUpdates=manualUpdates;
            German=preferences.German;
            Title="UpdatePilot";
            Width=Math.Min(1150,SystemParameters.WorkArea.Width);
            Height=Math.Min(750,SystemParameters.WorkArea.Height);
            MinWidth=660; MinHeight=520;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            FontFamily=new FontFamily("Segoe UI"); FontSize=14;
            Content=root;
            var brand=new TextBlock {Text="◈  UpdatePilot",FontSize=26,FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,12)};
            Place(brand,Dock.Top);
            var commands=new StackPanel();
            commands.Children.Add(tools);
            commands.Children.Add(filters);
            note.Margin=new Thickness(0,4,0,14);
            commands.Children.Add(note);
            var scroll=new ScrollViewer{Content=commands,MaxHeight=220,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            SizeChanged+=(_,e)=>scroll.MaxHeight=Math.Max(98,Math.Min(310,e.NewSize.Height-380));
            Place(scroll,Dock.Top);
            DockPanel.SetDock(guidePanel,Dock.Right);
            bottom.Children.Add(guidePanel);
            bottom.Children.Add(new ScrollViewer {Content=details,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=108});
            footer.Child=bottom;
            footer.Margin=new Thickness(0,12,0,0);
            Place(footer,Dock.Bottom);
            root.Children.Add(grid);
            search.TextChanged+=(_,e)=>Filter();
            grid.SelectionChanged+=(_,e)=>Describe();
            timer.Tick+=async (_,e)=>{if(!Pause.Current())await Scan(true);else Summary();};
            Closed+=(_,e)=>{timer.Stop();tray?.Dispose();tray=null;};
            using(var badge=Tray.CreateIcon())
                Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(badge.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            Render();
            SourceInitialized+=(_,e)=>{
                var source=(HwndSource)PresentationSource.FromVisual(this);
                source.AddHook(WatchWindows);
                Appearance.Caption(source.Handle,dark && !contrast);
            };
            Activated+=(_,e)=>RefreshTheme(Appearance.WindowsDark());
            Loaded+=async (_,e)=>{if(!TestMode)await Scan(false);};
        }

        static readonly ControlTemplate Rounded=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
          <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
            <Border CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                BorderThickness='2' Padding='{TemplateBinding Padding}'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter Property='BorderBrush' Value='#419CF4'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter Property='BorderBrush' Value='#F49432'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter Property='Opacity' Value='0.7'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.62'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>");
        Button ActionButton(Panel panel,string title,Action click,bool primary=false)
        {
            var b=new Button {Content=title,Padding=new Thickness(11,6,11,6),
                Margin=new Thickness(0,0,8,8),BorderThickness=new Thickness(0)};
            if(!SystemParameters.HighContrast)
            {
                b.Template=Rounded;
                b.Background=dark?ColorOf("#22344D"):Brushes.White;
                b.Foreground=Foreground;
                b.BorderBrush=Brushes.Transparent;
                b.FontWeight=FontWeights.SemiBold;
            }
            if(primary) {b.Background=Accent; b.Foreground=SystemParameters.HighContrast ? SystemColors.HighlightTextBrush : Brushes.White;}
            AutomationProperties.SetName(b,title);
            b.Click+=(_,e)=>click();
            panel.Children.Add(b);
            return b;
        }

        void Settings()
        {
            preferences.German=German;preferences.Theme=choice;
            Preferences.Open(this,preferences,value=>{
                preferences=value;German=value.German;choice=value.Theme;Render();
            });
        }
        async void Preview()
        {
            try
            {
                string report=await Task.Run(()=>Automation.Preview(German));
                MessageBox.Show(this,report,T("Read-only migration preview","Schreibgeschützte Migrationsvorschau"));
            }
            catch(Exception){MessageBox.Show(this,T("Cannot verify task states.","Aufgabenstatus nicht prüfbar."));}
        }

        void ToTray()
        {
            void Open(){Show();WindowState=WindowState.Normal;Activate();Summary();}
            if(tray==null)tray=new Tray(Open,async ()=>await Scan(true),()=>{
                mode=4;search.Clear();Filters();Filter();Open();
            },Close,Summary,()=>{Open();Settings();});
            Hide();
        }
        async void Schedules()
        {
            try
            {
                var preview=await Task.Run(()=>Automation.Preview(German));
                MessageBox.Show(this,preview,T("Migration preview","Migrationsvorschau"));
                int state=await Task.Run(()=>Automation.State());
                string action=state==0?T("Create a daily WinGet check at 10 AM starting tomorrow?","Ab morgen täglich um 10 Uhr mit WinGet prüfen?"):
                    state==1?T("Pause the daily check?","Tägliche Prüfung pausieren?"):T("Resume the daily check?","Tägliche Prüfung fortsetzen?");
                string hint=T("Only while signed in. Close UpdatePilot before the check. Keep the executable in place. No installations.",
                    "Nur bei Anmeldung. UpdatePilot vorher schließen. Programmdatei am selben Ort lassen. Keine Installationen.");
                if(state>0)hint+=T("\nChoose No to remove the task. Cancel keeps it unchanged.","\nNein entfernt die Aufgabe. Abbrechen behält die Aufgabe bei.");
                var result=MessageBox.Show(this,action+"\n\n"+hint,"UpdatePilot",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
                if(result==MessageBoxResult.Cancel || state==0 && result==MessageBoxResult.No)return;
                await Task.Run(()=>Automation.Change(state,result==MessageBoxResult.No));
                MessageBox.Show(this,T("Schedule changed.","Zeitplan geändert."));
            }
            catch(Exception){MessageBox.Show(this,T("Cannot verify or change the schedule. Check Task Scheduler.","Zeitplan nicht prüfbar oder änderbar. Aufgabenplanung prüfen."));}
        }
        IntPtr WatchWindows(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
        {
            if(message==0x001A || message==0x031A || message==0x0015)
                Dispatcher.BeginInvoke(new Action(()=>RefreshTheme(Appearance.WindowsDark())));
            return IntPtr.Zero;
        }

        internal void RefreshTheme(bool windowsDark)
        {
            if(dark!=Appearance.Dark(choice,windowsDark) || contrast!=SystemParameters.HighContrast)
                Render(windowsDark);
        }

        void ThemePicker()
        {
            string[] labels={"System",T("Light","Hell"),T("Dark","Dunkel")};
            var menu=new ContextMenu{Background=grid.Background,Foreground=Foreground};
            var button=ActionButton(tools,T("Theme · ","Design · ")+labels[(int)choice]+"  ▾",()=>menu.IsOpen=true);
            menu.PlacementTarget=button;
            menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
            button.ContextMenu=menu;
            foreach(Theme option in Enum.GetValues(typeof(Theme))){
                var entry=new MenuItem{Header=labels[(int)option],IsChecked=choice==option};
                entry.Click+=(_,e)=>{
                    choice=option;
                    try{if(!TestMode)Appearance.Save(option);}
                    catch(Exception){MessageBox.Show(this,T("Theme applies to this session only.","Design gilt nur für diese Sitzung."));}
                    Render();
                };
                menu.Items.Add(entry);
            }
        }

        Item GuideItem => grid.SelectedItem is Item item && item.HasUpdate ? item : null;

        void Guide()
        {
            var item=GuideItem;
            if(item==null)return;
            var text=new TextBox{Text=UpdateGuide.Steps(item,German),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=grid.Background,Foreground=Foreground,
                FontSize=15,Padding=new Thickness(22),BorderThickness=new Thickness(0)};
            var window=new Window{Owner=this,Title=T("How to update","Update-Anleitung"),Content=text,
                Width=Math.Min(620,SystemParameters.WorkArea.Width),Height=Math.Min(440,SystemParameters.WorkArea.Height),
                WindowStartupLocation=WindowStartupLocation.CenterOwner};
            window.SourceInitialized+=(_,e)=>Appearance.Caption(new WindowInteropHelper(window).Handle,dark && !contrast);
            window.ShowDialog();
        }

        IEnumerable<Item> SelectedWinGetItems() =>
            grid.SelectedItems.Cast<Item>().Where(x=>x.HasUpdate && x.WinGetCandidate);

        internal ManualQueue SelectedUpdates()
        {
            var selected=SelectedWinGetItems().ToList();
            return busy || updating || selected.Count==0 ? null : new ManualQueue(this,selected,manualUpdates);
        }

        async void UpdateSelected()
        {
            var queue=SelectedUpdates();
            if(queue==null)return;
            updating=true;
            try{queue.ShowDialog();}
            finally{updating=false;}
            if(queue.InstallAttempted)await Scan(true);
        }

        void Render(bool? windowsDark=null)
        {
            var selected=grid.SelectedItem;
            dark=Appearance.Dark(choice,windowsDark??Appearance.WindowsDark());
            var hc=contrast=SystemParameters.HighContrast;
            Appearance.Caption(new WindowInteropHelper(this).Handle,dark && !hc);
            Background=hc ? SystemColors.WindowBrush : ColorOf(dark?"#101928":"#F1F5FB");
            Foreground=hc ? SystemColors.WindowTextBrush : ColorOf(dark?"#EDF5FF":"#13294A");
            grid.Background=footer.Background=hc?Background:ColorOf(dark?"#1D2C41":"#FFFFFF");
            grid.Foreground=Foreground;
            root.Background=Background;
            grid.RowBackground=grid.Background;
            search.Background=grid.Background;search.Foreground=Foreground;
            search.CaretBrush=Foreground;
            grid.AlternatingRowBackground=hc?Background:ColorOf(dark?"#22334C":"#F7FAFF");
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
            header.Setters.Add(new Setter(Control.BackgroundProperty,Background));
            header.Setters.Add(new Setter(Control.ForegroundProperty,Foreground));
            header.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,0,0,0)));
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
            ActionButton(tools,T("Schedules","Zeitpläne"),Schedules);
            ThemePicker();
            guidePanel.Children.Clear();
            updateNow=ActionButton(guidePanel,T("Update now","Jetzt aktualisieren"),UpdateSelected,true);
            howToUpdate=ActionButton(guidePanel,T("How to update","Update-Anleitung"),Guide);
            ActionButton(tools,German?"English":"Deutsch",()=>{German=!German;Render();});
            ActionButton(tools,T("History","Verlauf"),()=>History.Open(this));
            var sources=ActionButton(tools,T("More sources","Weitere Quellen"),async ()=>{
                if(MessageBox.Show(this,T("Check WinGet, GitHub CLI, PowerShell and Node.js online? No local inventory is sent to GitHub or Node.js.",
                    "WinGet, GitHub CLI, PowerShell und Node.js online prüfen? GitHub und Node.js erhalten keine lokale Softwareliste."),
                    "UpdatePilot",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                    await Scan(true,true);
            });
            sources.IsEnabled=preferences.Feeds;
            ActionButton(tools,T("Settings","Einstellungen"),Settings);
            ActionButton(tools,T("Migration preview","Migrationsvorschau"),Preview);
            ActionButton(tools,T("Protection and queue","Schutz und Warteschlange"),()=>PolicyWindow.Open(this,grid.SelectedItem as Item));
            note.Foreground=hc?Foreground:ColorOf(dark?"#FFB56B":"#934600");
            AutomationProperties.SetLiveSetting(note,AutomationLiveSetting.Polite);
            AutomationProperties.SetName(details,T("Application details","Anwendungsdetails"));
            ActionButton(tools,T("Hide to tray","Im Infobereich ausblenden"),ToTray);
            AutomationProperties.SetName(search,T("Search registrations","Einträge suchen"));
            AutomationProperties.SetName(grid,T("Software inventory","Softwarebestand"));
            grid.Columns.Clear();
            void Column(string title,string field,int width) {
                var style=new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center));
                style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(9,0,4,0)));
                style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
                grid.Columns.Add(new DataGridTextColumn {Header=title, ElementStyle=style, Binding=new Binding(field),
                    Width=new DataGridLength(width,DataGridLengthUnitType.Star),MinWidth=105});
            }
            Column(T("Application","Anwendung"),"Name",30);
            Column(T("Installed","Installiert"),"Version",15);
            Column(T("Available","Verfügbar"),"Available",15);
            Column(T("Source","Quelle"),"Source",14);
            Column("Status","Label",21);
            grid.Columns.Last().MinWidth=185;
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
        internal static bool Matches(Item x,int k) => k==0 || k==1 && x.HasUpdate
           || k==2 && x.Status=="Running" || k==3 && x.Status=="Conflict" || k==4 && x.OnHold;
        internal static bool Contains(Item x,string term) =>
           (x.Name+" "+x.Id+" "+x.Publisher+" "+x.Source).IndexOf(term.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0;
        internal void Display(List<Item> list)
        {
            rows=list; Filters(); Filter(); Summary();
        }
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
            bool hasWinGet=SelectedWinGetItems().Any(), hasGuide=GuideItem!=null;
            guidePanel.Visibility=hasWinGet || hasGuide?Visibility.Visible:Visibility.Collapsed;
            if(updateNow!=null)updateNow.IsEnabled=hasWinGet && !busy && !updating &&
                !SelectedWinGetItems().All(i=>i.Status=="Running" && ReviewedPackages.Same(i.PackageId,ReviewedPackages.Local));
            if(howToUpdate!=null)howToUpdate.Visibility=hasGuide?Visibility.Visible:Visibility.Collapsed;
            string reason=x==null?"":German?x.ReasonDe:x.Reason;
            if(x!=null && !x.HasUpdate && (x.Status=="Deferred" || x.Status=="Review"))
                reason=online?T("No update reported in this scan.","Bei dieser Prüfung wurde kein Update gemeldet."):
                    T("Select Check updates to look for new versions.","Mit Updates suchen nach neuen Versionen suchen.");
            details.Text=x==null?T("No matching entries.","Keine passenden Einträge."):
              Providers.Label(x,German)+"   ·   "+x.Name+string.Concat(new[]{x.Kind,x.Scope,x.Publisher}.Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>"   ·   "+s))+"\n"+
              (Matches(x,1)?"↑  "+(x.Feed==""?"WinGet":x.Feed)+"   ·   ":"")+x.Label+"   "+reason+"\n"+x.Id+"   "+x.Path;
        }
        void Summary()
        {
            var restart=rows.Aggregate(RebootSignal.None,(signals,item)=>signals|item.RebootSignals);
            note.Text=(restart!=RebootSignal.None?T("↻  Windows restart pending. Save your work, restart when ready, then check again.",
                "↻  Windows-Neustart ausstehend. Arbeit speichern, bei Gelegenheit neu starten und erneut prüfen.")+
                " "+UpdateText.RebootSource(restart,German)+"\n":"")+
                T("◈  Manual updates require a reviewed installer profile. Checks never install.",
                  "◈  Manuelle Updates erfordern ein geprüftes Installerprofil. Prüfungen installieren nichts.")+"   ·   "+
                (busy?T("Scanning…","Prüfung läuft…"):(online?"WinGet":T("Local inventory","Lokaler Bestand"))+"   "+(scanned==default?"":scanned.ToString("t",DisplayCulture)))+
                (Pause.Current()?T("   Ⅱ  Automation paused","   Ⅱ  Automatik pausiert"):timer.IsEnabled?T("   ·   Every 6 h while open","   ·   Alle 6 Std. bei geöffnetem Fenster"):"")+
                (warnings.Length==0?"":T("   ⚠  Incomplete scan — ","   ⚠  Unvollständig — ")+string.Join(", ",warnings));
        }
        async Task Scan(bool web,bool feeds=false)
        {
            if(busy || updating)return;
            busy=true; tools.IsEnabled=false; Describe(); Summary();
            var errors=new List<string>();
            try
            {
                rows=await Task.Run(()=>{
                    var data=Inventory.Scan(web,errors.Add);
                    if(folder!=""){
                        var extra=Inventory.Portable(folder);

                        data.AddRange(extra);
                    }
                    if(feeds)VendorMetadata.Check(data,errors.Add);
                    Safety.Apply(data);
                    try {History.Record(data.Count,data.Count(x=>Matches(x,1)),errors.Count>0,web);}
                    catch(Exception){errors.Add(T("History unavailable","Verlauf nicht verfügbar"));}
                    return data;
                });
                online=web; scanned=DateTime.Now;
                if(!web && mode==1)mode=0;
            }
            catch(Exception){errors.Add(T("Scan failed. Check access and retry.","Prüfung fehlgeschlagen. Zugriff prüfen und erneut versuchen."));}
            finally
            {
                warnings=errors.Distinct().ToArray();
                busy=false;
                tools.IsEnabled=true;
                Display(rows);
                if(warnings.Length==0)notified=false;
                else if(preferences.Warnings && !IsVisible && !notified && tray!=null)
                {
                    tray.Notice(T("Incomplete scan. Open UpdatePilot for details.","Prüfung unvollständig. Details in UpdatePilot."));
                    notified=true;
                }
            }
        }
    }
}
