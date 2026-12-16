"""One hand for all of the interface art: wobbly navy ink, flat gouache fills that miss the line a little, a few brush marks.

Coordinates are pixels at the 1920x1080 reference. A drawing is a Sheet; Sheet.svg() is the source that rsvg-convert rasterises.
Point lists are smooth curves by default; a point with a third value ('c',) is a hard corner.
"""
import math, random

INK = '#28305a'; CREAM = '#fcf3dd'; PAPER = '#f9ecd0'; PAPER2 = '#ecdab3'; BUTTER = '#f9cf58'; MARIGOLD = '#f3a73b'; CORAL = '#ef7259'
RED = '#d9432f'; REDD = '#a92c2a'; TEAL = '#3f9f98'; TEALD = '#2b7477'; SEA = '#79c9ba'; SKY = '#a4d0df'; LEAF = '#86bb5c'; MOSS = '#5a8d4c'; PLUM = '#804c7c'
LILAC = '#bb9fd4'; ROSE = '#f3afab'; BRASS = '#e2ae4c'; BRASSD = '#b07a30'; LEATHER = '#b27044'; LEATHERD = '#80492a'; WOOD = '#cf9459'; WOODD = '#9c6438'
RAIN = '#8ea4ba'; STEEL = '#c3cfd8'; NIGHT = '#3b4a86'; WHITE = '#fffaf0'


def mix(a, b, t):
    ca = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; cb = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return '#' + ''.join('%02x' % round(x + (y - x) * t) for x, y in zip(ca, cb))


def dark(c, t=.25): return mix(c, '#2a2f66', t)
def light(c, t=.3): return mix(c, '#fff8e0', t)


# ------------------------------------------------------------------ curves

def spline(pts, closed=False, step=3.0):
    """Catmull-Rom through pts, hard corners where marked, resampled to even steps."""
    n = len(pts); out = []
    segs = n if closed else n - 1
    for i in range(segs):
        p1, p2 = pts[i], pts[(i + 1) % n]
        p0 = pts[i - 1] if (i > 0 or closed) else p1
        p3 = pts[(i + 2) % n] if (i + 2 < n or closed) else p2
        c1 = len(p1) > 2; c2 = len(p2) > 2
        def tangent(a, b, c, corner, scale_to):
            if corner: return None
            return ((c[0] - a[0]) / 2, (c[1] - a[1]) / 2)
        d = math.hypot(p2[0] - p1[0], p2[1] - p1[1]) or 1e-6
        t1 = tangent(p0, p1, p2, c1, d); t2 = tangent(p1, p2, p3, c2, d)
        line = (p2[0] - p1[0], p2[1] - p1[1])
        def limit(t):
            if t is None: return line
            l = math.hypot(*t); k = min(1, 1.25 * d / l) if l > 0 else 1
            return (t[0] * k, t[1] * k)
        t1, t2 = limit(t1), limit(t2)
        if c1 and c2: t1 = t2 = line
        m = max(2, int(d / 2))
        for k in range(m):
            t = k / m; t_2 = t * t; t_3 = t_2 * t
            h00, h10, h01, h11 = 2 * t_3 - 3 * t_2 + 1, t_3 - 2 * t_2 + t, -2 * t_3 + 3 * t_2, t_3 - t_2
            out.append((h00 * p1[0] + h10 * t1[0] + h01 * p2[0] + h11 * t2[0], h00 * p1[1] + h10 * t1[1] + h01 * p2[1] + h11 * t2[1]))
    if not closed: out.append(tuple(pts[-1][:2]))
    return even(out, closed, step)


def length(pts, closed):
    n = len(pts); return sum(math.dist(pts[i], pts[(i + 1) % n]) for i in range(n if closed else n - 1))


def even(pts, closed=False, step=3.0):
    """Resamples a polyline to even steps but keeps its sharp corners."""
    n = len(pts); out = [pts[0]]; left = step
    for i in range(n if closed else n - 1):
        a, b = pts[i], pts[(i + 1) % n]; d = math.dist(a, b); at = 0
        while d - at >= left:
            at += left; left = step; t = at / d; out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        left -= d - at
        c = pts[(i + 2) % n] if (closed or i + 2 < n) else None
        if c and d > 0 and math.dist(b, c) > 0:
            dot = ((b[0] - a[0]) * (c[0] - b[0]) + (b[1] - a[1]) * (c[1] - b[1])) / d / math.dist(b, c)
            if dot < .8 and math.dist(out[-1], b) > .3: out.append(b); left = step
    if not closed and math.dist(out[-1], pts[-1]) > .5: out.append(pts[-1])
    return out


def wobble(pts, closed, amp, seed):
    """Slow sideways drift, like a hand that had some tea."""
    if amp <= 0: return pts
    r = random.Random(seed); total = length(pts, closed); n = len(pts); amp *= min(1, .25 + total / 420)      # small things are drawn with more care
    waves = []
    for wave, a in ((150, 1.0), (64, .5), (27, .16)):
        k = max(1, round(total / wave)) if closed else total / wave
        waves.append((k, a * amp * r.uniform(.7, 1.2), r.uniform(0, 6.28), r.uniform(0, 6.28)))
    out = []; s = 0
    for i, p in enumerate(pts):
        u = s / total * 2 * math.pi if total else 0
        out.append((p[0] + sum(a * math.sin(k * u + f) for k, a, f, g in waves), p[1] + sum(a * math.sin(k * u + g) for k, a, f, g in waves)))
        s += math.dist(p, pts[(i + 1) % n])
    return out


def d(pts, closed=True): return 'M' + 'L'.join('%.1f %.1f' % p for p in pts) + ('Z' if closed else '')


# ------------------------------------------------------------------ shapes as point lists

def ellipse(x, y, rx, ry=None, turn=0, a0=0, a1=360):
    ry = rx if ry is None else ry; n = max(12, int((rx + ry) * .9)); t = math.radians(turn); out = []
    full = abs(a1 - a0) >= 360
    for i in range(n if full else n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n); px, py = rx * math.cos(a), ry * math.sin(a)
        out.append((x + px * math.cos(t) - py * math.sin(t), y + px * math.sin(t) + py * math.cos(t)))
    return out


def rrect(x, y, w, h, r=12, slant=0):
    out = []
    for cx, cy, a in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
        m = max(2, int(r / 2))
        for i in range(m + 1):
            t = math.radians(a + 90 * i / m); out.append((cx + r * math.cos(t), cy + r * math.sin(t)))
    if slant: out = [(px + (y + h - py) * slant, py) for px, py in out]
    return out


def turn(pts, deg, cx=0, cy=0, scale=1, dx=0, dy=0, sx=1):
    t = math.radians(deg); c, s = math.cos(t) * scale, math.sin(t) * scale
    return [((p[0] - cx) * sx * c - (p[1] - cy) * s + cx + dx, (p[0] - cx) * sx * s + (p[1] - cy) * c + cy + dy, *p[2:]) for p in pts]


# ------------------------------------------------------------------ the sheet

class Sheet:
    def __init__(self, w, h, seed=1, ink=6, miss=(1.5, 1.2), amp=1.0):
        self.w, self.h, self.ink, self.miss, self.amp = w, h, ink, miss, amp
        self.r = random.Random(seed); self.out = []; self.defs = []; self.n = 0; self.frames = []; self.clips = []

    def svg(self, scale=1):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w * scale:g}" height="{self.h * scale:g}" viewBox="0 0 {self.w} {self.h}">'
                f'<defs>{"".join(self.defs)}</defs>{"".join(self.out)}</svg>')

    def raw(self, s): self.out.append(s)
    def seed(self): return self.r.randrange(1 << 30)

    def push(self, dx=0, dy=0, turn=0, scale=1, sx=1):
        self.raw(f'<g transform="translate({dx:g} {dy:g}) rotate({turn:g}) scale({scale * sx:g} {scale:g})">'); return self
    def pop(self): self.raw('</g>')

    def clip(self, pts):
        """Everything until unclip() stays inside pts."""
        self.n += 1; i = f'c{self.n}'
        self.defs.append(f'<clipPath id="{i}"><path d="{d(pts)}"/></clipPath>'); self.raw(f'<g clip-path="url(#{i})">')
    def unclip(self): self.raw('</g>')

    def curve(self, pts, closed=True): return spline(pts, closed) if len(pts) < 60 else even(pts, closed)

    def fill(self, pts, color, opacity=1, smooth=True):
        p = self.curve(pts) if smooth else pts
        self.raw(f'<path d="{d(p)}" fill="{color}"' + (f' opacity="{opacity:g}"' if opacity < 1 else '') + '/>')

    def stroke(self, pts, width=None, color=INK, closed=False, opacity=1, amp=None):
        """An ink line: two passes of a slightly unsteady pen, so the weight breathes."""
        width = width or self.ink; amp = self.amp if amp is None else amp; p = self.curve(pts, closed)
        for k, w in enumerate((width * .86, width * .62)):
            q = wobble(p, closed, amp * (.6 + .35 * k), self.seed())
            self.raw(f'<path d="{d(q, closed)}" fill="none" stroke="{color}" stroke-width="{w:.1f}" stroke-linecap="round" stroke-linejoin="round"' + (f' opacity="{opacity:g}"' if opacity < 1 else '') + '/>')

    def shape(self, pts, color, ink=None, shade=None, lit=None, brush=1, line=INK, under=CREAM, amp=None, dirn=None):
        """A painted thing. shade=(dx,dy[,color]): a darker flat tone on the side away from the light. brush: how many brush marks."""
        amp = self.amp if amp is None else amp; ink = self.ink if ink is None else ink
        base = wobble(self.curve(pts), True, amp, self.seed()); mx, my = self.miss
        if under: self.raw(f'<path d="{d(base)}" fill="{under}"/>')
        self.clip(base)
        paint = [(x + mx, y + my) for x, y in wobble(base, True, amp * .7, self.seed())]
        if shade:
            sc = shade[2] if len(shade) > 2 else dark(color, .22)
            self.raw(f'<path d="{d(paint)}" fill="{sc}"/>')
            self.clip(paint); self.raw(f'<path d="{d([(x - shade[0], y - shade[1]) for x, y in wobble(paint, True, amp * 1.6, self.seed())])}" fill="{color}"/>')
            if brush: self.marks(base, light(color, .28), brush, dirn)
            self.unclip()
        else:
            self.raw(f'<path d="{d(paint)}" fill="{color}"/>')
            if brush: self.marks(base, light(color, .28), brush, dirn)
        if lit: self.raw(f'<path d="{d(wobble([(x + lit[0], y + lit[1]) for x, y in base], True, amp, self.seed()))}" fill="none" stroke="{light(color, .55)}" stroke-width="{max(2, ink * .7):.1f}" opacity=".7"/>')
        self.unclip()
        if ink: self.stroke(base, ink, line, True, amp=amp * .5)
        return base

    def marks(self, pts, color, count=1, dirn=None, opacity=.5):
        """Dry brush: bundles of thin parallel hairs. Call inside a clip."""
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]; w, h = max(xs) - min(xs), max(ys) - min(ys)
        a = math.radians(self.r.uniform(-62, -38) if dirn is None else dirn); ca, sa = math.cos(a), math.sin(a)
        for _ in range(max(1, round(count * 2))):
            cx = min(xs) + w * self.r.uniform(.15, .6); cy = min(ys) + h * self.r.uniform(.12, .6); l = min(w, h) * self.r.uniform(.28, .6)
            hairs = []
            for k in range(self.r.randint(4, 7)):
                o = (k - 2.5) * self.r.uniform(2.0, 3.0); s, e = self.r.uniform(-.5, -.2) * l, self.r.uniform(.15, .5) * l
                hairs.append('M%.1f %.1fL%.1f %.1f' % (cx + ca * s - sa * o, cy + sa * s + ca * o, cx + ca * e - sa * o, cy + sa * e + ca * o))
            self.raw(f'<path d="{"".join(hairs)}" stroke="{color}" stroke-width="1.7" stroke-linecap="round" opacity="{opacity:g}" fill="none"/>')

    def dot(self, x, y, r, color, ry=None, opacity=1): self.raw(f'<ellipse cx="{x:g}" cy="{y:g}" rx="{r:g}" ry="{(ry or r):g}" fill="{color}"' + (f' opacity="{opacity:g}"' if opacity < 1 else '') + '/>')
    def glint(self, pts, width=4, color=WHITE, opacity=.9): self.stroke(pts, width, color, False, opacity, amp=.3)

    def stitches(self, pts, closed=False, color=CREAM, width=3.2, dash=11, gap=8, inkline=False):
        """Hand stitching along a line: every stitch a touch crooked."""
        p = even(pts, closed, 1.0); total = len(p); k = max(1, round(total / (dash + gap))); pitch = total / k; seg = []
        for i in range(k):
            a, b = int(i * pitch + gap / 2), int(i * pitch + gap / 2 + dash)
            if b >= total and not closed: break
            q, z = p[a % total], p[b % total]; j = self.r.uniform(-.9, .9), self.r.uniform(-.9, .9)
            seg.append('M%.1f %.1fL%.1f %.1f' % (q[0] + j[0], q[1] + j[1], z[0] - j[0], z[1] - j[1]))
        if inkline: self.raw(f'<path d="{"".join(seg)}" stroke="{INK}" stroke-width="{width + 2.4:.1f}" stroke-linecap="round" opacity=".35" transform="translate(0.8 1.4)"/>')
        self.raw(f'<path d="{"".join(seg)}" stroke="{color}" stroke-width="{width:.1f}" stroke-linecap="round"/>')
