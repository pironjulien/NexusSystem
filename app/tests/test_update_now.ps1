# tools/update-now.ps1 against a made-up task, engine and profile: the real task, engine and receipt are never touched.
$ErrorActionPreference = 'Stop'
$tool = Join-Path $PSScriptRoot '..\tools\update-now.ps1'
function Assert-Update([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

$work = Join-Path ([IO.Path]::GetTempPath()) ('nexus update now ' + [guid]::NewGuid().ToString('N'))
$status = Join-Path $work '.nexus\status'
$null = New-Item -ItemType Directory -Force $status
$receipt = Join-Path $status 'nexussystem-update.json'
$engine = Join-Path $work 'engine.cmd'
# The engine's stand-in: slow enough to be waited for, it records its arguments and what it inherited, then its receipt.
function Write-Engine([string]$State, [int]$Code) {
    $write = if ($State) { "@copy /y `"%~dp0$State.json`" `"$receipt`" >nul`r`n" }
    Set-Content -LiteralPath $engine -Encoding ascii -Value "@ping -n 3 127.0.0.1 >nul`r`n@echo %* [%NEXUS_UPDATE_PROBE%]>`"%~dp0started.txt`"`r`n$write@exit $Code"
}
foreach ($state in 'pending', 'checking') {
    @{ state = $state; managerVersion = '9.9.9'; message = 'fixture run'; products = @(@{ key = 'relay'; state = $state; installedVersion = '1.2.3'; publishedVersion = '1.2.4'; message = 'fixture row' }) } |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $work "$state.json")
}
function Get-ScheduledTask([string]$TaskName) {
    if ($TaskName -ne 'NexusSystem Update') { throw "Unexpected task: $TaskName" }
    [pscustomobject]@{ Actions = @([pscustomobject]@{ Execute = $engine; Arguments = '--current' }) }
}
$userProfile = $env:USERPROFILE
$runs = [Collections.Generic.List[Diagnostics.Process]]::new()
try {
    $env:USERPROFILE = $work
    $env:NEXUS_UPDATE_PROBE = 'inherited'
    Set-Content -LiteralPath $receipt -Value '{"state":"success","managerVersion":"0.0.1","products":[]}'

    # Waited for, forced with the task's own arguments, nothing inherited from this process, its receipt and exit code.
    Write-Engine 'pending' 2
    $output = & $tool 6>&1 | Out-String
    Assert-Update ($LASTEXITCODE -eq 2) "The engine's exit code must be returned: $LASTEXITCODE`n$output"
    $started = (Get-Content -Raw (Join-Path $work 'started.txt')).Trim()
    Assert-Update ($started -eq '--current --force []') "Wrong start, or the caller's environment was inherited: $started"
    Assert-Update ($output -match 'relay: pending, installed 1\.2\.3, published 1\.2\.4\. fixture row' -and $output -match 'NexusSystem 9\.9\.9: pending, exit code 2') "Wrong report:`n$output"

    # Another check holds the lock: neither the previous receipt nor the one still being written is given as this run's.
    foreach ($state in '', 'checking') {
        Write-Engine $state 2
        $output = & $tool 6>&1 | Out-String
        Assert-Update ($LASTEXITCODE -eq 2 -and $output -match 'no receipt of its own' -and $output -notmatch 'relay:') "Another run's receipt was reported ('$state', exit code $LASTEXITCODE):`n$output"
    }

    # A run already at work is waited for, its lock held as the engine holds it; a second one that slipped in, too.
    $maintenance = Join-Path $work '.nexus\nexussystem\maintenance'
    $null = New-Item -ItemType Directory -Force $maintenance
    $lock = Join-Path $maintenance 'maintenance.lock'
    $runner = Join-Path $work 'NexusMaintenance.exe'
    Copy-Item (Join-Path $env:SystemRoot 'System32\PING.EXE') $runner
    function Invoke-Run([int]$Seconds) { $run = Start-Process $runner "-n $($Seconds + 1) 127.0.0.1" -WindowStyle Hidden -PassThru; $null = $run.Handle; $runs.Add($run); $run }
    function Get-Holder($Process, [datetime]$At) { @{ engine = '9.9.9'; pid = $Process.Id; mode = 'hourly'; startedAt = $At.ToUniversalTime().ToString('O') } | ConvertTo-Json -Compress }
    $first = Invoke-Run 5
    $gate = [IO.FileStream]::new($lock, 'Create', 'ReadWrite', 'Read')
    try {
        $gate.Write([Text.Encoding]::UTF8.GetBytes((Get-Holder $first (Get-Date))))
        $gate.Flush()
        Set-Content -LiteralPath $receipt -Value '{"state":"success","products":[]}'
        Write-Engine 'pending' 2
        $output = & $tool 6>&1 | Out-String
    } finally { $gate.Dispose() }
    Assert-Update ($output -match "process $($first.Id)" -and $output -match 'relay: pending') "The run at work was not waited for:`n$output"
    Assert-Update ((Get-Item (Join-Path $work 'started.txt')).LastWriteTime -ge $first.ExitTime.AddSeconds(1)) 'The engine was started during the run at work.'

    Remove-Item -LiteralPath $lock
    Set-Content -LiteralPath $receipt -Value '{"state":"success","products":[]}'
    $second = Invoke-Run 8
    Set-Content -LiteralPath (Join-Path $work 'slipped.json') -Value (Get-Holder $second (Get-Date))
    # Refused the first time by the run that slipped in, then its own receipt.
    Set-Content -LiteralPath $engine -Encoding ascii -Value "@if exist `"%~dp0slipped.json`" (move /y `"%~dp0slipped.json`" `"$lock`" >nul & ping -n 3 127.0.0.1 >nul & exit 2)`r`n@ping -n 3 127.0.0.1 >nul`r`n@copy /y `"%~dp0pending.json`" `"$receipt`" >nul`r`n@exit 2"
    $output = & $tool 6>&1 | Out-String
    Assert-Update ($second.HasExited -and $output -match "process $($second.Id)" -and $output -match 'relay: pending') "The run that slipped in was not waited for:`n$output"

    # A name left by a dead run whose number another process took, or a process that is not the engine: nothing to wait for.
    $later = Invoke-Run 60
    Write-Engine 'pending' 2
    foreach ($left in (Get-Holder $later (Get-Date).AddHours(-1)), (Get-Holder (Get-Process -Id $PID) (Get-Date))) {
        Set-Content -LiteralPath $lock -Value $left
        Set-Content -LiteralPath $receipt -Value '{"state":"success","products":[]}'
        $output = & $tool 6>&1 | Out-String
        Assert-Update ($output -notmatch 'waiting for its end' -and $output -match 'relay: pending') "A process that is not the run at work was waited for:`n$output"
    }
    Remove-Item -LiteralPath $lock

    # An installed version proves nothing of the service at work: it says its own, and a late one is never a success.
    $specs = Join-Path $work '.nexus\daemons\specs'
    $null = New-Item -ItemType Directory -Force $specs
    $probe = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0); $probe.Start(); $port = $probe.LocalEndpoint.Port; $probe.Stop()
    Set-Content -LiteralPath (Join-Path $specs 'nexus-relay.json') -Value "{`"port`":$port}"
    $env:NEXUS_UPDATE_WAIT = '4'
    Write-Engine 'pending' 0
    foreach ($case in @('1.2.3', 0, 'the service at work answers 1\.2\.3'), @('1.2.2', 2, 'is still 1\.2\.2, installed 1\.2\.3'), @('', 2, 'does not answer')) {
        $version = $case[0]
        $server = if ($version) {
            Start-ThreadJob {
                $web = [Net.HttpListener]::new(); $web.Prefixes.Add("http://127.0.0.1:$using:port/"); $web.Start()
                try { while ($true) { $next = $web.GetContextAsync(); while (-not $next.Wait(200)) { }; $bytes = [Text.Encoding]::UTF8.GetBytes("{`"version`":`"$using:version`"}"); $next.Result.Response.ContentType = 'application/json'; $next.Result.Response.Close($bytes, $false) } } finally { $web.Close() }
            }
        }
        try {
            Set-Content -LiteralPath $receipt -Value '{"state":"success","products":[]}'
            $output = & $tool 6>&1 | Out-String
        } finally { if ($server) { $server | Remove-Job -Force } }
        Assert-Update ($LASTEXITCODE -eq $case[1] -and $output -match $case[2]) "The service at work was not reported ('$($case[0])', exit code $LASTEXITCODE):`n$output"
    }
    Remove-Item -LiteralPath (Join-Path $specs 'nexus-relay.json')

    # No receipt is never a success.
    Write-Engine '' 0
    $output = & $tool 6>&1 | Out-String
    Assert-Update ($LASTEXITCODE -eq 1) "An engine that left no receipt was reported as done:`n$output"
} finally {
    $env:USERPROFILE = $userProfile
    $env:NEXUS_UPDATE_PROBE = $env:NEXUS_UPDATE_WAIT = $null
    foreach ($run in $runs) { if (-not $run.HasExited) { $run.Kill(); $run.WaitForExit() } }
    Remove-Item -LiteralPath $work -Recurse -Force
}
'OK update now: started outside this process, waited for after any run at work, its own receipt and exit code only'
exit 0
