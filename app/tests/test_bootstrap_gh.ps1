# get-nexus.ps1's check of the engine it downloaded, with a made-up release and a made-up gh: nothing is downloaded or
# started. gh installed but not signed in (exit code 4) once stopped the installation (fixed in 264355a, never tested).
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidOverwritingBuiltInCmdlets', '', Justification = 'The made-up network and gh replace the real ones, in this process only')]
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseDeclaredVarsMoreThanAssignments', '', Justification = 'Read by the functions taken from get-nexus.ps1')]
param()
$ErrorActionPreference = 'Stop'
$script = (Resolve-Path (Join-Path $PSScriptRoot '..\..\get-nexus.ps1')).Path
$work = Join-Path ([IO.Path]::GetTempPath()) ('nexus bootstrap gh ' + [guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Force $work

# The script's own functions, without running it.
$syntax = [Management.Automation.Language.Parser]::ParseFile($script, [ref]$null, [ref]$null)
foreach ($name in 'Get-NexusMaintenanceEngineName', 'Get-ExpectedSha256', 'Save-NexusEngine') {
    $function = $syntax.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $name }, $true)
    if (-not $function) { throw "$name is no longer in get-nexus.ps1" }
    . ([scriptblock]::Create($function.Extent.Text))
}
$NexusMaintenanceVersion = '9.9.9'
$MaintenanceFrom = ''
$published = 'made-up engine'

function Invoke-WebRequest([switch]$UseBasicParsing, [string]$Uri, [int]$TimeoutSec, [string]$OutFile) {
    if (-not $Uri.StartsWith('https://github.com/pironjulien/NexusSystem/releases/download/v9.9.9/')) { throw "Unexpected address: $Uri ($UseBasicParsing, $TimeoutSec)" }
    if ($OutFile) { [IO.File]::WriteAllText($OutFile, $script:served); return }
    $sha = [Security.Cryptography.SHA256]::Create()
    $hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($script:published))).Replace('-', '')
    [pscustomobject]@{ Content = "$hash  $(Get-NexusMaintenanceEngineName)`n" }
}
function Get-Command([string]$Name) {
    if ($Name -ne 'gh.exe') { throw "Unexpected command: $Name" }
    if ($script:gh) { [pscustomobject]@{ Source = $script:gh } }
}
function Test-Engine([object]$GhCode, [string]$Served = $script:published) {
    # The message of the refusal, or '' when the engine was accepted.
    $script:served = $Served
    $script:gh = $null
    $calls = Join-Path $work 'calls.txt'
    Set-Content -LiteralPath $calls -Value '' -Encoding ascii
    if ($null -ne $GhCode) {
        $script:gh = Join-Path $work 'gh.cmd'
        Set-Content -LiteralPath $script:gh -Encoding ascii -Value "@echo %*>`"%~dp0calls.txt`"`r`n@echo gh says %1 1>&2`r`n@exit /b $GhCode"
    }
    $refusal = ''
    try { $file = Save-NexusEngine $work } catch { $refusal = $_.Exception.Message }
    if (-not $refusal -and [IO.File]::ReadAllText($file) -ne $published) { throw 'Accepted, but not the published engine' }
    $asked = [IO.File]::ReadAllText($calls)
    if ($null -ne $GhCode -and $Served -eq $published -and $asked -notmatch 'attestation verify .*--source-ref "?refs/tags/v9\.9\.9') { throw "gh was not asked about this release: $asked" }
    return $refusal
}
function Assert-Bootstrap([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

try {
    $refusal = Test-Engine $null
    Assert-Bootstrap ($refusal -eq '') "Refused without gh: $refusal"
    $refusal = Test-Engine 0
    Assert-Bootstrap ($refusal -eq '') "Refused although gh confirmed it: $refusal"
    $refusal = Test-Engine 4
    Assert-Bootstrap ($refusal -eq '') "Refused because gh is not signed in: $refusal"
    $refusal = Test-Engine 1
    Assert-Bootstrap ($refusal -match 'Build provenance failed .*exit code 1') "A failed provenance check was not refused: '$refusal'"
    # The checksum counts whatever gh says.
    foreach ($code in $null, 0, 4) {
        $refusal = Test-Engine $code 'tampered'
        Assert-Bootstrap ($refusal -match 'SHA-256 mismatch') "A tampered engine was not refused (gh: $code): '$refusal'"
    }
    Write-Host 'PASS bootstrap and gh'
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
