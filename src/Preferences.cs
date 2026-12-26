using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Pilot
{
    internal sealed class Preferences
    {
        const string Key=@"Software\Updatenheimer";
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
                    if(key?.GetValue("Preferences") is string text)return Parse(text);
            }
            catch(Exception){return new Preferences{German=german,Feeds=false};}
            return new Preferences{German=german};
        }
        internal void Save()
        {
            using(var key=Registry.CurrentUser.CreateSubKey(Key))key.SetValue("Preferences",Encode(),RegistryValueKind.String);
        }
    }

    internal static class LocalData
    {
        internal static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Updatenheimer");
        internal static void Delete()=>Delete(Folder);

        internal static void Delete(string folder)
        {
            if(!Directory.Exists(folder))return;
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            foreach(string name in new[]{"checks.tsv","updates.tsv","paused"})
            {
                string path=Path.Combine(folder,name);
                if(!File.Exists(path))continue;
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                File.Delete(path);
            }
        }
    }

    internal static class SettingsWindow
    {
        static string T(string en,string de)=>Desktop.German?de:en;
        internal static void Open(Window owner,Preferences original,Action<Preferences> apply)=>Create(owner,original,apply).ShowDialog();

        internal static Window Create(Window owner,Preferences original,Action<Preferences> apply)
        {
            var panel=new StackPanel();
            var root=new DockPanel{Background=owner.Background,Margin=new Thickness(24,18,24,20)};
            var window=new Window{Owner=owner,Title=T("Settings","Einstellungen"),Width=Math.Min(570,SystemParameters.WorkArea.Width),
                Height=Math.Min(606,SystemParameters.WorkArea.Height),MinWidth=380,MinHeight=300,FontFamily=owner.FontFamily,FontSize=14,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=owner.Background,Foreground=owner.Foreground,
                Content=new ScrollViewer{Content=root}};
            bool hc=SystemParameters.HighContrast;
            bool dark=owner.Background is SolidColorBrush brush && brush.Color.R<128;
            Brush Surface(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            var card=hc?owner.Background:Surface(dark?"#1D2C41":"#FFFFFF");
            var muted=hc?owner.Foreground:Surface(dark?"#B6C5DC":"#435978");
            var bottom=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);root.Children.Add(panel);
            void Title(string text)=>panel.Children.Add(new TextBlock{Text=text,FontSize=17,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,6,0,10)});
            void Note(string text)=>panel.Children.Add(new TextBlock{Text=text,Foreground=muted,FontSize=13,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
            Title(T("Appearance","Darstellung"));
            ListBox Choice(string title,string options,int selected)
            {
                var row=new DockPanel{Margin=new Thickness(0,7,0,7)};
                var box=new ListBox{ItemsSource=options.Split('|'),SelectedIndex=selected,BorderThickness=new Thickness(1),
                    Background=card,Foreground=owner.Foreground,MinWidth=150};
                AutomationProperties.SetName(box,title);DockPanel.SetDock(box,Dock.Right);row.Children.Add(box);
                row.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,10,0)});
                panel.Children.Add(row);return box;
            }
            var language=Choice(T("Language","Sprache"),"English|Deutsch",original.German?1:0);
            var theme=Choice(T("Theme","Design"),T("System|Light|Dark","System|Hell|Dunkel"),(int)original.Theme);
            Title(T("Notifications and sources","Meldungen und Quellen"));
            var warnings=Choice(T("Tray warnings","Warnungen im Infobereich"),T("Off|On","Aus|Ein"),original.Warnings?1:0);
            var feeds=Choice(T("Optional GitHub and Node.js checks","Optionale GitHub- und Node.js-Prüfungen"),T("Off|On","Aus|Ein"),original.Feeds?1:0);
            Note(T("Startup integration is unavailable in this preview. Use Schedules for an optional daily check.",
                "Start mit Windows ist in dieser Vorschau nicht verfügbar. Für eine tägliche Prüfung Zeitpläne verwenden."));
            Title(T("Local data","Lokale Daten"));
            Note(T("History and pauses stay on this device. No account or telemetry. Imports contain settings only, never update permissions.",
                "Verlauf und Pausen bleiben auf diesem Gerät. Kein Konto, keine Telemetrie. Importe enthalten nur Einstellungen, niemals Update-Berechtigungen."));
            var actions=new WrapPanel();panel.Children.Add(actions);
            Button Action(string text,Action run,bool primary=false)
            {
                var button=new Button{Content=text,Padding=new Thickness(11,7,11,7),Margin=new Thickness(0,0,6,6)};
                if(!hc){button.Template=Desktop.Rounded;button.Background=primary?Surface("#1555BA"):card;button.Foreground=primary?Brushes.White:owner.Foreground;}
                AutomationProperties.SetName(button,text);button.Click+=(_,e)=>{try{run();}catch(Exception){MessageBox.Show(window,T("Check file access and settings.","Dateizugriff und Einstellungen prüfen."));}};
                actions.Children.Add(button);return button;
            }
            Preferences Get()=>new Preferences{German=language.SelectedIndex==1,Theme=(Theme)theme.SelectedIndex,
                Warnings=warnings.SelectedIndex==1,Feeds=feeds.SelectedIndex==1};
            void Set(Preferences value){language.SelectedIndex=value.German?1:0;theme.SelectedIndex=(int)value.Theme;
                warnings.SelectedIndex=value.Warnings?1:0;feeds.SelectedIndex=value.Feeds?1:0;}
            Action(T("Local diagnostics","Lokale Diagnose"),()=>{
                using(var process=System.Diagnostics.Process.GetCurrentProcess())
                    MessageBox.Show(window,T("Process memory","Prozessspeicher")+"  "+(process.WorkingSet64/1048576.0).ToString("N1",Desktop.DisplayCulture)+" MiB\n"+
                        T("Windows high contrast","Windows-Kontrastmodus")+"  "+(hc?T("On","Ein"):T("Off","Aus")));
            });
            Action(T("Import","Importieren"),()=>{
                var picker=new OpenFileDialog{Filter="Updatenheimer|*.upsettings"};
                if(picker.ShowDialog(window)!=true)return;
                var file=new FileInfo(picker.FileName);
                if(file.Length>128 || (file.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
                Set(Preferences.Parse(File.ReadAllText(file.FullName)));
            });
            Action(T("Export","Exportieren"),()=>{
                var picker=new SaveFileDialog{FileName="Updatenheimer.upsettings",Filter="Updatenheimer|*.upsettings"};
                if(picker.ShowDialog(window)==true)File.WriteAllText(picker.FileName,Get().Encode());
            });
            Action(T("Reset","Zurücksetzen"),()=>Set(new Preferences{German=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de"}));
            Action(T("Delete local data","Lokale Daten löschen"),()=>{
                if(MessageBox.Show(window,T("Delete check history, update outcomes and pause markers? Settings stay.",
                    "Prüfverlauf, Update-Ergebnisse und Pausen löschen? Einstellungen bleiben."),window.Title,
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)LocalData.Delete();
            });
            var cancel=Action(T("Cancel","Abbrechen"),window.Close);cancel.IsCancel=true;
            var save=Action(T("Save changes","Änderungen speichern"),()=>{var value=Get();value.Save();Appearance.Save(value.Theme);apply(value);window.Close();},true);save.IsDefault=true;
            return window;
        }
    }
}
