using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.IO;

namespace Pilot
{
    internal static class PrivateAlphaTests
    {
        static void Expect(bool condition,string message)
        {
            if(!condition)throw new Exception("Private alpha: "+message);
        }

        internal static void Run()
        {
            var value=new Preferences{German=true,Theme=Theme.Dark,Warnings=false,Feeds=false};
            Expect(Preferences.Parse(value.Encode()).Encode()==value.Encode(),"settings round trip");
            foreach(string corrupt in new[]{"",value.Encode()+"|extra",value.Encode().Replace("Dark","invalid"),
                value.Encode().Replace("|0|0","|2|0")})
            {
                try{Preferences.Parse(corrupt);throw new Exception("Corrupt settings accepted");}
                catch(InvalidDataException){}
            }
            var record=History.UpdateLine(new ManualResult{Package="Private.Test",TargetVersion="23.4",State=UpdateState.Failed});
            string redacted=History.Redact(record);
            Expect(redacted!=null && redacted.Contains("Failed") && redacted.Contains("unverified") &&
                !redacted.Contains("Private.Test") && !redacted.Contains("23.4") && History.Redact("broken")==null,
                "outcome export redaction");
            string folder=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Updatenheimer-data-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                foreach(string name in new[]{"checks.tsv","updates.tsv","paused","keep.txt"})File.WriteAllText(Path.Combine(folder,name),"x");
                LocalData.Delete(folder);
                Expect(Directory.GetFiles(folder).Select(Path.GetFileName).SequenceEqual(new[]{"keep.txt"}),"local data deletion scope");
            }
            finally{Directory.Delete(folder,true);}
        }

        internal static void Gui(Window owner)
        {
            var window=SettingsWindow.Create(owner,new Preferences{German=false,Theme=Theme.Dark},_=>{});
            window.WindowStartupLocation=WindowStartupLocation.Manual;window.Left=-20000;
            window.ShowActivated=false;window.ShowInTaskbar=false;window.Show();window.UpdateLayout();
            var boxes=window.Descendants().OfType<ListBox>().ToArray();
            Expect(boxes.Length==4 && boxes.All(x=>x.SelectedIndex>=0 && !string.IsNullOrEmpty(AutomationProperties.GetName(x))),
                "settings choices and accessible names");
            Expect(window.Descendants().OfType<Button>().All(x=>!string.IsNullOrEmpty(AutomationProperties.GetName(x))),
                "settings button accessible names");
            window.Close();
        }
    }

    internal static class VisualTree
    {
        internal static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(this DependencyObject root)
        {
            for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);i++)
            {
                var child=System.Windows.Media.VisualTreeHelper.GetChild(root,i);
                yield return child;
                foreach(var descendant in child.Descendants())yield return descendant;
            }
        }
    }
}
