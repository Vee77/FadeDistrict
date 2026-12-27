# The app icon: a real fade from the game, side on (1024 x 1024, opaque, square: Apple rounds the corners).
#   python ArtSource/make_icon.py
# icon_source.png is a test screenshot of Marcus after his cut (TestOutput/c0_cut_side.png).
import os
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
COAL, COPPER = (21, 20, 19), (178, 114, 72)
S = 2048  # drawn double size, then reduced

shot = Image.open(os.path.join(ROOT, "ArtSource", "icon_source.png")).convert("RGB")
w, h = shot.size
size = int(h * 0.74)
cx, cy = int(w * 0.500), int(h * 0.425)
img = shot.crop((cx - size // 2, cy - size // 2, cx + size // 2, cy + size // 2))
img = img.resize((S, S), Image.LANCZOS).filter(ImageFilter.UnsharpMask(3, 60, 2))
img = ImageEnhance.Contrast(ImageEnhance.Brightness(img).enhance(1.08)).enhance(1.08)
d = ImageDraw.Draw(img)
d.rectangle([0, S - 150, S, S], fill=COAL)
d.rectangle([0, S - 180, S, S - 150], fill=COPPER)
out = os.path.join(ROOT, "Unity", "Assets", "FadeDistrict", "Art", "Icon", "app_icon.png")
img.resize((1024, 1024), Image.LANCZOS).save(out)
print(out)
