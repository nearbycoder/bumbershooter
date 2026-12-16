"""Mizzle, all of it, for the last shot: a crooked town on a torn-off saucer of earth, forty metres across. blender -b -P art/mizzle.py
Street level is z = 0 at Nan's gate (front, -Y) and climbs towards the church at the back. Everything here is cheap except Nan's house."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from town import *

G, GL, WATER, CLOTH, WAVES, ANCHORS, EXTRA, CROWNS, TOP = Geo(), Geo(), Geo(), [], [], [], {}, [], []  # EXTRA: name -> (Geo, origin)
COBBLE = [hexc(h) for h in ("B7A9B4", "A99CAC", "C4B7BB", "9C90A5")]
BR = [hexc(h) for h in ("B8604A", "A9523F", "C97058")]


# ---- the lie of the land --------------------------------------------------------------------------------------------
def smooth(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def rim(a): return 19.4 + 1.1 * math.sin(3 * a + .4) + .55 * math.sin(7 * a + 1) + .25 * math.sin(13 * a)


POND = Vector((11.2, -10.6))


def land(x, y):
    """The shape of the ground: flat by Nan's, a hill at the back, a hollow for the pond."""
    r = math.hypot(x, y); h = 3.4 * smooth(-7, 13, y) + .12 * math.sin(x * .5) * smooth(-14, 0, y); h -= .9 * smooth(.86, 1.02, r / rim(math.atan2(y, x))) ** 2
    return h - .75 * (1 - smooth(2.2, 3.9, math.hypot((x - POND.x) * .85, (y - POND.y) * 1.05)))


def hgt(x, y):
    """Height of the lawn as it was actually laid, facets and all."""
    hit = TOP[0].ray_cast(Vector((x, y, 20)), Vector((0, 0, -1)))[0]; return hit.z if hit else land(x, y)


def ground():
    n, green, green2 = 52, hexc("97C25C"), hexc("6FA455"); rs = [0, .17, .34, .5, .63, .74, .84, .92, 1.0]; pts, fs, cs = [(0, 0, land(0, 0))], [], []
    for r in rs[1:]: pts += [(r * rim(a) * math.cos(a), r * rim(a) * math.sin(a), land(r * rim(a) * math.cos(a), r * rim(a) * math.sin(a))) for a in [2 * math.pi * k / n for k in range(n)]]
    def tint(p): return mix(green, green2, min(1, max(0, .5 + noise.noise(Vector((p[0] * .35, p[1] * .35, 3))) * 1.6))) if math.hypot((p[0] - POND.x) * .85, (p[1] - POND.y) * 1.05) > 2.9 else hexc("7E8A62")
    for k in range(n): fs.append((0, 1 + k, 1 + (k + 1) % n))
    for j in range(len(rs) - 2):
        for k in range(n): a, b = 1 + j * n + k, 1 + j * n + (k + 1) % n; fs.append((a, a + n, b + n, b))
    G.add(pts, fs, [[tint(pts[i]) for i in f] for f in fs]); TOP.append(BVHTree.FromPolygons(pts, fs))
    # underneath: strata in rings, lumpy, down to a blunt keel
    S = [hexc(h) for h in ("7A5540", "A87750", "8C5B47", "B98A63", "7C4A4A", "945F4E", "6A4050", "7C5060", "58384E", "4C3350")]; m = len(S)

    def under(a, t):  # t 0 rim .. 1 keel: a deep bowl with a steep torn face under the turf
        lump = noise.noise(Vector((math.cos(a) * 2.2, math.sin(a) * 2.2, t * 3.5))) * 1.9 + noise.noise(Vector((math.cos(a) * 5, math.sin(a) * 5, t * 7 + 4))) * .6; e = land(rim(a) * math.cos(a), rim(a) * math.sin(a)); q = min(1, t * 5) * (1 - t ** 6)
        r = rim(a) * ((1 - t * t) ** .72 * .96 + .04) + lump * q * 1.1; return Vector((r * math.cos(a) - 2.2 * t * t, r * math.sin(a) + 1.4 * t * t, e * (1 - t) - .05 - 9.6 * t ** .92 + lump * .5 * q))
    pts = [under(2 * math.pi * k / n, j / m) for j in range(m + 1) for k in range(n)]; fs, cs = [], []
    for j in range(m):
        for k in range(n): a, b = j * n + k, j * n + (k + 1) % n; fs.append((a, a + n, b + n, b)); cs.append(vary(S[j], .07))
    G.add(pts, fs, cs)

    def edge(t): a = 2 * math.pi * t; r = rim(a); return Vector((r * math.cos(a), r * math.sin(a), land(r * math.cos(a), r * math.sin(a)) + .02)), Vector((math.cos(a), math.sin(a), 0))
    turf(G, edge, 74, 1.25, .75)
    for k in range(13):  # boulders in the bank
        a = k * 2.39996 + .4; t = .1 + .5 * ((k * .618) % 1); p = under(a, t); k_ = rnd(.45, .75) if k % 4 else rnd(.85, 1.05); G.ball(p - Vector((math.cos(a), math.sin(a), 0)) * k_ * .3, (k_, k_, k_ * .75), vary(random.choice([hexc("A9A3BC"), hexc("C2B2B8"), hexc("8F8AA8")]), .06), sub=1 if k % 4 else 2, rot=(rnd(0, 60), rnd(0, 60), 0))
    a = math.radians(-98); p = under(a, .22) + Vector((math.cos(a), math.sin(a), 0)) * .4  # something very old that likes the view
    with G.at(p, (12, 0, -8)): G.tube([(r * math.cos(b), -.05 - .12 * (1 - r), r * math.sin(b)) for b, r in [(i * .5, 1.05 * .88 ** (i * .5)) for i in range(19)]], .2, hexc("F0DFC2"), seg=5, radii=[.27 * .88 ** (i * .5) for i in range(19)])
    for k in range(20):  # roots
        a = k * 2.39996 + (.16 if k == 10 else 0); t = .08 + .62 * ((k * .618) % 1); p = under(a, t); L = rnd(1.6, 4.2) * (1 - t * .5); o = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-o.y, o.x, 0)) * rnd(-.9, .9)
        G.take(tube([p - o * .4 + Vector((0, 0, .3)), p + o * .25 + Vector((0, 0, -L * .3)), p + s * .6 + Vector((0, 0, -L * .65)), p + s + Vector((0, 0, -L))], .2, vary(hexc("C79A78"), .1), seg=4, radii=[.26, .18, .11, .02]))
        if k % 3 == 0: q = p + o * .25 + Vector((0, 0, -L * .3)); G.take(tube([q, q + o * .6 + Vector((0, 0, -.5)), q + o * .7 + s * .4 + Vector((0, 0, -1.4))], .1, hexc("A87A5E"), seg=4, radii=[.12, .07, .01]))
    PIPE = [VERDIGRIS, COPPER, hexc("8D97AA"), BRASS]
    for k, (deg, t, L) in enumerate(((-118, .12, 3.4), (-78, .2, 2.4), (-50, .1, 4.2), (-20, .16, 2.6), (35, .12, 3.6), (80, .2, 3), (130, .12, 4), (-155, .14, 3.2), (-96, .34, 2.6))):  # plumbing
        a = math.radians(deg); p = under(a, t); o = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-o.y, o.x, 0)); c = PIPE[k % 4]; r = .2 if k % 3 else .3; e = p + o * .7 + s * (.5 if k % 2 else 0) + Vector((0, 0, -L))
        G.take(tube([p - o * 1.2, p + o * .55, p + o * .7 + Vector((0, 0, -.2)), p + o * .7 + Vector((0, 0, -L * .5)), e], r, c, seg=6))
        for q in (p + o * .4, p + o * .7 + Vector((0, 0, -L * .5))): G.lathe([(r * 1.4, -.1), (r * 1.4, .1)], q, (0, 90, deg) if q.z > p.z - .3 else (0, 0, 0), shadeof(c, 1.12), 6)
        G.lathe([(r * .9, 0), (r * 1.45, .03), (r * 1.3, .2), (0, .17)], e, (180, 0, 0), [shadeof(c, .9), shadeof(c, 1.1), SOOT], 8)
        if k % 2 == 0: WATER.lathe([(0, -1.1), (.09, -.85), (.06, -.4), (.1, -.1)], e, col=hexc("CDEBF2"), seg=5, cap=False); WATER.lathe([(0, 0), (.11, .14), (0, .42)], e + Vector((0, 0, -1.9)), col=hexc("DDF3F7"), seg=6)
    return under


def ribbon(path, width, lanes=3, step=1.0, cols=COBBLE, lift=.07, kerb=hexc("D9CDD0")):
    """A cobbled street laid over the ground."""
    P = [Vector((*p, 0)) for p in path]; Q = []
    for i in range(len(P) - 1):
        p0, p1, p2, p3 = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]; n = max(1, round((p2 - p1).length / step))
        for s in range(n): t = s / n; Q.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    Q.append(P[-1]); rows = []
    for i, q in enumerate(Q): d = (Q[min(len(Q) - 1, i + 1)] - Q[max(0, i - 1)]).normalized(); s = Vector((d.y, -d.x, 0)); rows.append([(lambda v: Vector((v.x, v.y, hgt(v.x, v.y) + lift)))(q + s * ((k / lanes - .5) * width)) for k in range(lanes + 1)])
    for a, b in zip(rows, rows[1:]):
        for k in range(lanes): G.poly([a[k], a[k + 1], b[k + 1], b[k]], vary(random.choice(cols), .05))
        if kerb:
            for k, o in ((0, -1), (lanes, 1)): u, v = a[k], b[k]; s = (a[lanes] - a[0]).normalized() * .16 * o; z = Vector((0, 0, .07)); q = [u + z, u + s + z * .9, v + s + z * .9, v + z]; G.poly(q if o > 0 else q[::-1], kerb)


# ---- cheap houses ---------------------------------------------------------------------------------------------------
def win(g, gl, w, h, trim=CREAM, lit=True, arch=False, sill=True, warm=0.0):
    """Twenty-odd triangles of window, sill at z = 0 on the plane y = 0."""
    sh = [(-w / 2, 0), (w / 2, 0), (w / 2, h)] + ([(w * .28, h + w * .3), (-w * .28, h + w * .3)] if arch else []) + [(-w / 2, h)]; t = .08; out = [(x * (1 + 2 * t / w), z + (t if z > 0 else -t)) for x, z in sh]; n = len(sh)
    g.add([(x, -.07, z) for x, z in out] + [(x, .02, z) for x, z in out], [tuple(range(n))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(int(sill), n)], trim); k = rnd(-.15, .25) + warm
    (gl if lit else g).poly([(x, -.078, z) for x, z in sh], [mix(mix(AMBER_LOW, hexc("FF8F45"), max(0, k)), AMBER_TOP, min(1, z / h)) for _, z in sh] if lit else [hexc("35426E") if z < h * .5 else hexc("7C93BE") for _, z in sh])
    g.poly([(-.022, -.085, 0), (.022, -.085, 0), (.022, -.085, h), (-.022, -.085, h)], trim); g.poly([(-w / 2, -.085, h * .5 - .025), (w / 2, -.085, h * .5 - .025), (w / 2, -.085, h * .5 + .025), (-w / 2, -.085, h * .5 + .025)], trim)
    if sill: g.box((0, -.1, -.1), (w + .3, .16, .07), trim, skip="+y")


def front_door(g, gl, col, trim=CREAM, h=1.6, w=.75):
    g.box((0, -.04, h / 2), (w + .24, .12, h + .16), trim, skip="+y-z"); g.box((0, -.09, h / 2), (w, .06, h), col, skip="+y-z"); gl.poly([(-.2, -.125, h * .66), (.2, -.125, h * .66), (.2, -.125, h * .88), (-.2, -.125, h * .88)], AMBER_TOP); g.box((0, -.3, -.02), (w + .4, .5, .2), hexc("CFC4D4"), skip="+y-z"); g.box((.26, -.135, h * .5), (.06, .04, .06), BRASS, skip="+y")


def awning(g, w, cols, drop=.42, out=.75):
    n = max(5, round(w / .32)); x = lambda k: (k / n - .5) * w
    for k in range(n): c = cols[k % 2]; a, b = x(k), x(k + 1); g.add([(a, 0, drop), (b, 0, drop), (b, -out, 0), (a, -out, 0), (b, -out, -.1), ((a + b) / 2, -out, -.2), (a, -out, -.1)], [(0, 3, 2, 1), (3, 6, 5, 4, 2)], [c, shadeof(c, .88)])
    g.poly([(x(0), 0, drop - .03), (x(n), 0, drop - .03), (x(n), -out, -.03), (x(0), -out, -.03)], hexc("8A5A55"))


def small_stack(g, p, w=.7, d=.5, h=1.0, pots=2, col=BR[0]):
    x, y, z = p; c = vary(col, .08); g.box((x, y, z + h / 2 - .5), (w, d, h + 1), c, skip="-z+z"); g.box((x, y, z + h + .05), (w + .16, d + .16, .14), shadeof(c, 1.15), skip="")
    for i in range(pots): pc = random.choice([TERRACOTTA, hexc("E8C98F"), TERRA_DEEP]); k = rnd(.9, 1.35); g.lathe([(.1, 0), (.08, .3 * k), (.12, .4 * k)], (x + (i - (pots - 1) / 2) * w / max(1, pots) * .9, y, z + h + .1), (rnd(-5, 5), rnd(-5, 5), 0), [pc, shadeof(pc, 1.08), SOOT], 5)
    return Vector((x, y, z + h + .55))


def tiny(g, loc, yaw=0, coat=MUSTARD, pose="down", sit=False, k=.85, hat=None, look=35, wave=None):
    """A neighbour in a hundred and sixty triangles. pose: down, eyes, up, point, horn."""
    sk, hr = random.choice(SKINS), random.choice(HAIRS); tip = None
    with g.at(loc, (0, 0, yaw), k):
        z = 0 if sit else .26
        for s in (-1, 1):
            if sit: g.box((s * .09, -.17, .06), (.12, .3, .12), NAVY, skip="+y-y"); g.box((s * .09, -.34, -.08), (.12, .18, .24), random.choice([CORAL, TEAL, MUSTARD]), skip="+y")
            else: g.box((s * .09, -.02, .14), (.13, .2, .28), random.choice([TEAL, NAVY, CORAL]), skip="+z-z")
        g.lathe([(.21, z), (.19, z + .24), (.07, z + .5)], col=[shadeof(coat, .9), shadeof(coat, 1.04)], seg=6, cap=False)
        for i, s in enumerate((-1, 1)):
            S = Vector((s * .13, 0, z + .42)); E = {"down": [(s * .25, -.03, z + .26), (s * .24, -.07, z + .08)], "eyes": [(s * .3, -.12, z + .55), (s * .08, -.24, z + .76)] if s > 0 else [(s * .3, .0, z + .28), (s * .18, -.1, z + .16)], "up": [(s * .28, -.04, z + .62), (s * .32, -.06, z + .9)], "point": [(s * .28, -.1, z + .6), (s * .32, -.26, z + .9)] if s > 0 else [(s * .25, -.03, z + .26), (s * .24, -.07, z + .08)], "horn": [(s * .2, -.2, z + .4), (s * .06, -.36, z + .6)]}[pose]; out = wave if wave and s > 0 else g
            if out is not g: out.m = g.m.copy(); tip = g.m @ S
            out.tube([S, *E], .06, coat, seg=3, radii=[.075, .062, .055]); out.bud(E[1], .075, sk)
        with g.at((0, 0, z + .47), (-look, 0, 0)):
            g.lathe([(.07, .0), (.16, .1), (.155, .25)], (0, -.01, 0), col=sk, seg=8, cap=False)
            for s in (-1, 1): g.poly([(s * .055 + x, -.163, .18 + y) for x, y in ((-.02, -.028), (.02, -.028), (.02, .028), (-.02, .028))], INK)
            if hat == "bob": g.lathe([(.18, .18), (.15, .31), (.055, .38), (0, .46)], col=[coat, coat, CREAM], seg=6)
            elif hat == "sou": g.lathe([(.27, .14), (.17, .23), (.12, .34), (0, .39)], (0, .03, 0), (12, 0, 0), coat, 7)
            elif hat == "top": g.lathe([(.22, .25), (.135, .26), (.15, .5), (0, .5)], col=[SOOT, SOOT, SOOT], seg=8)
            else: g.lathe([(.12, .02), (.18, .14), (.165, .27), (0, .36)], (0, .035, 0), (14, 0, 0), hr, 6)
    return tip


TILESETS = dict(red=TILES_RED, blue=TILES_BLUE, plum=TILES_PLUM, teal=TILES_TEAL, gold=TILES_GOLD)


def cottage(x, y, yaw, w=3.7, d=3.8, h=3.0, rise=2.1, tile="red", wall=CREAM, trim=CREAM, door=TEAL, gable=False, dorm=0, shop=None, stacks=((.36, .1, 2),), lit=.8, folk=(), back=True, seed=0, lean=None, hang=None, plain=False):
    """One house. folk: (ridge position -0.5..0.5, pose, coat, hat) people sitting on the ridge. stacks: (x as share of the ridge, y, pots)."""
    g, gl = Geo(), Geo(); cols = TILESETS[tile]; z0 = min(hgt(x + a, y + b) for a in (-1.5, 1.5) for b in (-1.5, 1.5)); L = d if gable else w; r = Gable(L, w if gable else d, rise, over=.28, end=.18, sag=.16, dip=.08, kick=.1); bend = wonky(lean if lean is not None else rnd(-.05, .05), rnd(.03, .09), .04, rnd(-3, 3), seed, 5)
    with g.at((0, 0, h), (0, 0, 90 if gable else 0)):
        gable_walls(g, r, -1.2 - h, wall, rows=2, foot=shadeof(wall, .72), fine=-1); n = max(5, round(L / .66)); tiles(g, r.front, n, 5, cols, lift=.07, point=0 if gable or plain else .3, moss=.05, wob=.14, deck=None); tiles(g, r.back, n - 1, 4, cols, lift=.07, point=0, moss=.05, wob=.14, deck=None)
        for fn in (r.front, r.back): r.soffit(g, fn, 2)
        for sx in (-1, 1):
            e = r.w / 2 + r.end + .02; P = [Vector((sx * e, yy, r.z(sx * e, yy))) for yy in [(-1 + i / 2) * (r.d / 2 + r.over) for i in range(5)]]
            for a, b in zip(P, P[1:]): q = [a + Vector((0, 0, .06)), b + Vector((0, 0, .06)), b - Vector((0, 0, .2)), a - Vector((0, 0, .2))]; g.poly(q if sx < 0 else q[::-1], trim)
        for i in range(4): a, b = r.front(i / 4, 0), r.front((i + 1) / 4, 0); c = vary(shadeof(cols[0], .85)); g.add([a + Vector((0, -.12, -.05)), a + Vector((0, 0, .1)), a + Vector((0, .12, -.05)), b + Vector((0, -.12, -.05)), b + Vector((0, 0, .1)), b + Vector((0, .12, -.05))], [(0, 3, 4, 1), (1, 4, 5, 2)], [c, shadeof(c, .9)])
    top = lambda px, py: h + (r.z(py, -px) if gable else r.z(px, py)); F, B = -d / 2 - .01, d / 2 + .01; n = 2 if w < 4.4 else 3; xs = [(k - (n - 1) / 2) * w / n for k in range(n)]; on = lambda: random.random() < lit
    for px in xs:
        with g.at((px, F, h * .58)), gl.at((px, F, h * .58)): win(g, gl, .62, .78, trim, on())
    if shop:
        with g.at((.28, F, .35)), gl.at((.28, F, .35)): win(g, gl, w * .52, .88, trim, True, warm=-.2)
        with g.at((-w * .33, F, 0)), gl.at((-w * .33, F, 0)): front_door(g, gl, door, trim, 1.45, .62)
        with g.at((0, F - .02, 1.42)): awning(g, w * .92, shop)
    else:
        for k, px in enumerate(xs):
            if k == (seed % n):
                with both(g, gl, (px, F, 0)): front_door(g, gl, door, trim)
            else:
                with g.at((px, F, .5)), gl.at((px, F, .5)): win(g, gl, .68, .85, trim, on())
    if gable:
        with g.at((0, F, h + rise * .25)), gl.at((0, F, h + rise * .25)): win(g, gl, .5, .55, trim, True, arch=True)
    if back:
        for px in xs[::2] if n > 2 else xs[:1] if gable else xs:
            with both(g, gl, (px, B, h * .56), (0, 0, 180)): win(g, gl, .6, .78, trim, on(), sill=False)
    for k in range(dorm):
        px = (k - (dorm - 1) / 2) * w / dorm * .95; py = -d * .33; z = top(px, py) + .02; wd, hd, dep = .95, .62, d * .33
        with g.at((px, py, z)), gl.at((px, py, z)):
            g.poly([(-wd / 2, 0, -.3), (wd / 2, 0, -.3), (wd / 2, 0, hd + .12), (0, 0, hd + .55), (-wd / 2, 0, hd + .12)], wall)
            for s in (-1, 1): p = [(s * wd / 2, 0, -.3), (s * wd / 2, dep, -.3), (s * wd / 2, dep, hd + .12), (s * wd / 2, 0, hd + .12)]; g.poly(p if s > 0 else p[::-1], shadeof(wall, .88))
            for s in (-1, 1): tiles(g, lambda u, v, s=s: Vector((s * v * (wd / 2 + .16), (-.18 + (dep + .18) * (u if s > 0 else 1 - u)), hd + .62 - .52 * v)), 2, 3, cols, lift=.04, point=0, deck=None)
            for s in (-1, 1): p = [(0, -.19, hd + .58), (0, .02, hd + .58), (s * (wd / 2 + .16), .02, hd + .05), (s * (wd / 2 + .16), -.19, hd + .05)]; g.poly(p if s > 0 else p[::-1], shadeof(wall, .6))
            g.add([(-wd / 2 - .16, -.2, hd + .02), (0, -.2, hd + .56), (wd / 2 + .16, -.2, hd + .02), (wd / 2 + .16, -.2, hd + .16), (0, -.2, hd + .7), (-wd / 2 - .16, -.2, hd + .16)], [(0, 1, 4, 5), (1, 2, 3, 4)], trim)
            with g.at((0, -.005, .02)), gl.at((0, -.005, .02)): win(g, gl, .5, hd * .85, trim, True)
    marks = [Vector((t * r.w, 0, h + r.z(t * r.w, 0) + .1)) if not gable else Vector((0, t * r.w, h + r.z(t * r.w, 0) + .1)) for t in (-.46, .46)]
    for sx, sy, pots in stacks: p = (sx * w, sy, top(sx * w, sy)) if not gable else (sy, sx * d, top(sy, sx * d)); marks.append(small_stack(g, p, pots=pots, h=rnd(.8, 1.2) + (.5 if abs(sy) > .5 else 0), w=.38 + .3 * pots))
    if hang:
        with g.at((-w * .5 + .1, F, h * .52)): g.box((0, -.4, .3), (.05, .8, .05), IRON); g.box((0, -.48, 0), (.07, .55, .42), hang[0]); g.ball((0, -.48, 0), (.07, .16, .14), hang[1], sub=1)
    G.put(g, (x, y, z0), yaw, bend); GL.put(gl, (x, y, z0), yaw, bend); m = Matrix.Translation((x, y, z0)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z'); ANCHORS.extend(m @ bend(p) for p in marks)
    for t, pose, coat, hat in folk:
        p = m @ bend(Vector((0, t * r.w, h + r.z(t * r.w, 0) + .07)) if gable else Vector((t * r.w, 0, h + r.z(t * r.w, 0) + .07))); neighbour(p, yaw + rnd(-25, 25), coat, pose, True, hat)


def neighbour(p, yaw, coat, pose="down", sit=False, hat=None, k=.95):
    """A person in the town; the waving ones get their right arm as an object of its own."""
    if pose != "wave":
        tiny(G, p, yaw, coat, pose, sit, k, hat)
        if pose == "horn":
            with G.at(p, (0, 0, yaw), k): trombone(G, (0, -.2, .62 + .26 * (not sit)), (-32, 0, 0), 1.15)
        return
    arm = Geo(); WAVES.append((arm, tiny(G, p, yaw, coat, "up", sit, k, hat, wave=arm)))


# ---- the big three --------------------------------------------------------------------------------------------------
def place(x, y, z, yaw): return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z')


@contextmanager
def both(g, gl, loc, rot=(0, 0, 0)):
    """The same frame for body and glow."""
    with g.at(loc, rot), gl.at(loc, rot): yield


def church(x, y, yaw):
    g, gl, v = Geo(), Geo(), Geo(); ST, TR = hexc("EBD3B8"), hexc("FFF6E2"); z0 = hgt(x, y) - .1; W, D, H = 4.2, 7.2, 3.2
    with g.at((0, 1.2, H), (0, 0, 90)): r = Gable(D, W, 3.0, over=.3, end=.15, sag=.15, dip=.1, kick=.1); gable_walls(g, r, -1.4 - H, ST, rows=2, foot=shadeof(ST, .72), fine=-1); r.build(g, TILES_PLUM, rows=6, across=9, point=0, moss=.06, barge=TR, gutter=None, caps=5)
    for s in (-1, 1):
        for k in range(3):
            yy = -.9 + k * 2.1; g.box((s * (W / 2 + .16), yy + 1.05, .8), (.45, .34, 3.0), shadeof(ST, .95), taper=(.5, 1))
            with both(g, gl, (s * W / 2, yy, .9), (0, 0, 90 * s)): win(g, gl, .6, 1.25, TR, True, arch=True, warm=.15)
    with both(g, gl, (0, 1.21 + D / 2, 1.2), (0, 0, 180)): win(g, gl, 1.1, 1.8, TR, True, arch=True, warm=.2)
    T, tw, th = -3.0, 2.7, 6.4  # the tower, in front, with the spire that has had a word with the wind
    with both(g, gl, (0, T, 0)):
        g.box((0, 0, (th - 1.4) / 2), (tw, tw, th + 1.4), ST, taper=.92, skip="-z"); g.box((0, 0, 2.95), (tw + .2, tw + .2, .16), TR, b=.03); g.box((0, 0, th), (tw + .16, tw + .16, .26), TR, b=.05)
        for rot in (0, 90, 180, 270):
            with both(g, gl, (0, -tw / 2 * .95, 4.4) if not rot else (tw / 2 * .95, 0, 4.4) if rot == 90 else (0, tw / 2 * .95, 4.4) if rot == 180 else (-tw / 2 * .95, 0, 4.4), (0, 0, rot)): win(g, gl, .72, 1.05, TR, rot != 180, arch=True)
        for sx in (-1, 1):
            for sy in (-1, 1): g.box((sx * tw / 2, sy * tw / 2, 1.2), (.5, .5, 4.6), shadeof(ST, .96), taper=.7, skip="-z"); g.lathe([(.16, 0), (.2, .1), (.1, .3), (0, .95)], (sx * tw / 2 * .92, sy * tw / 2 * .92, th + .1), col=TR, seg=6)
        with both(g, gl, (0, -tw / 2 * .98, 3.4)):
            c = circle(.42, 10); frame(g, c, .13, .1, TR, b=.03); GLASS = [RED, MUSTARD, hexc("4E9BC9"), hexc("7FB069"), hexc("E77FB0")]
            for i in range(10): a, b = c[i], c[(i + 1) % 10]; gl.poly([(0, -.04, 0), (a[0], -.04, a[1]), (b[0], -.04, b[1])], [AMBER_TOP, GLASS[i % 5], GLASS[i % 5]])
        with g.at((0, -tw / 2, 0)): sh = outline(1.0, 1.9, 1, 6); frame(g, sh, .2, .16, TR, back=.1, b=.04); g.poly([(a, -.02, b) for a, b in sh], hexc("7A4632")); g.box((0, -.05, .9), (.04, .03, 1.7), INK, skip="+y-z"); g.box((0, -.3, -.1), (1.8, .6, .25), TR)

        def spire(u, v): a = 2 * math.pi * u + math.pi / 8; t = 1 - v; rr = 1.62 * v ** 1.12 + .02; return Vector((rr * math.cos(a) + 1.15 * t ** 2.4, rr * math.sin(a) - .25 * t ** 2, th + .12 + 6.9 * t - .55 * t ** 3))
        tiles(g, spire, lambda j: 5 + j, 9, TILES_BLUE, lift=.07, point=.6, closed=True, moss=.04, wob=.14, deck=None); g.lathe([(1.1, .1), (1.64, .12)], (0, 0, th), col=WOOD_DARK, seg=10, cap=False); tip = spire(0, 0); g.lathe([(.07, -.2), (.09, 0), (.18, .12), (.08, .26), (.03, .36), (.03, 1.1)], tip, (0, 12, 0), BRASS, 7)
    v.tube([(-.6, 0, 0), (.55, 0, 0)], .035, BRASS, seg=5); v.add([(-.55, 0, -.16), (-.55, 0, .16), (-.9, 0, 0)], [(0, 1, 2), (2, 1, 0)], BRASS)
    v.take(garment([(-.28, .04), (-.1, .12), (-.2, .42), (-.34, .5), (-.22, .62), (-.04, .5), (.12, .3), (.3, .62), (.5, .52), (.42, .2), (.16, .04)], COPPER, .05, steps=1))
    bend, m = wonky(.015, .05, .02, 1, 2, 10), place(x, y, z0, yaw); top = m @ bend(Vector((.2, T, .95)) + tip); G.put(g, (x, y, z0), yaw, bend); GL.put(gl, (x, y, z0), yaw, bend); vane = Geo(); vane.put(v, top, yaw); EXTRA["vane"] = (vane, top)
    ANCHORS.extend(m @ bend(Vector(p)) for p in ((0, T, th + 7.2), (0, 1.3, H + 3), (0, 4.6, H + 3), (0, -.9, H + 3), (-1.2, T - 1.2, th + .9), (1.2, T - 1.2, th + .9)))


def hall(x, y, yaw):
    """The town hall again, in a third of the triangles."""
    g, gl, gc, hh, hm = Geo(), Geo(), Geo(), Geo(), Geo(); ST, TR = hexc("E0906F"), hexc("FFF0D2"); z0 = hgt(x, y) - .1; W, D, H = 8.2, 4.4, 3.3; F = -D / 2; r = Gable(W, D, 2.3, over=.4, end=.3, sag=.14, dip=.1)
    with g.at((0, 0, H)): gable_walls(g, r, -1.4 - H, ST, rows=2, foot=shadeof(ST, .72), fine=-1); r.build(g, TILES_BLUE, rows=6, across=12, point=0, moss=.05, barge=TR, gutter=None, caps=6)
    g.box((0, F - .08, H - .12), (W + .3, .3, .2), TR, skip="+y"); g.box((0, F - .05, .18), (W + .16, .2, .36), shadeof(TR, .92), skip="+y")
    for k, px in enumerate((-3.5, -2.4, 2.4, 3.5)):
        with both(g, gl, (px, F, .7)): win(g, gl, .6, 1.5, TR, k != 3, arch=True)
        with both(g, gl, (px, -F, .7), (0, 0, 180)): win(g, gl, .6, 1.5, TR, k != 1, arch=True)
        g.box((px + .55 * (1 if px < 0 else -1), F - .06, 1.7), (.2, .16, 2.9), TR, skip="+y-z")
    tw, ty, th = 2.6, F - .5, 7.6; f = -tw / 2
    with both(g, gl, (0, ty, 0)), gc.at((0, ty, 0)):
        g.box((0, 0, (th - 1.4) / 2), (tw, tw, th + 1.4), ST, skip="-z")
        for z, o, h in ((.15, .2, .3), (3.35, .24, .2), (th - .1, .3, .2), (th + .08, .55, .2)): g.box((0, 0, z), (tw + o, tw + o, h), TR, b=.04)
        for rot in (0, 90, 180, 270):
            with both(g, gl, (0, 0, 0), (0, 0, rot)), gc.at((0, 0, 0), (0, 0, rot)):
                for s in (-1, 1) if rot != 180 else ():
                    for k in range(5): g.box((s * (tw / 2 - .12), f, .95 + k * 1.36), (.42 if k % 2 else .28, .12, 1.22), vary(TR, .05), skip="+y")
                if rot in (90, 270):
                    with both(g, gl, (0, f, 1.0)): win(g, gl, .8, 1.5, TR, True, arch=True)
                if not rot:
                    with both(g, gl, (0, f, 0)):
                        g.box((0, -.1, 1.15), (1.5, .24, 2.3), TR, b=.04, skip="+y"); g.poly([(-.5, -.225, .1), (.5, -.225, .1), (.5, -.225, 2.0), (-.5, -.225, 2.0)], TEAL); gl.poly([(-.4, -.235, 1.3), (.4, -.235, 1.3), (.4, -.235, 1.85), (-.4, -.235, 1.85)], AMBER_TOP); g.poly([(-.02, -.24, .1), (.02, -.24, .1), (.02, -.24, 2.0), (-.02, -.24, 2.0)], INK)
                        for k in range(3): g.box((0, -.5 - k * .25, -.1 - k * .12), (2.0 + k * .3, .5 + k * .1, .2), hexc("CFC4D4"))
                for px in (-.5, .5):
                    with both(g, gl, (px, f, 3.75)): win(g, gl, .42, .8, TR, True, arch=True, sill=False)
                c = circle(.84, 16)
                with g.at((0, f, 6.05)): frame(g, c, .18, .16, TR, b=.04)
                gc.poly([(a, f - .05, b + 6.05) for a, b in c], [mix(hexc("FFE9B0"), hexc("FFF6DC"), b * .6 + .5) for a, b in c])
                for k in range(12): a = math.radians(k * 30); g.poly([(.68 * math.sin(a) + dx, f - .06, 6.05 + .68 * math.cos(a) + dz) for dx, dz in ((-.04, -.07), (.04, -.07), (.04, .07), (-.04, .07))], INK)
                if rot: g.board((0, f - .07, 6.05), (.34, f - .07, 6.2), .02, .08, INK); g.board((0, f - .08, 6.05), (-.54, f - .08, 6.28), .02, .05, INK)
                g.box((.9, -.9, th + .75), (.34, .34, 1.2), TR, skip="-z+z")
        g.box((0, 0, th + 1.42), (2.5, 2.5, .2), TR, b=.05); g.lathe([(.4, th + .4), (.36, th + .5), (.22, th + 1.0), (.08, th + 1.2)], col=BRASS, seg=9, cap=False); dome = profile([(0, 1.2), (.25, 1.28), (.7, 1.15), (1.2, .8), (1.6, .45), (2.0, .2)])
        tiles(g, lambda u, v: Vector((dome(2 - 2 * v) * math.cos(2 * math.pi * u), dome(2 - 2 * v) * math.sin(2 * math.pi * u), th + 3.38 - 2 * v)), lambda j: (7, 8, 10, 12, 14, 14)[j], 6, [hexc(h) for h in ("63B39C", "56A391", "74C0A6", "4E9788")], lift=.04, point=.8, closed=True, wob=.1, deck=None)
        g.lathe([(.22, 0), (.28, .1), (.14, .3), (.05, .5), (.13, .62), (.03, .74), (.025, 1.5)], (0, 0, th + 3.28), col=BRASS, seg=8)
    m, bend, C = place(x, y, z0, yaw), wonky(-.012, .05, .02, 1, 5, 10), Vector((0, ty + f - .1, 6.05)); M = C + Vector((0, -.04, 0))
    with hh.at(C): hh.board((0, 0, -.08), (0, 0, .42), .03, .11, INK, up=(0, -1, 0))
    with hm.at(M): hm.board((0, 0, -.14), (0, 0, .66), .03, .065, INK, up=(0, -1, 0))
    for n, o, at in (("clockhand_h", hh, C), ("clockhand_m", hm, M), ("glow_clock", gc, None)): w = Geo(); w.put(o, (x, y, z0), yaw, bend); EXTRA[n] = (w, at and m @ bend(at))
    G.put(g, (x, y, z0), yaw, bend); GL.put(gl, (x, y, z0), yaw, bend); ANCHORS.extend(m @ bend(Vector(p)) for p in ((0, ty, th + 4.8), (-3.8, 0, H + 2.3), (3.8, 0, H + 2.3), (-2.2, 0, H + 2.2), (2.2, 0, H + 2.2), (-1.3, ty - 1.3, th + .2), (1.3, ty - 1.3, th + .2)))
    for px, dy, c, pose, hat in ((-3.0, 10, CORAL, "eyes", "bob"), (-2.5, -14, MUSTARD, "point", "sou")): neighbour(m @ bend(Vector((px, 0, H + r.z(px, 0) + .07))), yaw + dy, c, pose, True, hat)


NAN = Vector((-1.3, -12.2, .34)); DOOR_X = .55


def nan():
    """Nan's house, the only one drawn in full. The door opens inwards on a papered hall with the light on and the kettle in sight."""
    g, gl, d = Geo(), Geo(), Geo(); W, D, H = 5.6, 4.6, 3.95; F, dx, dw, dh = -D / 2, DOOR_X, .96, 2.02; WL, TR, RD, RD2 = hexc("FFE8BD"), hexc("FFFAEC"), hexc("DB2F2F"), hexc("F04A40"); r = Gable(W, D, 2.9, over=.42, end=.3, sag=.26, dip=.14, kick=.16)
    tint = lambda z: mix(shadeof(WL, .74), WL, smooth(-.5, 1.6, z))

    def panel(a, b, za, zb, nx, nz, top=None):  # a piece of wall from a to b, seen from outside
        a, b = Vector((*a, 0)), Vector((*b, 0)); pts = []
        for j in range(nz + 1):
            for i in range(nx + 1): p = a.lerp(b, i / nx); z = za + (zb - za) * j / nz; pts.append((p.x, p.y, top(p) if top and j == nz else z))
        f = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)]; g.add(pts, f, [[tint(pts[q][2]) for q in x] for x in f])
    L, R, dl, dr = -W / 2, W / 2, dx - dw / 2, dx + dw / 2; gab = lambda p: H + r.z(p.x, p.y) - .06
    for a, b, za, zb, nx, nz in ((L, dl, -1.2, H + .02, 3, 6), (dr, R, -1.2, H + .02, 2, 6), (dl, dr, -1.2, 0, 1, 1)): panel((a, F), (b, F), za, zb, nx, nz)
    panel((dl - .08, F + .006), (dr + .08, F + .006), dh, H + .02, 1, 4)  # tucked behind its neighbours, so the bend opens no crack
    panel((R, F), (R, -F), -1.2, H, 6, 5, gab); panel((R, -F), (L, -F), -1.2, H, 4, 5); panel((L, -F), (L, F), -1.2, H, 6, 5, gab)
    with g.at((0, 0, H)): r.build(g, TILES_BLUE, rows=7, across=11, point=.35, moss=.05, barge=TR, caps=10, gutter=hexc("4A6E7C"))
    # the hall: striped paper, boards and a runner, coat hooks with one empty, the kitchen at the far end. All of it glows softly: the light is on
    body, g = g, Geo(); hw, hd, ht, y0 = 1.5, 2.2, 2.35, F + .02; xl, xr, y1 = dx - hw / 2, dx + hw / 2, y0 + hd; PA, PB = hexc("F2C9B8"), hexc("F8DDCB")
    for s, xx in ((-1, xl), (1, xr)):
        for k in range(6): a, b = y0 + hd * k / 6, y0 + hd * (k + 1) / 6; q = [(xx, b, 0), (xx, a, 0), (xx, a, ht), (xx, b, ht)]; g.poly(q if s > 0 else [q[1], q[0], q[3], q[2]], [PA, PB][k % 2])
        g.box((xx - s * .02, y0 + hd / 2, .1), (.04, hd, .2), TR); g.box((xx - s * .02, y0 + hd / 2, .95), (.05, hd, .05), TR)
    for k in range(5): a, b = xl + hw * k / 5, xl + hw * (k + 1) / 5; g.poly([(a, y0, 0), (b, y0, 0), (b, y1, 0), (a, y1, 0)], vary(WOOD, .08))
    for a, b, z, c in ((-.34, .34, .012, hexc("4E8C92")), (-.31, -.25, .016, MUSTARD), (.25, .31, .016, MUSTARD)): g.poly([(dx + a, y0 + .1, z), (dx + b, y0 + .1, z), (dx + b, y1, z), (dx + a, y1, z)], c)
    g.poly([(xl, y0, ht), (xl, y1, ht), (xr, y1, ht), (xr, y0, ht)], hexc("FFF0D8")); g.poly([(xl, y1, 0), (xr, y1, 0), (xr, y1, ht), (xl, y1, ht)], hexc("E9B8A6"))
    for a, b, za, zb in ((xl, dl, 0, ht), (dr, xr, 0, ht), (dl, dr, dh, ht)): g.poly([(b, y0, za), (a, y0, za), (a, y0, zb), (b, y0, zb)], PB)
    with both(g, gl, (dx, y1 - .01, 0)):
        sh = outline(.8, 1.95); frame(g, sh, .1, .06, TR); gl.poly([(a, -.02, z) for a, z in sh], [AMBER_LOW, AMBER_LOW, hexc("FFF3C8"), hexc("FFF3C8")]); g.box((.1, -.04, .36), (.34, .02, .72), hexc("9C5A46")); g.lathe([(.1, 0), (.11, .05), (.08, .14), (.03, .18)], (.1, -.08, .72), col=hexc("6A7FA8"), seg=8); g.tube([(.2, -.08, .8), (.27, -.08, .87)], .02, hexc("6A7FA8"), seg=4)
    g.box((xr - .04, y0 + .95, 1.62), (.05, 1.0, .09), WOOD_DARK)
    for k, col in enumerate((MUSTARD, None, hexc("7C6AB8"))):
        yy = y0 + .62 + k * .33; g.tube([(xr - .06, yy, 1.62), (xr - .14, yy, 1.6), (xr - .15, yy, 1.67)], .014, BRASS, seg=4)
        if col: g.lathe([(.15, 0), (.12, .5), (.05, .72), (.02, .78)], (xr - .12, yy, .88), col=col, seg=7)
    g.lathe([(.11, 0), (.1, .5), (.13, .55), (.1, .5)], (xl + .2, y0 + 1.5, 0), col=[VERDIGRIS, BRASS, SOOT], seg=9); gl.lathe([(.16, 0), (.07, .16)], (dx, y0 + .8, 1.98), col=[AMBER_TOP], seg=9); g.tube([(dx, y0 + .8, 2.12), (dx, y0 + .8, ht)], .012, BRASS, seg=4)
    g.c = [[mix(shadeof(c, .5 + .36 * (g.v[k].y - y0) / hd), hexc("FFB45E"), .16) for k, c in zip(f, cs)] for f, cs in zip(g.f, g.c)]; gl.put(g); g = body
    with both(g, gl, (dx, F, 0)):  # doorcase, porch, three steps, pots
        for s in (-1, 1): g.box((s * (dw / 2 + .1), -.05, dh / 2), (.2, .18, dh), TR, b=.03); g.box((s * (dw / 2 + .12), -.07, .14), (.27, .24, .28), shadeof(TR, .95), b=.03); g.tube([(s * .82, -.02, 2.45), (s * .82, -.3, 2.55), (s * .82, -.62, 2.74)], .045, TR, seg=5)
        g.box((0, -.06, dh + .1), (dw + .44, .2, .2), TR, b=.03); arc = [(.48 * math.cos(math.pi * i / 8), dh + .2 + .38 * math.sin(math.pi * i / 8)) for i in range(9)]; frame(g, arc, .09, .12, TR, back=0, b=.025); gl.poly([(a, -.03, b) for a, b in arc], [mix(AMBER_LOW, AMBER_TOP, (b - dh - .2) * 2.5) for a, b in arc])
        for a in (45, 90, 135): g.board((0, -.05, dh + .2), (.44 * math.cos(math.radians(a)), -.05, dh + .2 + .36 * math.sin(math.radians(a))), .03, .03, TR, up=(0, -1, 0))
        porch = lambda u, v: Vector(((u - .5) * 1.95, .1 - .85 * v, 3.02 - .34 * v + .16 * math.sin(math.pi * u))); tiles(g, porch, 8, 3, TILES_BLUE, lift=.05, point=.35, deck=(2, 1)); skin(g, porch, 4, 1, TR, off=-.04, flip=True); g.tube([porch(u / 6, 1) + Vector((0, -.02, -.03)) for u in range(7)], .05, TR, seg=5)
        for k, (a, b) in enumerate(((1.75, .62), (2.05, 1.04), (2.35, 1.46))): g.box((0, -b / 2 - .02, -.06 - k * .17), (a, b, .17), vary(hexc("D9CEDD"), .03), b=.035)
        g.box((0, -.3, .035), (.78, .38, .03), hexc("C9975A"), b=.01); g.box((0, -.3, .052), (.6, .22, .006), hexc("8C5B3C")); g.box((-.62, -.42, .07), (.12, .28, .08), hexc("7C6AB8"), (0, 0, 10), b=.03)
        g.box((.86, -.06, 1.72), (.15, .06, .2), INK, b=.02)
        for o, z, s in ((-.02, .02, (.012, .01, .1)), (-.04, -.01, (.05, .01, .012)), (.04, 0, (.012, .01, .12))): g.box((.86 + o, -.095, 1.72 + z), s, BRASS)  # forty-one
        g.tube([(-.86, -.02, 2.05), (-.86, -.2, 2.1), (-.86, -.24, 2.0)], .018, IRON, seg=5); g.lathe([(.1, 1.93), (.1, 1.96), (.04, 2.0)], (-.86, -.24, 0), col=IRON, seg=6); gl.lathe([(.05, 1.77), (.08, 1.93)], (-.86, -.24, 0), col=[AMBER_TOP], seg=6); g.lathe([(.055, 1.75), (.055, 1.77)], (-.86, -.24, 0), col=IRON, seg=6)
        for s, c1, c2 in ((-1, TERRACOTTA, MUSTARD), (1, hexc("5C93A9"), TERRACOTTA)):
            g.lathe([(.15, 0), (.2, .28), (.225, .3), (.19, .3)], (s * 1.12, -.42, -.2), col=c1, seg=10); g.lathe([(.11, 0), (.15, .2), (.16, .22), (.13, .22)], (s * 1.36, -.92, -.38), col=c2, seg=9); g.ball((s * 1.36, -.92, -.08), (.16, .16, .14), vary(LEAF, .1), sub=1)
            for i in range(5): g.ball((s * 1.12 + rnd(-.12, .12), -.42 + rnd(-.1, .1), .14 + .05 * (i % 2)), .1, vary(LEAF, .14), sub=1); g.bud((s * 1.12 + .15 * math.cos(i * 1.3), -.42 + .14 * math.sin(i * 1.3), .22 + .04 * (i % 3)), .065, (hexc("F2A0B8"), CREAM, MUSTARD)[i % 3])
            for i in range(4): g.bud((s * 1.36 + .13 * math.cos(i * 1.6), -.92 + .13 * math.sin(i * 1.6), -.02 + .04 * (i % 2)), .055, (hexc("F2A0B8"), CREAM)[i % 2])
        for i in range(2): g.lathe([(.05, 0), (.055, .13), (.03, .19), (.034, .24)], (.6 + i * .13, -.5 - i * .05, .02), col=CREAM, seg=7)
    hinge = Vector((dl + .01, F + .03, .015)); w, h = dw - .02, dh - .03
    with d.at(hinge):
        d.box((w / 2, 0, h / 2), (w, .07, h), RD, b=.012); d.box((w / 2, 0, .12), (w - .06, .085, .16), BRASS, b=.01)
        for x0 in (.12, .52):
            for z0, b in ((.17, .56), (.91, .5), (1.57, .27)): q = [(x0, z0), (x0 + .3, z0), (x0 + .3, z0 + b), (x0, z0 + b)]; frame(d, q, .03, .06, RD2, back=0, b=.012)
            d.poly([(a, -.042, z) for a, z in q], [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP])
        d.box((.47, -.045, .82), (.28, .03, .08), BRASS, b=.01); d.box((.47, -.062, .82), (.2, .01, .022), SOOT); d.ball((.47, -.055, 1.42), (.05, .03, .06), BRASS, sub=1); d.tube([(.47 + .065 * math.cos(a), -.075, 1.35 + .065 * math.sin(a)) for a in [math.pi * (.75 + .25 * i) for i in range(7)]], .014, BRASS, seg=4)
        for s in (-1, 1): d.lathe([(.02, 0), (.02, .05), (.048, .07), (.042, .1), (0, .115)], (.86, .03 * s, .95), (-90 * s, 0, 0), BRASS, 8)
    for px, pz, a, b, cur, bx in ((-1.65, .62, 1.15, 1.35, CORAL, TEAL), (1.95, .62, .8, 1.35, hexc("F4E3C1"), None), (-1.75, 2.55, .85, 1.1, TEAL, None), (1.9, 2.55, .85, 1.1, MUSTARD, hexc("7C6AB8"))):
        with both(g, gl, (px, F - .01, pz)): sash(g, gl, a, b, TR, curtain=cur, box=bx, bars=2 if a > 1 else 1)
    for s, yy in ((-1, 0), (1, .6)):
        with both(g, gl, (s * W / 2, yy, 2.5), (0, 0, 90 * s)): win(g, gl, .7, .95, TR, True)
    for px in (-1.4, 1.4):
        for pz in (.6, 2.5):
            with both(g, gl, (px, -F, pz), (0, 0, 180)): win(g, gl, .8, 1.1, TR, pz > 1)
    for px, cur in ((-1.45, CORAL), (1.4, None)):
        with both(g, gl, (0, 0, H)): dormer_on(g, gl, r, px, -1.75, 1.15, .72, TILES_BLUE, WL, trim=TR, curtain=cur, finial=TR, rows=3, across=3)
    stack(g, (L + .5, .4, H + 2.45), .7, 1.15, 1.15, [("plain", TERRACOTTA)], BR, seg=7, below=.5); pot(g, "tall", (L + .5, .72, H + 3.94), hexc("E8C98F"), 7, (4, 0, 0), .95); stack(g, (R - .55, .3, H + 2.5), .95, .65, .8, [("crown", TERRACOTTA), ("squat", TERRACOTTA)], BR, seg=7, below=.5)
    g.tube([(-.4, F - .1, -.2), (-.46, F - .08, 1.2), (-.62, F - .08, 2.3), (-.4, F - .1, 3.2), (.3, F - .1, 3.55), (1.2, F - .08, 3.6)], .04, WOOD_DARK, seg=5, steps=2)  # a climbing rose that has got as far as the bedroom
    rose = lambda t: (-.46 - .16 * math.sin(t * 5) + max(0, t - .55) * 4.4, .5 + min(1, t * 1.45) * 3.0)
    for i in range(30):
        a, b = rose(i / 29)
        with g.at((a + rnd(-.2, .2), F - .12, b + rnd(-.14, .14)), (rnd(-20, 20), rnd(0, 90), rnd(-15, 15))): g.bud((0, 0, 0), (rnd(.17, .27), .12, rnd(.13, .2)), vary(hexc("5B9A50"), .16))
    for i in range(22): a, b = rose(i / 21); g.bud((a + rnd(-.24, .24), F - .24, b + rnd(-.06, .25)), (.09, .07, .085), vary((hexc("F48FA8"), hexc("FFD3DC"), hexc("F2708F"))[i % 3], .05))
    bend = wonky(.022, .05, .03, 1.2, 1, 6); keep = lambda p: p.lerp(bend(p), smooth(2.4, 4.2, p.z))  # straight where the door has to shut
    G.put(g, NAN, 0, keep); GL.put(gl, NAN, 0, keep); door = Geo(); door.put(d, NAN); EXTRA["nansdoor"] = (door, hinge + NAN)
    ANCHORS.extend(NAN + keep(Vector(p)) for p in ((-2.3, .4, H + 4.2), (2.25, .3, H + 4.0), (-1.2, 0, H + 2.75), (0, 0, H + 2.7), (1.2, 0, H + 2.75), (-2.9, -2.4, H + .1), (2.9, -2.4, H + .1)))


# ---- growing things and street things -------------------------------------------------------------------------------
def grow_templates():
    """Three crowns and a bush, reused everywhere: round, poplar, blossom."""
    for lumps, lo, hi in (([((0, 0, 2.4), 1.0), ((-.75, .1, 2.0), .65), ((.75, -.1, 2.1), .68), ((.1, -.6, 1.95), .6), ((.05, .6, 2.0), .6), ((.1, 0, 3.1), .62)], hexc("3F7F58"), hexc("B4CF5E")), ([((0, 0, 1.6), .6), ((0, 0, 2.4), .68), ((.04, 0, 3.2), .55), ((0, .03, 3.9), .36)], hexc("2F6F5C"), hexc("7DB865")),
                          ([((0, 0, 2.2), .95), ((-.85, 0, 1.95), .6), ((.8, .2, 2.1), .62), ((.2, -.7, 2.0), .55), ((-.2, .3, 2.95), .55)], hexc("C06A8E"), hexc("FFE0DE")), ([((0, 0, .42), .78), ((.5, .15, .3), .5), ((-.46, -.2, .34), .54)], hexc("2F6F5C"), hexc("97C25C"))):
        o = smooth_union([ball(p, r, color=LEAF, sub=2) for p, r in lumps], .13, relax=2, target=92 if len(lumps) > 3 else 56); a, b = min(v.co.z for v in o.data.vertices), max(v.co.z for v in o.data.vertices)
        paint_soft(o, lambda co, n, c: mix(lo, hi, min(1, max(0, (co.z - a) / (b - a) * .6 + n.z * .32 + .1 + noise.noise(co * 2) * .1)))); CROWNS.append(o)


def tree(crown, x, y, k=1.0, tall=3.4):
    z, lean = hgt(x, y), rnd(-.06, .06); G.take(tube([(x, y, z - .2), (x + lean, y, z + .8 * k), (x + lean * 2, y, z + 2.0 * k)], .13 * k, hexc("7A5148"), seg=5, radii=[.2 * k, .13 * k, .09 * k]))
    G.take(move(copy(crown), (x + lean * 2, y, z - .1), (0, 0, rnd(0, 360)), (k * rnd(.92, 1.08), k, k * rnd(.94, 1.1)))); ANCHORS.append(Vector((x + lean * 2, y, z + tall * k)))


def lamp(x, y, yaw=0):
    C = hexc("27505C")
    with both(G, GL, (x, y, hgt(x, y)), (rnd(-3, 3), rnd(-4, 4), yaw)):
        G.lathe([(.15, -.1), (.12, .3), (.05, .42), (.045, 2.3), (.09, 2.38), (.1, 2.5)], col=[C, C, C, BRASS, C], seg=6, cap=False); G.box((0, 0, 2.15), (.6, .04, .04), C); GL.lathe([(.1, 2.5), (.17, 2.82)], col=[AMBER_TOP], seg=5); G.lathe([(.22, 2.8), (.1, 2.98), (.03, 3.05), (0, 3.18)], col=[COPPER, C, BRASS], seg=6)


def fence(pts, col=CREAM, every=.34, h=.62, gaps=()):
    P = [Vector((*p, hgt(*p))) for p in pts]; i = 0; up = Vector((0, 0, 1))
    for a, b in zip(P, P[1:]):
        n = max(1, round((b - a).length / every)); t = (b - a).normalized(); s = Vector((t.y, -t.x, 0)); G.board(a + up * h * .62, b + up * h * .62, .03, .06, shadeof(col, .9))
        for k in range(n):
            i += 1
            if i in gaps: continue
            p = a.lerp(b, (k + .5) / n); hh = h * rnd(.9, 1.1); w = t * .085; q = [p - w - up * .1, p + w - up * .1, p + w + up * hh, p + up * (hh + .12), p - w + up * hh]; c = vary(col, .04); G.poly([v + s * .03 for v in q], c); G.poly(q[::-1], shadeof(c, .85))


def bush(x, y, k=.5, flowers=None):
    z = hgt(x, y); G.take(move(copy(CROWNS[3]), (x, y, z - .06), (0, 0, rnd(0, 360)), (k * rnd(.92, 1.1), k, k * rnd(.9, 1.1))))
    for i in range(5 if flowers else 0): G.bud((x + k * .82 * math.cos(i * 1.9), y + k * .74 * math.sin(i * 1.9), z + k * (.5 + .2 * (i % 3))), k * .17, flowers)


def cord(g, a, b, sag, n): at = lambda t: a.lerp(b, t) + Vector((0, 0, -sag * 4 * t * (1 - t))); g.tube([at(i / n) for i in range(n + 1)], .02, CREAM, seg=3); return at


def swag(a, b, sag, n):
    """Bunting across a street, one cloth object hung between its ends."""
    a, b, g = Vector(a), Vector(b), Geo(); at = cord(g, a, b, sag, 8); cols = [CORAL, MUSTARD, TEAL, CREAM, hexc("7C6AB8")]; CLOTH.append((g, (a + b) / 2))
    for i in range(n): p, q = at((i + .25) / n), at((i + .8) / n); g.add([p, q, (p + q) / 2 + Vector((0, 0, -.5))], [(0, 1, 2), (2, 1, 0)], cols[i % 5])


SHAPES = {"johns": [(-.2, 0), (.2, 0), (.22, -.5), (.24, -1.1), (.06, -1.1), (0, -.55), (-.06, -1.1), (-.24, -1.1), (-.22, -.5)], "shirt": [(-.25, 0), (.25, 0), (.46, -.36), (.34, -.42), (.24, -.22), (.24, -.75), (-.24, -.75), (-.24, -.22), (-.34, -.42), (-.46, -.36)],
          "sheet": [(-.45, 0), (.45, 0), (.45, -.9), (-.45, -.9)], "sock": [(-.06, 0), (.06, 0), (.06, -.3), (.2, -.36), (.18, -.46), (-.06, -.44)]}


def washing(a, b, items):
    a, b, g = Vector(a), Vector(b), Geo(); at = cord(g, a, b, .22, 6); d = b - a; CLOTH.append((g, (a + b) / 2))
    for t, kind, col in items:
        with g.at(at(t), (0, 0, math.degrees(math.atan2(d.y, d.x)))): g.poly([(x, -.015, z) for x, z in reversed(SHAPES[kind])], col); g.poly([(x, .015, z) for x, z in SHAPES[kind]], shadeof(col, .88))
    for p in (a, b): z = hgt(p.x, p.y); G.lathe([(.06, 0), (.045, p.z - z + .08)], (p.x, p.y, z), col=WOOD, seg=5)


def bus(x, y, yaw):
    C, CR, LIT = hexc("EDB033"), hexc("FFF0D2"), [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP]; facing = lambda q, out: q if out else q[::-1]
    with both(G, GL, (x, y, hgt(x, y) + .06), (0, 0, yaw)):
        G.box((0, 0, 1.45), (1.7, 4.2, 2.5), C, b=.2); G.box((0, 0, 1.5), (1.74, 4.1, .18), CR, b=.03); G.box((0, -2.1, 2.45), (.9, .08, .16), INK)
        for zz, hh in ((.75, .55), (1.85, .48)):
            for s in (-1, 1):
                for k in range(4): m = -1.5 + k; GL.poly(facing([(s * .868, m - .38, zz), (s * .868, m + .38, zz), (s * .868, m + .38, zz + hh), (s * .868, m - .38, zz + hh)], s > 0), LIT)
                GL.poly(facing([(-.7, s * 2.115, zz), (.7, s * 2.115, zz), (.7, s * 2.115, zz + hh), (-.7, s * 2.115, zz + hh)], s < 0), LIT)
        for s in (-1, 1):
            GL.poly([(s * .6 + a, -2.12, .45 + b) for a, b in ((-.1, -.1), (.1, -.1), (.1, .1), (-.1, .1))], AMBER_TOP)
            for yy in (-1.25, 1.2): G.lathe([(.34, 0), (.34, .16), (.16, .18)], (s * .74, yy, .3), (0, 90 * s, 0), [SOOT, hexc("C9D2E0")], 10)


def pond():
    n, z = 22, land(*POND) + .42; W1, W2, DEEP, FOAM = hexc("4FA3B5"), hexc("A9DDE0"), hexc("3C8CA6"), hexc("F0FAFA")

    def edge(k):
        a = 2 * math.pi * k / n; r = 3.0 + .3 * math.sin(a * 3) + .2 * math.sin(a * 5 + 1); x, y = POND.x + r * math.cos(a) / .85, POND.y + r * math.sin(a) / 1.05; q = min(1, rim(math.atan2(y, x)) * .985 / math.hypot(x, y)); return Vector((x * q, y * q, z))
    P, c = [edge(k) for k in range(n)], Vector((*POND, z)); mid = [c.lerp(p, .62) for p in P]
    for k in range(n): j = (k + 1) % n; WATER.poly([c, mid[k], mid[j]], [DEEP, W1, W1]); WATER.poly([mid[k], P[k], P[j], mid[j]], [W1, W2, W2, W1])
    for da, w, L in ((-.045, .55, 5.6), (.015, .9, 8.2), (.075, .4, 4.2)):  # over the edge in three strands
        a = math.atan2(POND.y, POND.x) + da; o, t, R = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)), rim(a); rows = []
        for r, zz, k in ((R - 1.1, z + .01, 1.15), (R + .1, z - .05, 1.0), (R + .5, z - .6, .85), (R + .68, z - L * .35, .62), (R + .74, z - L * .7, .5), (R + .78, z - L, .36)): rows.append([o * (r - abs(s) * .1) + t * (w * k * s) + Vector((0, 0, zz - (L * (.0, .2, .06, .26, .02)[i] if k == .36 else 0))) for i, s in enumerate((-1, -.35, 0, .35, 1))])
        for i, (p, q) in enumerate(zip(rows, rows[1:])):
            for k in range(4): c1, c2 = (mix(W1 if k % 2 else W2, FOAM, j / 5) for j in (i * .8, i * .8 + .8)); f = [p[k], q[k], q[k + 1], p[k + 1]]; WATER.poly(f, [c1, c2, c2, c1]); WATER.poly(f[::-1], [c1, c2, c2, c1])
        for k in range(3): WATER.lathe([(0, 0), (.1 - k * .02, .13), (0, .4)], o * (R + .76) + t * rnd(-.2, .2) + Vector((0, 0, z - L * 1.25 - .6 - k * .9)), col=FOAM, seg=6)
    for k in range(12):
        x, y, _ = edge(k * 22 / 12)
        if math.hypot(x, y) > rim(math.atan2(y, x)) * .95: continue
        G.ball((x, y, z + .02), (.34 + .1 * (k % 3), .3, .22), vary(hexc("BDB3C6"), .08), sub=1)
        for i, dx in enumerate((-.14, 0, .14)): q = [(x + .35 + dx - .03, y, z - .1), (x + .35 + dx + .03, y, z - .1), (x + .35 + dx * 1.7, y, z + .9 + .2 * (i % 2))]; G.add(q, [(0, 1, 2), (2, 1, 0)], vary(REED, .1))
    for x, y, col in ((-.8, .5, hexc("F8C9D6")), (.5, -.6, CREAM), (1.2, .6, MUSTARD)): G.lathe([(.32, 0), (.3, .03)], (POND.x + x, POND.y + y, z + .01), col=hexc("6FA84F"), seg=8); G.ball((POND.x + x, POND.y + y, z + .1), .09, col, sub=1)


# ---- putting it together --------------------------------------------------------------------------------------------
def around(deg, r, cy=3): return r * math.sin(math.radians(deg)), cy - r * math.cos(math.radians(deg))


def garden():
    """Nan's front garden: stepping stones, fence, gate left open, hollyhocks, a bench facing the sky."""
    gx, gy = NAN.x + DOOR_X, -18.0; gz = hgt(gx, gy)
    for k in range(6): y = NAN.y - 4.1 - k * .62; x = gx + .16 * math.sin(k * 1.5); G.lathe([(.36, -.08), (.35, .04), (.3, .055)], (x, y, hgt(x, y) + .02), (0, 0, k * 35), vary(hexc("CFC3D2"), .05), 7)
    fence([(gx - .75, gy), (-4.2, -17.5), (-5.4, -15.5), (-5.2, -12.2)], gaps=(9,)); fence([(gx + .75, gy), (2.6, -17.6), (3.1, -15.2), (3.0, -12.4)])
    for s in (-1, 1): G.box((gx + s * .66, gy - .02, gz + .45), (.15, .15, 1.1), CREAM, b=.02); G.ball((gx + s * .66, gy - .02, gz + 1.06), .1, MUSTARD, sub=1)
    with G.at((gx - .6, gy, gz), (0, 0, -62)):
        for k in range(5): G.box((.1 + k * .2, 0, .36 + .07 * math.sin(math.pi * k / 4)), (.14, .035, .62 + .14 * math.sin(math.pi * k / 4)), vary(TEAL, .04))
        for z in (.22, .5): G.box((.5, .03, z), (.95, .03, .07), TEAL)
    for i in range(5): bush(-4.6 + (i % 2) * .75 + rnd(-.1, .1), -16.3 + (i // 2) * 1.1, rnd(.32, .48), (hexc("F48FA8"), MUSTARD, CREAM, hexc("7C6AB8"))[i % 4])
    for i, x in enumerate((1.2, 1.48, 1.76, 1.02, -3.9, -3.58, -3.26)):
        y = NAN.y - 2.8 - .12 * (i % 2); z = hgt(x, y); h = rnd(1.0, 1.6); G.tube([(x, y, z), (x + .05, y, z + h)], .022, LEAF, seg=4)
        for k in range(5): G.bud((x + .01 * k + .04 * (-1) ** k, y - .05, z + h * (.35 + k * .15)), .12 - k * .014, (hexc("F48FA8"), hexc("B98AD0"), CREAM, MUSTARD)[i % 4])
    with G.at((1.9, -15.4, hgt(1.9, -15.4)), (0, 0, -28)):
        G.box((0, 0, .42), (1.3, .4, .06), TEAL, b=.01); G.box((0, .2, .72), (1.3, .06, .34), TEAL, (-10, 0, 0), b=.01); G.lathe([(.05, 0), (.06, .1), (.05, .1)], (.3, 0, .45), col=CREAM, seg=7)
        for s in (-1, 1): G.box((s * .52, 0, .2), (.07, .36, .42), IRON)


def allotment():
    """Rows of cabbages and beans left of Nan's fence, a wheelbarrow, somebody's shed."""
    with G.at((-9.4, -12.9, hgt(-9.4, -12.9) + .03), (0, 0, 16)):
        for r in range(4):
            x = (r - 1.5) * .72; G.box((x, 0, .02), (.5, 2.6, .12), vary(hexc("8A5A45"), .05), skip="-z", taper=(.7, .97))
            for k in range(7): y = -1.1 + k * .37; G.bud((x, y, .16), (.17, .17, .14) if r % 2 else (.1, .1, .3), vary((hexc("A5D07A"), hexc("5FA05A"), hexc("9FCBA0"), hexc("6FAE4E"))[r], .1))
            if r % 2 == 0: [G.bud((x, -1.0 + k * .5, .42), .07, (RED, MUSTARD)[r // 2]) for k in range(5)]
        with G.at((2.1, .7, 0), (0, 0, -20)): G.box((0, 0, .7), (1.1, .9, 1.5), vary(TEAL, .03)); G.add([(-.7, -.6, 1.4), (.7, -.6, 1.4), (.7, 0, 1.95), (-.7, 0, 1.95), (.7, .6, 1.4), (-.7, .6, 1.4)], [(0, 1, 2, 3), (3, 2, 4, 5), (1, 4, 2), (5, 0, 3)], hexc("E7A093")); G.box((.1, -.47, .6), (.5, .04, 1.1), WOOD, skip="+y")
        with G.at((-1.9, -1.0, .1), (0, 0, 40)): G.box((0, 0, .32), (.5, .75, .28), hexc("5C93C9"), taper=1.35); G.lathe([(.16, -.04), (.16, .04)], (0, -.5, .14), (0, 90, 0), SOOT, 8); [G.board((s * .2, .2, .25), (s * .26, 1.0, .42), .05, .05, WOOD) for s in (-1, 1)]; [G.bud((.1 * math.cos(k * 2.1), .2 * math.sin(k * 2.1), .52), .14, hexc("F08A3C")) for k in range(4)]


def monument(x, y):
    """The town's pride, in the middle of the square: a stone umbrella that has never once kept anybody dry."""
    ST = hexc("D8CBD8")
    with G.at((x, y, hgt(x, y) + .05), (0, 4, 12)):
        G.lathe([(1.0, 0), (1.0, .18), (.72, .2), (.72, .4), (.44, .44), (.36, 1.05), (.46, 1.12), (.44, 1.24)], col=[ST, shadeof(ST, 1.05), ST, shadeof(ST, 1.05), ST, shadeof(ST, 1.05), ST], seg=8); G.tube([(0, 0, 1.2), (0, 0, 3.0)], .05, VERDIGRIS, seg=5)
        rim_, mid_ = [(1.05 * (1 if k % 2 else .86) * math.cos(k * math.pi / 8), 1.05 * (1 if k % 2 else .86) * math.sin(k * math.pi / 8), 2.42 + (0 if k % 2 else .14)) for k in range(16)], [(.7 * math.cos(k * math.pi / 8), .7 * math.sin(k * math.pi / 8), 2.84) for k in range(16)]
        for k in range(16):
            j = (k + 1) % 16; c = shadeof(VERDIGRIS, 1.12 if (k + 1) // 2 % 2 else .95); G.poly([rim_[k], rim_[j], mid_[j], mid_[k]], c); G.poly([mid_[k], mid_[j], (0, 0, 3.06)], c); G.poly([rim_[j], rim_[k], (0, 0, 2.8)], shadeof(VERDIGRIS, .7))
        G.lathe([(.05, 0), (.07, .08), (0, .28)], (0, 0, 3.03), col=BRASS, seg=5)


def meadow():
    """Wild flowers and tufts wherever the green is bare, and a picnic nobody is looking at."""
    FL = (CREAM, MUSTARD, hexc("F48FA8"), hexc("B98AD0")); n = 0
    for k in range(215):
        a, q = k * 2.39996, math.sqrt((k + .5) / 215); r = q * rim(a) * .95; x, y = r * math.cos(a), r * math.sin(a); d = math.hypot(x, y - 3)
        if q < .74 or abs(d - 10.4) < 1.9 or abs(d - 13.6) < 2.7 and not -8 < x < 9 or math.hypot(x - POND.x, y - POND.y) < 4 or (-5.6 < x < 3.4 and -18.2 < y) and y < -9 or y > 8 and k % 2: continue
        z = hgt(x, y); n += 1
        if k % 3: [G.bud((x + dx, y + dy, z + .04), (r_, r_, r_ * .6), FL[(k // 7) % 4]) for dx, dy, r_ in ((0, 0, .1), (.26, .1, .075))]
        else: [G.add([(x + dx - .05, y, z - .05), (x + dx + .05, y, z - .05), (x + dx * 2.2, y, z + .34)], [(0, 1, 2), (2, 1, 0)], vary(hexc("6FA84F"), .12)) for dx in (-.08, 0, .08)]
    def rug(i, j): a = math.radians(24); u, v = -.9 + i * .36, -.7 + j * .36; x, y = 7.2 + u * math.cos(a) - v * math.sin(a), -16.6 + u * math.sin(a) + v * math.cos(a); return x, y, hgt(x, y) + .03
    for i in range(5):
        for j in range(4): G.poly([rug(i, j), rug(i + 1, j), rug(i + 1, j + 1), rug(i, j + 1)], CORAL if (i + j) % 2 else CREAM)
    with G.at((7.2, -16.6, hgt(7.2, -16.6)), (0, 0, 24)):
        G.box((.4, .2, .14), (.4, .28, .26), hexc("C98B4E"), b=.03); G.lathe([(.07, 0), (.08, .14), (.03, .2)], (-.1, -.2, 0), col=TEAL, seg=7)


def build():
    under = ground(); C1, C2, C3, C4 = hexc("F9D59C"), hexc("E7A093"), hexc("A9CDB4"), hexc("B9C6DE"); VIOLET, PINK, SKY = hexc("7C6AB8"), hexc("E77FB0"), hexc("5C93C9")
    for path, w, n, kerb in (([around(d, 10.4) for d in range(-100, 101, 20)], 2.5, 3, True), ([around(0, 10.4), (-.8, -4.6), (0, -1.5)], 2.0, 3, False), ([(-6.8, .6), (-3, -.4), (0, -.9), (3.5, -.2), (7.5, 1.4)], 3.0, 4, True), ([(4.4, -8.3), (5.4, -12), (5.1, -14.4), (4.6, -16.6)], 1.5, 2, False)): ribbon(path, w, n, kerb=hexc("D9CDD0") if kerb else None)
    grow_templates(); nan(); garden()
    for deg, r, kw in (  # the front arc: shops to the left of Nan's, the pub and cottages to the right
            (-28, 13.6, dict(w=3.7, tile="teal", wall=C1, door=CORAL, shop=(CORAL, CREAM), gable=True, rise=2.6, hang=(MUSTARD, hexc("8A5A3C")), folk=((-.3, "eyes", TEAL, "bob"),))), (-46, 13.4, dict(w=4.6, tile="red", wall=C4, shop=(TEAL, CREAM), dorm=2, folk=((-.1, "horn", NAVY, "top"), (.22, "wave", MUSTARD, "sou")))),
            (-65, 13.6, dict(w=3.9, tile="plum", wall=C2, door=MUSTARD, h=3.6, gable=True, stacks=((.2, .9, 2),))), (-83, 13.4, dict(w=4.2, tile="gold", wall=C3, dorm=1, folk=((-.2, "down", CORAL, None),))),
            (27, 13.0, dict(w=3.9, tile="gold", wall=C3, door=hexc("3D6EA8"), h=3.3, dorm=1, hang=(TEAL, MUSTARD), folk=((.25, "wave", PINK, None), (-.1, "eyes", VIOLET, "bob")))), (72, 13.8, dict(w=4.0, tile="blue", wall=C1, door=VIOLET, gable=True, rise=2.7)), (90, 13.6, dict(w=4.4, tile="red", wall=C4, dorm=2, folk=((.0, "point", MUSTARD, "sou"),)))):
        cottage(*around(deg, r), deg * .86, seed=int(deg) % 17, **kw)
    for deg, kw in (  # the middle terrace, backs to the square
            (-84, dict(tile="blue", wall=C1, h=3.2, dorm=1, door=CORAL)), (-58, dict(tile="gold", wall=C2, stacks=((.36, .1, 3),), folk=((-.3, "down", TEAL, "bob"), (.0, "eyes", hexc("F4E3C1"), None)))), (-31, dict(tile="plum", wall=C3, h=3.7, gable=True, rise=2.6, door=MUSTARD, shop=(MUSTARD, CREAM))),
            (31, dict(tile="teal", wall=C2, h=3.2, shop=(CORAL, CREAM), door=CREAM, dorm=1, folk=((-.25, "point", CORAL, None), (.05, "down", MUSTARD, "sou")))), (57, dict(tile="red", wall=C4, h=3.6, gable=True, rise=2.4, stacks=((.2, .9, 2),))), (83, dict(tile="plum", wall=C1, dorm=2, door=CORAL, folk=((.3, "wave", TEAL, "bob"),)))):
        cottage(*around(deg, 7.6), deg * .9, w=3.75, seed=int(deg) % 13, **kw)
    hall(-2.6, 5.6, -6); church(7.6, 10.2, 14)
    for deg, r, kw in (  # up the hill at the back, looking down on everybody
            (183, 13.6, dict(tile="teal", wall=C2, dorm=1)), (200, 13.8, dict(tile="red", wall=C1, h=3.5, folk=((.2, "wave", TEAL, "sou"),))), (217, 14.0, dict(tile="blue", wall=C3, gable=True, rise=2.8, door=CORAL)),
            (234, 13.8, dict(tile="plum", wall=C4, dorm=2, door=MUSTARD, folk=((.0, "eyes", PINK, "top"),))), (252, 13.8, dict(tile="gold", wall=C1, h=3.4))):
        cottage(*around(deg, r, 1.5), (deg - 180) * .8, w=3.9, seed=int(deg) % 19, plain=True, **kw)
    for k, x, y, s in ((0, -6.2, -13.6, 1.15), (0, 7.6, -13.9, 1.05), (2, 3.9, -10.6, .9), (0, 15.6, -5.6, 1.0), (1, 14.9, -8.1, 1.0), (0, -13.6, -9.4, 1.1), (2, -10.2, -14.2, 1.0), (1, -17.4, -3.4, 1.05), (0, -17.0, 4.0, 1.2), (1, -8.2, 6.8, 1.0), (2, -9.6, 3.2, .85), (0, 4.0, 13.8, 1.1), (1, 11.6, 13.0, 1.25), (1, 13.0, 11.0, 1.1), (0, 16.2, 6.6, 1.15), (1, 10.6, 5.4, .95), (2, 2.4, 2.6, .8), (1, 4.6, 17.2, 1.1), (0, 17.4, -1.2, .9)): tree(CROWNS[k], x, y, s, 4.0 if k == 1 else 3.4)
    for deg, r in ((-72, 9.0), (-38, 9.0), (-13, 9.0), (14, 9.0), (43, 9.0), (66, 9.1)): lamp(*around(deg, r), deg)
    lamp(-5.2, .9); lamp(4.6, 1.2, 20); lamp(4.1, -17.7); pond(); bus(*around(55, 10.6), 145)
    swag((*around(-38, 9), 3.4), (*around(-40, 12.1), 3.6), .4, 7); swag((-5.2, .9, 4.5), (4.6, 1.2, 4.6), 1.0, 15); swag((*around(14, 9), 3.3), (1.6, -10.6, 4.0), .4, 7)
    washing((-12.5, -12.9, 1.9), (-8.6, -15.6, 2.0), ((.15, "sheet", CREAM), (.36, "johns", CORAL), (.52, "shirt", SKYBLUE), (.7, "sock", TEAL), (.76, "sock", MUSTARD), (.88, "shirt", MUSTARD))); washing((-10.0, 13.6, 4.9), (-6.4, 14.8, 5.1), ((.2, "johns", CREAM), (.45, "sheet", hexc("C5D6EC")), (.75, "shirt", CORAL)))
    for x, y, yaw, c, pose, hat in ((-2.5, -5.9, 5, CORAL, "eyes", "bob"), (2.6, -6.4, 15, MUSTARD, "wave", "sou"), (-7.8, -7.0, -30, VIOLET, "eyes", "top"), (8.9, -2.3, 60, PINK, "point", None), (-1.0, -.6, 0, SKY, "eyes", "bob"), (6.3, -16.5, -10, TEAL, "wave", "bob"), (7.9, -16.0, 25, hexc("F4E3C1"), "eyes", None)): neighbour((x, y, hgt(x, y) + .06), yaw, c, pose, False, hat, .9)
    allotment(); meadow(); monument(1.3, .2)
    with G.at((8.6, -11.9, hgt(8.6, -11.9) + .3), (0, 0, 35)):  # landing stage
        for k in range(6): G.box((0, k * .34, .28), (1.0, .28, .05), vary(WOOD_PALE, .08))
        for s, k in ((-1, 0), (1, 0), (-1, 1), (1, 1)): G.box((s * .4, k * 1.5, -.1), (.1, .1, .9), WOOD)
    for x, y, s in ((-7.4, -15.9, .5), (-11.6, -11.0, .45), (10.4, -15.4, .5), (13.8, -11.6, .45), (-15.8, 1.0, .5), (15.2, 3.2, .5), (-16.2, 7.0, .55), (9.4, 15.0, .5), (.6, 16.6, .5), (-5.8, 10.4, .5), (3.0, 8.6, .45), (12.4, 1.6, .4)): bush(x, y, s, random.choice([None, hexc("F48FA8"), CREAM, MUSTARD]))
    for x, y in ((10.6, 4.9), (11.4, 6.0), (10.9, 7.2), (12.2, 5.1)): G.box((x, y, hgt(x, y) + .3), (.42, .14, .75), vary(hexc("C9BFCB"), .06), (rnd(-5, 5), rnd(-8, 8), rnd(-12, 12)), b=.05)
    x, y = around(-20, 8.7); G.lathe([(.2, 0), (.2, .75), (.25, .8), (.24, .9), (0, 1.0)], (x, y, hgt(x, y)), col=[hexc("3D6EA8"), hexc("F2C14E"), hexc("3D6EA8"), hexc("3D6EA8")], seg=10)  # a blue postbox: the only red thing at this end is her door
    a = math.radians(-64); p = under(a, .3) - Vector((math.cos(a), math.sin(a), 0)) * .35
    with both(G, GL, p, (0, 0, 26)): G.box((0, 0, 0), (2.4, 2.0, 1.7), BR[0], b=.05); GL.poly([(x, -1.02, z) for x, z in ((-.45, -.3), (.45, -.3), (.45, .35), (-.45, .35))], [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP]); G.box((0, -1.03, .02), (.05, .04, .66), CREAM); G.box((0, -1.06, .45), (1.2, .16, .12), CREAM); G.box((0, -1.06, -.38), (1.2, .16, .1), CREAM)  # a cellar came along, light still on
    for o in CROWNS: bpy.data.objects.remove(o)


if __name__ == "__main__":
    start("mizzle"); build(); parts, origins = {"body": [G], "glow_0": [GL], "water": [WATER]}, {}
    for n, (g, at) in [*EXTRA.items(), *((f"cloth_{i}", c) for i, c in enumerate(CLOTH)), *((f"wave_{i}", w) for i, w in enumerate(WAVES))]:
        parts[n] = [g]
        if at: origins[n] = at
    print("   anchors:", len(ANCHORS)); done("mizzle", parts, origins, empties={f"mizzle_anchor_{i:02d}": (p, None) for i, p in enumerate(ANCHORS)}, budget=45000, wet=False, dist=2.6, rays=32)
