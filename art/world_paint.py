"""Paints the world's textures stroke by stroke, with nothing but numpy. Blender's own python has it:
    blender -b -P art/world_paint.py -- [brush] [ripples] [rings] [sky_0 .. sky_3] [ceiling]      (all when nothing is named)

Everything is data, not colour; the shaders mix it with the palette of the place (Place.cs).
  brush    r short gouache strokes, g long strokes, b paper grain, a soft blotches. Mean .5, tiles.
  ripples  rg slope of the water, one slope per brush dab, so a mirror image breaks up into dabs. b dab value, a soft swell. Tiles.
  rings    rain on water: r distance to the nearest drop's edge, gb direction, a when it falls. Tiles.
  sky_N    cloud panorama, 360 degrees wide, 0 to 60 degrees high. r cover, g light on it, b form (0 belly .. 1 crown), a distance.
  ceiling  clouds overhead, seen from below, tiles. Same channels.
Clouds are first modelled as heaps of overlapping puffs (a tiny depth buffer with normals), lit, and then painted over with
three passes of strokes, big to small, that follow the forms.
"""
import sys, os, math, struct, zlib
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "game/Assets/Resources/Paint")
R = np.random.default_rng


def save(name, a, folder=OUT):
    """a: H x W x 3 or 4 floats 0..1, row 0 at the top."""
    os.makedirs(folder, exist_ok=True); a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); h, w, c = a.shape
    raw = np.zeros((h, w * c + 1), np.uint8); raw[:, 1:] = a.reshape(h, -1)
    chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    with open(os.path.join(folder, name + ".png"), "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw.tobytes(), 6)) + chunk(b"IEND", b""))
    print("painted", name, a.shape)


# ---- fields ---------------------------------------------------------------------------------------------------------
def blur(a, s, wrap_y=True):
    """Gaussian blur by FFT, wraps in x (and y). a: H x W or H x W x C."""
    if a.ndim == 3: return np.stack([blur(a[..., i], s, wrap_y) for i in range(a.shape[2])], -1)
    pad = 0 if wrap_y else int(s * 3) + 1
    if pad: a = np.pad(a, ((pad, pad), (0, 0)), "edge")
    h, w = a.shape; fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None]
    b = np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (math.pi * s) ** 2 * (fx * fx + fy * fy)), s=a.shape)
    return b[pad:h - pad] if pad else b


def noise(h, w, scale, seed, octaves=4, stretch=1):
    """Tiling smooth noise, mean 0, about -1..1. scale in pixels, stretch > 1 makes it wider than tall."""
    out = np.zeros((h, w)); amp = 1; r = R(seed)
    fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None]
    for _ in range(octaves):
        n = np.fft.irfft2(np.fft.rfft2(r.normal(size=(h, w))) * np.exp(-2 * (math.pi * scale * .4) ** 2 * ((fx * stretch) ** 2 + fy * fy)), s=(h, w)); out += amp * n / (n.std() + 1e-9); amp *= .5; scale *= .5
    return out / out.std() * .45


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


# ---- brush ----------------------------------------------------------------------------------------------------------
_bristle = [np.interp(np.linspace(0, 1, 64), np.linspace(0, 1, n), R(40 + i).random(n)) for i, n in enumerate((14, 18, 22, 26, 17, 20, 24, 29))]
_edge = [np.convolve(np.pad(R(80 + i).random(64), 3, "wrap"), np.ones(7) / 7, "valid") for i in range(8)]
_stamps = {}


def stamp(length, width, angle, v, dry):
    """Opacity of one stroke: soft head, ragged sides, bristles showing towards the dry end."""
    k = (int(length), int(width * 2), int(round(angle / math.pi * 32)) % 64, v, dry)
    if k in _stamps: return _stamps[k]
    an = k[2] * math.pi / 32; c, s = math.cos(an), math.sin(an); half = int(math.ceil((length + width) / 2)) + 1; y, x = np.mgrid[-half:half + 1, -half:half + 1].astype(np.float32)
    u = (x * c - y * s) / (length / 2); t = (x * s + y * c) / (width / 2); i = np.clip(((u + 1) * 31.5).astype(int), 0, 63); j = np.clip(((t + 1) * 31.5).astype(int), 0, 63)
    side = 1 - .38 * _edge[v][i] - .25 * np.clip(np.abs(u) - .55, 0, 1) / .45; a = smooth(0, .34, side - np.abs(t)) * smooth(0, .3, 1.04 - np.abs(u))
    a *= 1 - dry * smooth(-.4, 1, u) * smooth(.35, .75, _bristle[v][j]); _stamps[k] = a.astype(np.float32); return _stamps[k]


def stroke(canvas, x, y, length, width, angle, value, alpha=1, v=0, dry=.6, wrap_y=True):
    """One dab of value (per channel) on an H x W x C canvas that wraps."""
    a = stamp(length, width, angle, v, dry); n = a.shape[0] // 2; h, w = canvas.shape[:2]; x, y = int(x), int(y); x0, y0, x1, y1 = x - n, y - n, x + n + 1, y + n + 1
    if x0 >= 0 and x1 <= w and y0 >= 0 and y1 <= h: p = canvas[y0:y1, x0:x1]; p += (value - p) * (a * alpha)[..., None]; return
    xs = np.arange(x0, x1) % w; ys = np.arange(y0, y1); keep = np.ones(len(ys), bool)
    if wrap_y: ys = ys % h
    else: keep = (ys >= 0) & (ys < h); ys = ys[keep]
    if len(ys) and a.shape[0] <= min(w, h): ix = np.ix_(ys, xs); p = canvas[ix]; canvas[ix] = p + (value - p) * (a[keep] * alpha)[..., None]


def level(a, spread=.17): a = a - a.mean(); return np.clip(.5 + a / (a.std() + 1e-9) * spread, 0, 1)


# ---- small tiles ----------------------------------------------------------------------------------------------------
def brush():
    n, r = 512, R(1); flow = noise(n, n, 170, 2, 2) * 1.6; c = np.full((n, n, 1), .5, np.float32); g = c.copy()
    for L, W, count, al in ((86, 26, 900, .8), (52, 15, 2200, .75), (30, 8, 3600, .6)):
        for _ in range(count): x, y = r.random(2) * n; stroke(c, x, y, L * r.uniform(.7, 1.3), W * r.uniform(.8, 1.2), flow[int(y), int(x)] + r.normal() * .25, r.random(), al, r.integers(8), .9)
    for L, W, count, al in ((190, 16, 900, .8), (120, 8, 2200, .7), (70, 4, 2500, .6)):
        for _ in range(count): x, y = r.random(2) * n; stroke(g, x, y, L * r.uniform(.6, 1.3), W * r.uniform(.8, 1.2), r.normal() * .03, r.random(), al, r.integers(8), .9)
    fibre = noise(n, n, 3, 5, 2) + noise(n, n, 10, 6, 1, 4) * .5 + noise(n, n, 40, 7, 1, .3) * .3
    save("brush", np.stack([level(c[..., 0]), level(g[..., 0]), level(fibre, .15), level(noise(n, n, 120, 8, 4), .2)], -1))


def ripples():
    n, r = 512, R(11); c = np.zeros((n, n, 3), np.float32)
    for L, W, count, al, amp in ((96, 30, 700, .85, .8), (56, 16, 2400, .85, 1), (34, 9, 3600, .75, 1.1)):
        for _ in range(count): x, y = r.random(2) * n; a = r.normal() * .22; s = r.normal(size=2) * amp; stroke(c, x, y, L * r.uniform(.7, 1.3), W * r.uniform(.7, 1.3), a, np.array([s[0] * .7, s[1], r.random() * 2 - 1]), al, r.integers(8), .5)
    c = blur(c, 1.1); s = c[..., :2] - c[..., :2].mean((0, 1)); s /= s.std() * 3.2; swell = noise(n, n, 110, 12, 3)
    save("ripples", np.stack([.5 + .5 * s[..., 0], .5 + .5 * s[..., 1], level(c[..., 2]), level(swell, .2)], -1))


def rings():
    n, r = 512, R(21); out = np.zeros((n, n, 4)); out[..., 1:3] = .5; best = np.zeros((n, n)); drops = []; yy, xx = np.mgrid[0:n, 0:n]
    for tries in range(6000):
        rad = r.uniform(22, 62) if tries < 2500 else r.uniform(12, 26); x, y = r.random(2) * n
        if all(((x - a + n / 2) % n - n / 2) ** 2 + ((y - b + n / 2) % n - n / 2) ** 2 > (rad + q) ** 2 * .8 for a, b, q in drops): drops.append((x, y, rad))
    for k, (x, y, rad) in enumerate(drops):
        dx, dy = (xx - x + n / 2) % n - n / 2, (yy - y + n / 2) % n - n / 2; d = np.sqrt(dx * dx + dy * dy) + 1e-6; f = 1 - d / rad; m = f > best; best[m] = f[m]
        out[m] = np.stack([f, .5 + .5 * dx / d, .5 - .5 * dy / d, np.full_like(f, (k * .618) % 1)], -1)[m]       # image rows run down, v runs up
    save("rings", out)


# ---- clouds ---------------------------------------------------------------------------------------------------------
class Clouds:
    """A depth buffer for puffs on a W x H panorama that wraps in x. y runs up, in pixels."""
    def __init__(s, w=2048, h=512, wrap_y=False): s.w, s.h, s.wrap_y = w, h, wrap_y; s.top = np.full((h, w), -1e9, np.float32); s.n = np.zeros((h, w, 3), np.float32); s.far = np.zeros((h, w), np.float32); s.base = np.full((h, w), -1e9, np.float32)

    def puff(s, x, y, rx, ry, z=0, far=0, base=-1e9, lump=1):
        """z: how near (pixels), far: 0 near .. 1 in the haze, base: nothing below this height."""
        x0, x1, y0, y1 = int(x - rx) - 1, int(x + rx) + 2, int(y - ry) - 1, int(y + ry) + 2
        if not s.wrap_y: y0, y1 = max(y0, 0), min(y1, s.h)
        if y1 <= y0 or x1 - x0 > s.w: return
        xs, ys = np.arange(x0, x1), np.arange(y0, y1); dx, dy = ((xs - x) / rx)[None], ((ys - y) / ry)[:, None]; q = 1 - dx * dx - dy * dy; hgt = np.sqrt(np.maximum(q, 0)); top = z + hgt * min(rx, ry) * lump
        ix = np.ix_(ys % s.h, xs % s.w); m = (q > 0) & (top > s.top[ix])
        for dst, src in ((s.top, top), (s.far, np.full_like(top, far)), (s.base, np.full_like(top, base))): p = dst[ix]; p[m] = src[m]; dst[ix] = p
        p = s.n[ix]; p[m] = np.stack([np.broadcast_to(dx, q.shape), np.broadcast_to(dy, q.shape), hgt], -1)[m]; s.n[ix] = p

    def heap(s, x, base, wide, tall, r, z=0, far=0, size=1, flat=.75, count=None, grain=3):
        """A cumulus: puffs under a lumpy outline, each with smaller ones budding on its crown."""
        count = count or int(10 + wide * tall / (60 * 60 * size * size) * 7); f = [r.uniform(0, 6.28) for _ in range(5)]
        for _ in range(count):
            u = np.clip(r.normal() * .42, -1, 1); crown = tall * (1 - abs(u) ** 1.7) * (.62 + .22 * math.sin(u * 5 + f[0]) + .16 * math.sin(u * 11 + f[1])); v = r.random() ** .65
            rad = tall * r.uniform(.16, .3) * (1.15 - .45 * v) * size ** .3; px, py = x + u * wide, base + max(0, crown * v - rad * .5); s.bud(px, py, rad, flat, z + r.uniform(0, 1) * tall * .25 - v * tall * .12, far, base, r, grain)

    def bud(s, x, y, rad, flat, z, far, base, r, deep):
        s.puff(x, y, rad, rad * flat, z, far, base)
        if deep <= 0 or rad < 4: return
        for _ in range(7 if deep > 1 else 5):
            a = r.uniform(-.35, 3.5); d = r.uniform(.5, .95); s.bud(x + math.cos(a) * rad * d, y + math.sin(a) * rad * flat * d, rad * r.uniform(.3, .55), flat, z + rad * r.uniform(-.1, .45), far, base, r, deep - 1)

    def roll(s, x0, x1, y, rad, r, z=0, far=0, flat=.4, rise=0, base=-1e9, grain=2, dens=1.0):
        """A long bank of cloud from x0 to x1."""
        n = int(abs(x1 - x0) / (rad * .55) * dens); f = r.uniform(0, 6.28)
        for k in range(n):
            t = (k + r.random()) / n; e = math.sin(math.pi * min(1, max(0, t))) ** .5; q = rad * r.uniform(.55, 1.1) * (.35 + .65 * e); s.bud(x0 + (x1 - x0) * t, y + rise * t + math.sin(t * 9 + f) * rad * .35 + r.normal() * rad * .22, q, flat, z + r.uniform(0, rad * .5), far, base, r, grain)

    def wisp(s, yaw, span, e, rad, r, far):
        """A flat little fair-sized cloud: a long foot with two shorter banks on top. Degrees."""
        for k in range(3): s.roll(at(yaw - span * (.5 - k * .13)), at(yaw + span * (.5 - k * .17)), (e + k * 2.1) * DEG, rad * (.62 + k * .2), r, 30 - k * 10, far, .5, r.uniform(-9, 9), grain=2, dens=1.2)

    def lit(s, sun, soft=.35, inner=False):
        """Light, form and cover of every pixel. sun = (degrees round from the middle, degrees up). inner: light falls down the middle of a ring of cloud."""
        h, w = s.h, s.w; seen = (s.top > -1e8).astype(np.float32); y = np.arange(h)[:, None]; n = s.n / np.maximum(np.linalg.norm(s.n, axis=2, keepdims=True), 1e-6)
        if inner: l = np.stack([np.full((h, w), .18), np.full((h, w), .78), np.full((h, w), .6)], -1)
        else:
            az = (np.arange(w) / w - .5) * 2 * math.pi - math.radians(sun[0]); e = math.radians(sun[1]); l = np.stack([np.broadcast_to(-np.sin(az) * math.cos(e), (h, w)), np.full((h, w), math.sin(e) + .25), np.broadcast_to(-np.cos(az) * math.cos(e) * .9, (h, w))], -1)
        l = l / np.linalg.norm(l, axis=2, keepdims=True); d = (n * l).sum(2); top = np.where(seen > 0, s.top, s.top[s.top > -1e8].min() if seen.any() else 0)
        def fill(a, q): return blur(a * seen, q, s.wrap_y) / (blur(seen, q, s.wrap_y) + 1e-3)
        ao = np.clip((top - fill(top, 14)) / 22, -1, 1) * .5 + np.clip((top - fill(top, 40)) / 60, -1, 1) * .5
        if inner: light = np.clip(.16 + .62 * smooth(-.25, .95, d) + .26 * ao, 0, 1); form = np.clip(.46 + n[..., 1] * .30 + ao * .34, 0, 1)
        else: light = np.clip(d * (1 - soft) + soft * .5 + ao * .38 + .08, 0, 1); form = np.clip(.5 + n[..., 1] * .34 + ao * .42, 0, 1)
        under = smooth(-2, 26, y - s.base); cover = seen * np.where(s.base > -1e8, .0 + under, 1)
        return np.stack([cover, light, form, s.far], -1).astype(np.float32), n


def paint(target, normal, seed, scale=2, wrap_y=False, sizes=((110, 42, 2.4), (54, 21, 2.8), (27, 10, 2.6))):
    """Repaints a modelled cloud picture (row 0 = bottom) with strokes that follow its forms, scale times larger. Broad and calm inside, finer only where light meets shade."""
    h, w = target.shape[:2]; r = R(seed); a = target[..., :1]; t = target.copy()
    for q in (6, 24, 90): near = blur(target[..., 1:] * a, q, wrap_y) / (blur(a, q, wrap_y) + 1e-4); m = (t[..., :1] < .02) & (blur(a, q, wrap_y) > .004); t[..., 1:] = np.where(m, near, t[..., 1:])
    gx, gy = blur(normal[..., 0] * a[..., 0], 7, wrap_y), blur(normal[..., 1] * a[..., 0], 7, wrap_y); ang = np.arctan2(gx, np.abs(gy) + .12); lit = target[..., 1] * a[..., 0]; busy = np.clip(np.abs(lit - blur(lit, 5, wrap_y)) * 5 + np.abs(a - blur(a, 4, wrap_y))[..., 0] * 1.2, 0, 1)
    H, W = h * scale, w * scale; big = lambda q: np.repeat(np.repeat(blur(t, q, wrap_y), scale, 0), scale, 1); c = blur(big(7), 4, wrap_y).astype(np.float32); src = [blur(t, q, wrap_y) for q in (8, 4, 1.4)]
    for k, (L, B, cover) in enumerate(sizes):
        n = int(W * H / (L * B) * cover); xs, ys = r.random(n) * w, r.random(n) * h; b = busy[ys.astype(int), xs.astype(int)]; keep = r.random(n) < (1 if k == 0 else np.clip(b * (2, 1.7)[k - 1] + (.25, .02)[k - 1], 0, 1)); s = src[k]
        for x, y in zip(xs[keep], ys[keep]):
            i, j = int(y), int(x); v = s[i, j].copy()
            if v[0] < .015: continue
            v[1] += r.normal() * .035; v[2] += r.normal() * .04; v[0] += r.normal() * .04
            stroke(c, x * scale, y * scale, L * r.uniform(.7, 1.3), B * r.uniform(.8, 1.2), ang[i, j] + r.normal() * .13, v, (.62, .6, .62)[k], r.integers(8), .35, wrap_y)
    return np.clip(c * .62 + blur(np.repeat(np.repeat(blur(t, 1.6, wrap_y), scale, 0), scale, 1), 2, wrap_y) * .38, 0, 1)      # the drawing shows through the paint: crowns stay round


# ---- the four skies -------------------------------------------------------------------------------------------------
W, H, DEG = 2048, 384, 2048 / 360          # model size: 5.7 pixels a degree, 0 to 67.5 degrees up


def at(yaw): return (yaw / 360 + .5) * W     # degrees round from straight ahead


def sky_0():
    """Soggy Bottom: long wet rolls breaking up, a gap of light over the horizon."""
    s, r = Clouds(W, H), R(100)
    for _ in range(16): x = r.random() * W; s.roll(x, x + r.uniform(160, 420), r.uniform(18, 44), r.uniform(7, 12), r, -60, r.uniform(.75, .95), .3, 0, -1e9, 1)
    for yaw, wide, tall, b in ((-80, 22, 25, 6), (-50, 15, 15, 7), (-14, 12, 6, 8), (16, 14, 9, 7), (44, 18, 20, 6), (72, 21, 26, 5), (108, 17, 15, 7), (152, 24, 22, 6), (-162, 18, 16, 7), (-118, 22, 24, 6)): s.heap(at(yaw), b * DEG, wide * DEG, tall * DEG, r, 0, .3 + r.uniform(0, .15), 2.2, .7, grain=2)
    for yaw, span, e in ((-12, 26, 27), (24, 30, 22), (-46, 22, 31), (58, 24, 33), (96, 26, 29), (134, 24, 33), (-84, 24, 36), (-132, 28, 30), (176, 26, 34)): s.wisp(yaw, span, e, 21, r, r.uniform(.35, .55))
    for yaw, span, e, rad, rise in ((-100, 40, 40, 44, 14), (-58, 30, 46, 40, -10), (-24, 26, 41, 26, 6), (30, 34, 48, 42, -14), (62, 30, 42, 46, 12), (118, 40, 43, 48, -10), (168, 36, 40, 44, 10), (-146, 34, 44, 46, -12)):
        for k in range(3): s.roll(at(yaw - span / 2 + k * 5), at(yaw + span / 2 - k * 4), (e - k * 3.4) * DEG, rad * (1 - k * .22), r, 60 + k * 14, r.uniform(.1, .25), .6, rise, grain=2, dens=1.1)
    return s, (-28, 12), False


def sky_1():
    """Chimney Row: heaped evening clouds with the last light under them."""
    s, r = Clouds(W, H), R(211)
    for _ in range(18): x = r.random() * W; s.roll(x, x + r.uniform(180, 460), r.uniform(12, 52), r.uniform(5, 9), r, -60, r.uniform(.65, .9), .28, 0, -1e9, 1)
    for yaw, wide, tall, b in ((-66, 25, 33, 4), (-104, 19, 22, 5), (-32, 15, 14, 5), (4, 13, 8, 6), (58, 19, 17, 5), (90, 26, 32, 4), (128, 20, 20, 5), (164, 24, 28, 4), (-142, 24, 26, 4), (-174, 16, 16, 5)): s.heap(at(yaw), b * DEG, wide * DEG, tall * DEG, r, 0, .2 + r.uniform(0, .25), 2.4, .82, grain=2)
    for yaw, span, e in ((-14, 30, 28), (28, 26, 33), (56, 26, 27), (-50, 22, 37), (96, 26, 38), (140, 28, 31), (-96, 28, 33), (-134, 26, 35), (178, 26, 37)): s.wisp(yaw, span, e, 20, r, r.uniform(.3, .5))
    for yaw, span, e, rad, rise in ((-12, 56, 45, 30, 12), (40, 60, 52, 34, -8), (-84, 60, 55, 38, 6), (140, 70, 54, 38, 0), (-150, 70, 53, 36, 8)): s.roll(at(yaw - span / 2), at(yaw + span / 2), e * DEG, rad, r, 60, .12, .34, rise, grain=2, dens=1.4)
    return s, (30, 4), False


def sky_2():
    """Gale Point: one great shelf of storm rolling over, torn underneath, a slit of light at the edge of the sea."""
    s, r = Clouds(W, H), R(307)
    for e, rad, far, z in ((61, 60, .0, 170), (49, 54, .05, 140), (38, 48, .12, 105), (29, 38, .22, 70), (21, 28, .36, 40)):
        x = r.random() * 200
        while x < W + 200:
            span = r.uniform(380, 720); dip = 8 * DEG * math.cos((x / W - .5) * 2 * math.pi + .9) * (e / 60); s.roll(x, x + span, e * DEG + dip, rad * r.uniform(.85, 1.15), r, z, far, .55, r.uniform(-22, 22), -1e9, 2, 1.5); x += span * r.uniform(.5, .75)
    for _ in range(11): x = r.random() * W; s.roll(x, x + r.uniform(110, 280), r.uniform(8, 14) * DEG, r.uniform(8, 14), r, 190, r.uniform(.5, .7), .36, r.uniform(-12, 12), -1e9, 1)
    for yaw, wide, tall, b in ((-72, 26, 28, 7), (56, 24, 24, 8), (122, 28, 30, 6), (-150, 28, 30, 6)): s.heap(at(yaw), b * DEG, wide * DEG, tall * DEG, r, 90, .22, 2.4, .85, grain=2)
    return s, (-38, 6), False, .72


def sky_3():
    """The Eye: the inside of the storm, one ramp of big billows winding up and up, light on every crown, the shadow of the next turn at its foot."""
    s, r = Clouds(W, H), R(404); turn, turns = 12.5, 6
    for k in reversed(range(-1, turns)):
        x, a, b = 0.0, 1.3, 4.1
        while x < W:
            u = x / W; e = (k + u) * turn + math.sin(u * 4 * math.pi + a) * 1.8 + math.sin(u * 10 * math.pi + b + k) * 1.5; high = min(1, max(0, e / 55)); rad = 24 + 40 * high; q = rad * r.uniform(.62, 1.25); far = .92 - .8 * high ** .7; z = -(k + u) * 130
            s.bud(x, e * DEG, q, .9, z + r.uniform(0, 14), far, -1e9, r, 2); s.bud(x + r.uniform(-.4, .4) * q, e * DEG - q * .85, q * 1.05, .9, z + 10, far, -1e9, r, 1); x += q * r.uniform(.5, .8)
    return s, (0, 60), True


def sky(i):
    s, sun, inner, *soft = (sky_0, sky_1, sky_2, sky_3)[i](); t, n = s.lit(sun, *(soft or (.35,)), inner); return paint(t, n, 900 + i)


def ceiling():
    n, r = 512, R(55); s = Clouds(n, n, True)
    for _ in range(26): x, y = r.random(2) * n; s.roll(x, x + r.uniform(80, 200), y, r.uniform(14, 30), r, r.uniform(0, 40), 0, .6, r.uniform(-20, 20), -1e9, 2)
    t, nn = s.lit((0, 70)); t[..., 2] = blur(t[..., 2], 2); return paint(t, nn, 77, 2, wrap_y=True)


def main():
    names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    todo = {"brush": brush, "ripples": ripples, "rings": rings, "ceiling": lambda: save("ceiling", ceiling()[::-1]), **{f"sky_{i}": (lambda i=i: save(f"sky_{i}", sky(i)[::-1])) for i in range(4)}}
    for n in names or todo: todo[n]()


if __name__ == "__main__": main()
