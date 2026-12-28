"""Three mission-complete splash samples over a real game picture, for choosing a direction."""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SHOT = os.path.join(ROOT, "TestOutput", "12_clean.png")
OUT = os.path.join(ROOT, "docs", "art", "splash_samples.png")

W, H = 1688, 780
COAL, CREAM, COPPER, BURNT = (23, 21, 20), (237, 228, 211), (176, 113, 74), (196, 86, 31)
SOFT, METAL = (185, 176, 162), (110, 106, 102)


def font(size, style="Bold Condensed"):
    f = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", size)
    f.set_variation_by_name(style)
    return f


def text(d, xy, s, f, fill, track=0, anchor="mm"):
    """Spaced-out lettering, centred on xy (anchor 'mm') or starting at it ('lm')."""
    widths = [d.textlength(c, font=f) for c in s]
    total = sum(widths) + track * (len(s) - 1)
    x = xy[0] - total / 2 if anchor == "mm" else xy[0]
    for c, w in zip(s, widths):
        d.text((x, xy[1]), c, font=f, fill=fill, anchor="lm")
        x += w + track


def star(d, x, y, r, fill):
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rr = r if i % 2 == 0 else r * 0.44
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    d.polygon(pts, fill=fill)


def stars(d, x, y, r, gap, on=4):
    for i in range(5):
        star(d, x + (i - 2) * gap, y, r, BURNT if i < on else (70, 64, 60))


def button(d, box, label, fill, ink):
    d.rectangle(box, fill=fill)
    text(d, ((box[0] + box[2]) / 2, (box[1] + box[3]) / 2), label, font(34), ink, 4)


def backdrop(shade, head_x):
    """The finished customer, moved to one side, over a dimmed room."""
    shot = Image.open(SHOT).convert("RGB").resize((W, H))
    head = shot.crop((470, 60, 1230, 660))              # no interface in here
    room = head.resize((W, int(W * head.height / head.width))).filter(ImageFilter.GaussianBlur(40))
    base = Image.blend(room.crop((0, 200, W, 200 + H)), Image.new("RGB", (W, H), COAL), shade)
    big = head.resize((int(head.width * 1.25), int(head.height * 1.25)), Image.LANCZOS)
    mask = Image.new("L", big.size, 0)
    ImageDraw.Draw(mask).ellipse((40, 10, big.width - 40, big.height + 60), fill=255)
    base.paste(big, (head_x - big.width // 2, H - big.height), mask.filter(ImageFilter.GaussianBlur(50)))
    return base


def pole(d, x, width):
    """A barber pole stripe running the height of the screen, in the game's colours."""
    d.rectangle((x, 0, x + width, H), fill=CREAM)
    step = 66
    for i in range(-2, H // step + 3):
        y = i * step
        d.polygon([(x, y), (x + width, y - width), (x + width, y - width + 22), (x, y + 22)], fill=BURNT)
        d.polygon([(x, y + 33), (x + width, y + 33 - width), (x + width, y + 33 - width + 22), (x, y + 55)], fill=COAL)


def sample_a():
    im = backdrop(0.55, 1240)
    d = ImageDraw.Draw(im)
    d.polygon([(0, 0), (900, 0), (780, H), (0, H)], fill=COAL)
    pole(d, 0, 54)
    d.line([(900, 0), (780, H)], fill=COPPER, width=6)
    text(d, (130, 95), "CLIENT 2 OF 7  ·  MARCUS", font(30, "SemiBold Condensed"), COPPER, 6, "lm")
    text(d, (126, 195), "FRESH CUT", font(150), CREAM, 4, "lm")
    text(d, (132, 290), "MID SKIN FADE  ·  COMPLETE", font(34), SOFT, 5, "lm")
    d.line([(132, 335), (730, 335)], fill=METAL, width=2)
    text(d, (132, 430), "92", font(130), CREAM, 2, "lm")
    text(d, (290, 462), "/ 100", font(40), METAL, 2, "lm")
    stars(d, 570, 428, 30, 68)
    text(d, (132, 545), "\u201cYeah, that's clean.\u201d", font(38, "Light Condensed"), SOFT, 1, "lm")
    button(d, (132, 620, 492, 700), "NEXT CLIENT", BURNT, CREAM)
    button(d, (512, 620, 730, 700), "REPLAY", (45, 41, 39), CREAM)
    return im


def sample_b():
    im = backdrop(0.72, 420)
    d = ImageDraw.Draw(im)
    cx, cy = 1180, 300
    d.ellipse((cx - 250, cy - 250, cx + 250, cy + 250), fill=COAL, outline=COPPER, width=8)
    d.ellipse((cx - 226, cy - 226, cx + 226, cy + 226), outline=COPPER, width=2)

    def arc_text(s, radius, centre_angle, f, fill, step):
        for i, c in enumerate(s):
            a = centre_angle + (i - (len(s) - 1) / 2) * step
            tile = Image.new("RGBA", (90, 90), (0, 0, 0, 0))
            ImageDraw.Draw(tile).text((45, 45), c, font=f, fill=fill, anchor="mm")
            top = centre_angle < 180
            tile = tile.rotate(a - 90 if top else a - 270, resample=Image.BICUBIC)
            x = cx + radius * math.cos(math.radians(a))
            y = cy - radius * math.sin(math.radians(a))
            im.paste(tile, (int(x - 45), int(y - 45)), tile)

    arc_text("FADE DISTRICT", 188, 90, font(42), CREAM, -9.5)
    arc_text("BARBER CO.", 188, 270, font(36), COPPER, 10)
    # crossed scissors, drawn as two blades with finger loops
    for side in (-1, 1):
        d.line([(cx - 56 * side, cy - 128), (cx + 30 * side, cy - 62)], fill=SOFT, width=9)
        d.ellipse((cx + 30 * side - 16, cy - 68, cx + 30 * side + 16, cy - 36), outline=SOFT, width=7)
    text(d, (cx, cy + 20), "92", font(120), CREAM, 2)
    stars(d, cx, cy + 98, 15, 38)
    d.polygon([(cx - 330, 520), (cx + 330, 520), (cx + 295, 572), (cx + 330, 624), (cx - 330, 624), (cx - 295, 572)], fill=BURNT)
    text(d, (cx, 572), "JOB COMPLETE", font(68), CREAM, 8)
    button(d, (cx - 180, 660, cx + 180, 736), "NEXT CLIENT", CREAM, COAL)
    return im


def sample_c():
    im = backdrop(0.5, 1230)
    paper, ink = (232, 220, 196), (38, 32, 28)
    card = Image.new("RGBA", (680, 690), (0, 0, 0, 0))
    d = ImageDraw.Draw(card)
    d.rectangle((0, 0, 679, 689), fill=paper)
    d.rectangle((18, 18, 661, 671), outline=ink, width=3)
    text(d, (340, 70), "FADE DISTRICT", font(56), ink, 10)
    text(d, (340, 120), "BARBER CO.  ·  CHAIR 1", font(24, "SemiBold Condensed"), (130, 90, 60), 6)
    for i, (k, v) in enumerate([("CLIENT", "MARCUS"), ("SERVICE", "MID SKIN FADE"), ("LENGTH", "95"), ("BLEND", "88"), ("SYMMETRY", "91")]):
        y = 190 + i * 62
        text(d, (62, y), k, font(32, "SemiBold Condensed"), (120, 104, 90), 4, "lm")
        f = font(36)
        text(d, (618 - d.textlength(v, font=f) - 2 * len(v), y), v, f, ink, 2, "lm")
        d.line([(62, y + 30), (618, y + 30)], fill=(190, 176, 150), width=2)
    text(d, (62, 535), "SCORE", font(36), ink, 6, "lm")
    text(d, (62, 610), "92", font(110), ink, 2, "lm")
    stamp = Image.new("RGBA", (380, 150), (0, 0, 0, 0))
    s = ImageDraw.Draw(stamp)
    red = (170, 52, 30, 235)
    s.rectangle((4, 4, 375, 145), outline=red, width=9)
    text(s, (190, 52), "CLIENT", font(52), red, 8)
    text(s, (190, 106), "SATISFIED", font(52), red, 8)
    stamp = stamp.rotate(9, expand=True, resample=Image.BICUBIC)
    card.alpha_composite(stamp, (245, 465))
    card = card.rotate(-3, expand=True, resample=Image.BICUBIC)
    im.paste(card, (110, 30), card)
    d = ImageDraw.Draw(im)
    button(d, (1050, 660, 1430, 738), "NEXT CLIENT", BURNT, CREAM)
    return im


sheet = Image.new("RGB", (W, H * 3 + 240), (250, 248, 244))
d = ImageDraw.Draw(sheet)
for i, (name, make) in enumerate([("A   BARBER POLE", sample_a), ("B   SHOP BADGE", sample_b), ("C   APPOINTMENT CARD", sample_c)]):
    y = i * (H + 80)
    text(d, (30, y + 40), name, font(48), COAL, 4, "lm")
    sheet.paste(make(), (0, y + 80))
sheet.resize((W // 2, sheet.height // 2), Image.LANCZOS).save(OUT)
print(OUT)
