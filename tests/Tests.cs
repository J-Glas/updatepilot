using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.IO;
namespace Pilot
{
    internal static class Tests
    {
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                SafetyTests.Run();
                InventoryTests.Run();
                var x=new Item{Name="Äpfel",Available="2"};
                if(!Desktop.Matches(x,1)||Desktop.Matches(x,2)||!Desktop.Contains(x,"äpf"))throw new Exception("Filter");
                var win=new Desktop();
                win.WindowStartupLocation=WindowStartupLocation.Manual;
                win.Left=-20000;
                win.ShowActivated=false;
                win.ShowInTaskbar=false;
                win.Show();
                win.Arrange(new Rect(0,0,1080,690));
                win.UpdateLayout();
                if(win.ActualWidth<660)throw new Exception("Layout");
                win.Close();
                Console.WriteLine("PASS safety, inventory, filters and window layout");
                if(args.Contains("--live")){
                    var list=Program.Scan(true,w=>Console.WriteLine("Warning "+w));
                    Console.WriteLine($"Entries {list.Count}, updates {list.Count(i=>Desktop.Matches(i,1))}, active {list.Count(i=>Desktop.Matches(i,2))}");
                    if(list.Count==0 || list.Any(i=>string.IsNullOrEmpty(i.Reason)))return 1;
                }
                return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}

