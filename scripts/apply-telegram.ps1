# @vicinae.schemaVersion 1
# @vicinae.title apply-telegram
param()
Add-Type -AssemblyName System.IO.Compression.FileSystem

$outDir  = "C:\Users\Asus\.config\matugen\out\telegram"
$colors  = Join-Path $outDir "colors.tdesktop-theme"
$zipPath = Join-Path $outDir "dch.tdesktop-theme"
$stage   = Join-Path $outDir "stage"

if (-not (Test-Path $colors)) { exit 1 }

# 1. Drop inline and full-line comments, and collapse 8-digit hex to 6-digit.
$raw = Get-Content $colors | ForEach-Object {
  ($_ -replace ';\s*//.*$', ';') -replace '#([0-9a-fA-F]{6})[0-9a-fA-F]{2}\b', '#$1'
} | Where-Object { $_.Trim() -ne "" -and -not $_.Trim().StartsWith("//") }

# 2. Split into key/value pairs.
$pairs = @()
$rawMap = @{}
foreach ($line in $raw) {
  if ($line -match '^\s*([A-Za-z0-9_]+):\s*([^;]+);\s*$') {
    $k = $Matches[1]; $v = $Matches[2].Trim()
    $pairs += [pscustomobject]@{ Key = $k; Value = $v }
    $rawMap[$k] = $v
  }
}

# 3. Telegram accepts only hex values; resolve aliases like `titleBg`.
function Resolve-Color($name, $depth) {
  if ($depth -gt 10) { return $null }
  $v = $rawMap[$name]
  if ($null -eq $v) { return $null }
  if ($v -match '^#[0-9a-fA-F]{6}$') { return $v }
  return Resolve-Color $v ($depth + 1)
}

$clean = foreach ($p in $pairs) {
  $hex = Resolve-Color $p.Key 0
  if ($hex) { "$($p.Key): $hex;" }
}

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null
Set-Content -Path (Join-Path $stage "colors.tdesktop-theme") -Value $clean -Encoding utf8

if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zipPath)
Remove-Item $stage -Recurse -Force
