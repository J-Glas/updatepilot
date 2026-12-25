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
            if(ReviewedPackages.Resolve(item)!=null)return de?"◇ Manuell":"◇ Manual";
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
            var path=Path.Combine(root,relative);
            if(!File.Exists(path))return;
            for(FileSystemInfo node=new FileInfo(path);node!=null;
                node=node is FileInfo file?file.Directory:((DirectoryInfo)node).Parent)
                if((node.Attributes&FileAttributes.ReparsePoint)!=0)return;
            items.Add(new Item{Id="manager/"+manager,Name=manager,Source="Manager",Kind="CLI",Scope=scope});
        }
    }
}
