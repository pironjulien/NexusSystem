# On the user's PC, right after a stable release: the maintenance engine of the "NexusSystem Update" task, run now and
# forced past its hourly check, then its receipt. The exit code is the engine's: 0 done, 2 pending, 1 failed.
#   pwsh app/tools/update-now.ps1
# The engine is started through WMI, never as a child: a child of a packaged app (Claude from the Store) inherits its
# redirected AppData, and the setup then misses the real AI app configurations (2026-12-16).
$ErrorActionPreference = 'Stop'
$receipt = Join-Path $env:USERPROFILE '.nexus\status\nexussystem-update.json'
function Read-Receipt { if (Test-Path -LiteralPath $receipt) { Get-Content -Raw -LiteralPath $receipt } }

$action = @((Get-ScheduledTask 'NexusSystem Update').Actions)[0]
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
if ($after -eq $before -or $run.state -eq 'checking') {
    Write-Host "The engine (exit code $code) left no receipt of its own: another check is running, or it stopped early. See ~\.nexus\nexussystem\maintenance\history.jsonl, then run this again."
    exit $(if ($code) { $code } else { 1 })
}
foreach ($product in $run.products) { "$($product.key): $($product.state), installed $($product.installedVersion), published $($product.publishedVersion). $($product.message)" }
"NexusSystem $($run.managerVersion): $($run.state), exit code $code. $($run.message)"
exit $code
