Set sh = CreateObject("WScript.Shell")
script = WScript.Arguments(0)
sh.Run "pwsh.exe -NoProfile -ExecutionPolicy Bypass -File """ & script & """", 0, False