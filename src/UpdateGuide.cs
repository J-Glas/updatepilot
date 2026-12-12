namespace Pilot
{
    internal static class UpdateGuide
    {
        internal static string Steps(Item item,bool de)
        {
            string T(string en,string german)=>de?german:en;
            string instructions;
            switch(item.PackageId.ToUpperInvariant())
            {
                case "GOOGLE.CHROME":
                case "GOOGLE.CHROME.EXE":
                    instructions=T("In Chrome, select ⋮ → Help → About Google Chrome. Relaunch only when you can close all windows.",
                        "In Chrome ⋮ → Hilfe → Über Google Chrome öffnen. Erst neu starten, wenn alle Fenster geschlossen werden können.");
                    break;
                case "MICROSOFT.TEAMS":
                    instructions=T("After all calls end, use Update → Update and restart Teams if available. Otherwise let Teams update while idle.",
                        "Nach allen Anrufen in Teams nach Möglichkeit Aktualisieren → Teams aktualisieren und neu starten wählen. Sonst die automatische Aktualisierung im Leerlauf abwarten.");
                    break;
                case "ANOMALY.OPENCODE.DESKTOP":
                    instructions=T("Wait for all agent tasks to finish. Save work and exit OpenCode Desktop. To update the desktop package manually, review and run this command in Terminal:",
                        "Alle Agentenaufgaben abwarten. Arbeit speichern und OpenCode Desktop beenden. Für das manuelle Desktop-Update diesen Befehl im Terminal prüfen und ausführen:")
                        +"\n\nwinget upgrade --id Anomaly.OpenCode.Desktop --exact --source winget --interactive";
                    break;
                default:
                    instructions=T("Use the publisher’s update instructions for this installation. Check the version, installation type and scope before you proceed.",
                        "Die Update-Anleitung des Herstellers für diese Installation verwenden. Vorher Version, Installationsart und Geltungsbereich prüfen.");
                    break;
            }
            return item.Name+"   "+item.Version+" → "+item.Available+"\n"+item.PackageId+"\n\n"+
                (de?item.ReasonDe:item.Reason)+"\n\n"+
                T("Resolve the warning first. Save your work. An external updater can close applications.",
                  "Zuerst die Warnung klären. Arbeit speichern. Externe Updater können Anwendungen schließen.")+
                "\n\n"+instructions+"\n\n"+T("Then select Check updates again to verify the installed version.",
                "Danach mit Updates suchen die installierte Version erneut prüfen.");
        }
    }
}
