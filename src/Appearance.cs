using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Pilot
{
    internal enum Theme { System, Light, Dark }

    internal static class Appearance
    {
        const string Settings=@"Software\Updatenheimer";
        const string WindowsSettings=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        internal static Theme Load()
        {
            try
            {
                using(var key=Registry.CurrentUser.OpenSubKey(Settings))
                    return Parse(key?.GetValue("Theme") as string);
            }
            catch(Exception){return Theme.System;}
        }

        internal static Theme Parse(string text) =>
            text=="Dark"?Theme.Dark:text=="Light"?Theme.Light:Theme.System;

        internal static void Save(Theme value)
        {
            using(var key=Registry.CurrentUser.CreateSubKey(Settings))
                key.SetValue("Theme",value.ToString(),RegistryValueKind.String);
        }

        internal static bool WindowsDark()
        {
            try
            {
                using(var key=Registry.CurrentUser.OpenSubKey(WindowsSettings))
                    return key?.GetValue("AppsUseLightTheme") is int value && value==0;
            }
            catch(Exception){return false;}
        }

        internal static bool Dark(Theme choice,bool windowsDark) =>
            choice==Theme.System?windowsDark:choice==Theme.Dark;

        [DllImport("dwmapi.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);

        internal static void Caption(IntPtr hwnd,bool dark)
        {
            if(hwnd==IntPtr.Zero)return;
            int value=dark?1:0;
            DwmSetWindowAttribute(hwnd,20,ref value,sizeof(int));
        }
    }
}
