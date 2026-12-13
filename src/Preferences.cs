using System;
using System.IO;
using System.Windows.Media;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Pilot
{
    internal sealed class Preferences
    {
        const string Key=@"Software\UpdatePilot";
        internal bool German,Warnings=true,Feeds=true;
        internal Theme Theme;
        internal string Encode()=>"UP1|"+(German?"de":"en")+"|"+Theme+"|"+(Warnings?"1":"0")+"|"+(Feeds?"1":"0");
        internal static Preferences Parse(string text)
        {
            var fields=text.Split('|');
            if(fields.Length!=5)throw new InvalidDataException();
            var value=new Preferences{German=fields[1]=="de",Theme=Appearance.Parse(fields[2]),Warnings=fields[3]=="1",Feeds=fields[4]=="1"};
            if(text!=value.Encode())throw new InvalidDataException();
            return value;
        }
        internal static Preferences Load(bool german)
        {
            try
            {
                using(var key=Registry.CurrentUser.OpenSubKey(Key))
                    if(key?.GetValue("Preferences") is string s)return Parse(s);
            }
            catch(Exception){return new Preferences{German=german,Feeds=false};}
            return new Preferences{German=german};
        }
        internal void Save()
        {
            using(var key=Registry.CurrentUser.CreateSubKey(Key))key.SetValue("Preferences",Encode(),RegistryValueKind.String);
        }

        internal static void Open(Window owner,Preferences original,Action<Preferences> apply)=>
            Create(owner,original,apply).ShowDialog();

        static readonly ControlTemplate Segment=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
          <ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'>
            <Border CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'
                BorderThickness='2' Padding='{TemplateBinding Padding}'>
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsSelected' Value='True'>
                <Setter Property='Background' Value='#1555BA'/><Setter Property='Foreground' Value='White'/>
              </Trigger>
              <Trigger Property='IsMouseOver' Value='True'><Setter Property='BorderBrush' Value='#419CF4'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter Property='BorderBrush' Value='#F49432'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>");

        internal static Window Create(Window owner,Preferences original,Action<Preferences> apply)
        {
            string T(string en,string de)=>Desktop.German?de:en;
            var panel=new StackPanel();
            var root=new DockPanel{Background=owner.Background,Margin=new Thickness(24,18,24,20)};
            var window=new Window{Owner=owner,Title=T("Settings","Einstellungen"),Width=Math.Min(570,SystemParameters.WorkArea.Width),
                Height=Math.Min(606,SystemParameters.WorkArea.Height),MinWidth=380,MinHeight=300,FontFamily=owner.FontFamily,FontSize=14,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=owner.Background,Foreground=owner.Foreground,Content=root};
            bool hc=SystemParameters.HighContrast;
            bool dark=owner.Background is SolidColorBrush brush && brush.Color.R<128;
            Brush Surface(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            var card=hc?owner.Background:Surface(dark?"#1D2C41":"#FFFFFF");
            var muted=hc?owner.Foreground:Surface(dark?"#B6C5DC":"#435978");
            var bottom=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
            root.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            void Title(string text)=>panel.Children.Add(new TextBlock{Text=text,FontSize=17,FontWeight=FontWeights.SemiBold,
                Margin=new Thickness(0,6,0,10)});
            void Note(string text)=>panel.Children.Add(new TextBlock{Text=text,Foreground=muted,FontSize=13,
                TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
            StackPanel Group()
            {
                var group=new StackPanel();
                panel.Children.Add(new Border{Background=card,CornerRadius=new CornerRadius(10),Child=group,
                    Margin=new Thickness(0,0,0,12),Padding=new Thickness(16,6,16,6)});
                return group;
            }
            Title(T("Appearance","Darstellung"));
            var current=Group();
            ListBox Choice(string title,string options)
            {
                var row=new DockPanel{Margin=new Thickness(0,7,0,7)};
                var layout=new FrameworkElementFactory(typeof(StackPanel));
                layout.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
                var box=new ListBox{ItemsSource=options.Split('|'),ItemsPanel=new ItemsPanelTemplate(layout),
                    BorderThickness=new Thickness(0),Background=card,Foreground=owner.Foreground};
                ScrollViewer.SetHorizontalScrollBarVisibility(box,ScrollBarVisibility.Disabled);
                if(!hc)
                {
                    var item=new Style(typeof(ListBoxItem));
                    item.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(11,7,11,7)));
                    item.Setters.Add(new Setter(Control.ForegroundProperty,muted));
                    item.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));
                    item.Setters.Add(new Setter(Control.TemplateProperty,Segment));
                    box.ItemContainerStyle=item;
                }
                box.SelectionChanged+=(_,e)=>{
                    if(box.SelectedIndex<0 && e.RemovedItems.Count>0)box.SelectedItem=e.RemovedItems[0];
                };
                AutomationProperties.SetName(box,title);DockPanel.SetDock(box,Dock.Right);
                row.Children.Add(box);
                row.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,
                    Margin=new Thickness(0,0,10,0)});
                current.Children.Add(row);return box;
            }
            var language=Choice(T("Language","Sprache"),"English|Deutsch");
            var theme=Choice(T("Theme","Design"),T("System|Light|Dark","System|Hell|Dunkel"));
            Title(T("Notifications and sources","Meldungen und Quellen"));
            current=Group();
            var warnings=Choice(T("Tray warnings","Warnungen im Infobereich"),T("Off|On","Aus|Ein"));
            var feeds=Choice(T("Optional GitHub and Node.js checks","Optionale GitHub- und Node.js-Prüfungen"),T("Off|On","Aus|Ein"));
            void Set(Preferences p)
            {
                language.SelectedIndex=p.German?1:0;theme.SelectedIndex=(int)p.Theme;
                warnings.SelectedIndex=p.Warnings?1:0;feeds.SelectedIndex=p.Feeds?1:0;
            }
            Preferences Get()=>new Preferences{German=language.SelectedIndex==1,Theme=(Theme)theme.SelectedIndex,
                Warnings=warnings.SelectedIndex==1,Feeds=feeds.SelectedIndex==1};
            Set(original);
            Title(T("Local data","Lokale Daten"));
            Note(T("History stays on this device. No telemetry. Imports exclude update permissions.",
                "Der Verlauf bleibt auf diesem Gerät. Keine Telemetrie. Import ohne Update-Berechtigungen."));
            WrapPanel actions=new WrapPanel();
            panel.Children.Add(actions);
            Button Button(string text,Action action,bool primary=false)
            {
                var control=new Button{Content=text,Margin=new Thickness(0,0,6,6),Padding=new Thickness(11,7,11,7)};
                if(!hc)
                {
                    control.Template=Desktop.Rounded;
                    control.Background=primary?Surface("#1555BA"):card;
                    control.Foreground=primary?Brushes.White:owner.Foreground;
                    control.BorderBrush=Brushes.Transparent;
                }
                control.Click+=(_,e)=>{try{action();}catch(Exception){MessageBox.Show(window,T("Check file access and settings.","Dateizugriff und Einstellungen prüfen."));}};
                actions.Children.Add(control);return control;
            }
            Button(T("Local diagnostics","Lokale Diagnose"),()=>{
                using(var process=System.Diagnostics.Process.GetCurrentProcess())
                {
                    var memory=(process.WorkingSet64/1048576.0).ToString("N1",Desktop.DisplayCulture);
                    MessageBox.Show(window,T("Process memory","Prozessspeicher")+"  "+memory+" MiB\n"+
                        T("Windows high contrast","Windows-Kontrastmodus")+"  "+
                        (SystemParameters.HighContrast?T("On","Ein"):T("Off","Aus"))+"\n"+
                        (Pause.Current()?T("Ⅱ Paused","Ⅱ Pausiert"):T("◇ Checks available","◇ Prüfungen verfügbar")));
                }
            });
            Button(T("Import","Importieren"),()=>{
                var picker=new OpenFileDialog{Filter="UpdatePilot|*.upsettings"};
                if(picker.ShowDialog(window)!=true)return;
                var file=new FileInfo(picker.FileName);
                if(file.Length>128 || (file.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
                Set(Parse(File.ReadAllText(file.FullName)));
            });
            Button(T("Export","Exportieren"),()=>{
                var picker=new SaveFileDialog{FileName="UpdatePilot.upsettings",Filter="UpdatePilot|*.upsettings"};
                if(picker.ShowDialog(window)==true)File.WriteAllText(picker.FileName,Get().Encode());
            });
            Button(T("Reset","Zurücksetzen"),()=>Set(new Preferences{German=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de"}));
            actions=bottom;
            Button(T("Cancel","Abbrechen"),window.Close).IsCancel=true;
            Button(T("Save changes","Änderungen speichern"),()=>{
                var value=Get();value.Save();Appearance.Save(value.Theme);apply(value);window.Close();
            },true);
            return window;
        }
    }
}
