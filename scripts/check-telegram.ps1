# @vicinae.schemaVersion 1
# @vicinae.title check-telegram
param()
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = "C:\Users\Asus\.config\matugen\out\telegram\dch.tdesktop-theme"
$z = [System.IO.Compression.ZipFile]::OpenRead($zip)
$sr = New-Object System.IO.StreamReader($z.Entries[0].Open())
$txt = $sr.ReadToEnd()
$sr.Close()
$z.Dispose()

$lines = $txt -split "`n"
$bad = @()
$keys = @{}
foreach ($l in $lines) {
  $t = $l.Trim()
  if ($t -eq "" -or $t.StartsWith("//")) { continue }
  if ($t -notmatch '^([A-Za-z0-9_]+):\s*(#[0-9a-fA-F]{6});$') {
    $bad += $t
  } else {
    $k = $Matches[1]
    if ($keys.ContainsKey($k)) { $keys[$k]++ } else { $keys[$k] = 1 }
  }
}
"bad: $($bad.Count)"
$bad | Select-Object -First 15
"duplicate keys:"
$keys.GetEnumerator() | Where-Object { $_.Value -gt 1 } | Select-Object Name,Value | Format-Table -AutoSize
