# Releasing a Nexus product

One path for every Nexus product and for every AI that works on them (Claude, Codex, Antigravity). The user asks
for an improvement; the AI changes, tests and ships it; GitHub builds every release; a validated release reaches
everyone. Nothing here asks the user to run a command.

```text
change ─► test locally ─► push main ─► CI: tests + build ─► vX.Y.Z-dev.N ─► vX.Y.Z (same files, stable) ─► stores, registry
                                                            (new version only; otherwise it stays a development build)
```

## 0. What every Nexus product is

Three axes guide every design choice, for every product and every AI:

- **Like a human, but better**: the same interfaces a human uses, faster, and every effect checked.
- **Windows native**: the most advanced of Windows, as soon as it is stable.
- **Invisible**: the direct route first, otherwise in the background; never the user's mouse, keyboard or foreground,
  and asking the user to take over only as a very last resort.

English by default; French available when Windows is in French.

Visual marks: the product's logo alone, never a bubble, badge or alert added to it. An established icon does not change
without the user's explicit approval.

## 1. Change and test locally

- Work in the product's own repository (`NexusHarness\<Product>`, one public repository per product).
- Run the product's `test.ps1` (xUnit and the product's own checks) until it is green.
- A change that touches a guardrail (confirmations, accords, which device, account or window is acted on, what is
  refused) gets an independent review before its release: another AI or a fresh agent reads the diff, not the author's
  conclusions, and returns file:line, scenario and severity; the author fixes and tests each finding first. NexusAndroid
  1.0.10 and 1.0.11 shipped on their own tests alone and each review then found real defects (fixed in 1.0.11, 1.0.12).
- NexusSystem app: the user's PC runs the Microsoft Store app, the very build the public gets (since 2026-11-04:
  certification is fast). A change is checked before submission with `app/tools/capture.ps1` (every page, both
  languages and themes, on a made-up profile) and the test package; after certification, `winget install --id
  9NSH2P3QLWT1 --source msstore --force` takes it on the PC without waiting for the Store's own update. Its changes
  get their own `## [app a.b.c.d] - YYYY-MM-DD` section in `CHANGELOG.md` (never a subsection of a catalog version),
  with its link at the end of the file, and `<Version>` in `app/Directory.Build.props` names an existing section (a
  test checks both). That section is also the Store's release notes, so it is written for the app's users; its French
  translation, with the same entries, goes in the same commit to `app/store/release-notes.fr.md` (a test checks that
  the current version has both, within Partner Center's 1,500 characters). No GitHub release carries the app's version: the site reads the one the Store serves.
- Plugin changes live in the product's `plugin/` folder, the single source for the three AI apps:
  `.claude-plugin/` and `.mcp.json` (Claude Code), `.codex-plugin/` and `.codex-mcp.json` (Codex), Antigravity's
  manifest and guide (shipped with the engine and installed by its installer).
- A plugin never changes how the AI app itself behaves. In Claude Code, a `PreToolUse` matcher is a list of exact tool names
  separated by `|`: without a matcher, or with any other sign (`^`, `.*`, `(`), the Claude app takes the hook for one that may
  cover every tool and asks before each session Claude opens, even in Bypass permissions (found on 2027-01-02, four plugins; a test in
  each repository holds it). Check with a new session: no `Emitted tool permission request` in the app's `main.log`.
- Raise the version in every file the release check lists (patch for fixes) and add the `CHANGELOG.md` section
  (Keep a Changelog, English). Commit precise files with an English message.
- Dependencies (packages and pinned actions) are updated by hand, never by merging a Dependabot pull request, and never
  to a release younger than the `cooldown` the repository's `dependabot.yml` keeps (7 days: time to catch a compromised
  release). Exception (2026-12-16): Microsoft's own packages (`Microsoft.*`, `System.*`) and GitHub's own actions
  (`actions/*`, `github/*`) are taken as soon as they ship (`exclude` in each `dependabot.yml` cooldown). "Latest" means the latest past that cooldown, which is what
  Dependabot proposes (NexusWindows 3.18.1 took
  Jint and CodeQL releases 3 and 4 days old on 2026-11-27, undone in 3.18.2). Lock files are regenerated on Windows
  (`dotnet restore --force-evaluate`), never copied from a pull request built on Linux.

## 2. Push: a development build, then stable

Every push to `main` runs the product's `Release` workflow: tests, build, `SHA256SUMS.txt`, then NexusSystem's shared
[`product-dev-release`](.github/workflows/product-dev-release.yml) attests the files (Sigstore build provenance) and
publishes the pre-release `vX.Y.Z-dev.N`, a build record that nothing installs. `releases/latest` never points to it.
Exception: NexusWpp (four-part Store version, no MCP server, no plugin in the catalogs) publishes its stable release
directly from its own `release.yml`; see its `AGENTS.md`.

## 3. Stable, right after the build

When the pushed version is not released yet, the same `Release` run promotes its development build, but only once
every check of its commit is green. The shared [`product-promote`](.github/workflows/product-promote.yml) first reads
that commit through the GitHub API (job `checks`, read only: `actions`, `checks`, `contents`, `statuses`): the latest
run of each of the product's workflows (the `Release` workflow itself left out), other apps' check runs and commit
statuses. It waits for those still running (`checks-timeout-minutes`, 60 by default) and refuses, naming each one, if
one is red or cancelled, if a workflow the product declares in `required-workflows` (its `release.yml`: Tests,
Security, CodeQL, Scorecard and its own) is missing or never ran, or if the wait runs out. A refused build stays a
development build: fix it on `main` with a new patch version, or re-run the failed check and promote it by hand. Each
product's `promote` job grants `contents: write`, `id-token: write`, `actions: read`, `checks: read` and
`statuses: read`, and pins both shared workflows to the same NexusSystem release by commit SHA. Then it publishes the SAME
files, checked against their checksums, as `vX.Y.Z` with the CHANGELOG section, then the product's `server.json` to
the MCP registry. Nothing is rebuilt; the build provenance of each file stays valid (`gh attestation verify <file>
--repo pironjulien/<Product> --signer-repo pironjulien/NexusSystem --source-ref refs/heads/main`: the shared workflow
signs it). A push that keeps an already released version stays a
development build. "Run workflow" (`gh workflow run release.yml -R pironjulien/<Product> -f promote=vX.Y.Z-dev.N`;
empty = the newest) still promotes by hand.

Then pin the stable plugin in both catalogs, commit only the changed files and push straight to `main` here (no
branch, no pull request: the push runs the same checks):

```text
pwsh app/tools/pin-plugin.ps1 -Name nexus-<product> -Product <Product> -Tag vX.Y.Z
```

NexusKeypad's plugin folder is `connecteurs/` (its `plugin/` is the Logitech plugin): add `-Path connecteurs`.

The [`catalog`](.github/workflows/catalog.yml) workflow turns red, at every push here and on GitHub's schedule (asked for
every hour, run 3 to 6 times a day in practice: a safety net, not the way to know), while a product
has a stable release the catalogs do not pin yet (`app/tools/check-catalog.ps1`, which also runs by hand): it prints
the exact `pin-plugin.ps1` line to run. A workflow cannot pin by itself: `main` takes no push from a workflow.

On the user's PC, do not wait for the hourly maintenance: once the stable release is published, run
`pwsh app/tools/update-now.ps1` and check that the product reached the new version. It runs the task's engine at once,
forced past its hourly check (after the end of a run already at work), waits for it, prints each product's row and returns the engine's exit code. It starts the
engine through WMI because a child of the packaged Claude app inherits its redirected AppData, so `setup` misses the
real AI app configs, as on 16/12/2026. Exit code 0, row state `installed-in-use`: installed, conversations opened before
keep their engine until they restart, each AI app and version named in its message; `pending`, exit code 2, only for an
unattested engine, a plugin the catalogue does not supply yet, or NexusKeypad while Logi Options+ has not loaded the
installed version: its approval is the user's, by the steps in the row's message. Between releases, changes are tested from the working folder.

Claude Code and Codex read the catalog from `main`: no NexusSystem release is needed for a plugin or engine update.
A NexusSystem release (`vX.Y.Z` here) is needed only when `get-nexus.ps1` or the maintenance engine
(`app/src/Nexus.Maintenance`, `Nexus.Core`) changes, or a shared product workflow (`product-dev-release.yml`,
`product-promote.yml`: the products pin them by the release's commit SHA, then move to it in their `release.yml`,
NexusWindows' `release-assets.yml`): raise the version, add its
`CHANGELOG.md` section, push `main`, wait for its checks, then push the tag `vX.Y.Z` alone
(`pwsh app/tools/check-catalog.ps1 && git tag vX.Y.Z origin/main && git push origin vX.Y.Z`: a tag whose catalogs miss a
product's newest stable release is refused by `pack` and lost, as v1.12.5, v1.12.8 and v1.12.28 were; pin first);
the [`release`](.github/workflows/release.yml) workflow publishes it with its files. Before publishing anything it
builds the engines, then runs the full installation on a clean Windows runner from the tagged commit with those very
engines ([`pack`](.github/workflows/pack.yml): every product installed, every declared server reached, a second run
green, then the installed engine started from PowerShell 7 with exactly the command line its task registered). With
`get-nexus.ps1 -MaintenanceFrom`, that task names the release being checked (`--test-catalog` the tagged checkout,
`--test-engines` the engines' folder, tests only): the engine verifies itself against that folder's `SHA256SUMS.txt`
and the catalogue's version, and checks that catalogue, Codex included, never the release already published. Its
verdict must be exit code 0, or 2 (`pending`) only for the reasons the step lists, each a fact of a clean runner: no
AI app runs, so NexusWindows has no running connection to attest it; no Chrome runs, so NexusBrowser's extension
cannot answer while its daemon runs the installed engine. Any other pending row, a failed product or a catalogue
route kept instead of maintained fails it; a red `pack` publishes nothing. Fix on `main`,
then tag the next patch version (a tag never moves). The Store app is resubmitted for its own interface or features,
and also when what it carries changes: the catalog version it installs the maintenance engine of (read from
`get-nexus.ps1` at build time) or the code it shares with that engine (`Nexus.Core`).

Releases are immutable in every product repository (Settings > General > Releases): a published release gets no file
added, replaced or removed, and its tag never moves. Every file is attached at creation, as the workflows above do;
`gh release verify vX.Y.Z -R pironjulien/<Product>` checks GitHub's release attestation.

## 4. Stores

Store reviews never block local tests or the GitHub channels.

| Store | Product | How it is published |
|---|---|---|
| MCP registry | MCP products | Automatic, at promotion (GitHub OIDC). |
| Microsoft Store | NexusSystem app | Partner Center submission by the AI (see below); the submission API needs a Microsoft Entra app the user authorizes once. |
| Microsoft Store | NexusWpp | The MSIX of its GitHub release, never a locally built one (see its `AGENTS.md`). |
| Chrome Web Store | NexusBrowser extension | Sent by the AI after every stable NexusBrowser release, without asking, never by GitHub: once the last version of the working session is out, `scripts/publish-store.ps1 -Replace` (NexusBrowser) sends the latest stable release's extension as the `cws-publisher` service account (gcloud token, no stored secret). `-Replace` puts it in place of a version still in review; one submission per session, since each one restarts Google's review. The release is done only when the script says "submitted for review" or that the store already has this version. The developer dashboard, when a step has no API, through NexusWindows. |

NexusSystem app package: `app/tools/package.ps1 -Store` refuses a modified or unpushed tree, so the submitted package is
exactly a commit anyone can rebuild. It writes it to `~\.nexus\build\NexusSystem\store<version>`, never under `%LOCALAPPDATA%` (an MSIX app such as Claude
redirects writes there into its private cache, and Partner Center received a 0-byte package). Before submitting, run
`app/tools/sandbox.ps1 -Msix <package.msix> -ExpectedSha256 <SHA256> -Version <version> -Certification -TestSignInGuest`
(native start and Windows App Certification Kit in a fresh Windows Sandbox; the Store package is unsigned, so it is
test-signed inside the guest only, and the guest turns its own Smart App Control off for it, recorded in the report,
the host's untouched), and submit only on a pass (see `app/README.md`).

Release notes: `package.ps1 -Store` writes `release-notes.en.txt` and `release-notes.fr.txt` next to the package
(`app/tools/release-notes.ps1`: the version's `[app a.b.c.d]` section of `CHANGELOG.md` and of
`app/store/release-notes.fr.md`, as plain text) and fails, before building, when either is missing, empty, over
1,500 characters or without the same entries. Never type or reuse notes in Partner Center: in each listing language
(en-US, fr-FR), replace the whole "What's new in this version" field with the matching file's content, save, then
read the field back from the saved page and check it is exactly that file's text (the previous version's notes stay
in place otherwise, as for 1.0.19.0 on 2026-11-08).

Once the Store serves the new version, julienpiron.fr still shows the previous one: the site reads the Store's version
when it is built. Finish the update by rebuilding and deploying the site (`npm run finish:production` in its repository,
without asking: the site is already online).

Prefer keyless access (GitHub OIDC with the store's identity federation) over stored secrets. Pages that Chrome
protects from extensions (Chrome Web Store dashboard) are driven through Windows UI Automation (NexusWindows) when a
step has no API; asking the user is the last resort.

## 5. Checks before saying "done"

- Wait for CI with `gh run watch <run-id> --exit-status` (it blocks and fails on a red run), in the background when the AI
  app can run a command that way, to go on working meanwhile; read runs with gh's
  own `--json … --jq`, never an external `jq` that a PC may lack. `gh run list --commit` takes the full SHA; a short
  SHA matches nothing. A waiting loop stops at its first command error instead of spinning on empty output (a CI wait
  ran blind on 08/11/2026).
- No waiting step for Microsoft Defender, before or after a release (the user's decision, 2026-12-01). If Defender
  quarantines an engine (2026-11-30: NexusRelay 1.18.1, `Trojan:Win32/Bearfoos.A!ml`, a cloud verdict minutes after
  installation), it shows in `Get-MpThreatDetection` and in the product's broken tools: fix it in the product (what
  changed in the executable) and release a new patch version, never with an exclusion.
- The product's CI and the release run are green (the promotion itself refuses a commit with a red, cancelled or
  missing check); the stable release lists the same `SHA256SUMS.txt` as the promoted development build.
- `gh workflow run pack.yml -R pironjulien/NexusSystem` installs every product on a clean Windows runner with this
  commit's maintenance engine and reaches every server each AI app declares (a NexusSystem release runs it itself and
  publishes only when it is green). Run it by hand after a product release or a catalog change.
- What a running AI session uses is checked separately from what is installed: a new session or a normal reload
  picks up a new version; maintenance never closes an AI app.
