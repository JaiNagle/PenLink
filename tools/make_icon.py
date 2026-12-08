"""Draws the PenLink icon (same pen-and-stroke design as the Android launcher icon)
and writes windows/PenLink/penlink.ico. Needs Pillow: pip install pillow"""
import math
from pathlib import Path
from PIL import Image, ImageDraw

S = 1024  # draw large, then scale down for each icon size
k = S / 108  # the Android icon uses a 108-unit canvas; reuse its coordinates


def p(x, y):
    return (x * k, y * k)


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
# rounded-square background (Windows icons are not masked by the shell)
d.rounded_rectangle([p(8, 8), p(100, 100)], radius=24 * k, fill=(214, 227, 255, 255))
# the stroke the pen is drawing
pts = []
for i in range(41):
    t = i / 40
    # two cubic segments, approximated: a gentle wave from (30,80) to (74,76)
    x = 30 + 44 * t
    y = 79 - 4 * math.sin(t * math.pi * 2.2)
    pts.append(p(x, y))
d.line(pts, fill=(0, 95, 184, 255), width=int(5 * k), joint="curve")
# pen body, cap band and nib
d.polygon([p(66, 28), p(80, 42), p(50, 72), p(36, 58)], fill=(0, 61, 130, 255))
d.polygon([p(66, 28), p(80, 42), p(74, 48), p(60, 34)], fill=(112, 160, 230, 255))
d.polygon([p(36, 58), p(50, 72), p(32, 76)], fill=(0, 30, 70, 255))

out = Path(__file__).resolve().parent.parent / "windows" / "PenLink" / "penlink.ico"
img.save(out, sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)])

img.resize((256, 256), Image.LANCZOS).save(out.parent.parent.parent / "docs" / "images" / "icon.png")
print("wrote", out)
