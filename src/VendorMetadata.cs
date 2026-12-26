using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Pilot
{
    internal static class VendorMetadata
    {
        const string Cli="https://api.github.com/repos/cli/cli/releases/latest";
        const string Shell="https://api.github.com/repos/PowerShell/PowerShell/releases/latest";
        const string Node="https://nodejs.org/dist/index.json";

        static Version Numeric(string text)
        {
            if(text==null || !Regex.IsMatch(text,@"^v?\d{1,5}\.\d{1,5}\.\d{1,5}(\.0)?\z"))return null;
            var v=Version.Parse(text.TrimStart('v'));
            return new Version(v.Major,v.Minor,v.Build);
        }

        static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=1048576,RecursionLimit=14};
        internal static Version Latest(string json,string repo)
        {
            var record=Json.Deserialize<Dictionary<string,object>>(json);
            if(!(record["draft"] is false) || !(record["prerelease"] is false))throw new InvalidDataException();
            string tag=record["tag_name"] as string;
            if(record["html_url"] as string!="https://github.com/"+repo+"/releases/tag/"+tag)
                throw new InvalidDataException();
            return Numeric(tag)??throw new InvalidDataException();
        }

        internal static List<Version> NodeVersions(string json)
        {
            var records=Json.Deserialize<Dictionary<string,object>[]>(json);
            var versions=records.Where(x=>x.TryGetValue("files",out var files) &&
                    files is System.Collections.IEnumerable names && names.Cast<object>().Any(f=>f as string=="win-x64-msi"))
                .Select(x=>Numeric(x["version"] as string)).Where(x=>x!=null).OrderByDescending(x=>x).ToList();
            if(versions.Count==0)throw new InvalidDataException();
            return versions;
        }

        internal static void Suggest(Item item,Version release,string source)
        {
            var installed=Numeric(item.Version);
            if(installed==null || release==null || installed.Major!=release.Major ||
                release<=installed || !string.IsNullOrEmpty(item.Available))return;
            item.Available=release.ToString();
            item.Feed=source;
        }

        public static void Check(List<Item> items,Action<string> warning)
        {
            using(var handler=new HttpClientHandler{SslProtocols=System.Security.Authentication.SslProtocols.Tls12,AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false})
            using(var http=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1048576})
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("Updatenheimer/0.1");
                string Read(string url)
                {
                    using(var response=http.GetAsync(url).GetAwaiter().GetResult())
                    {
                        if(response.StatusCode!=HttpStatusCode.OK)throw new IOException();
                        return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    }
                }
                // Query the same public feeds for everyone. Never send local identities or versions.
                void GitHub(string url,string repo,Func<Item,bool> match)
                {
                    try {
                        var release=Latest(Read(url),repo);
                        foreach(var item in items.Where(match))Suggest(item,release,"GitHub · "+repo);
                    }
                    catch(Exception){warning("GitHub · "+repo);}
                }
                GitHub(Cli,"cli/cli",x=>x.Id=="GitHub.cli" ||
                    x.Name=="GitHub CLI" && x.Publisher.StartsWith("GitHub",StringComparison.OrdinalIgnoreCase));
                GitHub(Shell,"PowerShell/PowerShell",x=>x.Id=="Microsoft.PowerShell" ||
                    x.Id=="Microsoft.PowerShell_8wekyb3d8bbwe" ||
                    x.Name.StartsWith("PowerShell 7-") && x.Publisher=="Microsoft Corporation");
                try{
                    var releases=NodeVersions(Read(Node));
                    foreach(var item in items.Where(x=>x.Id=="OpenJS.NodeJS" || x.Id=="OpenJS.NodeJS.LTS" ||
                        x.Name=="Node.js" && x.Kind=="MSI" && x.Publisher=="Node.js Foundation" ||
                        x.Name=="Node.js" && x.Kind=="MSI" && x.Publisher=="OpenJS Foundation"))
                        Suggest(item,releases.FirstOrDefault(x=>x.Major==Numeric(item.Version)?.Major),"Node.js");
                }
                catch(Exception){warning("Node.js");}
            }
        }
    }
}
