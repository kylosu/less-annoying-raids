from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

HERE = Path(__file__).parent
soil = Image.open(HERE / 'soil.png').convert('RGB')
pod = Image.open(HERE / 'pod.png').convert('RGBA')
W, H = 640, 720
# Dim the ground a little, as the map view does, and crop one stretch of it for both panels.
ground = soil.crop((60, 150, 60 + W, 150 + H))
ground = ImageEnhance.Brightness(ground).enhance(0.9)

POD = 360
podbig = pod.resize((POD, POD), Image.LANCZOS)
spots = [(230, 235), (465, 420)]
sizes = [1.0, 0.78]


def shadow(base, im, xy):
    a = im.getchannel('A').filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * 0.55))
    black = Image.new('RGBA', im.size, (0, 0, 0, 255))
    black.putalpha(a)
    base.alpha_composite(black, (xy[0] + 14, xy[1] + 18))


before = ground.convert('RGBA')
for (cx, cy), s in zip(spots, sizes):
    im = podbig.resize((round(POD * s),) * 2, Image.LANCZOS)
    xy = (cx - im.width // 2, cy - im.height // 2)
    shadow(before, im, xy)
    before.alpha_composite(im, xy)
before.convert('RGB').save(HERE / 'before.png')

after = ground.convert('RGBA')
ghost_layer = Image.new('RGBA', after.size, (0, 0, 0, 0))
for (cx, cy), s in zip(spots, sizes):
    im = podbig.resize((round(POD * s),) * 2, Image.LANCZOS)
    g = ImageEnhance.Color(im).enhance(0.0)
    g.putalpha(im.getchannel('A').point(lambda v: int(v * 0.28)))
    ghost_layer.alpha_composite(g, (cx - im.width // 2, cy - im.height // 2))
after.alpha_composite(ghost_layer)
d = ImageDraw.Draw(after)
RED = (214, 58, 52, 255)
SS = 4
for (cx, cy), s in zip(spots, sizes):
    r = round(POD * s * 0.5)
    ring = Image.new('RGBA', (2 * r * SS + 8, 2 * r * SS + 8), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring)
    w = round(r * 0.09) * SS
    c = ring.width // 2
    rd.ellipse((c - r * SS, c - r * SS, c + r * SS, c + r * SS), outline=(24, 20, 18, 255), width=w + 10 * SS // 2)
    rd.ellipse((c - r * SS + 5, c - r * SS + 5, c + r * SS - 5, c + r * SS - 5), outline=RED, width=w)
    off = int(r * SS * 0.707)
    rd.line((c - off, c + off, c + off, c - off), fill=(24, 20, 18, 255), width=w + 10 * SS // 2)
    rd.line((c - off, c + off, c + off, c - off), fill=RED, width=w)
    ring = ring.resize((ring.width // SS, ring.height // SS), Image.LANCZOS)
    after.alpha_composite(ring, (cx - ring.width // 2, cy - ring.height // 2))
after.convert('RGB').save(HERE / 'after.png')
