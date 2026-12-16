"""Paints the effects atlas: game/Assets/Resources/Fx/atlas.png (1024 x 1024, linear data, not a picture).

    .venv/bin/python art/fx_atlas.py [path to LondrinaSolid-Black.ttf]

R = distance to the painted edge (128 = on it), so shapes stay crisp at any size and can be eaten away by raising the cut.
G = paint tone: 0 shadow colour, .5 the colour itself, 1 highlight. B = the order in which the paint wears off (bristle noise).
Twelve big shapes of 256 px (index 0..11, four a row) then sixteen small ones of 128 px (index 16..31, eight a row).
Digits are Londrina Solid Black (OFL). Deterministic.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Captures/font/LondrinaSolid-Black.ttf")
OUT = os.path.join(ROOT, "game/Assets/Resources/Fx/atlas.png")
SS = 4                                                     # supersampling
rng = np.random.RandomState(7)


def bristle(n, along, seed, freq=5, stretch=5):
    """Streaky brush noise 0..1, stretched along an angle in degrees."""
    r = np.random.RandomState(seed); a = math.radians(along); y, x = np.mgrid[0:n, 0:n] / n
    u, v = (x * math.cos(a) + y * math.sin(a)) * freq / stretch, (-x * math.sin(a) + y * math.cos(a)) * freq
    out, amp = 0, 1
    for o in range(4):
        g = r.rand(64, 64); out = out + amp * nd.map_coordinates(g, [(v * 2 ** o + 9 * o) % 64, (u * 2 ** o + 5 * o) % 64], order=3, mode="wrap"); amp *= .55
    return np.clip((out - out.min()) / (np.ptp(out) + 1e-6), 0, 1)


def spline(pts, closed=True, steps=14):
    P = [np.array(p, float) for p in pts]; n = len(P); out = []
    for i in range(n if closed else n - 1):
        g = lambda k: P[k % n] if closed else P[min(max(k, 0), n - 1)]
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        for s in range(steps): t = s / steps; out.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out


class Cell:
    """A canvas in 0..1 units, y down. Each stroke adds to the silhouette and lays its tone on top."""
    def __init__(self, px):
        self.px, self.n = px, px * SS; self.mask = Image.new("L", (self.n, self.n), 0); self.tone = Image.new("L", (self.n, self.n), 128)
        self.m, self.t = ImageDraw.Draw(self.mask), ImageDraw.Draw(self.tone)

    def poly(self, pts, tone=.5, cut=False):
        q = [(x * self.n, y * self.n) for x, y in pts]; self.m.polygon(q, fill=0 if cut else 255); self.t.polygon(q, fill=int(tone * 255))

    def blob(self, x, y, r, tone=.5, ry=None, cut=False):
        ry = ry or r; b = [(x - r) * self.n, (y - ry) * self.n, (x + r) * self.n, (y + ry) * self.n]
        self.m.ellipse(b, fill=0 if cut else 255); self.t.ellipse(b, fill=int(tone * 255))

    def shade(self, pts, tone):
        """Paint inside the silhouette only."""
        self.t.polygon([(x * self.n, y * self.n) for x, y in pts], fill=int(tone * 255))

    def done(self, soft=.012, wobble=.006, brush=.16, along=35, reach=.09, light=.0, core=.0, seed=1):
        """soft: blur of the tones, wobble: hand-cut edges, light: lit from the top left, core: wears off from the middle (+) or the rim (-)."""
        n, px = self.n, self.px; m = np.asarray(self.mask, float) / 255; t = np.asarray(self.tone, float) / 255
        if wobble:
            y, x = np.mgrid[0:n, 0:n].astype(float); w = wobble * n * 2
            dx, dy = (bristle(n, 0, seed + 11, 9, 1) - .5) * w, (bristle(n, 90, seed + 12, 9, 1) - .5) * w
            m = nd.map_coordinates(m, [y + dy, x + dx], order=1, mode="constant"); t = nd.map_coordinates(t, [y + dy, x + dx], order=1, mode="nearest")
        inside = m > .5; d = nd.distance_transform_edt(inside) - nd.distance_transform_edt(~inside); sdf = .5 + d / (2 * reach * n)
        if light:
            h = nd.gaussian_filter(np.clip(d, 0, .22 * n) ** .6, .02 * n); gy, gx = np.gradient(h); k = np.hypot(gx, gy).max() + 1e-6; t = t - light * (gx * .55 + gy * .85) / k * 1.1
        t = nd.gaussian_filter(t, soft * n); grain = bristle(n, along, seed, 7, 7); t = t + (grain - .5) * brush
        t = np.clip(t, 0, 1); t = .5 * smooth(.16, .34, t) + .5 * smooth(.66, .84, t)                     # three flat coats of paint with soft borders
        wear = bristle(n, along + 8, seed + 3, 9, 5)
        if core: wear = wear * .6 + .4 * (np.clip(d / max(d.max(), 1), 0, 1) if core < 0 else 1 - np.clip(d / max(d.max(), 1), 0, 1))
        out = np.stack([np.clip(sdf, 0, 1), np.clip(t, 0, 1), np.clip(wear, 0, 1)], -1)
        return out.reshape(px, SS, px, SS, 3).mean((1, 3))


def smooth(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


# ---- the shapes -----------------------------------------------------------------------------------------------------
def crown(seed, fingers, spread):
    """A splash seen from the side: a flaring bowl of water torn into points along its rim, drops flung off the ends. Stands on the bottom edge."""
    r = np.random.RandomState(seed); c = Cell(256)

    def row(n, w0, w1, hi, web, tone, rim):
        def at(k, h): return .5 + k * (w0 + (w1 - w0) * (h / hi) ** 1.5), .94 - h
        pts, tips = [at(-1, 0), at(-1.02, web * .5)], []
        for i in range(n):
            k = (i + .5) / n * 2 - 1 + r.uniform(-.05, .05); h = hi * (1 - .3 * k * k) * r.uniform(.66, 1.1); w = 1 / n
            pts += [at(k - w * .9, web * r.uniform(.75, 1.1)), at(k - w * .34, web + (h - web) * .4), at(k - w * .1, h * .96), at(k, h), at(k + w * .12, h * .95), at(k + w * .38, web + (h - web) * .4)]; tips.append((*at(k, h), *at(k, h * 1.16), *at(k, web * .5), w))
        pts += [at(1 - .1 / n, web * .8), at(1.02, web * .5), at(1, 0), (.5, .975)]; c.poly(spline(pts), tone)
        for x, y, ux, uy, bx, by, w in tips:
            s = w * r.uniform(.07, .13); c.blob(x, y, s, tone); c.blob(ux + r.uniform(-.02, .02), uy - r.uniform(0, .05), s * r.uniform(.5, .95), rim)
            if rim == 1: c.shade(spline([(bx - s * .5, by), (x - s * .25, y + .01), (bx + s * .9, by)]), 1)
    row(fingers, .17, spread, .72, .4, .1, .5); row(fingers - 1, .23, spread * .96, .5, .24, .5, 1)
    c.shade(spline([(.22, .94), (.32, .89), (.5, .91), (.68, .89), (.78, .94), (.5, .985)]), 1)
    return c.done(soft=.008, brush=.2, along=90, light=.12, seed=seed)


def ring(seed, width, lumps, gaps):
    """Foam ring seen from above."""
    r = np.random.RandomState(seed); c = Cell(256); n = 72; w = [r.uniform(.5, 1.25) for _ in range(n)]; w = nd.gaussian_filter1d(w, 1.6, mode="wrap"); R = .385
    out = [(.5 + math.cos(i / n * 6.2832) * (R + width * w[i]), .5 + math.sin(i / n * 6.2832) * (R + width * w[i])) for i in range(n)]
    inn = [(.5 + math.cos(i / n * 6.2832) * (R - width * .8 * w[(i + 5) % n]), .5 + math.sin(i / n * 6.2832) * (R - width * .8 * w[(i + 5) % n])) for i in range(n)]
    c.poly(spline(out, steps=4), .75); c.poly(spline(inn, steps=4), .2, cut=True)
    for _ in range(lumps): a = r.uniform(0, 6.28); q = R + r.uniform(-width, width) * .9; s = r.uniform(.35, .9) * width; c.blob(.5 + math.cos(a) * q, .5 + math.sin(a) * q, s, r.choice([.5, .75, 1]))
    for _ in range(gaps): a = r.uniform(0, 6.28); s = width * r.uniform(.9, 1.6); c.blob(.5 + math.cos(a) * R, .5 + math.sin(a) * R, s * .6, .2, cut=True)
    return c.done(soft=.006, brush=.3, along=20, seed=seed)


def puff(seed, n):
    """A round gouache cloud: lit lobes over a shadowed belly."""
    r = np.random.RandomState(seed); c = Cell(256); lobes = []
    for i in range(n): a = i / n * 6.283 + r.uniform(-.25, .25); q = .2 + r.uniform(-.02, .04); lobes.append((.5 + math.cos(a) * q, .5 + math.sin(a) * q * .9, r.uniform(.13, .19)))
    lobes.sort(key=lambda l: -l[1]); c.blob(.5, .5, .25, .35)
    for x, y, s in lobes: c.blob(x, y, s, .12 if y > .56 else .5)
    for x, y, s in lobes:
        if y < .6: c.t.ellipse([(x - s * .75) * c.n, (y - s * .85) * c.n, (x + s * .6) * c.n, (y + s * .35) * c.n], fill=245 if y < .5 else 130)
    return c.done(soft=.02, wobble=.01, brush=.28, along=-25, light=.2, core=-1, seed=seed)


def star(seed, points, inner):
    """A cut-paper smack: uneven fat spikes, hot middle."""
    r = np.random.RandomState(seed); c = Cell(256); p, q = [], []
    for i in range(points * 2):
        a = i / (points * 2) * 6.283 + r.uniform(-.07, .07); d = (.47 * r.uniform(.78, 1)) if i % 2 == 0 else inner * r.uniform(.85, 1.1)
        p.append((.5 + math.cos(a) * d, .5 + math.sin(a) * d)); q.append((.5 + math.cos(a) * d * .58, .5 + math.sin(a) * d * .58))
    c.poly(p, .5); c.shade(q, 1); return c.done(soft=.004, wobble=.004, brush=.1, core=1, seed=seed)


def rays(seed, n):
    """Loose dabs flying outwards from an empty middle."""
    r = np.random.RandomState(seed); c = Cell(256)
    for i in range(n):
        a = i / n * 6.283 + r.uniform(-.12, .12); d0, d1 = r.uniform(.2, .26), r.uniform(.36, .47); w = r.uniform(.018, .032); ux, uy = math.cos(a), math.sin(a); at = lambda d, s: (.5 + ux * d - uy * s, .5 + uy * d + ux * s)
        c.poly(spline([at(d0, 0), at((d0 + d1) / 2, w * .8), at(d1 - .02, w), at(d1, 0), at(d1 - .02, -w), at((d0 + d1) / 2, -w * .8)]), r.choice([.5, .8, 1]))
    return c.done(soft=.006, brush=.2, core=1, seed=seed)


def streak(seed):
    """One loaded brush stroke, left to right: dry thin tail, fat wet head."""
    r = np.random.RandomState(seed); c = Cell(256); top, bot = [], []
    for i in range(13): x = i / 12; h = .02 + .2 * smooth(0, .9, np.array(x)) * (1 - smooth(.93, 1.02, np.array(x)) * .75); top.append((.03 + x * .94, .5 - h * r.uniform(.9, 1.1))); bot.append((.03 + x * .94, .5 + h * r.uniform(.9, 1.1)))
    c.poly(spline(top + bot[::-1], steps=8), .5); c.shade(spline([(.35, .47), (.7, .4), (.93, .43), (.95, .5), (.7, .5)]), 1); c.shade(spline([(.3, .55), (.7, .6), (.92, .58), (.7, .66)]), .1)
    out = c.done(soft=.02, wobble=.004, brush=.4, along=0, reach=.12, seed=seed); x = np.arange(256) / 255; out[..., 2] = np.clip(out[..., 2] * .55 + .45 * x[None], 0, 1); return out


def heart():
    c = Cell(256); p = [(.5, .88), (.22, .62), (.09, .4), (.15, .2), (.32, .14), (.45, .22), (.5, .31), (.55, .22), (.69, .13), (.86, .21), (.91, .41), (.77, .63)]
    c.poly(spline(p), .5); c.shade(spline([(.2, .3), (.27, .22), (.36, .22), (.32, .3), (.24, .4)]), 1); c.shade(spline([(.5, .84), (.75, .6), (.86, .42), (.84, .6), (.66, .78)]), .1)
    return c.done(soft=.008, brush=.12, light=.12, seed=3)


def scrap(seed, px=256):
    """A torn bit of canopy with a fold and a row of stitches."""
    r = np.random.RandomState(seed); c = Cell(px); p = []
    for (x0, y0), (x1, y1), torn in (((.16, .2), (.84, .13), 0), ((.84, .13), (.8, .86), 1), ((.8, .86), (.22, .8), 0), ((.22, .8), (.16, .2), 1)):
        for i in range(6): t = i / 6; j = r.uniform(-.045, .045) if torn else 0; p.append((x0 + (x1 - x0) * t + j, y0 + (y1 - y0) * t + j * .3))
    c.poly(p, .5); c.shade([(.55, .0), (1, 0), (1, 1), (.42, 1)], .1)
    for i in range(6): x = .24 + i * .095; c.shade([(x, .255 - x * .08), (x + .05, .25 - x * .08), (x + .05, .285 - x * .08), (x, .29 - x * .08)], 1)
    return c.done(soft=.005, wobble=.004, brush=.22, along=70, seed=seed)


def splat(seed):
    r = np.random.RandomState(seed); c = Cell(256); p = []
    for i in range(22): a = i / 22 * 6.283; d = r.uniform(.17, .22) if i % 2 else r.uniform(.24, .34); p.append((.5 + math.cos(a) * d, .5 + math.sin(a) * d))
    c.poly(spline(p), .5); c.shade(spline([(.36, .42), (.45, .34), (.56, .36), (.5, .42), (.4, .48)]), 1)
    for _ in range(9): a = r.uniform(0, 6.28); d = r.uniform(.36, .45); c.blob(.5 + math.cos(a) * d, .5 + math.sin(a) * d, r.uniform(.012, .035), .6)
    return c.done(soft=.01, brush=.2, light=.25, seed=seed)


def drop():
    """Falls towards +x, like the streak."""
    c = Cell(128); c.poly(spline([(.05, .5), (.35, .4), (.62, .24), (.84, .3), (.93, .5), (.84, .7), (.62, .76), (.35, .6)]), .5); c.shade(spline([(.5, .42), (.66, .33), (.78, .37), (.66, .46)]), 1); c.shade(spline([(.45, .62), (.66, .68), (.86, .62), (.7, .74), (.55, .72)]), .1)
    return c.done(soft=.02, brush=.08, seed=4)


def bead():
    c = Cell(128); c.blob(.5, .5, .38, .5); c.shade(spline([(.3, .36), (.42, .24), (.54, .27), (.44, .38), (.34, .47)]), 1); c.shade(spline([(.3, .74), (.5, .84), (.76, .68), (.82, .5), (.7, .64), (.5, .72)]), .1)
    return c.done(soft=.02, brush=.08, seed=5)


def chip():
    c = Cell(128); c.poly([(.12, .3), (.86, .24), (.9, .7), (.14, .76)], .5); c.shade([(.5, 0), (1, 0), (1, 1), (.44, 1)], .9); return c.done(soft=.006, brush=.12, seed=6)


def glyph(ch, size=128):
    """White-hot fill with a fat ink outline: outline is tone 0, fill tone 1 (the popup picks both colours)."""
    n = 128 * SS; im = Image.new("L", (n, n), 0); f = ImageFont.truetype(FONT, int(n * .8)); d = ImageDraw.Draw(im); b = d.textbbox((0, 0), ch, font=f)
    if ch in "x+": f = ImageFont.truetype(FONT, int(n * .74)); b = d.textbbox((0, 0), ch, font=f)
    d.text((n / 2 - (b[0] + b[2]) / 2, n / 2 - (b[1] + b[3]) / 2), ch, font=f, fill=255); fill = np.asarray(im) > 127
    dist = nd.distance_transform_edt(fill) - nd.distance_transform_edt(~fill); outer = dist + .085 * n; sdf = .5 + outer / (2 * .09 * n); y = np.mgrid[0:n, 0:n][0] / n
    tone = smooth(-.012 * n, .012 * n, dist) * (.5 + .5 * smooth(.56, .5, y + (bristle(n, 10, 9, 6, 6) - .5) * .12)); wear = bristle(n, 20, 12, 6, 5)
    return np.stack([np.clip(sdf, 0, 1), tone, wear], -1).reshape(128, SS, 128, SS, 3).mean((1, 3)), (b[2] - b[0]) / n


big = [crown(21, 8, .44), crown(34, 7, .40), ring(5, .052, 26, 7), ring(8, .022, 10, 12), puff(3, 7), puff(9, 6), star(4, 9, .22), rays(6, 13), streak(2), heart(), scrap(13), splat(17)]
small, widths = [], []
for ch in "0123456789x+": g, w = glyph(ch); small.append(g); widths.append(w)
small += [drop(), bead(), chip(), scrap(29, 128)]
atlas = np.zeros((1024, 1024, 3)); atlas[..., 1] = .5
for i, s in enumerate(big): y, x = i // 4 * 256, i % 4 * 256; atlas[y:y + 256, x:x + 256] = s
for i, s in enumerate(small): y, x = 768 + i // 8 * 128, i % 8 * 128; atlas[y:y + 128, x:x + 128] = s
os.makedirs(os.path.dirname(OUT), exist_ok=True); Image.fromarray((atlas * 255 + .5).astype(np.uint8)).save(OUT, optimize=True)
print("glyph widths:", ", ".join(f"{w:.2f}f" for w in widths), os.path.getsize(OUT) // 1024, "KB")

if os.environ.get("BS_PREVIEW"):                           # what the shader will make of it
    col = np.array([.96, .62, .2]); a = smooth(.47, .53, atlas[..., :1]); g = atlas[..., 1:2]; dark, hot = col * [.5, .42, .75], col * .35 + .65
    rgb = np.where(g < .5, dark + (col - dark) * g * 2, col + (hot - col) * (g * 2 - 1)); Image.fromarray(((rgb * a + np.array([.35, .46, .5]) * (1 - a)) * 255).astype(np.uint8)).save(os.environ["BS_PREVIEW"])
