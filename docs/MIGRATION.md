# Migration plan

## Upgrade to Updatenheimer

The product rename is intentionally rename-only. Updatenheimer does not automatically read, move, copy or delete data, settings, installations or scheduled tasks from a previous release. The previous data folder, registry key, installation and Start menu shortcut remain untouched. This avoids adding migration behavior to the fail-closed update path, but it means the new version starts with fresh local state unless you migrate it manually.

### Before first launch

1. Close the previous version.
2. In the previous version, open **Schedules** and remove its optional daily check. Do this before uninstalling or moving its executable.
3. In the previous version, use **Settings > Export** to save a `.upsettings` file. Import it in Updatenheimer after the first launch.
4. Optionally copy local history with the procedure below before launching Updatenheimer. Pause and queue state require explicit opt-in.

The new scheduled task is named `Updatenheimer-Check-<SID>` and points at the current `Updatenheimer.exe` with the fixed `--scheduled` argument. The previous task is not adopted, repointed or deleted by Updatenheimer. If the previous executable is already missing, inspect Task Scheduler and delete only the stale task after confirming its action path; do not bulk-delete tasks by wildcard. Create the new task from Updatenheimer only after the previous task is gone.

`UpdatenheimerSetup.exe` manages only `%LOCALAPPDATA%\Programs\Updatenheimer`, `Updatenheimer.exe` and its own Start menu shortcut. A previous side-by-side installation can remain as a rollback target. Remove it with its matching previous setup only after its scheduled task has been removed. Both shortcuts and both data folders may temporarily coexist.

### Manual history copy

Updatenheimer stores state in `%LOCALAPPDATA%\Updatenheimer`. The following PowerShell procedure identifies a previous data folder by its owned history files, requires an unambiguous match and explicit confirmation, stages and verifies the copy, and refuses to overwrite an existing destination:

```powershell
$ErrorActionPreference = 'Stop'
$destination = Join-Path $env:LOCALAPPDATA 'Updatenheimer'
if (Test-Path -LiteralPath $destination) {
    throw 'Destination already exists. Review it manually; nothing was overwritten.'
}
$candidates = @(Get-ChildItem -LiteralPath $env:LOCALAPPDATA -Directory | Where-Object {
    (Test-Path -LiteralPath (Join-Path $_.FullName 'checks.tsv') -PathType Leaf) -or
    (Test-Path -LiteralPath (Join-Path $_.FullName 'updates.tsv') -PathType Leaf)
})
$candidates | Select-Object -ExpandProperty FullName
if ($candidates.Count -ne 1) { throw 'Could not uniquely identify the previous data folder.' }
$source = $candidates[0].FullName
if ((Read-Host 'Type MIGRATE only after confirming the source folder above') -ne 'MIGRATE') {
    throw 'Cancelled. Nothing was copied.'
}
$staging = Join-Path $env:LOCALAPPDATA ('Updatenheimer.migrate-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $staging | Out-Null
$includePause = $false
$includeQueue = $false
$names = @('checks.tsv', 'updates.tsv')
if ($includePause) { $names += 'paused' }
if ($includeQueue) { $names += 'queue.json' }
try {
    foreach ($name in $names) {
        $from = Join-Path $source $name
        if (!(Test-Path -LiteralPath $from -PathType Leaf)) { continue }
        $to = Join-Path $staging $name
        Copy-Item -LiteralPath $from -Destination $to
        if ((Get-FileHash -LiteralPath $from).Hash -ne (Get-FileHash -LiteralPath $to).Hash) {
            throw "Hash verification failed for $name."
        }
    }
    [System.IO.Directory]::Move($staging, $destination)
    if (!(Test-Path -LiteralPath $destination -PathType Container)) {
        throw 'Destination verification failed.'
    }
}
catch {
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
    throw
}
```

The procedure copies history only by default. Set `$includePause` or `$includeQueue` to `$true` only if that state is intended; `queue.json` contains policy and review state. Never copy `queue.json.lock`. Copied files remain subject to the existing size limits and clearing behavior. The redacted outcome export is not a complete migration backup.

### Build environment rename

Use `UPDATENHEIMER_CSC`, `UPDATENHEIMER_WPF`, `UPDATENHEIMER_TEST_RUNNER`, `UPDATENHEIMER_CI_ROOT` and `UPDATENHEIMER_CI_EVIDENCE`. Previous product-prefixed variable names are ignored; there is no legacy fallback. Open a fresh shell after changing the environment. The default local CI root is `~/.local/share/updatenheimer-ci`.

### Repository URL

Documentation and clone commands use the new repository name. The GitHub repository rename itself is an owner action; until it is completed, GitHub may redirect the old URL and the new URL may not resolve.

## WAU/SafeUpdates migration

This procedure is separate from the product rename and is not required to upgrade to Updatenheimer.

Open Schedules to read selected WAU settings and known task states. No task change occurs until a separate schedule choice. Treat missing data as unknown. Do not enable a second installer.

Before migration, verify replacement acceptance in isolation. Back up the WAU registry key, custom files and exact task XML and enabled states in protected local storage. Include the SafeUpdates script and task. Test restoration on a disposable copy. Obtain explicit maintainer approval for the exact changes.

During approved cutover, pause competing jobs and verify that no installer is active. Enable monitoring first. Compare results by package and scope. On failure, stop new scheduling and restore only the saved settings and task states. Keep previously disabled jobs disabled. The preview does not automate backup or restoration.
