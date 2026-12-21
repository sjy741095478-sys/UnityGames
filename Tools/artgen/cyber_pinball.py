"""Cyberpunk pinball entry: card frame, thumbnail cleanup, thumb frame."""
import math
import os
from collections import deque

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
W, H = 1200, 312


# ----------------------------------------------------------------------------
# helpers
# ----------------------------------------------------------------------------

def gradient_panel(w, h):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    t = (xx / w) * 0.55 + (yy / h) * 0.45
    c1 = np.array([10, 6, 22], np.float32)
    c2 = np.array([28, 10, 42], np.float32)
    c3 = np.array([12, 18, 38], np.float32)
    img = c1 + (c2 - c1) * t[..., None]
    img = img * 0.75 + c3 * 0.25
    # soft magenta glow left, cyan glow right
    gx = np.exp(-(((xx - w * 0.14) / (w * 0.20)) ** 2 + ((yy - h * 0.5) / (h * 0.7)) ** 2))
    img += gx[..., None] * np.array([50, 8, 40], np.float32)
    gx2 = np.exp(-(((xx - w * 0.86) / (w * 0.18)) ** 2 + ((yy - h * 0.55) / (h * 0.65)) ** 2))
    img += gx2[..., None] * np.array([4, 38, 52], np.float32)
    # soft center glow + fine noise
    center = np.exp(-(((xx - w * 0.52) / (w * 0.34)) ** 2 + ((yy - h * 0.5) / (h * 0.55)) ** 2))
    img += center[..., None] * np.array([26, 8, 38], np.float32)
    rng = np.random.default_rng(4)
    img += rng.normal(0, 2.0, (h, w, 1))
    return np.clip(img, 0, 255)


def panel_mask(w, h, cut=34, margin=4):
    pts = [
        (margin + cut, margin), (w - margin - cut, margin),
        (w - margin, margin + cut), (w - margin, h - margin - cut),
        (w - margin - cut, h - margin), (margin + cut, h - margin),
        (margin, h - margin - cut), (margin, margin + cut),
    ]
    im = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(im)
    d.polygon(pts, fill=255)
    return im, pts


def draw_circuit(d, w, h, side, color):
    """Decorative traces for the left/right caps only."""
    rng = np.random.default_rng(7 if side == "left" else 11)
    x0, x1 = (20, 280) if side == "left" else (w - 280, w - 20)
    for i in range(10):
        x = rng.integers(x0, x1)
        y = rng.integers(30, h - 30)
        seg = rng.integers(25, 90)
        x2 = min(max(x + (seg if side == "left" else -seg), 10), w - 10)
        d.line([x, y, x2, y], fill=color + (95,), width=2)
        d.line([x2, y, x2, y + rng.integers(-35, 35)], fill=color + (80,), width=2)
        d.ellipse([x2 - 3, y - 3, x2 + 3, y + 3], fill=color + (130,))


# ----------------------------------------------------------------------------
# card frame
# ----------------------------------------------------------------------------

def make_card():
    base = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    panel = gradient_panel(W, H)
    mask, pts = panel_mask(W, H)
    base.paste(Image.fromarray(panel.astype(np.uint8)).convert("RGBA"), (0, 0), mask)
    d = ImageDraw.Draw(base)

    # scanlines (subtle CRT texture)
    for y in range(8, H - 8, 6):
        d.line([10, y, W - 10, y], fill=(0, 0, 0, 16), width=1)
    # faint grid at the bottom
    for x in range(10, W, 32):
        d.line([x, H - 70, x, H - 8], fill=(0, 220, 255, 12), width=1)
    for y in range(H - 70, H - 8, 16):
        d.line([10, y, W - 10, y], fill=(0, 220, 255, 12), width=1)

    # circuit traces
    draw_circuit(d, W, H, "left", (255, 40, 180))
    draw_circuit(d, W, H, "right", (40, 220, 255))

    # glitch dashes
    rng = np.random.default_rng(15)
    for i in range(7):
        x = rng.integers(int(W * 0.55), W - 30)
        y = rng.integers(20, 70)
        ln = rng.integers(20, 60)
        d.line([x, y, x + ln, y], fill=(255, 30, 170, 120), width=2)

    # neon border: magenta outside, cyan inside
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.line(pts + [pts[0]], fill=(255, 20, 160, 210), width=9, joint="curve")
    gd.line(pts + [pts[0]], fill=(40, 230, 255, 190), width=2, joint="curve")
    glow = glow.filter(ImageFilter.GaussianBlur(7))
    base = Image.alpha_composite(glow, base)
    d = ImageDraw.Draw(base)
    d.line(pts + [pts[0]], fill=(255, 45, 185, 255), width=3, joint="curve")
    inner = [(x + (6 if x < W / 2 else -6), y + (4 if y < H / 2 else -4)) for x, y in pts]
    d.line(inner + [inner[0]], fill=(45, 225, 255, 220), width=2, joint="curve")

    # tiny corner brackets
    for cx, cy, sx, sy in ((14, 14, 1, 1), (W - 14, 14, -1, 1), (14, H - 14, 1, -1), (W - 14, H - 14, -1, -1)):
        d.line([cx, cy, cx + 26 * sx, cy], fill=(255, 60, 200, 180), width=3)
        d.line([cx, cy, cx, cy + 18 * sy], fill=(60, 230, 255, 180), width=3)

    base.save(os.path.join(ART, "card_pinball.png"))
    print("wrote card_pinball.png", base.size)


# ----------------------------------------------------------------------------
# thumbnail cleanup
# ----------------------------------------------------------------------------

def clean_thumb():
    src = os.path.join(ROOT, "_review", "pinball_original.png")
    if not os.path.exists(src):
        src = os.path.join(ART, "thumb_pinball_v2.png")
    img = Image.open(src).convert("RGBA")
    arr = np.array(img)
    h, w = arr.shape[:2]
    rgb = arr[..., :3].astype(np.int16)
    mn = rgb.min(2)
    mx = rgb.max(2)
    # light, low-saturation background (also catches the semi-transparent white haze)
    bg = (mn > 188) & ((mx - mn) < 32)

    visited = np.zeros((h, w), bool)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if bg[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if bg[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))

    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and bg[ny, nx] and not visited[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    alpha = arr[..., 3].astype(np.float32)
    alpha[visited] = 0
    # feather the cut edge a touch
    mask_img = Image.fromarray((alpha > 0).astype(np.uint8) * 255, "L").filter(ImageFilter.MinFilter(3))
    mask_img = mask_img.filter(ImageFilter.GaussianBlur(0.9))
    alpha = np.minimum(alpha, np.asarray(mask_img, dtype=np.float32))
    arr[..., 3] = alpha.astype(np.uint8)

    clean = Image.fromarray(arr, "RGBA")
    bbox = clean.getbbox()
    clean = clean.crop(bbox)
    # square canvas with a small margin
    side = max(clean.width, clean.height)
    pad = int(side * 0.10)
    canvas = Image.new("RGBA", (side + pad * 2, side + pad * 2), (0, 0, 0, 0))
    canvas.alpha_composite(clean, (pad + (side - clean.width) // 2, pad + (side - clean.height) // 2))
    canvas = canvas.resize((512, 512), Image.LANCZOS)
    canvas.save(os.path.join(ART, "thumb_pinball_v2.png"))
    print("wrote thumb_pinball_v2.png", canvas.size, "bbox", bbox)


# ----------------------------------------------------------------------------
# thumb frame
# ----------------------------------------------------------------------------

def make_thumb_frame(size=512):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cut = 40
    m = 8
    pts = [(m + cut, m), (size - m - cut, m), (size - m, m + cut), (size - m, size - m - cut),
           (size - m - cut, size - m), (m + cut, size - m), (m, size - m - cut), (m, m + cut)]
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.line(pts + [pts[0]], fill=(255, 30, 175, 200), width=12, joint="curve")
    gd.line(pts + [pts[0]], fill=(40, 230, 255, 160), width=3, joint="curve")
    glow = glow.filter(ImageFilter.GaussianBlur(9))
    img = Image.alpha_composite(img, glow)
    d = ImageDraw.Draw(img)
    d.line(pts + [pts[0]], fill=(255, 55, 195, 255), width=4, joint="curve")
    d.line(pts + [pts[0]], fill=(45, 225, 255, 230), width=1, joint="curve")
    # corner ticks
    for cx, cy, sx, sy in ((m + 6, m + 6, 1, 1), (size - m - 6, m + 6, -1, 1),
                           (m + 6, size - m - 6, 1, -1), (size - m - 6, size - m - 6, -1, -1)):
        d.line([cx, cy, cx + 34 * sx, cy], fill=(45, 225, 255, 200), width=3)
        d.line([cx, cy, cx, cy + 24 * sy], fill=(255, 55, 195, 200), width=3)
    img.save(os.path.join(ART, "thumb_frame_cyber.png"))
    print("wrote thumb_frame_cyber.png", img.size)


if __name__ == "__main__":
    make_card()
    clean_thumb()
    make_thumb_frame()
