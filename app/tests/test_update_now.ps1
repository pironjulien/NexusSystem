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

    # No receipt is never a success.
    Write-Engine '' 0
    $output = & $tool 6>&1 | Out-String
    Assert-Update ($LASTEXITCODE -eq 1) "An engine that left no receipt was reported as done:`n$output"
} finally {
    $env:USERPROFILE = $userProfile
    $env:NEXUS_UPDATE_PROBE = $null
    Remove-Item -LiteralPath $work -Recurse -Force
}
'OK update now: started outside this process, waited for, its own receipt and exit code only'
exit 0
