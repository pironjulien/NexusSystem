# Pictures of every page in French and English, dark and light, on the made-up demo profile (Initialize-NexusDemoProfile):
# never the real user's data. The app's --capture mode shows its window away from the desktop, without activation,
# and this script checks that it never becomes the foreground window.
param([string]$Out = (Join-Path $PSScriptRoot '..\dist\captures'), [string]$Size = '1366x860',
      # The build to start: '' the usual one, or a NexusBuildVariant (another checkout's own folders: Directory.Build.props).
      [string]$Variant = '')
$ErrorActionPreference = 'Stop'
function Resolve-NexusCaptureOutput([string]$Path, [string]$ProjectRoot) {
    $target = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    if ($target -eq [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($Path)).TrimEnd('\')) {
        throw 'Capture output cannot be a drive root.'
    }
    $project = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
    $default = [IO.Path]::GetFullPath((Join-Path $project 'dist\captures')).TrimEnd('\')
    $protected = @([IO.Path]::GetPathRoot($target), $project, $env:USERPROFILE, $env:APPDATA, $env:LOCALAPPDATA,
                   [IO.Path]::GetTempPath(), $env:OneDrive, [Environment]::GetFolderPath('MyDocuments'))
    foreach ($directory in $protected | Where-Object { $_ }) {
        if ($target -eq [IO.Path]::GetFullPath($directory).TrimEnd('\')) { throw 'Capture output cannot be a drive, project or profile directory.' }
    }
    for ($ancestor = $target; $ancestor; $ancestor = [IO.Path]::GetDirectoryName($ancestor)) {
        if ((Test-Path -LiteralPath $ancestor) -and (Get-Item -LiteralPath $ancestor -Force).LinkType) {
            throw 'Capture output cannot traverse a symbolic link or junction.'
        }
    }
    if (Test-Path -LiteralPath (Join-Path $target '.git')) { throw 'Capture output cannot be a repository root.' }
    $marker = Join-Path $target '.nexus-captures.json'
    $pictures = @()
    if (Test-Path -LiteralPath $target) {
        if (-not (Test-Path -LiteralPath $target -PathType Container)) { throw 'Capture output must be a directory.' }
        if ($target -ne $default) {
            if (-not (Test-Path -LiteralPath $marker -PathType Leaf) -or (Get-Item -LiteralPath $marker -Force).LinkType) {
                throw 'An existing custom output needs its own .nexus-captures.json marker.'
            }
            $ownership = Get-Content -Raw -LiteralPath $marker | ConvertFrom-Json
            if ($ownership.kind -ne 'NexusApps.capture' -or $ownership.version -ne 1 -or $ownership.path -ne $target) {
                throw 'Capture output ownership marker does not match this directory.'
            }
        }
        foreach ($entry in Get-ChildItem -LiteralPath $target -Force) {
            if ($entry.Name -eq '.nexus-captures.json' -and -not $entry.PSIsContainer -and -not $entry.LinkType) { continue }
            if ($entry.PSIsContainer -or $entry.LinkType -or $entry.Name -notmatch '^(?:home|updates|(?:windows|android|browser|free|keypad|relay|wpp)(?:-here)?)-(?:fr|en)-(?:dark|light)\.png$') {
                throw 'Capture output contains foreign content; nothing was removed.'
            }
            $pictures += $entry.FullName
        }
    }
    [pscustomobject]@{ Path = $target; Marker = $marker; Pictures = $pictures }
}
function Initialize-NexusCaptureOutput([string]$Path, [string]$ProjectRoot) {
    $approved = Resolve-NexusCaptureOutput $Path $ProjectRoot
    New-Item -ItemType Directory -Path $approved.Path -Force | Out-Null
    foreach ($picture in $approved.Pictures) { Remove-Item -LiteralPath $picture -Force }
    [pscustomobject]@{ kind = 'NexusApps.capture'; version = 1; path = $approved.Path } |
        ConvertTo-Json | Set-Content -LiteralPath $approved.Marker -Encoding UTF8
    $approved.Path
}
function Assert-NexusCaptureSize([string]$Folder, [string]$Size) {
    # The size asked for is the window's content; its title bar adds a few dozen pixels to the height.
    $width, $height = $Size -split 'x' | ForEach-Object { [int]$_ }
    $wrong = foreach ($picture in Get-ChildItem -LiteralPath $Folder -Filter *.png) {
        $header = [IO.File]::ReadAllBytes($picture.FullName)[16..23]  # PNG: width then height, big-endian
        [Array]::Reverse($header)
        $h, $w = [BitConverter]::ToInt32($header, 0), [BitConverter]::ToInt32($header, 4)
        if ($w -ne $width -or $h -lt $height -or $h -gt $height + 120) { "$($picture.Name) is $w x $h" }
    }
    if ($wrong) { throw "Pictures not at the size asked for ($width x $height, plus the title bar): $($wrong -join ', '). Run the capture again." }
}
function Get-NexusPreviousVersion([version]$Version) {
    # The version just before this one, x.y.0 and x.0.0 included: always older, so that the update button shows.
    if ($Version.Build -gt 0) { "$($Version.Major).$($Version.Minor).$($Version.Build - 1)" }
    elseif ($Version.Minor -gt 0) { "$($Version.Major).$($Version.Minor - 1).0" }
    else { "$($Version.Major - 1).0.0" }
}
function Initialize-NexusDemoProfile([string]$Root) {
    # A made-up user profile for the apps' pictures (milestone reports, Store listing): the four AI apps, the products
    # declared as the native installers and this catalog leave them, a day of journal lines on everyday apps. Nothing
    # comes from a real PC; the same pictures every time (seeded per product).
    $utf8 = New-Object Text.UTF8Encoding $false
    function Write-DemoFile([string]$Relative, [string]$Text) {
        $file = Join-Path $Root $Relative
        New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null
        [IO.File]::WriteAllText($file, $Text, $utf8)
    }
    Write-DemoFile '.claude\settings.json' (@{ enabledPlugins = [ordered]@{
        'nexus-windows@nexus-plugins' = $true; 'nexus-android@nexus-plugins' = $true; 'nexus-browser@nexus-plugins' = $true
        'nexus-relay@nexus-plugins' = $true } } | ConvertTo-Json -Compress)
    # Claude Desktop as the Store app leaves it: NexusWindows and NexusBrowser added as .mcpb extensions, NexusAndroid
    # not yet (its page shows the extension step).
    Write-DemoFile 'AppData\Roaming\Claude\claude_desktop_config.json' '{"mcpServers":{}}'
    foreach ($name in 'nexus-windows-claude', 'nexus-browser') {
        Write-DemoFile "AppData\Roaming\Claude\Claude Extensions\local.mcpb.julien-piron.$name\manifest.json" (@{ name = $name } | ConvertTo-Json -Compress)
    }
    Write-DemoFile '.codex\config.toml' ((@('nexus-windows', 'nexus-android', 'nexus-browser', 'nexus-relay') |
        ForEach-Object { "[plugins.`"$_@nexus-plugins`"]`nenabled = true`n" }) -join "`n")
    foreach ($plugin in 'nexus-windows', 'nexus-android', 'nexus-browser', 'nexus-relay') {
        Write-DemoFile ".gemini\config\plugins\$plugin\plugin.json" '{}'
    }
    New-Item -ItemType Directory -Force (Join-Path $Root '.gemini\antigravity'), (Join-Path $Root 'AppData\Local\Logi\LogiPluginService\Plugins\NexusKeypad') | Out-Null
    # The state each product writes about its own version (~\.nexus\status), as the released versions do: the versions
    # this catalog pins, so that the pictures never show products months behind (the Store listing did until
    # 2026-12-28). NexusAndroid alone is one version late: the update button is part of what the pictures show.
    $pinned = @{}
    foreach ($plugin in (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\..\.claude-plugin\marketplace.json') | ConvertFrom-Json).plugins) { $pinned[$plugin.name] = $plugin.version }
    $states = [ordered]@{}
    foreach ($edition in 'claude', 'codex', 'antigravity') {
        $states["windows-$edition"] = @($pinned['nexus-windows'], $pinned['nexus-windows'], "NexusWindows $($pinned['nexus-windows']) is up to date")
    }
    $android = $pinned['nexus-android']
    $states['android'] = @((Get-NexusPreviousVersion $android), $android, "Version $android is ready: it is used at the next start of your AI app.")
    $states['browser'] = @($pinned['nexus-browser'], $pinned['nexus-browser'], $null)
    $states['relay'] = @($pinned['nexus-relay'], $pinned['nexus-relay'], "NexusRelay $($pinned['nexus-relay']) is up to date")
    # NexusWindows' engine as its installer records it: without it, the app rightly says "Needs repair". The file is a
    # text, never started: only its presence and its hash are read.
    $fingerprint = 'ab' * 32
    foreach ($file in ".nexus\nexus-windows\native\$fingerprint\NexusWindows.exe", '.nexus\nexus-windows\NexusWindows.exe') { Write-DemoFile $file 'demo' }
    $executable = Join-Path $Root ".nexus\nexus-windows\native\$fingerprint\NexusWindows.exe"
    Write-DemoFile '.nexus\nexus-windows\installation.json' ([ordered]@{ Schema = 2; Version = $pinned['nexus-windows']; NativeHash = $fingerprint
        NativeExecutable = $executable; NativeArtifacts = @{ 'NexusWindows.exe' = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash } } | ConvertTo-Json -Compress)
    foreach ($name in $states.Keys) {
        $state = $states[$name]
        Write-DemoFile ".nexus\status\$name.json" ([ordered]@{ product = $name; version = $state[0]; latest = $state[1]; state = 'idle'
            checked_at = [DateTime]::UtcNow.AddHours(-1).ToString('yyyy-MM-ddTHH:mm:ssZ'); message = $state[2] } | ConvertTo-Json -Compress)
    }
    $journals = [ordered]@{
        windows = @(40, @('notepad.exe|type', 'notepad.exe|key', 'mspaint.exe|click', 'explorer.exe|look', 'calculatorapp.exe|click', 'excel.exe|set', 'explorer.exe|launch'))
        android = @(12, @('com.android.settings|tap', 'com.google.android.calculator|tap', 'com.android.chrome|type', 'com.google.android.apps.maps|look', 'com.android.settings|scroll'))
        browser = @(20, @('example.com|navigate', 'wikipedia.org|navigate', 'wikipedia.org|click', 'example.com|fill'))
        relay = @(8, @('codex|send', 'antigravity|send', 'codex|wait_reply', 'codex|wake'))
    }
    $now = [DateTime]::UtcNow
    foreach ($product in $journals.Keys) {
        $count, $actions = $journals[$product]
        $random = New-Object Random ([int]([Text.Encoding]::UTF8.GetBytes($product) | Measure-Object -Sum).Sum)
        foreach ($agent in 'claude', 'codex', 'antigravity') {
            $lines = for ($i = 0; $i -lt $count; $i++) {
                $app, $action = $actions[$random.Next($actions.Count)] -split '\|'
                $roll = $random.Next(100)
                $issue = if ($roll -lt 80) { [string][char]0x2713 } elseif ($roll -lt 88) { '=' } elseif ($roll -lt 96) { '~' } else { [string][char]0x2717 }
                [ordered]@{ v = 1; ts = $now.AddMinutes(-$random.Next(1, 601)).ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ"); agent = $agent; outil = 'demo'
                    appel = $null; app = $app; cadre = $null; action = $action; technique = $null; issue = $issue; ms = $random.Next(40, 901)
                    premier_plan = $false; erreur = $(if ($issue -eq [string][char]0x2717) { 'element not found' } else { $null }) } | ConvertTo-Json -Compress
            }
            Write-DemoFile "AppData\Local\NexusJournal\$product\$agent\$($now.ToString('yyyy-MM')).jsonl" (($lines -join "`n") + "`n")
        }
    }
    Write-Host "demo profile in $Root"
}# Dot-source only for read-only output validation; the native captures start only when the script is executed.
if ($MyInvocation.InvocationName -eq '.') { return }
$output = Resolve-NexusCaptureOutput $Out (Split-Path $PSScriptRoot)
$Out = $output.Path
$architecture = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
$architecture = if ($architecture -eq 'ARM64') { 'ARM64' } else { 'x64' }
$exe = Get-ChildItem (Join-Path $HOME ".nexus\build\NexusSystem\Nexus.App$Variant\bin\$architecture") -Recurse -Filter NexusSystem.exe |
    Where-Object { $_.Directory.Name -eq 'publish' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
# The published app: the native code the package carries (a plain build runs the same app under the .NET JIT instead).
if (-not $exe) { throw "Publish src\Nexus.App first: dotnet publish src/Nexus.App -c Release -p:Platform=$architecture -r win-$($architecture.ToLowerInvariant())" }
$Out = Initialize-NexusCaptureOutput $Out (Split-Path $PSScriptRoot)
Add-Type -MemberDefinition '[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);' -Name Foreground -Namespace NexusCapture
$changed = $false  # true when a NexusSystem window was ever the foreground one (the user may switch windows meanwhile)
$saved = @{ USERPROFILE = $env:USERPROFILE; APPDATA = $env:APPDATA; LOCALAPPDATA = $env:LOCALAPPDATA;
            CODEX_HOME = $env:CODEX_HOME; NEXUS_JOURNAL_HOME = $env:NEXUS_JOURNAL_HOME }
$runs = @()
try {
    # The four runs at once, each on a demo profile of its own (WebView2 keeps one language per data folder).
    foreach ($name in @('fr dark', 'en dark', 'fr light', 'en light')) {
        $lang, $theme = $name -split ' '
        $demo = Join-Path ([IO.Path]::GetTempPath()) ('nexus-demo-' + [guid]::NewGuid().ToString('N'))
        $run = [pscustomobject]@{ Name = $name; Demo = $demo; Process = $null }
        $runs += $run
        Initialize-NexusDemoProfile $demo
        $env:USERPROFILE = $demo; $env:APPDATA = "$demo\AppData\Roaming"; $env:LOCALAPPDATA = "$demo\AppData\Local"
        $env:CODEX_HOME = "$demo\.codex"; $env:NEXUS_JOURNAL_HOME = "$demo\AppData\Local\NexusJournal"
        $run.Process = Start-Process $exe.FullName -ArgumentList "--capture `"$Out`" --size $Size --lang $lang --theme $theme" -PassThru
        $null = $run.Process.Handle  # keeps the exit code readable once it has exited
        foreach ($variable in $saved.Keys) { Set-Item "Env:$variable" $saved[$variable] }
    }
    # The app waits 4 s before each picture: home, Updates, and two per product (its page, then "On this PC"), plus
    # 60 s for the start and WebView2. A fixed 90 s stopped fitting once the catalog reached nine products.
    $products = @((Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\..\products.json') | ConvertFrom-Json).products).Count
    $deadline = (Get-Date).AddSeconds(4 * (2 + 2 * $products) + 60)
    while (($open = @($runs | Where-Object { -not $_.Process.HasExited })) -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 250
        $owner = 0
        [void][NexusCapture.Foreground]::GetWindowThreadProcessId([NexusCapture.Foreground]::GetForegroundWindow(), [ref]$owner)
        if ($owner -in $runs.Process.Id) { $changed = $true }
    }
    if ($open) { throw "capture $($open.Name -join ', ') did not finish" }
    $failed = @($runs | Where-Object { $_.Process.ExitCode })
    if ($failed) { throw "capture $(($failed | ForEach-Object { "$($_.Name) ($($_.Process.ExitCode))" }) -join ', ') failed" }
} finally {
    foreach ($variable in $saved.Keys) { Set-Item "Env:$variable" $saved[$variable] }
    foreach ($run in $runs) {
        if ($run.Process -and -not $run.Process.HasExited) { $run.Process.Kill() }
        Remove-Item $run.Demo -Recurse -Force -ErrorAction SilentlyContinue
    }
}
if ($changed) { throw 'A NexusSystem window took the foreground during the capture.' }
# Only a size asked for: Windows keeps the default window within a small screen (the CI runners'), which is fine there.
if ($PSBoundParameters.ContainsKey('Size')) { Assert-NexusCaptureSize $Out $Size }
Write-Host "$((Get-ChildItem -LiteralPath $Out -Filter *.png).Count) pictures in $Out, foreground never taken"
