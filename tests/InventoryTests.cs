using System;
using System.Collections.Generic;
using System.IO;

namespace Pilot
{
    internal static class InventoryTests
    {
        internal static void Run()
        {
            const string source = @"{""TrustLevel"":[""Trusted""],""Name"":""winget"",""Arg"":""https://cdn.winget.microsoft.com/cache"",
                ""Identifier"":""Microsoft.Winget.Source_8wekyb3d8bbwe"",""Type"":""Microsoft.PreIndexed.Package""}";
            if (!Inventory.IsDefaultSource(source) || Inventory.IsDefaultSource(source.Replace("https:", "http:")))
                throw new Exception("Source validation failed.");
            if (Inventory.UpdateArguments.IndexOf("--output-locale en-US", StringComparison.Ordinal)<0)
                throw new Exception("WinGet output locale is not pinned.");

            const string fixture = @"(1/1) Beispiel Anwendung [Example.Tool]
Version: 1.0
Product Code: Example
Installed Scope: Machine
Available Upgrades:
  winget [2.0]
";
            var user = new Item { Name = "Beispiel Anwendung", Id = "User/Registry64/Example",
                Version = "1.0", Scope = "User", Source = "Registry" };
            var items = new List<Item> { user };
            Inventory.ParseDetails(fixture, items);
            if (items.Count != 2 || user.Available != "" || items[1].Available != "2.0")
                throw new Exception("A scope mismatch must prevent a merge.");

            items.Clear();
            items.Add(user);
            Inventory.ParseDetails(fixture.Replace("Machine", "User"), items);
            if (items.Count != 1 || user.Available != "2.0" || user.PackageId != "Example.Tool")
                throw new Exception("Product match failed.");

            const string teams = @"(1/1) Microsoft Teams [MICROSOFT.TEAMS]
Version: 1.0
Package Family Name: MSTEAMS_8WEKYB3D8BBWE
Installed Scope: user
Available Upgrades:
  winget [2.0]
";
            var msix=new Item{Id="MSTeams_8wekyb3d8bbwe",Kind="MSIX",Source="Store",Scope="User",Version="1.0"};
            items.Clear();
            items.Add(msix);
            Inventory.ParseDetails(teams,items);
            if(items.Count!=1 || !msix.WinGetCandidate || msix.Available!="2.0" ||
                !UpdateGuide.Steps(msix,false).Contains("After all calls end"))
                throw new Exception("Teams package identity must be case-insensitive.");

            foreach (string invalid in new[] { "Name Id Version", fixture.Replace("1/1", "1/2"),
                fixture.Replace("Example.Tool", "Example…"), fixture.Replace("winget", "other") })
            {
                try { Inventory.ParseDetails(invalid, new List<Item>()); }
                catch (InvalidDataException) { continue; }
                throw new Exception("Unsupported metadata was accepted.");
            }
            const string localizedFields = @"(1/1) Beispiel Anwendung [Example.Tool]
Version: 1.0
Produktcode: Example
Installationsbereich: User
Verfügbare Upgrades:
  winget [2.0]
";
            bool localizedRejected=false;
            try { Inventory.ParseDetails(localizedFields, new List<Item>()); }
            catch (InvalidDataException) { localizedRejected=true; }
            if(!localizedRejected)throw new Exception("Unexpectedly localized field labels were accepted.");
            try { Inventory.Portable(@"\\invalid\share"); }
            catch (InvalidDataException) { return; }
            throw new Exception("Network folder accepted.");
        }
    }
}
