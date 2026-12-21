"""Rebuild bg_1 and the tile/board materials from the reference screenshot.

The reference is 687x1526. We remove the UI/board patches with feathered fills
(they are covered again by our UI), keeping the visible sky/water/cliffs exact.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
REF = r"C:\Users\wsd\.dsh\attachments\v1\objects\75\750f09bcc7b1f55feef16629a71b6bb75c81bed64b70145610c4197b42b4d521"


def fill_rect(img, rect, patch, feather=18):
    x0, y0, x1, y1 = rect
    w, h = x1 - x0, y1 - y0
    p = patch.resize((w, h), Image.LANCZOS)
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rectangle((0, 0, w, h), fill=255)
    if feather > 0:
        m = m.filter(ImageFilter.GaussianBlur(feather))
    img.paste(p, (x0, y0), m)


def paste_strip(base, strip, xy, feather):
    x, y = xy
    w, h = strip.size
    m = Image.new("L", (w, h), 255)
    # feather the edge(s) toward the blurred base
    if feather == "bottom":
        for yy in range(h):
            k = min(1.0, (h - yy) / 24.0)
            ImageDraw.Draw(m).line([(0, yy), (w, yy)], fill=int(255 * k))
    elif feather == "top":
        for yy in range(h):
            k = min(1.0, yy / 24.0)
            ImageDraw.Draw(m).line([(0, yy), (w, yy)], fill=int(255 * k))
    elif feather == "right":
        for xx in range(w):
            k = min(1.0, (w - xx) / 24.0)
            ImageDraw.Draw(m).line([(xx, 0), (xx, h)], fill=int(255 * k))
    elif feather == "left":
        for xx in range(w):
            k = min(1.0, xx / 24.0)
            ImageDraw.Draw(m).line([(xx, 0), (xx, h)], fill=int(255 * k))
    base.paste(strip, (x, y), m)


def main():
    ref = Image.open(REF).convert("RGB")
    game = ref.crop((0, 60, 687, 1466))  # 687x1406
    work = game.copy()

    water = game.crop((0, 1000, 687, 1400)).filter(ImageFilter.GaussianBlur(1.5))

    def patch(rect, feather=22):
        x0, y0, x1, y1 = rect
        w, h = x1 - x0, y1 - y0
        p = water.resize((w, h), Image.LANCZOS)
        m = Image.new("L", (w, h), 0)
        ImageDraw.Draw(m).rectangle((0, 0, w, h), fill=255)
        m = m.filter(ImageFilter.GaussianBlur(feather))
        work.paste(p, (x0, y0), m)

    # remove the reference board + the big yellow button/hint (both are covered
    # again by our own board / button); keep header and score cards, our UI sits
    # exactly on top of them.
    patch((80, 450, 610, 1020), 26)
    patch((55, 1040, 635, 1280), 22)

    arr = np.asarray(work).astype(np.float32) / 255.0
    h, w = arr.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    yn = yy / h
    topg = np.clip((0.13 - yn) / 0.13, 0, 1)[..., None] * 0.05
    botg = np.clip((yn - 0.88) / 0.12, 0, 1)[..., None] * 0.04
    arr = arr * (1 - topg) * (1 - botg)
    work = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8))

    out = work.resize((1080, 2048), Image.LANCZOS)
    out = out.filter(ImageFilter.UnsharpMask(radius=1.0, percent=30, threshold=3))
    out.save(os.path.join(ART, "bg_1.jpg"), quality=93, subsampling=1)
    print("wrote bg_1.jpg", out.size)


if __name__ == "__main__":
    main()
