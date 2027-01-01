# On the user's PC, right after a stable release: the maintenance engine of the "NexusSystem Update" task, run now and
# forced past its hourly check, then its receipt. The exit code is the engine's: 0 done, 2 pending, 1 failed.
#   pwsh app/tools/update-now.ps1
# A maintenance run already at work is waited for first: the engine refuses to start during another run.
# The engine is started through WMI, never as a child: a child of a packaged app (Claude from the Store) inherits its
# redirected AppData, and the setup then misses the real AI app configurations (2026-12-16).
$ErrorActionPreference = 'Stop'
$receipt = Join-Path $env:USERPROFILE '.nexus\status\nexussystem-update.json'
function Read-Receipt { if (Test-Path -LiteralPath $receipt) { Get-Content -Raw -LiteralPath $receipt } }
# The live run that maintenance.lock names, if any. A run started before it wrote its name there: a later process reuses its number.
function Get-CurrentRun {
    try {
        $stream = [IO.FileStream]::new((Join-Path $env:USERPROFILE '.nexus\nexussystem\maintenance\maintenance.lock'), 'Open', 'Read', 'ReadWrite')
        try { $holder = [IO.StreamReader]::new($stream).ReadToEnd() | ConvertFrom-Json } finally { $stream.Dispose() }
        $process = Get-Process -Id $holder.pid -ErrorAction Stop
        if ($process.ProcessName -eq 'NexusMaintenance' -and $process.StartTime.ToUniversalTime() -le ([datetime]$holder.startedAt).ToUniversalTime()) { $process }
    } catch { $null = $_ }  # no lock, an empty one or a process that is gone: no run to wait for
}

$action = @((Get-ScheduledTask 'NexusSystem Update').Actions)[0]
foreach ($attempt in 1, 2) {
    if ($current = Get-CurrentRun) {
        Write-Host "A maintenance run is at work (process $($current.Id)): waiting for its end."
        if (-not $current.WaitForExit(30 * 60 * 1000)) {
            Write-Host 'It is still running after 30 minutes: nothing was started. Run this again later.'
            exit 2
        }
    }
    $before = Read-Receipt
    $created = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{
        CommandLine = "`"$($action.Execute.Trim('"'))`" $($action.Arguments) --force"
        ProcessStartupInformation = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ ShowWindow = [uint16]0 }
    }
    if ($created.ReturnValue) { throw "The maintenance engine did not start (Win32_Process.Create: $($created.ReturnValue))." }
    $engine = Get-Process -Id $created.ProcessId
    $null = $engine.Handle  # opened while it runs: the exit code stays readable afterwards
    $engine.WaitForExit()
    $code = $engine.ExitCode

    $after = Read-Receipt
    $run = if ($after) { $after | ConvertFrom-Json }
    $own = $after -ne $before -and $run.state -ne 'checking'
    # Another run took the lock in between: waited for in its turn, once.
    if ($own -or -not (Get-CurrentRun)) { break }
}
if (-not $own) {
    Write-Host "The engine (exit code $code) left no receipt of its own: another check is running, or it stopped early. See ~\.nexus\nexussystem\maintenance\history.jsonl, then run this again."
    exit $(if ($code) { $code } else { 1 })
}
foreach ($product in $run.products) { "$($product.key): $($product.state), installed $($product.installedVersion), published $($product.publishedVersion). $($product.message)" }
"NexusSystem $($run.managerVersion): $($run.state), exit code $code. $($run.message)"
exit $code
