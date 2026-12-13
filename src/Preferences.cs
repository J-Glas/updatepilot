using System;
using System.IO;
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

        internal static void Open(Window owner,Preferences original,Action<Preferences> apply)
        {
            string T(string en,string de)=>Desktop.German?de:en;
            var panel=new StackPanel{Margin=new Thickness(18)};
            var window=new Window{Owner=owner,Title=T("Settings","Einstellungen"),Width=480,Height=Math.Min(620,SystemParameters.WorkArea.Height),
                WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=owner.Background,Foreground=owner.Foreground,
                Content=new ScrollViewer{Content=panel}};
            void Note(string text)=>panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)});
            ComboBox Choice(string title,string options)
            {
                Note(title);
                var box=new ComboBox{ItemsSource=options.Split('|')};
                AutomationProperties.SetName(box,title);panel.Children.Add(box);return box;
            }
            var language=Choice(T("Language","Sprache"),"English|Deutsch");
            var theme=Choice(T("Appearance","Darstellung"),T("System|Light|Dark","System|Hell|Dunkel"));
            var warnings=Choice(T("Tray warnings","Warnungen im Infobereich"),T("Off|On","Aus|Ein"));
            var feeds=Choice(T("Allow optional GitHub and Node.js checks","Optionale GitHub- und Node.js-Prüfungen zulassen"),T("No|Yes","Nein|Ja"));
            void Set(Preferences p)
            {
                language.SelectedIndex=p.German?1:0;theme.SelectedIndex=(int)p.Theme;
                warnings.SelectedIndex=p.Warnings?1:0;feeds.SelectedIndex=p.Feeds?1:0;
            }
            Preferences Get()=>new Preferences{German=language.SelectedIndex==1,Theme=(Theme)theme.SelectedIndex,
                Warnings=warnings.SelectedIndex==1,Feeds=feeds.SelectedIndex==1};
            Set(original);
            Note(T("Local history and queue. No telemetry. Use History to delete records. Startup registration is unavailable. Import excludes update permissions.",
                "Lokaler Verlauf und Warteschlange. Keine Telemetrie. Einträge im Verlauf löschen. Autostart nicht verfügbar. Import ohne Update-Berechtigungen."));
            void Button(string text,Action action)
            {
                var control=new Button{Content=text,Margin=new Thickness(0,4,0,0),Padding=new Thickness(6)};
                control.Click+=(_,e)=>{try{action();}catch(Exception){MessageBox.Show(window,T("Check file access and settings.","Dateizugriff und Einstellungen prüfen."));}};
                panel.Children.Add(control);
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
            Button(T("Reset preferences","Einstellungen zurücksetzen"),()=>Set(new Preferences{German=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="de"}));
            Button(T("Save","Speichern"),()=>{var value=Get();value.Save();Appearance.Save(value.Theme);apply(value);window.Close();});
            window.ShowDialog();
        }
    }
}
