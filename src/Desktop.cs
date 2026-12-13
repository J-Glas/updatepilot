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
        readonly TextBox search = new TextBox { Width=210,BorderThickness=new Thickness(0), Padding=new Thickness(9,6,9,6) };
        readonly TextBlock note = new TextBlock {TextWrapping=TextWrapping.Wrap};
        readonly TextBlock details = new TextBlock {TextWrapping=TextWrapping.Wrap, LineHeight=23};
        readonly DataGrid grid = new DataGrid {
            AutoGenerateColumns=false, IsReadOnly=true, CanUserReorderColumns=true,
            SelectionMode=DataGridSelectionMode.Extended, HeadersVisibility=DataGridHeadersVisibility.Column,
            BorderThickness=new Thickness(0), GridLinesVisibility=DataGridGridLinesVisibility.None,
            RowHeight=42,ColumnHeaderHeight=36,EnableRowVirtualization=true
        };
        readonly WrapPanel tools=new WrapPanel(), filters=new WrapPanel();
        readonly DockPanel root = new DockPanel {Margin=new Thickness(26,20,26,20)};
        readonly Border footer=new Border {Padding=new Thickness(16,10,16,10),CornerRadius=new CornerRadius(8)};
        readonly ActivityPanel activity=new ActivityPanel();
        readonly StackPanel checks=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        readonly Border overview=new Border{CornerRadius=new CornerRadius(12),Padding=new Thickness(20,15,20,15)};
        readonly Border searchBox=new Border{CornerRadius=new CornerRadius(7),VerticalAlignment=VerticalAlignment.Center};
        readonly TextBlock placeholder=new TextBlock{IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(11,0,0,0)};
        TimeSpan scanDuration;
        Brush Muted=>contrast?Foreground:ColorOf(dark?"#B6C5DC":"#435978");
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
            var top=new DockPanel{Margin=new Thickness(0,0,0,16)};
            DockPanel.SetDock(tools,Dock.Right);
            tools.VerticalAlignment=VerticalAlignment.Center;
            top.Children.Add(tools);
            var identity=new StackPanel{Orientation=Orientation.Horizontal};
            identity.Children.Add(new Border{Background=Accent,Width=34,Height=34,CornerRadius=new CornerRadius(10),
                Child=new TextBlock{Text="↑",FontSize=23,FontWeight=FontWeights.Bold,Foreground=Brushes.White,
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
            identity.Children.Add(new TextBlock{Text="UpdatePilot",FontSize=22,FontWeight=FontWeights.SemiBold,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)});
            top.Children.Add(identity);
            Place(top,Dock.Top);
            var summary=new DockPanel();
            DockPanel.SetDock(checks,Dock.Right);summary.Children.Add(checks);
            summary.Children.Add(activity);
            overview.Child=summary;
            Place(overview,Dock.Top);
            note.Margin=new Thickness(0,8,0,0);
            Place(note,Dock.Top);
            var find=new DockPanel{Margin=new Thickness(0,14,0,10)};
            DockPanel.SetDock(searchBox,Dock.Right);
            var field=new Grid();
            field.Children.Add(search);
            field.Children.Add(placeholder);
            searchBox.Child=field;
            find.Children.Add(searchBox);
            find.Children.Add(filters);
            Place(find,Dock.Top);
            SizeChanged+=(_,e)=>{
                bool small=e.NewSize.Width<880;
                root.Margin=small?new Thickness(14,10,14,10):new Thickness(26,20,26,20);
                search.Width=small?134:210;
                overview.Padding=small?new Thickness(14,8,14,8):new Thickness(20,15,20,15);
                top.Margin=new Thickness(0,0,0,small?8:16);
                find.Margin=new Thickness(0,small?6:14,0,small?6:10);
                if(grid.Columns.Count>3)grid.Columns[3].Visibility=small?Visibility.Collapsed:Visibility.Visible;
            };
            DockPanel.SetDock(guidePanel,Dock.Right);
            bottom.Children.Add(guidePanel);
            bottom.Children.Add(new ScrollViewer {Content=details,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=108});
            AutomationProperties.SetAutomationId(footer,"SelectionDetails");
            footer.Child=bottom;
            footer.Margin=new Thickness(0,12,0,0);
            Place(footer,Dock.Bottom);
            root.Children.Add(grid);
            search.TextChanged+=(_,e)=>{placeholder.Visibility=search.Text==""?Visibility.Visible:Visibility.Collapsed;Filter();};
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

        internal static readonly ControlTemplate Rounded=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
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
                Margin=panel==guidePanel?new Thickness(8,3,0,3):new Thickness(2,0,2,0),BorderThickness=new Thickness(0)};
            if(!SystemParameters.HighContrast)
            {
                b.Template=Rounded;
                b.Background=Brushes.Transparent;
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
            Preferences.Open(this,preferences,ApplyPreferences);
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

        internal void ApplyPreferences(Preferences value)
        {
            preferences=value;German=value.German;choice=value.Theme;Render();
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
            grid.AlternatingRowBackground=grid.Background;
            grid.GridLinesVisibility=DataGridGridLinesVisibility.Horizontal;
            grid.HorizontalGridLinesBrush=hc?SystemColors.WindowTextBrush:ColorOf(dark?"#283950":"#E9EFF6");
            grid.Resources[SystemColors.HighlightBrushKey]=hc?SystemColors.HighlightBrush:ColorOf(dark?"#234572":"#DCEBFF");
            grid.Resources[SystemColors.HighlightTextBrushKey]=hc?SystemColors.HighlightTextBrush:Foreground;
            grid.Resources[SystemColors.InactiveSelectionHighlightBrushKey]=grid.Resources[SystemColors.HighlightBrushKey];
            grid.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey]=grid.Resources[SystemColors.HighlightTextBrushKey];
            var header=new Style(typeof(System.Windows.Controls.Primitives.DataGridColumnHeader));
            header.Setters.Add(new Setter(Control.BackgroundProperty,Background));
            header.Setters.Add(new Setter(Control.ForegroundProperty,Muted));
            header.Setters.Add(new Setter(Control.FontSizeProperty,12.0));
            header.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,0,0,0)));
            header.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));
            grid.ColumnHeaderStyle=header;
            tools.Children.Clear();checks.Children.Clear();guidePanel.Children.Clear();
            ActionButton(tools,T("History","Verlauf"),()=>History.Open(this));
            ActionButton(tools,T("Settings","Einstellungen"),Settings);
            var more=new ContextMenu{Background=grid.Background,Foreground=Foreground};
            var menuButton=ActionButton(tools,T("More  ▾","Mehr  ▾"),()=>more.IsOpen=true);
            menuButton.ContextMenu=more;
            more.PlacementTarget=menuButton;
            more.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
            void Option(string title,Action run,bool enabled=true)
            {
                var entry=new MenuItem{Header=title,IsEnabled=enabled,Padding=new Thickness(10,6,10,6)};
                entry.Click+=(_,e)=>run();more.Items.Add(entry);
            }
            Option(T("Local scan","Lokal prüfen"),async ()=>await Scan(false));
            Option(T("More sources","Weitere Quellen"),async ()=>{
                if(MessageBox.Show(this,T("Check WinGet, GitHub CLI, PowerShell and Node.js online?",
                    "WinGet, GitHub CLI, PowerShell und Node.js online prüfen?"),"UpdatePilot",MessageBoxButton.YesNo,
                    MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)await Scan(true,true);
            },preferences.Feeds);
            Option(folder==""?T("Portable folder","Portabler Ordner"):T("Remove folder","Ordner abwählen"),async ()=>{
                if(folder=="")
                {
                    using(var picker=new System.Windows.Forms.FolderBrowserDialog())
                    {
                        if(picker.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
                        folder=picker.SelectedPath;
                    }
                }
                else folder="";
                Render();await Scan(false);
            });
            more.Items.Add(new Separator());
            Option(timer.IsEnabled?T("Stop six-hour checks","Sechsstündliche Prüfung stoppen"):
                T("Check every 6 h while open","Alle 6 Std. bei geöffnetem Fenster prüfen"),()=>{timer.IsEnabled=!timer.IsEnabled;Render();});
            Option(T("Schedules","Zeitpläne"),Schedules);
            Option(T("Migration preview","Migrationsvorschau"),Preview);
            Option(T("Hide to tray","Im Infobereich ausblenden"),ToTray);
            ActionButton(checks,T("Queue","Warteschlange"),()=>PolicyWindow.Open(this,grid.SelectedItem as Item));
            ActionButton(checks,T("↻   Check updates","↻   Updates suchen"),async ()=>await Scan(true),true)
                .ToolTip=T("Check WinGet. No installation.","WinGet prüfen. Keine Installation.");
            updateNow=ActionButton(guidePanel,T("Update now","Jetzt aktualisieren"),UpdateSelected,true);
            howToUpdate=ActionButton(guidePanel,T("How to update","Update-Anleitung"),Guide);
            note.Foreground=hc?Foreground:ColorOf(dark?"#FFB56B":"#934600");
            AutomationProperties.SetLiveSetting(note,AutomationLiveSetting.Polite);
            AutomationProperties.SetName(details,T("Application details","Anwendungsdetails"));
            AutomationProperties.SetName(search,T("Search registrations","Einträge suchen"));
            placeholder.Text=T("Search apps","Apps suchen");
            placeholder.Foreground=activity.Detail.Foreground=Muted;
            searchBox.Background=footer.Background;
            search.Background=Brushes.Transparent;
            overview.Background=hc?Background:ColorOf(dark?"#172D4B":"#E3EEFF");
            AutomationProperties.SetName(grid,T("Software inventory","Softwarebestand"));
            grid.Columns.Clear();
            void Column(string title,string field,int width) {
                var style=new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center));
                style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(9,0,4,0)));
                style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
                if(field=="Label" && !hc)
                {
                    style.Setters.Add(new Setter(TextBlock.ForegroundProperty,Muted));
                    foreach(string status in new[]{"Running","Conflict","Deferred"})
                    {
                        var trigger=new DataTrigger{Binding=new Binding("Status"),Value=status};
                        trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty,note.Foreground));
                        style.Triggers.Add(trigger);
                    }
                }
                if(field=="Name" || field=="Available")style.Setters.Add(new Setter(TextBlock.FontWeightProperty,FontWeights.SemiBold));
                if(field=="Available" && !hc)style.Setters.Add(new Setter(TextBlock.ForegroundProperty,dark?ColorOf("#A1C9FF"):Accent));
                grid.Columns.Add(new DataGridTextColumn {Header=title, ElementStyle=style, Binding=new Binding(field),
                    Width=new DataGridLength(width,DataGridLengthUnitType.Star),MinWidth=95});
            }
            Column(T("Application","Anwendung"),"Name",30);
            Column(T("Installed","Installiert"),"Version",15);
            Column(T("Available","Verfügbar"),"Available",15);
            Column(T("Source","Quelle"),"Source",14);
            Column("Status","Label",21);
            grid.Columns.Last().MinWidth=180;
            if(ActualWidth>0 && ActualWidth<880)grid.Columns[3].Visibility=Visibility.Collapsed;
            Filters(); Filter(); Summary();
        }
        void Filters()
        {
            filters.Children.Clear();
            var labels=new[]{T("All","Alle"),"Updates",T("Open","Aktiv"),T("Conflicts","Konflikte"),T("Deferred","Vertagt")};
            for(int i=0;i<labels.Length;i++){
                int k=i;
                var tab=ActionButton(filters,labels[i]+"  "+rows.Count(x=>Matches(x,k)),()=>{mode=k;Filters();Filter();},mode==k);
                tab.FontSize=13;tab.Padding=new Thickness(7,6,7,6);
                if(!contrast)
                {
                    tab.Foreground=mode==k?(dark?ColorOf("#AACFFF"):Accent):Muted;
                    tab.Background=mode==k?overview.Background:Brushes.Transparent;
                }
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
            if(x?.Status=="Running" && x.HasUpdate)
                reason=T("Update has not started. ","Update noch nicht gestartet. ")+reason;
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
            var messages=new List<string>();
            if(restart!=RebootSignal.None)messages.Add(T("↻  Restart pending. ","↻  Neustart ausstehend. ")+UpdateText.RebootSource(restart,German));
            if(Pause.Current())messages.Add(T("Ⅱ  Automation paused","Ⅱ  Automatik pausiert"));
            else if(timer.IsEnabled)messages.Add(T("◷  Checks every 6 h while open","◷  Prüfung alle 6 Std. bei geöffnetem Fenster"));
            if(warnings.Length>0)messages.Add(T("⚠  Incomplete scan · ","⚠  Unvollständig · ")+string.Join(", ",warnings));
            note.Text=string.Join("    ",messages);
            note.Visibility=messages.Count==0?Visibility.Collapsed:Visibility.Visible;
            if(busy)return;
            int count=rows.Count(x=>x.HasUpdate);
            string title=warnings.Length!=0?T("Review scan results","Prüfergebnis prüfen"):
                !online && count==0?T("Local inventory","Lokaler Bestand"):
                count==0?T("No updates found","Keine Updates gefunden"):
                count==1?T("1 update available","1 Update verfügbar"):
                count+T(" updates available"," Updates verfügbar");
            string last=rows.Count+T(" entries"," Einträge");
            if(scanned!=default)last+="    ·    "+(online?"WinGet":T("Local","Lokal"))+"  "+scanned.ToString("t",DisplayCulture)+
                T("    ·    Duration  ","    ·    Dauer  ")+ActivityPanel.Clock(scanDuration);
            activity.End(title,last);
        }
        async Task Scan(bool web,bool feeds=false)
        {
            if(busy || updating)return;
            busy=true;tools.IsEnabled=checks.IsEnabled=false;Describe();Summary();
            activity.Begin(ActivityPanel.ScanLabel(ScanStep.Registry,German),German);
            void Report(ScanStep phase)=>Dispatcher.Invoke(()=>activity.Step(ActivityPanel.ScanLabel(phase,German)));
            var errors=new List<string>();
            try
            {
                rows=await Task.Run(()=>{
                    var data=Inventory.Scan(web,errors.Add,out _,Report);
                    if(folder!=""){
                        Report(ScanStep.Folder);
                        var extra=Inventory.Portable(folder);

                        data.AddRange(extra);
                    }
                    if(feeds){Report(ScanStep.Feeds);VendorMetadata.Check(data,errors.Add);}
                    Report(ScanStep.Safety);
                    Safety.Apply(data);
                    Report(ScanStep.History);
                    try {History.Record(data.Count,data.Count(x=>Matches(x,1)),errors.Count>0,web);}
                    catch(Exception){errors.Add(T("History unavailable","Verlauf nicht verfügbar"));}
                    return data;
                });
                online=web; scanned=DateTime.Now;
                if(!web && mode==1)mode=0;
            }
            catch(Exception){scanned=default;errors.Add(T("Scan failed. Check access and retry.","Prüfung fehlgeschlagen. Zugriff prüfen und erneut versuchen."));}
            finally
            {
                warnings=errors.Distinct().ToArray();
                busy=false;
                scanDuration=activity.Elapsed;
                tools.IsEnabled=checks.IsEnabled=true;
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
