"""Illustrations for the story screens and posters of the Unity museum, drawn in code (no downloaded images).
Usage: python make_pictures.py <Assets/MusicWithoutBorders>     needs numpy, scipy, pillow
Writes Resources/Stories/*.png (16:10 slides) and Textures/P_*.png (posters, map, folding screen).
The story slides now use real photos (make_story_photos.py), so their drawings are made only when named: ... make_pictures.py <Assets> KZ_1"""
import sys, os, math
import numpy as np
from scipy.ndimage import gaussian_filter, gaussian_filter1d
from PIL import Image, ImageDraw, ImageFont

ROOT = sys.argv[1]; ONLY = sys.argv[2:]
STORIES = os.path.join(ROOT, "Resources", "Stories"); TEX = os.path.join(ROOT, "Textures")
os.makedirs(STORIES, exist_ok=True)
SS = 3


def hexc(c):
    if isinstance(c, str):
        c = c.lstrip("#"); return np.array([int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.array(c, float)


def smooth(pts, n=14, closed=True):
    """Catmull-Rom through the points."""
    p = np.array(pts, float); N = len(p); out = []
    rng = range(N) if closed else range(N - 1)
    for i in rng:
        a, b, c, d = (p[(i + k) % N] if closed else p[min(max(i + k, 0), N - 1)] for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(0.5 * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3))
    if not closed: out.append(p[-1])
    return [tuple(q) for q in out]


class Pic:
    def __init__(s, w=1600, h=1000, seed=1):
        s.w, s.h = w, h; s.a = np.zeros((h, w, 3)); s.r = np.random.default_rng(seed)
        s.yy, s.xx = np.mgrid[0:h, 0:w].astype(float)

    # ---- painting
    def sky(s, *stops):
        ys = np.linspace(0, 1, s.h); pos = [p for p, _ in stops]; cols = np.array([hexc(c) for _, c in stops])
        for k in range(3): s.a[..., k] = np.interp(ys, pos, cols[:, k])[:, None]
        return s

    def lay(s, mask, col, alpha=1.0, col2=None):
        """Blend a colour (or a vertical gradient col..col2 over the mask) through a 0..1 mask."""
        c = hexc(col)[None, None, :]
        if col2 is not None:
            rows = np.where(mask.max(1) > 0.01)[0]
            if len(rows):
                t = np.clip((s.yy - rows[0]) / max(1, rows[-1] - rows[0]), 0, 1)[..., None]; c = hexc(col) * (1 - t) + hexc(col2) * t
        m = (mask * alpha)[..., None]; s.a = s.a * (1 - m) + c * m
        return s

    def shape(s, pts, pad, draw, col, alpha=1.0, col2=None):
        """Draw a shape (points already in picture pixels) anti-aliased, touching only its bounding box."""
        q = np.array(pts, float); x0, y0 = np.floor(q.min(0) - pad - 2).astype(int); x1, y1 = np.ceil(q.max(0) + pad + 2).astype(int)
        x0, y0, x1, y1 = max(0, x0), max(0, y0), min(s.w, x1), min(s.h, y1)
        if x1 <= x0 or y1 <= y0: return s
        im = Image.new("L", ((x1 - x0) * SS, (y1 - y0) * SS)); draw(ImageDraw.Draw(im), lambda x, y: ((x - x0) * SS, (y - y0) * SS))
        m = np.asarray(im.resize((x1 - x0, y1 - y0), Image.LANCZOS))[..., None] / 255.0 * alpha
        c = hexc(col)[None, None, :]
        if col2 is not None:
            t = np.clip((np.arange(y0, y1) - q[:, 1].min()) / max(1, np.ptp(q[:, 1])), 0, 1)[:, None, None]; c = hexc(col) * (1 - t) + hexc(col2) * t
        s.a[y0:y1, x0:x1] = s.a[y0:y1, x0:x1] * (1 - m) + c * m
        return s

    def poly(s, pts, col, col2=None, alpha=1.0, curve=False):
        if curve: pts = smooth(pts)
        return s.shape(pts, 0, lambda d, T: d.polygon([T(x, y) for x, y in pts], fill=255), col, alpha, col2)

    def line(s, pts, col, wd, curve=False, alpha=1.0):
        if curve: pts = smooth(pts, closed=False)
        def f(d, T):
            q = [T(x, y) for x, y in pts]; d.line(q, fill=255, width=max(1, int(wd * SS)), joint="curve")
            r = wd * SS / 2
            for x, y in (q[0], q[-1]): d.ellipse([x - r, y - r, x + r, y + r], fill=255)
        return s.shape(pts, wd, f, col, alpha)

    def ell(s, cx, cy, rx, ry, col, col2=None, alpha=1.0):
        return s.shape([(cx - rx, cy - ry), (cx + rx, cy + ry)], 0, lambda d, T: d.ellipse([*T(cx - rx, cy - ry), *T(cx + rx, cy + ry)], fill=255), col, alpha, col2)

    def rect(s, x0, y0, x1, y1, col, col2=None, alpha=1.0, r=0):
        return s.shape([(x0, y0), (x1, y1)], 0, lambda d, T: d.rounded_rectangle([*T(x0, y0), *T(x1, y1)], r * SS, fill=255), col, alpha, col2)

    def glow(s, cx, cy, r, col, k=1.0):
        d = np.sqrt((s.xx - cx) ** 2 + (s.yy - cy) ** 2); m = np.clip(1 - d / r, 0, 1) ** 2 * k
        s.a = 1 - (1 - s.a) * (1 - hexc(col)[None, None] * m[..., None]); return s

    def sunburst(s, cx, cy, n, col, alpha):
        t = np.arctan2(s.yy - cy, s.xx - cx); m = np.clip(np.sin(t * n) * 12 + 0.5, 0, 1); return s.lay(m, col, alpha)

    def ridge(s, base, amp, seed, rough=(220, 70, 20), peak=None):
        r = np.random.default_rng(seed); y = np.zeros(s.w + 400)
        for i, sg in enumerate(rough):
            n = gaussian_filter1d(r.standard_normal(s.w + 400), sg); y += n / n.std() * (0.45 ** i)
        y = y[200:-200]; y = base - amp * (y - y.mean()) / max(1e-6, np.abs(y - y.mean()).max())
        if peak: cx, w, h = peak; y -= h * np.exp(-((np.arange(s.w) - cx) / w) ** 2)
        return y

    def hills(s, base, amp, seed, col, col2=None, rough=(220, 70, 20), alpha=1.0, peak=None):
        y = s.ridge(base, amp, seed, rough, peak); m = np.clip(s.yy - y[None] + 0.5, 0, 1); s.lay(m, col, alpha, col2); return y

    def snow(s, y, depth, col, seed=3):
        """Snow caps: the part of a ridge near its high points."""
        r = np.random.default_rng(seed); n = gaussian_filter1d(r.standard_normal(s.w), 6); n = n / n.std() * depth * 0.28
        low = np.percentile(y, 65); d = np.clip((low - y) / max(1, low - y.min()), 0, 1) * depth + n * 0.6
        m = np.clip(s.yy - y[None] + 0.5, 0, 1) * np.clip(y[None] + np.maximum(d, 0)[None] - s.yy, 0, 1); return s.lay(m, col, 0.9)

    def mist(s, y, h, col, k):
        n = gaussian_filter(s.r.standard_normal((s.h, s.w)), (14, 140)); n = (n - n.min()) / (n.max() - n.min())
        return s.lay(np.exp(-((s.yy - y) / h) ** 2) * (0.5 + 0.5 * n) * k, col)

    def stars(s, n, ymax, col="#fff6e0"):
        for _ in range(n):
            x, y, r = s.r.integers(0, s.w), s.r.random() ** 1.3 * ymax, s.r.random()
            s.glow_small(x, y, 1.0 + 1.6 * r ** 3, col, 0.35 + 0.6 * r)
        return s

    def glow_small(s, x, y, r, col, k):
        R = int(r * 4) + 1; x0, x1, y0, y1 = int(max(0, x - R)), int(min(s.w, x + R)), int(max(0, y - R)), int(min(s.h, y + R))
        if x1 <= x0 or y1 <= y0: return
        m = np.exp(-((s.xx[y0:y1, x0:x1] - x) ** 2 + (s.yy[y0:y1, x0:x1] - y) ** 2) / (r * r)) * k
        s.a[y0:y1, x0:x1] = s.a[y0:y1, x0:x1] * (1 - m[..., None]) + hexc(col) * m[..., None]

    def water(s, top, col, col2, shine=None, sx=0, sw=200):
        s.lay((s.yy >= top).astype(float), col, 1.0, col2)
        if shine:
            for _ in range(130):
                t = s.r.random() ** 1.4; y = top + 6 + t * (s.h - top - 10); w = (20 + 90 * t) * (0.5 + s.r.random()); x = sx + s.r.standard_normal() * sw * (0.4 + t)
                s.rect(x - w / 2, y, x + w / 2, y + 2 + 3 * t, shine, alpha=0.18 + 0.3 * s.r.random(), r=2)
        return s

    def reflect(s, top, k=0.45, squash=1.0):
        src = s.a[:top][::-1]; h = min(s.h - top, int(top / squash)); rows = (np.arange(h) * squash).astype(int).clip(0, top - 1)
        ref = gaussian_filter(src[rows], (3, 5, 0)); fade = np.linspace(k, 0.0, h)[:, None, None]
        s.a[top:top + h] = s.a[top:top + h] * (1 - fade) + ref * fade; return s

    def text(s, t, x, y, size, col, font="georgiab.ttf", anchor="mm", alpha=1.0, track=0):
        f = ImageFont.truetype("C:/Windows/Fonts/" + font, size * SS)
        def g(d, T):
            x_, y_ = T(x, y)
            if not track: d.text((x_, y_), t, fill=255, font=f, anchor=anchor); return
            ws = [d.textlength(c, font=f) + track * SS for c in t]; q = x_ - (sum(ws) - track * SS) / 2
            for c, w in zip(t, ws): d.text((q, y_), c, fill=255, font=f, anchor="lm"); q += w
        W = f.getlength(t) / SS + track * len(t) + 8; return s.shape([(x - W, y - size * 1.2), (x + W, y + size * 1.2)], 0, g, col, alpha)

    def finish(s, path, vig=0.30, grain=0.018, noalpha=True):
        d = ((s.xx / s.w - 0.5) ** 2 + (s.yy / s.h - 0.5) ** 2) * 2; a = s.a * (1 - vig * d)[..., None]
        g = gaussian_filter(s.r.standard_normal((s.h, s.w)), 0.8); a = np.clip(a + g[..., None] * grain, 0, 1)
        Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(path, optimize=True); print(os.path.basename(path))

    # ---- things
    def bird(s, x, y, w, col):
        return s.poly([(x - w, y - w * .18), (x - w * .5, y - w * .30), (x, y), (x + w * .5, y - w * .34), (x + w, y - w * .12), (x + w * .5, y - w * .16), (x, y + w * .16), (x - w * .5, y - w * .12)], col, curve=True)

    def yurt(s, cx, base, w, felt="#f1e4cc", shade="#bb9f7d", band="#a3262c", gold="#e2b354", lit=False):
        h = w * .30; tw = w * .5; rt = base - h
        s.ell(cx, base + 3, w * .58, w * .05, "#000000", alpha=.28)
        s.poly([(cx - tw, rt), (cx + tw, rt), (cx + tw * 1.02, base), (cx - tw * 1.02, base)], felt, shade)
        roof = [(cx - tw * 1.04, rt + 2), (cx - tw * .78, rt - w * .13), (cx - tw * .40, rt - w * .235), (cx - w * .09, rt - w * .272), (cx + w * .09, rt - w * .272), (cx + tw * .40, rt - w * .235), (cx + tw * .78, rt - w * .13), (cx + tw * 1.04, rt + 2)]
        s.poly(smooth(roof, closed=False), "#f8efdd", "#cdb491")
        for k in (-.72, -.42, -.15, .15, .42, .72): s.line([(cx + w * .09 * k, rt - w * .268), (cx + tw * 1.02 * k, rt)], "#9c7f5c", w * .004, alpha=.55)
        s.poly(smooth([(cx - w * .1, rt - w * .268), (cx, rt - w * .315), (cx + w * .1, rt - w * .268)], closed=False), band, "#6d181c")
        s.rect(cx - tw * 1.04, rt - w * .012, cx + tw * 1.04, rt + w * .035, band)
        for k in range(-9, 10):
            x = cx + k * tw / 9.2; s.poly([(x, rt - w * .004), (x + w * .016, rt + w * .011), (x, rt + w * .027), (x - w * .016, rt + w * .011)], gold)
        dw = w * .085
        s.rect(cx - dw - w * .02, rt + w * .05, cx + dw + w * .02, base, "#5d1a17", r=2)
        s.rect(cx - dw, rt + w * .065, cx + dw, base, "#ffcf7a" if lit else "#8a3326", "#f08d3c" if lit else "#5c1e18")
        if lit: s.glow(cx, base - h * .4, w * .6, "#ff9b3d", .55)
        else:
            s.line([(cx, rt + w * .065), (cx, base)], "#3d120f", w * .006)
            for q in (-1, 1): s.ell(cx + q * dw * .5, rt + w * .13, dw * .25, dw * .25, gold)

    def lute(s, x, y, ang, L, wood="#c98743", dark="#6b3a1c", shape="dombra"):
        """A long-necked lute with its body centre at x,y, pointing along ang (degrees, 0 = right, 90 = up), L long in all."""
        c, sn = math.cos(math.radians(ang)), -math.sin(math.radians(ang))
        def P(u, v): return (x + c * u - sn * v, y + sn * u + c * v)
        b = L * (.17 if shape == "dombra" else .19)
        s.line([P(b * .6, 0), P(L * .80, 0)], dark, L * .022); s.line([P(L * .78, 0), P(L * .85, 0)], "#3c2012", L * .04)
        for u in (.79, .82): s.line([P(L * u, -L * .03), P(L * u, L * .03)], "#efe0c0", L * .008)
        if shape == "dombra": s.poly([P(*q) for q in ((b * 1.25, 0), (b * .75, b * .36), (0, b * .62), (-b * .6, b * .52), (-b * .85, 0), (-b * .6, -b * .52), (0, -b * .62), (b * .75, -b * .36))], wood, dark, curve=True)
        else: s.ell(x, y, b * .9, b * .9, wood, dark); s.ell(x, y, b * .74, b * .74, "#ecd9a8", "#cfae73")
        s.ell(*P(0, 0), b * .13, b * .13, "#2c150b")
        for v in (-1, 1): s.line([P(-b * .55, v * L * .006), P(L * .8, v * L * .005)], "#fff3d6", L * .004)

    def sitter(s, cx, base, h, robe, robe2, trim, skin="#d99f6f", hair="#231511", hat=None, hatc="#f3ead6", face=1):
        """Someone sitting cross-legged; face = 1 looks right, -1 left."""
        w = h * .62; X = lambda u: cx + u * w * face; Y = lambda v: base - v * h
        s.ell(cx, base, w * .85, h * .05, "#000000", alpha=.3)
        s.poly([(X(-.72), Y(.0)), (X(-.80), Y(.12)), (X(-.50), Y(.28)), (X(.0), Y(.33)), (X(.55), Y(.27)), (X(.86), Y(.12)), (X(.74), Y(0)), (X(0), Y(-.03))], robe2, robe, curve=True)
        s.poly([(X(-.40), Y(.20)), (X(-.43), Y(.50)), (X(-.34), Y(.68)), (X(-.10), Y(.76)), (X(.13), Y(.75)), (X(.32), Y(.66)), (X(.38), Y(.46)), (X(.36), Y(.2))], robe, robe2, curve=True)
        s.line([(X(.06), Y(.74)), (X(.03), Y(.5)), (X(.08), Y(.24))], trim, h * .022, curve=True)
        s.poly([(X(-.06), Y(.70)), (X(.10), Y(.70)), (X(.11), Y(.82)), (X(-.05), Y(.82))], skin, "#a66e48")
        s.ell(X(.04), Y(.885), h * .088, h * .105, skin, "#bd8158")
        s.poly([(X(-.13), Y(.84)), (X(-.12), Y(.95)), (X(.0), Y(1.0)), (X(.14), Y(.98)), (X(.17), Y(.93)), (X(.04), Y(.94)), (X(-.03), Y(.86))], hair, curve=True)
        if hat == "kalpak":
            s.poly([(X(-.17), Y(.94)), (X(-.12), Y(1.06)), (X(.03), Y(1.19)), (X(.17), Y(1.05)), (X(.21), Y(.94))], hatc, "#c9b48e", curve=True); s.poly([(X(-.22), Y(.95)), (X(.28), Y(.96)), (X(.24), Y(.91)), (X(-.18), Y(.90))], "#4a2a1c")
        if hat == "gat":
            s.ell(X(.04), Y(.96), h * .17, h * .022, "#15110f"); s.rect(X(.04) - h * .062, Y(1.10), X(.04) + h * .062, Y(.96), "#15110f", r=3)
        if hat == "non":
            s.poly([(X(-.34), Y(.93)), (X(.04), Y(1.12)), (X(.42), Y(.93)), (X(.04), Y(.91))], "#efdba6", "#bd9a58")
        if hat == "khan":
            s.ell(X(.04), Y(.975), h * .105, h * .045, hatc, "#191c33")
        if hat == "quai":
            s.ell(X(.04), Y(.99), h * .24, h * .045, "#e3c98e", "#a98246"); s.ell(X(.04), Y(.985), h * .15, h * .02, "#7a552c", alpha=.5)
            for q in (-1, 1): s.line([(X(.04 + q * .28), Y(.97)), (X(.04 + q * .22), Y(.72))], "#b33a3a", h * .012)
        return X, Y

    def arm(s, pts, robe, wd, skin="#d99f6f"):
        s.line(pts, robe, wd, curve=True); s.ell(*pts[-1], wd * .48, wd * .48, skin)

    def eave(s, cx, y, w, h, col="#3b4148", col2="#1d2126", flip=.16, trim=None):
        """One tier of an East Asian roof with lifted corners; y is the eave line, ridge is h above it."""
        hw = w / 2
        pts = smooth([(cx - hw * .55, y - h), (cx - hw * .62, y - h * .62), (cx - hw * .78, y - h * .24), (cx - hw * 1.04, y - h * flip)], closed=False) + smooth([(cx - hw * 1.04, y - h * flip), (cx - hw * .7, y + h * .07), (cx, y + h * .12), (cx + hw * .7, y + h * .07), (cx + hw * 1.04, y - h * flip)], closed=False) + smooth([(cx + hw * 1.04, y - h * flip), (cx + hw * .78, y - h * .24), (cx + hw * .62, y - h * .62), (cx + hw * .55, y - h)], closed=False)
        s.poly(pts, col, col2)
        for k in np.linspace(-1, 1, int(w / 22)): s.line([(cx + k * hw * .55, y - h), (cx + k * hw * .64, y - h * .5), (cx + k * hw * .92, y + h * .02 - abs(k) ** 4 * h * .2)], "#000000", max(1, w * .0022), curve=True, alpha=.28)
        s.line([(cx - hw * .57, y - h), (cx + hw * .57, y - h)], "#0f1114", h * .14)
        if trim: s.line(smooth([(cx - hw * 1.03, y - h * flip + 3), (cx - hw * .7, y + h * .09), (cx, y + h * .14), (cx + hw * .7, y + h * .09), (cx + hw * 1.03, y - h * flip + 3)], closed=False), trim, h * .06)

    def pine(s, x, base, h, col="#16241f", lean=.12):
        s.line([(x, base), (x + h * lean * .4, base - h * .4), (x + h * lean, base - h * .9)], "#2a1c15", h * .045, curve=True)
        for k, (u, v, w) in enumerate(((lean, .95, .24), (lean + .16, .78, .26), (lean - .20, .70, .30), (lean + .20, .55, .28), (lean - .10, .52, .22))):
            cx, cy = x + u * h, base - v * h; W = w * h
            s.poly([(cx - W, cy + W * .12), (cx - W * .7, cy - W * .14), (cx - W * .2, cy - W * .30), (cx + W * .3, cy - W * .28), (cx + W * .8, cy - W * .1), (cx + W, cy + W * .12), (cx + W * .3, cy + W * .16), (cx - W * .4, cy + W * .18)], col, curve=True)

    def palm(s, x, base, h, col="#0e1f1c", lean=.2, seed=1):
        top = (x + h * lean, base - h); r = np.random.default_rng(seed)
        s.line([(x, base), (x + h * lean * .25, base - h * .5), top], col, h * .03, curve=True)
        for a in (-200, -165, -130, -100, -70, -35, 0, 30):
            a = math.radians(a + r.uniform(-10, 10)); L = h * r.uniform(.32, .42)
            mx, my = top[0] + math.cos(a) * L * .55, top[1] + math.sin(a) * L * .55 - L * .10; ex, ey = top[0] + math.cos(a) * L, top[1] + math.sin(a) * L + L * .28
            s.poly(smooth([top, (mx, my - L * .05), (ex, ey), (mx, my + L * .10)], closed=True), col)

    def moon(s, x, y, r, col="#fff0c8", halo="#f3c98a"):
        s.glow(x, y, r * 4.2, halo, .5); s.ell(x, y, r, r, col, "#f2d79e");
        for u, v, q in ((-.3, -.2, .2), (.25, .1, .26), (-.1, .42, .16)): s.ell(x + u * r, y + v * r, q * r, q * r, "#d9b97f", alpha=.35)


def save(p, name, **k): p.finish(os.path.join(STORIES, name + ".png"), **k)


# ====================================================================== Kazakhstan
def KZ_1():
    p = Pic(seed=3).sky((0, "#274a86"), (.28, "#6e8fc0"), (.46, "#f3c08a"), (.56, "#ffe1ab"), (1, "#ffe1ab"))
    p.glow(1180, 400, 620, "#ffbe6b", .8); p.ell(1180, 400, 62, 62, "#fff3cf")
    y = p.hills(430, 110, 5, "#7f86b5", "#b79aa6", rough=(120, 45, 12, 5), peak=(420, 260, 120)); p.snow(y, 90, "#f6f2f4")
    y = p.hills(490, 60, 8, "#7c7a9a", "#c59a82", rough=(160, 50, 14)); p.mist(500, 40, "#ffd9a6", .6)
    p.hills(540, 26, 9, "#b68b45", "#8d6a2e"); p.hills(590, 22, 11, "#8f8a3c", "#5d5f25")
    p.yurt(520, 604, 300); p.yurt(900, 575, 170); p.yurt(205, 580, 140)
    p.hills(690, 24, 14, "#5f6a2a", "#2f3717")
    for x, y0, w in ((1010, 180, 34), (1110, 235, 22), (900, 250, 18)): p.bird(x, y0, w, "#2b2740")
    r = p.r
    for _ in range(420):
        x = r.integers(0, 1600); y0 = 690 + r.random() * 310; h = 18 + (y0 - 690) * .12; p_c = ("#8d9440", "#b9a44c", "#4b5a24")[r.integers(3)]
        p.line([(x, y0), (x + h * .25, y0 - h)], p_c, 1.6, alpha=.6)
    save(p, "KZ_1")


def KZ_2():
    p = Pic(seed=31).sky((0, "#0b2036"), (.4, "#154a5c"), (.62, "#2c8076"), (1, "#0f3a3e")); p.stars(150, 420); p.glow(420, 420, 620, "#ffcf7a", .35)
    for i, c in enumerate(("#f3cf7a", "#e8a24a", "#d9603f", "#b02f3c", "#7a2148")): # the two strings open out into riders' hills
        t = np.clip((p.xx - 640) / 960, 0, 1); y = 345 + t ** 1.1 * (70 + i * 62) + np.sin(t * 9 + i * .8) * 34 * t + np.sin(t * 21 + i * 2) * 12 * t
        b = y + 6 + t * (74 + i * 8); m = np.clip(p.yy - y + .5, 0, 1) * np.clip(b - p.yy + .5, 0, 1) * (p.xx > 640); p.lay(m, c, .92); p.lay(np.clip(2 - np.abs(p.yy - y), 0, 1) * (p.xx > 640), "#fff0c8", .7)
    for k in range(5): # horses along the top ribbon
        x = 1000 + k * 120; t = (x - 640) / 960; y = 345 + t ** 1.1 * 70 + math.sin(t * 9) * 34 * t + math.sin(t * 21) * 12 * t - 4; horse(p, x, y, 46, "#241208")
    p.lute(330, 500, 27, 900); save(p, "KZ_2")


def horse(p, x, y, s, c):
    X = lambda u: x + u * s; Y = lambda v: y - v * s
    p.poly([(X(-.55), Y(.62)), (X(-.5), Y(.86)), (X(0), Y(.80)), (X(.4), Y(.9)), (X(.5), Y(.66)), (X(.35), Y(.5)), (X(-.35), Y(.52))], c, curve=True)
    p.poly([(X(.3), Y(.86)), (X(.62), Y(1.26)), (X(.72), Y(1.34)), (X(.78), Y(1.24)), (X(1.04), Y(1.08)), (X(.98), Y(1.0)), (X(.74), Y(1.06)), (X(.54), Y(.7))], c, curve=True)
    for a, b in (((-.45, .6), [(-.72, .34), (-1.0, .22)]), ((-.36, .58), [(-.42, .3), (-.72, .04)]), ((.4, .6), [(.72, .42), (.66, .16)]), ((.34, .58), [(.62, .3), (.94, .28)])): p.line([(X(u), Y(v)) for u, v in [a] + b], c, s * .10, curve=True)
    p.line([(X(-.5), Y(.8)), (X(-.8), Y(.86)), (X(-1.1), Y(.66))], c, s * .10, curve=True)


def KZ_3():
    p = Pic(seed=4).sky((0, "#0d1233"), (.3, "#27306b"), (.5, "#8a4f78"), (.58, "#f09a6a"), (1, "#f09a6a"))
    p.stars(170, 420); p.moon(1180, 215, 78)
    p.hills(575, 34, 21, "#3a2a52", "#2b2046"); p.hills(598, 14, 23, "#241a3c")
    p.water(604, "#8d5074", "#141436", "#ffd9a0", 1180, 110)
    # the plain bowed lute, as tall as a monument, whose neck turns into geese flying off
    p.glow(560, 380, 380, "#ff9d5c", .35)
    cx = 560
    p.poly([(cx - 15, 120), (cx + 15, 120), (cx + 17, 330), (cx - 17, 330)], "#4a2415", "#2d140c"); p.poly([(cx - 18, 82), (cx, 70), (cx + 18, 82), (cx + 16, 130), (cx - 16, 130)], "#3a1b10", curve=True)
    for q in (-1, 1): p.line([(cx + q * 14, 104 + q * 8), (cx + q * 52, 98 + q * 8)], "#5a2d1a", 8)
    p.poly([(cx - 22, 300), (cx - 78, 330), (cx - 96, 400), (cx - 70, 455), (cx - 44, 480), (cx - 58, 560), (cx - 26, 600), (cx, 606), (cx + 26, 600), (cx + 58, 560), (cx + 44, 480), (cx + 70, 455), (cx + 96, 400), (cx + 78, 330), (cx + 22, 300)], "#8c4c28", "#4a2413", curve=True)
    p.poly([(cx - 44, 480), (cx - 56, 560), (cx - 26, 598), (cx + 26, 598), (cx + 56, 560), (cx + 44, 480)], "#e9cf9f", "#b48b55", curve=True)
    p.ell(cx, 390, 60, 56, "#2a120a"); p.rect(cx - 18, 520, cx + 18, 534, "#3a1b10", r=3)
    for q in (-6, 6): p.line([(cx + q, 120), (cx + q * 1.5, 526)], "#f5ead6", 3)
    p.line([(cx - 190, 500), (cx + 210, 455)], "#2d140c", 8); p.line([(cx - 190, 514), (cx + 214, 463)], "#f2e6cd", 3)
    for k in range(9): t = k / 8; p.bird(700 + 420 * t + 14 * (k % 2), 250 - 150 * t + 60 * abs(t - .5), 26 - 9 * t, "#f7dcc0")
    p.reflect(612, .30)
    save(p, "KZ_3")


def KZ_4():
    p = Pic(seed=6).sky((0, "#3c0f10"), (.5, "#7b241c"), (1, "#2c0d0b"))
    for k in range(-14, 15): p.line([(800, -140), (800 + k * 130, 470)], "#d9822e" if k % 2 else "#a5341f", 9, alpha=.55)
    p.ell(800, -120, 240, 170, "#f7d48e", alpha=.9); p.glow(800, 560, 720, "#ff9d42", .55)
    p.rect(0, 440, 1600, 500, "#a3262c"); p.rect(0, 446, 1600, 452, "#e2b354"); p.rect(0, 488, 1600, 494, "#e2b354")
    for k in range(17):
        x = 50 + k * 94; p.poly([(x, 456), (x + 26, 470), (x, 484), (x - 26, 470)], "#e2b354")
    p.hills(640, 6, 4, "#6e1f1c", "#1e0908")
    p.ell(800, 700, 760, 110, "#8c1f24", "#4a1114"); p.ell(800, 700, 640, 84, "#e2b354", alpha=.85); p.ell(800, 700, 626, 78, "#17635a", "#0c3a38")
    for x, f, robe, dk in ((500, 1, "#1d6f78", "#0d3a44"), (1100, -1, "#a42a3a", "#541321")):
        X, Y = p.sitter(x, 690, 330, robe, dk, "#f0c566", hat="kalpak", face=f)
        ang = 35 if f < 0 else 145  # necks point away from the middle, up
        p.lute(X(.22), Y(.33), ang, 330)
        p.arm([(X(.30), Y(.66)), (X(.52), Y(.44)), (X(.30), Y(.33))], robe, 44); p.arm([(X(-.36), Y(.64)), (X(-.50), Y(.48)), (X(-.22), Y(.52))], dk, 42)
    for k, (x, y, s0) in enumerate(((700, 330, 46), (770, 270, 34), (835, 330, 40), (905, 285, 48))):
        c = "#ffe3a3" if k < 2 else "#ffc48a"; p.ell(x, y, s0 * .34, s0 * .27, c); p.line([(x + s0 * .30, y), (x + s0 * .30, y - s0 * 1.15), (x + s0 * .75, y - s0 * .8)], c, s0 * .12)
    save(p, "KZ_4")


def KZ_5():
    p = Pic(seed=8).sky((0, "#1c5d74"), (.25, "#49a0a0"), (.45, "#f7dc91"), (.55, "#ffeebc"), (1, "#ffeebc"))
    p.glow(800, 430, 900, "#ffd777", .7); p.ell(800, 420, 105, 105, "#fff7d8")
    for r in range(3): p.lay(np.abs(np.hypot(p.xx - 800, p.yy - 420) - (170 + r * 75)) < 2.5, "#fff7d8", .45 - r * .1)
    cols = ("#e2b04a", "#d19a3a", "#bf842e", "#a86c26", "#8a531f", "#683b19", "#452511")
    for i, c in enumerate(cols): # the steppe as sound waves
        t = p.xx / 1600; base = 470 + i * 62
        y = base + np.sin(t * (9 + i * 2.2) + i * 1.3) * (16 + i * 3) * (0.55 + .45 * np.sin(t * 3 + i)) + np.sin(t * 31 + i) * 4
        m = np.clip(p.yy - y + .5, 0, 1); p.lay(m, c, 1, hexc(c) * .72); p.lay(np.clip(2.6 - np.abs(p.yy - y - 2), 0, 1), "#fff0bd", .55)
    for x, y, w in ((430, 210, 40), (520, 260, 26), (1150, 190, 32)): p.bird(x, y, w, "#153c49")
    p.lute(600, 560, 62, 620)
    save(p, "KZ_5")


# ====================================================================== Korea
def KR_1():
    p = Pic(seed=12).sky((0, "#33415f"), (.3, "#8d8fa3"), (.5, "#f1cdb0"), (.6, "#f8dfc4"), (1, "#f8dfc4"))
    p.hills(380, 70, 31, "#7685a0", "#b3a6ad", rough=(180, 50, 16)); p.mist(400, 50, "#f8dfc4", .7); p.hills(430, 40, 33, "#44586a", "#7d868b", rough=(90, 24, 9, 4)); p.mist(470, 36, "#f6dcc3", .6)
    for x, h in ((70, 260), (1530, 300), (1430, 190), (180, 170)): p.pine(x, 560, h, "#233a36", .1 if x < 800 else -.1)
    p.rect(150, 440, 1450, 560, "#2a1410"); p.rect(150, 450, 1450, 560, "#6e2219", "#3a120e")
    for k in range(20):
        x = 160 + k * 67.4; p.rect(x - 9, 440, x + 9, 562, "#9d3527", "#5f1c15");
        if k < 19: p.rect(x + 18, 478, x + 50, 560, "#20524c", "#123632"); p.line([(x + 34, 478), (x + 34, 560)], "#0d2523", 2)
    for k in range(40): x = 160 + k * 32.8; p.rect(x, 432, x + 18, 446, "#1f7a66" if k % 2 else "#c8553a")
    p.eave(800, 430, 1420, 120, "#4a525a", "#262b31", .10)
    for i in range(4): p.rect(110 - i * 34, 560 + i * 22, 1490 + i * 34, 584 + i * 22, ("#cbbfae", "#b5a896", "#9f9280", "#8a7d6c")[i], ("#a89b89", "#938673", "#7d705f", "#695d4e")[i])
    p.rect(0, 648, 1600, 1000, "#7a6f5f", "#3a342c"); p.poly([(690, 648), (910, 648), (1120, 1000), (480, 1000)], "#a99c88", "#5f5647")
    for k in range(9): # dancers in rows
        for row, (y, h) in enumerate(((632, 46), (668, 58))):
            x = 800 + (k - 4) * (74 + row * 14); p.poly([(x - h * .22, y), (x - h * .13, y - h * .62), (x + h * .13, y - h * .62), (x + h * .22, y)], "#8e1d2c", "#4c0f1a"); p.ell(x, y - h * .74, h * .12, h * .14, "#e0b088"); p.rect(x - h * .1, y - h * .95, x + h * .1, y - h * .82, "#16110f")
    p.mist(600, 26, "#f8dfc4", .25)
    save(p, "KR_1")


def crane(p, x, y, s, flip=1, body="#141317", wing="#2a2931", tip="#0a0a0c"):
    X = lambda u: x + u * s * flip; Y = lambda v: y - v * s
    p.poly([(X(-.1), Y(.02)), (X(-.5), Y(.35)), (X(-.9), Y(.85)), (X(-1.0), Y(1.25)), (X(-.6), Y(1.12)), (X(-.05), Y(.75)), (X(.28), Y(.25)), (X(.25), Y(.02))], wing, tip, curve=True)
    for k in range(6): t = k / 5; p.line([(X(.15 - .1 * t), Y(.2)), (X(-.2 - .72 * t), Y(1.0 + .16 * t - .14 * (1 - t)))], "#5a5966", s * .012, alpha=.7)
    p.line([(X(-.35), Y(-.02)), (X(-1.0), Y(-.24))], "#a5473a", s * .025); p.line([(X(-.35), Y(-.06)), (X(-1.05), Y(-.32))], "#a5473a", s * .025)
    p.poly([(X(-.65), Y(-.05)), (X(-.3), Y(.12)), (X(.15), Y(.14)), (X(.42), Y(.06)), (X(.3), Y(-.12)), (X(-.2), Y(-.16))], body, tip, curve=True)
    p.line([(X(.36), Y(.02)), (X(.62), Y(.10)), (X(.86), Y(.28)), (X(1.10), Y(.34))], body, s * .065, curve=True); p.ell(X(1.12), Y(.35), s * .06, s * .05, "#e9e4da"); p.ell(X(1.12), Y(.385), s * .035, s * .022, "#d0312d"); p.poly([(X(1.16), Y(.37)), (X(1.42), Y(.34)), (X(1.16), Y(.33))], "#c9a24e")
    p.poly([(X(.02), Y(.02)), (X(.12), Y(.45)), (X(.42), Y(.9)), (X(.78), Y(1.2)), (X(.80), Y(.9)), (X(.62), Y(.45)), (X(.35), Y(.05))], wing, tip, curve=True)


def KR_2():
    p = Pic(seed=14).sky((0, "#d9c7a1"), (.5, "#efe2c2"), (1, "#e4d2aa"))
    p.ell(1060, 290, 190, 190, "#fbf3dc"); p.glow(1060, 290, 420, "#fff4d4", .5)
    p.hills(520, 90, 41, "#b9ad95", "#e4d6b6", rough=(120, 40, 14), alpha=.8); p.mist(520, 46, "#efe2c2", .8); p.hills(570, 60, 43, "#8f8a7c", "#cdbf9f", rough=(90, 30, 10)); p.mist(600, 40, "#efe2c2", .8)
    crane(p, 980, 330, 190); crane(p, 1290, 180, 105); crane(p, 720, 200, 92)
    p.pine(90, 660, 560, "#26322c", .18); p.hills(650, 16, 45, "#6d6652", "#3c372c")
    X, Y = p.sitter(420, 660, 280, "#e9e6df", "#a9a79e", "#26303f", hat="gat")
    p.poly([(230, 566), (690, 590), (694, 612), (232, 590)], "#4a2716", "#2a140b")
    for k in range(5): p.line([(250, 568 + k * 4), (686, 590 + k * 4)], "#f0e2bd", 1.4)
    for k in range(12): x = 330 + k * 24; p.rect(x, 560 + k * 1.2, x + 6, 588 + k * 1.2, "#1d0f08")
    p.arm([(X(.30), Y(.62)), (X(.60), Y(.46)), (X(.70), Y(.34))], "#d8d5cc", 38); p.arm([(X(-.34), Y(.62)), (X(-.58), Y(.44)), (X(-.30), Y(.33))], "#c4c1b7", 38)
    p.rect(1480, 90, 1530, 260, "#b3372c", r=6)
    for k, ch in enumerate("현학금"): p.text(ch, 1505, 120 + k * 54, 36, "#f8efdc", "malgunbd.ttf")
    save(p, "KR_2", vig=.22)


def KR_3():
    p = Pic(seed=32).sky((0, "#1b2440"), (.45, "#4a3f63"), (.6, "#d98a5c"), (1, "#d98a5c")); p.glow(800, 420, 800, "#ffb56b", .5)
    p.hills(540, 60, 34, "#3a3353", "#2a2540", rough=(130, 40, 14)); p.mist(560, 34, "#f0a878", .5); p.hills(640, 8, 35, "#33291f", "#17120e")
    cx = 800
    for r in range(6): p.lay(np.clip(2.4 - np.abs(np.hypot(p.xx - cx, (p.yy - 400) * 1.05) - (270 + r * 82)), 0, 1), "#ffe0a8", .40 - r * .06)
    p.rect(330, 600, 1270, 640, "#8b8274", "#5d564b"); p.eave(cx, 168, 1120, 120, "#454c54", "#22272d", .16)
    p.rect(390, 172, 1210, 208, "#7d2a1e", "#4e1811")
    for k in range(26): p.rect(400 + k * 31.4, 178, 416 + k * 31.4, 200, "#1f7a66" if k % 2 else "#d69a4a")
    for x in (410, 1190): p.rect(x - 22, 200, x + 22, 610, "#9d3527", "#5a1b14"); p.rect(x - 32, 596, x + 32, 616, "#a0978a")
    p.line([(cx, 205), (cx, 246)], "#1d1712", 14); p.line([(cx - 22, 262), (cx - 18, 236), (cx + 18, 236), (cx + 22, 262)], "#3b5348", 14, curve=True)
    body = smooth([(cx - 88, 256), (cx - 128, 300), (cx - 148, 400), (cx - 158, 500), (cx - 162, 566)], closed=False) + smooth([(cx - 162, 566), (cx - 80, 576), (cx, 572), (cx + 80, 576), (cx + 162, 566)], closed=False) + smooth([(cx + 162, 566), (cx + 158, 500), (cx + 148, 400), (cx + 128, 300), (cx + 88, 256)], closed=False)
    p.poly(body, "#6f9382", "#2d463d")
    p.poly([(cx - 88, 258), (cx - 124, 300), (cx - 142, 400), (cx - 152, 560), (cx - 118, 564), (cx - 104, 400), (cx - 88, 300)], "#bfe0cc", alpha=.22, curve=True)
    for y, w in ((296, 127), (322, 134), (530, 160), (556, 162)): p.line(smooth([(cx - w, y - 3), (cx, y + 7), (cx + w, y - 3)], closed=False), "#b9d4c0", 3, alpha=.7)
    for k in range(-5, 6): p.ell(cx + k * 27, 548 - abs(k) * .6, 8, 8, "#b9d4c0", alpha=.55); p.ell(cx + k * 23, 313 - abs(k) * .8, 6, 6, "#b9d4c0", alpha=.55)
    for q in (-1, 1): # flying figures
        x = cx + q * 62; p.ell(x, 424, 12, 14, "#b9d4c0", alpha=.8); p.poly([(x - 14 * q, 440), (x + 16 * q, 452), (x + 30 * q, 480), (x - 26 * q, 484)], "#b9d4c0", alpha=.75, curve=True); p.line([(x, 416), (x + 36 * q, 384), (x + 20 * q, 356)], "#b9d4c0", 4, curve=True, alpha=.6)
    p.ell(cx, 470, 30, 30, "#b9d4c0", alpha=.7); p.ell(cx, 470, 16, 16, "#54776a")
    for q in (-1, 1): p.line([(1000 + q * 36 + 60, 200), (1060 + q * 60, 486)], "#d9c6a0", 4)
    p.rect(972, 470, 1150, 510, "#a3683a", "#5a3319", r=14); p.ell(974, 490, 10, 20, "#d9a56a")
    save(p, "KR_3")


def KR_4():
    p = Pic(seed=15).sky((0, "#20252f"), (.5, "#39322f"), (1, "#191210"))
    for k in range(8):
        x0 = 130 + k * 168; t = 12 if k % 2 else 0
        p.rect(x0, 80 + t, x0 + 162, 600 + t, "#efe3c8", "#cdb891"); p.rect(x0, 80 + t, x0 + 162, 110 + t, "#27465a"); p.rect(x0, 568 + t, x0 + 162, 600 + t, "#27465a"); p.line([(x0, 80 + t), (x0, 600 + t)], "#4c2a1b", 6)
    m = Pic(1600, 1000, 15);
    for seed, b, c in ((51, 330, "#b9b7a4"), (53, 400, "#8d9487"), (55, 470, "#667369")):
        y = p.ridge(b, 70, seed, (90, 30, 10)); mk = np.clip(p.yy - y[None] + .5, 0, 1) * (p.yy < 566) * (p.xx > 136) * (p.xx < 1470); p.lay(mk, c, .55, "#e9dcc0")
    p.glow(800, 420, 700, "#ffcf8a", .25)
    p.poly([(60, 610), (1540, 610), (1700, 1000), (-100, 1000)], "#8a6a3e", "#3a2815"); p.poly([(260, 625), (1340, 625), (1450, 820), (150, 820)], "#c9ab6a", "#8f7240")
    # singer with a fan
    cx, b = 660, 720; H = 470
    p.ell(cx, b, 150, 18, "#000000", alpha=.35)
    p.poly([(cx - 46, b - H * .52), (cx + 46, b - H * .52), (cx + 110, b - H * .25), (cx + 150, b), (cx, b + 12), (cx - 150, b), (cx - 112, b - H * .25)], "#b3263f", "#5e1226", curve=False)
    for k in (-80, -40, 0, 40, 80): p.line([(cx + k * .4, b - H * .5), (cx + k * 1.35, b - 4)], "#7c1a31", 4, alpha=.7)
    p.poly([(cx - 52, b - H * .5), (cx - 58, b - H * .68), (cx - 34, b - H * .78), (cx + 34, b - H * .78), (cx + 58, b - H * .68), (cx + 52, b - H * .5)], "#f2ecdc", "#cfc3a6", curve=True)
    p.line([(cx - 4, b - H * .77), (cx + 10, b - H * .6), (cx + 2, b - H * .36)], "#274a7a", 13, curve=True)
    p.rect(cx - 13, b - H * .83, cx + 13, b - H * .75, "#d99f6f"); p.ell(cx, b - H * .89, 38, 46, "#e6b48a", "#c98d62"); p.poly([(cx - 41, b - H * .88), (cx - 38, b - H * .97), (cx, b - H * 1.01), (cx + 38, b - H * .97), (cx + 41, b - H * .88), (cx + 20, b - H * .95), (cx - 20, b - H * .95)], "#17100d", curve=True); p.ell(cx - 46, b - H * .86, 15, 15, "#17100d"); p.ell(cx + 4, b - H * .845, 7, 9, "#6b241d")
    p.arm([(cx + 48, b - H * .72), (cx + 120, b - H * .76), (cx + 178, b - H * .92)], "#f2ecdc", 40, "#e6b48a"); p.arm([(cx - 48, b - H * .72), (cx - 92, b - H * .55), (cx - 70, b - H * .42)], "#e4dac2", 40, "#e6b48a")
    fx, fy = cx + 184, b - H * .95
    fan = [(fx, fy)] + [(fx + math.cos(math.radians(a)) * 130, fy - math.sin(math.radians(a)) * 130) for a in range(10, 151, 5)]; p.poly(fan, "#f7efdd", "#d7b98a")
    for a in range(10, 151, 14): p.line([(fx, fy), (fx + math.cos(math.radians(a)) * 128, fy - math.sin(math.radians(a)) * 128)], "#8c5a34", 2.5)
    # drummer
    X, Y = p.sitter(1050, 730, 320, "#e9e6df", "#a6a395", "#26303f", hat="gat", face=-1)
    p.ell(X(.62), Y(.22), 46, 92, "#8c3a20", "#5a2313"); p.ell(X(.80), Y(.22), 40, 92, "#f0ddb4", "#cfae73"); p.ell(X(.80), Y(.22), 24, 56, "#b03a2c", alpha=.5)
    p.arm([(X(.30), Y(.64)), (X(.55), Y(.58)), (X(.66), Y(.48))], "#e9e6df", 40); p.line([(X(.64), Y(.50)), (X(.86), Y(.36))], "#5a3217", 8); p.arm([(X(-.34), Y(.62)), (X(-.1), Y(.40)), (X(.38), Y(.28))], "#cfccc2", 40)
    save(p, "KR_4")


def KR_5():
    p = Pic(seed=17).sky((0, "#5d5aa0"), (.3, "#d98bb0"), (.48, "#ffd1ac"), (1, "#ffd1ac"))
    p.ell(1130, 300, 88, 88, "#fff1cf"); p.glow(1130, 300, 480, "#ffd9a0", .6)
    for i, (b, a, c) in enumerate(((330, 90, "#b88bb8"), (400, 80, "#9277ad"), (460, 70, "#6b629c"), (530, 60, "#454b7e"))):
        p.hills(b, a, 61 + i, c, "#f0b9ad" if i < 3 else "#3b4272", rough=(130, 42, 14)); p.mist(b + 70, 34, "#ffd1c0", .45)
    p.hills(600, 46, 71, "#2f3a55", "#171f33", rough=(260, 60));
    path = smooth([(820, 590), (760, 618), (880, 660), (680, 715), (900, 800), (560, 1000)], closed=False)
    for (x0, y0), (x1, y1) in zip(path[:-1], path[1:]): w = 6 + (y0 - 590) * .11; p.line([(x0, y0), (x1, y1)], "#e6b99a", w, alpha=.9)
    p.pine(250, 640, 420, "#141d2c", .16); p.pine(1430, 650, 330, "#141d2c", -.14); p.pine(1320, 630, 180, "#1b2438", -.1)
    for x, y, h, c in ((800, 606, 60, "#f4efe6"), (842, 608, 54, "#c2405a")):
        p.poly([(x - h * .2, y), (x - h * .1, y - h * .7), (x + h * .1, y - h * .7), (x + h * .2, y)], c); p.ell(x, y - h * .82, h * .11, h * .12, "#3a2420");
        if c == "#f4efe6": p.ell(x, y - h * .88, h * .24, h * .03, "#15110f")
    for k in range(6): p.bird(430 + k * 46, 190 + abs(k - 2.5) * 18, 17, "#3c3563")
    save(p, "KR_5")


# ====================================================================== Vietnam
def VN_1():
    p = Pic(seed=33).sky((0, "#123a3c"), (1, "#061a1c")); cx, cy, K = 800, 400, 1.0; p.glow(cx, cy, 900, "#3f8f7a", .35)
    p.ell(cx, cy + 18, 520, 520, "#000000", alpha=.35); p.ell(cx, cy, 512, 512, "#6f5a2c", "#3d3016"); p.ell(cx, cy, 500, 500, "#a88a45", "#6a5326")
    G, D = "#f2d68a", "#33270f"
    def ring(r, w, c=G, a=1.0): p.lay(np.clip(w / 2 + .5 - np.abs(np.hypot(p.xx - cx, p.yy - cy) - r), 0, 1), c, a)
    for r in (492, 478, 420, 408, 318, 306, 222, 212, 132, 122): ring(r, 3)
    for r, n, q in ((449, 96, 11), (363 + 34, 0, 0), (217, 0, 0)):
        for k in range(n):
            a = k * 2 * math.pi / n; p.ell(cx + math.cos(a) * r, cy + math.sin(a) * r, q, q, G, alpha=.9); p.ell(cx + math.cos(a) * r, cy + math.sin(a) * r, q * .55, q * .55, D)
    p.lay(((np.hypot(p.xx - cx, p.yy - cy) < 406) & (np.hypot(p.xx - cx, p.yy - cy) > 320)).astype(float), D, .55)
    for k in range(16): # long-billed birds flying round
        a = k * 2 * math.pi / 16; c, sn = math.cos(a), math.sin(a); T = lambda u, v: (cx + c * (363 + v) - sn * u, cy + sn * (363 + v) + c * u)
        p.poly([T(u, v) for u, v in ((-58, 4), (-20, -9), (14, -7), (30, 2), (62, 6), (30, 10), (12, 12), (-20, 10))], G, curve=True); p.poly([T(u, v) for u, v in ((-12, 6), (-34, 34), (4, 26), (14, 6))], G, curve=True); p.poly([T(u, v) for u, v in ((-8, -4), (-30, -30), (4, -22), (12, -4))], G, curve=True)
    p.lay(((np.hypot(p.xx - cx, p.yy - cy) < 305) & (np.hypot(p.xx - cx, p.yy - cy) > 223)).astype(float), D, .40)
    for k in range(18): # feathered dancers
        a = k * 2 * math.pi / 18 + .1; c, sn = math.cos(a), math.sin(a); T = lambda u, v: (cx + c * (226 + v) - sn * u, cy + sn * (226 + v) + c * u)
        p.line([T(-7, 2), T(0, 30)], G, 5); p.line([T(8, 2), T(0, 30)], G, 5); p.line([T(0, 26), T(1, 50)], G, 9); p.ell(*T(2, 58), 6, 6, G); p.line([T(0, 46), T(18, 52)], G, 4); p.line([T(1, 62), T(-8, 78)], G, 4); p.line([T(2, 62), T(4, 79)], G, 4); p.line([T(3, 62), T(16, 76)], G, 4)
    for k in range(40): a = k * 2 * math.pi / 40; p.ell(cx + math.cos(a) * 172, cy + math.sin(a) * 172, 9, 9, G if k % 2 else "#d0ac5a", alpha=.9)
    p.lay((np.hypot(p.xx - cx, p.yy - cy) < 120).astype(float), D, .6); p.glow(cx, cy, 260, "#ffcf6b", .55)
    pts = []
    for k in range(28): a = k * math.pi / 14 - math.pi / 2; r = 112 if k % 2 == 0 else 44; pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    p.poly(pts, "#ffe9a8"); p.ell(cx, cy, 30, 30, "#fff6d8"); save(p, "VN_1", vig=.45)


def VN_2():
    p = Pic(seed=19).sky((0, "#241437"), (.3, "#5d2a55"), (.5, "#e07a52"), (.6, "#ffc077"), (1, "#ffc077"))
    p.stars(80, 300); p.glow(800, 470, 800, "#ffb15c", .55)
    p.hills(520, 40, 81, "#5d2c4c", "#3a1b38");
    for x, h in ((60, 330), (170, 250), (1540, 350), (1430, 240)): p.palm(x, 600, h, "#20101f", .1 if x < 800 else -.1, seed=int(x))
    b = 600
    p.poly([(190, b - 150), (1410, b - 150), (1440, b), (160, b)], "#9c5a4a", "#54272a")
    for k in range(5): p.rect(190, b - 130 + k * 26, 1410, b - 128 + k * 26, "#3f1a20", alpha=.35)
    p.rect(180, b - 160, 1420, b - 146, "#d19a62")
    for x, w, h in ((800, 64, 116), (650, 46, 92), (950, 46, 92)): p.rect(x - w, b - h, x + w, b, "#1c0c14", r=0); p.ell(x, b - h, w, w * .5, "#1c0c14"); p.glow(x, b - 40, w * 2, "#ff9b45", .35)
    for x, w in ((300, 190), (1300, 190)):
        p.rect(x - w * .42, b - 250, x + w * .42, b - 158, "#7a231d", "#4c1414"); p.eave(x, b - 238, w * 1.1, 46, "#c98f3a", "#7c4c1c", .2, "#f3cf7a")
        for k in range(5): xx = x - w * .36 + k * w * .18; p.rect(xx - 5, b - 240, xx + 5, b - 158, "#b03a28")
    p.rect(480, b - 290, 1120, b - 158, "#4f1513", "#2d0b0e"); p.glow(800, b - 220, 300, "#ffa94e", .5)
    for k in range(9): x = 500 + k * 75; p.rect(x - 9, b - 290, x + 9, b - 158, "#c2412d", "#7a1f1a")
    p.eave(800, b - 276, 760, 74, "#dd9f3e", "#8a541d", .2, "#f7d98b")
    p.rect(600, b - 400, 1000, b - 350, "#8a2a20", "#4c1414")
    for k in range(6): x = 615 + k * 74; p.rect(x - 7, b - 400, x + 7, b - 350, "#c2412d")
    p.eave(800, b - 392, 520, 78, "#e8ad48", "#98601f", .2, "#f7d98b")
    for q in (-1, 1): p.line(smooth([(800 + q * 132, b - 470), (800 + q * 165, b - 486), (800 + q * 150, b - 506), (800 + q * 120, b - 492)], closed=False), "#f3cf7a", 8)
    p.water(b, "#7a3a44", "#180c1e", "#ffcf8a", 800, 260); p.reflect(b, .55)
    for x, c in ((260, "#ffb347"), (430, "#ff7a59"), (1180, "#ffd166"), (1360, "#ff8f6b"), (610, "#ffd166"), (1010, "#ffb347")):
        y = 640 + (x * 7 % 90); p.glow(x, y, 80, c, .7); p.poly([(x - 18, y - 18), (x + 18, y - 18), (x + 13, y + 8), (x - 13, y + 8)], c, "#fff0c0")
    save(p, "VN_2")


def lotus(p, x, y, s, c="#f07aa0", c2="#ffd9e4"):
    for a in (-62, 62, -34, 34, 0):
        t = math.radians(a); ex, ey = x + math.sin(t) * s, y - math.cos(t) * s; nx, ny = math.cos(t) * s * .26, math.sin(t) * s * .26; mx, my = (x + ex) / 2, (y + ey) / 2
        p.poly([(x, y), (mx - nx, my - ny), (ex, ey), (mx + nx, my + ny)], c, c2, curve=True)


def pad(p, x, y, r, c="#1f6b56"): p.ell(x, y, r, r * .30, c, hexc(c) * .7); p.line([(x, y), (x + r * .9, y - r * .06)], "#0d3a33", r * .03)


def VN_3():
    p = Pic(seed=22).sky((0, "#5fb0b7"), (.3, "#a9d8c6"), (.5, "#fbe6b8"), (1, "#fbe6b8"))
    p.glow(420, 330, 560, "#fff0b5", .7); p.ell(420, 330, 64, 64, "#fffbe4")
    for i, (b, a, c) in enumerate(((400, 120, "#9cc9bd"), (440, 110, "#6fae9f"), (480, 80, "#47897d"))): p.hills(b, a, 91 + i, c, "#cfe4c4", rough=(60, 22, 9)); p.mist(b + 60, 26, "#fbf0cf", .5)
    # village gate and banyan on the far bank
    p.rect(0, 512, 1600, 540, "#3f6a44", "#2c4d36")
    for x, s in ((1220, 1.0),):
        p.rect(x - 60, 420, x + 60, 525, "#c9a06c", "#8f6a42"); p.rect(x - 24, 455, x + 24, 525, "#3a2a1c"); p.eave(x, 420, 190, 50, "#9c4a30", "#5c2818", .22)
    for k in range(9): p.ell(1380 + (k % 3) * 60, 400 + (k // 3) * 36, 64, 48, ("#2f6b4a", "#3b7d54", "#275c41")[k % 3])
    p.rect(1425, 450, 1455, 525, "#4a3322"); p.palm(130, 525, 210, "#2a5a41", .12, 3); p.palm(210, 525, 160, "#336a4b", -.1, 4)
    p.water(532, "#8ccbbd", "#1f5f5f", "#fff6d5", 430, 160); p.reflect(532, .35)
    # boat
    bx, by = 800, 660
    p.ell(bx, by + 26, 360, 22, "#0d3535", alpha=.45)
    figs = ((640, "#b5304a", "#6b1830", "quai"), (760, "#d9822e", "#8a4a16", "quai"), (960, "#20304e", "#111a30", "khan"))
    for x, c, c2, hat in figs:
        X, Y = p.sitter(x, by - 8, 260, c, c2, "#ffe0a0" if hat == "quai" else "#e9e6df", hat=hat, hatc="#23305a", face=1 if x < 800 else -1)
        if hat == "quai" and x < 700: p.ell(X(.55), Y(.45), 44, 46, "#e3c98e", "#a98246"); p.arm([(X(.30), Y(.62)), (X(.50), Y(.50)), (X(.50), Y(.42))], c, 30)
        else: p.arm([(X(.30), Y(.62)), (X(.52), Y(.50)), (X(.62), Y(.58))], c, 30)
    p.poly(smooth([(bx - 380, by - 46), (bx - 250, by - 14), (bx, by - 6), (bx + 250, by - 14), (bx + 380, by - 46)], closed=False) + smooth([(bx + 380, by - 46), (bx + 270, by + 30), (bx, by + 44), (bx - 270, by + 30), (bx - 380, by - 46)], closed=False), "#7a4426", "#3a1d0f")
    p.line(smooth([(bx - 378, by - 44), (bx - 250, by - 12), (bx, by - 4), (bx + 250, by - 12), (bx + 378, by - 44)], closed=False), "#c98743", 6)
    p.line([(1120, 400), (1230, 700)], "#8a5a30", 8)
    for x, y, r in ((180, 660, 90), (330, 720, 120), (1330, 690, 110), (1480, 640, 80), (1180, 780, 130), (500, 800, 140)): pad(p, x, y, r)
    for x, y, s in ((210, 640, 60), (1400, 660, 66), (330, 690, 46), (1510, 625, 40)): p.line([(x, y), (x - 6, y + 30)], "#1f6b56", 5); lotus(p, x, y, s)
    save(p, "VN_3", vig=.22)


def VN_4():
    p = Pic(seed=34).sky((0, "#101a3c"), (.4, "#3b2f66"), (.6, "#9a5a7a"), (1, "#2a1f3c")); p.stars(120, 400); p.moon(1150, 240, 120)
    for k in range(9): # bamboo
        x = (60, 130, 215, 20, 300, 1420, 1500, 1570, 1340)[k]; ln = (.05, .02, .06, .03, .08, -.05, -.02, -.04, -.08)[k]; c = ("#173a35", "#1d4a40", "#122f2d")[k % 3]
        p.line([(x, 1000), (x + 1000 * ln, 0)], c, 22 - k % 3 * 5)
        for j in range(7): y = 60 + j * 140 + k * 17; xx = x + (1000 - y) * ln; p.line([(xx - 12, y), (xx + 12, y)], "#0a1f1d", 4)
        for j in range(5): y = 40 + j * 110 + k * 23; xx = x + (1000 - y) * ln; q = 1 if (j + k) % 2 else -1; p.poly([(xx, y), (xx + q * 50, y + 14), (xx + q * 120, y + 70), (xx + q * 46, y + 34)], c, curve=True)
    p.hills(600, 4, 1, "#1b1530", "#0d0a1a")
    # the box, the gourd, the rod and the one string
    p.ell(800, 606, 470, 26, "#000000", alpha=.4)
    p.poly([(360, 540), (1230, 520), (1250, 596), (350, 606)], "#8a3f26", "#4a1c12"); p.poly([(360, 540), (1230, 520), (1215, 498), (385, 516)], "#dca868", "#c58c4c"); p.poly([(360, 540), (1230, 520), (1230, 526), (360, 546)], "#e8c07c")
    for x, y in ((520, 572), (800, 566), (1080, 560)): p.poly([(x - 46, y), (x, y - 17), (x + 46, y), (x, y + 17)], "#e8c07c", alpha=.85); p.ell(x, y, 9, 9, "#6b2a1a")
    p.line([(445, 520), (438, 400), (430, 280), (398, 190), (340, 150)], "#3a2013", 12, curve=True); p.ell(340, 148, 12, 10, "#3a2013")
    p.poly([(418, 470), (404, 440), (420, 408), (444, 396), (466, 410), (478, 442), (464, 470)], "#c98743", "#7a4426", curve=True)
    xs = np.linspace(436, 1190, 160); y0 = 405 + (xs - 436) / 754 * 104; env = np.sin(np.pi * (xs - 436) / 754)
    for k, a in ((3, .16), (2, .25), (1, .4), (0, 1.0)): p.line(list(zip(xs, y0 + env * (26 + k * 10) * np.sin(xs * .042 + k * .8))), "#ffe9b0", 3.2, alpha=a)
    p.glow(800, 440, 420, "#ffd27a", .25)
    for x, y, t in ((620, 300, 40), (730, 230, 52), (860, 310, 36)): p.ell(x, y, t * .34, t * .27, "#ffe9b0"); p.line([(x + t * .30, y), (x + t * .30, y - t * 1.15), (x + t * .75, y - t * .8)], "#ffe9b0", t * .12)
    save(p, "VN_4")


def VN_5():
    p = Pic(seed=25).sky((0, "#081026"), (.35, "#15305a"), (.55, "#2f6a7a"), (1, "#2f6a7a"))
    p.stars(220, 480); p.moon(380, 220, 84)
    p.hills(560, 16, 95, "#12303a", "#0d232c"); p.water(575, "#1c4d5c", "#050d1c", "#ffe9b8", 380, 120)
    for x, h, l, s in ((1500, 470, -.16, 2), (1400, 380, .1, 5), (70, 360, .14, 7), (1290, 520, .12, 9)): p.palm(x, 600, h, "#071620", l, s)
    # stilt house with a lit porch
    p.glow(1010, 480, 480, "#ffae55", .65)
    for x in range(770, 1281, 72): p.rect(x - 5, 570, x + 5, 668, "#1a0f0c")
    p.rect(730, 560, 1310, 578, "#5c3820", "#2e1a10")
    p.rect(800, 390, 1250, 562, "#e58f3c", "#8a4a1e"); p.rect(800, 390, 1250, 562, "#ffc873", alpha=.35)
    for x in (770, 900, 1140, 1280): p.rect(x - 7, 380, x + 7, 562, "#3a2013")
    p.poly([(720, 400), (860, 262), (1180, 262), (1325, 400)], "#7d5a33", "#3f2a16")
    for k in range(26): x = 735 + k * 23; p.line([(870 + (x - 735) * .52, 264), (x, 398)], "#2d1d0f", 2.5, alpha=.5)
    for x in (860, 1180): p.line([(x, 400), (x, 420)], "#3a2013", 2); p.glow(x, 436, 110, "#ffd27a", .9); p.ell(x, 436, 14, 18, "#fff0c0")
    for x, f, c, c2, inst in ((900, 1, "#3b4f7a", "#1c2744", "lute"), (1030, 1, "#8c2f3a", "#4c1620", "zither"), (1150, -1, "#33614f", "#173428", "fiddle")):
        X, Y = p.sitter(x, 560, 165, c, c2, "#f0d8a0", face=f)
        if inst == "lute": p.lute(X(.15), Y(.36), 145, 190, shape="moon")
        elif inst == "zither": p.poly([(x - 60, 548), (x + 78, 538), (x + 80, 550), (x - 58, 562)], "#7a4426", "#3a1d0f")
        else: p.line([(X(.36), Y(.22)), (X(.30), Y(.95))], "#2d1710", 6); p.ell(X(.36), Y(.22), 15, 18, "#8a4a26"); p.line([(X(.05), Y(.42)), (X(.75), Y(.36))], "#f0e2bd", 3)
        p.arm([(X(.30), Y(.62)), (X(.5), Y(.48)), (X(.32), Y(.36))], c, 20)
    p.reflect(582, .40)
    # sampan
    p.poly(smooth([(330, 640), (430, 668), (620, 672), (730, 640)], closed=False) + smooth([(730, 640), (640, 700), (420, 700), (330, 640)], closed=False), "#1a0f0c"); p.poly([(440, 668), (470, 612), (590, 612), (620, 668)], "#2b1a10", "#140b07", curve=False); p.glow(530, 640, 60, "#ffb868", .8)
    for x, y, t in ((1010, 180, 30), (1075, 130, 38), (1140, 190, 26)): p.ell(x, y, t * .34, t * .27, "#ffd88a"); p.line([(x + t * .30, y), (x + t * .30, y - t * 1.15), (x + t * .75, y - t * .8)], "#ffd88a", t * .12)
    save(p, "VN_5")


# ====================================================================== posters, map, folding screen
def poster(name, top, bot, ray, word, native, accent, motif):
    p = Pic(1050, 1400, 5).sky((0, top), (1, bot)); cx, cy = 525, 560
    p.sunburst(cx, cy, 12, ray, .16); p.glow(cx, cy, 620, ray, .35)
    for k, r in enumerate((372, 352)): p.ell(cx, cy, r, r, accent if k == 0 else "#f6ead2", None if k == 0 else "#e5cfa4")
    motif(p, cx, cy)
    p.rect(40, 40, 1010, 48, accent); p.rect(40, 1352, 1010, 1360, accent); p.rect(40, 40, 48, 1360, accent); p.rect(1002, 40, 1010, 1360, accent)
    p.text(word, cx, 1080, 112 if len(word) < 9 else 92, "#f9efd9", track=10); p.text(native, cx, 1190, 60, accent, "malgun.ttf" if ord(native[0]) > 0x3000 else "segoeuii.ttf")
    p.rect(cx - 90, 1262, cx + 90, 1266, accent); p.text("MUSIC WITHOUT BORDERS", cx, 1302, 30, "#f9efd9", "georgia.ttf", track=8)
    p.finish(os.path.join(TEX, name + ".png"), vig=.35)


def janggu(p, cx, cy, s):
    p.ell(cx - s * 1.0, cy, s * .28, s * .62, "#e8d3a2", "#c19a5c"); p.poly(smooth([(cx - s, cy - s * .6), (cx - s * .5, cy - s * .42), (cx, cy - s * .16), (cx + s * .5, cy - s * .42), (cx + s, cy - s * .6)], closed=False) + smooth([(cx + s, cy + s * .6), (cx + s * .5, cy + s * .42), (cx, cy + s * .16), (cx - s * .5, cy + s * .42), (cx - s, cy + s * .6)], closed=False), "#b8322a", "#6d1714")
    for k in range(-3, 4): p.line([(cx - s, cy + k * s * .19), (cx + s, cy - k * s * .19)], "#f3e3bd", s * .02)
    p.ell(cx + s, cy, s * .28, s * .62, "#f6e7c4", "#d2b077"); p.ell(cx + s, cy, s * .15, s * .34, "#c0392b", alpha=.5)


def posters():
    poster("P_Hall1", "#0c5a5e", "#06282f", "#f1c15a", "KAZAKHSTAN", "Қазақстан", "#e2b354", lambda p, x, y: p.lute(x - 100, y + 160, 62, 640))
    poster("P_Hall0", "#4a1d63", "#1f0c33", "#ffcf6b", "VIETNAM", "Việt Nam", "#f0c25e", lambda p, x, y: p.lute(x - 95, y + 150, 60, 620, shape="moon"))
    poster("P_Hall3", "#8c1f2b", "#360c18", "#ffc98a", "KOREA", "한국", "#f1c27a", lambda p, x, y: janggu(p, x, y, 220))
    def rings(p, x, y):
        for a, c in ((-90, "#e5503f"), (150, "#1fae93"), (30, "#8f5bd6")):
            t = math.radians(a); p.ell(x + math.cos(t) * 112, y + math.sin(t) * 112, 170, 170, c, alpha=.72)
        p.ell(x - 22, y + 34, 34, 27, "#fff6df"); p.line([(x + 8, y + 34), (x + 8, y - 74), (x + 52, y - 40)], "#fff6df", 13)
    poster("P_Hall2", "#1b2a5e", "#0a1030", "#ffd98a", "ONE STAGE", "three rooms, one song", "#f3cf7a", rings)


def worldmap():
    """Not to scale: a stylised journey between the three rooms."""
    p = Pic(1560, 1050, 9).sky((0, "#14254a"), (1, "#0a1330"))
    n = gaussian_filter(p.r.standard_normal((1050, 1560)), 60); n /= n.std()
    for k in np.linspace(-1.6, 1.6, 12): p.lay(np.clip(1.4 - np.abs(n - k) * 55, 0, 1), "#3e5c93", .38)
    A, B, C = (390, 420), (1180, 400), (1010, 800)
    for a, b, m in ((A, B, (800, 250)), (B, C, (1480, 560)), (C, A, (800, 540))):
        q = [(1 - t) ** 2 * np.array(a) + 2 * t * (1 - t) * np.array(m) + t * t * np.array(b) for t in np.linspace(0, 1, 60)]
        for i in range(0, 59, 2): p.line([q[i], q[i + 1]], "#f3cf7a", 5)
    for (x, y), c, w, w2 in ((A, "#1fae93", "Kazakhstan", "dombra · qobyz · sybyzgy"), (B, "#e5503f", "Korea", "eunggo · geomungo · haegeum"), (C, "#8f5bd6", "Vietnam", "đàn bầu · đàn tranh · đàn nguyệt")):
        p.glow(x, y, 240, c, .8); p.ell(x, y, 84, 84, c); p.ell(x, y, 74, 74, "#f6ead2", "#e5cfa4")
        if c == "#1fae93": p.lute(x - 20, y + 30, 60, 130)
        elif c == "#8f5bd6": p.lute(x - 20, y + 28, 60, 130, shape="moon")
        else: janggu(p, x, y, 44)
        p.text(w, x, y + 122, 46, "#fff4dc"); p.text(w2, x, y + 168, 25, "#cfd6ea", "segoeuii.ttf")
    p.text("THE JOURNEY", 780, 110, 60, "#f3cf7a", track=14); p.text("three musical worlds under one roof", 780, 170, 30, "#cfd6ea", "georgiai.ttf")
    p.rect(24, 24, 1536, 30, "#e2b354"); p.rect(24, 1020, 1536, 1026, "#e2b354"); p.rect(24, 24, 30, 1026, "#e2b354"); p.rect(1530, 24, 1536, 1026, "#e2b354")
    p.finish(os.path.join(TEX, "P_Map.png"), vig=.4)


def krscreen():
    """Sun, moon and five peaks (irworobongdo), the screen that stood behind the king's throne."""
    W, H = 2100, 960
    p = Pic(W, H, 7).sky((0, "#2c4f6e"), (.6, "#6d8f96"), (1, "#8fa79a"))
    p.ell(1590, 190, 88, 88, "#c93a2c"); p.ell(510, 190, 88, 88, "#f4ead2")
    for cx, h, w in ((1050, 640, 300), (640, 500, 250), (1460, 500, 250), (270, 400, 230), (1830, 400, 230)):
        for k, c in enumerate(("#1c5f57", "#2a8a74", "#1b4f78")):
            f = 1 - k * .22; base = 820
            p.poly(smooth([(cx - w * f, base), (cx - w * f * .72, base - h * f * .45), (cx - w * f * .42, base - h * f * .84), (cx, base - h * f), (cx + w * f * .42, base - h * f * .84), (cx + w * f * .72, base - h * f * .45), (cx + w * f, base)], closed=False), c, "#12383f")
            p.line(smooth([(cx - w * f, base), (cx - w * f * .72, base - h * f * .45), (cx - w * f * .42, base - h * f * .84), (cx, base - h * f), (cx + w * f * .42, base - h * f * .84), (cx + w * f * .72, base - h * f * .45), (cx + w * f, base)], closed=False), "#e2c06a", 4, alpha=.8)
    for x, q in ((130, 1), (1970, -1), (300, 1), (1800, -1)):
        p.line([(x, 900), (x + q * 22, 640), (x - q * 10, 420)], "#b3402f", 30, curve=True)
        for u, v in ((-70, 470), (60, 430), (-10, 380), (95, 520), (-95, 560)): p.ell(x + u, v, 78, 34, "#1f5a3e", "#12382a")
    for row in range(5):
        y = 800 + row * 34
        for k in range(-1, 36):
            x = k * 62 + (row % 2) * 31
            for r, c in ((31, "#f1ead6"), (24, "#24566e"), (16, "#f1ead6"), (9, "#24566e")): p.lay(((np.hypot(p.xx - x, p.yy - y) < r) & (p.yy < y + 4)).astype(float), c)
    p.finish(os.path.join(TEX, "P_KRScreen.png"), vig=.15)


ALL = dict(KZ_1=KZ_1, KZ_2=KZ_2, KZ_3=KZ_3, KZ_4=KZ_4, KZ_5=KZ_5, KR_1=KR_1, KR_2=KR_2, KR_3=KR_3, KR_4=KR_4, KR_5=KR_5, VN_1=VN_1, VN_2=VN_2, VN_3=VN_3, VN_4=VN_4, VN_5=VN_5, posters=posters, map=worldmap, screen=krscreen)
for k, f in ALL.items():
    if k in ONLY or (not ONLY and k[:3] not in ("KZ_", "KR_", "VN_")): f()
