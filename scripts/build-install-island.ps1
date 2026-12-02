<#
.SYNOPSIS
    Compile and install the local Dynamic Island fork (dynamic-island-edge).

.DESCRIPTION
    Builds windhawk-mods/dynamic-island-edge.wh.cpp with Windhawk's bundled clang
    for 64 and 32 bit, drops the DLLs into AppData/Engine/Mods/{64,32}, updates
    local@dynamic-island-edge.ini in place (UTF-16LE, only LibraryFileName,
    Version and SettingsChangeTime change, every user setting is kept), and syncs
    the source to AppData/ModsSource so the Windhawk UI compiles the same code.

    Old DLLs are never deleted. Restart Windhawk (or -Restart) to load the new
    build; the tool mod host process picks it up on relaunch.

.EXAMPLE
    pwsh -NoProfile -File ~/.config/scripts/build-install-island.ps1
    pwsh -NoProfile -File ~/.config/scripts/build-install-island.ps1 -Restart
#>
[CmdletBinding()]
param(
    [switch]$Restart
)

$ErrorActionPreference = 'Stop'

$wh = Join-Path $env:USERPROFILE '.config\Windhawk'
if (-not (Test-Path "$wh\windhawk.exe")) { throw "Windhawk install not found: $wh" }
$src = Join-Path $env:USERPROFILE '.config\windhawk-mods\dynamic-island-edge.wh.cpp'
if (-not (Test-Path $src)) { throw "Mod source not found: $src" }

$modsRoot = Join-Path $wh 'AppData\Engine\Mods'
$localIni = Join-Path $modsRoot 'local@dynamic-island-edge.ini'
$uiSource = Join-Path $wh 'AppData\ModsSource\local@dynamic-island-edge.wh.cpp'
$clang = Join-Path $wh 'Compiler\bin\clang++.exe'
$engine = Get-ChildItem (Join-Path $wh 'Engine') -Directory |
    Where-Object { $_.Name -match '^\d' } | Sort-Object Name | Select-Object -Last 1
if (-not $engine) { throw "No engine version under $wh\Engine" }

$text = Get-Content -Raw $src
$version = [regex]::Match($text, '(?m)^//\s*@version\s+(\S+)').Groups[1].Value
if (-not $version) { throw 'Missing @version in source' }
$compilerOptions = [regex]::Match($text, '(?m)^//\s*@compilerOptions\s+(.+)$').Groups[1].Value.Trim()
if (-not $compilerOptions) { throw 'Missing @compilerOptions in source' }
"mod: dynamic-island-edge $version (engine $($engine.Name))"

$targets = [ordered]@{ '64' = 'x86_64-w64-mingw32'; '32' = 'i686-w64-mingw32' }
$built = @{}
foreach ($arch in $targets.Keys) {
    $dllName = "local@dynamic-island-edge_${version}_$((Get-Random -Minimum 100000 -Maximum 999999)).dll"
    $outPath = Join-Path $modsRoot "$arch\$dllName"
    $argList = @(
        '-std=c++23', '-O2', '-shared', '-DUNICODE', '-D_UNICODE'
        '-DWINVER=0x0A00', '-D_WIN32_WINNT=0x0A00', '-D_WIN32_IE=0x0A00', '-DNTDDI_VERSION=0x0A000008'
        '-D__USE_MINGW_ANSI_STDIO=0', '-DWH_MOD'
        '-DWH_MOD_ID=L"dynamic-island-edge"', "-DWH_MOD_VERSION=L`"$version`""
        (Join-Path $engine.FullName "$arch\windhawk.lib")
        '-x', 'c++', $src, '-include', 'windhawk_api.h', '-target', $targets[$arch]
        '-Wl,--export-all-symbols', '-o', $outPath
    )
    $argList += $compilerOptions -split '\s+'

    $psi = [Diagnostics.ProcessStartInfo]::new($clang)
    $psi.WorkingDirectory = (Join-Path $wh 'Compiler')
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    foreach ($a in $argList) { $psi.ArgumentList.Add($a) }
    $proc = [Diagnostics.Process]::Start($psi)
    $null = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0) { throw "compile failed for ${arch}:`n$stderr" }
    $built[$arch] = $dllName
    "compiled $arch -> $dllName"
}

# Update the ini in place, keeping every setting line untouched.
$enc = New-Object System.Text.UnicodeEncoding($false, $true)
# Strip any embedded BOM chars: GetString keeps the file BOM in the string,
# and WriteAllText adds a new preamble on top, corrupting the first line.
$iniText = [Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes($localIni)).Replace([string][char]0xFEFF, '')
$iniText = $iniText -replace '(?m)^LibraryFileName=.*$', "LibraryFileName=$($built['64'])"
$iniText = $iniText -replace '(?m)^Version=.*$', "Version=$version"
$iniText = $iniText -replace '(?m)^SettingsChangeTime=.*$', "SettingsChangeTime=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())"
[IO.File]::WriteAllText($localIni, $iniText, $enc)
# Decode back once to prove the file survived the round trip.
$check = [Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes($localIni))
if ($check -notmatch [regex]::Escape("LibraryFileName=$($built['64'])")) { throw 'ini round-trip check failed' }
"installed ini -> $($built['64'])"

Copy-Item $src $uiSource -Force
"synced source -> $uiSource"

if ($Restart) {
    Get-CimInstance Win32_Process -Filter "Name='windhawk.exe'" |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 3
    Start-Process -FilePath (Join-Path $wh 'windhawk.exe') -ArgumentList '-tray-only' -WindowStyle Hidden
    "windhawk restarted"
} else {
    "done: restart Windhawk (or rerun with -Restart) to load the new DLL"
}
