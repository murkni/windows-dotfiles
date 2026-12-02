@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set OUT=%TEMP%\keybinds-fuzzy-check.exe
pushd "%~dp0.."
"%CSC%" /nologo /target:exe /out:"%OUT%" /r:System.dll /r:System.Core.dll /r:System.Runtime.Serialization.dll Search.cs Config.cs "tests\FuzzyCheck.cs"
if errorlevel 1 goto :fail
"%OUT%"
set CODE=%ERRORLEVEL%
del "%OUT%" >nul 2>&1
popd
exit /b %CODE%
:fail
popd
exit /b 1
