# Fails (exit code 1) when a product has a stable release that the catalogs do not pin yet: the step "pin the stable
# plugin in both catalogs" of RELEASING.md was forgotten (14/12: four releases stayed out of Claude Code's and Codex's
# catalog for hours). Run by the catalog workflow at every push and every hour, and by hand. The fix it names is
# app/tools/pin-plugin.ps1. Reads only public release data (gh, or GITHUB_TOKEN in CI).
param(
    # Test seam: product repository name -> latest stable tag, instead of asking GitHub.
    [hashtable]$Latest
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent

function Get-CatalogPin([string]$Relative) {
    $market = Get-Content -LiteralPath (Join-Path $repository $Relative) -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    foreach ($entry in $market.plugins) {
        $source = $entry.source
        if ($source -isnot [System.Collections.IDictionary] -or $source.url -notmatch '^https://github\.com/pironjulien/([^/]+?)(\.git)?$') { continue }
        [pscustomobject]@{ Catalog = $Relative; Name = $entry.name; Product = $Matches[1]; Ref = $source.ref; Folder = $source.path }
    }
}

function Get-Version([string]$Tag) {
    if ($Tag -match '^v(\d+\.\d+\.\d+)$') { [version]$Matches[1] } else { $null }
}

$pins = @(Get-CatalogPin '.claude-plugin/marketplace.json') + @(Get-CatalogPin '.agents/plugins/marketplace.json')
$late = @()
foreach ($product in ($pins.Product | Sort-Object -Unique)) {
    $tag = if ($Latest) { $Latest[$product] } else { gh api "repos/pironjulien/$product/releases/latest" --jq '.tag_name' 2>$null }
    if ($LASTEXITCODE -and -not $Latest) { Write-Output "$product : latest release unreadable (gh exit $LASTEXITCODE)"; exit 2 }
    $published = Get-Version $tag
    if (-not $published) { continue }
    foreach ($pin in $pins | Where-Object Product -eq $product) {
        $pinned = Get-Version $pin.Ref
        if (-not $pinned -or $pinned -lt $published) {
            $late += "$($pin.Name) in $($pin.Catalog): pinned $($pin.Ref), released $tag -> pwsh app/tools/pin-plugin.ps1 -Name $($pin.Name) -Product $product -Tag $tag$(if ($pin.Folder -and $pin.Folder -ne 'plugin') { " -Path $($pin.Folder)" })"
        }
    }
}
if ($late.Count) {
    Write-Output 'Catalog behind the published releases (RELEASING.md, "pin the stable plugin in both catalogs"):'
    $late | Sort-Object -Unique | ForEach-Object { Write-Output "  $_" }
    exit 1
}
Write-Output "Catalog up to date: $(($pins.Product | Sort-Object -Unique).Count) products checked."
exit 0
