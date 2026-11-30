"""Compose About/Preview.png: a list of incidents with toggles (Sieges on, the rest off), on a flat dark background.

    python scripts/preview/make-preview.py --templates E:/Coding/Templates --font RimWordFont.ttf --output About/Preview.png --tile tile.png

Reuses the title lockup, corner flag and font handling of Templates/Steam/workshop-thumbnail.py. Pillow only; no game assets.
"""
import argparse
import importlib.util
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ap = argparse.ArgumentParser()
ap.add_argument("--templates", type=Path, required=True)
ap.add_argument("--font", type=Path, required=True)
ap.add_argument("--output", type=Path, required=True)
ap.add_argument("--tile", type=Path)
args = ap.parse_args()

spec = importlib.util.spec_from_file_location("thumb", args.templates / "Steam" / "workshop-thumbnail.py")
thumb = importlib.util.module_from_spec(spec)
spec.loader.exec_module(thumb)

W, H, SS = 1280, 720, 2
BG, PANEL = (30, 26, 24), (44, 38, 35)
CREAM, INK = thumb.CREAM, thumb.INK
RED, RED_DARK, GREY = (214, 66, 56), (150, 40, 36), (96, 90, 86)
accent = (224, 100, 79)
font = str(args.font)
ROWS = [t.replace("O", "o") for t in ["DROP POD RAIDS", "SIEGES", "MECH CLUSTERS"]]

im = Image.new("RGBA", (W, H), BG + (255,))
d = ImageDraw.Draw(im)
ROW_H, ROW_GAP, TOP, LEFT, RIGHT = 145, 20, 204, 50, 50
TW, TH = 210, 105  # toggle


GREEN, GREEN_DARK = (96, 168, 108), (52, 104, 62)


def toggle(x, y, on=False):
    """Pill switch: red track with the knob left and OFF, or green track with the knob right and ON."""
    track, dark = (GREEN, GREEN_DARK) if on else (RED, RED_DARK)
    s = Image.new("RGBA", (TW * SS, TH * SS), (0, 0, 0, 0))
    sd = ImageDraw.Draw(s)
    sd.rounded_rectangle((0, 0, TW * SS - 1, TH * SS - 1), radius=TH * SS // 2, fill=INK + (255,))
    b = 7 * SS
    sd.rounded_rectangle((b, b, TW * SS - 1 - b, TH * SS - 1 - b), radius=(TH * SS - 2 * b) // 2, fill=track + (255,))
    k = TH * SS - 2 * b - 10 * SS
    kx, ky = (TW * SS - b - 5 * SS - k) if on else (b + 5 * SS), b + 5 * SS
    sd.ellipse((kx + 3 * SS, ky + 5 * SS, kx + k + 3 * SS, ky + k + 5 * SS), fill=dark + (255,))
    sd.ellipse((kx, ky, kx + k, ky + k), fill=CREAM + (255,), outline=INK + (255,), width=5 * SS)
    s = s.resize((TW, TH), Image.LANCZOS)
    f = ImageFont.truetype(font, 42)
    label, lx = ("oN", 60) if on else ("oFF", TW - 60)
    ImageDraw.Draw(s).text((lx, TH // 2 + 2), label, font=f, anchor="mm", fill=CREAM, stroke_width=3, stroke_fill=dark)
    im.alpha_composite(s, (x, y))


# Title plate first: the largest, highest-contrast element, so it reads before the rows.
title = "LESS ANNOYING RAIDS".replace("O", "o")
f = ImageFont.truetype(font, 130)
while f.getlength(title) > W - 150:
    f = ImageFont.truetype(font, f.size - 2)
d.rounded_rectangle((30 + 8, 40 + 6, W - 30 + 6, 182 + 6), radius=30, fill=INK)
d.rounded_rectangle((30, 40, W - 30, 182), radius=30, fill=accent, outline=INK, width=7)
stroke = max(6, f.size // 10)
d.text((W // 2 + 6, 111 + 8), title, font=f, anchor="mm", fill=INK, stroke_width=stroke, stroke_fill=INK)
d.text((W // 2, 111), title, font=f, anchor="mm", fill=CREAM, stroke_width=stroke, stroke_fill=INK)

label_font = ImageFont.truetype(font, 66)
for i, text in enumerate(ROWS):
    y = TOP + i * (ROW_H + ROW_GAP)
    d.rounded_rectangle((LEFT - 20, y, W - RIGHT + 20, y + ROW_H), radius=24, fill=PANEL)
    cy = y + ROW_H // 2
    stroke = 8
    d.text((LEFT + 8 + 4, cy + 4), text, font=label_font, anchor="lm", fill=INK, stroke_width=stroke, stroke_fill=INK)
    d.text((LEFT + 8, cy), text, font=label_font, anchor="lm", fill=CREAM, stroke_width=stroke, stroke_fill=INK)
    toggle(W - RIGHT - 8 - TW, cy - TH // 2, on=(i == 1))

args.output.parent.mkdir(parents=True, exist_ok=True)
im.convert("RGB").save(args.output, optimize=True)
print(args.output, args.output.stat().st_size)
if args.tile:
    im.convert("RGB").resize(thumb.TILE, Image.LANCZOS).save(args.tile)
