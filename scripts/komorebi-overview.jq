.monitors.elements[0] as $m |
"MON \($m.size.right) \($m.size.bottom)",
"FOCUSED \($m.workspaces.focused)",
($m.workspaces.elements | to_entries[] | .key as $w | .value as $v |
 "WS \($w)\t\($v.name // "")\t\([$v.containers.elements[]?.windows.elements[]?] | length)",
 "LAYOUT \($w)\t\($v.layout.Default // "Floating")\t\($v.layer // "Tiling")\t\(if ($v.monocle_container != null) then 1 else 0 end)\t\(if ($v.tile == false) then 0 else 1 end)",
 ($v.containers.elements[]?.windows.elements[]? |
  "WIN \($w) \(.hwnd) \(.rect.left) \(.rect.top) \(.rect.right) \(.rect.bottom) \(.exe)"))
