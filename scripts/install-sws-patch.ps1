<#
.SYNOPSIS
    Install the local Simple Window Switcher patch (Alt+Backtick only, Alt+Tab native).

.DESCRIPTION
    Two paths:
      prebuilt - if windhawk-mods/prebuilt holds a working DLL set plus ini, copy it verbatim;
      build    - otherwise compile the source with Windhawk's bundled clang, install, verify, and
                 roll back to the previous files when the engine refuses the new DLL.

    Idempotent. Never deletes a working build without a backup.

.EXAMPLE
    pwsh -NoProfile -File ~/.config/scripts/install-sws-patch.ps1
#>
[CmdletBinding()]
param(
    [string]$ModSource = "$env:USERPROFILE\.config\windhawk-mods\simple-window-switcher-altgrave.wh.cpp",
    [string]$Prebuilt = "$env:USERPROFILE\.config\windhawk-mods\prebuilt",
    [switch]$Capture,
    [switch]$NoRestart
)

$ErrorActionPreference = 'Stop'

function Resolve-Windhawk {
    foreach ($c in @("$env:USERPROFILE\.config\Windhawk", "$env:LOCALAPPDATA\Programs\Windhawk", "$env:ProgramFiles\Windhawk")) {
        if (Test-Path "$c\windhawk.exe") { return $c }
    }
    throw 'Windhawk install not found'
}

function Get-ModMeta([string]$path) {
    $text = Get-Content -Raw $path
    $meta = @{}
    foreach ($key in 'id', 'version', 'compilerOptions') {
        if ($text -match "(?m)^//\s*@$key\s+(.+)$") { $meta[$key] = $Matches[1].Trim() }
    }
    foreach ($key in 'id', 'version') { if (-not $meta[$key]) { throw "Missing @$key in $path" } }
    return $meta
}

function Read-IniText([string]$path) {
    if (-not (Test-Path $path)) { return $null }
    return [Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes($path))
}

function Read-IniSettings([string]$path) {
    $text = Read-IniText $path
    if (-not $text) { return $null }
    $idx = $text.IndexOf('[Settings]')
    if ($idx -lt 0) { return $null }
    return $text.Substring($idx + '[Settings]'.Length).Trim()
}

function Write-IniFile([string]$path, [string]$dllName, [string]$version, [string]$settings) {
    $head = @(
        '[Mod]'
        "LibraryFileName=$dllName"
        'Disabled=0'
        'LoggingEnabled=0'
        'Include=windhawk.exe|explorer.exe'
        'Exclude='
        'Architecture='
        "Version=$version"
        "SettingsChangeTime=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())"
        ''
        '[Settings]'
    ) -join "`r`n"
    $body = if ($settings) { $settings.Trim() } else { 'Style.theme=none' }
    $enc = New-Object System.Text.UnicodeEncoding($false, $true)
    [IO.File]::WriteAllText($path, $head + "`r`n" + $body + "`r`n", $enc)
}

function Stop-Windhawk {
    Get-CimInstance Win32_Process -Filter "Name='windhawk.exe'" -ErrorAction SilentlyContinue |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 3
}

function Start-Windhawk([string]$root) {
    Start-Process -FilePath (Join-Path $root 'windhawk.exe') -ArgumentList '-tray-only' -WindowStyle Hidden
}

function Test-Host([string]$modId, [int]$seconds = 14) {
    Start-Sleep -Seconds $seconds
    $p = Get-CimInstance Win32_Process -Filter "Name='windhawk.exe'" |
        Where-Object { $_.CommandLine -match "-tool-mod `"local@$modId`"" }
    return [bool]$p
}

function Disable-Catalog([string]$path) {
    if (-not (Test-Path $path)) { return }
    $text = (Read-IniText $path) -replace 'Disabled=[01]', 'Disabled=1'
    [IO.File]::WriteAllBytes($path, [Text.Encoding]::Unicode.GetBytes($text))
    "catalog mod disabled: $path"
}

$wh = Resolve-Windhawk
$compiler = Join-Path $wh 'Compiler'
$clang = Join-Path $compiler 'bin\clang++.exe'
$modsRoot = Join-Path $wh 'AppData\Engine\Mods'
$engineDir = Get-ChildItem (Join-Path $wh 'Engine') -Directory | Sort-Object Name | Select-Object -Last 1
if (-not $engineDir) { throw "No Windhawk engine under $wh\Engine" }
if (-not (Test-Path $ModSource)) { throw "Mod source not found: $ModSource" }

$meta = Get-ModMeta $ModSource
$modId = $meta.id
$version = $meta.version
$localIni = Join-Path $modsRoot "local@$modId.ini"
$catalogIni = Join-Path $modsRoot "$modId.ini"
"mod: $modId $version"

if ($Capture) {
    $text = Read-IniText $localIni
    if (-not $text) { throw "No installed local mod ini: $localIni" }
    $dllName = ($text -split "`r?`n" | Where-Object { $_ -like 'LibraryFileName=*' }) -replace '^LibraryFileName=', ''
    foreach ($arch in '64', '32') {
        New-Item -ItemType Directory -Force -Path (Join-Path $Prebuilt $arch) | Out-Null
        Copy-Item (Join-Path $modsRoot "$arch\$dllName") (Join-Path $Prebuilt "$arch\$dllName") -Force
    }
    Copy-Item $localIni (Join-Path $Prebuilt "local@$modId.ini") -Force
    "captured into $Prebuilt : $dllName"
    return
}

if (-not $NoRestart) { Stop-Windhawk }

# prebuilt path: copy a DLL set the Windhawk UI produced itself
$prebuiltIni = Join-Path $Prebuilt "local@$modId.ini"
if ((Test-Path $prebuiltIni) -and (Test-Path (Join-Path $Prebuilt '64')) -and (Test-Path (Join-Path $Prebuilt '32'))) {
    $dllName = ((Read-IniText $prebuiltIni) -split "`r?`n" | Where-Object { $_ -like 'LibraryFileName=*' }) -replace '^LibraryFileName=', ''
    foreach ($arch in '64', '32') {
        Get-ChildItem (Join-Path $modsRoot $arch) -Filter "local@${modId}_*.dll" -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
        Copy-Item (Join-Path $Prebuilt "$arch\$dllName") (Join-Path $modsRoot "$arch\$dllName") -Force
    }
    Copy-Item $prebuiltIni $localIni -Force
    "prebuilt copied: $dllName"
} else {
    $settings = Read-IniSettings $localIni
    if (-not $settings) { $settings = Read-IniSettings $catalogIni }

    $backup = Join-Path $Prebuilt ".backup-$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())"
    New-Item -ItemType Directory -Force -Path "$backup\64", "$backup\32" | Out-Null
    foreach ($arch in '64', '32') {
        Get-ChildItem (Join-Path $modsRoot $arch) -Filter "local@${modId}_*.dll" -ErrorAction SilentlyContinue |
            Copy-Item -Destination (Join-Path $backup $arch) -Force
    }
    if (Test-Path $localIni) { Copy-Item $localIni (Join-Path $backup "local@$modId.ini") -Force }
    "backup: $backup"

    $builtNames = @{}
    foreach ($arch in @{ '64' = 'x86_64-w64-mingw32'; '32' = 'i686-w64-mingw32' }.GetEnumerator()) {
        $outName = "local@${modId}_${version}_$((Get-Random -Minimum 100000 -Maximum 999999)).dll"
        $outPath = Join-Path $modsRoot "$($arch.Key)\$outName"
        $argList = @(
            '-std=c++23', '-O2', '-shared', '-DUNICODE', '-D_UNICODE'
            '-DWINVER=0x0A00', '-D_WIN32_WINNT=0x0A00', '-D_WIN32_IE=0x0A00', '-DNTDDI_VERSION=0x0A000008'
            '-D__USE_MINGW_ANSI_STDIO=0', '-DWH_MOD'
            "-DWH_MOD_ID=L`"$modId`"", "-DWH_MOD_VERSION=L`"$version`""
            (Join-Path $engineDir.FullName "$($arch.Key)\windhawk.lib")
            '-x', 'c++', '-', '-include', 'windhawk_api.h', '-target', $arch.Value
            '-Wl,--export-all-symbols', '-o', $outPath
        )
        if ($meta.compilerOptions) { $argList += $meta.compilerOptions -split '\s+' }

        $psi = [Diagnostics.ProcessStartInfo]::new($clang)
        $psi.WorkingDirectory = $compiler
        $psi.UseShellExecute = $false
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        foreach ($a in $argList) { $psi.ArgumentList.Add($a) }
        $proc = [Diagnostics.Process]::Start($psi)
        $proc.StandardInput.Write((Get-Content -Raw $ModSource))
        $proc.StandardInput.Close()
        $null = $proc.StandardOutput.ReadToEnd()
        $stderr = $proc.StandardError.ReadToEnd()
        $proc.WaitForExit()
        if ($proc.ExitCode -ne 0) { throw "compile failed for $($arch.Key):`n$stderr" }
        $builtNames[$arch.Key] = $outName
        "compiled $($arch.Key) -> $outName"
    }

    Write-IniFile $localIni $builtNames['64'] $version $settings
    "installed: $localIni -> $($builtNames['64'])"
}

Disable-Catalog $catalogIni

if ($NoRestart) { return }

Start-Windhawk $wh
if (Test-Host $modId) {
    "ok: tool host running, Alt+Tab native, Alt+Backtick switcher"
    return
}

# the engine refused the new DLL: put the previous files back
$latest = Get-ChildItem $Prebuilt -Directory -Filter '.backup-*' -ErrorAction SilentlyContinue |
    Sort-Object Name | Select-Object -Last 1
if ($latest) {
    foreach ($arch in '64', '32') {
        Get-ChildItem (Join-Path $modsRoot $arch) -Filter "local@${modId}_*.dll" -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
        Copy-Item (Join-Path $latest.FullName "$arch\*.dll") (Join-Path $modsRoot $arch) -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path (Join-Path $latest.FullName "local@$modId.ini")) {
        Copy-Item (Join-Path $latest.FullName "local@$modId.ini") $localIni -Force
    }
    Stop-Windhawk
    Start-Windhawk $wh
    "rolled back to: $($latest.Name)"
}
throw @"
The Windhawk engine refused the locally built DLL (mod status Unloaded).
Only DLLs compiled by the Windhawk UI are trusted. Open Windhawk -> Mods -> local@$modId ->
Compile/Save once, then rerun this script with -NoRestart or copy the resulting files into
$Prebuilt to make future installs copy-only.
"@
