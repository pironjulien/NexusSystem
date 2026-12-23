# package.ps1 -Store builds only a commit that is on origin/main: a copy of the script in made-up repositories, whose
# release-notes.ps1 (the step after the check) stops it before any build.
$ErrorActionPreference = 'Stop'
$app = Split-Path $PSScriptRoot
function Assert-Source([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function Invoke-Git { git -C $clone -c user.name=fixture -c user.email=fixture@example.com -c commit.gpgsign=false -c core.hooksPath=none @args 2>&1 | Out-Null; if ($LASTEXITCODE) { throw "git $args failed" } }
function Get-Failure {
    try { & (Join-Path $clone 'app\tools\package.ps1') -Store -IdentityName Fixture -Publisher CN=Fixture -Out (Join-Path $work 'out') | Out-Null; return '' }
    catch { return $_.Exception.Message }
}

$work = Join-Path ([IO.Path]::GetTempPath()) ('nexus-package-source-' + [guid]::NewGuid().ToString('N'))
$clone = Join-Path $work 'clone'
$null = New-Item -ItemType Directory -Force (Join-Path $clone 'app\tools')
try {
    Copy-Item (Join-Path $app 'tools\package.ps1') (Join-Path $clone 'app\tools')
    Copy-Item (Join-Path $app 'Directory.Build.props') (Join-Path $clone 'app')
    Set-Content -LiteralPath (Join-Path $clone 'app\tools\release-notes.ps1') -Value "throw 'fixture: source accepted'"
    git init --quiet --bare (Join-Path $work 'origin.git')
    Invoke-Git init --quiet -b main
    Invoke-Git remote add origin (Join-Path $work 'origin.git')
    Invoke-Git add app
    Invoke-Git commit --quiet -m first
    Assert-Source ((Get-Failure) -match 'not on origin/main') "A commit never pushed must be refused: $(Get-Failure)"
    Invoke-Git push --quiet origin main
    Assert-Source ((Get-Failure) -eq 'fixture: source accepted') "A clean, pushed commit must be accepted: $(Get-Failure)"

    # A file never added counts too: the build would take it.
    $extra = Join-Path $clone 'app\extra.cs'
    Set-Content -LiteralPath $extra -Value 'fixture'
    Assert-Source ((Get-Failure) -match '(?s)never a modified tree.*extra\.cs') "A modified tree must be refused, naming the file: $(Get-Failure)"
    Invoke-Git add app/extra.cs
    Invoke-Git commit --quiet -m second
    Assert-Source ((Get-Failure) -match 'not on origin/main') "An unpushed commit must be refused: $(Get-Failure)"
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
'OK package source: only a clean commit of origin/main becomes a Store package'
exit 0
