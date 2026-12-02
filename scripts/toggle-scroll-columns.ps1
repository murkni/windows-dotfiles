#!/usr/bin/env pwsh
# @vicinae.schemaVersion 1
# @vicinae.title toggle scrolling columns 2/3
# @vicinae.keywords ["komorebi", "columns", "scrolling"]
# @vicinae.mode silent
$ErrorActionPreference = 'SilentlyContinue'
$komorebic = 'C:\Program Files\komorebi\bin\komorebic.exe'

$idx = & $komorebic query focused-workspace-index
if (-not $idx) { exit 1 }

$state = & $komorebic state | ConvertFrom-Json
$ws = $state.monitors.elements[0].workspaces.elements[[int]$idx]
$current = $ws.layout_options.scrolling.columns
if ($null -eq $current) { $current = 2 }

$target = if ($current -ge 3) { 2 } else { 3 }
& $komorebic scrolling-layout-columns $target