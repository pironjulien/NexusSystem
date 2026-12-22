# Old reports of sandbox.ps1. Each run keeps a report folder with a copy of its package (more than 100 MB): never removed,
# 22 of them held 2.2 GB on 2026-12-22. sandbox.ps1 calls this before it creates its own report.

# The default report folders (sandbox-<32 hex digits>) beyond the newest ones. One less than a day old is never selected,
# another run may still be writing it; nor is a folder named by hand (-Report).
function Select-NexusSandboxOldReport([string]$Root, [datetime]$Now, [int]$Keep = 3) {
    if (-not (Test-Path -LiteralPath $Root -PathType Container)) { return }
    Get-ChildItem -LiteralPath $Root -Directory |
        Where-Object { $_.Name -match '^sandbox-[0-9a-f]{32}$' } |
        Sort-Object LastWriteTime -Descending | Select-Object -Skip $Keep |
        Where-Object { $_.LastWriteTime -lt $Now.AddDays(-1) }
}

# They go to the Recycle Bin through the Nexus workstation's own tool (~\.nexus\poste\courant names it), which really
# recycles or keeps the folder and says so. Without it, or when it refuses, the reports stay, with a warning: tidying up
# never fails a Sandbox test and never deletes for good.
function Limit-NexusSandboxReport([string]$Root, [string]$Pointer = (Join-Path $HOME '.nexus\poste\courant')) {
    $old = @(Select-NexusSandboxOldReport $Root (Get-Date))
    if (-not $old) { return }
    $tool = if (Test-Path -LiteralPath $Pointer -PathType Leaf) { "$(Get-Content -Raw -LiteralPath $Pointer)".Trim() }
    if (-not $tool -or -not (Test-Path -LiteralPath $tool -PathType Leaf)) {
        Write-Warning "$($old.Count) old Sandbox report(s) kept in $($Root): no Recycle Bin tool on this PC."
        return
    }
    foreach ($report in $old) {
        # A windowless program: PowerShell only waits for it when its output is read.
        $output = try { & $tool corbeille $report.FullName 2>&1 | Out-String } catch { $_.Exception.Message }
        if (Test-Path -LiteralPath $report.FullName) { Write-Warning "Old Sandbox report kept: $($report.FullName). $("$output".Trim())" }
    }
}
