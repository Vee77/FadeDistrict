"""Four icon options from the owner's art. Writes A-D (1024 px) and a side-by-side sheet."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
import glob, os
S = 1024
OUT = "ArtSource/icons/"
GOLD, CREAM, RED = (232, 190, 98), (245, 236, 218), (176, 32, 40)

def radial(inner, outer, cy=0.45):
    g = Image.radial_gradient("L").resize((S * 2, S * 2)).crop((S // 2, int(S * (1 - cy)), S // 2 + S, int(S * (1 - cy)) + S))
    return Image.composite(Image.new("RGB", (S, S), outer), Image.new("RGB", (S, S), inner), g)

def crown(d, cx, y, w, colour):
    h = w * 0.62
    pts = [(0, 1), (0, .18), (.27, .6), (.5, 0), (.73, .6), (1, .18), (1, 1)]
    d.polygon([(cx - w / 2 + px * w, y + py * h * 0.8) for px, py in pts], fill=colour)
    d.rounded_rectangle([cx - w / 2, y + h * 0.88, cx + w / 2, y + h * 1.04], h * 0.05, fill=colour)
    for px, py in ((0, .18), (.5, 0), (1, .18)):
        r = w * 0.055
        x, yy = cx - w / 2 + px * w, y + py * h * 0.8
        d.ellipse([x - r, yy - r, x + r, yy + r], fill=colour)

def word(text, size, colour, lean=0.18):
    f = ImageFont.truetype("C:/Windows/Fonts/impact.ttf", size)
    box = f.getbbox(text)
    w, h = box[2] - box[0], box[3] - box[1]
    pad = int(h * lean) + 40
    im = Image.new("RGBA", (w + pad * 2, h + 80), (0, 0, 0, 0))
    ImageDraw.Draw(im).text((pad - box[0], 40 - box[1]), text, font=f, fill=colour)
    im = im.transform(im.size, Image.AFFINE, (1, lean, -lean * im.height / 2, 0, 1, 0), Image.BICUBIC)
    return im.crop(im.getbbox())

def place(base, im, cx, cy, shadow=True):
    x, y = int(cx - im.width / 2), int(cy - im.height / 2)
    if shadow:
        a = Image.new("L", base.size, 0)
        a.paste(im.getchannel("A"), (x + 10, y + 18))
        base.paste((0, 0, 0), (0, 0), a.filter(ImageFilter.GaussianBlur(16)).point(lambda v: int(v * .75)))
    base.paste(im, (x, y), im)

# A: the gold clipper on deep red
def a():
    sheet = Image.open("docs/references/clippers_six_tiers.webp").convert("RGB")
    k = sheet.width / 1774
    cut = sheet.crop(tuple(int(v * k) for v in (916, 48, 1140, 532)))
    h = 980
    cut = cut.resize((int(cut.width * h / cut.height), h), Image.LANCZOS)
    mask = Image.new("L", cut.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([36, 36, cut.width - 36, h - 36], 90, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(30))
    base = radial((128, 22, 30), (14, 8, 8))
    layer = Image.new("RGB", (S, S)); layer.paste(base)
    spot = ((S - cut.width) // 2, 22)
    lit = base.crop((spot[0], spot[1], spot[0] + cut.width, spot[1] + h))
    layer.paste(Image.composite(ImageChops.lighter(lit, cut), lit, mask), spot)
    return layer

# B: the FD mark
def b():
    base = radial((40, 34, 30), (6, 5, 5))
    d = ImageDraw.Draw(base)
    crown(d, 512, 130, 430, GOLD)
    place(base, word("FD", 560, GOLD), 512, 640)
    ImageDraw.Draw(base).polygon([(150, 915), (880, 862), (872, 900), (160, 945)], fill=RED)
    return base

# C: barber pole stripes behind the mark
def c():
    base = Image.new("RGB", (S, S), CREAM)
    d = ImageDraw.Draw(base)
    step = 150
    for i, x in enumerate(range(-S, S * 2, step)):
        colour = (RED, CREAM, (32, 66, 140), CREAM)[i % 4]
        d.polygon([(x, 0), (x + step, 0), (x + step - S, S), (x - S, S)], fill=colour)
    d.ellipse([112, 112, 912, 912], fill=(16, 13, 12), outline=GOLD, width=26)
    crown(d, 512, 215, 270, GOLD)
    place(base, word("FD", 370, CREAM), 512, 630, False)
    return base

# D: the scissors, clipper and crown from the mission art
def d_():
    art = Image.open("Unity/Assets/FadeDistrict/Art/Splash/mission_complete.png").convert("RGB")
    w, h = art.size
    side = int(h * 0.40)
    cx, top = int(w * 0.50), 0
    big = art.crop((cx - side // 2, top, cx + side // 2, top + side)).resize((S, S), Image.LANCZOS)
    keep = 660                                   # above the lettering
    fade = Image.new("L", (S, keep), 255)
    pen = ImageDraw.Draw(fade)
    for i in range(110):
        pen.line([(0, keep - 110 + i), (S, keep - 110 + i)], fill=int(255 * (1 - i / 110)))
    base = radial((30, 24, 20), (8, 6, 5))
    base.paste(big.crop((0, 0, S, keep)), (0, 10), fade)
    place(base, word("FD", 300, GOLD), 512, 810)
    return base

made = {"A": a(), "B": b(), "C": c(), "D": d_()}
board = Image.new("RGB", (4 * 440 + 5 * 40, 440 + 140), (30, 30, 34))
pen = ImageDraw.Draw(board)
f = ImageFont.truetype("C:/Windows/Fonts/impact.ttf", 56)
for i, (name, im) in enumerate(made.items()):
    im.save(OUT + name + ".png")
    x = 40 + i * 480
    round_ = Image.new("L", (440, 440), 0)
    ImageDraw.Draw(round_).rounded_rectangle([0, 0, 439, 439], 98, fill=255)   # how the iPhone trims it
    board.paste(im.resize((440, 440), Image.LANCZOS), (x, 40), round_)
    pen.text((x + 220, 530), name, font=f, fill=CREAM, anchor="mm")
board.save(OUT + "options.png")
