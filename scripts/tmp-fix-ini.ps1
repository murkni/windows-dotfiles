$ErrorActionPreference = 'Stop'
$f = 'C:\Users\Asus\.config\Windhawk\AppData\Engine\Mods\local@dynamic-island-edge.ini'
$enc = New-Object System.Text.UnicodeEncoding($false, $true)
$t = [Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes($f)).Replace([string][char]0xFEFF, '')
$t = $t -replace '(?m)^SettingsChangeTime=.*', "SettingsChangeTime=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())"
[IO.File]::WriteAllText($f, $t, $enc)
$b = [IO.File]::ReadAllBytes($f)
"first bytes: {0:X2} {1:X2} {2:X2} {3:X2} {4:X2} {5:X2}" -f $b[0], $b[1], $b[2], $b[3], $b[4], $b[5]
Get-CimInstance Win32_Process -Filter "Name='windhawk.exe'" | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 3
Start-Process 'C:\Users\Asus\.config\Windhawk\windhawk.exe' -ArgumentList '-tray-only' -WindowStyle Hidden
Start-Sleep -Seconds 12
Get-CimInstance Win32_Process -Filter "Name='windhawk.exe'" | Select-Object ProcessId, CommandLine | Format-List
