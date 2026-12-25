using System;
using System.IO;
using System.Globalization;
using System.Drawing;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

namespace Pilot
{
    internal static class Pause
    {
        static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UpdatePilot");
        static readonly string Marker=Path.Combine(Folder,"paused");
        internal static bool Active(string value,DateTime now) =>
            !DateTime.TryParseExact(value,"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var until)
            || until.Kind!=DateTimeKind.Utc || now<until;

        static void CheckPath(string path)
        {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
        }

        internal static bool Current()
        {
            try
            {
                if(!Directory.Exists(Folder))return false;
                CheckPath(Folder);
                if(!File.Exists(Marker))return false;
                CheckPath(Marker);
                if(new FileInfo(Marker).Length>64)return true;
                return Active(File.ReadAllText(Marker),DateTime.UtcNow);
            }
            catch(FileNotFoundException){return false;}
            catch(DirectoryNotFoundException){return false;}
            catch(Exception){return true;}
        }

        internal static void Set(DateTime? until)
        {
            Directory.CreateDirectory(Folder);
            CheckPath(Folder);
            if(File.Exists(Marker))CheckPath(Marker);
            if(!until.HasValue){File.Delete(Marker);return;}
            string temp=Path.Combine(Folder,Guid.NewGuid().ToString("N"));
            try
            {
                using(var file=new StreamWriter(new FileStream(temp,FileMode.CreateNew,FileAccess.Write)))
                    file.Write(until.Value.ToString("O",CultureInfo.InvariantCulture));
                if(File.Exists(Marker))File.Replace(temp,Marker,null);
                else File.Move(temp,Marker);
            }
            finally
            {
                if(File.Exists(temp))File.Delete(temp);
            }
        }
    }

    internal sealed class Tray : IDisposable
    {
        [DllImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern bool DestroyIcon(IntPtr icon);
        readonly Forms.NotifyIcon icon=new Forms.NotifyIcon();
        readonly Forms.ContextMenuStrip menu=new Forms.ContextMenuStrip();
        readonly Action show,check,deferred,exit,refresh;
        static string T(string en,string de)=>Desktop.German?de:en;

        internal static Icon CreateIcon()
        {
            using(var bmp=new Bitmap(32,32))
            using(var g=Graphics.FromImage(bmp))
            using(var stroke=new Pen(Color.White,3))
            {
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.RoyalBlue,0,0,32,32);
                g.DrawLines(stroke,new[]{new Point(7,18),new Point(16,8),new Point(25,18)});
                g.DrawLine(stroke,16,9,16,25);
                var handle=bmp.GetHicon();
                try{return (Icon)Icon.FromHandle(handle).Clone();}
                finally{DestroyIcon(handle);}
            }
        }

        internal Tray(Action show,Action check,Action deferred,Action exit,Action refresh)
        {
            this.show=show; this.check=check; this.deferred=deferred; this.exit=exit; this.refresh=refresh;
            icon.Text="UpdatePilot";
            icon.Icon=CreateIcon();
            icon.DoubleClick+=(_,e)=>show();
            icon.BalloonTipClicked+=(_,e)=>show();
            icon.ContextMenuStrip=menu;
            menu.Opening+=(_,e)=>{Build();e.Cancel=false;};
            Build();
            icon.Visible=true;
        }

        void Change(DateTime? until)
        {
            try{Pause.Set(until);refresh();}
            catch(Exception){Notice(T("Cannot change pause settings.","Pause nicht änderbar."));}
        }
        void Build()
        {
            for(int i=menu.Items.Count-1;i>=0;i--)menu.Items[i].Dispose();
            void Add(string name,Action action)=>menu.Items.Add(name,null,(_,e)=>action());
            Add(T("Open UpdatePilot","UpdatePilot öffnen"),show);
            Add(T("Check WinGet","WinGet prüfen"),check);
            Add(T("View deferred","Zurückgestellte anzeigen"),deferred);
            menu.Items.Add(new Forms.ToolStripSeparator());
            if(Pause.Current())Add(T("Resume automation","Automatik fortsetzen"),()=>Change(null));
            Add(T("Pause for one hour","Eine Stunde pausieren"),()=>Change(DateTime.UtcNow.AddHours(1)));
            Add(T("Pause until tomorrow","Bis morgen pausieren"),()=>Change(DateTime.Today.AddDays(1).ToUniversalTime()));
            Add(T("Pause until resumed","Unbefristet pausieren"),()=>Change(DateTime.SpecifyKind(DateTime.MaxValue,DateTimeKind.Utc)));
            menu.Items.Add(new Forms.ToolStripSeparator());
            Add(T("Exit","Beenden"),exit);
        }
        public void Notice(string message)=>icon.ShowBalloonTip(5000,"UpdatePilot",message,Forms.ToolTipIcon.Warning);
        public void Dispose()
        {
            icon.Visible=false;
            icon.Icon?.Dispose();
            icon.Dispose();
            menu.Dispose();
        }
    }
}
