using System;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Pilot
{
    internal static class ReviewedPackages
    {
        internal const string Local="LocalSend.LocalSend", Code="Anomaly.OpenCode";
        internal const string Source="Microsoft.Winget.Source_8wekyb3d8bbwe";
        internal const string LocalKey="{00809252-FEC6-448E-83B4-E7F55AE7E47D}_is1", CodeKey=Code+"_"+Source;
        internal static string LocalOverride(string scope)=>" --override \"/SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /RESTARTEXITCODE=3010 /NOCLOSEAPPLICATIONS /NOFORCECLOSEAPPLICATIONS /NORESTARTAPPLICATIONS "+(scope=="Machine"?"/ALLUSERS":"/CURRENTUSER")+"\"";

        internal static bool Same(string x,string y)=>string.Equals(x,y,StringComparison.OrdinalIgnoreCase);
        static bool Stable(string v)=>v!=null && Regex.IsMatch(v,@"\A(?:0|[1-9][0-9]{0,7})(?:\.(?:0|[1-9][0-9]{0,7})){2}\z");

        internal static ManualProfile Resolve(Item item)
        {
            bool local=Same(item.PackageId,Local);
            if(!local && !Same(item.PackageId,Code))return null;
            string scope=local && Same(item.Scope,"Machine")?"Machine":"User";
            string id=scope+"/Registry64/"+(local?LocalKey:CodeKey);
            string publisher=local?"Tien Do Nam":"OpenCode", kind=local?"inno":"portable";
            if(item.Source!="Registry" || !Same(item.Id,id) || !Same(item.Scope,scope) ||
                !Same(item.Publisher,publisher) || !Same(item.Kind,kind) || !item.WinGetCandidate ||
                !Stable(item.Version) || !Stable(item.Available) || new Version(item.Available)<=new Version(item.Version))
                return null;
            return new ManualProfile(local?Local:Code,item.Available,scope,kind,null,publisher,id,id,"x64",
                local?new[]{"localsend_app"}:new[]{"opencode","opencode-cli","opencode-desktop"},
                1073741824,true,false,local,null);
        }

        // Match the reviewed structure. Only the release number, date and SHA values can change.
        internal static string ManifestDigest(ManualProfile p,string yaml,string show)
        {
            bool local=p.Package==Local;
            string Field(string key)
            {
                var values=show.Split('\n').Select(l=>l.Trim()).Where(l=>l.StartsWith(key+": ",StringComparison.Ordinal)).ToArray();
                return values.Length==1?values[0].Substring(key.Length+2):"";
            }
            string v=p.Target, hash=Field("Installer SHA256");
            string url=local?"https://github.com/localsend/localsend/releases/download/v"+v+"/LocalSend-"+v+"-windows-x86-64.exe":
                "https://github.com/anomalyco/opencode/releases/download/v"+v+"/opencode-windows-x64.zip";
            if(!Stable(v) || Field("Version")!=v || Field("Publisher")!=p.Publisher ||
                Field("Installer Url")!=url || !Same(Field("Installer Type"),local?"inno":"portable (zip)") ||
                !Regex.IsMatch(hash,@"\A[a-fA-F0-9]{64}\z"))return null;
            string body=string.Join("\n",yaml.TrimStart('\uFEFF').Replace("\r\n","\n").Split('\n')
                .Where(l=>l.Length>0 && !l.StartsWith("#",StringComparison.Ordinal)));
            string selector="- Architecture: x64\n"+(local?"  Scope: "+p.Scope.ToLowerInvariant()+"\n":"");
            if(!body.StartsWith("PackageIdentifier: "+p.Package+"\nPackageVersion: "+v+"\n",StringComparison.Ordinal) ||
                !body.Contains(selector+"  InstallerUrl: "+url+"\n  InstallerSha256: "+hash.ToUpperInvariant()+"\n") ||
                body.Contains("VERSION") || body.Contains("HASH") || body.Contains("DATE"))return null;
            body=Regex.Replace(body.Replace(v,"VERSION"),@"(?m)(?<=^  InstallerSha256: )[0-9A-F]{64}$","HASH");
            body=Regex.Replace(body,@"(?m)^ReleaseDate: [0-9]{4}-[0-9]{2}-[0-9]{2}$","ReleaseDate: DATE");
            using(var sha=SHA256.Create())
            {
                string fingerprint=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-","");
                return Same(fingerprint,local?"a316963bdb92b035aef0033cbebb4b421e7363fae7a7de0156b3253edc3f7b96":
                    "1cf02682d970138aa1b2410b06fed8d56f872eac98e66efb4987165c06efe1e3")?hash.ToUpperInvariant():null;
            }
        }

        internal static string Inspect(string cli,ManualProfile p,CancellationToken cancel)
        {
            string show=Inventory.ReadCli(cli,"show "+p.Selection+" --disable-interactivity --output-locale en-US");
            string path=p.Package==Local?"l/LocalSend/LocalSend":"a/Anomaly/OpenCode";
            using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
                {Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=32768})
            using(var response=client.GetAsync("https://raw.githubusercontent.com/microsoft/winget-pkgs/master/manifests/"+
                path+"/"+p.Target+"/"+p.Package+".installer.yaml",cancel).GetAwaiter().GetResult())
                return ManifestDigest(p,response.EnsureSuccessStatusCode().Content.ReadAsStringAsync().GetAwaiter().GetResult(),show);
        }
    }
}
