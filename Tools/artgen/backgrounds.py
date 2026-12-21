"""Generate the six scenic backgrounds from free Braies photos (CC / Wikimedia).

The source photos are daylight shots; a warm golden-hour grade plus haze makes
them sit behind the wood UI the same way the reference art does.
"""
import os

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
REF = os.path.join(ROOT, "_review", "refs")
W, H = 1080, 1920


def load(name):
    return Image.open(os.path.join(REF, name)).convert("RGB")


def crop_vertical(src, xf, height_frac=1.0, top_frac=0.0):
    """Take a 9:16 window out of a landscape photo."""
    sh = src.height
    ch = int(round(sh * height_frac))
    top = int(round((sh - ch) * top_frac))
    cw = int(round(ch * W / H))
    x = int(round((src.width - cw) * xf))
    box = (max(0, x), top, min(src.width, x + cw), min(src.height, top + ch))
    return src.crop(box).resize((W, H), Image.LANCZOS)


def grade(im, sat=0.78, warmth=1.0, haze=0.30, glow=0.55, vg=0.32, lift=0.0,
          sky_tint=0.0, cool=0.0, grain=0.012, exposure=1.0):
    a = np.asarray(im).astype(np.float32) / 255.0 * exposure
    lum = (a * np.array([0.299, 0.587, 0.114], np.float32)).sum(2, keepdims=True)
    a = a * sat + lum * (1.0 - sat)

    a = np.clip(a, 0, 1) ** (1.0 - lift)
    a = a * np.array([1.13, 1.02, 0.85], np.float32) * warmth

    hi = np.clip(lum * 1.45 - 0.18, 0, 1)
    sh = np.clip(1 - lum * 1.7, 0, 1)
    a += hi * np.array([0.10, 0.045, -0.02]) + sh * np.array([-0.025, 0.012, 0.045])
    a -= cool * np.array([0.02, 0.0, -0.05])

    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    yn = ys / H
    xn = xs / W

    # soft atmospheric haze around the shoreline / horizon
    band = np.exp(-((yn - 0.44) / 0.20) ** 2) * haze
    a = a * (1 - band[..., None]) + np.array([0.80, 0.74, 0.66], np.float32) * band[..., None]

    # low sun glow, upper right
    d = np.sqrt((xn - 0.80) ** 2 + ((yn - 0.10) * 0.82) ** 2)
    g = np.exp(-(d / 0.30) ** 2) * glow
    a = a + g[..., None] * np.array([0.50, 0.38, 0.22], np.float32)

    # sky tint on the very top
    sky = np.clip((0.20 - yn) / 0.20, 0, 1)[..., None] * sky_tint
    a = a * (1 - sky * 0.35) + np.array([0.62, 0.72, 0.80], np.float32) * sky * 0.35

    # vignette
    r = np.sqrt(((xn - 0.5) * 1.25) ** 2 + ((yn - 0.5) * 0.95) ** 2)
    v = np.clip((r - 0.38) / 0.62, 0, 1) ** 2 * vg
    a = a * (1 - v[..., None])

    if grain > 0:
        rng = np.random.default_rng(7)
        n = rng.normal(0, grain, (H, W, 1)).astype(np.float32)
        a += n

    return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))


def soften(im, radius=0.6):
    return im.filter(ImageFilter.GaussianBlur(radius))


def extend_sky(im, photo_frac=0.85, fade_start=0.155, fade_end=0.27):
    """Replace the top of a packed mountain shot with hazy sky.

    The cliff's top fades into a fog bank, which reads like a high-altitude
    morning and gives the header room to breathe (like the reference art).
    """
    photo_h = int(round(H * photo_frac))
    photo = im.resize((W, photo_h), Image.LANCZOS)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    yn = yy / H
    xn = xx / W

    top = np.array([112, 142, 166], np.float32)
    hor = np.array([222, 200, 170], np.float32)
    t = np.clip(yn / 0.30, 0, 1)[..., None]
    sky = top * (1 - t) + hor * t

    rng = np.random.default_rng(5)
    cloud = np.zeros((H, W), np.float32)
    for cells, amp in ((6, 0.55), (12, 0.3), (24, 0.15)):
        g = rng.random((max(2, int(cells * 0.6)), max(2, cells))).astype(np.float32)
        g = np.asarray(Image.fromarray((g * 255).astype("uint8")).resize((W, H), Image.BICUBIC),
                       dtype=np.float32) / 255.0
        cloud += g * amp
    cloud = (cloud - cloud.min()) / max(1e-6, cloud.max() - cloud.min())
    cloud = np.clip((cloud - 0.45) / 0.4, 0, 1)[..., None]
    sky = sky * (1 - cloud * 0.28) + np.array([236, 233, 226], np.float32) * cloud * 0.28

    d = np.sqrt((xn - 0.78) ** 2 + ((yn - 0.05) * 0.9) ** 2)
    sky += np.exp(-(d / 0.30) ** 2)[..., None] * np.array([80, 55, 25], np.float32)

    canvas = sky.copy()
    alpha = np.clip((yy - H * fade_start) / max(1.0, H * (fade_end - fade_start)), 0, 1)
    alpha = alpha * alpha * (3 - 2 * alpha)
    ph = np.asarray(photo, dtype=np.float32)
    region = canvas[H - photo_h:, :, :]
    a = alpha[H - photo_h:, :, None]
    canvas[H - photo_h:, :, :] = region * (1 - a) + ph * a

    mist = np.exp(-((yn - (fade_start + fade_end) * 0.5) / 0.045) ** 2)[..., None] * 0.30
    canvas = canvas * (1 - mist) + np.array([210, 200, 186], np.float32) * mist

    return Image.fromarray(np.clip(canvas, 0, 255).astype(np.uint8))


def main():
    b3 = load("braies3_big.jpg")
    b5 = load("braies5_big.jpg")
    b6 = load("braies6_hi.jpg")
    b6b = load("braies6_big.jpg")

    plans = [
        # name, source, crop-x, grade kwargs
        ("bg_1", b6, 0.10, dict(sat=0.80, haze=0.34, glow=0.36, vg=0.40, sky_tint=0.26, exposure=0.84)),
        ("bg_2", b6b, 0.30, dict(sat=0.78, haze=0.32, glow=0.40, vg=0.34, sky_tint=0.18, exposure=0.92)),
        ("bg_3", b5, 0.30, dict(sat=0.76, haze=0.34, glow=0.48, vg=0.32, sky_tint=0.22)),
        ("bg_4", b3, 0.30, dict(sat=0.74, haze=0.38, glow=0.52, vg=0.34, lift=0.03)),
        ("bg_5", b6b, 0.42, dict(sat=0.70, haze=0.30, glow=0.40, vg=0.36, cool=0.25, lift=-0.02)),
        ("bg_6", b5, 0.55, dict(sat=0.66, haze=0.30, glow=0.30, vg=0.38, cool=0.55, lift=-0.03)),
    ]

    for name, src, xf, kwargs in plans:
        im = crop_vertical(src, xf)
        im = grade(im, **kwargs)
        if name in ("bg_1", "bg_2"):
            im = extend_sky(im)
        im = soften(im, 0.7)
        im.save(os.path.join(ART, name + ".jpg"), quality=91, subsampling=1)
        print("wrote", name, im.size)

    # dark, blurred hero shot for the library home page
    home = crop_vertical(b6, 0.18)
    home = extend_sky(home)
    home = home.filter(ImageFilter.GaussianBlur(6))
    home = grade(home, sat=0.70, haze=0.24, glow=0.42, vg=0.55, lift=-0.06)
    home = ImageEnhance.Brightness(home).enhance(0.72)
    home.save(os.path.join(ART, "home_bg.jpg"), quality=90, subsampling=1)
    print("wrote home_bg.jpg", home.size)


if __name__ == "__main__":
    main()
