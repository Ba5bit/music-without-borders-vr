"""Cut the 6 Kazakh ornament motifs out of the reference sheet and build textures."""
import sys, numpy as np
from PIL import Image, ImageFilter
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert("L")
a = np.array(im)
H, W = a.shape
rows = [(30, 186), (206, 381), (403, 605)]
mid = W // 2 + 10
names = ["Muiz_Square_A", "Muiz_Square_B", "Shenber_Knot", "Koshkar_Muiz_Rosette", "Tumar_Rosette_Large", "Endless_Knot"]
motifs = []
k = 0
for (r0, r1) in rows:
    for (c0, c1) in ((0, mid), (mid, W)):
        cell = a[r0:r1, c0:c1] < 128
        ys, xs = np.where(cell)
        cell = cell[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        # upscale smoothly to 1024 for crisp edges
        h, w = cell.shape
        s = max(h, w)
        pad = np.zeros((s, s), bool)
        pad[(s - h) // 2:(s - h) // 2 + h, (s - w) // 2:(s - w) // 2 + w] = cell
        m = Image.fromarray((pad * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.2))
        m = m.point(lambda v: 255 if v > 127 else 0).filter(ImageFilter.GaussianBlur(0.8))
        # add 8% margin
        canvas = Image.new("L", (1120, 1120), 0)
        canvas.paste(m, (48, 48))
        m = canvas.resize((1024, 1024), Image.LANCZOS)
        motifs.append(m)
        # white motif on transparent = decal (tint it in Unity)
        rgba = Image.merge("RGBA", (Image.new("L", m.size, 255),) * 3 + (m,))
        rgba.save(f"{out}/KZ_Ornament_{k+1}_{names[k]}.png")
        k += 1

def colorize(mask, fg, bg):
    m = np.array(mask, dtype=np.float32)[..., None] / 255.0
    return Image.fromarray((np.array(bg) * (1 - m) + np.array(fg) * m).astype(np.uint8))

RED, GOLD, CREAM, DARK, TEAL = (128, 20, 18), (222, 176, 82), (236, 222, 190), (52, 22, 14), (18, 120, 110)

def felt_noise(img, amt=10, seed=1):
    rng = np.random.default_rng(seed)
    arr = np.array(img).astype(np.int16)
    n = rng.normal(0, amt, arr.shape[:2])[..., None]
    n = np.array(Image.fromarray(((n + 64).clip(0, 255)).astype(np.uint8)[..., 0]).filter(ImageFilter.GaussianBlur(1.5))).astype(np.int16)[..., None] - 64
    return Image.fromarray((arr + n).clip(0, 255).astype(np.uint8))

# 1) Tus kiiz wall hanging: red felt, gold big rosette in the centre, 4 corner motifs, border of small motifs
S = 2048
mask = Image.new("L", (S, S), 0)
big = motifs[4].resize((1100, 1100), Image.LANCZOS)
mask.paste(big, ((S - 1100) // 2, (S - 1100) // 2), big)
corner = motifs[0].resize((380, 380), Image.LANCZOS)
for (x, y) in ((190, 190), (S - 570, 190), (190, S - 570), (S - 570, S - 570)):
    mask.paste(corner, (x, y), corner)
band = Image.new("L", (S, S), 0)
bw = 130
arr = np.zeros((S, S), np.uint8)
arr[:bw, :] = arr[-bw:, :] = arr[:, :bw] = arr[:, -bw:] = 255
arr[bw - 2:bw + 12, bw:-bw] = 0
small = motifs[5].resize((100, 100), Image.LANCZOS)
band = Image.fromarray(arr)
for i in range(16):
    p = 15 + i * 127
    for (x, y) in ((p, 15), (p, S - 115), (15, p), (S - 115, p)):
        inv = Image.new("L", (100, 100), 0)
        band.paste(inv, (x, y), small)
mask = Image.fromarray(np.maximum(np.array(mask), np.array(band)))
tk = felt_noise(colorize(mask, GOLD, RED), 9, 2)
tk.save(f"{out}/KZ_TusKiiz_Albedo.png")

# 2) Syrmak carpet tile (seamless 2x2 motif grid, cream/red alternating)
T = 1024
tile = Image.new("RGB", (T, T), RED)
for i, (x, y) in enumerate(((0, 0), (T // 2, 0), (0, T // 2), (T // 2, T // 2))):
    m = motifs[1 if i in (0, 3) else 3].resize((T // 2 - 40, T // 2 - 40), Image.LANCZOS)
    cell = colorize(Image.new("L", (T // 2, T // 2), 0), CREAM, RED if i in (0, 3) else DARK)
    full = Image.new("L", (T // 2, T // 2), 0)
    full.paste(m, (20, 20))
    cell = colorize(full, CREAM if i in (0, 3) else GOLD, RED if i in (0, 3) else DARK)
    tile.paste(cell, (x, y))
felt_noise(tile, 8, 3).save(f"{out}/KZ_Syrmak_Tile_Albedo.png")

# 3) Wall frieze band (seamless horizontally): 8 knots, teal on cream with red rules
FW, FH = 2048, 256
fr = np.zeros((FH, FW), np.uint8)
knot = motifs[2].resize((200, 200), Image.LANCZOS)
fm = Image.fromarray(fr)
for i in range(8):
    fm.paste(knot, (i * 256 + 28, 28), knot)
fimg = colorize(fm, TEAL, CREAM)
d = np.array(fimg)
d[:16] = RED; d[-16:] = RED
felt_noise(Image.fromarray(d), 6, 4).save(f"{out}/KZ_Frieze_Albedo.png")

# 4) contact sheet
sheet = Image.new("RGB", (6 * 256, 256), (40, 40, 40))
for i, m in enumerate(motifs):
    sheet.paste(colorize(m.resize((256, 256)), GOLD, RED), (i * 256, 0))
sheet.save(f"{out}/_preview_motifs.png")
print("ok")

# 5) vector outlines of the 6 motifs for 3D carved decorations (used by rooms.py -> lib.ornament_mesh)
import json
from skimage import measure
vec = {}
for i, m in enumerate(motifs):
    a = np.array(m.resize((384, 384), Image.LANCZOS)) / 255.0
    a = np.pad(a, 2)
    polys = []
    for c in measure.find_contours(a, 0.5):
        c = measure.approximate_polygon(c, tolerance=1.8)
        if len(c) < 4:
            continue
        # (row, col) -> (x, y) in -0.5..0.5, y up
        pts = [[round(float(p[1]) / a.shape[1] - 0.5, 4), round(0.5 - float(p[0]) / a.shape[0], 4)] for p in c]
        area = 0.5 * sum(pts[k][0] * pts[k - 1][1] - pts[k - 1][0] * pts[k][1] for k in range(len(pts)))
        if abs(area) < 2e-4:
            continue
        polys.append(pts)
    vec[names[i]] = polys
with open(f"{out}/motifs.json", "w") as f:
    json.dump(vec, f)
print("motifs.json", {k: (len(v), sum(len(p) for p in v)) for k, v in vec.items()})
