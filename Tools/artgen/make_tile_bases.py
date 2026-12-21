"""Remove only the painted digits from the reference tiles, then tint.

The bevel, stone face and drop shadow are kept 1:1; the digit is diffused away
from the surrounding face pixels. 2/4/16/128 keep their baked digits; all other
values reuse these bases with a tint and get their digit drawn at runtime.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
REF = r"C:\Users\wsd\.dsh\attachments\v1\objects\75\750f09bcc7b1f55feef16629a71b6bb75c81bed64b70145610c4197b42b4d521"

TILES = {
    "beige": (99, 539, 207, 647),
    "orange": (356, 539, 464, 647),
    "gold": (478, 665, 586, 773),
}


def number_mask(a, kind):
    h, w = a.shape[:2]
    box = {
        "beige": (32, 34, 70, 84),
        "orange": (4, 24, 94, 90),
        "gold": (2, 26, 104, 94),
    }[kind]
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rectangle(box, fill=255)
    return np.asarray(m) > 127


def diffuse(a, mask, iterations=220):
    h, w = a.shape[:2]
    face = a[~mask]
    # robust face colour: median of the unmasked face pixels
    base = np.median(face, axis=0)
    out = a.astype(np.float32).copy()
    out[mask] = base
    for _ in range(iterations):
        avg = (np.roll(out, 1, 0) + np.roll(out, -1, 0) +
               np.roll(out, 1, 1) + np.roll(out, -1, 1)) * 0.25
        out[mask] = avg[mask]
    rng = np.random.default_rng(5)
    out[mask] += rng.normal(0, 1.8, (int(mask.sum()), 3))
    return np.clip(out, 0, 255).astype(np.uint8)


def make_base(crop, kind):
    im = Image.open(REF).convert("RGB").crop(crop)
    a = np.asarray(im).astype(np.float32)
    mask = number_mask(a, kind)
    clean = diffuse(a, mask).astype(np.float32)

    # subtle face lighting + fine grain, no tiled strips (avoids banding)
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32)
    grad = ((0.5 - yy / a.shape[0]) * 5.0)[:, :, None]
    rng = np.random.default_rng(31)
    grain = rng.normal(0, 2.0, (a.shape[0], a.shape[1], 3))
    clean[mask] += (grad + grain)[mask]

    out = Image.fromarray(np.clip(clean, 0, 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS)
    out = out.filter(ImageFilter.UnsharpMask(radius=1.1, percent=55, threshold=2))
    out.save(os.path.join(ART, f"tile_base_{kind}.png"))
    return out


def tint(im, rgb):
    a = np.asarray(im).astype(np.float32) * np.array(rgb, np.float32)[None, None, :]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def main():
    bases = {k: make_base(v, k) for k, v in TILES.items()}
    plan = {
        8: ("beige", (1.06, 0.89, 0.70)),
        32: ("orange", (0.97, 0.88, 0.79)),
        64: ("orange", (0.91, 0.79, 0.68)),
        256: ("gold", (0.99, 0.93, 0.86)),
        512: ("gold", (0.95, 0.85, 0.74)),
        1024: ("gold", (0.88, 0.78, 0.66)),
        2048: ("gold", (0.98, 0.90, 0.80)),
        4096: ("gold", (0.78, 0.68, 0.58)),
        8192: ("gold", (0.70, 0.61, 0.52)),
    }
    for v, (b, rgb) in plan.items():
        tint(bases[b], rgb).save(os.path.join(ART, f"tile_{v}.png"))
    print("wrote derived tiles", len(plan))


if __name__ == "__main__":
    main()
