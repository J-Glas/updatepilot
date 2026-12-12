using System;
using System.Collections.Generic;

namespace Pilot
{
    internal static class SafetyTests
    {
        private static void Check(Item item, string expected, string detail)
        {
            if (item.Status != expected || item.Reason.IndexOf(detail, StringComparison.OrdinalIgnoreCase) < 0 ||
                string.IsNullOrWhiteSpace(item.ReasonDe) || item.ReasonDe == item.Reason)
                throw new Exception("Safety decision for " + item.Name + " failed. Expected " + expected + " with " + detail);
        }

        public static void Run()
        {
            var shell = new Item { Name = "PowerShell 7-x64", Version = "7.5.5", Kind = "MSI", Scope = "Machine" };
            var msix = new Item { Id = "Microsoft.PowerShell_8wekyb3d8bbwe", Version = "7.7.1", Kind = "MSIX", Scope = "User" };
            var all = new Item { Id = "ArtCraft.WordCraft", Scope = "Machine" };
            var user = new Item { Name = "WordCraft", Scope = "User", Version = "1" };
            var model = new Item { Name = "Ollama", Scope = "User" };
            var backup = new Item { Name = "KopiaUI" };
            var vm = new Item { Name = "Oracle VirtualBox" };
            var editor = new Item { Name = "Writer", Path = @"C:\Program Files\Büro" };
            var similar = new Item { Name = "Writer", Path = @"C:\Program Files\Bür", Version = "Unknown" };
            var service = new Item { Name = "Sync Tool", Process = "sync-agent" };
            var items = new List<Item> { shell, msix, all, user, model, backup, vm, editor, similar, service };
            var state = new Safety.Snapshot();
            state.Processes.Add(new Safety.Activity { Id = 1, Name = "pwsh.exe" });
            state.Processes.Add(new Safety.Activity { Id = 2, Name = "ollama app.exe" });
            state.Processes.Add(new Safety.Activity { Id = 3, Name = "kopia.exe" });
            state.Processes.Add(new Safety.Activity { Id = 4, Name = "VirtualBoxVM.exe" });
            state.Processes.Add(new Safety.Activity { Id = 5, Path = @"c:\Program Files\BÜRO\bin\office.exe" });
            state.Processes.Add(new Safety.Activity { Id = 6, Name = "Sync-Agent.exe", Parent = 5 });
            state.Services.Add(6);
            Safety.Evaluate(items, state);
            Check(shell, "Conflict", "MSIX");
            Check(msix, "Conflict", "active");
            Check(all, "Conflict", "ALLUSERS=1");
            Check(user, "Review", "installer");
            Check(model, "Running", "model");
            Check(backup, "Running", "process");
            Check(vm, "Running", "process");
            Check(editor, "Running", "child");
            Check(similar, "Review", "unknown");
            Check(service, "Running", "service");

            state.Processes.Clear();
            state.Services.Clear();
            items.Remove(shell);
            Safety.Evaluate(items, state);
            Check(model, "Deferred", "maintenance");
            Check(msix, "Review", "could not be checked");
            state.Partial = true;
            state.Processes.Add(new Safety.Activity { Id = 1, Name = "unrelated.exe" });
            Safety.Evaluate(items, state);
            Check(user, "Review", "could not be checked");
            state.Reboot = true;
            Safety.Evaluate(items, state);
            Check(user, "Deferred", "restart");
            state.Processes.Add(new Safety.Activity { Id = 2, Name = "wordcraft.exe" });
            Safety.Evaluate(items, state);
            Check(user, "Running", "process");
            Check(all, "Conflict", "active");
        }
    }
}
