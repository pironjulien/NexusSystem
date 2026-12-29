# Updates

NexusSystem coordinates updates of the installed Nexus engines (NexusWindows, NexusBrowser, NexusAndroid, NexusRelay,
NexusKeypad, NexusFree) and their existing AI integrations. Publishing source code is separate from publishing a release. Only published releases are installed;
development checkouts are never pulled, built or changed by maintenance.

## Development workstation

The author's PC runs what the public gets: the Microsoft Store app and the published releases of every product. A change is
checked from the working folder with the product's own tests, then released; nothing on that PC is installed from a
repository ([RELEASING.md](RELEASING.md)).

A contributor can still run a maintenance engine built from the repository: `app/tools/maintenance-dev.ps1` publishes it to
`~\.nexus\nexussystem\development\NexusMaintenance.exe` and records that absolute path as `developmentCoordinator` in
`~\.nexus\nexussystem.json`. The task then starts it with `--current`: it tests that engine without replacing it with a
published copy. An engine installed from a repository build is recognised by its installation receipt and kept, even when a
newer public release exists, while its public catalogue plugins are still refreshed; missing or ambiguous provenance never
authorizes replacing an installed engine. Remove the setting and reinstall from the release to come back to the public channel.

## Distribution

After a successful installation, the pack installs the maintenance engine of its own release,
`~\.nexus\nexussystem\maintenance\NexusMaintenance.exe`, and registers the current user's **NexusSystem Update**
task, which starts that engine directly: a native Windows executable (no .NET to install, no PowerShell, no execution
policy override, no window). It runs at sign-in and every hour in the background. It uses the same official product
installers as the pack, downloaded as files and checked against the exact release's SHA-256 manifest and their build
provenance: the engine verifies the release's own Sigstore bundle itself, with no outside tool, and installs nothing
whose provenance is refused or cannot be checked. A product installer still running after 10 minutes is stopped with its
child processes: that product's row is `failed`, with its log, and the next products are still checked. The engine replaces itself with the one of the newest published
NexusSystem catalog release using the same checks; it never moves to an older one. A new engine that Windows does not start,
or that crashes, is replaced by the previous one, which keeps maintaining the products and tries that same file again
a day later (`refusedEngine` in the receipt). Installations made by an earlier
release keep their PowerShell worker until its next update hands over to the engine.

For an existing Store hub upgraded to the new app, the first launch establishes this same task when NexusWindows
or NexusBrowser is already installed. When the task is there but its engine file is missing, the app installs that engine again,
whatever the products. It does not reinstall products. An explicit `autoUpdate: false` in
`~\.nexus\nexussystem.json`, or a disabled maintenance task, remains respected.

Maintenance updates existing supported installations and their selected integrations. A disabled integration,
custom server, skipped product or AI app is not an invitation to install or reconfigure it. Unsupported product
installers are reported explicitly rather than run with guessed arguments. User choices in
`~\.nexus\nexussystem.json` still apply.

An hourly run with nothing new only checks: the published versions, the public catalogues (compared with those of the
last refresh) and the plugin files on disk. The AI apps' own plugin commands run when one of them changed, when a file
is missing, once a day (`pluginsRefreshedAt` and `pluginsCatalogue` in a product's row), and in a forced run. Outside a forced
run, a Codex plugin whose manifest is at the published version and whose declared files can be read is not added again. After
a real update, Codex conversations opened before it keep their former connection, and their hooks may stop, until they are
reopened.

"Check for updates" in the app starts the task and leaves `~\.nexus\nexussystem\maintenance\requested`: that run checks
everything even less than an hour after the last one, and removes the file. It is still an hourly run, not a forced one.

An AI app whose configuration cannot be read fails the product's row, which names it; the engine and the other AI apps are
updated all the same, and the row stays failed as long as that app cannot be read. NexusAndroid, NexusRelay and NexusFree, whose
installer writes to the AI apps, are declared there by a stable path or address: that app keeps working with the new engine and
gets its own files with the next version. One exception, repaired by the installer once Antigravity can be read: NexusRelay's
bridge, when the versioned engine that Antigravity starts for it is gone.

To request maintenance immediately, an agent runs the task's engine past its hourly pause, then waits for its exit
code: `$a = (Get-ScheduledTask 'NexusSystem Update').Actions[0]; (Start-Process $a.Execute -ArgumentList
("$($a.Arguments) --force".Trim()) -Wait -PassThru).ExitCode` (0 current, 2 pending, 1 failed). To read the latest
result without installing or restarting anything, use `get-nexus.ps1 -MaintenanceStatus` or read the status file.

## Installation and activation

The installed version and the version a running AI connection uses are different facts. New immutable engine
files can be prepared while an older connection is working. Existing Windows MCP connections retain their
observations, approvals and session state; new connections use the installed engine. Browser activation is
cooperative and waits for owned tabs and outstanding work to be released.

Maintenance never closes an AI app or kills a working connection. If a host cannot reload its plugins safely
through a supported interface, the update remains **installed, activation pending** until that host's next normal
reload or connection. For NexusWindows, whose every conversation runs its own engine, an older engine still attested by its own runtime
receipt is the normal case after an update, not a fault: the product's row is **`installed-in-use`** (counted as up to
date, exit code 0), and its message names each AI app and the version it keeps until that conversation restarts.
`pending` stays for what is not known: an engine without a valid receipt, or a version newer than the installed one.
NexusKeypad's row is `pending` while Logi Options+ keeps the installed version off (a plugin from outside its Marketplace
awaits the user's approval; the message gives the steps) or runs without having loaded it: the plugin service's logs (`NexusKeypad.log`,
`Disabled.log`), then the plugin's own record (`~\.nexus\status\keypad.json`) tell, the newest wins. Nothing is
reinstalled or approved meanwhile. An absent Logi Options+ is not reported, a closed one only when its log shows it kept
the installed version off.
A new test client is useful for qualification, but does not prove that an existing AI session
has switched versions. Similarly, an updated skill on disk does not prove it was reread by a conversation.

The maintenance result at `~\.nexus\status\nexussystem-update.json` distinguishes the published release,
verified installation, observed running versions and pending activation. A failed or partial check must not be
shown as fully updated. Deferred work is retried by the same coordinator: a NexusBrowser activation its installer
deferred is retried as soon as what blocks it changes (running versions, an unattested part), otherwise at most every
three hours (`retriedAt` and `blocker` in its row).

## Logs

Everything stays on the PC; `NexusMaintenance.exe --status` (or `get-nexus.ps1 -MaintenanceStatus`) prints these paths
under `logs`. No log carries a secret: the daemon credential the installers receive (`NEXUS_MCP_TOKEN`) is masked in
their output.

| File | Content |
|---|---|
| `~\.nexus\status\nexussystem-update.json` | The last run's receipt, replaced at each run: state, products, `managerVersion` (the engine that ran), `durationMs`. |
| `~\.nexus\nexussystem\maintenance\history.jsonl` | One compact JSON line per finished run: `ts`, `engine`, `ms`, `state`, `catalogue`, `message`, the products whose state or installed version changed or that failed (`was`, `installed`, `published`, `log`), every installer run (`exit`, `ok`, `log`), and `steps`, the milliseconds of each step of a second or more. Past 1 MB it becomes `history.1.jsonl`. A run not yet due (its `nextCheckAt` more than five minutes ahead) writes a `skipped` line "Not due"; a start refused because another run holds `maintenance.lock` writes a `skipped` line naming that run; an unexpected error writes a `failed` line. A finished run leaves `maintenance.lock` empty: a run still named there ended without recording its outcome (killed, or the PC shut down), and the next run says so in its message. |
| `~\.nexus\nexussystem\maintenance\logs\` | Each product installer's output, named in the history; successful ones end in `.ok.log`. 20 are kept, failed or interrupted ones before successful ones. |
| `~\.nexus\nexussystem\maintenance\errors.log` | What a run could not record elsewhere: a receipt it could not write (exit code 1), a history line it could not append, a last receipt that was unreadable (a power cut) and was replaced, an AI app's configuration that could not be read when the product concerned is not installed. |
| `%LOCALAPPDATA%\Packages\julienpiron.fr.NexusSystem_yq2nr3sn86fpg\LocalCache\Local\NexusSystem\app.log` | The Store app's own error log (Windows redirects the app's `%LOCALAPPDATA%\NexusSystem\app.log` there; a development build run outside the package writes the latter). |

## Chrome extension

The Chrome Web Store extension has its own publication and review cycle. Chrome distributes an approved,
published version automatically; requesting an update check does not bypass Google's review or guarantee
immediate activation. A reload alone does not download an extension update.

An unpacked development extension follows its local files, not the Store. Its activation is deferred while an
agent owns tabs. Maintenance must identify the installation type instead of treating these two routes as the
same distribution channel.

## Release checks

Publish and qualify each native product release before publishing a catalog that requires it. Qualify the
coordinator with missing, disabled and custom integrations, concurrent maintenance, failed downloads or hashes,
and installed-but-old running sessions. Keep the previous working runtime available until normal connections
have moved to the new one.
