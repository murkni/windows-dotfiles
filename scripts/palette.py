# @vicinae.schemaVersion 1
# @vicinae.title palette
import os, json
from colorthief import ColorThief

path = os.environ.get("WALLPAPER_PATH") or r"C:\Users\Asus\AppData\Roaming\Microsoft\Windows\Themes\TranscodedWallpaper"
ct = ColorThief(path)
pal = ct.get_palette(color_count=6, quality=10)

# palette indices from colorthief: 0 dominant warm, 1 dark, 2 teal accent, 3 gray, 4 dark teal, 5 light teal
def hx(c): return "#" + "".join(f"{x:02x}" for x in c)

out = {
    "single":     hx(pal[2]),
    "stack":      hx(pal[5]),
    "monocle":    hx(pal[0]),
    "floating":   hx(pal[3]),
    "unfocused":  hx(pal[1]),
}
print(json.dumps(out))
