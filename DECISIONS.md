# Decision record

See [ADR 1](docs/ADR/0001-architecture.md). Use Windows components and no downloaded UI packages for the monitor. Keep automation opt-in. Use a short aggregate log until an installation queue needs transactional storage.

## Provider review

- [UniGetUI](https://github.com/Devolutions/UniGetUI) presents multiple package managers. Its MIT interface cannot certify vendor installer behavior.
- [Winget-AutoUpdate](https://github.com/Romanitho/Winget-AutoUpdate) uses tasks, scripts and configuration under MIT. User and system contexts require separate evidence.
- [Patch My PC Home Updater](https://patchmypc.com/product/home-updater/) offers scheduled catalog updates. Treat its home product and automation terms as separate from commercial rights.
- [Chocolatey CLI](https://github.com/chocolatey/choco) uses package commands and scripts. Its Apache 2.0 license does not cover every package or commercial extension.
- [Windows Update Agent](https://learn.microsoft.com/en-us/windows/win32/wua_sdk/portal-client) exposes Windows servicing through COM. Leave servicing under Windows control.
- [Microsoft Store and WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/source) have distinct sources and agreements. A Store signature identifies provenance only.
- [Ninite](https://ninite.com/help/features/switches.html) documents command switches with Pro restrictions. Do not bundle the service.

No reference product supplied code or visual assets.

[GitHub releases](https://docs.github.com/en/rest/releases/releases#get-the-latest-release) and the [Node.js manifest](https://nodejs.org/dist/index.json) supply metadata only. The client refuses redirects and limits response size. It uses no credentials. Check provider terms and rate limits before distribution.
