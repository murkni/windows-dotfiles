# @vicinae.schemaVersion 1
# @vicinae.title accent-colors
param()
$km = "C:\Program Files\komorebi\bin\komorebic.exe"
$acc = (Get-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent").AccentColorMenu
$r = ($acc -shr 16) -band 0xFF
$g = ($acc -shr 8) -band 0xFF
$b = $acc -band 0xFF
$dr = [int]($r * 0.3); $dg = [int]($g * 0.3); $db = [int]($b * 0.3)
& $km border-colour $r $g $b -w single 2>$null | Out-Null
& $km border-colour $r $g $b -w stack 2>$null | Out-Null
& $km border-colour $r $g $b -w monocle 2>$null | Out-Null
& $km border-colour $r $g $b -w floating 2>$null | Out-Null
& $km border-colour $dr $dg $db -w unfocused 2>$null | Out-Null
& $km border-colour 158 8 8 -w unfocused-locked 2>$null | Out-Null
