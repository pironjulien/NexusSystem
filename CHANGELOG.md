# Changelog

All notable changes to NexusSystem are documented here: the plugin catalogs and one-line install (sections `[x.y.z]`,
tags `vx.y.z`) and the Windows app on the Microsoft Store (sections `[app a.b.c.d]`, one per Store version, dated by
its last change and linked to the commit that set the version; the site reads the version the Store serves, so app
versions have no GitHub release since 1.0.5.0). The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the catalogs use
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.12.35] - 2027-01-01

### Fixed
- "Check for updates" clicked while the maintenance is already running is answered as soon as that run ends, no longer at the next
  hourly run.

## [app 1.0.44.0] - 2026-12-29

### Fixed
- Installs the NexusSystem 1.12.34 maintenance engine: NexusKeypad's plugin in Claude Code and Codex is updated with the keypad.

## [1.12.34] - 2026-12-29

### Fixed
- Automatic updates bring NexusKeypad's plugin along in Claude Code and Codex. NexusKeypad was reported up to date while Claude could
  keep the plugin of the previous version until one of its next starts. A plugin you turned off or removed stays as it is.

## [app 1.0.43.0] - 2026-12-29

### Fixed
- "Check for updates" really checks, for every product, and says "Everything is up to date" only then. For a late product, it names it
  and says that the maintenance is running, without promising an update that is left to you.
- The Claude Desktop extension of NexusBrowser downloads again, and an ARM64 PC gets the ARM64 one. An extension is saved only once its
  checksum and its build provenance are checked.
- The window opens at the right size on a screen set to 125 %, 150 % or more.
- A link clicked in a product's presentation opens in the browser and the presentation stays.
- NexusBrowser no longer shows a fault when Chrome is simply closed, and NexusKeypad removed in Logi Options+ is shown as not installed.
- Claude Code used in the Claude app (Code tab) is recognised.
- Leaving the page during a Microsoft Store update no longer offers that update again while it is being installed.
- A product's activity reads right: more than 200 actions in a day are counted, and a single action or failure is written as one.
- The app no longer reads the whole NexusWindows engine again every few seconds while it is open.
- Installs the NexusSystem 1.12.33 maintenance engine: each product's updates reach its own AI apps, and one AI app whose configuration
  cannot be read no longer stops the others.

## [1.12.33] - 2026-12-29

### Fixed
- An AI app whose configuration cannot be read no longer keeps the products old in the others: engines and plugins are updated
  there, and the unreadable app is named until it can be read.
- Automatic updates of NexusAndroid and NexusRelay reach the AI apps where each one is installed, and only those. They followed the AI
  apps of NexusWindows or NexusBrowser, so a plugin could stay old, or be added where you had removed it.
- Automatic updates no longer install a Codex plugin again when it already has the right version and its files can be read: open
  Codex conversations could lose its hooks. A forced maintenance run (`--force`) still installs it again, for every product, even
  when that run starts by replacing the maintenance engine.
- NexusWindows added to Claude Code without its plugin gets its automatic updates.
- Automatic updates go on after the PC's clock was wrong for a while, and when NexusKeypad is being replaced at the same moment.
- `"skip": "browser"` in `nexussystem.json`, a single name without brackets, is respected by the app and the maintenance too.
- A PATH folder that your account may not list no longer stops the install or the updates of the Codex plugins.
- A Codex server whose address or command is followed by a comment is no longer read as invalid, and replacing an old direct
  server by its plugin keeps your comments between it and the next section.

## [app 1.0.42.0] - 2026-12-28

### Fixed
- "Install all with my AI" no longer asks for NexusFree, which gives administrator rights: it is installed only from its own card.
  Its updates are part of the button once it is installed.
- "Everything is up to date" is said only when every published version could be read. Without a network, the app now names the
  products it could not check.
- A product updated by hand is no longer offered again: the version read on this PC comes before an older maintenance report.
- A request handed to your AI app is shown as ready to send, and its button stays to open it again. It was shown as an installation
  under way for 15 minutes, sent or not.
- An update of NexusWpp that fails, or that Windows has not taken yet, is shown as a warning with a button to the Microsoft Store, and
  counts as done only once Windows has the new version.

## [app 1.0.41.0] - 2026-12-28

### Fixed
- Installs the NexusSystem 1.12.32 maintenance engine: a Codex setting whose name holds a rare character code is read
  correctly instead of being refused.

## [1.12.32] - 2026-12-28

### Fixed
- A Codex `config.toml` whose table or key name uses TOML's eight-digit Unicode form (`"\U00000022"`) is read as TOML says:
  the character was decoded twice, so a valid file was refused or its key misread.

## [app 1.0.40.0] - 2026-12-26

### Fixed
- Installs the NexusSystem 1.12.31 maintenance engine: a power cut, an AI app's settings that cannot be read or a slow
  connection no longer stops the updates of the other products.
- An installation that has succeeded is no longer shown as failed after 10 minutes because a program it started is still
  running.

## [1.12.31] - 2026-12-26

### Fixed
- After a power cut that left the last receipt or a product's state file (`~\.nexus\status`) unreadable, the maintenance
  checks everything and writes them anew. Until now such a receipt failed the next run before any product was checked, and
  such a state file failed NexusRelay, NexusAndroid or NexusFree at every run for good.
- An AI app's configuration that cannot be read (a typo, a file being rewritten) fails only the products it serves, with
  a message naming that AI app. Until now it stopped the whole run at its first product, so the ones that do not use it
  (NexusKeypad) were no longer updated. For a product that is not installed, it is only noted in `errors.log`.
- A product installer, or an AI app's command, that ends while a process it started keeps running is no longer waited for:
  its result counts at once. Until now a successful installer was stopped after 10 minutes and reported failed, and a
  command could hold the run until Windows stopped the task at 30 minutes.
- On a slow connection (between about 0.4 and 1.5 Mbit/s) the maintenance engine can be downloaded: an attempt is given
  up when it receives nothing for 60 seconds, instead of after 60 seconds in all, and the download, its attempts
  together, after 4 minutes. Until now every run failed there, before any product was checked.

## [app 1.0.39.0] - 2026-12-25

### Changed
- Installs the NexusSystem 1.12.30 maintenance engine: NexusBrowser is no longer shown as waiting, nor installed again every
  three hours, when only its engine has a new version.

## [1.12.30] - 2026-12-25

### Fixed
- NexusBrowser no longer stays `pending`, with its installer run again every three hours, after a release of its engine
  alone: the running Chrome extension is compared with the one shipped with the installed engine, not with the engine's
  own version. An extension older than the shipped one is still waited for.

## [app 1.0.38.0] - 2026-12-23

### Changed
- Installs the NexusSystem 1.12.29 maintenance engine: an update that gets stuck is stopped after 10 minutes, shown as
  failed, and no longer keeps the other products from being checked.

## [1.12.29] - 2026-12-23

v1.12.28 was tagged but not published: its clean-runner installation check refused it because NexusRelay 1.23.2 was
released while the catalogue at that tag still pinned 1.23.1. 1.12.29 carries the same changes.

### Added
- `app/tools/update-now.ps1` runs the maintenance at once after a release, outside the app that calls it, and gives its
  result and exit code.

### Changed
- The release procedure checks the catalogs before the tag is made, not only after.
- The Store description names NexusFree, which the app already offers.

### Fixed
- A product installer that never ends is stopped with its child processes after 10 minutes: its product is `failed`, with
  its log, and the next ones are still maintained. Until now it held the run until Windows stopped the task at 30
  minutes, with no product named.
- `app/tools/package.ps1 -Store` refuses a modified tree or a commit that is not on `origin/main`: only the release
  procedure asked for it.
- The tests of `app/tools/install-local.ps1` no longer use the user's Recycle Bin: each run left about ten folders in it.

## [app 1.0.37.0] - 2026-12-22

### Changed
- Installs the NexusSystem 1.12.27 maintenance engine, which checks where every release was built with Sigstore 1.2.0.

## [1.12.27] - 2026-12-22

### Changed
- The maintenance engine checks the provenance of every release with Sigstore 1.2.0.
- The end of the installation shows NexusRelay's Codex project as optional, as it has been since NexusRelay 1.22.0.
- The shared promotion workflow publishes to the MCP registry with mcp-publisher 1.8.41.

### Fixed
- `app/tools/sandbox.ps1` closes its Windows Sandbox window when the test is over, before the guest shuts down: each run
  left a "remote environment is shutting down" error open on the screen.
- `app/tools/sandbox.ps1` keeps its three newest default reports and those of the last day; on a Nexus workstation the
  older ones go to the Recycle Bin. Each held a copy of the package (over 100 MB) and none was ever removed.

## [app 1.0.36.0] - 2026-12-22

### Changed
- The Codex project of NexusRelay is a guide, no longer something left to do (optional since NexusRelay 1.22.0).
- What NexusAndroid can do follows its 1.1.0: banking sites are protected like banking apps, and a
  deletion the screen says is for good asks.
- Installs the NexusSystem 1.12.26 maintenance engine: its own update survives a power cut, a file held by another
  program and an antivirus, and a check no longer downloads Codex's whole plugin catalogue (240 MB).

### Fixed
- The automatic updates left without their engine (removed, or a replacement cut short) get it back when the app starts,
  whatever products are installed.
- NexusBrowser was shown pending, then installed again at the same version, when its bridge was simply stopped and Chrome
  closed, as after a restart of the PC.

## [1.12.26] - 2026-12-22

### Fixed
- NexusBrowser's bridge simply stopped while Chrome is closed (a PC just started: the bridge starts on demand) is no
  longer an unattested connection. The maintenance at sign-in ended "pending" (exit code 2) and the next one reinstalled
  NexusBrowser at the version it already had. Nothing runs then, and both load the installed version at their next
  start. Chrome open without a bridge, and a bridge that runs but cannot be verified, stay pending.

## [1.12.25] - 2026-12-22

### Fixed
Rare endings of the maintenance engine's own update, found by going through each interruption and locked file:
- A working engine that another program holds is never deleted: the update is tried again a day later (1.12.24 could
  delete it when it could not be renamed).
- The new engine is written to the disk before it takes its place, so a power cut cannot leave a file full of zeros.
- The previous engine, held for an instant when it must come back, is waited for instead of being declared lost, and a
  program reading `maintenance.lock` at that moment is no longer taken for a running engine.
- The app (its next version) installs the engine again when the task is there without it, whatever the products installed.
- What killed runs left in the maintenance folder is removed by a later one (an engine copy once it is a day old).

## [1.12.24] - 2026-12-22

### Fixed
- A new maintenance engine taken by Microsoft Defender once in place: Defender keeps the file there, unreadable, until it
  has dealt with it, and a failed attempt to put the previous engine back could delete the good copy it came from. That
  copy is now never touched, a file that cannot be moved is deleted, and the attempts go on for three minutes instead
  of one. Found, then checked on both moments of a quarantine, with Defender itself on a disposable machine
  (`defender.yml`), at every change of this part.
- NexusFree's sentence in the app no longer uses a private nickname, and the README names its plugin.

## [1.12.23] - 2026-12-22

### Fixed
- The maintenance no longer runs `codex plugin list`, which first downloads Codex's whole remote catalogue (240 MB) when
  its three-hour copy is stale: 129 seconds of a 188-second run on 2026-12-22, found by the step timings of 1.12.20. The
  plugin's version is read from the files Codex just installed.
- This catalog pins nexus-free 1.7.2.

## [app 1.0.35.0] - 2026-12-22

### Added
- Each product's page says what it can do on this PC, before you install it: what it does by itself, what needs your
  agreement, what it cannot do. Written from each product's code, the worrying parts included.

### Changed
- What your AI apps did and the guides are now two tabs of one card, so each can be read in full.
- The first start without a network shows the complete product list.
- First Store version since 1.0.32.0: it also brings 1.0.33.0 (a 32 MB download instead of 118 MB, native code) and
  1.0.34.0 (NexusKeypad awaiting your approval in Logi Options+ is said, with the steps), replaced before publication.

## [app 1.0.34.0] - 2026-12-22

### Changed
- Installs the NexusSystem 1.12.22 maintenance engine: a late Relay, Android or Free plugin follows its engine, and
  NexusKeypad stays pending until Logi Options+ has loaded it.

### Fixed
- NexusKeypad was shown up to date while Logi Options+ awaited your approval to load it (yellow triangles on the pad).
  The app now says so, with the steps to approve it, and returns to "up to date" a few seconds after you did.

## [1.12.22] - 2026-12-21

### Fixed
- NexusRelay, NexusAndroid and NexusFree were reported up to date as soon as their engine was, without a look at their
  plugin: Claude Code kept the previous version's hooks and guide until one of its own next starts (NexusRelay 1.21.0
  beside its 1.20.2 plugin on 2026-12-21). The maintenance now reads the plugin files on disk at every run and updates a
  late one through its AI app; when the catalogue does not supply that version yet, the product says so ("pending")
  and the AI apps' commands wait for the catalogue to change.
- NexusKeypad was reported up to date while Logi Options+ kept it off: Logi Options+ 3.10 loads a plugin from outside its
  Marketplace only once the user approved it, and until then the keypad shows yellow triangles (1.12.1 and 1.12.2 on
  2026-12-21). Its row now stays `pending` until Logi Options+ has loaded the installed version, with the steps to
  approve it; nothing is reinstalled meanwhile, and NexusSystem never approves it itself. The installer's exit code 3
  (installed, awaiting that approval) is no longer a failed update, nor a failed installation in `get-nexus.ps1`, which
  lists the approval under "Left to you". An absent Logi Options+ is not reported, a closed one only when its log shows
  it kept the installed version off.
- This catalog pins nexus-relay 1.21.0, nexus-android 1.0.16, nexus-browser 2.44.0, nexus-keypad 1.12.2 and
  nexus-free 1.7.1.

## [app 1.0.33.0] - 2026-12-22

### Changed
- A much lighter app: compiled to native code, without the Windows AI, search and widget modules it never used. The
  download is 32 MB instead of 118 MB, and the installed app 76 MB instead of 303 MB (x64).
- Installs the NexusSystem 1.12.21 maintenance engine: a check with nothing new takes about two seconds instead of
  twenty, and a new engine that cannot run on this PC is replaced by the previous one.

## [1.12.21] - 2026-12-21

### Changed
- An hourly run with nothing new no longer runs the AI apps' plugin commands (some 20 seconds, twice per app, Codex's
  configuration rewritten): it compares the public catalogues with those of the last refresh and checks the plugin
  files on disk. They are still refreshed when a catalogue or a version changes, when a file is missing, once a day,
  and by a forced run; each AI app's catalogue is then fetched once per run instead of once per product.
- `history.jsonl` says what took the time: `steps`, the milliseconds of each step of a second or more.

### Fixed
- One hourly run in three or four took two to three minutes: Codex keeps its remote plugin catalogue for three hours,
  and the plugin commands made it download it again (240 MB on 2026-12-21), for nothing.
- A published maintenance engine that cannot take its place, that Windows does not start (blocked or removed by an
  antivirus) or that crashes no longer leaves the task without a working engine: the previous one is put back, keeps
  the products up to date, says why (`refusedEngine` in the receipt), and tries that same file again a day later.
- This catalog pins nexus-windows 3.22.0, nexus-keypad 1.12.1 and nexus-free 1.6.9.

## [1.12.20] - 2026-12-21

Not released (NexusWindows 3.22.0 came out during its installation check, which its catalog did not pin): see 1.12.21.

## [1.12.19] - 2026-12-18

### Fixed
- Claude Desktop served by a Claude Code plugin: a `claude_desktop_config.json` entry, when one exists, is read first
  and keeps its own state; the plugin counts only when no folder declares the server and it is really installed for
  the user (1.12.17 counted an enabled plugin even with its cache missing).
- The hourly maintenance: only the previous hourly run postpones the next one (a forced or current run no longer
  does), and a receipt left "checking" by a dead run never counts as recent.
- This catalog pins nexus-browser 2.43.2 and nexus-android 1.0.14.

## [app 1.0.32.0] - 2026-12-18

### Changed
- Installs the NexusSystem 1.12.19 maintenance engine: the hourly check is postponed only by the previous hourly run,
  so a forced check no longer delays it, and a check interrupted midway no longer counts as recent.

### Fixed
- Claude Desktop: a server declared in its own configuration is shown with that configuration's state, and a Claude
  Code plugin counts for it only when it is really installed.

## [app 1.0.31.0] - 2026-12-18

### Changed
- Installs the NexusSystem 1.12.18 maintenance engine: conversations opened before an update, which keep their
  version until they restart, are no longer reported as pending, and every hourly check leaves a line in its history.

### Fixed
- NexusFree's home tile showed the raw key `Free.About` instead of its description; every built-in product's
  description is now checked by a test.

## [1.12.18] - 2026-12-18

### Fixed
- The release's installation check reaches a product's server in Claude Desktop through its Claude Code plugin when
  the product writes no `claude_desktop_config.json` entry beside it (NexusBrowser 2.43.1, NexusAndroid 1.0.13): it
  reported them "not declared" and stopped the release of 1.12.17, whose fixes this version releases.

## [1.12.17] - 2026-12-18

### Fixed
- Claude Desktop counts as served when the product's Claude Code plugin of this catalog is on: NexusBrowser 2.43.1 and
  NexusAndroid 1.0.13 no longer write a `claude_desktop_config.json` entry beside it (the Claude app loads both, two
  servers per session), and the release check of 1.12.16 read that as a failed Claude Desktop declaration. Also
  releases the fixes of 1.12.14; this catalog pins nexus-browser 2.43.1, nexus-android 1.0.13 and nexus-relay 1.20.2.

Not released (its release check stopped): see 1.12.18.

## [1.12.16] - 2026-12-18

Not released: see 1.12.18.

## [1.12.15] - 2026-12-18

Not released: see 1.12.18.

## [1.12.14] - 2026-12-18

Not released: see 1.12.18.

### Fixed
- An hourly maintenance run no longer disappears without a trace. The task starts on the same second every hour while
  the next check was due one hour after the previous run's start, so a run that reached its check a few hundred
  milliseconds early found it "not due" and returned without writing anything (four hourly runs missing on
  2026-12-18). A check due within five minutes now runs, and a run that is really not due writes a `skipped` line
  "Not due" in the history. An error escaping a run writes a `failed` line and `errors.log` instead of ending the
  process unseen.
- A finished run leaves `maintenance.lock` empty, so a run still named there is one that ended without recording its
  outcome (killed, or the PC shut down): the next run says so in its message, rather than the name of a long-gone
  process being taken for a run in progress.
- NexusBrowser's installer is no longer run again at nearly every hourly run to retry an activation it deferred while
  nothing had changed (122 such runs since 2026-12-01). It is retried as soon as what blocks it changes (its running
  versions, an unattested part), otherwise at most every three hours, and not at all once it has activated on its own.

## [1.12.13] - 2026-12-18

### Fixed
- Maintenance no longer reports NexusWindows as "pending" because conversations opened before an update keep their
  older engine: that normal wait now has its own state, `installed-in-use`, which counts as up to date, and its message
  names each AI app and the version it keeps (for example "3 Claude conversations keep 3.20.13, 1 Antigravity
  conversation keeps 3.20.17: the installed version applies when they restart. Nothing to do."). "pending" is kept
  for what is really unknown: an engine without a valid runtime receipt, or a version newer than the installed one.
- The stable launcher that NexusWindows' installer sets aside while it runs (`NexusWindows.exe.old-<id>`) is no longer
  taken for an unattested engine, which also hid the attested engine below it.

## [1.12.12] - 2026-12-16

### Fixed
- Codex: a direct NexusBrowser declaration naming its fixed launcher (`%LOCALAPPDATA%\NexusBrowser\NexusBrowser.exe`,
  NexusBrowser 2.40.17 and later) is recognised as the installer's own, like one naming a release folder, so it is
  replaced by the catalog plugin instead of being kept as the user's.

## [app 1.0.30.0] - 2026-12-16

### Changed
- Built on Windows App SDK 2.7.2 and the Windows SDK build tools 10.0.28000.3231, Microsoft's latest releases of the
  app's Windows foundation.
- Installs the NexusSystem 1.12.12 maintenance engine.

## [1.12.11] - 2026-12-16

### Removed
- Nothing in NexusSystem reaches Antigravity through a debugging port any more: the code that typed the install
  request into its chat box through `DevToolsActivePort` is gone (NexusRelay stopped using that port in 1.19.1, and
  Antigravity's official agentapi can only send a message, not prepare one). A test keeps such code out.

### Fixed
- The promotion gate's test runs the real Python interpreter (the one Python's installer registered, the py launcher's
  choice, then PATH), never the Microsoft Store's `python.exe` alias that may come first in PATH, and it still finds
  Python when the session's PATH dates from before its installation.

## [app 1.0.29.0] - 2026-12-16

### Changed
- "Install with Antigravity" opens Antigravity and copies the request for you to paste in its agent (Ctrl+V), instead
  of typing it into its chat box through a debugging port: Antigravity offers no supported way to prepare a message.
- Installs the NexusSystem 1.12.11 maintenance engine.

## [1.12.10] - 2026-12-16

### Fixed
- Maintenance no longer fails "Codex plugin refresh failed." when a file of the plugin's Codex cache entry is in use
  (the Codex app reading its guide or icons, an antivirus scan): Codex sets the old entry aside by renaming it, and
  Windows refuses while a file in it is open ("failed to back up plugin cache entry: Access is denied (os error 5)",
  twice on one PC on 2026-12-16, the next pass succeeding). Such a refusal is now waited out (new attempts after 1, 2,
  4 and 8 seconds), in maintenance and in the installation. The Codex app server started to approve hooks is now
  stopped with its child processes and waited for before the next Codex command.
- Every failed Codex command (catalogue list, add and upgrade, plugin add and list) now says why: its exit code and
  Codex's own error line in the product's message (receipt and `history.jsonl`) and each attempt in `errors.log`. A
  plugin Codex reports added but that is not installed as expected names what is missing (not enabled in
  `config.toml`, folder outside the cache, guide or server declaration missing).

## [1.12.9] - 2026-12-13

v1.12.8 was tagged but not published: its clean-runner installation check refused it because NexusBrowser 2.40.8
was released while the catalogue at that tag still pinned 2.40.7. 1.12.9 carries the same changes, with the
catalogue on nexus-browser 2.40.8.

### Fixed
- Maintenance no longer ends "pending" at every hourly run for a product nothing runs: an installed NexusWindows that
  no AI app runs, and NexusBrowser while Chrome is closed (its live bridge says so), are current, since no session
  keeps an older engine and their next start loads the installed files. NexusBrowser's installer is no longer run
  again every hour while Chrome is closed (111 runs that changed nothing on one PC). An older or unattested engine
  that does run still leaves the product pending, and Chrome running without its extension connected still does too.
- A start refused because another run holds `maintenance.lock` is no longer written to `errors.log` as an error: it
  is a `skipped` line of the history naming the run that holds the lock (engine, process, mode, start time), which
  each run now writes into the lock file while it holds it.
- Downloads from GitHub (latest release, checksums, files, build provenance) are retried twice after a transient
  failure (no answer, a timeout, a server error or a rate limit), and a failure that remains names the URL it
  requested instead of only the host.

## [app 1.0.28.0] - 2026-12-16

### Changed
- Installs the NexusSystem 1.12.10 maintenance engine: refreshing a Nexus plugin in Codex no longer fails when one of
  its files is briefly in use (by the Codex app or an antivirus); maintenance waits a few seconds and tries again. A
  Codex step that still fails now says why in the maintenance history and log.

## [app 1.0.27.0] - 2026-12-13

### Changed
- Installs the NexusSystem 1.12.9 maintenance engine: its hourly run no longer ends "pending" for a product nothing
  runs (NexusWindows when no AI app uses it, NexusBrowser while Chrome is closed), and it no longer reinstalls
  NexusBrowser every hour while Chrome is closed.

### Fixed
- When the app checks the maintenance engine's build provenance, its download from GitHub is retried after a
  temporary network failure, and a failure that remains names the address it requested.

## [app 1.0.26.0] - 2026-12-11

### Security
- Built with .NET 11.0.1, Microsoft's security update of December 8, 2026.

### Changed
- Installs the NexusSystem 1.12.7 maintenance engine, also built with .NET 11.0.1.

## [1.12.7] - 2026-12-10

### Security
- The maintenance engine is built with .NET 11.0.1, Microsoft's security update of 2026-12-08: compiled ahead of
  time with Native AOT, it embeds the fixed runtime.

### Changed
- The catalogue installs the product releases built with .NET 11.0.1: nexus-android 1.0.5, nexus-browser 2.40.7,
  nexus-free 1.6.5, nexus-keypad 1.10.7, nexus-relay 1.18.13 and nexus-windows 3.18.12.

## [1.12.6] - 2026-12-01

v1.12.5 was tagged but not published: its clean-runner installation check refused it because the catalogue at that
tag did not yet pin the newest NexusWindows and NexusBrowser releases. 1.12.6 carries the same changes.

### Added
- Maintenance history: each finished run appends one compact JSON line to
  `~\.nexus\nexussystem\maintenance\history.jsonl` (time, engine version, duration, outcome, the products whose state
  or installed version changed or that failed, and every installer run with its exit code and output file), so the
  runs before the last receipt stay readable. Past 1 MB the file becomes `history.1.jsonl`.
- The receipt (`nexussystem-update.json`) now says which engine wrote it (`managerVersion`) and how long the run took
  (`durationMs`); the app reads both, older receipts without them still read.
- `NexusMaintenance.exe --status` (and `get-nexus.ps1 -MaintenanceStatus`) lists where every log is (`logs`): the
  receipt, the history, the installer outputs, `errors.log` and the app's `app.log`, including its Store copy under
  the package's `LocalCache`. `UPDATES.md` documents them.

### Fixed
- A product installer's output is kept after a success too (`*.ok.log`) and every output is named in the history, so
  a failed one is no longer orphaned by the next run; among the 20 kept, failed outputs go before successful ones.
- A start refused because another run holds the lock, and a receipt that could not be written, now leave a line in
  `maintenance\errors.log` (the latter also in the history, and the run exits 1) instead of ending silently.
- The daemon credential (`NEXUS_MCP_TOKEN`) passed to a product installer is masked in that installer's log.

## [1.12.4] - 2026-12-01

### Changed
- The maintenance installs a new release again at its first run, without the 15-minute wait of 1.12.3: the user's
  decision (2026-12-01). An antivirus check, when one is run, happens before a version is promoted, never on the
  user's PC after its publication.

## [1.12.3] - 2026-12-01

### Changed
- The maintenance no longer installs a release in the minutes that follow its publication: a product version, or a
  newer maintenance engine, is taken by the first run that comes 15 minutes after it was published, and the status
  file says so until then (`pending`, with the time). This leaves its publisher the time to run it under an
  antivirus and withdraw it: on 2026-12-01 a version was installed one minute after its release, before that check
  had ended. `--force` does not shorten the wait; a product's own installer still installs at once.

### Removed
- CI: the zizmor workflow audit. CodeQL (language `actions`) and OpenSSF Scorecard already audit the workflows.

## [app 1.0.25.0] - 2026-12-01

### Fixed
- A product whose engine was removed after its installation (an antivirus quarantine, for example) is now reported
  as failed, with the missing file named, instead of being left out as if it had never been installed.
- A failed update now says which file could not be written and why.

## [1.12.2] - 2026-12-01

### Fixed
- After the maintenance engine replaces itself with a newer published one, the status file no longer says that the
  previous run was interrupted: the outgoing engine names the one taking over (`handover`), and that hand-over is
  one run. An engine up to 1.12.1 does not name it, so the message appears one last time when it updates.

### Changed
- `RELEASING.md` says how a build is checked against Microsoft Defender before it is promoted and pinned: its
  executables are run again several minutes after they were installed, since a first successful start proves nothing.

## [1.12.1] - 2026-11-30

### Added
- The release check runs the AI apps' own validators beside the catalog tests: `claude plugin validate` on the
  marketplace and on each pinned plugin, `agy plugin validate` on each product's Antigravity plugin. CI installs both
  command lines in its temporary folder (Claude Code's pinned by version and hash, Antigravity's from Google's
  installer), signed in to nothing, and fails when one is missing; on a PC without them the checks are skipped and
  say so.

### Fixed
- Maintenance no longer takes a folder left by a failed installation for the installed version of NexusRelay or
  NexusAndroid: the installed engine is the one the product itself records (`engine.txt`). When that engine is gone
  or unreadable (an antivirus quarantine, as on 2026-11-30), the status file says so and names the file, instead of
  dropping the product from its list.
- A maintenance failure now says what failed: a file that cannot be replaced is named (after a short wait while
  another program reads it), and an error that is not the engine's own refusal carries its kind, where the status
  file once held only `UnauthorizedAccess_IODenied_NoPathName`.

## [app 1.0.24.0] - 2026-11-28

### Changed
- The app now proves by itself that the maintenance engine it installs was built by NexusSystem's official release
  workflow (Sigstore build provenance), with nothing else to install or sign in to. An engine whose proof is refused
  or cannot be checked is not installed.

## [1.12.0] - 2026-11-28

### Changed
- Build provenance is verified by the maintenance engine itself, always: each release's own Sigstore bundle
  (`<Product>-X.Y.Z.intoto.jsonl`) is checked in process (certificate chain, transparency log and signature against
  Sigstore's public trust root, then the signing workflow, the source repository and ref, and the file's SHA-256 among
  the attested subjects) before a downloaded installer or engine is written to disk. Until now this ran only through
  the GitHub CLI and checked nothing when `gh` was absent or signed out. Accepted signers are unchanged: NexusSystem's
  shared release workflow for the product's `main`, or the product's own workflow from its tag or `main`; the engine
  itself only from NexusSystem's release workflow at its tag.
- A file whose provenance is refused (other repository or workflow, altered bundle, release without bundle, file not
  attested) is never installed. A provenance that cannot be checked (bundle or trust root unreachable) is reported as
  such, never as verified, and nothing is installed; the next hourly cycle tries again.
- New dependency of `Nexus.Core`: `Sigstore` 1.1.1 (MIT, pure C#, Native AOT compatible), with `Tuf` 1.1.1 and
  `BouncyCastle.Cryptography` 2.7.0. `NexusMaintenance-x64.exe` grows from 8.6 MB to 11.3 MB. The trust root is kept
  in memory: nothing is written to the user's profile.

### Removed
- The engine and the app no longer start `gh attestation verify`. `get-nexus.ps1`, which runs before any engine exists,
  keeps its optional `gh` check of the engine it downloads.

## [app 1.0.23.0] - 2026-11-27

### Changed
- Runs on .NET 11, which the app carries with it: nothing to install on your PC.

## [1.11.1] - 2026-11-27

(`v1.11.0` was never published: its clean-Windows pack check refused an engine of 1.11.0 with a catalogue still at
1.10.0. A test now keeps `get-nexus.ps1`'s maintenance version and the catalogue's version equal.)

### Changed
- .NET 11: the SDK `global.json` pins (11.0.100), the maintenance engine `NexusMaintenance.exe` (Native AOT, its
  compiler and trimmer 11.0.0), `Nexus.Core`, the app and the tests. Nothing to install: the engine is a single native
  file. The SDK's new rules are met at their root (`JsonElement.Parse` in the tests; explicit arrays where CsWinRT
  cannot give a collection expression a concrete type).
- The catalogs pin the .NET 11 releases: NexusBrowser v2.38.0, NexusWindows v3.18.0, NexusRelay v1.16.0, NexusFree
  v1.5.0, NexusAndroid v0.26.0 and NexusKeypad v1.10.0 (its Logitech plugin stays on .NET 10, the runtime Logi's
  plugin service ships).
- Dependencies: xUnit v3 4.0.3 (Microsoft.Testing.Platform 2.5.2) for the tests, and the pinned GitHub Actions
  (CodeQL 4.39.3, setup-dotnet 6.1.0, zizmor 0.8.1). The shared product workflows are unchanged. Dependabot no longer
  proposes a new major of the AOT compiler and trimmer, which follow the .NET 11 runtime of the SDK `global.json` pins.

## [app 1.0.22.0] - 2026-11-27

### Changed
- Built on Windows App SDK 2.7.0, Microsoft's latest release of the app's Windows foundation.

### Removed
- NexusInDesign is no longer offered: Adobe's official connector now covers InDesign. Its page, its "Adobe products"
  tab and its updates are gone; an installation already on your PC is left as it is.

## [1.10.0] - 2026-11-27

### Removed
- NexusInDesign is retired: Adobe's official "Adobe for Creativity" connector now covers InDesign (in the cloud, with
  a local version announced for 2027). The catalog (`products.json`, its "Adobe products" group), both plugin
  catalogs (`nexus-indesign`), the pack (`get-nexus.ps1 -Only/-Skip`, `NexusMaintenance.exe --install`), the hourly
  maintenance, the app (its page, its icons, its running-server detection) and the clean-Windows pack check no
  longer list, install, update or check it. A `-Only`, `-Skip` or `nexussystem.json` that still names `indesign` is
  told it is retired and goes on without it (`-Only indesign` alone selects nothing); an existing installation
  (`~\.nexus\nexus-indesign`, the `nexus-indesign` plugins of Claude Code and Codex, a running `NexusInDesign.exe`)
  is left untouched and ignored.

## [app 1.0.21.0] - 2026-11-24

### Removed
- NexusAGYmail is no longer offered: Antigravity's official Gmail connector replaces it. Its page, its Gmail sign-in
  and its updates are gone; an installation already on your PC is left as it is.

## [1.9.0] - 2026-11-24

### Removed
- NexusAGYmail is retired: Antigravity now has an official Gmail connector. The catalog (`products.json`), the pack
  (`get-nexus.ps1 -Only/-Skip`, `NexusMaintenance.exe --install`), the hourly maintenance, the app (its page, its
  Gmail sign-in, its running-server detection) and the clean-Windows pack check no longer list, install, update or
  check it. A `-Only`, `-Skip` or `nexussystem.json` that still names `agymail` is told it is retired and goes on
  without it (`-Only agymail` alone selects nothing); an existing installation (`~\.nexus\nexus-agymail`, the
  `nexus-agymail` Antigravity plugin, a running `NexusAGYmail.exe`) is left untouched and ignored.

### Added
- The Store's release notes are generated: `app/tools/package.ps1 -Store` writes `release-notes.en.txt` (the
  version's `[app a.b.c.d]` section of this file) and `release-notes.fr.txt` (the same section of
  `app/store/release-notes.fr.md`, its versioned French translation) next to the package, as plain text, and fails
  before building when a section is missing or empty, the two languages have different entries, or a text exceeds
  Partner Center's 1,500 characters (`app/tools/release-notes.ps1`, `app/tests/test_release_notes.ps1`). App
  1.0.19.0 went to the Store with the notes of 1.0.18.0, typed by hand in Partner Center; the hand-written "What's
  new" of `app/store/listing.md` is gone.

## [app 1.0.20.0] - 2026-11-08

### Changed
- A product's page fits the window: "On this PC", then the help and guides, then what your AI apps did, each card
  scrolling inside itself when the window is short, and a margin under the product's page of the site.

## [app 1.0.19.0] - 2026-11-08

### Changed
- The app no longer extracts and runs `get-nexus.ps1` in `%TEMP%`: when an older installation lacks the maintenance
  task, it installs the native engine of its catalog release (`NexusMaintenance.exe` 1.8.0, checked against the
  release's `SHA256SUMS.txt` and, when `gh` is signed in, its build provenance) under `%USERPROFILE%\.nexus` and
  registers its task through the Task Scheduler API, in the app's own process.

## [1.8.0] - 2026-11-08

### Changed
- The pack's installation moved from PowerShell to the native engine: `get-nexus.ps1` (about 1,500 lines before) is
  now a minimal bootstrap that downloads `NexusMaintenance.exe` of its own release, checks its SHA-256 (and its build
  provenance when `gh` is signed in) and runs it in the same console. `NexusMaintenance.exe --install` does
  everything else, with the same options, plan, messages, checks and summary as before: AI app detection, the plugins
  of Claude Code and Codex, each product's official installer (its release's `get.ps1`, checked, now with its build
  provenance too when `gh` is there), the exact removal of Codex's old direct declarations, and the hourly task.
  `--install-maintenance`, `--maintain` and `--status` replace the script's maintenance part; the hand-over
  contract of the 1.6 PowerShell worker (`-Maintain -MaintenanceCurrent`) is kept.
- The "NexusSystem Update" task is registered through the Task Scheduler API (source-generated COM interop, also in the
  native engine) instead of PowerShell's cmdlets, with the same settings; a task its owner disabled stays disabled.
- Installing the engine never stops one that runs: it is renamed aside (under a unique name while an older one still
  runs), put back if the new file cannot take its place, and engines set aside are removed once nothing runs them.
- Tests: the PowerShell tests of the pack (`test_pack.ps1`, `test_codex_pack.ps1`, `test_maintenance.ps1`) became
  xUnit tests of the engine (`PackInstallerTests`, `MaintenanceSetupTests`: fresh installation, update while an
  engine runs, failed replacement restored, a real Task Scheduler round trip), and `ScriptTests` runs the bootstrap
  with this commit's engine on a throwaway profile.

### Fixed
- A product release's build provenance was refused when the official `gh` tool was installed but not signed in
  (exit code 4: it cannot read attestations), so the hourly maintenance failed every product update on such a PC and
  the new pack check failed on GitHub's runners. That case now checks nothing, as without `gh`; the SHA-256 is
  verified anyway, and a real attestation failure stays fatal.
- `get-nexus.ps1` removes the PowerShell worker of releases up to 1.6.54 (`~\.nexus\nexussystem\maintenance\get-nexus.ps1`)
  when a development engine is selected as well: on the author's workstation it stayed, and the workstation sync kept
  installing products with that 1.6 script (07/11/2026). The public installation already removed it.
- `app/tools/sandbox.ps1` stops with the reason when the Windows Sandbox is gone before the guest's result (closed,
  connection lost, never started: `app/tools/sandbox-watch.ps1`, checked every 5 s through `wsb list`, 15 s of grace)
  instead of waiting until its 30-minute timeout. On 07/11/2026 the Sandbox's connection was lost before the guest's
  user logon (its logon command never ran) and the script kept waiting.
- `app/tools/sandbox.ps1` can start an unsigned Store package: the Sandbox guest enforces Smart App Control whatever
  the host's setting and refused app 1.0.18.0, test-signed in the guest, with `0x800711C7`. With `-Certification` on
  an unsigned package (or `-DisableSmartAppControlInGuest`) the guest turns it off for itself only before installing
  and records it in `result.json`; the host's state must be the same after the run (`app/tools/sandbox-policy.ps1`,
  `app/tests/test_sandbox_policy.ps1`).
- Tests: no test can show a Windows error box. The test process sets the error mode (no critical-error, crash or
  missing-file box) when it loads, and every process it starts inherits it; a test checks it in a child process.

## [app 1.0.18.0] - 2026-11-07

### Changed
- The app installs and maintains the Nexus products with catalog 1.7.3: its embedded `get-nexus.ps1` and maintenance
  engine bound each AI app command line (5 minutes, then stopped with its child processes and reported with its last
  output), and a cancelled or stopped run is reported `failed` (retryable) instead of staying `checking`.

## [1.7.3] - 2026-11-07

### Fixed
- Maintenance engine: an AI app command line (`claude plugin marketplace update`, `codex plugin ...`) could run with
  no limit, so one stuck command kept the hourly run going until Task Scheduler stopped it at 30 minutes
  (`ExecutionTimeLimit`, result 0x41306) and the receipt stayed `checking` for the next hour. Each command now gets
  5 minutes, then is stopped with its child processes and reported with its last output; its standard input is closed
  instead of inherited. A failed command says why (`Claude plugin update failed (exit code N: <its last error
  line>)`) instead of a bare "failed".
- A cancelled run writes `failed` (retryable) instead of leaving `checking`, and a run that finds a `checking`
  receipt (its predecessor was stopped outright) says it resumed it.

### Changed
- `CHANGELOG.md` follows Keep a Changelog again: each Store app version since 1.0.13.0 has its own dated
  `[app a.b.c.d]` section instead of "(app ...)" subsections of catalog versions, every section has its link at the
  end of the file, and the header no longer promises `nexussystem-v*` tags (the site reads the app's version from the
  Microsoft Store since 2026-11-04). `ChangelogTests` checks the format, the links and that the app's `<Version>` has
  its section; `RELEASING.md` says so.

### Security
- CodeQL runs from a workflow file (`codeql.yml`: `actions` and `csharp`, build mode none, actions pinned by SHA)
  instead of GitHub's default setup, now turned off: OpenSSF Scorecard credits SAST only through a workflow when
  commits land without pull requests (it scored 0), as for the products since 2026-11-07.

## [1.7.2] - 2026-11-07

### Added
- `tests/NexusSystem.Tests/PromoteGateTests.cs`: the promotion's checks step, run exactly as the workflow runs it,
  against a local stand-in for the GitHub API (red refused at once, running awaited, absent or unfinished refused, the
  latest run of each workflow counted, the calling workflow and dynamic workflows left out, paginated check runs).
- `tests/test_engine_replacement.ps1`, run on every push after the native build: the real `NexusMaintenance.exe` is
  started, its file is renamed aside and replaced before any of its code runs (as its self-update does), and it must
  still complete its cycle. Native AOT maps the whole image at start, so a running engine never reads its path again,
  unlike the .NET single-file bundle of NexusFree 1.3.2 (the same test fails on a single-file build of this engine).

### Changed
- `product-promote.yml` publishes a product's stable release only once every check of the build's commit is green
  (NexusBrowser 2.35.28 was promoted with its Tests workflow red: the promotion depended on its own build only). A new
  read-only job `checks` reads the commit through the GitHub API (`actions`, `checks`, `contents`, `statuses: read`):
  the latest run of each product workflow except the calling one, other apps' check runs and commit statuses. It
  waits for those still running (`checks-timeout-minutes`, 60 by default) and refuses, naming each, a red or cancelled
  one, a workflow declared in `required-workflows` (default `tests.yml security.yml codeql.yml`) that is missing or
  never ran, or a wait that runs out. The caller's job now grants `actions: read`, `checks: read`, `statuses: read`.
- The release's pack check runs the maintenance engine with exactly the command line its task registered, against
  the release being checked rather than the one already published: `get-nexus.ps1 -MaintenanceFrom` (tests only) now
  registers the task with `--test-catalog <local catalog> --test-engines <folder>`, and the engine then takes that
  catalogue as the release, after checking that it carries the engine's version and that the engine is the one the
  folder's `SHA256SUMS.txt` lists (SHA-256); it never replaces itself and Codex reads that catalogue in place.
- The pack check no longer accepts every pending result: exit code 0, or 2 only when each pending product is
  NexusWindows with no AI app running or NexusBrowser with its daemon on the installed engine and no Chrome running.
- `app/tools/package.ps1` builds in `~\.nexus\build\NexusSystem\store<version>` (`-Store`) or `...\msix` by default,
  no longer under `%LOCALAPPDATA%`, which an MSIX app such as Claude redirects into its private cache (the cause of
  the 0-byte package sent to Partner Center on 2026-11-05). The reports of `app/tools/sandbox.ps1` and
  `app/tools/wack.ps1` go there too by default (`sandbox-<id>`, `wack`).

### Fixed
- Maintenance no longer fails a product when Codex's Nexus catalogue comes from another source (a local folder, a
  fork): that route is kept, not refreshed, and the product's status names the source instead of "Codex catalogue
  refresh failed".

## [app 1.0.17.0] - 2026-11-07

### Changed
- The app installs and maintains the Nexus products with catalog 1.7.2: the hourly maintenance is the native
  `NexusMaintenance.exe` engine (no PowerShell, no console host), product installers keep working from a
  PowerShell 7 window, and a signed-out GitHub CLI no longer stops an installation.
- Its embedded maintenance engine also carries two changes of catalog 1.7.2: a Codex catalogue from another source is
  kept without failing the product, and the engine's test options (`--test-catalog`, `--test-engines`, used by the
  pack check only; a registered task without them is unchanged).
- Windows App SDK 2.6.5 (was 2.5.1) and Windows SDK Build Tools 10.0.28000.2957; current NuGet packages;
  System.Management is no longer used.
- The app embeds the repository root's `get-nexus.ps1` itself: the `app/pack` copy and its `sync.ps1` are gone, and a
  missing script now fails the build instead of the running app.
- Every project builds with the same rigor from `Directory.Build.props`: warnings as errors, the recommended .NET
  analyzers and code style at build (the app, its tests and the probe were missing some of them).
- NexusWindows checks accept a single-file Native AOT engine (`NexusWindows.exe` alone, attested by its own hash in
  the installation and in the runtime receipt) as well as the framework-dependent one, whose `NexusWindows.dll`,
  `.deps.json` and `.runtimeconfig.json` must be recorded together; a partial set is not an installation.

## [1.7.1] - 2026-11-07

### Changed
- A catalog release is published only after the full installation passes on a clean Windows runner from its tagged
  commit, with the very maintenance engines it publishes (`pack.yml`, now also run by hand instead of `test.yml`):
  every product installed, every declared server reached, a second run green, and the installed engine started from
  PowerShell 7 (`--current --force`) with no product failed. `get-nexus.ps1 -MaintenanceFrom` (tests only, with a local `-Catalog`) takes that engine
  from a folder with its `SHA256SUMS.txt`, checked the same way, since its release does not exist yet.

### Fixed
- Maintenance started from a PowerShell 7 window no longer breaks product installers: Windows PowerShell inherited
  the PowerShell 7 module path, lost `Get-FileHash` and stopped the update (seen with NexusFree 1.3.0).
- `get-nexus.ps1` no longer fails when the GitHub CLI is installed but not signed in: the maintenance engine's build
  provenance is then reported as not checked (its SHA-256 is still verified), as when gh is absent.

## [1.7.0] - 2026-11-07

### Changed
- The hourly maintenance is now `NexusMaintenance.exe`, a native Windows engine (C#, ahead-of-time compiled for x64
  and ARM64, no .NET to install) that the **NexusSystem Update** task starts directly: no PowerShell, no execution
  policy override, no console host. Each catalog release publishes it beside `get-nexus.ps1`, in `SHA256SUMS.txt`
  and in its build provenance. It keeps the same rules: published releases only, installed products and existing
  active routes only, running AI sessions preserved, the same `~\.nexus\status\nexussystem-update.json`. It replaces
  itself with the newest published engine (never an older one); product installers run with `RemoteSigned`.
- `get-nexus.ps1` installs the engine of its own release, checked, and registers the task on it; `-Maintain` runs it
  then registers it, which also hands over from the PowerShell worker of releases up to 1.6.54. Its other modes are
  unchanged.
- One detection for the app and the maintenance: the AI apps found (Claude Desktop's signed Code engine included),
  each AI app's declared state of a product and Codex's `config.toml` (a lexical reader that refuses what it does not
  understand) are read by the same C# code. The process list is read natively instead of through WMI.
- On the author's workstation, `developmentCoordinator` now names an engine built from the repository
  (`app/tools/maintenance-dev.ps1`).
- The app's changes of this release are in [app 1.0.17.0].

### Fixed
- `get-nexus.ps1` ran each product's checked `get.ps1` with `-ExecutionPolicy Bypass` since 1.6.31, although 1.6.2
  had narrowed it to `RemoteSigned`: it is `RemoteSigned` again, as in the maintenance engine (local files saved
  without a mark of the web, so the same effect with the narrowest setting).
- Dependabot never proposed a NuGet update: on its Linux runner `USERPROFILE` is unset, so the build folder became
  `/.nexus` and every restore was denied. The build folder now comes from .NET's own user profile path.
- `app/tools/capture.ps1` stopped with "capture fr dark did not finish": its fixed 90 s no longer covered nine
  products' pictures. The deadline now follows the number of products in `products.json`.

## [1.6.54] - 2026-11-06

### Changed
- Pin NexusKeypad 1.8.30 in both AI plugin catalogs: each Marketplace edition's release now carries a ready profile
  (`.lp5`) to import in Logi Options+.
- Pin NexusBrowser 2.35.14 in both AI plugin catalogs: Chrome's toolbar icon is the site medallion without its
  lettering.
- Pin NexusBrowser 2.35.13 (task rename steps written to install.log), NexusKeypad 1.8.29 (relay conversations
  recognized under both names) and NexusRelay 1.13.3 in both AI plugin catalogs.
- Pin NexusRelay 1.13.4 in both AI plugin catalogs: the commit guard defaults to the repositories under C:\Nexus.
- Pin NexusBrowser 2.35.12 and NexusWindows 3.16.17 in both AI plugin catalogs: product names without a space
  everywhere; NexusBrowser's scheduled tasks are renamed "NexusBrowser Bridge/MCP/Update" on update.

### Fixed
- A product update that failed during the hourly maintenance only said "The product update failed.": the published
  installer's output and errors are now kept in `~\.nexus\nexussystem\maintenance\logs` (UTF-8, the 20 newest),
  and the product's entry in `~\.nexus\status\nexussystem-update.json` names that file (`log`) and the installer's
  exit code in its message. The same applies when the installer exits cleanly without reaching the published version;
  a successful run removes its log.
- NexusFree showed "Installed · version 1.2.5" instead of "Up to date": the app never read its latest release, as
  neither `products.json` nor the app's list of GitHub repositories named NexusFree. Both do now, and a test requires a
  release repository for every ready product. The catalog fix reaches the Store app already installed.
- NexusKeypad 1.8.30 pinned to its `connecteurs` folder again in both AI plugin catalogs (it pointed at the
  Logitech plugin folder). The catalog tests reuse or rebuild a cached checkout instead of failing on Git's
  read-only files.

## [app 1.0.16.0] - 2026-11-05

### Fixed
- On the Updates page the state column starts at the same place on every row: the button column has one width, so a
  Microsoft Store product's "Open in the Store" no longer pushes its state left, and the busy ring of an update takes
  the dot's slot.

## [app 1.0.15.0] - 2026-11-04

### Changed
- Home laid out like the Microsoft Store's: the banner shows each product's poster across the whole slide, with its
  icon, name and button over it, and two product tiles beside it; each group is one panel of compact rows (icon,
  name, sentence, state, button).
- An update is seen at a glance: a count on "Updates" in the menu, a dot on every product that has one, and a banner
  at the top of the home page naming them with "See updates". The published versions are read at start and every
  30 minutes.
- Every installed product's page has "Check for an update" under its state, the same check as the Updates page.
- NexusKeypad and NexusAGYmail pages show what the AI apps did with them (24 h), like the other AI products.
- The app and its package logos (Start, taskbar, Store, tiles) show the julienpiron.fr medallion on a transparent
  background at every size, like the site: no dark square around it, and the knot badge at the bottom of the ring is
  kept whole (it was dimmed with the inner circuits). NexusFree, NexusInDesign and NexusWpp cards now come from the
  same kit as the other products (`tools/icon-from-site.ps1`).
- At 32 px and less (`Square44x44Logo` target sizes: taskbar, Start, Alt+Tab, Explorer; small `nexus.ico` entries)
  the icon is the same julienpiron.fr medallion as the large one, with only its "JULIENPIRON.FR" lettering, unreadable
  at that size, erased.

### Fixed
- Long ✓ / ✗ lines and the "On this PC" summary wrap instead of being cut (NexusWpp's "Installed from the
  Microsoft Store" line).

## [1.6.53] - 2026-11-04

### Changed
- Product names are written without a space everywhere, like their repositories: pin NexusAndroid 0.23.9,
  NexusInDesign 4.1.5 and NexusRelay 1.13.2 in both AI plugin catalogs; the installer, the app and INSTALL-AI.md
  name the Codex project "NexusRelay" (NexusRelay 1.13.2 still finds a project named "Nexus Relay").
- Pin NexusAndroid 0.23.8, NexusBrowser 2.35.9, NexusFree 1.2.5, NexusInDesign 4.1.4, NexusKeypad 1.8.28,
  NexusRelay 1.13.1 and NexusWindows 3.16.15 in both AI plugin catalogs: plugin display names without a space.
- Same `.gitattributes` as every Nexus repository (2026-11-04): LF in Git and on disk, CRLF only for `.cmd`/`.bat`; files stored with CRLF were renormalized once.

### Fixed
- Pin NexusBrowser 2.35.7 in both AI plugin catalogs: small toolbar icon at 16 and 32 px.
- Pin NexusAndroid 0.23.7, NexusBrowser 2.35.5, NexusFree 1.2.4, NexusInDesign 4.1.3, NexusKeypad 1.8.27,
  NexusRelay 1.12.12 and NexusWindows 3.16.12 in both AI plugin catalogs: product icons on a transparent background,
  with the knot badge of the medallion kept whole.
- Pin NexusBrowser 2.35.4 in both AI plugin catalogs: the spinning toolbar logo is cut to its circle and flashes at start.
- Pin NexusBrowser 2.35.3 in both AI plugin catalogs: property-based robustness tests and the fixes they found.
- `products.json`: NexusInDesign links to its new site page; NexusFree no longer points to a missing banner.
- `INSTALL-AI.md` lists the `free` key (NexusFree) in the product table.
- Pin NexusWindows 3.16.10 in both AI plugin catalogs: plain sends without an expect stay out of its error log.
- Pin NexusAndroid 0.23.6 in both AI plugin catalogs: a readable phone checkup with an accurate store-origin check.
- Pin NexusWindows 3.16.9 in both AI plugin catalogs: its diagnostic logs keep the engine's fixed failure reasons.
- Pin NexusRelay 1.12.4 in both AI plugin catalogs so the installed skills describe equal peers under `host: all`.

## [1.6.52] - 2026-11-03

### Fixed
- JSON settings updates use a flushed adjacent file and a same-volume replacement rename. Killing the previous
  `File.Replace` writer could leave `settings.json` missing. Existing permissions are applied to temporary files
  and distinct backups before writing any data. Tests interrupt real repeated replacements after writer startup,
  and verify protected permissions, complete JSON and refusal without data loss when the target is locked.
- Local deployment recycles only verified, unused NexusSystem copies; active copies and unrecognized folders stay
  intact. Links are refused and recycling is confirmed. If recycling is unavailable, no permanent-delete fallback
  is used. Installer and crash-test fixture cleanup follow the same rule.

### Changed
- Pin the audited stable releases of NexusAndroid 0.23.5, NexusWindows 3.16.8, NexusBrowser 2.34.5,
  NexusInDesign 4.1.2 and NexusFree 1.2.3 in both AI plugin catalogs. NexusFree routing covers every operation
  requiring Administrator / SYSTEM privileges, independently of command names.

## [1.6.51] - 2026-11-03

### Added
- NexusFree in the pack: `get-nexus.ps1 -Only free` runs its published installer (one UAC prompt the first time) for
  Claude Code, Codex and Antigravity, and maintenance updates an installed NexusFree like the other engines. It is
  opt-in: it gives the account SYSTEM commands without UAC, so a run without `-Only free` never installs it. The app
  showed NexusFree since 1.6.50's catalog, but its "Install by the AI" reached a pack that did not know it.
- A catalog test fails when a ready product of `products.json` or a catalog plugin is missing from the pack.

### Changed
- `test.ps1` no longer suggests `Install-Module -Scope CurrentUser` when PSScriptAnalyzer is missing: that scope
  installs into Documents, which OneDrive often syncs. It suggests `Save-PSResource -Path` to a module folder outside
  Documents.

### Fixed
- Pin NexusWindows v3.16.5 in both catalogs, allowing direct semantic actions on stable controls while unrelated
  parts of the interface update.

## [1.6.50] - 2026-11-03

### Fixed
- Codex no longer asks again for the hooks of NexusRelay and NexusKeypad after a maintenance update. Refreshing the
  catalog updates every installed Nexus plugin, but only the plugin being installed (NexusWindows, NexusBrowser,
  which have no hooks) had its new hook versions approved. The catalog refresh now approves the hooks of every
  installed plugin of this catalog, through Codex's own app server; other catalogs and disabled hooks are untouched.
- Pin NexusInDesign v4.1.1 in the Claude Code and Codex catalogs, correcting the skill description's YAML syntax.
- Parse skill front matter as YAML in catalog tests so folded descriptions retain their text and malformed YAML fails validation.
- Local app install (`app/tools/install-local.ps1`): earlier local copies (other versions and payloads, the older flat
  layout and old `publish-*` folders) are removed once the new copy is installed, unless a running NexusSystem uses
  them. They had grown to 6.6 GB on the author's PC.

## [1.6.49] - 2026-11-02

### Security
- The release carries its provenance bundle (`NexusSystem-X.Y.Z.intoto.jsonl`) beside `get-nexus.ps1`, like the
  products' releases: anyone can check the file offline with Sigstore, and OpenSSF Scorecard counts the release as
  signed.

## [app 1.0.14.0] - 2026-11-02

### Changed
- "Install with AI" > "With Antigravity" opens Antigravity on a new conversation with the request already written in
  its chat box, like Claude Code and Codex: the user only presses Enter. Antigravity has no link that fills its chat,
  so the app writes it through the local debugging port Antigravity opens for itself; it never sends, and never
  overwrites a draft. When that fails, the request stays copied to paste, as before.
- No developer guide in the app: NexusAGYmail shows "Gmail connected" or its "Connect Gmail" button only, without the
  GitHub page and its PowerShell lines; the keypad step no longer links to GitHub.
- A product's page uses the whole window: under its banner, its julienpiron.fr page (video and explanations) on the
  left, and on the right "On this PC", what the AI apps did with it in the last 24 hours (its journal, failures in red)
  and the guides.
- Home: the banner shows each product's picture whole (never cropped) beside its words; product tiles are wider (three
  columns on a large screen) and laid out like store tiles (icon, name and group, two lines, then the state and the
  button on one line).
- The app is laid out like the Microsoft Store. Every product has the same page, without tabs: a banner in its color
  (large icon, name, publisher and group, one sentence, one large button and its state), its video played in place
  (or its picture), "About" with "See the full page" (its julienpiron.fr page inside the app) and "On this PC". The
  home page opens with a banner that shows the products in turn; "Updates" has its own page at the bottom of the
  menu, as in the Store: every installed product, its state and its button, and "Get updates". `products.json`
  gives each product its `video`.
- "On this PC" opens with one answer: "Everything is ready on this PC", or "One thing is left to do, just below".
  Each product checks what it needs the way the product itself does: Gmail connected or a "Connect Gmail" button
  (NexusAGYmail's own sign-in), the phone connected or waiting for "Allow USB debugging?" (adb), the keypad's 18 keys
  on the pad (its Logi Options+ profile), Chrome connected or simply closed (it reconnects by itself). A step shows only
  while something is left to do; guides stay under "Help and guides".
- A product of the online catalog is the same product as the built-in one (equality by key): its own checks (Windows
  engine, Chrome bridge...) apply to it again.
- `--capture` also takes each product's "On this PC" tab.

### Fixed
- A Microsoft Store product (NexusWpp) shows its installed version and the version the Store serves, with "New version
  X" and an "Update" button like the AI products. It said only "Installed · Microsoft Store" while a PC stayed on
  1.0.45.0 with 1.0.51.0 published. The served version comes from the Store's display catalog (its MSIX package), not
  from GitHub (its release lags behind the submission) nor winget's msstore source (it reports "Unknown", so
  `winget upgrade` saw nothing). "Update" and "Get updates" take the Store's package with
  `winget install --source msstore --force`.

## [1.6.48] - 2026-10-31

### Fixed
- The pack writes Claude Code's `settings.json` atomically (a temporary file beside it, then swapped in whole): a pack
  interrupted mid-write no longer leaves a truncated settings file. A test kills the write again and again and reads
  whole JSON every time.

### Changed
- Releases are immutable on every product repository: a published release's files and tag can no longer change, and
  `gh release verify` checks it. A catalog release is now published by the `release` workflow from its pushed tag, with
  `get-nexus.ps1` and `SHA256SUMS.txt` attached at creation (`release-assets` added them afterwards).

## [1.6.47] - 2026-10-31

### Changed
- Codex no longer asks to approve a Nexus plugin's hooks after every update: once the pack installs or refreshes a
  plugin, Codex's own app server lists that plugin's hooks and records their current hashes (Codex's hashing, nothing
  recomputed). Other plugins and hooks turned off are left alone; if that step fails, Codex simply asks once.

### Fixed
- Pin NexusInDesign v4.0.2 in the Claude Code and Codex catalogs, fixing engine startup with current signed Codex installations.

### Security
- CodeQL (GitHub default setup) and the OpenSSF Scorecard workflow run again on every push to main.

## [1.6.46] - 2026-10-31

### Fixed
- The "NexusSystem Update" task no longer opens a window at sign-in and every hour: it starts PowerShell through
  `conhost.exe --headless`, because Windows Terminal, the default console on Windows 11, ignores
  `-WindowStyle Hidden`. Installing or updating NexusSystem registers the task again with the new action.

## [1.6.45] - 2026-10-31

### Added
- NexusInDesign is installable (`-Only indesign`): its `get.ps1` installs the native engine
  (`~\.nexus\nexus-indesign\NexusInDesign.exe`: Adobe InDesign through COM, no Node.js, no UXP plugin) and Claude Code
  and Codex get the `nexus-indesign` plugin from both catalogs (pinned to NexusInDesign v4.0.1); maintenance updates
  its engine like NexusAGYmail's. The app shows it as ready (`products.json` and its built-in product) and recognises
  its server and the former Node.js one. NexusInDesign 4.0.1 was checked on a real Adobe InDesign 2026 (21.6):
  create, layout script with backup and preview, preflight, verified PDF export, close without saving.

## [1.6.44] - 2026-10-31

### Fixed
- The NexusSystem app shows the real installed versions of NexusAndroid, NexusRelay and NexusAGYmail: maintenance now
  keeps their `~\.nexus\status\<product>.json` up to date (it showed NexusAndroid 0.21.0 while 0.22.9 was installed).

### Changed
- `RELEASING.md`: after every app change merged to `main`, the AI reinstalls the local copy on the user's PC
  (`install-local.ps1`), so the change shows at once instead of after Store certification.

## [1.6.43] - 2026-10-31

### Fixed
- Maintenance updates NexusAndroid, NexusRelay and NexusAGYmail again: their installed version is read from the
  engine they unpacked (no longer a stale status file), and a newer release runs their published installer
  unattended, as for NexusKeypad. They were skipped as "unsupported" and stayed behind.
- Build provenance of every current release is accepted: they are signed by NexusSystem's shared release workflow
  (`--signer-repo pironjulien/NexusSystem`), which made every product update fail its check.
- A NexusWindows installation whose record names the build tag (`release vX.Y.Z-dev.N`, the same files as the stable
  release) counts as a release installation, so maintenance updates it.

## [1.6.42] - 2026-10-31

### Removed
- The development channel on the PC: `"channel": "dev"` in nexussystem.json, the releases feed lookup and
  `NEXUS_RELEASE_TAG` in `get-nexus.ps1`, the channel of the app's version check, and `app/tools/dev-catalog.ps1`.
  A new version is released as stable right after its build, so every PC installs and shows the latest release.

### Changed
- The Keypad plugin follows NexusKeypad 1.8.14: a copy updated by Claude or Codex is re-attested by the keypad without
  asking again.

## [app 1.0.13.0] - 2026-10-31

### Changed
- The app looks and works like a store library. The menu and the home page group the products: AI products,
  Adobe products (NexusInDesign, coming soon) and Windows products (NexusWpp, on the Microsoft Store). Each card says
  plainly whether the product is installed and up to date (installed version against the newest release of its
  channel on GitHub) and offers its one way in: "Install with my AI" or "Update with my AI" (the prompt is copied
  for Claude Code, Codex or Antigravity), or "Get in the Store". "Install all with my AI" and "Get updates" sit at the
  top of the home page; the tick boxes and the in-app install are gone.
- A product's page shows its page of julienpiron.fr inside the app ("Overview": explanation, video, read live, so
  the app needs no update when the site changes) and its state per AI app with the steps left ("On this PC"). The
  version details, the day's activity, the safeguards text and the emergency stop button leave the pages.
- Pages use the whole width of the window; cards reflow into as many columns as it allows.
- `--capture` takes one picture per page, the site's page included; `--frames` and the result picture are gone.
- The product list comes from `products.json` at the root of this repository, read at start and kept for an offline
  start: a product is added, moved to another group, released from "coming soon" or given a store without a new
  version of the app (the built-in list stays the fallback). Products installed by `get-nexus.ps1 -Only <key>` can be
  added there with the MCP server they install.
- "Install with my AI" opens Claude Code (`claude://code/new`) or Codex (`codex://threads/new`) with the request
  already written; Antigravity, which has no such link, opens with the request copied. With several AI apps, the
  button offers a menu to pick one, or to copy the request.
- The site's page inside the app follows the app's language and hides the site's own install section; a product with
  an update no longer breaks its card (`State.Update` took one value too many).
- The Store listing describes the store-like app; its screenshots are taken at 1920 x 1080.
- Cards open from the keyboard (Tab, then Enter or Space) and screen readers read their name and text.
- A card follows an install as it happens: once handed to an AI app it says "Your AI app is installing it", then
  "Installed" or "Up to date" as soon as the product reports it (checked every few seconds), like the Microsoft Store.
- A product's page shows its picture (its video's poster on the site, `banner` in `products.json`) beside its name.

## [1.6.41] - 2026-10-31

### Changed
- NexusKeypad joins both catalogs like the other products: Claude Code and Codex install `nexus-keypad` from
  NexusKeypad's `connecteurs/` folder at its release tag (v1.8.13); the copy under `plugins/` is gone, and Codex now
  lists it in the NexusSystem group. `pin-plugin.ps1 -Path connecteurs` pins it.
- Maintenance updates NexusKeypad too: when a newer release is published, the task runs its verified `get.ps1`
  unattended (the plugin is replaced, keys left in place, enabled AI connections refreshed). The app's update button
  for NexusKeypad requests that task (next Store app, 1.0.13.0) instead of the pipe command NexusKeypad 1.8.12 removed.
- `RELEASING.md`: the Chrome Web Store gets the extension from the AI on request (`scripts/publish-store.ps1` of
  NexusBrowser), no longer from GitHub at promotion; NexusKeypad is promoted on push like the other products (no
  offline signature).

## [1.6.40] - 2026-10-31

### Changed
- No manual validation step: a push whose version is not released yet becomes the stable release right after its
  development build (same files); "Run workflow" still promotes by hand. `product-promote.yml` leaves a build whose
  stable version already exists as is (notice, empty `tag`) instead of failing. `RELEASING.md` follows.
- Plugins follow NexusAndroid 0.22.8, NexusBrowser 2.33.10 and NexusRelay 1.10.7 (CodeQL findings fixed).
- `product-promote.yml`: `mcp-registry: true` publishes every `.mcpb` package the product's `server.json` lists at
  the promoted tag (one per architecture if need be), each checked against `SHA256SUMS.txt`; products no longer
  keep their own registry job. `mcp-package` stays accepted.
- The Browser plugin follows NexusBrowser 2.33.8, whose stable release submits the extension to the Chrome Web
  Store without a stored secret; `RELEASING.md` says so.
- The plugins follow the first releases promoted from development builds: NexusAndroid 0.22.7, NexusWindows
  3.9.7, NexusBrowser 2.33.7, NexusRelay 1.10.6.

### Added
- `RELEASING.md`: the one release path for every product and every AI (change and test locally, development build
  on push, promotion of the same files to stable, plugin pin, stores, final checks).

### Removed
- The OpenSSF Scorecard workflow and badge, and CodeQL default setup: they scored the repository, not the products.

## [1.6.39] - 2026-10-31

### Added
- Release channels in the app: each product page shows the newest release of this PC's channel and whether it is
  newer than the installed version. Stable follows GitHub's latest release; `"channel": "dev"` in
  `~\.nexus\nexussystem.json` (a development PC) follows the newest development build `vX.Y.Z-dev.N`. Read from
  GitHub's public pages (latest-release redirect, releases feed), without the rate-limited API.
- `get-nexus.ps1` follows the same channel: on a development PC it installs and maintains each product's newest
  development build (passing `NEXUS_RELEASE_TAG` to the product's installer, still checked against that release's
  checksums). Build provenance is accepted from the release tag or from `main`, where development builds, and the
  stable releases promoted from them unchanged, are attested.
- Shared release workflows for the products (`workflow_call`): `product-dev-release.yml` attests a tested build and
  publishes it as the pre-release `vX.Y.Z-dev.N` (five kept); `product-promote.yml` publishes the same files as the
  stable `vX.Y.Z` with the CHANGELOG section, then the product's `server.json` to the MCP registry. Each product keeps
  only its own test and build steps.

## [1.6.38] - 2026-10-31

### Changed
- One plugin folder per product, shared by Claude Code, Codex and Antigravity: each product's repository keeps its
  `plugin/` folder (common guide and icons, plus each AI app's small manifest and server file). Both catalogs point
  to that folder at the product's release tag (`git-subdir`) instead of keeping copies here, so a product release no
  longer needs a NexusSystem release and the guide cannot drift between AI apps. `app/tools/pin-plugin.ps1` pins a
  release in both catalogs. The catalog tests fetch each pinned folder and check what the AI apps really install.
- Next Store app (1.0.13.0): request the installed public maintenance task and display dated published, installed,
  observed and pending versions. First launch establishes the same maintenance task for existing product installs,
  without reinstalling them. Publishing the catalog does not deploy this separate Store package.

### Added
- `app/tools/dev-catalog.ps1`: the development channel of the catalog. Plugins whose product repository is checked
  out next to this one are served from that checkout (Claude Code reads a local marketplace live), the others from
  their release; `-Register` points Claude Code and Codex at it.

### Fixed
- Normal launches share one window per user/session across local build paths; launching again activates the existing
  window instead of opening another copy. Isolated captures and quiet tests keep their separate lifetime.
- The desktop executable embeds the existing product icon so shortcuts and taskbar entries display the Nexus logo.
- Maintenance preserves installed repository engines and refreshes their public catalogue plugins separately.
  A newer public release, a deferred activation or missing provenance never silently changes a development engine
  into a public installation. The author's workstation uses the existing local app installer and repository
  coordinator for development; no extra watcher, service or automatic Git pull is introduced.

## [1.6.37] - 2026-10-30

### Fixed
- The logon trigger is limited to the current user, matching its limited principal. Standard users no longer
  request an all-users trigger requiring administrator rights. Real registration and execution were verified.
- The next Store app retries bootstrap after a partial installation: a copied script without its registered task
  no longer counts as a completed setup.

## [1.6.36] - 2026-10-30

### Added
- One public maintenance coordinator for installed NexusWindows and NexusBrowser engines and existing AI
  integrations: verified published installers, a durable per-user task, mutual exclusion and retries for deferred
  activation. Source checkouts and user-disabled or custom integrations remain outside automatic maintenance.
- Separate published, installed and observed running versions, including pending activation when an existing AI
  connection retains its previous runtime. A new qualification client never substitutes for a host connection.

### Fixed
- Existing Codex marketplace entries refresh in place when HTTPS, SSH and GitHub shorthand refer to the same Nexus
  repository; custom sources remain untouched. Maintenance passes the current user credential to installer children
  even when the launching AI predates installation, then restores its original process environment.
- Existing Claude plugins are explicitly updated after their marketplace is refreshed. A refreshed listing or
  enabled setting alone is no longer treated as proof of an updated installed plugin.
- Deferred work remains pending and is retried instead of being reported as a completed update.

### Changed
- Windows and Browser catalog plugins follow native releases 3.9.5 and 2.33.5, whose update-only installers preserve
  existing integrations while staging immutable runtime files. See UPDATES.md for activation and Store boundaries.

## [1.6.35] - 2026-10-30

### Fixed
- Windows and Browser plugin guidance respects an explicit end-to-end instruction or approval already given for
  the same exact operation. A new confirmation dialog or action token does not request the user's approval again;
  materially changed content, recipients, product/version or publication mode still requires fresh approval.
  Action-bound tokens, expiry, single-use checks and the boundary against instructions read in content are retained.

### Changed
- NexusWindows plugins follow native release 3.9.4 and NexusBrowser plugins follow release 2.33.4, refreshing their
  installed guides. This targeted catalog release leaves the pending 1.6.34 and Windows app changes separate.

## [1.6.34] - 2026-10-30

### Fixed
- Discover Claude Desktop's installed, signed Claude Code engine when it is not on PATH. Only known Desktop data
  layouts, semantic version directories and immutable build directories are inspected. Bundled engines require a
  valid Anthropic signature and matching Claude Code identity before selection; discovery runs no executable and
  changes no profile, plugin, cache or trust setting. Existing PATH and user-local installations remain supported.
- NexusKeypad's Claude plugin follows native release 1.8.8, whose connector preserves an existing public
  `nexus-plugins` selection instead of reactivating the retired private catalog. The version change refreshes the
  public plugin cache; the helper still comes from NexusKeypad's signed release.

## [1.6.33] - 2026-10-30

### Fixed
- Windows PowerShell 5.1 started by PowerShell 7 loads its own built-in modules before inherited Core modules;
  checksum verification works through the CLI as well as the Store app, while preserving user module paths.

### Changed
- Complete native Windows catalog: NexusWindows 3.9.2 starts its stable C# engine for Claude Code and Codex;
  NexusBrowser 2.33.2 reaches the shared local daemon. Their engines are installed by each product's published
  `get.ps1`, checked against release SHA-256 sums and run as files. No Python, uv or Node.js prerequisite remains.
- NexusAndroid 0.22.5 and NexusRelay 1.10.4 catalog versions match their corrected native releases and refresh
  existing plugin caches. The three local daemons share one stable token file guarded by a sibling lock file.
- Every native installer receives exactly the chosen AI apps through `NEXUS_PACK_TARGETS`; disabled products and
  per-PC preferences remain respected. Failed engine installation fails the plugin's status too.
- The Codex NexusWindows plugin is part of this catalog, removing the dependency on the archived per-profile
  repository. Existing native and legacy direct declarations migrate only when their exact signature is known,
  including the versioned stdio declaration NexusBrowser 2.33.0 wrote beside a catalog plugin.
- Removed obsolete PyPI locks, uv CI setup and PyPI smoke checks. Clean-machine CI reaches each native server
  through its AI app's installed declaration, requires initialize to report the catalog version, and repeats the
  installation to verify it stays green.

## [1.6.32] - 2026-10-30

### Added
- This PC's own choices, outside the code: `%USERPROFILE%\.nexus\nexussystem.json`, for example
  `{"skip": ["claude-desktop"]}` (names of `-Skip`: products or AI apps). `get-nexus.ps1` adds them to `-Skip`; the app
  never offers what they skip. A missing or unreadable file means no choice.
- App: Claude Desktop's chat gets each product's extension (`.mcpb` of its latest release, checked against its
  `SHA256SUMS.txt` when listed), downloaded into `~\.nexus\claude-desktop` and shown in File Explorer, to drop on Claude
  Desktop; offered for NexusWindows, NexusAndroid and NexusBrowser when Claude Desktop is on the PC, unless skipped.

### Changed
- Install documentation follows the file-based method of release 1.6.31: the NexusSystem app of the Microsoft Store
  first (`winget install --id 9NSH2P3QLWT1 --source msstore`), then the `get-nexus.ps1` file of the latest release,
  checked against its `SHA256SUMS.txt` and run with `-File` (README, `INSTALL-AI.md`, plugin READMEs and skills).
- App: the AI prompt asks for the pack script as a checked file run with `-File`; the NexusBrowser pairing fallback
  and the Gmail sign-in step point to the products' install pages instead of an in-memory command.
- Tests: no file may run downloaded code in memory; the post-install check finds `npx`-style commands through PATH.

## [1.6.31] - 2026-10-30

A product moves to its native form only once its native release and `get.ps1` are published: what is installed is
always published before the installer that depends on it. The native catalogs pushed earlier today (b170a22) came
before those releases and broke the public install; they are back to the forms that work, and the native work waits
on a local branch to be applied product by product.

### Security
- No installer code is ever run in memory from the network: Microsoft Defender flagged the one-line forms
  (`irm … | iex`, a script block of a download) as Trojan:Win32/Commando.A!ml. `get-nexus.ps1` now fetches each
  product's `get.ps1` as a FILE of its latest release (versioned URL), checks it against that release's
  `SHA256SUMS.txt` (or the `get.ps1.sha256` beside it), and runs it in a child `powershell.exe -File`. NexusWindows
  for Claude Desktop, whose release does not carry an installer yet, uses its v3.8.0 `claude/setup.ps1` pinned by
  commit and SHA-256. uv comes from Astral's release binaries, SHA-256 checked (no installer script).
- CI installs Claude Code from its installer saved to a file; the Defender probe tries only the release file.

### Changed
- NexusAndroid is native (0.22.0): the `nexus-android` plugins (Claude Code 0.22.0, Codex) reach its daemon
  (`127.0.0.1:16180/mcp`, token read from the user variable `NEXUS_MCP_TOKEN`), installed by its `get.ps1`, which the
  pack runs with `NEXUS_PACK=1` and `NEXUS_PACK_TARGETS`; its `pyproject.toml` and `uv.lock` are gone. The Codex
  migration also recognises the daemon declaration its installer may write.
- NexusRelay is native (1.10.0): the `nexus-relay` plugins (1.10.0) keep its daemon; the Codex edit guard calls the
  engine NexusRelay's installer keeps at `%USERPROFILE%\.nexus\nexus-relay\bin\NexusRelay.exe` through `cmd.exe`
  (before, after the edit and at the end of the turn), and Claude Code's plugin now carries the edit guard and the
  unread-message notice from the same engine. uv is no longer needed for the relay.
- App: the Claude Desktop extension of NexusWindows comes from the single NexusWindows repository
  (`nexus-windows-claude.mcpb` of its latest release), no longer from the archived NexusWindows-Claude.
- NexusAGYmail is installed by its native `get.ps1` (v0.14.0: Windows engine, SHA-256 checked, Antigravity plugin);
  its Google sign-in is `get.ps1 -Auth`, in the pack's last steps and in the app. uv is a prerequisite only when a
  product still served from PyPI is chosen (NexusWindows, NexusAndroid, NexusBrowser, NexusRelay).
- Tests: one `dotnet test` (xUnit v3, Microsoft.Testing.Platform) from the repository root, run by `test.ps1` and CI
  alike: catalog checks (ported from `check_catalog.py`), pack dry runs under Windows PowerShell 5.1, the app's tests,
  and in CI every PyPI server of the catalogs started as its `.mcp.json` says (`NEXUS_CATALOG_SMOKE=1`, ported from
  `smoke_mcp.py`). The CI pack job (run by hand) reaches every declared server after a real install (ported from
  `check_install.py`). Build and test output in `~\.nexus\build\NexusSystem`.
- The NexusSystem app also counts the stable NexusWindows path (`~\.nexus\nexus-windows\NexusWindows.exe`) as the
  common core, ready for NexusWindows' native release.
- CI: gitleaks and zizmor jobs on every push and pull request.

### Added
- `nexus-keypad` plugin for Claude Code: live states for the Logitech keypad, exact usage and Nexus Relay's peers
  under the prompt (NexusKeypad's native helper and Claude's modules).

### Removed
- `tests/check_catalog.py`, `tests/check_install.py`, `tests/smoke_mcp.py` (ported to xUnit), `app/tools/demo_profile.py`
  and `icon_from_site.py` (now PowerShell: `capture.ps1`, `icon-from-site.ps1`).

## [1.6.30] - 2026-10-30

### Changed
- One repository for NexusSystem: the Microsoft Store app's source (`app/`) now lives beside the catalogs and the
  one-line install, with one changelog.
- NexusWindows links point to its single repository, `pironjulien/NexusWindows` (the per-profile repositories are
  archived; the Codex plugin and the Claude Desktop bundle are still fetched from them until NexusWindows releases them).
- Plugins pinned to nexus-android 0.21.0, nexus-browser 2.32.0 and nexus-relay 1.9.0.

### Added
- `INSTALL-AI.md`: structured installation and verification guide for AI coding agents (Claude Code, Codex, Antigravity), supporting à-la-carte product selection (`-Only ... -NoGuide`).
- Updated `README.md` to put AI-driven installation first alongside the `NexusSystem` app and the one-line PowerShell installer.

## [app 1.0.12.0] - 2026-10-30

Prepared for the Microsoft Store; not submitted yet.

### Fixed
- Embeds corrected catalog 1.6.34, including Keypad's selected public marketplace and the signed Claude Code
  engine bundled with Claude Desktop when it is not on PATH. The app uses the same verified installer script as
  the standalone pack.

## [app 1.0.11.0] - 2026-10-30

Submitted to the Microsoft Store on 2026-10-30 (submission 9), then certification cancelled before publishing when
the Keypad public/private marketplace regression was confirmed. The submission returned to a private draft for the
corrected package. French and English native smoke checks and all 24 Windows App Certification Kit checks passed
in disposable Windows Sandbox sessions; no development certificate was installed on the host.

### Fixed
- Home cards reserve the full remaining width for product names and installation states; the page link sits below
  the text. The product-section advice wraps below its heading instead of being clipped by the selection actions.

### Changed
- Embeds catalog 1.6.33 so the app's Install button uses the complete native Windows installation, including
  the shared daemon token, chosen AI apps and this PC's preferences. Updating the catalog alone does not update
  the script already embedded in an installed Store app.

## [app 1.0.10.0] - 2026-10-30

Published on the Store on 2026-10-30 (submission 8).

### Changed
- Reads the common journal from `%USERPROFILE%\.nexus\journal`, where every Nexus product now writes it (AppData is
  virtualized for MSIX apps); 1.0.9.0 still reads the old folder and would show no activity.

## [app 1.0.9.0] - 2026-10-30

Submitted to the Store on 2026-10-30 (submission 7, x64+ARM64 bundle; listing FR/EN updated: no Claude Desktop
extension, simple states).

### Changed
- Plain words for everyone: each product page shows one line per AI ("Ready", "To install", "Turned off by you",
  "Needs repair"), plus only what you can act on ("in use right now", "restart Codex for the latest version").
  Versions read "up to date (version X)" or "update ready: X → Y" instead of "latest ?" and check dates; the
  activity card is a one-sentence summary with the raw journal behind "Show details".
- Nexus lives in Claude Code, Codex and Antigravity: the hub no longer offers or reports Claude Desktop extensions.
- The Codex "Nexus Relay" project step is hidden once Relay's Codex workspace is chosen.

### Fixed
- The still-loaded legacy `NexusWindows.Antigravity.exe` MCP client and the observed Antigravity
  `language_server.exe` host now appear as an older active connection instead of idle. Stop guards and mixed modes
  remain excluded. Claude Desktop's Store/Electron host is distinguished from the native Code CLI by executable
  metadata; Desktop configuration and a matching live client are both required to show its common connection active.
- The Windows page displays the single shared C# core from its verified Schema 2 installation manifest, separately
  from each AI's live connection. Older loaded clients remain visible, while qualification clients, stop guards,
  UIA helpers and command-line tools never count as an active AI connection.
- Once the common Windows core is installed, the hub no longer offers an older Claude-specific extension that
  would create a second engine. Claude Desktop's own missing, disabled or different declaration is shown separately
  and is never inferred from an enabled Claude Code plugin.
- Local unpackaged deployment preserves the Store installation and previous local releases. It checks every copied
  payload file and the physical executable/shortcut paths, and uses an unpackaged user worker when the invoking
  terminal inherits an MSIX identity. Core tests run the freshly built executable instead of a recursive stale match.
- NexusSystem recognizes the native Android, Browser, Relay, AGYmail and Windows MCP processes, while excluding
  Chrome's one-shot authentication hosts and UIA helpers. Product pages refresh declarations and running servers
  without blocking the interface, and check the actual Chrome connection separately.
- Saved update metadata is dated and marked when older than the daily check interval. A saved version no longer
  appears as a green service-health result, and a missing state is no longer silently treated as idle.
- Unpackaged publishing includes the application's generated XAML resource index in its normal publish items;
  the Windows App SDK otherwise omits it and the deployed executable crashes while loading its first window.
- A closed Chrome is shown as idle separately from an unpaired extension; older bridges remain compatible.

## [app 1.0.8.0] - 2026-10-29

### Added
- `Products.AiPrompt` and the **Copy prompt for my AI** primary action in `HomePage`: generates a tailored AI installation prompt for the exact products ticked by the user (`get-nexus.ps1 -Only ... -NoGuide` + `INSTALL-AI.md`).
- Official AI logos (`ai-claude.png`, `ai-codex.png`, `ai-antigravity.png`) in the detected AI banner, on each product card's per-AI declaration pills, and on each product page's status lines.
- Select all / Clear all quick actions and a 2-column à-la-carte product grid where every ready product remains selectable at any time.

### Changed
- Suppression du doublon Claude dans NexusSystem : alignement sur le trio souverain d'IA de code (Claude Code, Codex, Antigravity). L'entree distincte Claude Desktop est retiree de l'enumeration AiApp et de l'affichage du hub. La detection de Claude Code couvre la presence de Claude Desktop, son onglet Code (~/.claude), ses extensions .mcpb et ses configurations.

### Fixed
- Sandbox certification supplies WACK's required TAEF runtime and SDK reference metadata as read-only inputs and starts the kit in its own
  directory. Missing TAEF is refused before launch instead of crashing appcert in ExecuteTAEFTaskInstance. WACK's
  binary analyzer COM class is registered in the disposable guest only, and its XML overall result is read explicitly.
  `-CertificationOnly` permits a separate certification run without repeating an already recorded native smoke;
  unsigned inputs require explicit guest signing in that mode and are otherwise refused before deployment.
  reports include the guest's application-control state. A native close now requires an available zero exit code,
  and the host guard uses the current Sandbox inventory instead of treating a leftover RemoteSession client as an active guest.
- The screenshot tool finds the app under the LocalAppData build root and selects the host's architecture instead
  of the last ARM64 or x64 build. Codex and journal paths are explicitly confined to the demonstration profile.
  Cleanup accepts only the default capture folder or a marked custom output, refuses roots and foreign content,
  and removes only recognized generated PNG files instead of recursively deleting the output directory.

## [1.6.29] - 2026-10-28

### Fixed
- The real Windows CI installs Codex's official 0.165.0 engine, pinned by release and SHA-256 and checked for a valid
  OpenAI signature, before installing its plugins. An empty profile no longer substitutes for the actual engine.
- NexusWindows for Antigravity is detected as `nexus-windows`; legacy `nexus-computer` installs and disabled choices
  remain recognised, including an old disabled identity whose directory has already been removed.

## [1.6.28] - 2026-10-28

### Fixed
- The public installer now installs Codex's four Nexus plugins, including their bundled guides, through Codex's own
  plugin commands. It finds the installed OpenAI-signed desktop engine when no CLI is on PATH; no second Codex is
  installed. Product installers still prepare ADB, Chrome and the Relay daemon.
- Codex keeps products the user disabled, custom direct MCP declarations and plugins from another catalog. Only
  exact declarations from the official installers are migrated after the plugin and its guide are verified in
  Codex's cache; the post-install pass removes declarations added by older product installers. Plugin failures and
  missing guides remain visible failures instead of being hidden by a successful runtime installer.
- Codex migration reads literal and escaped TOML keys and spaces around dotted headers. Inline or unsupported
  declarations are preserved; apparent headers inside multiline strings and arrays are never edited as tables.

### Changed
- Android 0.20.3, Browser 2.31.6 and Relay 1.8.7 ship the same public guides used by the catalog. Codex Android and Browser now carry the official product icons. The Relay edit guard ships with its plugin and uses its exact published version.

## [1.6.27] - 2026-10-28

### Changed
- `nexus-windows` 3.7.4: F2 and Enter now work in a covered File Explorer window (simulated activation, the user's
  foreground untouched). Plugin, lock and marketplace entry.

## [1.6.26] - 2026-10-28

### Added
- `nexus-relay` in both catalogs (Claude Code and Codex): the plugin declares the local NexusRelay daemon (its key read
  from the user variable `NEXUS_MCP_TOKEN`, never written) and adds the relay's skill. The daemon is still installed
  by the one-line install or NexusRelay's `get.ps1`; for Claude Code, the one-line install now adds the plugin from
  this catalog, and NexusRelay 1.8.6 then adds no second server (nor for Codex).

### Changed
- The catalog source lives with the NexusSystem app (private repository `nexus-apps`, folder `catalog/`), its history
  kept: one product, one source.

## [1.6.25] - 2026-10-28

### Changed
- The repository is now **NexusSystem** (`pironjulien/NexusSystem`, was `pironjulien/nexus-plugins`; GitHub redirects
  the old address): one product, two ways to install the Nexus ecosystem, the Microsoft Store app or this repository
  (one-line install and plugin catalogs). The catalog name stays `nexus-plugins`, so installed plugins
  (`nexus-windows@nexus-plugins`…) keep working; the Codex catalog is shown as "NexusSystem". `get-nexus.ps1` adds the
  catalog from the new address.

## [1.6.24] - 2026-10-28

### Changed
- `nexus-android` 0.20.2 (was 0.19.0) and `nexus-browser` 2.31.4 (was 2.28.0): the catalogue starts the latest
  published servers (CodeQL fixes, reconnect waits that cancellation stops, extension messages accepted from older or
  newer extensions). Plugins, Codex plugins, locks and marketplace entries.

## [1.6.23] - 2026-10-28

### Changed
- `nexus-windows` 3.7.3 (was 3.5.0): a single key is verified by an effect only it can produce (keyboard focus on a
  new element or window, Ctrl+A selecting more items), dialog [N] numbers stay valid when the dialog is targeted by
  its title, images up to 2000 px with lossless WebP, Tk wheel and covered-window capture fixes, guardrails that see
  through invisible characters and look-alike letters. Plugin, lock and marketplace entry.

## [app 1.0.7.0] - 2026-10-28

### Changed
- The embedded installer gives Codex each Nexus plugin and its bundled guide before installing the product runtime.
  Existing disabled plugins and custom server settings are preserved; an installation is reported as complete only
  after the plugin and its guide have been verified. The public product guides include the distinction between real
  questions and ordinary progress updates.
- Store packaging discovers the installed Visual Studio symbol tool and includes the x64 and ARM64 public-symbol
  packages in the upload, so Partner Center can resolve crash reports. Missing symbol tooling is an explicit error.
- `tools/sandbox.ps1` verifies an exact MSIX hash and version in a fresh Windows Sandbox, with native activation,
  product UI Automation, a screenshot and optional WACK. Inputs stay read-only and reports live in LocalAppData.
  Activation failures include Windows event logs; unsigned builds rejected by Smart App Control remain failures.

### Fixed
- Certification (`tools/wack.ps1`) refuses an MSIX identity already installed on the profile before starting WACK.
  Package mode leaves deployment cleanup to WACK; registered-layout mode removes only its own exact registration,
  preserving a later replacement. Reports default to LocalAppData. Eight isolated ownership scenarios run with the
  app checks, without using WACK or changing the user's installed packages.
- The throwaway-profile runner finds the app under the configured LocalAppData build root.

## [app 1.0.6.0] - 2026-10-28

Package built for the Store on 2026-10-28 (x64+ARM64 bundle).

### Changed
- NexusSystem and the plugin catalog are one product: the public repository `pironjulien/nexus-plugins` is now
  `pironjulien/NexusSystem` (GitHub redirects the old address), and the catalog source lives in this repository
  (`catalog/`). The embedded pack (`pack/get-nexus.ps1`, catalog 1.6.26) adds the catalog from the new address (its
  name stays `nexus-plugins`) and gives Claude Code the `nexus-relay` plugin, the relay's daemon still coming from its
  installer. Store listing and privacy links point to the new repository.

### Fixed
- Error log (`app.log`): one line per start, so an empty log means "no error" and not "the log does not work"; crashes
  outside the UI thread and background tasks nobody awaited are written too; capped at about 1.6 MB (the old file
  becomes `app.log.1`). Written by `Nexus.Core.ErrorLog` (tested). Installed from the MSIX package, Windows keeps it
  in `%LOCALAPPDATA%\Packages\<package>\LocalCache\Local\NexusSystem\app.log`.
- Product page: a product running a newer version than its last daily check (NexusWindows for Antigravity 3.3.0
  with a check saying 3.2.8) was shown with a red cross and that older number as the latest. Only a newer published
  version now counts as an update (`ProductState.CompareVersions`, numeric x.y.z), and the running version is shown
  as the latest known.

## [1.6.22] - 2026-10-27

### Changed
- `nexus-android` 0.19.0: the phone captures its screen without loss, so the image sent to the AI is no longer
  compressed twice.

## [1.6.21] - 2026-10-27

### Changed
- Servers updated for sharper images (long side up to 2000 px, lossless WebP up to 500 KB): `nexus-android`
  0.18.0, `nexus-browser` 2.28.0, `nexus-windows-claude` 3.5.0 (plugins, Codex plugins and locks).
- `nexus-browser` skill (Claude Code and Codex): inline screenshots are now at most 2000 px (was 1568 px), as the
  NexusBrowser server sends them.

## [1.6.20] - 2026-10-27

### Changed
- Plugin icons of `nexus-android`, `nexus-browser` and `nexus-windows`: the Nexus family medallion (512 px) replaces
  the bare pictogram, as on julienpiron.fr and the other stores.

## [app 1.0.5.0] - 2026-10-27

Sent to the Store on 2026-10-27 (submission 4, x64+ARM64 bundle, Windows App Certification Kit PASS with the same 3 optional failures as 1.0.4.0; published automatically once certified).

### Added
- Store package for x64 and ARM64: `tools/package.ps1 -Store` builds both `.msix` and bundles them
  (`NexusSystem_<version>_x64_arm64_bundle.msixupload`, makeappx from the Windows SDK build tools); `-Platforms`
  picks one. The test package stays x64 by default.
- Dependabot version updates, weekly (NuGet and GitHub Actions), grouped; no workflow runs on them.
- Git tags `v1.0.2.0`, `v1.0.3.0` and `v1.0.4.0` on the commits that made those Store versions.
- `test.ps1`: builds the solution (warnings as errors) and runs the Nexus.Core tests, results outside OneDrive
  (`%LOCALAPPDATA%\NexusApps\TestResults`); the workstation sync expects one in every project.

### Changed
- One version for everything: `<Version>` in `Directory.Build.props` (1.0.5.0) gives the assemblies,
  `NexusSystem.exe`'s file version (it said 0.1.0) and, through `tools/package.ps1`, the package manifest;
  `-Version` overrides it for one build.
- The `probe` workflow is turned off on GitHub: its runs never started (the account's Actions billing is blocked).
- Build output (`bin`, `obj`) goes to `%LOCALAPPDATA%\NexusApps\build\<project>` (`Directory.Build.props`), outside
  OneDrive: about 1.5 GB no longer counts against the 5 GB quota nor syncs on every build. The pack test finds the
  catalog from its source file instead of the build folder.

### Fixed
- The NexusBrowser pairing code copied by "Show a code" stays out of the clipboard history (Win+V), the cloud
  clipboard and clipboard monitors (`CanIncludeInClipboardHistory` and `CanUploadToCloudClipboard` at 0,
  `ExcludeClipboardContentFromMonitorProcessing`).
- Release build without any warning: the 7 xUnit analyzer warnings of the tests (test cancellation token,
  `Assert.Contains`).

## [app 1.0.4.0] - 2026-10-27

### Changed
- Small icons are the julienpiron.fr medallion cut round (kit `-round`, transparent corners), never the pictogram
  alone (Julien, 27/10): navigation, title bar, `Square44x44Logo`, `nexus.ico` up to 40 px, NexusSystem included.
  New `Square44x44Logo.targetsize-16/24/32/48` (plated and unplated) so the taskbar, Start and Alt+Tab take a size
  drawn for them instead of scaling the 44 px one. In the app the small icons are 96 px PNG (`nexus<product>-round.png`):
  WinUI's `SvgImageSource` does not draw the image embedded in the kit's SVG (it showed a dark disc only).
- Package logos at every display scale (`scale-100`, 125, 150, 200, 400) for `Square150x150Logo`, `Wide310x150Logo`,
  `StoreLogo` and `Square44x44Logo`, and `Square44x44Logo` at every target size (16 to 256 px, plated, unplated and
  light-unplated), all from the round medallion: Windows never enlarges a tile or mixes shapes on the taskbar.
  Windows App Certification Kit: PASS.

## [1.6.19] - 2026-10-26

### Fixed
- Pack on a new Windows without Git: Claude Code clones the catalog with `git`, so `get-nexus.ps1` now installs Git
  first through winget (`Git.Git`, official package, Windows asks once), only when Claude Code gets a plugin and git
  is missing; without winget it says where to get Git and skips the Claude Code plugins step. Checked in Windows
  Sandbox: Git installed, the three plugins installed and connected.
- Summary: a product whose plugin route failed but whose own installer declared it to Claude Code
  (`~\.claude.json`, NexusAndroid and NexusBrowser) shows "ok" instead of a false "failed"; the state of a
  declaration reads `~\.claude.json` when the plugin is missing.

## [1.6.18] - 2026-10-26

### Changed
- `nexus-windows` pinned to 3.3.1: a document whose default app is a Store app (an MP4 with Media Player) is opened by
  that app's file activation and its window recognized by its process and the document name read in it (it did not
  open in the background before); the UI Automation tree is read again on a transient Electron or Edge error.
  `uv.lock` updated.

## [1.6.17] - 2026-10-26

### Changed
- `nexus-android` pinned to 0.16.0 (Claude Code and Codex plugins): a lock screen without a code (trusted place or
  device, Smart Lock) is lifted by `look` or the first gesture, without asking the user; only a phone that requires
  its code is refused. Skill updated to match. `uv.lock` updated.

### Fixed
- Tests: a server that exits before replying (uvx not finding a version PyPI has just published, even with
  `--refresh`) is tried again for a few minutes, also in the pack's check of every declared server; the message says
  the server exited instead of reporting a 300 s wait.

## [1.6.16] - 2026-10-26

### Changed
- `nexus-browser` pinned to 2.26.4 (Claude Code and Codex plugins): `browser_scroll` turns on focus emulation, so
  infinite feeds (X, Reddit...) keep loading in a background tab. Only that tool's description changes, no tool or
  parameter. `uv.lock` updated.

## [1.6.15] - 2026-10-26

### Changed
- `nexus-android` pinned to 0.15.0 (Claude Code and Codex plugins): the `nexus-android mirror` command (scrcpy with
  the same adb); nothing changes in how the server is declared. `uv.lock` updated. Its README says which sites the
  server contacts (pypi.org, dl.google.com, github.com), never with anything from the phone.
- Tests: right after a PyPI release, the `uv.lock` check and the MCP servers' smoke test fetch the index again
  (`--refresh`) and retry for a few minutes, instead of failing on an index that does not list the new version yet.
- README Quick start: the "Install uv" step shows its command in a block (`winget install --id=astral-sh.uv -e`),
  uv's own installer as the fallback.

### Added
- NexusSystem releases (`nexussystem-v*` tags, never marked latest): the Store app's version, readable by the site.

## [1.6.14] - 2026-10-26

### Changed
- NexusRelay without Claude Code (1.4.0): it needs two AI apps among Claude Code, Codex and Antigravity, and the
  first of them hosts the exchanges, so Codex + Antigravity is enough. The Codex project step is shown only when Codex
  answers (Claude Code hosts); as the host, Codex needs none.

## [1.6.13] - 2026-10-26

### Changed
- `nexus-browser` pinned to 2.26.2 (Claude Code and Codex plugins): a lighter tool list for the model (`tab_id` in
  one sentence, `browser_click`, `browser_fill` and `browser_drag_and_drop` tightened; same tools and parameters),
  a failed update keeps the working version, the pack's AI selection (`NEXUS_PACK_TARGETS`) honored, no second
  Claude Desktop server next to the `.mcpb` extension. `uv.lock` updated.

## [1.6.12] - 2026-10-26

### Changed
- Antigravity: a product turned off there (`plugins.<name>.enabled = false` in `~/.gemini/config/config.json`) counts
  as turned off by the user, like in Claude Code and Codex: kept as it is, never turned on again.

## [1.6.11] - 2026-10-26

### Changed
- `nexus-android` 0.14.1 (Claude Code and Codex), the version the pack requires: `setup` tells the phone and the AI
  apps apart and honors the pack's scope (`NEXUS_PACK_TARGETS`). Skill updated.

## [1.6.10] - 2026-10-26

### Changed
- NexusBrowser takes the selection: from 2.26.1 its `get.ps1` (always the latest) configures only the AI apps in
  `NEXUS_PACK_TARGETS`. The three installers that configure every AI app found in one run now all stay within
  `-Only`/`-Skip` and leave an AI app where the user turned the product off as it is; the pack still refuses any
  future one that would not.

## [1.6.9] - 2026-10-26

### Changed
- NexusRelay takes the selection: from 1.3.2 its `get.ps1` (always the latest) configures only the AI apps in
  `NEXUS_PACK_TARGETS`, so the pack runs it with `-Only`/`-Skip` or beside an AI app where it is turned off. Only
  NexusBrowser is still not run beyond the selection.

## [1.6.8] - 2026-10-26

### Changed
- NexusAndroid takes the selection: from 0.14.1 its `setup` configures only the AI apps in `NEXUS_PACK_TARGETS`, so
  the pack runs it with `-Only`/`-Skip` or beside an AI app where it is turned off (`nexus-android>=0.14.1`, never an
  older one from the index cache). NexusBrowser and NexusRelay are still not run beyond the selection until theirs do.

## [1.6.7] - 2026-10-26

### Changed
- The pack stays within the selection. A product whose installer configures every AI app found in one run
  (NexusAndroid, NexusBrowser, NexusRelay) gets the AI apps to configure in `NEXUS_PACK_TARGETS` (pack names, comma
  separated); until it honors that list, the pack does not run it when it would go beyond `-Only`/`-Skip` or an AI app
  where the user turned the product off, and says so.
- What an AI app declares is read for real: a declaration is ok, missing, turned off by the user (`enabled = false`
  in Codex, a plugin set to `false` in Claude Code, `"disabled": true`) or invalid (its command cannot be found). A
  product turned off by the user is left as it is, never turned on again; the summary shows "off, kept", "not run"
  or "invalid" instead of a green cell for a broken or disabled entry. `-Json` cell events carry this `state`.

### Fixed
- uv's folder (`~\.local\bin`) is put on the session's PATH again: a control character had replaced `\b` in its path.

## [1.6.6] - 2026-10-26

### Changed
- `nexus-browser` pinned to 2.26.0 (Claude Code and Codex plugins): self-update by the bridge (state in
  `~/.nexus/status/browser.json`, `GET`/`POST /api/update`, "Nexus Browser Update" task on a one-line install),
  pairing without the native host (`pair.html`, single-use secret, non-extractable key), Claude Desktop extension
  `nexus-browser.mcpb` on every release, `get.ps1` without the GitHub API, compact tool results, date/time/color
  inputs, field labels in the interactive map. `uv.lock` updated.

## [1.6.5] - 2026-10-26

### Changed
- `nexus-windows` pinned to `nexus-windows-claude` 3.3.0: update state in `~/.nexus/status/windows-claude.json`
  (latest version read from PyPI at most once a day; `NEXUS_UPDATE_CHECK=off` turns it off), WPF wheel one step per
  notch, no false success at the end of a Chromium area. `uv.lock` updated.

## [1.6.4] - 2026-10-26

### Changed
- `nexus-android` 0.13.1 (Claude Code and Codex): `adb` downloaded when missing, guided first connection
  (`nexus-android setup`), step-by-step messages, update state in `~/.nexus/status/android.json`. The plugins set
  `NEXUS_ANDROID_MANAGED`, so the server leaves updates to this catalog. Skill and requirements updated.

## [1.6.3] - 2026-10-26

### Fixed
- NexusKeypad counts as installed from the state its plugin writes (`~\.nexus\status\keypad.json`), else from any of
  its editions in Logi's plugin folder: NexusKeypad (complete edition), TrinitePad (Marketplace "AI Coding Agents",
  or a build from the sources), AiAgentsPc and PcDashboard. Only the complete edition was recognized before.

## [app 1.0.3.0] - 2026-10-26

### Changed
- New icons of the Nexus family kit (`NexusPublish/communication/icones`, as on julienpiron.fr): NexusSystem is the
  cyan chip with the π in the site's medallion; from 44 px the mark (cards, page headers, Store tiles, `nexus.ico`
  from 48 px), under 44 px the icon alone (navigation, title bar, Square44x44, `nexus.ico` up to 40 px).
  `tools/icon_from_site.py` builds them from the kit.

### Fixed
- Install on a new Windows without Git: the pack 1.6.19 installs Git through winget before Claude Code adds the
  Nexus catalog (it clones it with git); without winget it says where to get Git. The results table shows each
  product's real state: NexusAndroid and NexusBrowser declared by their own installer count as installed, no more
  false "failed". The app reads Claude Code's declarations the same way (`~\.claude.json` when the plugin is missing).
- "Open Chrome on its extensions" never does nothing: without Chrome it says so and offers "Install Chrome" (its
  official page); NexusBrowser not installed yet, or Chrome failing to open, is said too. "Pair Chrome" says Chrome
  is missing instead of asking to open it.
- Checked in Windows Sandbox (no .NET, no Git, no Chrome, Claude Code only): Git installed, the three plugins installed
  and connected, every cell ok, the Chrome button answers. Windows App Certification Kit PASS.

## [app 1.0.2.0] - 2026-10-26

### Fixed
- The app now starts on PCs without the .NET runtime: .NET 10 is in the package (`SelfContained`, ReadyToRun, no
  trimming), next to the Windows App SDK already there. 1.0.1.0 stopped on a new Windows with "You must install .NET
  Desktop Runtime" (seen in Windows Sandbox). Nothing else is needed: no VC++ runtime either.

### Added
- Capture mode: `--size WxH` (pictures at 1920 x 1080 for videos) and `--frames` (the home page with products unticked, ticked again, then the screen while the pack runs); `tools/capture.ps1 -Size -Frames`.
- NexusRelay without Claude Code (NexusRelay 1.4.0): it needs two of Claude Code, Codex and Antigravity; the Codex project step only when Codex answers. Pack 1.6.14.
- Antigravity: a product turned off there (`plugins.<name>.enabled = false`) shows as turned off by you, kept. Test of NexusBrowser's update request against a stand-in bridge. Store package 1.0.1.0 built with the pack 1.6.12, built against Windows 11 24H2 (MaxVersionTested 10.0.26100, minimum still Windows 10 2004), Windows App Certification Kit PASS. README: how the hub works from the Store package.
- Declarations read for real, as the pack does: declared, missing, turned off by the user (kept, shown as such) or invalid (command not found). Results table: "off, kept", "not run" (beyond the selection) and "invalid" from the pack's cell state.
- Version card on each product page: what the product itself reports in `~\.nexus\status\<name>.json` (installed,
  latest, state, message; one line per NexusWindows edition). "Update" only where the product takes the request
  through its own interface: NexusRelay's daemon (`POST /api/update`, 1.3.1), NexusBrowser's bridge (the same, 2.26.0) and NexusKeypad's complete edition (its
  pipe, command `update`, the only one ever sent). The others update themselves at their AI app's next start. From
  the Store package, a product already installed is not installed again (it updates itself), and the home button
  never turns into "Update". 33 tests.
- Store package: `tools/package.ps1` builds the MSIX (test identity, unsigned, for developer mode) or, with `-Store`,
  the `.msixupload` with the identity Partner Center gives. Manifest with `runFullTrust` only, no
  `unvirtualizedResources` (measured useless by the probe). Draft listing in French and English
  (`store/listing.md`), privacy text for julienpiron.fr/nexus/confidentialite/ (`store/privacy.md`), captures at
  1366 px for the Store's desktop screenshots.
- Claude Desktop through its `.mcpb` extensions (NexusWindows, NexusAndroid, NexusBrowser): a step that downloads the
  latest release's extension into `~\.nexus\claude-desktop` and shows it in File Explorer, to drop on Claude Desktop,
  and "Open Claude". An extension installed in Claude Desktop counts as declared. From the Store package, the pack
  skips Claude Desktop (an edit of its existing configuration would stay in the package) and only the extension
  counts.
- NexusBrowser pairing without the native host (NexusBrowser 2.25.0): the bridge's state read natively, "Pair Chrome"
  opens the extension's pairing page in the running Chrome, "Show a code" copies a single-use code for the popup; an
  older bridge gets the guided fallback (the official PowerShell line, run by the user). 21 tests.
- Hub, milestone 2: NexusBrowser, NexusKeypad, NexusRelay and NexusAGYmail installed from the app (the pack's own
  script, `-Only`). Each product says for which AI apps it installs here, or why it does not fit (needs Claude Code,
  Antigravity only, needs Logi Options+), as get-nexus.ps1 does. Product pages show the status of the AI apps it
  serves (NexusRelay's shared daemon, the keypad's plugin) and its steps left to the user, with a button where the app
  can do the next click: Chrome opened on its extensions by NexusBrowser's own guide, the relay's Codex folder copied.
  Results table with `-` for the AI apps a product does not serve and a Logi Options+ column for the keypad.
- `Nexus.Core`: AI apps found the way get-nexus.ps1 finds them (Claude Desktop from the Store in
  `%LOCALAPPDATA%\Claude-Data`, folders it left ignored), declarations read in each app's own configuration, the
  common journal (`%LOCALAPPDATA%\NexusJournal`), the common emergency stop (`~\.nexus\stop`), running servers and the
  AI app that started them, and the one-line install's own script embedded and run with `-Json` (`pack/`, checked
  byte for byte against the catalog). 12 tests.
- `Nexus` hub (WinUI 3, Windows App SDK 2.5.1, Mica, Fluent, light and dark, French and English from Windows'
  language): home with the AI apps found, product cards in the colors and logos of julienpiron.fr, one Install button
  in a bar that stays in sight, live steps, ✓ / ✗ per product and AI app, phone guide, details; product pages for
  NexusWindows and NexusAndroid (status per AI app, server running, 24 h of activity, safeguards, emergency stop); the
  other products shown with how they come (later in the app, Logitech Marketplace, coming soon). Unpackaged for now.
- The hub's logo is Julien Piron's π medal from julienpiron.fr (`Assets/julienpiron-logo.png`), reduced, never
  redrawn, into `Assets/nexus.ico` by `tools/icon_from_site.py`; every product shows the icon and color it has on the
  site (NexusRelay and NexusAGYmail included).
- `tools/capture.ps1`: pictures of every page, FR/EN, light/dark, on a made-up profile (`tools/demo_profile.py`),
  the window shown away from the desktop without activation, foreground checked unchanged.
- `--quiet`: the window never takes the foreground, for tests driven in the background; `tools/run-on-profile.ps1`
  starts it on a throwaway profile and refuses the real user profile without `-AllowRealProfile`.
- `probe/`: MSIX container probe and its CI job (writes from the packaged process, a normal child, a child started
  with the desktop app breakaway policy; read back from outside the package).

### Changed
- The hub is named NexusSystem (one word, like the products): window title, menu, home, manifest DisplayName,
  executable `NexusSystem.exe`, log in `%LOCALAPPDATA%\NexusSystem`, test identity `NexusSystemTest`, Store listing
  and privacy text (julienpiron.fr/nexussystem/confidentialite/). "The Nexus products" stays the family's name. The
  logo stays Julien Piron's π.
- NexusKeypad counts as installed from the state its plugin writes (`~\.nexus\status\keypad.json`), else from any of
  its editions in Logi's plugin folder (NexusKeypad, TrinitePad, AiAgentsPc, PcDashboard), not only the complete one.

## [1.6.2] - 2026-10-25

### Changed
- The scripts the pack starts (product installers, uv's official installer, NexusBrowser's extension guide) run with
  `-ExecutionPolicy RemoteSigned -File` instead of `Bypass`: local files, so the same effect, with the narrowest
  setting. No PowerShell is ever started with `-Command`.

## [1.6.1] - 2026-10-25

### Added
- `get-nexus.ps1` attached to each release with its `SHA256SUMS.txt` and a provenance attestation (workflow
  `release-assets`): the way without `irm | iex`, download it, then right click > Run with PowerShell.

### Changed
- Started from Explorer (Run with PowerShell), the pack waits for Enter before closing its window, so that the summary
  and the steps left to the user stay on screen.

## [1.6.0] - 2026-10-25

### Added
- Pack: NexusRelay (`get.ps1`, Claude Code, Codex and Antigravity; needs Claude Code), NexusAGYmail (`setup`, Antigravity
  only) and NexusKeypad (`get.ps1`, when Logi Options+ is there), each with its steps left to a human (the relay's
  project in Codex, the user's own Google sign-in, the keys). A product that does not fit the PC is listed with why;
  cells of AI apps a product does not serve show `-`. `-Only`/`-Skip` names `relay`, `agymail`, `keypad`.
- CI: NexusAGYmail's server started as Antigravity starts it.
- CI `defender` (measurement): Microsoft Defender's real-time protection on, the one-line install started the way a
  beginner pastes it, from a file, and with the URL on the command line; detections read back.

### Fixed
- Pack: uv's official installer is saved to a file and run from it, never through a PowerShell started with
  `-Command "irm ... | iex"`, the command line Microsoft Defender's heuristics report as `Trojan:Win32/Commando.A!ml`.

## [1.5.0] - 2026-10-25

### Added
- Nexus pack, `get-nexus.ps1`: the whole Nexus ecosystem in one line
  (`irm https://raw.githubusercontent.com/pironjulien/nexus-plugins/main/get-nexus.ps1 | iex`), Windows PowerShell
  5.1 or 7, no administrator rights, idempotent. Finds Claude Code, Claude Desktop, Codex and Antigravity, shows the
  plan, installs uv (and Node.js LTS through winget when Codex is there) once, gives Claude Code this catalog's
  plugins, then runs each product's official installer in its non-interactive mode (`NEXUS_PACK=1`); ends with a
  ✓ / ✗ summary per product and AI app, checked in each app's own configuration, and the steps left to a human.
  `-Only`, `-Skip`, `-DryRun`, `-NoGuide`, `-Catalog`, `-Json` (one `NEXUS_PACK_EVENT` line per event, for the Nexus
  apps that run the same script). Places kept for NexusRelay and NexusGmail; NexusKeypad shown as
  coming through the Logitech Marketplace.
- Codex marketplace in the same repository (`.agents/plugins/marketplace.json`): `nexus-windows` from
  NexusWindows-Codex, `nexus-android` and `nexus-browser` from `codex/`, pinned like their Claude twins, same skills.
- Tests: PowerShell lint (PSScriptAnalyzer), `tests/test_pack.ps1` (detection, plan, options, `irm | iex` keeps the
  window open, under Windows PowerShell 5.1), Codex manifests and pins in `check_catalog.py`, Codex servers started
  by `smoke_mcp.py`, `tests/check_install.py` (starts every server each AI app declares after a real run).
- Claude Desktop from the Microsoft Store found where it reads its configuration (`%LOCALAPPDATA%\Claude-Data\<package>`,
  packages named `*Claude_*`), and a folder it left (`.user-data-left.*`) ignored.
- CI job `pack`: the one-liner on a fresh `windows-latest` runner with the official Claude Code installer, every
  declared server started, then a second run.

### Changed
- README: "Install everything" first, Codex section, the uv command in the Claude Code quick start.
- Product installers called by the pack: NexusWindows-Claude and NexusWindows-Codex `setup.ps1` (main), NexusAndroid
  0.12.1 or newer (`setup` declares the server to every AI app, Antigravity as a plugin, Claude Desktop in Claude-Data), NexusBrowser 2.24.5 or newer
  (`get.ps1`: Antigravity as a plugin, Claude Desktop in Claude-Data, latest release read without the GitHub API, so
  no rate limit).
- `nexus-windows` pinned to `nexus-windows-claude` 3.2.2: one UI Automation step per wheel notch in WPF (three used to
  reach the app as three scrolls), no false success when a Chromium area is already at its end. `uv.lock` updated.

## [1.4.4] - 2026-10-25

### Changed
- `nexus-windows` pinned to `nexus-windows-claude` 3.2.1: dialogs (file pickers "Open", "Save as") listed by
  `windows` and attached to their owner; a click on a Chromium file picker trigger succeeds only when the dialog
  opens (awaited up to 4 s), otherwise `foreground=true` is suggested; no false confirmation for a line break next to a help button.
  Skill updated. `uv.lock` updated.

## [1.4.3] - 2026-10-25

### Changed
- `nexus-browser` pinned to 2.24.1: one-line install of the Chrome extension and local bridge
  (`irm https://raw.githubusercontent.com/pironjulien/NexusBrowser/main/get.ps1 | iex`), given in the plugin's README,
  the catalog README, the skill and every tool's error before the install; with this plugin enabled, the installer
  adds no second server for Claude Code. Python 3.11+ and Pillow 13 (security advisories). `uv.lock` updated.

## [1.4.2] - 2026-10-25

### Changed
- `nexus-windows` pinned to `nexus-windows-claude` 3.1.5: maintenance release (clearer auto-reload error message,
  project-scoped hygiene test, bench reports redacted). `uv.lock` updated.

## [1.4.1] - 2026-10-25

### Changed
- `nexus-browser` pinned to 2.23.0: the user's and other agents' tabs show their origin only in `browser_list_tabs`
  and `browser_active_tab` (full title and URL for the agent's own tabs); submitting a form or a WebMCP submission
  that carries entered data needs the user's accord; extension reload reserved to the installer, downloads erased
  only by the client whose tab started them; fields with an unknown input type can be filled; optional Gmail unread
  counter (off by default). Skill updated. `uv.lock` updated.

## [1.4.0] - 2026-10-25

### Changed
- `nexus-android` pinned to 0.9.11: text first (the element list alone; the image is joined when a gesture is not
  read back, when nothing is readable, for a zoom or on request), images within the common Nexus limits (WebP, at
  most 1568 px), no duplicate image, Home and Back read back from Android's own state, faster screen reads; skill
  updated.
- `nexus-windows` pinned to `nexus-windows-claude` 3.1.4: text first by default (`auto`: the image only when the tree
  is too thin to act on or a step ends `~` or `✗`), WebP images without duplicates, Tk and scrolling in the
  background, Alt+F4 on every window, Win32 menu entries with an ellipsis, File Explorer clicks and right-clicks
  like a real mouse; skill updated.
- `nexus-browser` pinned to 2.22.0: inline captures as real MCP images (`inline=True`) with zoom on a region and no
  duplicate image, `browser_batch` attaches its captures, WebMCP input checked against the tool's schema, stricter
  tab ownership; three duplicated tools removed (`browser_click_mark`, `browser_semantic_click`,
  `browser_semantic_fill`: use `browser_click` and `browser_fill`); skill updated (emergency stop by the shortcut).
- `uv.lock` files updated (`nexus-browser` now also locks Pillow).

## [1.3.3] - 2026-10-23

### Changed
- `nexus-windows` plugin: starts `nexus-windows-claude==3.0.1`, the new PyPI name of NexusWindows for Claude (common
  tool names `windows`, `look`, `act`, `launch`, `window` across the NexusWindows family, step outcomes ✓ = ~ ✗).
  `uv.lock` updated.

## [1.3.2] - 2026-10-20

### Changed
- `nexus-windows` pinned to 0.15.8: the first background typing in a Chromium or Electron app launched a moment ago
  is no longer lost (the app's one-time launch foreground right is handled before any key); live suite 14/14.
  `uv.lock` updated.

### Added
- README: how Claude installs plugins enabled through `settings.json` (installed when a conversation starts, only
  from a marketplace already downloaded; tools available in the following conversation; project-only enabling does
  not install), checked with a real install of 1.3.1 in fresh conversations.

## [1.3.1] - 2026-10-20

### Changed
- `nexus-windows` pinned to 0.15.7: password fields also refuse Shift+letter and editing shortcuts; `launch` follows
  the window the user picks while it waits; sharper focus checks for typing in rich editors and with the real
  keyboard; sign-in codes masked in notifications even without the word "code". `uv.lock` updated.

## [1.3.0] - 2026-10-20

### Changed
- `nexus-android` pinned to 0.9.3: new `map` (where a setting is, open it; `snapshot`/`diff` of the phone state),
  `apps`, `web` (read the page shown in Chrome or a WebView) and `functions` (actions apps expose to assistants)
  tools; a screen video is erased if a banking app comes to the front; skill updated.
- `nexus-windows` pinned to 0.15.2: new `notifications` tool (Windows notification center, codes masked); `launch`
  opens Settings pages and asks `confirm=true` for addresses that call or message someone; outward actions (send,
  call, pay, publish, transfer) need a single-use accord token after the user's yes; skill updated.
- `nexus-browser` pinned to 2.17.0: new `browser_batch`, `browser_wait_for`, `browser_webmcp_tools` and
  `browser_webmcp_call` tools; outward gestures need a one-time accord token after the user's yes; tabs opened by
  the agent's tab and orphaned tabs after a restart; skill updated.
- CI: `actions/checkout` 7.0.1 and `astral-sh/setup-uv` 10.3.0 (pinned by commit SHA). `uv.lock` files updated.

## [1.2.5] - 2026-10-20

### Changed
- GitHub Actions pinned by commit SHA, checkout without persisted credentials (zizmor clean).

### Added
- OpenSSF Scorecard workflow and badge; Dependabot for GitHub Actions and the plugins' `uv.lock` (7-day cooldown).

## [1.2.4] - 2026-10-19

### Changed
- `nexus-android` pinned to 0.7.2: new `capture` tool (screenshots with security codes blacked out, screen videos up
  to 180 s, saved on the PC, e.g. for a support request; never while a banking app is open) and `logs` tool
  (grouped crashes, ANR, recent log of one app, with codes, tokens, e-mail addresses and phone numbers masked);
  another automation tool holding the phone's accessibility connection is named; skill updated; `uv.lock` updated.

## [1.2.3] - 2026-10-19

### Changed
- `nexus-android` pinned to 0.7.1: `act(then="changes")` returns only what changed on screen after the gestures
  (numbers kept), phone numbers are no longer masked as security codes, larger screenshot marks; its skill now
  documents marks, `then="changes"`, precise screens with `launch` and the `clipboard` tool; `uv.lock` updated.

## [1.2.2] - 2026-10-19

### Changed
- `nexus-android` pinned to 0.7.0: screen reads in about 0.2 s (was about 3 s), numbered marks on screenshots, a
  `clipboard` tool, `launch` opening a precise screen (calls, sends, payments and power actions need `confirm=true`,
  banking and identity apps refused), stronger guardrails (payment pages, subscriptions, bookings, price buttons),
  security codes masked in more languages, English output; `uv.lock` updated.

## [1.2.1] - 2026-10-19

### Changed
- `nexus-windows` pinned to 0.10.1 and `nexus-browser` to 2.11.0: everything their servers send to the client (tool
  and parameter descriptions, step reports, refusals, errors) is now in English, with the same guardrails; `uv.lock`
  updated.

## [1.2.0] - 2026-10-19

### Added
- "Try it" example prompts in every plugin README (each one run for real before release) and a "Testing" section for
  reviewers: Android emulator through `NEXUS_ANDROID_SERIAL`, any Windows PC, public test pages for the browser.
- `nexus-android` passes `NEXUS_ANDROID_ADB` and `NEXUS_ANDROID_SERIAL` from the environment to its server.

## [1.1.3] - 2026-10-19

### Changed
- `nexus-browser` pinned to 2.10.1: its server instructions no longer compare it with other tools (a server must not
  steer the model toward its tools or away from other ones); `uv.lock` updated.

## [1.1.2] - 2026-10-19

### Added
- `documentationUrl`, `privacyPolicyUrl` and `supportUrl` in every manifest: the Claude directory shows them on the
  listing (Claude Code ignores them).

## [1.1.1] - 2026-10-19

### Fixed
- Launchers back to `uvx --python 3.14 <package>==<version>`, the only form the Claude directory's validator reads
  (`uv run --project` and a `UV_PROJECT_ENVIRONMENT` setting are refused); each plugin keeps its `pyproject.toml`
  and `uv.lock`, which record the server and all its dependencies by version and hash.

## [1.1.0] - 2026-10-19

### Changed
- Every plugin now starts its server with `uv run --frozen` on a `uv.lock` that pins the server and all its
  dependencies by version and hash (instead of `uvx`), as the Claude directory asks for its Verified badge; the
  environment lives in the plugin's data folder, never in the plugin folder.
- `test.ps1 -Full` also checks that every `uv.lock` matches its `pyproject.toml`.

### Added
- A square icon for each plugin (`.claude-plugin/icon.png`).

### Removed
- `privacyPolicyUrl` and `supportUrl` from the manifests (not plugin fields; the links stay in each README).

## [1.0.0] - 2026-10-19

### Added
- Marketplace `nexus-plugins` with three plugins, each starting its MCP server from PyPI with `uvx`, pinned to an
  exact version, plus an English skill:
  - `nexus-android` 0.6.2: Android phone over plain ADB.
  - `nexus-windows` 0.9.3: Windows desktop apps in the background.
  - `nexus-browser` 2.10.0: the user's real Chrome in background tabs (needs the NexusBrowser extension and bridge).
- `test.ps1`: offline catalog checks; `-Full` starts every server from PyPI, lists its tools and fails if the
  server instructions or tool list name anyone (neutral texts since nexus-android 0.6.2, nexus-windows 0.9.3 and
  nexus-browser 2.10.0). CI on Windows.

[Unreleased]: https://github.com/pironjulien/NexusSystem/compare/v1.12.35...HEAD
[1.12.35]: https://github.com/pironjulien/NexusSystem/compare/v1.12.34...v1.12.35
[app 1.0.44.0]: https://github.com/pironjulien/NexusSystem/tree/main
[1.12.34]: https://github.com/pironjulien/NexusSystem/compare/v1.12.33...v1.12.34
[app 1.0.43.0]: https://github.com/pironjulien/NexusSystem/commit/ec0ac3b798b0854a1ac74319fb91ed8451064316
[1.12.33]: https://github.com/pironjulien/NexusSystem/compare/v1.12.32...v1.12.33
[app 1.0.42.0]: https://github.com/pironjulien/NexusSystem/commit/73c6216db613391d20c725c9a0675d267f9350a0
[app 1.0.41.0]: https://github.com/pironjulien/NexusSystem/commit/cd08d94f47cb67ccbd947e9519bc67e827ce7331
[1.12.32]: https://github.com/pironjulien/NexusSystem/compare/v1.12.31...v1.12.32
[app 1.0.40.0]: https://github.com/pironjulien/NexusSystem/commit/5c1736e480ee15749d4e2c6e5f7d25c6c9343a58
[1.12.31]: https://github.com/pironjulien/NexusSystem/compare/v1.12.30...v1.12.31
[app 1.0.39.0]: https://github.com/pironjulien/NexusSystem/commit/0948b58023d8dda44ac9b9ec1c18efb6cf560f0b
[1.12.30]: https://github.com/pironjulien/NexusSystem/compare/v1.12.29...v1.12.30
[app 1.0.38.0]: https://github.com/pironjulien/NexusSystem/commit/1d38843b5a599e7b4e28da160ff37ef7fda88453
[1.12.29]: https://github.com/pironjulien/NexusSystem/compare/v1.12.27...v1.12.29
[app 1.0.37.0]: https://github.com/pironjulien/NexusSystem/commit/9173c4ee7d447359ad8fe21a03f951aac1a2579b
[1.12.27]: https://github.com/pironjulien/NexusSystem/compare/v1.12.26...v1.12.27
[app 1.0.36.0]: https://github.com/pironjulien/NexusSystem/commit/494b53d16f03584c5cc22a2c6256c3f70c9ee32b
[1.12.26]: https://github.com/pironjulien/NexusSystem/compare/v1.12.25...v1.12.26
[1.12.25]: https://github.com/pironjulien/NexusSystem/compare/v1.12.24...v1.12.25
[1.12.24]: https://github.com/pironjulien/NexusSystem/compare/v1.12.23...v1.12.24
[1.12.23]: https://github.com/pironjulien/NexusSystem/compare/v1.12.22...v1.12.23
[app 1.0.35.0]: https://github.com/pironjulien/NexusSystem/commit/2c6248c582c0695aeee0f8996ef92497ae2de12b
[app 1.0.34.0]: https://github.com/pironjulien/NexusSystem/commit/a6693d74b766995368ee040e0753521252e3219f
[1.12.22]: https://github.com/pironjulien/NexusSystem/compare/v1.12.21...v1.12.22
[app 1.0.33.0]: https://github.com/pironjulien/NexusSystem/commit/ede6429d38730e37fa389866e8a87fad76fcf8e9
[1.12.21]: https://github.com/pironjulien/NexusSystem/compare/v1.12.20...v1.12.21
[1.12.20]: https://github.com/pironjulien/NexusSystem/compare/v1.12.19...v1.12.20
[1.12.19]: https://github.com/pironjulien/NexusSystem/compare/v1.12.18...v1.12.19
[app 1.0.32.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.19
[app 1.0.31.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.18
[1.12.18]: https://github.com/pironjulien/NexusSystem/compare/v1.12.17...v1.12.18
[1.12.17]: https://github.com/pironjulien/NexusSystem/compare/v1.12.16...v1.12.17
[1.12.16]: https://github.com/pironjulien/NexusSystem/compare/v1.12.15...v1.12.16
[1.12.15]: https://github.com/pironjulien/NexusSystem/compare/v1.12.14...v1.12.15
[1.12.14]: https://github.com/pironjulien/NexusSystem/compare/v1.12.13...v1.12.14
[1.12.13]: https://github.com/pironjulien/NexusSystem/compare/v1.12.12...v1.12.13
[1.12.12]: https://github.com/pironjulien/NexusSystem/compare/v1.12.11...v1.12.12
[app 1.0.30.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.12
[1.12.11]: https://github.com/pironjulien/NexusSystem/compare/v1.12.10...v1.12.11
[app 1.0.29.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.11
[1.12.10]: https://github.com/pironjulien/NexusSystem/compare/v1.12.9...v1.12.10
[1.12.9]: https://github.com/pironjulien/NexusSystem/compare/v1.12.7...v1.12.9
[app 1.0.28.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.10
[app 1.0.27.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.9
[app 1.0.26.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.7
[1.12.7]: https://github.com/pironjulien/NexusSystem/compare/v1.12.6...v1.12.7
[1.12.6]: https://github.com/pironjulien/NexusSystem/compare/v1.12.4...v1.12.6
[1.12.4]: https://github.com/pironjulien/NexusSystem/compare/v1.12.3...v1.12.4
[1.12.3]: https://github.com/pironjulien/NexusSystem/compare/v1.12.2...v1.12.3
[app 1.0.25.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.2
[1.12.2]: https://github.com/pironjulien/NexusSystem/compare/v1.12.1...v1.12.2
[1.12.1]: https://github.com/pironjulien/NexusSystem/compare/v1.12.0...v1.12.1
[app 1.0.24.0]: https://github.com/pironjulien/NexusSystem/tree/v1.12.0
[1.12.0]: https://github.com/pironjulien/NexusSystem/compare/v1.11.1...v1.12.0
[app 1.0.23.0]: https://github.com/pironjulien/NexusSystem/tree/v1.11.1
[1.11.1]: https://github.com/pironjulien/NexusSystem/compare/v1.10.0...v1.11.1
[app 1.0.22.0]: https://github.com/pironjulien/NexusSystem/tree/v1.10.0
[1.10.0]: https://github.com/pironjulien/NexusSystem/compare/v1.9.0...v1.10.0
[app 1.0.21.0]: https://github.com/pironjulien/NexusSystem/tree/v1.9.0
[1.9.0]: https://github.com/pironjulien/NexusSystem/compare/v1.8.0...v1.9.0
[app 1.0.20.0]: https://github.com/pironjulien/NexusSystem/commit/8937e00a5e2b9ee681a0d5b1b084686f3edb8467
[app 1.0.19.0]: https://github.com/pironjulien/NexusSystem/tree/v1.8.0
[1.8.0]: https://github.com/pironjulien/NexusSystem/compare/v1.7.3...v1.8.0
[app 1.0.18.0]: https://github.com/pironjulien/NexusSystem/commit/0c79fddd9cca20dd2c854611ef4b7d0439b93cd7
[1.7.3]: https://github.com/pironjulien/NexusSystem/compare/v1.7.2...v1.7.3
[1.7.2]: https://github.com/pironjulien/NexusSystem/compare/v1.7.1...v1.7.2
[app 1.0.17.0]: https://github.com/pironjulien/NexusSystem/commit/69f628fe72350f4761843c1a7f4b70833d27bd42
[1.7.1]: https://github.com/pironjulien/NexusSystem/compare/v1.7.0...v1.7.1
[1.7.0]: https://github.com/pironjulien/NexusSystem/compare/v1.6.54...v1.7.0
[1.6.54]: https://github.com/pironjulien/NexusSystem/compare/v1.6.53...v1.6.54
[app 1.0.16.0]: https://github.com/pironjulien/NexusSystem/commit/d41fba150a09e4af3b324afe48298b2f9f0085a0
[app 1.0.15.0]: https://github.com/pironjulien/NexusSystem/commit/d3b9342436da4e267370ec522728efa2cef56bb6
[1.6.53]: https://github.com/pironjulien/NexusSystem/compare/v1.6.52...v1.6.53
[1.6.52]: https://github.com/pironjulien/NexusSystem/compare/v1.6.51...v1.6.52
[1.6.51]: https://github.com/pironjulien/NexusSystem/compare/v1.6.50...v1.6.51
[1.6.50]: https://github.com/pironjulien/NexusSystem/compare/v1.6.49...v1.6.50
[1.6.49]: https://github.com/pironjulien/NexusSystem/compare/v1.6.48...v1.6.49
[app 1.0.14.0]: https://github.com/pironjulien/NexusSystem/commit/c6de10411e58077bd9e3d2528f656fb51c08d250
[1.6.48]: https://github.com/pironjulien/NexusSystem/compare/v1.6.47...v1.6.48
[1.6.47]: https://github.com/pironjulien/NexusSystem/compare/v1.6.46...v1.6.47
[1.6.46]: https://github.com/pironjulien/NexusSystem/compare/v1.6.45...v1.6.46
[1.6.45]: https://github.com/pironjulien/NexusSystem/compare/v1.6.44...v1.6.45
[1.6.44]: https://github.com/pironjulien/NexusSystem/compare/v1.6.43...v1.6.44
[1.6.43]: https://github.com/pironjulien/NexusSystem/compare/v1.6.42...v1.6.43
[1.6.42]: https://github.com/pironjulien/NexusSystem/compare/v1.6.41...v1.6.42
[app 1.0.13.0]: https://github.com/pironjulien/NexusSystem/commit/cbb19e54fe6218574e48f44fdb65de64df3c0dd7
[1.6.41]: https://github.com/pironjulien/NexusSystem/compare/v1.6.40...v1.6.41
[1.6.40]: https://github.com/pironjulien/NexusSystem/compare/v1.6.39...v1.6.40
[1.6.39]: https://github.com/pironjulien/NexusSystem/compare/v1.6.38...v1.6.39
[1.6.38]: https://github.com/pironjulien/NexusSystem/compare/v1.6.37...v1.6.38
[1.6.37]: https://github.com/pironjulien/NexusSystem/compare/v1.6.36...v1.6.37
[1.6.36]: https://github.com/pironjulien/NexusSystem/compare/v1.6.35...v1.6.36
[1.6.35]: https://github.com/pironjulien/NexusSystem/compare/v1.6.33...v1.6.35
[1.6.34]: https://github.com/pironjulien/NexusSystem/commit/8ae499dd987093c4acb51f69514db1e3c35e4b1d
[1.6.33]: https://github.com/pironjulien/NexusSystem/compare/v1.6.32...v1.6.33
[1.6.32]: https://github.com/pironjulien/NexusSystem/compare/v1.6.31...v1.6.32
[1.6.31]: https://github.com/pironjulien/NexusSystem/compare/v1.6.30...v1.6.31
[1.6.30]: https://github.com/pironjulien/NexusSystem/compare/v1.6.29...v1.6.30
[app 1.0.12.0]: https://github.com/pironjulien/NexusSystem/commit/f78f985d43b407c9eb5651d86f9a7659e5043e3c
[app 1.0.11.0]: https://github.com/pironjulien/NexusSystem/commit/5ba66cc16aff2e8cdfda9b5f9baf429b9922563c
[app 1.0.10.0]: https://github.com/pironjulien/NexusSystem/commit/5eb0fbf5cc4c4506c0091a6c60682486a5ac63ca
[app 1.0.9.0]: https://github.com/pironjulien/NexusSystem/commit/5eb0fbf5cc4c4506c0091a6c60682486a5ac63ca
[app 1.0.8.0]: https://github.com/pironjulien/NexusSystem/commit/5eb0fbf5cc4c4506c0091a6c60682486a5ac63ca
[1.6.29]: https://github.com/pironjulien/NexusSystem/compare/v1.6.28...v1.6.29
[1.6.28]: https://github.com/pironjulien/NexusSystem/compare/v1.6.27...v1.6.28
[1.6.27]: https://github.com/pironjulien/NexusSystem/compare/v1.6.26...v1.6.27
[1.6.26]: https://github.com/pironjulien/NexusSystem/compare/v1.6.25...v1.6.26
[1.6.25]: https://github.com/pironjulien/NexusSystem/compare/v1.6.24...v1.6.25
[1.6.24]: https://github.com/pironjulien/NexusSystem/compare/v1.6.23...v1.6.24
[1.6.23]: https://github.com/pironjulien/NexusSystem/compare/v1.6.22...v1.6.23
[app 1.0.7.0]: https://github.com/pironjulien/NexusSystem/commit/5eb0fbf5cc4c4506c0091a6c60682486a5ac63ca
[app 1.0.6.0]: https://github.com/pironjulien/NexusSystem/commit/5eb0fbf5cc4c4506c0091a6c60682486a5ac63ca
[1.6.22]: https://github.com/pironjulien/NexusSystem/compare/v1.6.21...v1.6.22
[1.6.21]: https://github.com/pironjulien/NexusSystem/compare/v1.6.20...v1.6.21
[1.6.20]: https://github.com/pironjulien/NexusSystem/compare/v1.6.19...v1.6.20
[app 1.0.5.0]: https://github.com/pironjulien/NexusSystem/releases/tag/nexussystem-v1.0.5.0
[app 1.0.4.0]: https://github.com/pironjulien/NexusSystem/releases/tag/nexussystem-v1.0.4.0
[1.6.19]: https://github.com/pironjulien/NexusSystem/compare/v1.6.18...v1.6.19
[1.6.18]: https://github.com/pironjulien/NexusSystem/compare/v1.6.17...v1.6.18
[1.6.17]: https://github.com/pironjulien/NexusSystem/compare/v1.6.16...v1.6.17
[1.6.16]: https://github.com/pironjulien/NexusSystem/compare/v1.6.15...v1.6.16
[1.6.15]: https://github.com/pironjulien/NexusSystem/compare/v1.6.14...v1.6.15
[1.6.14]: https://github.com/pironjulien/NexusSystem/compare/v1.6.13...v1.6.14
[1.6.13]: https://github.com/pironjulien/NexusSystem/compare/v1.6.12...v1.6.13
[1.6.12]: https://github.com/pironjulien/NexusSystem/compare/v1.6.11...v1.6.12
[1.6.11]: https://github.com/pironjulien/NexusSystem/compare/v1.6.10...v1.6.11
[1.6.10]: https://github.com/pironjulien/NexusSystem/compare/v1.6.9...v1.6.10
[1.6.9]: https://github.com/pironjulien/NexusSystem/compare/v1.6.8...v1.6.9
[1.6.8]: https://github.com/pironjulien/NexusSystem/compare/v1.6.7...v1.6.8
[1.6.7]: https://github.com/pironjulien/NexusSystem/compare/v1.6.6...v1.6.7
[1.6.6]: https://github.com/pironjulien/NexusSystem/compare/v1.6.5...v1.6.6
[1.6.5]: https://github.com/pironjulien/NexusSystem/compare/v1.6.4...v1.6.5
[1.6.4]: https://github.com/pironjulien/NexusSystem/compare/v1.6.3...v1.6.4
[1.6.3]: https://github.com/pironjulien/NexusSystem/compare/v1.6.2...v1.6.3
[app 1.0.3.0]: https://github.com/pironjulien/NexusSystem/releases/tag/nexussystem-v1.0.3.0
[app 1.0.2.0]: https://github.com/pironjulien/NexusSystem/releases/tag/nexussystem-v1.0.2.0
[1.6.2]: https://github.com/pironjulien/NexusSystem/compare/v1.6.1...v1.6.2
[1.6.1]: https://github.com/pironjulien/NexusSystem/compare/v1.6.0...v1.6.1
[1.6.0]: https://github.com/pironjulien/NexusSystem/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/pironjulien/NexusSystem/compare/v1.4.4...v1.5.0
[1.4.4]: https://github.com/pironjulien/NexusSystem/compare/v1.4.3...v1.4.4
[1.4.3]: https://github.com/pironjulien/NexusSystem/compare/v1.4.2...v1.4.3
[1.4.2]: https://github.com/pironjulien/NexusSystem/compare/v1.4.1...v1.4.2
[1.4.1]: https://github.com/pironjulien/NexusSystem/compare/v1.4.0...v1.4.1
[1.4.0]: https://github.com/pironjulien/NexusSystem/compare/v1.3.3...v1.4.0
[1.3.3]: https://github.com/pironjulien/NexusSystem/compare/v1.3.1...v1.3.3
[1.3.2]: https://github.com/pironjulien/NexusSystem/commit/5cef92b2fa2e50c9d6e5e08d3e9d5021ae8dd571
[1.3.1]: https://github.com/pironjulien/NexusSystem/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/pironjulien/NexusSystem/compare/v1.2.5...v1.3.0
[1.2.5]: https://github.com/pironjulien/NexusSystem/compare/v1.2.4...v1.2.5
[1.2.4]: https://github.com/pironjulien/NexusSystem/compare/v1.2.3...v1.2.4
[1.2.3]: https://github.com/pironjulien/NexusSystem/compare/v1.2.2...v1.2.3
[1.2.2]: https://github.com/pironjulien/NexusSystem/compare/v1.2.1...v1.2.2
[1.2.1]: https://github.com/pironjulien/NexusSystem/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/pironjulien/NexusSystem/compare/v1.1.3...v1.2.0
[1.1.3]: https://github.com/pironjulien/NexusSystem/compare/v1.1.2...v1.1.3
[1.1.2]: https://github.com/pironjulien/NexusSystem/compare/v1.1.1...v1.1.2
[1.1.1]: https://github.com/pironjulien/NexusSystem/compare/v1.1.0...v1.1.1
[1.1.0]: https://github.com/pironjulien/NexusSystem/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/pironjulien/NexusSystem/releases/tag/v1.0.0
