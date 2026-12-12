using System;
using System.IO;
namespace Pilot
{
    internal static class VendorMetadataTests
    {
        public static void Run()
        {
            const string sample="{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v2.1.0\",\"html_url\":\"https://github.com/cli/cli/releases/tag/v2.1.0\"}";
            var latest=VendorMetadata.Latest(sample,"cli/cli");
            foreach(string rejected in new[]{sample.Replace("false","true"),sample.Replace("github.com","example.org"),sample.Replace("v2.1.0","v2.1.0-rc")})
            {
                try {VendorMetadata.Latest(rejected,"cli/cli");throw new Exception("Untrusted release");}
                catch(InvalidDataException){}
            }
            var item=new Item{Version="2.0.0"};
            VendorMetadata.Suggest(item,new Version(3,0,0),"test");
            if(item.Available!="")throw new Exception("Major change");
            VendorMetadata.Suggest(item,latest,"test");
            if(item.Available!="2.1.0")throw new Exception("Release comparison");
            var list=VendorMetadata.NodeVersions("[{\"version\":\"v22.1.0\",\"files\":[\"win-x64-msi\"]}]");
            if(list.Count!=1)throw new Exception("Manifest");
        }
    }
}
