"""Procedural textures for the Unity museum (walls, floors, ceilings, ornaments, light beams).
Usage: python make_textures.py <Assets/MusicWithoutBorders/Textures>   needs numpy, scipy, pillow
All tiles are seamless. <name>_N.png files are normal maps."""
import sys, os, json, math
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
HERE = os.path.dirname(os.path.abspath(__file__))
MOTIFS = json.load(open(os.path.join(HERE, "..", "ornaments", "motifs.json")))
rng = np.random.default_rng(11)


def noise(n, *sigmas, m=None):
    """Seamless fractal noise in 0..1."""
    m = m or n
    out = np.zeros((n, m))
    for s in sigmas:
        s = s if isinstance(s, tuple) else (s, s)
        x = gaussian_filter(rng.standard_normal((n, m)), s, mode="wrap")
        out += x / (x.std() + 1e-9)
    out -= out.min(); out /= out.max()
    return out


def save(name, rgb):
    Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)).save(f"{OUT}/{name}.png")


def normal(name, h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    save(name + "_N", n * 0.5 + 0.5)


def mix(a, b, t):
    return np.array(a)[None, None] * (1 - t[..., None]) + np.array(b)[None, None] * t[..., None]


# ---------------------------------------------------------------- wood: grain along V (vertical)
def grain(n, seed):
    global rng
    rng = np.random.default_rng(seed)
    warp = noise(n, (90, 40)) * 60
    base = noise(n, (160, 2.0), (220, 5), (120, 1.0))
    yy, xx = np.mgrid[0:n, 0:n]
    base = base[yy, (xx + warp.astype(int)) % n]
    fine = noise(n, (30, 0.6))
    return np.clip(base * 0.75 + fine * 0.25, 0, 1)


def planks(name, n=1024, cols=6, gap=3):
    g = np.zeros((n, n)); h = np.ones((n, n)); tone = np.zeros((n, n))
    r = np.random.default_rng(5)
    w = n // cols
    for c in range(cols):
        x0 = c * n // cols; x1 = (c + 1) * n // cols
        gr = grain(n, 100 + c)
        off = int(r.integers(0, n)); cut = int(r.integers(0, n))
        for y0, y1, t in ((0, n // 2, r.uniform(-1, 1)), (n // 2, n, r.uniform(-1, 1))):
            ys = (np.arange(y0, y1) + cut) % n
            g[np.ix_(ys, np.arange(x0, x1))] = gr[np.ix_((ys + off) % n, np.arange(x0, x1))]
            tone[np.ix_(ys, np.arange(x0, x1))] = t
        h[:, x0:x0 + gap] = 0; h[:, x1 - gap:x1] = 0
        for y in (cut, (cut + n // 2) % n):
            for k in range(-gap + 1, gap):
                h[(y + k) % n, x0:x1] = 0
    col = mix((0.62, 0.44, 0.28), (0.86, 0.68, 0.48), g)
    col *= (1 + tone * 0.10)[..., None]
    hs = gaussian_filter(h, 1.2, mode="wrap")
    col *= (0.35 + 0.65 * hs)[..., None]
    save(name, col)
    normal(name, hs * 1.0 + g * 0.10, 3.0)


planks("T_Planks")
g = grain(1024, 42)
save("T_Wood", mix((0.60, 0.42, 0.27), (0.88, 0.70, 0.50), g)); normal("T_Wood", gaussian_filter(g, 1, mode="wrap"), 1.2)

# ---------------------------------------------------------------- plaster wall (neutral, tinted by the material)
p = noise(1024, 3, 14, 50, 120)
fine = noise(1024, 1)
save("T_Plaster", mix((0.80, 0.79, 0.77), (0.97, 0.96, 0.94), np.clip(p * 0.8 + fine * 0.2, 0, 1)))
normal("T_Plaster", gaussian_filter(p, 1.5, mode="wrap") + fine * 0.08, 5.0)

# ---------------------------------------------------------------- terrazzo floor
n = 1024
base = mix((0.105, 0.105, 0.12), (0.145, 0.14, 0.15), noise(n, 4, 30))
img = Image.fromarray((base * 255).astype(np.uint8)); d = ImageDraw.Draw(img)
cols = [(150, 124, 84), (104, 96, 94), (78, 76, 86), (58, 64, 78), (128, 122, 116), (92, 64, 56)]
r = np.random.default_rng(3)
for i in range(1700):
    cx, cy = r.uniform(0, n, 2); s = r.uniform(1.5, 6) if i % 14 else r.uniform(6, 11)
    k = int(r.integers(4, 7)); a0 = r.uniform(0, 6.28)
    pts = [(math.cos(a0 + j * 6.28 / k) * s * r.uniform(.6, 1.1), math.sin(a0 + j * 6.28 / k) * s * r.uniform(.6, 1.1)) for j in range(k)]
    c = cols[int(r.integers(0, len(cols)))]; c = tuple(int(v * r.uniform(.45, .75)) for v in c)
    for ox in (-n, 0, n):
        for oy in (-n, 0, n):
            if -20 < cx + ox < n + 20 and -20 < cy + oy < n + 20:
                d.polygon([(x + cx + ox, y + cy + oy) for x, y in pts], fill=c)
img.filter(ImageFilter.GaussianBlur(0.6)).save(f"{OUT}/T_Terrazzo.png")

# ---------------------------------------------------------------- woven carpet / fabric
yy, xx = np.mgrid[0:512, 0:512]
weave = 0.5 + 0.25 * np.sin(xx * 2 * np.pi / 8) * np.sign(np.sin(yy * 2 * np.pi / 16)) + 0.25 * np.sin(yy * 2 * np.pi / 8)
w = np.clip(weave * 0.6 + noise(512, 1, 20) * 0.4, 0, 1)
save("T_Fabric", mix((0.72, 0.72, 0.72), (1, 1, 1), w)); normal("T_Fabric", w, 2.5)


# ---------------------------------------------------------------- helpers to draw the team's ornaments
def motif(draw, name, cx, cy, size, fill, rot=0.0, hole=None):
    ca, sa = math.cos(rot), math.sin(rot)
    loops = MOTIFS[name]
    for lp in loops:
        pts = [(cx + size * (x * ca - y * sa), cy - size * (x * sa + y * ca)) for x, y in lp]
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(lp, lp[1:] + lp[:1]))
        draw.polygon(pts, fill=fill if area > 0 or hole is None else hole)


def loops_by_area(name):
    return [(abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(l, l[1:] + l[:1]))) / 2, l) for l in MOTIFS[name]]


def motif_mask(name, size, rot=0.0, ss=3):
    """Even-odd filled mask of a motif, size px square."""
    S = size * ss
    acc = np.zeros((S, S), bool)
    ca, sa = math.cos(rot), math.sin(rot)
    for lp in MOTIFS[name]:
        im = Image.new("L", (S, S), 0)
        ImageDraw.Draw(im).polygon([(S / 2 + S * 0.98 * (x * ca - y * sa), S / 2 - S * 0.98 * (x * sa + y * ca)) for x, y in lp], fill=255)
        acc ^= np.asarray(im) > 127
    return Image.fromarray((acc * 255).astype(np.uint8)).resize((size, size), Image.LANCZOS)


def paste(img, name, cx, cy, size, color, rot=0.0):
    m = motif_mask(name, size, rot)
    img.paste(Image.new("RGB", (size, size), color), (int(cx - size / 2), int(cy - size / 2)), m)


def weave_over(img, amt=0.18):
    a = np.asarray(img).astype(float) / 255
    H, W = a.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    t = 0.5 + 0.5 * np.sin(xx * 1.6) * np.sin(yy * 1.6)
    nz = noise(H, 1.2, 40, m=W)
    return np.clip(a * (1 - amt + amt * t[..., None]) * (0.86 + 0.28 * nz[..., None]), 0, 1)


# ---------------------------------------------------------------- Kazakh round rug (syrmak) for the yurt floor
N = 2048; C = N / 2
img = Image.new("RGB", (N, N), (96, 14, 16)); d = ImageDraw.Draw(img)
RED, DARK, CREAM, OCHRE, TEAL = (132, 20, 22), (40, 12, 14), (226, 206, 168), (204, 148, 58), (24, 92, 88)
def disc(r, c): d.ellipse([C - r * C, C - r * C, C + r * C, C + r * C], fill=c)
disc(1.0, DARK); disc(0.985, OCHRE); disc(0.965, DARK)
for k in range(72):
    a0, a1 = k * 5, k * 5 + 2.5
    d.pieslice([C - .955 * C, C - .955 * C, C + .955 * C, C + .955 * C], a0, a1, fill=CREAM)
disc(0.915, RED); disc(0.70, OCHRE); disc(0.69, DARK); disc(0.665, TEAL); disc(0.40, OCHRE); disc(0.39, DARK); disc(0.365, RED)
for k in range(16):
    a = k * math.pi / 8
    paste(img, "Koshkar_Muiz_Rosette" if k % 2 else "Muiz_Square_A", C + math.cos(a) * .808 * C, C + math.sin(a) * .808 * C, 190, CREAM if k % 2 else OCHRE, -a - math.pi / 2)
for k in range(12):
    a = k * math.pi / 6 + math.pi / 12
    paste(img, "Shenber_Knot", C + math.cos(a) * .53 * C, C + math.sin(a) * .53 * C, 230, OCHRE if k % 2 else CREAM, -a - math.pi / 2)
paste(img, "Tumar_Rosette_Large", C, C, 660, OCHRE)
save("T_Rug_KZ", weave_over(img))

# ---------------------------------------------------------------- corridor runner, 1:2, tiles along V
W, H = 512, 1024
img = Image.new("RGB", (W, H), (92, 16, 24)); d = ImageDraw.Draw(img)
G = (206, 160, 82); D = (38, 10, 18)
for x0, x1, c in ((0, 10, D), (10, 22, G), (22, 92, D), (92, 100, G)):
    d.rectangle([x0, 0, x1, H], fill=c); d.rectangle([W - 1 - x1, 0, W - 1 - x0, H], fill=c)
for k in range(8):
    y = H * (k + .5) / 8
    for x in (57, W - 58):
        paste(img, "Endless_Knot", x, y, 62, G)
for k in range(2):
    y = H * (k + .5) / 2
    paste(img, "Koshkar_Muiz_Rosette", W / 2, y, 250, G)
    d.polygon([(W / 2, (y + H / 4 - 26) % H), (W / 2 + 26, (y + H / 4) % H), (W / 2, (y + H / 4 + 26) % H), (W / 2 - 26, (y + H / 4) % H)] if y + H / 4 + 26 < H else [(0, 0)] * 3, fill=G)
save("T_Runner", weave_over(img))

# ---------------------------------------------------------------- round stage rug with the three room colours
N = 1536; C = N / 2
img = Image.new("RGB", (N, N), (20, 16, 24)); d = ImageDraw.Draw(img)
disc(0.99, (196, 150, 76)); disc(0.975, (34, 20, 30)); disc(0.86, (196, 150, 76)); disc(0.85, (66, 18, 30)); disc(0.40, (196, 150, 76)); disc(0.39, (30, 18, 28))
for k in range(36):
    a = k * math.pi / 18
    c = [(214, 62, 48), (40, 190, 160), (150, 84, 220)][k % 3]
    x, y = C + math.cos(a) * .918 * C, C + math.sin(a) * .918 * C
    s = 24
    d.polygon([(x + math.cos(a + q * math.pi / 2) * s, y + math.sin(a + q * math.pi / 2) * s) for q in range(4)], fill=c)
for k in range(9):
    a = k * 2 * math.pi / 9
    paste(img, ["Muiz_Square_B", "Shenber_Knot", "Koshkar_Muiz_Rosette"][k % 3], C + math.cos(a) * .625 * C, C + math.sin(a) * .625 * C, 250, (206, 160, 82), -a - math.pi / 2)
paste(img, "Tumar_Rosette_Large", C, C, 480, (206, 160, 82))
save("T_Rug_Stage", weave_over(img, 0.12))


# ---------------------------------------------------------------- dancheong ceiling coffer (Korea)
N = 512; SS = 2; S = N * SS
img = Image.new("RGB", (S, S), (18, 70, 62)); d = ImageDraw.Draw(img); c = S / 2
d.rectangle([0, 0, S, S], fill=(120, 34, 26))
for k, col in ((0.04, (226, 190, 90)), (0.055, (22, 92, 80)), (0.10, (236, 226, 200)), (0.112, (28, 60, 120)), (0.15, (14, 52, 48))):
    d.rectangle([S * k, S * k, S * (1 - k), S * (1 - k)], fill=col)
def petals(cnt, r0, r1, wd, col, rot=0):
    for k in range(cnt):
        a = rot + k * 2 * math.pi / cnt
        pts = []
        for t in np.linspace(0, 2 * math.pi, 26):
            lx = (r0 + r1) / 2 + (r1 - r0) / 2 * math.cos(t); ly = wd * math.sin(t) * (0.75 + 0.25 * math.cos(t))
            pts.append((c + S * (lx * math.cos(a) - ly * math.sin(a)), c + S * (lx * math.sin(a) + ly * math.cos(a))))
        d.polygon(pts, fill=col)
for q in range(4):   # corner clouds
    for rr, col in ((.13, (236, 226, 200)), (.115, (196, 60, 44)), (.08, (230, 178, 70)), (.05, (30, 110, 96))):
        x, y = (S * .15 if q % 2 else S * .85), (S * .15 if q // 2 else S * .85)
        d.pieslice([x - rr * S, y - rr * S, x + rr * S, y + rr * S], *{0: (180, 270), 1: (270, 360), 2: (90, 180), 3: (0, 90)}[q if True else 0], fill=col)
petals(8, .10, .315, .088, (236, 226, 200)); petals(8, .10, .30, .075, (198, 62, 46)); petals(8, .10, .25, .045, (236, 176, 150))
petals(8, .08, .225, .062, (236, 226, 200), math.pi / 8); petals(8, .08, .212, .052, (40, 96, 160), math.pi / 8); petals(8, .06, .16, .028, (150, 190, 220), math.pi / 8)
for rr, col in ((.105, (236, 226, 200)), (.092, (230, 178, 70)), (.06, (30, 110, 96)), (.03, (236, 206, 110))):
    d.ellipse([c - rr * S, c - rr * S, c + rr * S, c + rr * S], fill=col)
a = np.asarray(img.resize((N, N), Image.LANCZOS)) / 255. * (0.82 + 0.25 * noise(N, 2, 30)[..., None])
save("T_Dancheong", a)

# ---------------------------------------------------------------- Vietnamese lacquer panel: red with gold fret + lotus medallion
img = Image.new("RGB", (S, S), (70, 10, 10)); d = ImageDraw.Draw(img); GG = (206, 152, 66)
for k in range(-16, 33):
    d.line([(k * S / 16, 0), (k * S / 16 + S, S)], fill=(98, 22, 16), width=4); d.line([(k * S / 16, 0), (k * S / 16 - S, S)], fill=(98, 22, 16), width=4)
for k, wd in ((0.03, 10), (0.055, 4)):
    d.rectangle([S * k, S * k, S * (1 - k), S * (1 - k)], outline=GG, width=wd)
d.ellipse([c - .36 * S, c - .36 * S, c + .36 * S, c + .36 * S], fill=(52, 8, 9), outline=GG, width=8)
d.ellipse([c - .335 * S, c - .335 * S, c + .335 * S, c + .335 * S], outline=GG, width=3)
# Dong Son style star and rings
for rr in (.29, .25):
    d.ellipse([c - rr * S, c - rr * S, c + rr * S, c + rr * S], outline=GG, width=4)
for k in range(40):
    aa = k * 2 * math.pi / 40; x, y = c + .27 * S * math.cos(aa), c + .27 * S * math.sin(aa)
    d.ellipse([x - 6, y - 6, x + 6, y + 6], outline=GG, width=3)
pts = []
for k in range(28):
    rr = .21 if k % 2 == 0 else .085; aa = k * math.pi / 14
    pts.append((c + rr * S * math.cos(aa), c + rr * S * math.sin(aa)))
d.polygon(pts, fill=GG)
for q in range(4):
    x, y = (S * .11 if q % 2 else S * .89), (S * .11 if q // 2 else S * .89)
    for rr in (.06, .035): d.ellipse([x - rr * S, y - rr * S, x + rr * S, y + rr * S], outline=GG, width=5)
save("T_Lacquer", np.asarray(img.resize((N, N), Image.LANCZOS)) / 255. * (0.85 + 0.22 * noise(N, 3, 40)[..., None]))

# ---------------------------------------------------------------- night sky with stars (oculus of the hall ceiling, seen through the dome ribs)
N = 1024
yy, xx = np.mgrid[0:N, 0:N]; rr = np.hypot(xx - N / 2, yy - N / 2) / (N / 2)
sky = mix((0.10, 0.13, 0.30), (0.02, 0.025, 0.07), np.clip(rr, 0, 1))
neb = noise(N, 40, 90); sky += (np.clip(neb - 0.5, 0, 1) * 0.45)[..., None] * np.array([0.35, 0.25, 0.75])
st = np.zeros((N, N)); r = np.random.default_rng(8)
for i in range(900):
    x, y = r.integers(4, N - 4, 2); st[y, x] += r.uniform(.4, 1.4) * (3 if i % 18 == 0 else 1)
st = st + gaussian_filter(st, 1.1) * 4 + gaussian_filter(st, 3.2) * 5
save("T_Stars", sky + st[..., None] * np.array([1, .95, .85]))

# bright sky above the yurt's shanyrak
cl = noise(512, 12, 40, 80)
yy, xx = np.mgrid[0:512, 0:512]
save("T_Sky", mix((0.36, 0.60, 0.92), (0.97, 0.98, 1.0), np.clip((cl - .42) * 3, 0, 1)))

# ---------------------------------------------------------------- light beam: white with alpha, bright at the top (v=1)
h, w = 256, 128
v = np.linspace(1, 0, h)[:, None]; u = np.linspace(0, 1, w)[None]
al = (0.10 + 0.90 * v ** 1.6) * np.clip(v / 0.02, 0, 1) * (0.85 + 0.15 * np.sin(u * 2 * np.pi * 6)) * np.ones((h, w))
Image.fromarray(np.dstack([np.full((h, w, 3), 255), al * 255]).astype(np.uint8), "RGBA").save(f"{OUT}/T_Beam.png")
# soft round glow (dust, lamp halos, floor pools)
yy, xx = np.mgrid[0:128, 0:128]; q = np.clip(1 - np.hypot(xx - 63.5, yy - 63.5) / 63.5, 0, 1) ** 2.2
Image.fromarray(np.dstack([np.full((128, 128, 3), 255), q * 255]).astype(np.uint8), "RGBA").save(f"{OUT}/T_Glow.png")
print("textures ->", OUT)
