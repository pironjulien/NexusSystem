# sandbox.ps1's old reports: only its own default folders, beyond the newest three and older than a day, are handed to the
# Recycle Bin tool (2026-12-22: 22 reports of about 100 MB each had piled up). Made-up folders and a stand-in tool only.
$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot '..\tools'
. (Join-Path $tools 'sandbox-reports.ps1')
function Assert-Report([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }

$work = Join-Path ([IO.Path]::GetTempPath()) ('nexus-sandbox-reports-' + [guid]::NewGuid().ToString('N'))
$root = Join-Path $work 'build'
$bin = Join-Path $work 'bin'
function Add-Report([string]$Name, [double]$AgeInDays) {
    $folder = New-Item -ItemType Directory -Force (Join-Path $root $Name)
    Set-Content -LiteralPath (Join-Path $folder.FullName 'run.wsb') -Value $Name
    $folder.LastWriteTime = (Get-Date).AddDays(-$AgeInDays)
}
function Get-Id([int]$Number) { 'sandbox-' + $Number.ToString('x32') }
function Get-Left { @(Get-ChildItem -LiteralPath $root -Directory).Name | Sort-Object }
try {
    Assert-Report (@(Select-NexusSandboxOldReport $root (Get-Date)).Count -eq 0) 'No build folder yet: nothing to do.'
    $null = New-Item -ItemType Directory $root, $bin
    # Named by hand or another build output: never touched, however old.
    $others = 'sandbox-1.0.30.0', 'store1.0.36.0', 'Nexus.App'
    foreach ($name in $others) { Add-Report $name 90 }
    foreach ($n in 1..6) { Add-Report (Get-Id $n) (10 * $n) }
    $all = Get-Left

    # No tool, then a tool that refuses: everything stays, with a warning and no error.
    $pointer = Join-Path $work 'courant'
    $warnings = Limit-NexusSandboxReport $root $pointer 3>&1
    Assert-Report ("$warnings" -like '3 old Sandbox report(s) kept*') "Without the tool, the reports kept must be told: $warnings"
    $tool = Join-Path $work 'tool.cmd'
    Set-Content -LiteralPath $tool -Value '@echo refused & exit /b 1' -Encoding ascii
    Set-Content -LiteralPath $pointer -Value $tool
    $warnings = @(Limit-NexusSandboxReport $root $pointer 3>&1)
    Assert-Report ($warnings.Count -eq 3 -and "$($warnings[0])" -like '*kept*refused*') "A refusal must be told with its reason: $warnings"
    Assert-Report (((Get-Left) -join ',') -eq ($all -join ',')) 'A report disappeared without the Recycle Bin tool.'

    # The tool receives the three oldest, whole; the newest three stay.
    Set-Content -LiteralPath $tool -Value "@if not `"%~1`"==`"corbeille`" exit /b 2`r`n@move `"%~2`" `"$bin`" >nul" -Encoding ascii
    $warnings = @(Limit-NexusSandboxReport $root $pointer 3>&1)
    Assert-Report ($warnings.Count -eq 0) "Unexpected warning: $warnings"
    Assert-Report (((Get-Left) -join ',') -eq ((@($others) + (1..3 | ForEach-Object { Get-Id $_ }) | Sort-Object) -join ',')) "Wrong reports left: $((Get-Left) -join ', ')"
    foreach ($n in 4..6) { Assert-Report (Test-Path -LiteralPath (Join-Path $bin "$(Get-Id $n)\run.wsb")) "Report $n was not handed to the Recycle Bin tool." }

    # Several runs the same day: another run's report may still be written.
    foreach ($n in 11..15) { Add-Report (Get-Id $n) 0.1 }
    $selected = @(Select-NexusSandboxOldReport $root (Get-Date)).Name | Sort-Object
    Assert-Report (($selected -join ',') -eq ((1..3 | ForEach-Object { Get-Id $_ }) -join ',')) "A report of the day must stay: $($selected -join ', ')"
} finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }

# sandbox.ps1 tidies up once no other Sandbox is open, before it creates its own report.
$script = Get-Content -Raw (Join-Path $tools 'sandbox.ps1')
$refusal = $script.IndexOf("throw 'Another Windows Sandbox is open", [StringComparison]::Ordinal)
$call = $script.IndexOf('Limit-NexusSandboxReport ', [StringComparison]::Ordinal)
$creation = $script.IndexOf('New-Item -ItemType Directory -Path $inputDir', [StringComparison]::Ordinal)
Assert-Report ($refusal -gt 0 -and $call -gt $refusal -and $creation -gt $call) 'sandbox.ps1 must limit its old reports between the open-Sandbox check and its own report.'
'OK sandbox reports: newest three and the last day kept, others to the Recycle Bin, kept and told without its tool'
