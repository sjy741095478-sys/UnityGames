"""Cosmic-gold 2048 home card + 2x2 tile thumbnail + muted locked card."""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
FONT_DISPLAY = os.path.join(ROOT, "Assets", "Resources", "Fonts", "Gelasio-Bold.ttf")


# ----------------------------------------------------------------------------

def radial(w, h, cx, cy, rx, ry, power=2.0):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx - cx * w) / (rx * w)) ** 2 + ((yy - cy * h) / (ry * h)) ** 2)
    return np.clip(1.0 - d, 0, 1) ** power


def star_specks(w, h, count=190, seed=5):
    rng = np.random.default_rng(seed)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = rng.random() * w, rng.random() * h
        r = rng.random() ** 2 * 1.8 + 0.4
        a = int(25 + 90 * rng.random())
        col = (255, 230, 170) if rng.random() < 0.55 else (200, 220, 255)
        d.ellipse([x - r, y - r, x + r, y + r], fill=col + (a,))
    return im


def make_panel(w, h, gold=True, radius=34):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    t = xx / w
    left = np.array([24, 16, 9], np.float32)
    mid = np.array([10, 11, 18], np.float32)
    right = np.array([8, 9, 15], np.float32)
    rgb = left * (1 - t[..., None]) + mid * t[..., None]
    rgb = rgb * (1 - t[..., None] * 0.25) + right * (t[..., None] * 0.25)
    # warm glow behind the thumb / title
    glow = radial(w, h, 0.20, 0.50, 0.42, 0.95, power=2.0)
    rgb += glow[..., None] * np.array([46, 31, 12], np.float32)
    glow2 = radial(w, h, 0.72, 0.42, 0.40, 0.8, power=2.4)
    rgb += glow2[..., None] * np.array([10, 12, 20], np.float32)
    rgb += np.random.default_rng(3).normal(0, 1.6, (h, w, 1))
    rgb = np.clip(rgb, 0, 255)

    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([3, 3, w - 3, h - 3], radius=radius, fill=255)
    base = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    base.paste(Image.fromarray(rgb.astype(np.uint8)).convert("RGBA"), (0, 0), mask)

    # faint 4x4 board grid, right half
    grid = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grid)
    cell = 26
    for r in range(4):
        for c in range(4):
            x = w * 0.60 + c * (cell + 7)
            y = h * 0.50 - 2 * (cell + 7) + r * (cell + 7)
            gd.rounded_rectangle([x, y, x + cell, y + cell], radius=6,
                                 outline=(214, 178, 110, 18), width=1)
    base = Image.alpha_composite(base, grid)

    base = Image.alpha_composite(base, star_specks(w, h))

    # border + glow
    border = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    bd = ImageDraw.Draw(border)
    col = (222, 184, 114, 255) if gold else (156, 150, 138, 150)
    bd.rounded_rectangle([4, 4, w - 4, h - 4], radius=radius, outline=col, width=4)
    glow_layer = border.filter(ImageFilter.GaussianBlur(10))
    base = Image.alpha_composite(glow_layer, base)
    base = Image.alpha_composite(base, border)
    d = ImageDraw.Draw(base)
    inner = (150, 110, 52, 190) if gold else (96, 94, 88, 110)
    d.rounded_rectangle([14, 14, w - 14, h - 14], radius=radius - 9, outline=inner, width=2)

    # corner ticks
    tick = (224, 186, 116, 190) if gold else (150, 146, 136, 90)
    for cx, cy, sx, sy in ((10, 10, 1, 1), (w - 10, 10, -1, 1),
                           (10, h - 10, 1, -1), (w - 10, h - 10, -1, -1)):
        d.line([cx, cy, cx + 30 * sx, cy], fill=tick, width=3)
        d.line([cx, cy, cx, cy + 20 * sy], fill=tick, width=3)

    return base


def make_card_2048():
    w, h = 1200, 312
    base = make_panel(w, h, gold=True)
    d = ImageDraw.Draw(base)

    # thumb socket (thumb itself is drawn at runtime)
    sx, sy, ss = 38, 38, 246
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([sx + 4, sy + 10, sx + ss + 4, sy + ss + 10], radius=30, fill=(0, 0, 0, 160))
    shadow = shadow.filter(ImageFilter.GaussianBlur(10))
    base = Image.alpha_composite(shadow, base)
    d = ImageDraw.Draw(base)
    d.rounded_rectangle([sx, sy, sx + ss, sy + ss], radius=30, fill=(8, 7, 6, 235),
                        outline=(190, 150, 86, 210), width=3)
    d.rounded_rectangle([sx + 8, sy + 8, sx + ss - 8, sy + ss - 8], radius=24,
                        outline=(86, 63, 30, 160), width=1)

    # light sweep
    sweep = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sweep)
    sd.polygon([(w * 0.30, h), (w * 0.44, 0), (w * 0.56, 0), (w * 0.42, h)],
               fill=(255, 232, 190, 8))
    sweep = sweep.filter(ImageFilter.GaussianBlur(14))
    base = Image.alpha_composite(base, sweep)

    base.save(os.path.join(ART, "card_2048.png"))
    print("wrote card_2048.png", base.size)


def make_card_locked():
    w, h = 1200, 312
    base = make_panel(w, h, gold=False)
    # soften: darken and desaturate
    arr = np.asarray(base).astype(np.float32)
    arr[..., :3] *= 0.72
    base = Image.fromarray(arr.astype(np.uint8), "RGBA")
    base.save(os.path.join(ART, "card_locked.png"))
    print("wrote card_locked.png", base.size)


def make_thumb_2048():
    size = 512
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    # outer glow
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.rounded_rectangle([8, 8, size - 8, size - 8], radius=64, outline=(230, 190, 120, 190), width=12)
    glow = glow.filter(ImageFilter.GaussianBlur(10))
    img = Image.alpha_composite(img, glow)

    d = ImageDraw.Draw(img)
    d.rounded_rectangle([6, 6, size - 6, size - 6], radius=62, fill=(10, 9, 8, 235),
                        outline=(222, 184, 114, 255), width=5)
    d.rounded_rectangle([17, 17, size - 17, size - 17], radius=54, outline=(108, 80, 40, 190), width=2)

    values = [2, 4, 8, 16]
    cell = 192
    gap = 38
    x0 = (size - (cell * 2 + gap)) // 2
    y0 = x0
    for i, v in enumerate(values):
        r, c = divmod(i, 2)
        x = x0 + c * (cell + gap)
        y = y0 + r * (cell + gap)
        # shadow
        sh = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        sd.rounded_rectangle([x + 4, y + 10, x + cell + 4, y + cell + 10], radius=34, fill=(0, 0, 0, 150))
        sh = sh.filter(ImageFilter.GaussianBlur(8))
        img = Image.alpha_composite(img, sh)
        tile = Image.open(os.path.join(ART, "tile_%d.png" % v)).convert("RGBA").resize((cell, cell), Image.LANCZOS)
        img.alpha_composite(tile, (x, y))

        # bake the number onto the tile
        td = ImageDraw.Draw(img)
        fs = 118 if v < 10 else 100
        try:
            f = ImageFont.truetype(os.path.join(ROOT, "Assets", "Resources", "Fonts", "Tinos-Bold.ttf"), fs)
        except Exception:
            f = ImageFont.load_default()
        label = str(v)
        bb = td.textbbox((0, 0), label, font=f)
        tw, th = bb[2] - bb[0], bb[3] - bb[1]
        tx = x + (cell - tw) // 2 - bb[0]
        ty = y + (cell - th) // 2 - bb[1] - 3
        color = (74, 53, 36, 255) if v <= 8 else (255, 244, 226, 255)
        td.text((tx + 2, ty + 4), label, font=f, fill=(0, 0, 0, 90))
        td.text((tx, ty), label, font=f, fill=color)

    # small gold studs at corners
    d = ImageDraw.Draw(img)
    for cx, cy in ((26, 26), (size - 26, 26), (26, size - 26), (size - 26, size - 26)):
        d.ellipse([cx - 3, cy - 3, cx + 3, cy + 3], fill=(244, 208, 140, 220))

    img.save(os.path.join(ART, "thumb_2048.png"))
    print("wrote thumb_2048.png", img.size)


def make_thumb_locked(size=512):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([10, 10, size - 10, size - 10], radius=60, fill=(9, 9, 11, 215),
                        outline=(140, 132, 116, 150), width=3)
    d.rounded_rectangle([22, 22, size - 22, size - 22], radius=50, outline=(92, 88, 80, 110), width=1)
    # empty 2x2 slots
    cell, gap = 150, 34
    x0 = (size - (cell * 2 + gap)) // 2
    y0 = x0
    for r in range(2):
        for c in range(2):
            x, y = x0 + c * (cell + gap), y0 + r * (cell + gap)
            d.rounded_rectangle([x, y, x + cell, y + cell], radius=26, outline=(132, 126, 112, 38), width=2)
    # small padlock
    cx, cy = size / 2, size / 2 + 6
    d.rounded_rectangle([cx - 48, cy - 18, cx + 48, cy + 52], radius=14, fill=(150, 140, 118, 170))
    d.arc([cx - 30, cy - 62, cx + 30, cy + 10], 180, 360, fill=(150, 140, 118, 170), width=10)
    d.ellipse([cx - 7, cy + 8, cx + 7, cy + 22], fill=(30, 27, 22, 220))
    img.save(os.path.join(ART, "thumb_locked.png"))
    print("wrote thumb_locked.png", img.size)


if __name__ == "__main__":
    make_card_2048()
    make_card_locked()
    make_thumb_2048()
    make_thumb_locked()
