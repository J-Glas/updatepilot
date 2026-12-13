using System;

namespace Pilot
{
    internal static class UpdateText
    {
        static string T(bool de,string en,string german) => de?german:en;

        internal static bool Warning(UpdateState state) =>
            state==UpdateState.Failed || state==UpdateState.Deferred || state==UpdateState.RestartRequired;

        internal static string Label(UpdateState state,bool de)
        {
            switch(state)
            {
                case UpdateState.Checking:return T(de,"◇ Matching installer profile","◇ Installationsprofil prüfen");
                case UpdateState.Inspecting:return T(de,"◇ Reading inventory and WinGet source","◇ Bestand und WinGet-Quelle lesen");
                case UpdateState.SafetyCheck:return T(de,"◇ Checking processes, power and network","◇ Prozesse, Strom und Netzwerk prüfen");
                case UpdateState.AwaitingConsent:return T(de,"Ⅱ Waiting for your confirmation","Ⅱ Auf Ihre Bestätigung warten");
                case UpdateState.Rechecking:return T(de,"◇ Rechecking installed version and source","◇ Version und Quelle erneut prüfen");
                case UpdateState.Downloading:return T(de,"↓ Downloading","↓ Download läuft");
                case UpdateState.Verifying:return T(de,"◇ Checking installer metadata","◇ Installer-Metadaten prüfen");
                case UpdateState.Installing:return T(de,"▶ Waiting for WinGet to download or install","▶ Auf WinGet-Download oder Installation warten");
                case UpdateState.VerifyingInstallation:return T(de,"◇ Checking the installed version","◇ Installierte Version prüfen");
                case UpdateState.Completed:return T(de,"✓ Completed","✓ Abgeschlossen");
                case UpdateState.AlreadyUpToDate:return T(de,"✓ Already up to date","✓ Bereits aktuell");
                case UpdateState.Deferred:return T(de,"Ⅱ Deferred","Ⅱ Zurückgestellt");
                case UpdateState.Failed:return T(de,"⚠ Failed or blocked","⚠ Fehlgeschlagen oder blockiert");
                case UpdateState.RestartRequired:return T(de,"↻ Restart required","↻ Neustart erforderlich");
                case UpdateState.Cancelled:return T(de,"Ⅱ Cancelled","Ⅱ Abgebrochen");
                default:throw new ArgumentOutOfRangeException(nameof(state));
            }
        }

        internal static string RebootSource(RebootSignal signals,bool de)
        {
            string cbs=(signals&RebootSignal.Cbs)!=0 ?
                T(de,"Component-Based Servicing (CBS: RebootPending)","Komponentenbasierte Wartung (CBS: RebootPending)") : "";
            string update=(signals&RebootSignal.WindowsUpdate)!=0 ? "Windows Update (RebootRequired)" : "";
            if(cbs=="" && update=="")return "";
            return T(de,"Restart signal: ","Neustartsignal: ")+cbs+(cbs!="" && update!=""?", ":"")+update+".";
        }

        internal static string Explanation(Decision decision,bool de,RebootSignal rebootSignals=RebootSignal.None)
        {
            switch(decision)
            {
                case Decision.AllowAutomatic:return T(de,"Automatic execution is not available here.","Automatische Installation ist hier nicht verfügbar.");
                case Decision.AllowManual:return T(de,"Approved for the confirmed manual update.","Für das bestätigte manuelle Update freigegeben.");
                case Decision.DeferRunning:return T(de,"Save work, close this app and its background tasks normally, then retry.","Arbeit speichern, diese App und ihre Hintergrundaufgaben normal beenden und erneut versuchen.");
                case Decision.DeferDependency:return T(de,"A dependent workload is active. Wait for it to finish.","Eine abhängige Aufgabe läuft. Warten Sie, bis sie abgeschlossen ist.");
                case Decision.DeferBusy:return T(de,"An update is already being processed. Try again when it finishes.","Ein Update wird bereits verarbeitet. Danach erneut versuchen.");
                case Decision.DeferRebootPending:return T(de,"This package is not cleared while Windows is waiting for a restart. Check it again after your next restart.","Dieses Paket ist bei ausstehendem Windows-Neustart nicht freigegeben. Nach dem nächsten Neustart erneut prüfen.")+
                    (rebootSignals==RebootSignal.None?"":" "+RebootSource(rebootSignals,de));
                case Decision.DeferMeteredNetwork:return T(de,"Use an unmetered connection for this update.","Für dieses Update eine nicht getaktete Verbindung verwenden.");
                case Decision.DeferLowBattery:return T(de,"Connect your device to power and retry.","Gerät an den Strom anschließen und erneut versuchen.");
                case Decision.DeferLowDiskSpace:return T(de,"There is not enough verified free space for this package.","Für dieses Paket ist nicht genügend freier Speicherplatz bestätigt.");
                case Decision.RequireConfirmation:return T(de,"Review and confirm this particular update.","Dieses einzelne Update prüfen und bestätigen.");
                case Decision.RequireMaintenance:return T(de,"This app requires approved maintenance to protect its workloads.","Diese App benötigt genehmigte Wartung zum Schutz ihrer Aufgaben.");
                case Decision.BlockUntrustedSource:return T(de,"The WinGet source or installer verification failed. Do not install this package from UpdatePilot.","WinGet-Quelle oder Installerprüfung fehlgeschlagen. Dieses Paket nicht mit UpdatePilot installieren.");
                case Decision.BlockUnknownInstaller:return T(de,"No independently reviewed installer profile matches this package and target version.","Kein unabhängig geprüftes Installerprofil passt zu diesem Paket und dieser Zielversion.");
                case Decision.BlockScopeConflict:return T(de,"The installation scope is unknown, ambiguous or does not match the reviewed profile.","Der Installationsbereich ist unbekannt, mehrdeutig oder passt nicht zum geprüften Profil.");
                case Decision.BlockVersionConflict:return T(de,"The available or installed version changed. Check for updates again.","Verfügbare oder installierte Version hat sich geändert. Erneut nach Updates suchen.");
                case Decision.BlockPolicy:return T(de,"Local policy, pause settings or an elevated session does not allow this update.","Lokale Richtlinie, Pauseneinstellungen oder eine Sitzung mit erhöhten Rechten erlauben dieses Update nicht.");
                case Decision.BlockInsufficientInformation:return T(de,"UpdatePilot could not verify system, network or package information. Check again before installing.","UpdatePilot konnte System-, Netzwerk- oder Paketdaten nicht bestätigen. Vor der Installation erneut prüfen.");
                default:throw new ArgumentOutOfRangeException(nameof(decision));
            }
        }

        internal static string Result(ManualResult result,bool de)
        {
            string reason;
            switch(result.Detail)
            {
                case UpdateDetail.UnknownVersion:reason=T(de,"The installed or target version is unknown.","Installierte Version oder Zielversion ist unbekannt.");break;
                case UpdateDetail.SourceUnavailable:reason=T(de,"The WinGet source is unavailable or could not be read.","Die WinGet-Quelle ist nicht verfügbar oder konnte nicht gelesen werden.");break;
                case UpdateDetail.MsiFailure:reason=T(de,"MSI failed. Review the installer log; this does not establish a scope conflict.","MSI-Fehler. Installerprotokoll prüfen; der Fehler belegt keinen Bereichskonflikt.");break;
                case UpdateDetail.InstallerFailure:reason=T(de,"WinGet could not complete the installer handoff or installation.","WinGet konnte die Übergabe oder Installation nicht abschließen.");break;
                case UpdateDetail.NotVerified:reason=T(de,"The target version could not be verified. Do not treat the update as complete.","Zielversion nicht bestätigt. Das Update gilt nicht als abgeschlossen.");break;
                case UpdateDetail.ScopeMismatch:reason=Explanation(Decision.BlockScopeConflict,de);break;
                case UpdateDetail.NoApplicableInstaller:reason=T(de,"WinGet found no applicable installer for the requested scope, type and architecture.","WinGet fand keinen passenden Installer für Bereich, Typ und Architektur.");break;
                default:reason=result.Verified?T(de,"Target version verified.","Zielversion bestätigt."):
                    result.Decision.HasValue?Explanation(result.Decision.Value,de,result.RebootSignals):
                    result.State==UpdateState.Cancelled?T(de,"No installer was started.","Kein Installer wurde gestartet."):"";break;
            }
            string observed=result.ObservedVersion==""?T(de,"not verified","nicht bestätigt"):result.ObservedVersion;
            return Label(result.State,de)+"  ·  "+reason+"\n"+result.OldVersion+" → "+result.TargetVersion+
                T(de,"  ·  Observed: ","  ·  Ermittelt: ")+observed+
                (result.ExitCode.HasValue?T(de,"  ·  Exit code: ","  ·  Rückgabecode: ")+result.ExitCode.Value:"")+
                "  ·  "+T(de,"Duration ","Dauer ")+ActivityPanel.Clock(result.Duration);
        }
    }
}
