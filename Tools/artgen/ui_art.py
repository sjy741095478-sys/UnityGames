"""Generate the 2048 UI art set (warm wood / stone / gold style).

All sprites are plain PNGs in Assets/Resources/Art. The script is deterministic
so the whole set can be regenerated after tweaking constants.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = r"E:\workbuddy_space\2048-SJY"
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
FONT_DIR = os.path.join(ROOT, "_review", "fonts")
OUT_TMP = os.path.join(ROOT, "_review", "gen")

os.makedirs(OUT_TMP, exist_ok=True)

FONT_SERIF_CN = os.path.join(FONT_DIR, "NotoSerifSC-Bold.ttf")
FONT_DISPLAY = os.path.join(FONT_DIR, "Gelasio-Bold.ttf")
FONT_TILE = os.path.join(FONT_DIR, "Tinos-Bold.ttf")


# ----------------------------------------------------------------------------
# small helpers
# ----------------------------------------------------------------------------

def clip01(a):
    return np.clip(a, 0.0, 1.0)


def smoothstep(t):
    t = clip01(t)
    return t * t * (3.0 - 2.0 * t)


def sdf_round_rect(w, h, radius, inset=0.0, cx=None, cy=None):
    """Signed distance (negative inside) of a rounded rect, in pixels."""
    if cx is None:
        cx = w * 0.5
    if cy is None:
        cy = h * 0.5
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    xs = xs + 0.5 - cx
    ys = ys + 0.5 - cy
    hw = w * 0.5 - inset
    hh = h * 0.5 - inset
    rad = max(0.5, radius - inset * 0.5)
    qx = np.abs(xs) - (hw - rad)
    qy = np.abs(ys) - (hh - rad)
    outside = np.sqrt(np.maximum(qx, 0.0) ** 2 + np.maximum(qy, 0.0) ** 2)
    inside = np.minimum(np.maximum(qx, qy), 0.0)
    return outside + inside - rad


def aa_from_sdf(d):
    return clip01(0.5 - d)


def smooth_noise(w, h, gw, gh, seed):
    rng = np.random.default_rng(seed)
    arr = rng.random((max(2, gh), max(2, gw))).astype(np.float32)
    img = Image.fromarray((arr * 255).astype(np.uint8))
    img = img.resize((w, h), Image.BICUBIC)
    return np.asarray(img, dtype=np.float32) / 255.0


def fbm(w, h, base=6, octaves=5, seed=0, stretch=(1.0, 1.0)):
    total = np.zeros((h, w), np.float32)
    amp = 1.0
    norm = 0.0
    for i in range(octaves):
        gw = max(2, int(round(base * (2 ** i) / stretch[0])))
        gh = max(2, int(round(base * (2 ** i) / stretch[1])))
        total += smooth_noise(w, h, gw, gh, seed + i * 17) * amp
        norm += amp
        amp *= 0.52
    return total / norm


def radial(w, h, cx, cy, radius, power=2.0):
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xs - cx) / radius) ** 2 + ((ys - cy) / radius) ** 2)
    return np.clip(1.0 - d, 0.0, 1.0) ** power


def save_rgba(rgb, alpha, name, size=None):
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)
    alpha = np.clip(alpha, 0, 1)
    img = Image.fromarray(np.dstack([rgb, (alpha * 255).astype(np.uint8)]), "RGBA")
    if size is not None and (img.width, img.height) != size:
        img = img.resize(size, Image.LANCZOS)
    img.save(os.path.join(ART, name))
    print("wrote", name, img.size)


def over(base_rgb, base_a, top_rgb, top_a):
    """Premultiplied-style 'source over' on straight-alpha buffers."""
    out_a = top_a + base_a * (1.0 - top_a)
    safe = np.maximum(out_a, 1e-6)
    out_rgb = (top_rgb * top_a[..., None] + base_rgb * base_a[..., None] * (1.0 - top_a[..., None])) / safe[..., None]
    return out_rgb, out_a


# ----------------------------------------------------------------------------
# textures
# ----------------------------------------------------------------------------

def wood_texture(w, h, base=(112, 80, 58), dark=(62, 42, 30), seed=3, strength=1.0):
    """Vertical wood grain with soft streaks and a couple of knots."""
    x = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    y = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]

    warp = fbm(w, h, base=4, octaves=4, seed=seed, stretch=(1.0, 2.4))
    streak = fbm(w, h, base=10, octaves=4, seed=seed + 5, stretch=(0.35, 3.0))
    rings = 0.5 + 0.5 * np.sin((x * 46.0 + warp * 7.0 + streak * 2.2) * math.pi * 2.0)
    rings = rings ** 2.4

    fine = fbm(w, h, base=18, octaves=3, seed=seed + 9, stretch=(0.5, 2.0))

    t = np.clip(0.22 + rings * 0.55 + (streak - 0.5) * 0.35 + (fine - 0.5) * 0.18, 0, 1)
    t = t * strength
    darkc = np.array(dark, np.float32)
    basec = np.array(base, np.float32)
    rgb = darkc[None, None, :] + (basec - darkc)[None, None, :] * t[..., None]

    # a couple of soft knots
    for cx, cy, r in ((0.24, 0.31, 0.11), (0.78, 0.72, 0.14)):
        k = radial(w, h, cx * w, cy * h, r * w, power=1.4)
        knot = 0.5 + 0.5 * np.sin(np.sqrt(((x - cx) ** 2 + (y - cy) ** 2)) * 260.0)
        rgb = rgb * (1 - (0.22 * k * knot)[..., None])
    return rgb


def stone_texture(base_rgb, w, h, seed=11, amount=0.05):
    """Very soft mottling, like smooth carved stone / painted wood."""
    mott = fbm(w, h, base=3, octaves=3, seed=seed)
    fine = smooth_noise(w, h, max(2, w // 14), max(2, h // 14), seed + 3)
    grain = (mott - 0.5) * 0.70 + (fine - 0.5) * 0.30
    rgb = np.array(base_rgb, np.float32)[None, None, :] * (1.0 + grain[..., None] * amount * 2.0)
    return rgb


# ----------------------------------------------------------------------------
# shading
# ----------------------------------------------------------------------------

def plate_light(d, bevel, ambient=0.94, diffuse=0.30, spec=0.0):
    t = clip01(-d / max(1.0, bevel))
    height = smoothstep(t)
    gy, gx = np.gradient(height)
    nx = -gx * bevel
    ny = -gy * bevel
    nz = np.ones_like(nx)
    nrm = np.sqrt(nx * nx + ny * ny + 1.0)
    lx, ly, lz = -0.42, -0.78, 0.46
    ln = math.sqrt(lx * lx + ly * ly + lz * lz)
    ndl = (nx * lx + ny * ly + nz * lz) / (nrm * ln)
    shade = ambient + diffuse * (ndl - 0.55)
    specv = np.clip(ndl, 0.0, 1.0) ** 26
    return shade, specv


def make_tile(value, color, name, size=512):
    r = int(size * 0.185)
    bevel = size * 0.11
    base = np.array(color, np.float32)

    tex = stone_texture(base, size, size, seed=100 + value, amount=0.14)
    rgb = tex.copy()

    d = sdf_round_rect(size, size, r, inset=size * 0.008)
    alpha = aa_from_sdf(d)

    # raised stone plate: crisp bevel facets, large flat face
    t = clip01(-d / bevel)
    height = smoothstep(t)
    gy, gx = np.gradient(height)
    nx = -gx * bevel
    ny = -gy * bevel
    nz = np.ones_like(nx)
    nrm = np.sqrt(nx * nx + ny * ny + 1.0)
    lx, ly, lz = -0.50, -0.78, 0.40
    ln = math.sqrt(lx * lx + ly * ly + lz * lz)
    ndl = np.clip((nx * lx + ny * ly + nz * lz) / (nrm * ln), 0.0, 1.0)

    rgb = rgb * (0.62 + 0.70 * ndl)[..., None]

    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    yn = yy / size

    # directional bevel shading
    down = clip01((yn - 0.40) / 0.60) * clip01(-d / bevel) * 0.28
    rgb *= (1.0 - down[..., None])
    up = clip01((0.56 - yn) / 0.56) * clip01(-d / bevel) * 0.12
    rgb += up[..., None] * base * 0.9

    # crease at the face border
    crease = np.exp(-((t - 0.97) / 0.06) ** 2)
    dark_crease = crease * clip01((0.50 - yn) / 0.50) * 0.14
    light_crease = crease * clip01((yn - 0.50) / 0.50) * 0.12
    rgb *= (1.0 - dark_crease[..., None])
    rgb += light_crease[..., None] * base * 0.6

    # subtle face sheen
    face = radial(size, size, size * 0.44, size * 0.38, size * 0.80, power=2.0)
    rgb += (face * 8.0)[..., None]

    # thin dark outline + thin lit rim top-left
    rim = clip01(1.0 - (-d) / (size * 0.009))
    rgb *= (1.0 - rim[..., None] * 0.55)
    xn = xx / size
    tl = np.clip(((0.5 - xn) + (0.5 - yn)) * 1.35, 0, 1)
    rgb += (rim * tl)[..., None] * 30.0
    rgb *= (1.0 - (rim * (1.0 - tl))[..., None] * 0.25)

    bottom = clip01((yn - 0.84) / 0.16) * clip01(-d / (size * 0.05))
    rgb *= (1.0 - bottom[..., None] * 0.12)

    rgb += np.random.default_rng(200 + value).normal(0, 1.6, (size, size, 1))

    save_rgba(rgb, alpha, name, (size, size))


# ----------------------------------------------------------------------------
# board
# ----------------------------------------------------------------------------

def make_board(size=1024):
    radius = int(size * 0.076)
    d = sdf_round_rect(size, size, radius)
    alpha = aa_from_sdf(d)

    # sunlit outer frame
    rgb = wood_texture(size, size, base=(150, 118, 88), dark=(85, 62, 45), seed=7, strength=0.30)
    rgb = rgb * (0.86 + 0.30 * radial(size, size, size * 0.34, size * 0.18, size * 1.05, power=1.6))[..., None]

    shade, spec = plate_light(d, size * 0.040, ambient=0.86, diffuse=0.55, spec=0.25)
    rgb = rgb * shade[..., None] + spec[..., None] * 16.0

    # outer dark edge
    edge = clip01(1.0 - (-d) / (size * 0.014))
    rgb *= (1.0 - edge[..., None] * 0.24)

    # inner play field, clearly sunk into the frame
    inset = size * 0.027
    inner_r = radius - inset * 0.30
    di = sdf_round_rect(size, size, inner_r, inset=inset)
    field_a = aa_from_sdf(di)
    field = wood_texture(size, size, base=(110, 84, 64), dark=(46, 34, 25), seed=21, strength=0.38)
    field *= 1.00

    # recessed bevel: dark at the top/left, subtle light at the bottom/right
    t = clip01(-di / (size * 0.035))
    h = smoothstep(t)
    gy, gx = np.gradient(h)
    bevel_px = size * 0.035
    nx = -gx * bevel_px
    ny = -gy * bevel_px
    nz = np.ones_like(nx)
    nrm = np.sqrt(nx * nx + ny * ny + 1.0)
    lx, ly, lz = -0.42, -0.80, 0.42
    ndl = np.clip((nx * lx + ny * ly + nz * lz) / nrm, 0.0, 1.0)
    field *= (0.96 + 0.10 * ndl)[..., None]

    # contact shadow inside the recess
    ao = np.exp(-((di + size * 0.010) / (size * 0.026)) ** 2)
    field *= (1.0 - ao[..., None] * 0.10)

    # bright lip on the frame's inner edge (top-left mostly)
    lip = clip01(1.0 - np.abs(di + size * 0.003) / (size * 0.006))
    lip *= clip01((0.45 - np.linspace(0, 1, size, dtype=np.float32))[:, None] / 0.45)
    field += lip[..., None] * 40.0

    rgb, alpha = over(rgb, alpha, np.clip(field, 0, 255), field_a)

    # outer rim light (top-left)
    top_rim = clip01(1.0 - np.abs(d + size * 0.005) / (size * 0.011))
    yy = np.linspace(0, 1, size, dtype=np.float32)[:, None]
    top_rim *= clip01((0.55 - yy) / 0.55)
    rgb += top_rim[..., None] * 18.0

    save_rgba(rgb, alpha, "panel_board.png", (size, size))


def make_cell(size=256):
    r = int(size * 0.17)
    bevel = size * 0.115
    d = sdf_round_rect(size, size, r, inset=size * 0.008)
    alpha = aa_from_sdf(d) * 0.62

    rgb = stone_texture((120, 90, 66), size, size, seed=31, amount=0.20)

    # carved well: edge high, center low
    t = clip01(-d / bevel)
    height = 1.0 - smoothstep(t)
    gy, gx = np.gradient(height)
    nx = -gx * bevel
    ny = -gy * bevel
    nz = np.ones_like(nx)
    nrm = np.sqrt(nx * nx + ny * ny + 1.0)
    lx, ly, lz = -0.5, -0.8, 0.42
    ln = math.sqrt(lx * lx + ly * ly + lz * lz)
    ndl = np.clip((nx * lx + ny * ly + nz * lz) / (nrm * ln), 0.0, 1.0)

    rgb = rgb * (0.65 + 0.45 * ndl)[..., None]

    ao = np.exp(-((t - 0.12) / 0.22) ** 2) * 0.14
    rgb *= (1.0 - ao[..., None])

    yy = np.linspace(0, 1, size, dtype=np.float32)[:, None]
    lip = clip01((yy - 0.72) / 0.28) * clip01(-d / (size * 0.05))
    rgb += lip[..., None] * 16.0

    top = clip01((0.30 - yy) / 0.30) * clip01(-d / (size * 0.05))
    rgb *= (1.0 - top[..., None] * 0.22)

    rim = clip01(1.0 - (-d) / (size * 0.010))
    rgb *= (1.0 - rim[..., None] * 0.35)

    save_rgba(rgb, alpha, "cell_empty.png", (size, size))


# ----------------------------------------------------------------------------
# cards / buttons / frames
# ----------------------------------------------------------------------------

def make_stat_card(name, top_color, bottom_color, border=(196, 166, 116)):
    w, h = 512, 256
    r = int(h * 0.135)
    d = sdf_round_rect(w, h, r, inset=4)
    alpha = aa_from_sdf(d)

    yy = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    top = np.array(top_color, np.float32)[None, None, :]
    bot = np.array(bottom_color, np.float32)[None, None, :]
    rgb = np.broadcast_to(top + (bot - top) * yy, (h, w, 3)).copy()

    noise = fbm(w, h, base=5, octaves=4, seed=41)
    rgb *= (0.97 + (noise - 0.5)[..., None] * 0.10)

    shade, spec = plate_light(d, 10, ambient=0.97, diffuse=0.18)
    rgb = rgb * shade[..., None]

    # inner top gloss
    gloss = np.exp(-((np.linspace(0, 1, h, dtype=np.float32)[:, None] - 0.12) / 0.10) ** 2) * 0.16
    rgb = rgb * (1 + gloss[..., None])

    # gold border (reads as ~1.5px on a phone)
    b = np.array(border, np.float32)
    ring = clip01(1.0 - np.abs(d + 3.2) / 3.4)
    rgb = rgb * (1 - ring[..., None] * 0.8) + b[None, None, :] * ring[..., None] * 0.8
    outer = clip01(1.0 - np.abs(d + 1.0) / 1.6)
    rgb *= (1.0 - outer[..., None] * 0.45)
    ring2 = clip01(1.0 - np.abs(d + 11.0) / 1.6) * 0.18
    rgb += b[None, None, :] * ring2[..., None]

    save_rgba(rgb, alpha, name, (w, h))


def make_button(name, size=(1024, 192), base=(214, 165, 64), border=(122, 80, 24), radius_frac=0.5):
    w, h = size
    r = int(h * radius_frac)
    d = sdf_round_rect(w, h, r, inset=3)
    alpha = aa_from_sdf(d)

    yy = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    top = np.array([min(255, c * 1.16) for c in base], np.float32)
    bot = np.array([c * 0.78 for c in base], np.float32)
    rgb = top[None, None, :] + (bot - top)[None, None, :] * yy
    rgb = np.broadcast_to(rgb, (h, w, 3)).copy()

    noise = fbm(w, h, base=7, octaves=4, seed=51, stretch=(0.5, 2.0))
    rgb *= (0.985 + (noise - 0.5)[..., None] * 0.06)

    shade, spec = plate_light(d, h * 0.12, ambient=1.0, diffuse=0.22, spec=0.4)
    rgb = rgb * shade[..., None] + spec[..., None] * 16.0

    # top gloss band
    gloss = np.exp(-((np.linspace(0, 1, h, dtype=np.float32)[:, None] - 0.13) / 0.16) ** 2)
    rgb += gloss[..., None] * 18.0

    # bottom inner shadow
    low = clip01((np.linspace(0, 1, h, dtype=np.float32)[:, None] - 0.72) / 0.28)
    rgb *= (1.0 - low[..., None] * 0.13)

    # outer border
    br = np.array(border, np.float32)
    ring = clip01(1.0 - np.abs(d + 2.5) / 3.0)
    rgb = rgb * (1 - ring[..., None] * 0.9) + br[None, None, :] * ring[..., None] * 0.9

    save_rgba(rgb, alpha, name, size)


def make_badge(size=512):
    radius = int(size * 0.20)
    out_d = sdf_round_rect(size, size, radius, inset=size * 0.045)
    alpha = aa_from_sdf(out_d)

    # brushed gold frame
    yy = np.linspace(0, 1, size, dtype=np.float32)[:, None, None]
    top = np.array([238, 209, 158], np.float32)
    bot = np.array([126, 88, 42], np.float32)
    gold = np.broadcast_to(top + (bot - top) * yy, (size, size, 3)).copy()
    gold *= (0.96 + (fbm(size, size, base=12, octaves=3, seed=61) - 0.5)[..., None] * 0.10)
    shade, spec = plate_light(out_d, size * 0.060, ambient=0.90, diffuse=0.65, spec=0.5)
    gold = gold * shade[..., None] + spec[..., None] * 40.0

    # two engraved lines
    for inset, width, dark in ((size * 0.075, 1.8, 0.42), (size * 0.112, 1.3, 0.32)):
        dd = sdf_round_rect(size, size, radius - inset * 0.4, inset=inset)
        line = clip01(1.0 - np.abs(dd) / width)
        gold *= (1 - line[..., None] * dark)

    # outer dark edge
    edge = clip01(1.0 - (-out_d) / (size * 0.010))
    gold *= (1 - edge[..., None] * 0.55)

    # inner dark panel
    inset2 = size * 0.135
    inner_r = radius - inset2 * 0.45
    di = sdf_round_rect(size, size, inner_r, inset=inset2)
    inner_a = aa_from_sdf(di)
    panel = wood_texture(size, size, base=(86, 58, 41), dark=(38, 25, 18), seed=71, strength=1.0)
    panel *= 0.72

    # heavy inner shadow at top/left
    t = clip01(-di / (size * 0.06))
    h = smoothstep(t)
    gy, gx = np.gradient(h)
    nrm = np.sqrt((-gx * 20) ** 2 + (-gy * 20) ** 2 + 1)
    ndl = ((-gx * 20) * -0.42 + (-gy * 20) * -0.78 + 0.46) / nrm
    panel *= (0.55 + 0.55 * np.clip(1 - ndl, 0, 1))[..., None]
    ao = np.exp(-((di + size * 0.012) / (size * 0.04)) ** 2)
    panel *= (1 - ao[..., None] * 0.45)

    # inner gold lip
    lip = clip01(1.0 - np.abs(di + size * 0.004) / (size * 0.007))
    panel += lip[..., None] * np.array([120, 90, 48], np.float32)

    rgb, alpha = over(gold, alpha, np.clip(panel, 0, 255), inner_a)

    # character
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 255).astype(np.uint8),
                                     (alpha * 255).astype(np.uint8)]), "RGBA")
    draw = ImageDraw.Draw(img)
    font = ImageFont.truetype(FONT_SERIF_CN, int(size * 0.47))
    text = "俊"
    bbox = draw.textbbox((0, 0), text, font=font)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    tx = (size - tw) / 2 - bbox[0]
    ty = (size - th) / 2 - bbox[1] + size * 0.01

    # shadow + warm cream glyph with slight bevel
    shadow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.text((tx + size * 0.012, ty + size * 0.02), text, font=font, fill=(20, 10, 4, 170))
    shadow = shadow.filter(ImageFilter.GaussianBlur(size * 0.012))
    img = Image.alpha_composite(img, shadow)
    draw = ImageDraw.Draw(img)
    draw.text((tx, ty), text, font=font, fill=(244, 232, 210, 255))
    draw.text((tx, ty - size * 0.004), text, font=font, fill=(255, 249, 236, 110))

    img.save(os.path.join(ART, "badge_gold.png"))
    print("wrote badge_gold.png", img.size)


# ----------------------------------------------------------------------------
# round buttons
# ----------------------------------------------------------------------------

def gear_points(cx, cy, r_out, r_in, teeth=8, tooth=0.42):
    pts = []
    step = math.pi * 2 / teeth
    for i in range(teeth):
        a = i * step
        half = step * tooth
        for da, rr in ((-half, r_in), (-half * 0.72, r_out), (half * 0.72, r_out), (half, r_in)):
            pts.append((cx + math.cos(a + da) * rr, cy + math.sin(a + da) * rr))
        # valley arc
        for k in range(3):
            aa = a + half + (step - 2 * half) * (k + 1) / 4
            pts.append((cx + math.cos(aa) * r_in, cy + math.sin(aa) * r_in))
    return pts


def make_round_button(name, glyph):
    ss = 4
    S = 256 * ss
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = cy = S / 2
    R = S * 0.468

    # dark outer shadow ring / rim
    d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=(9, 46, 70, 255))
    d.ellipse([cx - R * 0.965, cy - R * 0.965, cx + R * 0.965, cy + R * 0.965], fill=(112, 206, 235, 255))
    d.ellipse([cx - R * 0.90, cy - R * 0.90, cx + R * 0.90, cy + R * 0.90], fill=(38, 126, 165, 255))

    # blue face gradient via vertical shading
    face = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    fd = ImageDraw.Draw(face)
    fd.ellipse([cx - R * 0.875, cy - R * 0.875, cx + R * 0.875, cy + R * 0.875], fill=(66, 155, 183, 255))
    face_arr = np.asarray(face).astype(np.float32)
    yy = np.linspace(0, 1, S, dtype=np.float32)[:, None, None]
    grad = (1.10 - 0.34 * yy)
    face_arr[..., :3] = np.clip(face_arr[..., :3] * grad, 0, 255)
    face = Image.fromarray(face_arr.astype(np.uint8), "RGBA")
    img = Image.alpha_composite(img, face)
    d = ImageDraw.Draw(img)

    # top gloss
    gloss = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.ellipse([cx - R * 0.64, cy - R * 0.82, cx + R * 0.64, cy - R * 0.10], fill=(255, 255, 255, 64))
    gloss = gloss.filter(ImageFilter.GaussianBlur(S * 0.02))
    img = Image.alpha_composite(img, gloss)
    d = ImageDraw.Draw(img)

    # glyph shadow
    glyph_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    g = ImageDraw.Draw(glyph_layer)

    if glyph == "pause":
        bw, bh = S * 0.072, S * 0.30
        rad = bw * 0.45
        for sx in (-1, 1):
            x0 = cx + sx * S * 0.088 - bw / 2
            g.rounded_rectangle([x0, cy - bh / 2, x0 + bw, cy + bh / 2], radius=rad, fill=(255, 250, 240, 255))
    elif glyph == "play":
        pts = [(cx - S * 0.075, cy - S * 0.15), (cx - S * 0.075, cy + S * 0.15), (cx + S * 0.155, cy)]
        g.polygon(pts, fill=(255, 250, 240, 255))
    elif glyph == "back":
        pts = [(cx - S * 0.155, cy), (cx - S * 0.005, cy - S * 0.145), (cx - S * 0.005, cy + S * 0.145)]
        g.polygon(pts, fill=(240, 250, 255, 255))
        g.rounded_rectangle([cx + S * 0.035, cy - S * 0.145, cx + S * 0.10, cy + S * 0.145],
                            radius=S * 0.028, fill=(240, 250, 255, 255))
    elif glyph == "gear":
        pts = gear_points(cx, cy, S * 0.185, S * 0.135, teeth=8, tooth=0.40)
        g.polygon(pts, fill=(255, 250, 240, 255))
        g.ellipse([cx - S * 0.145, cy - S * 0.145, cx + S * 0.145, cy + S * 0.145], fill=(255, 250, 240, 255))
        g.ellipse([cx - S * 0.07, cy - S * 0.07, cx + S * 0.07, cy + S * 0.07], fill=(66, 155, 183, 255))

    # soft dark shadow then glyph
    shadow = glyph_layer.filter(ImageFilter.GaussianBlur(S * 0.008))
    shadow_arr = np.asarray(shadow).astype(np.float32)
    shadow_arr[..., :3] = np.array([16, 52, 74], np.float32)
    shadow_arr[..., 3] *= 0.55
    shadow = Image.fromarray(shadow_arr.astype(np.uint8), "RGBA")
    img = Image.alpha_composite(img, Image.new("RGBA", (S, S), (0, 0, 0, 0)))
    shifted = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    shifted.paste(shadow, (0, int(S * 0.012)), shadow)
    img = Image.alpha_composite(img, shifted)
    img = Image.alpha_composite(img, glyph_layer)

    # inner ring highlight at the bottom
    d = ImageDraw.Draw(img)
    d.arc([cx - R * 0.90, cy - R * 0.90, cx + R * 0.90, cy + R * 0.90], 20, 160, fill=(220, 248, 255, 90),
          width=int(S * 0.008))

    img = img.resize((256, 256), Image.LANCZOS)
    img.save(os.path.join(ART, name))
    print("wrote", name, img.size)


# ----------------------------------------------------------------------------
# modal / home cards / shadows
# ----------------------------------------------------------------------------

def make_panel(name, w, h, radius_frac=0.10, wood=True, translucent=False):
    radius = int(min(w, h) * radius_frac)
    d = sdf_round_rect(w, h, radius, inset=3)
    alpha = aa_from_sdf(d)
    if translucent:
        alpha *= 0.92

    rgb = wood_texture(w, h, base=(98, 68, 49), dark=(46, 30, 21), seed=81, strength=0.45)
    rgb *= 0.88

    shade, spec = plate_light(d, min(w, h) * 0.04, ambient=0.96, diffuse=0.30)
    rgb = rgb * shade[..., None]

    # inner inset panel
    inset = min(w, h) * 0.055
    di = sdf_round_rect(w, h, radius - inset * 0.35, inset=inset)
    inner = np.exp(-((di + inset * 0.2) / (min(w, h) * 0.02)) ** 2)
    rgb *= (1 - inner[..., None] * 0.35)

    # gold double border
    gold = np.array([214, 180, 122], np.float32)
    for off, wid, a in ((4.0, 2.2, 0.95), (13.0, 1.2, 0.45)):
        ring = clip01(1.0 - np.abs(d + off) / wid)
        rgb = rgb * (1 - ring[..., None] * a) + gold[None, None, :] * ring[..., None] * a

    # top gloss
    y = np.linspace(0, 1, h, dtype=np.float32)[:, None]
    gloss = np.exp(-((y - 0.10) / 0.10) ** 2) * 0.18
    rgb = rgb * (1 + gloss[..., None])

    save_rgba(rgb, alpha, name, (w, h))


def make_home_card(name, translucent=False):
    w, h = 768, 256
    radius = int(h * 0.22)
    d = sdf_round_rect(w, h, radius, inset=3)
    alpha = aa_from_sdf(d)
    if translucent:
        alpha *= 0.72

    rgb = wood_texture(w, h, base=(104, 73, 52), dark=(50, 33, 23), seed=91, strength=0.45)
    rgb *= 0.90

    shade, spec = plate_light(d, 12, ambient=0.98, diffuse=0.25)
    rgb = rgb * shade[..., None]

    # left icon well
    well = sdf_round_rect(w, h, radius - 10, inset=0)
    x0, x1 = w * 0.045, w * 0.25
    ys, xs = np.mgrid[0:h, 0:w]
    inwell = (xs > x0) & (xs < x1) & (ys > h * 0.14) & (ys < h * 0.86)
    rgb[inwell] *= 0.72

    gold = np.array([206, 172, 116], np.float32)
    ring = clip01(1.0 - np.abs(d + 3.0) / 2.2)
    rgb = rgb * (1 - ring[..., None] * 0.9) + gold[None, None, :] * ring[..., None] * 0.9

    # right chevron glow
    chev = radial(w, h, w * 0.94, h * 0.5, h * 0.55, power=2.0) * 0.10
    rgb += chev[..., None] * 60

    save_rgba(rgb, alpha, name, (w, h))


def make_shadow_round(size=256):
    d = sdf_round_rect(size, size, size * 0.16)
    a = np.clip((size * 0.02 - d) / (size * 0.075), 0.0, 1.0) * 0.85
    img = Image.fromarray((a * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(size * 0.018))
    a = np.asarray(img, dtype=np.float32) / 255.0
    rgb = np.zeros((size, size, 3), np.float32)
    save_rgba(rgb, a, "shadow_round.png", (size, size))


def make_shadow_soft(size=256):
    a = radial(size, size, size / 2, size / 2, size / 2, power=2.4) * 0.75
    rgb = np.zeros((size, size, 3), np.float32)
    save_rgba(rgb, a, "shadow_soft.png", (size, size))


def make_shadow_wide():
    w, h = 512, 128
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    dx = (xs - w / 2) / (w / 2)
    dy = (ys - h / 2) / (h / 2)
    a = np.clip(1 - np.sqrt(dx ** 2 + dy ** 2), 0, 1) ** 2 * 0.7
    rgb = np.zeros((h, w, 3), np.float32)
    save_rgba(rgb, a, "shadow_wide.png", (w, h))


def make_glow(size=256):
    a = radial(size, size, size / 2, size / 2, size / 2, power=2.2)
    rgb = np.ones((size, size, 3), np.float32) * 255
    save_rgba(rgb, a, "glow_white.png", (size, size))


def make_pinball_thumb(size=512):
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r = int(size * 0.19)

    # dark walnut cabinet
    d.rounded_rectangle([6, 6, size - 6, size - 6], radius=r, fill=(58, 41, 30, 255))
    wood = wood_texture(size, size, base=(78, 55, 40), dark=(38, 26, 19), seed=121, strength=0.5)
    wood_img = Image.fromarray(np.clip(wood, 0, 255).astype(np.uint8)).convert("RGBA")
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle([6, 6, size - 6, size - 6], radius=r, fill=255)
    img.paste(wood_img, (0, 0), mask)
    d = ImageDraw.Draw(img)

    # gold frame
    d.rounded_rectangle([6, 6, size - 6, size - 6], radius=r, outline=(206, 170, 108, 255), width=8)
    d.rounded_rectangle([20, 20, size - 20, size - 20], radius=int(r * 0.8), outline=(92, 66, 42, 255), width=4)

    # side rails
    for x in (size * 0.14, size * 0.86):
        d.rounded_rectangle([x - 5, size * 0.20, x + 5, size * 0.74], radius=5, fill=(196, 158, 92, 255))

    # bumpers
    for cx, cy, rad in ((0.50, 0.25, 0.105), (0.28, 0.43, 0.10), (0.72, 0.43, 0.10)):
        x, y, rr = cx * size, cy * size, rad * size
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(214, 150, 52, 255))
        d.ellipse([x - rr * 0.62, y - rr * 0.62, x + rr * 0.62, y + rr * 0.62], fill=(244, 196, 98, 255))
        d.ellipse([x - rr * 0.28, y - rr * 0.30, x + rr * 0.28, y + rr * 0.12], fill=(255, 238, 196, 140))

    # ball
    bx, by, br = size * 0.80, size * 0.62, size * 0.052
    d.ellipse([bx - br, by - br, bx + br, by + br], fill=(240, 238, 230, 255))
    d.ellipse([bx - br * 0.6, by - br * 0.7, bx - br * 0.05, by - br * 0.1], fill=(255, 255, 255, 210))

    # flippers
    d.rounded_rectangle([size * 0.22, size * 0.76, size * 0.46, size * 0.80], radius=10, fill=(205, 152, 66, 255))
    d.rounded_rectangle([size * 0.54, size * 0.76, size * 0.78, size * 0.80], radius=10, fill=(205, 152, 66, 255))

    # outer soft shadow ring
    img = img.resize((512, 512), Image.LANCZOS)
    img.save(os.path.join(ART, "thumb_pinball.png"))
    print("wrote thumb_pinball.png", img.size)


# ----------------------------------------------------------------------------

TILE_COLORS = {
    2: (200, 183, 158),
    4: (195, 177, 151),
    8: (212, 172, 118),
    16: (205, 132, 70),
    32: (198, 120, 62),
    64: (186, 104, 52),
    128: (216, 176, 100),
    256: (208, 163, 86),
    512: (198, 149, 72),
    1024: (184, 134, 58),
    2048: (212, 178, 96),
    4096: (164, 112, 45),
    8192: (142, 94, 38),
}


def main():
    make_board()
    make_cell()
    for value, color in TILE_COLORS.items():
        make_tile(value, color, "tile_%d.png" % value)

    make_stat_card("card_stat_dark.png", (82, 61, 46), (48, 35, 26), (193, 164, 115))
    make_stat_card("card_stat_deep.png", (78, 92, 58), (55, 68, 39), (176, 178, 118))

    make_button("button_gold.png", size=(1024, 138), base=(198, 150, 55), border=(116, 74, 18))
    make_button("button_gold_small.png", size=(512, 128), base=(198, 150, 55), border=(116, 74, 18),
                radius_frac=0.34)
    make_button("button_dark.png", size=(512, 160), base=(96, 70, 51), border=(50, 33, 22),
                radius_frac=0.30)
    make_button("button_ghost.png", size=(512, 160), base=(104, 77, 57), border=(190, 158, 104),
                radius_frac=0.30)

    make_badge(512)

    make_round_button("btn_pause.png", "pause")
    make_round_button("btn_play.png", "play")
    make_round_button("btn_settings.png", "gear")
    make_round_button("btn_back.png", "back")
    make_round_button("btn_music.png", "gear")

    make_panel("card_modal.png", 768, 512, 0.10)
    make_panel("card_tall.png", 768, 512, 0.10)
    make_home_card("card_home.png")
    make_home_card("card_home_locked.png", translucent=True)

    make_shadow_round()
    make_shadow_soft()
    make_shadow_wide()
    make_glow()
    make_pinball_thumb()


if __name__ == "__main__":
    main()
