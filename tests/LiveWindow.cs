using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pilot
{
    internal static class LiveWindow
    {
        // Load the shipped assembly. Do not copy real inventory or screenshots into test output.
        internal static void Verify()
        {
            var elapsed=Stopwatch.StartNew();
            var app=Assembly.LoadFrom(Path.GetFullPath("out/preview3/Updatenheimer.exe"));
            var window=(Window)Activator.CreateInstance(app.GetType("Pilot.Desktop",true));
            window.WindowStartupLocation=WindowStartupLocation.Manual;
            window.ShowActivated=false;
            window.ShowInTaskbar=false;
            window.Left=-20000;
            window.Show();
            Console.WriteLine("First window "+elapsed.ElapsedMilliseconds+" ms");
            var panel=(DockPanel)window.Content;
            var grid=(DataGrid)panel.Children[panel.Children.Count-1];
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
            var frame=new DispatcherFrame();
            timer.Tick+=(_,e)=>{
                if(grid.Items.Count>0 || elapsed.Elapsed.TotalSeconds>30)frame.Continue=false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            Console.WriteLine($"Shipped window {grid.Items.Count} entries in {elapsed.ElapsedMilliseconds} ms. Test process {Process.GetCurrentProcess().WorkingSet64/1048576} MiB.");
            window.Close();
            if(grid.Items.Count==0)throw new Exception("No inventory in shipped window");
        }
    }
}
