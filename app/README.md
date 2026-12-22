# NexusSystem app

The Windows app of NexusSystem, on the Microsoft Store as 9NSH2P3QLWT1: the hub that installs the Nexus products.
One code base: `src/Nexus.Core` (shared logic, no UI) and `src/Nexus.App` (WinUI 3 hub). Commands below run from
this `app/` folder; the app reads the catalog version from the repository root's `get-nexus.ps1` at build time and
installs the maintenance engine of that release (`MaintenanceSetup`), without PowerShell.

```powershell
dotnet test --project tests/Nexus.Core.Tests                       # core
dotnet publish src/Nexus.App -c Release -p:Platform=x64 -r win-x64 # hub, native code (what capture.ps1 and the package run)
pwsh -File tools/capture.ps1                                       # pictures, demo profile, foreground never taken
pwsh -File tools/package.ps1                                       # test MSIX (identity NexusSystemTest)
pwsh -File tools/package.ps1 -Store -IdentityName julienpiron.fr.NexusSystem -Publisher CN=C3E3A6F0-11D2-4EE1-B3F2-34EED4CAE7FA -PublisherDisplayName julienpiron.fr   # x64 + ARM64 bundle and public symbols, version from Directory.Build.props, output in ~\.nexus\build\NexusSystem\store<version>
pwsh -File tools/wack.ps1 -Msix <the .msix>                        # Windows App Certification Kit (elevated)
pwsh -File tools/release-notes.ps1 -Version <version> -Out <folder> # Store release notes alone (package.ps1 -Store runs it)
```

The app is compiled ahead of time (Native AOT, as the maintenance engine) and references WinUI alone
(`Microsoft.WindowsAppSDK.WinUI`), not the whole Windows App SDK with its AI, search and widget modules. Pages are built
in C#; a type passed to WinUI must stay compatible with trimming (a warning fails the build). `package.ps1 -Store`
keeps its own and the newest other `store<version>` folder and sends the older ones to the Recycle Bin.

The [`arm64`](../.github/workflows/arm64.yml) workflow runs the ARM64 half on a real ARM64 Windows 11: `Nexus.Core`'s
tests, the native maintenance engine, and every page of the native app (its pictures are kept as an artifact).

Store release notes: `package.ps1 -Store` writes `release-notes.en.txt` (the `[app <version>]` section of
`../CHANGELOG.md`) and `release-notes.fr.txt` (the same section of `store/release-notes.fr.md`, its versioned
translation) next to the package, as plain text, and stops before building when a section is missing or empty, has
not the same entries in both languages, or exceeds Partner Center's 1,500 characters (`tests/test_release_notes.ps1`).
The agent that submits pastes each file, whole, into "What's new in this version" of the matching listing language,
saves, and checks on the saved page that the field holds exactly that file's text.

`tools/sandbox.ps1 -Msix <package.msix> -ExpectedSha256 <64-digit SHA256> -Version 1.0.7.0 -Certification` runs the
given package in a fresh Windows Sandbox, with native activation, product names read from UI Automation, a screenshot,
a clean close and the real Windows App Certification Kit. Omit `-Certification` for the native smoke alone. Windows
Sandbox and WACK must already be installed; the Store build also needs Visual
Studio 2026's C++ build tools for x64 and ARM64 (native link and symbols; the 2022 linker fails on ARM64, LNK1322). Inputs and
WACK are mapped read-only, networking and clipboard sharing are disabled, and only a unique report directory under
`~\.nexus\build\NexusSystem` is writable. The guest shuts itself down; an existing Sandbox or host app is preserved.
A failed activation records its HRESULT and Windows event logs instead of treating a launcher process as proof.
Signed MSIX files retain their signature and use normal package deployment. The Sandbox guest enforces Smart App
Control whatever the host's setting, and it refuses an unsigned Store package even test-signed in the guest
(`0x800711C7`). With `-Certification` on an unsigned package (or `-DisableSmartAppControlInGuest`), the guest turns
Smart App Control off for itself only, before installing (`tools/sandbox-policy.ps1`), and `result.json` records it
(`SmartAppControlInGuest`: state before and after). The host's state is read before and after the run and must be
unchanged; the host's policy is never written. A pass in this mode does not prove Smart App Control trust: the Store
signs the package.
Certification maps WACK, its sibling TAEF runtime and SDK `References` metadata read-only; missing dependencies are
refused before launch. Its binary analyzer is registered inside the disposable guest, as the SDK installer would.
`-CertificationOnly` runs WACK without repeating the native smoke on the same package.
It requires a signed MSIX or `-TestSignInGuest`; it refuses an unsigned layout before launching Sandbox.
Reports record the guest's application-control state; a development-signature pass does not prove Store trust.
`-TestSignInGuest` can create a one-day, non-exportable development certificate inside the disposable guest and
test-sign a guest-only copy. Its original MSIX hash, derived signature hash and unchanged payload digest are recorded.
This development certificate is never installed on the host and does not claim Microsoft Store or SAC trust.
## Local installation alongside the Store app

Publish `src/Nexus.App` to a new directory outside OneDrive, then run
`pwsh -File tools/install-local.ps1 -Source <publish-directory> -Start`. The installer verifies the complete payload,
keeps each release under `%LOCALAPPDATA%\NexusApps\local\<version>\<payload-sha256>` and updates only the distinct
**NexusSystem (local)** Start menu shortcut. It preserves the signed Store app and all earlier local releases.
If the terminal inherits a packaged identity, an ordinary interactive-user scheduled worker performs the local
installation and launch. A file-handle check records the physical executable and shortcut paths; a version string
or a launcher process alone does not prove a successful UI launch.

The Windows page shows one installed core version from `~\.nexus\nexus-windows\installation.json` (Schema 2,
exact immutable executable and artifact hashes). Each AI connection is reported separately from that installed
version. A current `--mcp --agent` process must have a matching AI host ancestor; test clients and helpers do not
make an AI appear connected. An older loaded connection takes precedence until that client is normally reloaded.
Claude Desktop's own configuration is read separately: an enabled Claude Code plugin does not configure Desktop.
The observed Store Desktop image (including its Electron child modes) is attributed separately from the native
Code CLI; a Desktop process never makes the Code connection active. Unknown Claude hosts remain unidentified.
The previous `NexusWindows.Antigravity.exe` MCP client is still recognized while its older session is loaded.

## How the hub works from the Store package
- **Install**: the pack (`NexusMaintenance.exe --install`, started by the catalog's `get-nexus.ps1`) runs each product's
  official installer as a child process; the app hands the request to the user's AI app, which runs it: Claude Code
  and Codex open with it already written (their own links); Antigravity has no official way to fill its chat box (its
  agentapi only sends), so it is opened and the request copied for the user to paste (Ctrl+V), never typed through a
  debugging port. From the package it skips Claude Desktop (an edit of
  its existing configuration would stay in the package): Claude Desktop gets each product as a `.mcpb` extension the
  user drops on it. Chrome is paired with the NexusBrowser extension (single-use code), no native host key needed.
- **Selection**: the pack passes the AI apps to configure in `NEXUS_PACK_TARGETS`; NexusAndroid, NexusRelay and
  NexusBrowser honor it. An AI app where the user turned a product off is left as it is.
- **Declarations**: read for real (declared, missing, turned off by the user, invalid command) in Claude Code, Codex
  and Antigravity, the same way as the pack.
- **Updates**: the public NexusSystem maintenance task coordinates updates of the installed Nexus engines outside
  the app package, using verified official release installers. The app requests that task and reads its result;
  it distinguishes published, installed and actually loaded versions. Existing AI sessions can remain on an older
  engine until their normal reload. Older installations retain the product's own update interface where available
  (Relay and Browser HTTP APIs); NexusKeypad is updated by the task only. See [Updates](../UPDATES.md); an absent update path is never shown
  as a promise that the product will update itself.

`store/` holds the listing (FR/EN), the link to the privacy policy and the certification notes. `probe/` measures what an installed
MSIX and its child processes really write outside the package container (locally, NexusProbe markers only, erased
and checked).
