"""Compose About/Preview.png: the mod's settings page as the game draws it, enlarged so it reads at Workshop tile size.

    python scripts/preview/make-preview.py --templates E:/Coding/Templates --output About/Preview.png --tile tile.png

Same layout, fill colour and font as the in-game window (Arial, white headings, labels left, checkboxes right).
tick.png and cross.png are the game's checkbox icons, cut from a screenshot of the settings window at UI scale 2.
They keep the window's own fill round them, so they sit on WINDOW with no seam.
"""
import argparse
import importlib.util
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ap = argparse.ArgumentParser()
ap.add_argument("--templates", type=Path, required=True)
ap.add_argument("--font", type=Path, default=Path("C:/Windows/Fonts/arial.ttf"))
ap.add_argument("--output", type=Path, required=True)
ap.add_argument("--tile", type=Path)
args = ap.parse_args()

spec = importlib.util.spec_from_file_location("thumb", args.templates / "Steam" / "workshop-thumbnail.py")
thumb = importlib.util.module_from_spec(spec)
spec.loader.exec_module(thumb)

HERE = Path(__file__).parent
W, H = 1280, 720
# Sampled from the game's window: fill and white text.
WINDOW = (21, 25, 29)
WHITE = (255, 255, 255)
ICON = 92
ROWS = [("Block drop pod raids", True), ("Block sieges", True), ("Block breach raids", False)]

# The whole image is the window's inside: no frame, border or shadow.
im = Image.new("RGBA", (W, H), WINDOW + (255,))
WX0, WY0, WX1, WY1 = 40, 30, W - 40, H - 30
d = ImageDraw.Draw(im)

font = str(args.font)
title_font = ImageFont.truetype(font, 92)
heading_font = ImageFont.truetype(font, 78)
label_font = ImageFont.truetype(font, 68)
icons = {on: Image.open(HERE / ("tick.png" if on else "cross.png")).convert("RGBA").resize((ICON, ICON), Image.LANCZOS)
         for on in (True, False)}

LX = WX0 + 56
y = WY0 + 34
d.text((LX, y), "Less Annoying Raids", font=title_font, fill=WHITE)
y += 150
d.text((LX, y), "Raids", font=heading_font, fill=WHITE)
y += 112
row_h = 112
for label, on in ROWS:
    cy = y + row_h // 2
    d.text((LX, cy), label, font=label_font, fill=WHITE, anchor="lm")
    im.alpha_composite(icons[on], (WX1 - 56 - ICON, cy - ICON // 2))
    y += row_h

args.output.parent.mkdir(parents=True, exist_ok=True)
im.convert("RGB").save(args.output, optimize=True)
print(args.output, args.output.stat().st_size)
if args.tile:
    im.convert("RGB").resize(thumb.TILE, Image.LANCZOS).save(args.tile)
