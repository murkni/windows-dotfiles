# @vicinae.schemaVersion 1
# @vicinae.title extract-colors
from colorthief import ColorThief
path = r"C:\Users\Asus\AppData\Roaming\Microsoft\Windows\Themes\TranscodedWallpaper"
ct = ColorThief(path)
dom = ct.get_color(quality=10)
pal = ct.get_palette(color_count=6, quality=10)
print("dominant", dom)
print("palette", pal)
for i, c in enumerate(pal):
    print(i, "#" + "".join(f"{x:02x}" for x in c))
print("dominant hex #" + "".join(f"{x:02x}" for x in dom))
