"""Second background pass: 10 varied game scenes + a starry home sky.

bg_1 = the warm lake hero shot (kept)
bg_2 = the old mountain-above-clouds shot (recovered)
bg_3..10 = eight distinct landscapes (Lorem Picsum / Unsplash)
home_bg = a deep starry sky, generated procedurally
"""
import math
import os
import shutil

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
REF = os.path.join(ROOT, "_review")
W, H = 1080, 1920


# ----------------------------------------------------------------------------
# photo grading
# ----------------------------------------------------------------------------

def grade(im, exposure=1.0, contrast=1.06, sat=1.0, vignette=0.18, warm=0.0, blur=0.35):
    arr = np.asarray(im.resize((W, H), Image.LANCZOS)).astype(np.float32) / 255.0
    arr *= exposure
    arr = (arr - 0.5) * contrast + 0.5
    lum = (arr * np.array([0.299, 0.587, 0.114], np.float32)).sum(2, keepdims=True)
    arr = lum + (arr - lum) * sat
    if warm:
        arr = arr * np.array([1.0 + warm, 1.0, 1.0 - warm * 0.9], np.float32)

    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    xn, yn = xx / W, yy / H
    r = np.sqrt(((xn - 0.5) * 1.25) ** 2 + ((yn - 0.5) * 0.95) ** 2)
    v = np.clip((r - 0.35) / 0.65, 0, 1) ** 2 * vignette
    arr *= (1 - v[..., None])

    # gentle top darkening so the header stays readable
    top = np.clip((0.24 - yn) / 0.24, 0, 1)[..., None] * 0.12
    arr *= (1 - top)

    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8))
    if blur > 0:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    return im


# ----------------------------------------------------------------------------
# starry sky
# ----------------------------------------------------------------------------

def smooth_noise(w, h, gw, gh, seed):
    rng = np.random.default_rng(seed)
    arr = rng.random((max(2, gh), max(2, gw))).astype(np.float32)
    img = Image.fromarray((arr * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def fbm(w, h, base, octaves, seed, stretch=(1.0, 1.0)):
    total = np.zeros((h, w), np.float32)
    amp = 1.0
    norm = 0.0
    for i in range(octaves):
        gw = max(2, int(round(base * (2 ** i) / stretch[0])))
        gh = max(2, int(round(base * (2 ** i) / stretch[1])))
        total += smooth_noise(w, h, gw, gh, seed + 13 * i) * amp
        norm += amp
        amp *= 0.55
    return total / norm


def make_starfield(scale=2):
    w, h = W * scale, H * scale
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    xn, yn = xx / w, yy / h

    # deep navy gradient
    top = np.array([6, 9, 20], np.float32)
    bottom = np.array([12, 22, 42], np.float32)
    t = np.clip(yn / 1.0, 0, 1)[..., None]
    canvas = top * (1 - t) + bottom * t

    # milky way band (diagonal, lower-left -> upper-right)
    ang = math.radians(-28)
    cx, cy = 0.50, 0.52
    dx, dy = xn - cx, yn - cy
    band = np.abs(dx * math.sin(ang) - dy * math.cos(ang))
    mask = np.exp(-(band / 0.22) ** 2)

    cloud = fbm(w, h, base=4, octaves=6, seed=21, stretch=(0.9, 1.0))
    cloud2 = fbm(w, h, base=8, octaves=5, seed=41, stretch=(0.9, 1.0))
    core = np.clip((cloud - 0.38) / 0.40, 0, 1) * mask
    core2 = np.clip((cloud2 - 0.45) / 0.35, 0, 1) * mask

    neb = np.zeros((h, w, 3), np.float32)
    neb += core[..., None] * np.array([46, 36, 82], np.float32)
    neb += core2[..., None] * np.array([24, 46, 76], np.float32)
    neb += (core ** 2)[..., None] * np.array([64, 30, 44], np.float32)
    canvas = canvas + neb * 1.15
    core_glow = np.exp(-(((xn - 0.50) / 0.26) ** 2 + ((yn - 0.54) / 0.30) ** 2)) * 0.30
    canvas += core_glow[..., None] * np.array([44, 46, 78], np.float32)

    # dark dust lanes
    dust = fbm(w, h, base=6, octaves=5, seed=77)
    dust = np.clip((dust - 0.54) / 0.20, 0, 1) * mask
    canvas *= (1 - dust[..., None] * 0.40)

    rng = np.random.default_rng(9)
    star_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(star_img)
    glow_img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow_img)

    count = 8200
    for i in range(count):
        if rng.random() < 0.45:
            # cluster along the milky way
            x = rng.random()
            y = 0.48 + math.tan(ang) * (x - 0.52) + rng.normal(0, 0.11)
            if not (0 <= y <= 1):
                continue
        else:
            x, y = rng.random(), rng.random()
        px, py = x * w, y * h
        b = rng.random() ** 2.7
        rad = (0.35 + 2.2 * b) * scale
        if b > 0.72:
            col = (210, 224, 255) if rng.random() < 0.55 else (255, 232, 200)
        elif b > 0.35:
            col = (235, 240, 255) if rng.random() < 0.7 else (255, 241, 220)
        else:
            col = (255, 255, 255)
        alpha = int(40 + 215 * b)
        d.ellipse([px - rad, py - rad, px + rad, py + rad], fill=col + (alpha,))
        if b > 0.55:
            gr = rad * 3.2
            gd.ellipse([px - gr, py - gr, px + gr, py + gr], fill=col + (int(40 * b),))

    # bright stars with diffraction spikes
    for i in range(130):
        x, y = rng.random(), rng.random()
        if rng.random() < 0.55:
            x = rng.random()
            y = 0.48 + math.tan(ang) * (x - 0.52) + rng.normal(0, 0.09)
            if not (0 <= y <= 1):
                continue
        px, py = x * w, y * h
        b = 0.7 + rng.random() * 0.3
        rad = (1.6 + 2.6 * b) * scale
        col = (225, 235, 255) if rng.random() < 0.6 else (255, 235, 205)
        glow = rad * 5.5
        gd.ellipse([px - glow, py - glow, px + glow, py + glow], fill=col + (26,))
        d.ellipse([px - rad, py - rad, px + rad, py + rad], fill=(255, 255, 255, 255))
        ln = (10 + 26 * b) * scale
        d.line([px - ln, py, px + ln, py], fill=col + (70,), width=max(1, int(scale * 0.8)))
        d.line([px, py - ln, px, py + ln], fill=col + (70,), width=max(1, int(scale * 0.8)))

    glow_img = glow_img.filter(ImageFilter.GaussianBlur(2.2 * scale))
    star_img = Image.alpha_composite(glow_img, star_img)

    base = Image.fromarray(np.clip(canvas, 0, 255).astype(np.uint8)).convert("RGBA")
    base = Image.alpha_composite(base, star_img)

    arr = np.asarray(base).astype(np.float32) / 255.0
    arr = arr[..., :3]
    # final vignette
    r = np.sqrt(((xn - 0.5) * 1.15) ** 2 + ((yn - 0.5) * 0.9) ** 2)
    v = np.clip((r - 0.40) / 0.60, 0, 1) ** 2 * 0.45
    arr *= (1 - v[..., None])
    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8))
    return im.resize((W, H), Image.LANCZOS)


# ----------------------------------------------------------------------------

PLANS = [
    ("bg_3", 11, dict(exposure=0.84, contrast=1.18, sat=1.06, vignette=0.22)),
    ("bg_4", 15, dict(exposure=0.90, contrast=1.07, sat=1.02, vignette=0.20)),
    ("bg_5", 14, dict(exposure=0.93, contrast=1.10, sat=0.96, vignette=0.20)),
    ("bg_6", 29, dict(exposure=0.88, contrast=1.06, sat=0.96, vignette=0.18)),
    ("bg_7", 170, dict(exposure=0.95, contrast=1.08, sat=1.02, vignette=0.22)),
    ("bg_8", 77, dict(exposure=0.82, contrast=1.08, sat=1.05, vignette=0.18)),
    ("bg_9", 71, dict(exposure=0.86, contrast=1.08, sat=1.04, vignette=0.20)),
    ("bg_10", 127, dict(exposure=0.89, contrast=1.04, sat=0.94, vignette=0.22)),
]


def main():
    # old mountain/cloud sea as the second scene
    old = Image.open(os.path.join(ROOT, "Assets", "ArtBackup", "bg_1_old.jpg")).convert("RGB")
    old = grade(old, exposure=0.98, contrast=1.03, sat=1.0, vignette=0.15, blur=0.3)
    old.save(os.path.join(ART, "bg_2.jpg"), quality=92, subsampling=1)
    print("wrote bg_2")

    for name, pid, kwargs in PLANS:
        src = os.path.join(REF, "picsum_big", str(pid) + ".jpg")
        im = Image.open(src).convert("RGB")
        im = grade(im, **kwargs)
        im.save(os.path.join(ART, name + ".jpg"), quality=92, subsampling=1)
        print("wrote", name, "from", pid)

    home = make_starfield()
    home.save(os.path.join(ART, "home_bg.jpg"), quality=93, subsampling=1)
    print("wrote home_bg.jpg")

    # contact sheet for review
    cols, tw, th = 5, 270, 480
    names = ["bg_1", "bg_2", "bg_3", "bg_4", "bg_5", "bg_6", "bg_7", "bg_8", "bg_9", "bg_10", "home_bg"]
    rows = (len(names) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * tw, rows * (th + 20)), (18, 18, 18))
    d = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = Image.open(os.path.join(ART, n + ".jpg")).convert("RGB").resize((tw, th))
        x, y = (i % cols) * tw, (i // cols) * (th + 20)
        sheet.paste(im, (x, y + 20))
        d.text((x + 6, y + 3), n, fill=(255, 225, 120))
    sheet.save(os.path.join(REF, "backgrounds_10_sheet.jpg"), quality=90)
    print("sheet", sheet.size)


if __name__ == "__main__":
    main()
