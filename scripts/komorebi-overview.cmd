@echo off
set "K=C:\Program Files\komorebi\bin\komorebic.exe"
"%K%" state | jq -r -f "%~dp0komorebi-overview.jq"
