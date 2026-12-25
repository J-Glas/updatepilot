using System;
using System.Collections.Generic;
using System.IO;

namespace Pilot
{
    internal static class Providers
    {
        internal static string Label(Item item,bool de)
        {
            if(item.Source=="Manager")return de?"◇ Extern verwaltet":"◇ Externally managed";
            if(item.HasUpdate)return de?"⚠ Nur Erkennung":"⚠ Detection only";
            return de?"◇ Inventar":"◇ Inventory";
        }

        // Probe fixed local locations only. Never invoke a shim or use PATH.
        internal static void DiscoverManagers(List<Item> items)
        {
            Detect(items,Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"chocolatey\bin\choco.exe","Chocolatey","Machine");
            Detect(items,Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                @"scoop\shims\scoop.cmd","Scoop","User");
        }

        internal static void Detect(List<Item> items,string root,string relative,string manager,string scope)
        {
            if(string.IsNullOrEmpty(root) || root.Length<3 || root[1]!=':' || root[2]!='\\' ||
                new DriveInfo(root.Substring(0,3)).DriveType!=DriveType.Fixed)return;
            try
            {
                for(var ancestor=new DirectoryInfo(root);ancestor!=null;ancestor=ancestor.Parent)
                    if((ancestor.Attributes&FileAttributes.ReparsePoint)!=0)return;
                string current=root;
                var parts=relative.Split('\\');
                for(int i=0;i<parts.Length;i++)
                {
                    current=Path.Combine(current,parts[i]);
                    var attrs=File.GetAttributes(current);
                    if((attrs&FileAttributes.ReparsePoint)!=0)return;
                    bool isDir=(attrs&FileAttributes.Directory)!=0;
                    if(i==parts.Length-1?isDir:!isDir)return;
                }
            }
            catch(Exception){return;}
            items.Add(new Item{Id="manager/"+manager,Name=manager,Source="Manager",Kind="CLI",Scope=scope});
        }
    }
}
