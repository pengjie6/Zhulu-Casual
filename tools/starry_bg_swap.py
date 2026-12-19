# -*- coding: utf-8 -*-
"""One-shot: swap Stage 1 grass background to starry-night theme.
- backup originals
- base tile: generated starry image -> 1024x1024, make seam blend -> replace back_grass_darkest.png
- edge sprites + props: hue-map green -> night navy, keep alpha / yellow star dots
"""
import os, shutil
import numpy as np
from PIL import Image

ROOT = r"d:/unitystudy/project/MonsterSurvivors_v1.1.0"
SPR = os.path.join(ROOT, "Assets/Common/Sprites/Stage/Stage 1")
PROP = os.path.join(ROOT, "Assets/Common/Sprites/Stage/Stage Prop")
BAK = os.path.join(ROOT, "_bak_bg_starry_20261218")
GEN = os.path.join(ROOT, "generated-images/starry_bg.png")

EDGE_FILES = [
    "back_grass_up.png", "back_grass_down.png", "back_grass_left.png",
    "back_grass_right.png", "back_grass_corner_up_left.png",
    "back_grass_corner_up_right.png", "back_grass_corner_down_left.png",
    "back_grass_corner_down_right.png",
]
PROP_FILES = ["prop_bush.png", "prop_stone.png"]

# ---------- 1. backup ----------
os.makedirs(BAK, exist_ok=True)
for f in EDGE_FILES + ["back_grass_darkest.png"]:
    src = os.path.join(SPR, f)
    if not os.path.exists(os.path.join(BAK, f)):
        shutil.copy2(src, os.path.join(BAK, f))
for f in PROP_FILES:
    src = os.path.join(PROP, f)
    if not os.path.exists(os.path.join(BAK, f)):
        shutil.copy2(src, os.path.join(BAK, f))
print("backup done ->", BAK)

# ---------- 2. base tile ----------
im = Image.open(GEN).convert("RGB").resize((1024, 1024), Image.LANCZOS)
a = np.asarray(im).astype(np.float32)

# make it tileable: wrap-blend a 56px band at each edge with the opposite side
B = 56
def wrap_blend(arr, axis):
    x = arr.copy()
    if axis == 0:  # vertical wrap (rows)
        head, tail = x[:B], x[-B:]
        ramp = np.linspace(0.0, 1.0, B)[:, None, None]
        x[:B] = head * (1 - ramp) + np.roll(x, 512, axis=0)[:B] * ramp
        x[-B:] = tail * ramp + np.roll(x, -512, axis=0)[-B:] * (1 - ramp)
    else:          # horizontal wrap (cols)
        head, tail = x[:, :B], x[:, -B:]
        ramp = np.linspace(0.0, 1.0, B)[None, :, None]
        x[:, :B] = head * (1 - ramp) + np.roll(x, 512, axis=1)[:, :B] * ramp
        x[:, -B:] = tail * ramp + np.roll(x, -512, axis=1)[:, -B:] * (1 - ramp)
    return x

a = wrap_blend(a, 0)
a = wrap_blend(a, 1)
base = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))

# medians of the new base's colored pixels (anchor palette)
hsv = np.asarray(base.convert("HSV")).astype(np.float32)
H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
mask = (S > 40) & (S < 200)  # colored mid pixels, skip white stars
tgt_hue = float(np.median(H[mask]))
tgt_sat = float(np.median(S[mask]))
tgt_val = float(np.median(V[mask]))
print("target hue(0-255):", tgt_hue, "sat:", tgt_sat, "val:", tgt_val)

base.save(os.path.join(SPR, "back_grass_darkest.png"))
print("base tile saved")

# ---------- 3. recolor edges + props ----------
def recolor(arr_rgb, arr_a):
    """green pixels -> night navy anchored to base palette (median->median),
    keep relative S/V variation (shading detail) & alpha."""
    rgb = arr_rgb.astype(np.float32)
    alpha = arr_a
    img = Image.fromarray(rgb.astype(np.uint8), "RGB").convert("HSV")
    h = np.asarray(img).astype(np.float32)
    Hc, Sc, Vc = h[..., 0].copy(), h[..., 1].copy(), h[..., 2].copy()

    sel = (Hc >= 45) & (Hc <= 150) & (Sc > 30) & (alpha > 0)
    if not sel.any():
        return np.dstack([rgb.astype(np.uint8), alpha])
    src_sat = float(np.median(Sc[sel]))
    src_val = float(np.median(Vc[sel]))
    Hc[sel] = tgt_hue
    Sc[sel] = np.clip(Sc[sel] * (tgt_sat / src_sat), 0, 255)
    Vc[sel] = np.clip(Vc[sel] * (tgt_val / src_val), 0, 255)
    out = np.stack([Hc, Sc, Vc], axis=-1).astype(np.uint8)
    rgb2 = Image.fromarray(out, "HSV").convert("RGB")
    return np.dstack([np.asarray(rgb2), alpha])

for f in EDGE_FILES:
    p = os.path.join(SPR, f)
    im = Image.open(p).convert("RGBA")
    arr = np.asarray(im)
    new = recolor(arr[..., :3], arr[..., 3])
    Image.fromarray(new, "RGBA").save(p)
    print("recolored", f)

# props: bush = green->navy (same as edges); stone = gray -> slight navy tint
p = os.path.join(PROP, "prop_bush.png")
im = Image.open(p).convert("RGBA")
arr = np.asarray(im)
Image.fromarray(recolor(arr[..., :3], arr[..., 3]), "RGBA").save(p)
print("recolored prop_bush")

p = os.path.join(PROP, "prop_stone.png")
im = Image.open(p).convert("RGBA")
arr = np.asarray(im).astype(np.float32)
rgb, alpha = arr[..., :3], arr[..., 3]
tint = np.array([0.82, 0.88, 1.15])  # push toward blue slightly
rgb2 = np.clip(rgb * tint, 0, 255)
out = np.dstack([rgb2.astype(np.uint8), alpha.astype(np.uint8)])
Image.fromarray(out, "RGBA").save(p)
print("tinted prop_stone")

print("ALL DONE")
