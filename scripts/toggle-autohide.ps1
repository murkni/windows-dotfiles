#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title YASB: Toggle Autohide
# @vicinae.keywords ["yasb"]
$cfgPath = "$env:USERPROFILE\.config\yasb\config.yaml"
$yasbc = 'C:\Program Files\YASB\yasbc.exe'

$content = Get-Content $cfgPath -Raw

if ($content -match 'auto_hide:\s*true') {
    $content = $content -replace 'auto_hide:\s*true', 'auto_hide: false'
    Set-Content -Path $cfgPath -Value $content -NoNewline
    & $yasbc reload | Out-Null
    Start-Sleep -Milliseconds 2000
    & $yasbc show-bar | Out-Null
    Start-Sleep -Milliseconds 500
    & $yasbc show-bar | Out-Null
    [Console]::WriteLine('autohide: OFF (always visible)')
} else {
    $content = $content -replace 'auto_hide:\s*false', 'auto_hide: true'
    Set-Content -Path $cfgPath -Value $content -NoNewline
    & $yasbc reload | Out-Null
    Start-Sleep -Milliseconds 2000
    & $yasbc show-bar | Out-Null
}
