# Review manual LocalSend and OpenCode CLI updates

Council decision. Use exact user registry keys and installer markers. Reject name matches and version-specific profiles. Compare WinGet show metadata with the official manifest shape and digest twice. A changed upgrade strategy could run an uninstaller. Reject it. Keep the default WinGet hash check. A source change after the last check remains a risk.

[LocalSend](https://github.com/microsoft/winget-pkgs/tree/master/manifests/l/LocalSend/LocalSend/1.19.1) uses Inno, Tien Do Nam and localsend_app. Replace all switches to prevent closure, restart and launch. The [script](https://github.com/localsend/localsend/blob/v1.19.1/support/scripts/compile_windows_exe-inno.iss) can kill on uninstall. Never request uninstall.

[OpenCode CLI](https://github.com/microsoft/winget-pkgs/tree/master/manifests/a/Anomaly/OpenCode/2.4.3) uses OpenCode and a portable executable in a ZIP. WinGet handles it without a vendor installer. Protect opencode, opencode-cli and opencode-desktop. Reject the [Desktop installer](https://github.com/anomalyco/opencode/blob/v2.5.1/packages/desktop/resources/windows/installer.nsh) because it can terminate processes. No reviewer recommended automatic approval. Revisit on upstream drift.

OpenCode Desktop can terminate processes. Teams Store identity and Chrome user versus machine registration need separate reviews. All three remain blocked. Manifest format changes block installation.

## Machine scope

The reviewed LocalSend manifest contains separate x64 user and machine entries. The council accepted the machine entry only with an exact registry key, publisher, Inno marker, scope and matching manifest hash. Reject both registrations together. Preserve the existing scope with /ALLUSERS or /CURRENTUSER inside the full override. Never pass the MSI property for LocalSend. Leave elevation to the installer after confirmation. Keep UpdatePilot in a standard session. Reject unattended use and uninstall-first behavior. Revisit if the installer changes.
