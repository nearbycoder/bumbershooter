"""Chimney Row: an English terrace street drowned to the bedroom windows. blender -b -P art/place_row.py -- [names]
Street side is -Y, water at z = 0, walls go down to -0.6."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from town import *

LIP = -.6  # how far walls go under water
BRICKS = [hexc(h) for h in ("C06A50", "B05A46", "D07C60", "A44F42", "C87356")]


def downpipe(g, x, y, top, col=IRON):
    g.tube([(x, y - .12, top - .06), (x, y - .05, top - .28), (x, y - .05, LIP)], .05, col, seg=6)
    for z in (top - .5, top * .4): g.box((x, y - .04, z), (.17, .06, .05), col)


def quoins(g, x, y, z0, z1, col, w=.36, h=.3):
    """Big corner stones, long and short, on a front corner."""
    n = max(1, round((z1 - z0) / h)); s = 1 if x > 0 else -1
    for i in range(n): l = w if i % 2 else w * .62; g.box((x - s * l / 2 + s * .03, y, z0 + (i + .5) * (z1 - z0) / n), (l + .06, .1, (z1 - z0) / n - .012), vary(col, .05), skip="+y")


def house(g, w, d, h, rise, cols, wall, foot=None, fine=1, **kw):
    """Walls to the eaves at h and a tiled gable roof over them. Returns the roof; its heights start at h."""
    r = Gable(w, d, rise, **{k: kw.pop(k) for k in ("over", "end", "sag", "dip", "kick") if k in kw})
    with g.at((0, 0, h)): gable_walls(g, r, LIP - h, wall, foot=foot, fine=fine); r.build(g, cols, **kw)
    return r


# ---- the five roofs -------------------------------------------------------------------------------------------------
def roof_0(name):
    """Two brick cottages under one sagging terracotta roof. A cat owns the ridge."""
    g, glow = Geo(), Geo(); B1, B2, H = BRICKS, [hexc(h) for h in ("E3B79C", "EBC6A8", "D8A78E")], 2.55; STONE_ = hexc("F0D8B4")
    r = house(g, 7.6, 5, H, 3.4, TILES_RED, B1[1], rows=7, across=12, sag=.34, caps=12, lift=.085, moss=.05, foot=hexc("6E4350"))
    for x, cols, mortar in ((-1.9, B1, hexc("7A3F3C")), (1.9, B2, hexc("B98574"))):
        with g.at((x, -2.5, .1)): brick_panel(g, 3.8, H - .28, cols, mortar=mortar, hole=lambda X, Z: abs(abs(X) - .89) < .42 and .35 < Z < 1.65)
    for x, c, cur, bx, lit in ((-2.8, CREAM, CORAL, TEAL, True), (-1.02, CREAM, None, None, True), (1.02, TEAL, hexc("F4E3C1"), None, True), (2.8, TEAL, MUSTARD, CORAL, False)):
        with g.at((x, -2.53, .48)), glow.at((x, -2.53, .48)): sash(g, glow, .95, 1.3, c, curtain=cur if lit else None, box=bx, lit=lit, hood=STONE_, who={-1.02: "cat"}.get(x))
    g.box((0, -2.58, .85), (.2, .12, 2.9), STONE_, b=.02, skip="+y"); quoins(g, -3.8, -2.54, 0, H - .16, STONE_); quoins(g, 3.8, -2.54, 0, H - .16, STONE_); downpipe(g, .42, -2.52, H - .12)
    with g.at((-3.8, .3, .6), (0, 0, -90)): brick_panel(g, 2.6, 2.6, [hexc("C9745C"), hexc("A14B40")], keep=.3)
    with g.at((3.8, .2, 1.0), (0, 0, 90)), glow.at((3.8, .2, 1.0), (0, 0, 90)): sash(g, glow, .7, 1.0, CREAM)
    with g.at((0, 0, H)), glow.at((0, 0, H)):
        dormer_on(g, glow, r, -2.05, -1.95, 1.3, .9, TILES_RED, hexc("F4E3C1"), curtain=TEAL, finial=CREAM, across=4); dormer_on(g, glow, r, 2.05, -1.95, 1.05, .9, TILES_RED, hexc("EFD9B4"), trim=TEAL, finial=CREAM, across=4)
    stack(g, (3.35, .25, H + 2.8), .75, 1.4, 1.5, [("plain", TERRACOTTA)], B1); stack(g, (-.05, .4, H + 2.55), 1.5, .72, 1.35, [("plain", TERRACOTTA), ("crown", hexc("E8C98F")), ("tall", TERRA_DEEP), ("squat", TERRACOTTA, IRON)], B1)
    aerial(g, (3.35, .7, H + 4.4), 1.5, 30)
    return dict(parts={"body": [g, cat((-2.5, 0, H + r.z(-2.5, 0) + .06), 25, scale=1.25)], "glow_0": [glow]}, bend=wonky(.035, .08, .03, 2, 1), budget=6400)


def roof_1(name):
    """Tall, narrow, half-timbered, with an oriel window and a gable that has been leaning on its neighbour for centuries."""
    g, glow = Geo(), Geo(); PL, OAK = hexc("FCE7C0"), hexc("5B3B3A"); H, W, D = 3.1, 4.6, 5.4
    with g.at((0, 0, 0), (0, 0, 90)): r = house(g, D, W, H, 4.1, TILES_PLUM, PL, hexc("C9B59B"), rows=10, across=11, over=.42, end=.42, sag=.22, dip=.22, kick=.3, barge=None, moss=.05, fine=2)
    F = -D / 2
    def beam(a, b, w=.2): g.board((a[0], F - .03, a[1]), (b[0], F - .03, b[1]), .12, w, vary(OAK, .1), bev=.015)
    edge = lambda z: max(0, (W / 2) * (1 - (z - H) / 4.1)) - .12
    for z in (.15, H - .1, H + 1.55): w = W / 2 if z < H else edge(z); beam((-w, z), (w, z), .24)
    for x in (-W / 2 + .1, W / 2 - .1): beam((x, LIP), (x, H))
    for s in (-1, 1): beam((s * 1.45, .2), (s * 1.45, H - .2), .16); beam((s * 2.1, .3), (s * 1.5, 1.4), .13); beam((s * 1.5, 1.6), (s * 2.15, 2.8), .13); beam((s * .75, H), (s * .75, H + 1.5), .16); beam((s * 1.75, H), (s * .85, H + .95), .14); beam((s * .36, H + 1.6), (s * .36, H + 2.15), .12)
    with g.at((0, F, H + .42)), glow.at((0, F, H + .42)): sash(g, glow, .8, .95, PL, arch=1, curtain=CORAL, t=.12)
    with g.at((0, F, H + 2.35)), glow.at((0, F, H + 2.35)): c = circle(.22, 10); frame(g, c, .08, .1, OAK); pane(g, glow, c)
    # oriel: three faces of glass on a carved bracket
    with g.at((0, F, .62)), glow.at((0, F, .62)):
        P = [(-1.2, 0), (-.72, -.62), (.72, -.62), (1.2, 0)]
        for (a, b), (c, d) in zip(P, P[1:]):
            m, l, an = ((a + c) / 2, (b + d) / 2), math.hypot(c - a, d - b), math.degrees(math.atan2(d - b, c - a)); n = 2 if l > 1 else 1
            with g.at((*m, 0), (0, 0, an)), glow.at((*m, 0), (0, 0, an)):
                g.poly([(-l / 2, 0, -.25), (l / 2, 0, -.25), (l / 2, 0, 1.75), (-l / 2, 0, 1.75)], OAK)
                for k in range(n):
                    x = (k - (n - 1) / 2) * l / n
                    with g.at((x, -.01, 0)), glow.at((x, -.01, 0)): sash(g, glow, l / n - .2, 1.45, PL, t=.07, sill=False, curtain=MUSTARD if n == 2 else None, depth=.06)
        pts = lambda k, z, o=0: [(x * k + (0 if abs(x) < 1 else 0), y * k - o * (y < 0), z) for x, y in P]
        for z0, k0, z1, k1, c in ((-.95, .25, -.45, .8, OAK), (-.45, .8, -.25, 1.1, hexc("7A5148")), (1.72, 1.12, 1.84, 1.14, PL)):
            a, b = pts(k0, z0), pts(k1, z1); g.add(a + b, [(i, i + 1, 5 + i, 4 + i) for i in range(3)] + [(4, 5, 6, 7)], c)
        fn = lambda u, v: (lambda i, f, k: Vector((P[i][0] + (P[i + 1][0] - P[i][0]) * f, P[i][1] + (P[i + 1][1] - P[i][1]) * f, 0)) * k + Vector((0, 0, 1.8 + .75 * (1 - v) - .12 * math.sin(math.pi * v))))(min(2, int(u * 3)), u * 3 - min(2, int(u * 3)), .12 + 1.1 * v)
        tiles(g, fn, 12, 4, TILES_PLUM, lift=.05, point=.3)
        flowers = [(x, -.68) for x in (-.5, -.17, .17, .5)]
        for x, y in flowers: g.ball((x, y, -.12), (.16, .12, .11), vary(LEAF, .15), sub=1); g.ball((x + .04, y - .08, -.05), .055, random.choice([CORAL, MUSTARD, CREAM]), sub=1)
    with g.at((0, 0, H), (0, 0, 90)): r.barge(g, 1, PL)
    # gingerbread along the gable
    for s in (-1, 1):
        path = [Vector((s * t * (W / 2 + .42), F - .44, H + r.z(F - .4, t * (W / 2 + .42)))) for t in [i / 7 for i in range(8)]]
        for a, b in zip(path, path[1:]):
            q = [(0, .06, .13), (0, -.05, .13), (0, -.05, -.24), (0, .06, -.24)]; k = [a + Vector(o) for o in q] + [b + Vector(o) for o in q]; f = [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6)]; g.add(k, f if s > 0 else [x[::-1] for x in f], PL)
            m = (a + b) / 2; g.lathe([(.1, -.03), (.1, .03)], m + Vector((0, -.02, -.27)), (90, 0, 0), PL, 8)
    g.lathe([(0, -.56), (.07, -.5), (.07, 0), (.12, .06), (.06, .14), (.1, .24), (.05, .34), (0, .62)], (0, F - .42, H + r.z(F - .4, 0) + .02), col=PL, seg=8)
    for s in (-1, 1):
        with g.at((s * W / 2, .4, .7), (0, 0, 90 * s)), glow.at((s * W / 2, .4, .7), (0, 0, 90 * s)): sash(g, glow, .8, 1.1, PL, curtain=TEAL if s > 0 else None)
    stack(g, (1.15, 1.2, H + 2.6), .8, .8, 2.0, [("tall", TERRACOTTA), ("plain", hexc("E8C98F"))], BRICKS)
    bend = wonky(-.06, .10, .05, -3, 2, 7)
    return dict(parts={"body": [g], "glow_0": [glow]}, bend=bend, budget=5000)


def roof_2(name):
    """The grand one: teal fishscale mansard, three round dormers, iron lace on top."""
    g, glow = Geo(), Geo(); W, D, H = 7.2, 5, 2.7; WALL, TR = hexc("E9BE73"), hexc("FFF0D2"); M, top = 2.35, H + 2.35
    r = Gable(W, D, .1, sag=0, dip=0, kick=0)
    with g.at((0, 0, H)): gable_walls(g, r, LIP - H, WALL, foot=hexc("B99466"), gap=0)
    run = lambda v: .75 * (1 - v) ** 1.8  # concave sweep inward
    loop = [(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)]
    for i in range(4):
        a, b = Vector((*loop[i], 0)), Vector((*loop[(i + 1) % 4], 0)); d = (b - a).normalized(); inn = Vector((-d.y, d.x, 0)); L = (b - a).length
        fn = lambda u, v, a=a, d=d, inn=inn, L=L: a - inn * .2 + inn * (run(v) + (.12 * (1 - v))) + d * ((run(v) - .2 + .12 * (1 - v)) + u * (L + .4 - 2 * run(v) - .24 * (1 - v))) + Vector((0, 0, H + .05 + M * (1 - v)))
        tiles(g, fn, 12 if L > 6 else 8, 7, TILES_TEAL, lift=.06, point=1.0 if i == 0 else .0, moss=.03)
        for z0, o, h, c in ((H - .02, .34, .16, TR), (H - .2, .2, .2, shadeof(TR, .93)), (top + .05, -.62, .16, TR)): m = (a + b) / 2 - inn * (o - .12); g.box((m.x, m.y, z0), (L + 2 * o, .26, h) if i % 2 == 0 else (.26, L + 2 * o, h), c, b=.04)
    in_ = .95; fn = lambda u, v: Vector(((u - .5) * (W - 2 * in_ + .4), -v * (D / 2 - in_ + .2), top + .55 - .45 * v - .1 * math.sin(math.pi * u)))
    tiles(g, fn, 12, 3, TILES_PLUM, lift=.05, point=0); tiles(g, lambda u, v: (lambda p: Vector((p.x, -p.y, p.z)))(fn(1 - u, v)), 12, 3, TILES_PLUM, lift=.05, point=0)
    for s in (-1, 1): p = [(s * (W / 2 - in_ + .2), y, z) for y, z in ((-D / 2 + in_, top + .08), (D / 2 - in_, top + .08), (0, top + .55))]; g.poly(p if s > 0 else p[::-1], TR)
    for i in range(15):  # iron cresting
        x = (i / 14 - .5) * (W - 2 * in_); z = top + .5 - .1 * math.sin(math.pi * (i / 14)); k = .46 if i % 2 else .3; g.box((x, 0, z + k / 2), (.045, .045, k), IRON, skip="-z+z"); g.bud((x, 0, z + k), (.07, .04, .1) if i % 2 else (.05, .04, .05), IRON)
    g.box((0, 0, top + .58), (W - 2 * in_, .03, .03), IRON)
    for x, c in ((-2.35, CORAL), (0, None), (2.35, hexc("F4E3C1"))):
        with g.at((x, -D / 2 - .34, H + .56)), glow.at((x, -D / 2 - .34, H + .56)): dormer(g, glow, 1.35, 1.45, 1.6, TILES_TEAL, TR, TR, round_top=True, curtain=c, rows=3)
    for x, lit, c in ((-2.35, True, TEAL), (-.78, True, None), (.78, False, None), (2.35, True, CORAL)):
        with g.at((x, -D / 2 - .02, .5)), glow.at((x, -D / 2 - .02, .5)): sash(g, glow, .95, 1.4, TR, arch=.45, lit=lit, curtain=c, t=.13, who={-.78: "neighbour", 2.35: "plant"}.get(x))
        g.box((x, -D / 2 - .1, 2.12), (.2, .16, .3), shadeof(TR, .95), b=.03, taper=1.25)
    quoins(g, -W / 2, -D / 2 - .02, 0, H - .3, TR); quoins(g, W / 2, -D / 2 - .02, 0, H - .3, TR); downpipe(g, 1.58, -D / 2, H - .25, TEAL)
    for k in range(4): z = .5 - k * .34; g.tube([(.78, -D / 2 - .24, z + .3), (.82 + .03 * (-1) ** k, -D / 2 - .3, z + .12), (.78, -D / 2 - .26, z)], .06, (CREAM, SKYBLUE)[k % 2], seg=5, radii=[.035, .085, .035])  # knotted sheets, from the first night
    BR = BRICKS
    stack(g, (-W / 2 + .75, .7, top), .85, 1.3, 1.1, [("crown", hexc("E8C98F")), ("crown", hexc("E8C98F"))], BR); stack(g, (W / 2 - .75, .7, top), .85, 1.3, 1.45, [("tall", TERRACOTTA), ("plain", TERRACOTTA, IRON)], BR)
    return dict(parts={"body": [g], "glow_0": [glow]}, bend=wonky(.02, .05, .03, 1.5, 3), budget=6000)


def roof_3(name):
    """The corner house: a round turret under a witch's hat that has been pushed sideways by the wind."""
    g, glow = Geo(), Geo(); RO, TR = hexc("E7A093"), hexc("FFF0D2"); H, W, D = 2.6, 4.6, 4.8; T = Vector((-2.5, -1.5, 0)); R = 1.5
    with g.at((.8, .2, 0)): r = house(g, W, D, H, 2.9, TILES_BLUE, RO, hexc("B07C7E"), rows=8, across=10, sag=.2, dip=.12)
    th = 3.6; seg = 14
    g.lathe([(R + .12, LIP), (R + .1, .1), (R, .3), (R, th - .45), (R + .14, th - .3), (R + .2, th - .12), (R + .34, th)], T, col=[hexc("B07C7E"), shadeof(TR, .9), RO, TR, shadeof(TR, .95), TR], seg=seg * 2, cap=False)
    def cone(u, v): a = 2 * math.pi * u - math.pi / 2; t = 1 - v; rr = (R + .5) * (v ** 1.15) * (1 + .12 * v * v) + .02; return Vector((T.x + rr * math.cos(a) + .7 * t ** 2.6, T.y + rr * math.sin(a), th + 4.2 * t - .12 * v))
    tiles(g, cone, lambda j: max(5, round(5 + 2.1 * j)), 12, TILES_BLUE, lift=.07, point=.8, closed=True, moss=.04); g.lathe([(R - .1, .16), (R + .68, .0)], T + Vector((0, 0, th - .16)), col=WOOD_DARK, seg=20, cap=False); tip = cone(0, 0)
    g.lathe([(.11, -.25), (.12, 0), (.2, .1), (.1, .22), (.06, .3), (.15, .42), (.15, .5), (.05, .62), (.02, 1.1), (0, 1.15)], tip, (0, 9, 0), BRASS, 9)
    for k, an in enumerate((-62, -18, 26, 70)):
        a = math.radians(an); p = (T.x + R * math.sin(a), T.y - R * math.cos(a), .62)
        with g.at(p, (0, 0, an)), glow.at(p, (0, 0, an)): sash(g, glow, .78, 1.75, TR, arch=1, curtain=(CORAL, None, TEAL, None)[k], lit=k != 3, who=(None, "plant", None, None)[k])
    for k in range(12): a = math.radians(k * 30); g.box((T.x + (R + .16) * math.sin(a), T.y - (R + .16) * math.cos(a), th - .42), (.14, .24, .2), TR, (0, 0, k * 30))
    for i in range(26): a, z = math.radians(96 + 34 * math.sin(i * 1.7) * (1 - i / 34)), .1 + i * .125; g.bud((T.x + (R + .05) * math.sin(a), T.y - (R + .05) * math.cos(a), z), (.16, .16, .17), vary(hexc("4F8F58"), .2))  # ivy, winning
    with g.at((1.0, -2.22, .5)), glow.at((1.0, -2.22, .5)): sash(g, glow, 1.0, 1.35, TR, curtain=MUSTARD, box=TEAL, hood=TR)
    with g.at((2.35, -2.22, .5)), glow.at((2.35, -2.22, .5)): sash(g, glow, .8, 1.35, TR, hood=TR, who="neighbour")
    with g.at((.8, .2, H)), glow.at((.8, .2, H)): dormer_on(g, glow, r, .85, -1.75, 1.15, .85, TILES_BLUE, TR, trim=TR, curtain=CORAL, finial=BRASS, across=4)
    stack(g, (2.6, .8, H + 2.1), .8, 1.2, 1.5, [("plain", TERRACOTTA), ("squat", TERRACOTTA)], BRICKS); downpipe(g, 2.95, -2.2, H - .1); quoins(g, 3.1, -2.24, 0, H - .1, TR)
    return dict(parts={"body": [g], "glow_0": [glow]}, bend=wonky(.03, .06, .03, 2, 4, 8), budget=6200)


def roof_4(name):
    """Stepped gables and a flat bit of roof where the neighbours have taken the kettle, two chairs and a trombone."""
    g, glow, wave = Geo(), Geo(), Geo(); WALL, TR = hexc("9FC9B8"), hexc("FFF0D2"); H, W, D = 2.8, 4.2, 5
    with g.at((-1.5, 0, 0), (0, 0, 90)): r = house(g, D, W, H, 3.3, TILES_GOLD, WALL, hexc("6F9690"), fine=2, rows=8, across=10, over=.2, end=-.1, sag=.15, dip=.05, kick=.1, barge=None, moss=.06)
    for y in (-D / 2 - .06, D / 2 + .06):  # crow steps
        n = 6; pts = []
        for i in range(n): x = W / 2 + .12 - i * (W / 2 - .25) / (n - 1); pts += [(x, H - .15 + i * 3.45 / n), (x, H - .15 + (i + 1) * 3.45 / n)]
        shape = [(-x, z) for x, z in reversed(pts)]; shape = [(W / 2 + .12, H - .6)] + pts + shape + [(-W / 2 - .12, H - .6)]
        for s, yy in ((1, y - .16), (-1, y + .16)):
            for i in range(n): a, b = pts[2 * i], pts[2 * i + 1]; q = [(-1.5 - a[0], yy, a[1] - (.5 if i == 0 else 0)), (-1.5 + a[0], yy, a[1] - (.5 if i == 0 else 0)), (-1.5 + a[0], yy, b[1]), (-1.5 - a[0], yy, b[1])]; g.poly(q if s > 0 else q[::-1], WALL)
        for i in range(n):
            a, b = pts[2 * i], pts[2 * i + 1]; nx = pts[2 * i + 2][0] if i < n - 1 else 0
            for sx in (-1, 1):
                g.box((-1.5 + sx * (a[0] + nx) / 2, y, b[1] + .05), (a[0] - nx + .12, .46, .13), TR); q = [(-1.5 + sx * a[0], y - .16, a[1] - (.1 if i else .5)), (-1.5 + sx * a[0], y + .16, a[1] - (.1 if i else .5)), (-1.5 + sx * a[0], y + .16, b[1]), (-1.5 + sx * a[0], y - .16, b[1])]; g.poly(q if sx > 0 else q[::-1], shadeof(WALL, .9))
        z = pts[0][1] - .5; g.poly([(-1.5 - pts[0][0], y + .16, z), (-1.5 + pts[0][0], y + .16, z), (-1.5 + pts[0][0], y - .16, z), (-1.5 - pts[0][0], y - .16, z)], shadeof(WALL, .7))
        g.lathe([(.14, 0), (.16, .05), (.07, .12), (.2, .3), (.16, .44), (0, .5)], (-1.5, y, H - .15 + 3.45 + .1), col=TR, seg=9)
    F = -D / 2
    for x in (-2.4, -.6):
        with g.at((x, F - .02, .5)), glow.at((x, F - .02, .5)): sash(g, glow, .95, 1.45, TR, curtain=CORAL if x < -1 else None, box=MUSTARD if x < -1 else None, hood=TR)
    with g.at((-1.5, F - .22, H + .45)), glow.at((-1.5, F - .22, H + .45)): sash(g, glow, .85, 1.2, TR, arch=1, curtain=TEAL, t=.12)
    with g.at((-1.5, F - .22, H + 2.3)), glow.at((-1.5, F - .22, H + 2.3)): c = circle(.24, 10); frame(g, c, .09, .1, TR); pane(g, glow, c)
    # the flat roof next door, with company
    X, w2, h2 = 2.15, 3.2, 2.35
    g.box((X, .1, (h2 + LIP) / 2), (w2, D - .3, h2 - LIP), hexc("E9A58F"), skip="-z"); g.box((X, .1, h2 + .03), (w2 - .1, D - .5, .05), hexc("7F7A98"))
    for p, s in (((X, F + .2, h2 + .12), (w2 + .2, .24, .34)), ((X + w2 / 2, .1, h2 + .12), (.24, D - .1, .34)), ((X, -F, h2 + .12), (w2 + .2, .24, .34))): g.box(p, s, TR, b=.05)
    for x in (1.4, 2.85):
        with g.at((x, F + .23, .45)), glow.at((x, F + .23, .45)): sash(g, glow, .9, 1.3, TEAL, curtain=MUSTARD if x < 2 else CORAL, hood=TEAL, warm=.05)
    for x, c, yaw in ((1.35, CORAL, 12), (3.0, TEAL, -14)):  # deckchairs' stout cousins
        with g.at((x, -1.35, h2 + .05), (0, 0, yaw)):
            g.box((0, 0, .34), (.5, .48, .07), c, b=.02); g.box((0, .24, .68), (.5, .07, .62), c, (-10, 0, 0), b=.02)
            for sx in (-1, 1): g.box((sx * .2, -.18, .16), (.06, .06, .34), WOOD_DARK); g.box((sx * .2, .2, .16), (.06, .06, .34), WOOD_DARK)
    person(g, (1.35, -1.42, h2 + .42), 12, CORAL, SKINS[0], HAIRS[3], "bun", 1.0, 40, ("hip", "eyes"), sit=True)
    s = person(g, (2.3, -1.75, h2 + .05), -6, MUSTARD, SKINS[3], hat="sou", look=30, arms=("down", "up"), wave=wave)
    with g.at((2.15, -.75, h2 + .05)): g.lathe([(.28, 0), (.3, .03), (.05, .06), (.05, .4), (.34, .42), (.34, .46)], col=[WOOD] * 5, seg=12); g.lathe([(.1, .46), (.13, .5), (.12, .62), (.05, .68), (.03, .72), (0, .74)], (.05, 0, 0), col=RED, seg=10); g.tube([(.16, 0, .55), (.25, 0, .6), (.29, 0, .67)], .025, RED, seg=5); g.tube([(-.02, 0, .67), (.05, 0, .82), (.12, 0, .67)], .014, IRON, seg=5); g.lathe([(.04, .46), (.055, .56), (.04, .56)], (-.16, -.08, 0), col=CREAM, seg=8)
    trombone(g, (3.35, -.5, h2 + .95), (-58, 10, 30), 1.0)
    stack(g, (2.6, 1.5, h2), 1.3, .75, 1.5, [("plain", TERRACOTTA), ("tall", TERRACOTTA), ("crown", hexc("E8C98F"))], BRICKS); aerial(g, (3.35, 1.9, h2), 2.5, 50, 4)
    downpipe(g, .68, F + .1, h2)
    return dict(parts={"body": [g], "glow_0": [glow], "wave_0": [wave]}, bend=wonky(.03, .06, .04, -2, 5), origins={"wave_0": s}, budget=6000)


# ---- chimneys -------------------------------------------------------------------------------------------------------
def chimney_0(name):
    """The big shared stack of a vanished house: six mismatched pots in a row."""
    g = Geo(); stack(g, (0, 0, 0), 2.6, .85, 2.3, [("plain", TERRACOTTA), ("tall", hexc("E8C98F")), ("crown", TERRA_DEEP), ("squat", TERRACOTTA, IRON), ("tall", TERRACOTTA), ("plain", hexc("D9946A"))], BRICKS, seg=10); aerial(g, (-1.2, .5, 1.6), 2.2, 15)
    return dict(parts={"body": [g, pigeon_at((.95, -.36, 2.62), 160, .9)]}, bend=wonky(.05, .03, .03, 4, 1, 4), budget=2100)


def chimney_1(name):
    """Tall, thin and twisted like barley sugar."""
    g = Geo(); g.box((0, 0, .1), (1.3, 1.3, 1.4), BRICKS[1]); brick_block(g, 1.32, 1.32, LIP, .75, BRICKS); g.box((0, 0, .82), (1.5, 1.5, .18), hexc("E8C98F"), b=.04); n, pts, f, c = 18, [], [], []
    for j in range(n + 1):
        z = .9 + j * .155; a = j * .2
        for k in range(16): r = .42 + .075 * math.cos(k * math.pi / 2); pts.append((r * math.cos(k * math.pi / 8 + a), r * math.sin(k * math.pi / 8 + a), z))
    for j in range(n):
        for k in range(16): p, q = j * 16 + k, j * 16 + (k + 1) % 16; f.append((p, q, q + 16, p + 16)); c.append(vary(hexc("D98A63") if k % 8 < 3 else BRICKS[(j + k) % 2 * 3], .06))
    g.add(pts, f, c); z = .9 + n * .155
    for dz, r, h in ((0, .58, .14), (.14, .7, .16), (.3, .6, .1)): g.lathe([(.3, dz), (r - .03, dz), (r, dz + .03), (r, dz + h - .03), (r - .03, dz + h)], (0, 0, z), col=hexc("E8C98F") if dz != .14 else BRICKS[2], seg=12)
    pot(g, "crown", (0, 0, z + .38), TERRACOTTA, 12, (3, 5, 0), 1.5)
    return dict(parts={"body": [g]}, bend=wonky(-.05, .1, .02, 0, 3, 4), budget=1500)


def chimney_2(name):
    """Squat pair with a plank between, some socks and a nest."""
    g = Geo(); straw = [hexc(h) for h in ("D9AE4A", "B98A3C", "E7C56B")]
    stack(g, (-.75, 0, 0), .85, .85, 1.3, [("squat", TERRACOTTA), ("plain", TERRACOTTA)], BRICKS, seg=10); stack(g, (.8, .1, 0), .8, .8, 1.9, [("tall", hexc("E8C98F"), IRON)], BRICKS[::-1], seg=10)
    for i in range(16): a = i * 2.4; r = .2 + .05 * (i % 3); g.tube([(-.95 + r * math.cos(a), .0 + r * math.sin(a), 2.03 + .03 * (i % 4)), (-.95 + r * math.cos(a + 1.3), r * math.sin(a + 1.3), 2.07 + .03 * ((i * 3) % 4))], .025, vary(random.choice(straw)), seg=4)
    g.tube([(-.35, 0, 1.15), (.4, .08, 1.0)], .03, IRON, seg=5)
    return dict(parts={"body": [g, pigeon_at((-.95, 0, 2.05), -30, .95)]}, bend=wonky(.02, .06, .04, 3, 6, 3), budget=1900)


def chimney_3(name):
    """Crooked rendered stack with a patch of bare brick, a ladder, a tin cowl that turns its back on the wind."""
    g = Geo(); PL = hexc("E7D3B4"); g.box((0, 0, 1.2), (1.2, 1.0, 3.6), PL, b=.05, taper=(.8, .85))
    for rot, y in ((0, .47), (90, .56)):
        with g.at((0, 0, .7), (0, 0, rot)):
            with g.at((.05, -y, 0), (-2, 0, 0)): brick_panel(g, .8, 1.1, BRICKS, keep=.72, y=-.03, bw=.28, bh=.15)
    g.box((0, 0, 3.06), (1.2, 1.1, .16), hexc("C97058"), b=.04); g.box((0, 0, 3.22), (1.36, 1.26, .16), PL, b=.04); pot(g, "tall", (-.28, 0, 3.3), TERRACOTTA, 10, (0, -5, 0), 1.2); pot(g, "plain", (.28, .02, 3.3), hexc("D9946A"), 10, (3, 6, 0), 1.25)
    with g.at((-.28, 0, 4.48), (0, -5, 20)): g.tube([(0, 0, 0), (0, 0, .22), (0, -.08, .38), (0, -.3, .42)], .12, hexc("8D97AA"), seg=9, steps=2, radii=[.11, .12, .14, .17]); g.box((0, .22, .42), (.025, .34, .26), CORAL)
    with g.at((.2, -.62, 0), (-4, 0, 0)):
        for sx in (-1, 1): g.box((sx * .2, 0, 1.2), (.06, .06, 3.4), WOOD, b=.015)
        for i in range(9): g.box((0, 0, -.2 + i * .36), (.4, .045, .045), WOOD_PALE)
    return dict(parts={"body": [g]}, bend=wonky(.07, .05, .04, 4, 2, 4), budget=900)


# ---- street furniture -----------------------------------------------------------------------------------------------
def pigeon_at(loc, yaw=0, k=1.0, target=420):
    """Round, grey, sure of itself."""
    G1, G2, G3 = hexc("8F9BB8"), hexc("6B7699"), hexc("5FA08F")
    p = [ball((0, .02, .17), (.115, .155, .12), (14, 0, 0), G1, 3), ball((0, -.09, .22), (.085, .08, .1), color=G3, sub=3), ball((0, -.11, .335), (.066, .07, .064), color=G2, sub=3), box((0, .2, .12), (.085, .2, .035), (16, 0, 0), G2, .012)]
    p += [ball((s * .1, .05, .185), (.03, .135, .075), (18, 0, s * -8), hexc("B4BDD6"), 2) for s in (-1, 1)]; o = smooth_union(p, .0105, relax=2, target=target - 100); bits = [o, lathe([(.018, 0), (.013, .03), (0, .055)], (0, -.168, .33), (100, 0, 0), hexc("F2C9A0"), 6)]
    for s in (-1, 1): bits += [ball((s * .052, -.14, .355), .012, color=hexc("F08A3C"), sub=1), tube([(s * .04, .0, .08), (s * .04, -.01, 0), (s * .04, -.05, 0)], .01, CORAL, seg=4)]
    return move(join(bits), loc, (0, 0, yaw), k)


def lamppost(name):
    """The street lamp, curtseying. Iron in deep teal, brass collar, a basket of geraniums on one arm."""
    g, glow = Geo(), Geo(); C, C2 = hexc("27505C"), hexc("3A7076")
    g.lathe([(.26, LIP), (.26, .1), (.2, .16), (.17, .34), (.2, .4), (.11, .5), (.085, 1.0), (.1, 1.06), (.075, 1.12), (.06, 2.9), (.1, 2.96), (.1, 3.02), (.06, 3.08), (.07, 3.2), (.16, 3.28)], col=[C, C, C2, C, BRASS, C, C, BRASS, C, C, BRASS, BRASS, C, C2], seg=12)
    g.tube([(-.55, 0, 2.72), (0, 0, 2.78), (.62, 0, 2.72)], .028, C2, seg=6, steps=2); g.ball((-.57, 0, 2.72), .05, BRASS, sub=1); g.tube([(.1, 0, 2.2), (.35, 0, 2.35), (.4, 0, 2.6), (.28, 0, 2.66)], .022, C2, seg=5, steps=3); g.tube([(.6, 0, 2.7), (.6, 0, 2.48)], .012, BRASS, seg=4)
    g.lathe([(.05, 2.16), (.17, 2.24), (.23, 2.4), (.2, 2.42)], (.6, 0, 0), col=WOOD, seg=9)
    for i in range(9): a = i * 2.4; r = .07 + .02 * i; g.ball((.6 + r * math.cos(a), r * math.sin(a), 2.46 - .012 * i), (.08, .08, .065), vary(LEAF, .16), sub=1); g.ball((.6 + r * 1.1 * math.cos(a + .6), r * 1.1 * math.sin(a + .6), 2.52 - .014 * i), .045, random.choice([CORAL, RED, hexc("F08AA0")]), sub=1)
    # lantern: six-sided glass, wider at the top, under a little copper hat
    glow.lathe([(.145, 3.31), (.245, 3.8)], col=[AMBER_TOP], seg=6); glow.c = [[AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP] if len(c) == 4 else c for c in glow.c]
    for k in range(6): a = 2 * math.pi * k / 6; g.board((.15 * math.cos(a), .15 * math.sin(a), 3.28), (.255 * math.cos(a), .255 * math.sin(a), 3.83), .034, .034, C, up=(-math.sin(a), math.cos(a), 0))
    g.lathe([(.16, 3.26), (.175, 3.3), (.15, 3.33)], col=BRASS, seg=6, cap=False); g.lathe([(.24, 3.78), (.3, 3.82), (.3, 3.87), (.2, 4.0), (.1, 4.07), (.1, 4.13), (.14, 4.15), (.05, 4.24), (.06, 4.3), (.02, 4.36), (0, 4.46)], col=[C, C, COPPER, COPPER, C, C, C, BRASS, BRASS, BRASS], seg=12)
    return dict(parts={"body": [g], "glow_0": [glow]}, bend=wonky(.035, .07, 0, 0, 2, 4.4), budget=1700)




def longjohns(col=hexc("E2574C")):
    """Hung by the shoulders, legs kicking."""
    s = [(-.34, 0, 0), (-.12, -.02), (0, -.07), (.12, -.02), (.34, 0, 0), (.62, -.42), (.5, -.5), (.31, -.26), (.29, -.75), (.34, -1.45), (.36, -1.62), (.12, -1.62), (.06, -.98), (0, -.9), (-.06, -.98), (-.12, -1.62), (-.36, -1.62), (-.34, -1.45), (-.29, -.75), (-.31, -.26), (-.5, -.5), (-.62, -.42)]
    o = garment(s, col, .09, cuts=[-.3 - i * .13 for i in range(10)], vcuts=(-.035, .035), steps=2, paint_by=lambda x, z: CREAM if z < -1.5 or (abs(x) < .035 and z > -.85) else col, shape_fn=lambda p: Vector((p.x + .10 * (p.z / 1.6) ** 2, p.y + .22 * math.sin(p.z * 2.1 + p.x * 2) * (-p.z / 1.6), p.z)))
    bits = [o] + [ball((.0, -.03 + .22 * math.sin(z * 2.1) * (-z / 1.6), z), (.028, .02, .028), color=INK, sub=1) for z in (-.2, -.42, -.64)]; return bits


def sock(cols, k=1.0, flip=1):
    s = [(-.09, 0, 0), (.09, 0, 0), (.09, -.38), (.12, -.48), (.3, -.5), (.34, -.6), (.28, -.68), (.02, -.68), (-.08, -.58), (-.09, -.4)]; zs = [-.07 - i * .075 for i in range(8)]
    o = garment(s, cols[0], .06, cuts=zs, steps=2, paint_by=lambda x, z: cols[1] if x > .2 else stripes(zs, cols)(x, z)); return [move(o, scale=(k * flip, k, k))]


def shirt(col, col2):
    s = [(-.36, 0, 0), (-.1, .0), (0, -.06), (.1, .0), (.36, 0, 0), (.68, -.5), (.52, -.58), (.33, -.3), (.35, -.95), (0, -1.02), (-.35, -.95), (-.33, -.3), (-.52, -.58), (-.68, -.5)]; xs = [-.3 + i * .1 for i in range(7)]
    return [garment(s, col, .07, cuts=(-.25, -.5, -.75), vcuts=xs, steps=2, paint_by=lambda x, z: col2 if sum(x > c for c in xs) % 2 else col, shape_fn=lambda p: Vector((p.x * (1 - .08 * p.z), p.y + .16 * math.sin(p.z * 2.6 + p.x) * -p.z, p.z)))]


def bloomers(col, dot):
    s = [(-.38, 0, 0), (.38, 0, 0), (.52, -.3), (.56, -.62), (.42, -.78), (.3, -.8), (.14, -.74), (.04, -.46), (-.04, -.46), (-.14, -.74), (-.3, -.8), (-.42, -.78), (-.56, -.62), (-.52, -.3)]
    o = garment(s, col, .16, cuts=(-.08, -.2, -.35, -.5, -.7), steps=2, paint_by=lambda x, z: CREAM if z < -.7 or z > -.08 else col, shape_fn=lambda p: Vector((p.x, (p.y - .08) * (1 + .8 * math.sin(min(1, -p.z / .8) * math.pi)) + .06 * p.z, p.z)))
    return [o] + [ball((x, -.10 - .05 * (.1 < -z < .6), z), (.055, .02, .055), color=dot, sub=1) for x, z in ((-.3, -.24), (.02, -.2), (.31, -.28), (-.38, -.5), (-.14, -.42), (.16, -.46), (.4, -.56), (-.3, -.64), (.28, -.66))]


def towel(w, h, cols, n=7):
    zs = [-h * (i + 1) / n for i in range(n - 1)]; return [garment([(-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, -h, 0), (-w / 2, -h, 0)], cols[0], .04, cuts=zs, vcuts=(-w * .3, -w * .1, w * .1, w * .3), steps=1, paint_by=stripes(zs, cols), shape_fn=lambda p: Vector((p.x, p.y + .12 * math.sin(p.z * 3 + p.x * 1.5) * min(1, -p.z * 1.5), p.z + .02 * math.sin(p.x * 9))))]


def line_parts(a, b, sag, items, rope=hexc("E9DCC0")):
    """A sagging line from a to b, garments pegged along it. items: (t, pieces). Returns line pieces, cloth parts, origins."""
    a, b = Vector(a), Vector(b); at = lambda t: a.lerp(b, t) + Vector((0, 0, -sag * 4 * t * (1 - t))); g = Geo(); g.tube([at(i / 14) for i in range(15)], .018, rope, seg=5); parts, origins = {}, {}
    for i, (t, pieces) in enumerate(items):
        p = at(t); d = at(min(1, t + .04)) - at(max(0, t - .04)); tilt = -math.degrees(math.atan2(d.z, math.hypot(d.x, d.y))); yaw = math.degrees(math.atan2(d.y, d.x))
        xs = [v.co.x for o in pieces for v in o.data.vertices if v.co.z > -.03]; pieces = [move(o, p, (0, tilt, yaw)) for o in pieces]; parts[f"cloth_{i}"] = pieces; origins[f"cloth_{i}"] = p
        for x in (min(xs) * .75, max(xs) * .75): q = p + d.normalized() * x; g.box(q + Vector((0, -.02, .0)), (.035, .07, .13), WOOD_PALE, (0, 0, yaw))
    return g, parts, origins


def washing_0(name):
    """Strung between two poles: the long johns, odd socks and Mrs Plum's best bloomers."""
    items = [(.14, sock([hexc("F4EBDD"), TEAL])), (.2, sock([MUSTARD, hexc("7C5AA0")], .9)), (.36, longjohns()), (.555, shirt(hexc("F4EBDD"), SKYBLUE)), (.74, bloomers(hexc("F2B6C0"), RED)), (.88, sock([CORAL, CREAM], 1.05, -1))]
    g, parts, origins = line_parts((-3.6, 0, 3.15), (3.6, 0, 3.0), .42, items)
    for s, h in ((-1, 3.25), (1, 3.1)):
        with g.at((s * 3.62, 0, 0), (0, s * 4, 0)): g.lathe([(.09, LIP), (.075, 1.5), (.06, h)], col=WOOD, seg=8); g.box((0, 0, h - .1), (.1, .9, .09), WOOD_DARK, b=.02); g.lathe([(.03, h), (.08, h), (.09, h + .05), (0, h + .15)], col=CORAL, seg=8); g.tube([(0, 0, h - .15), (s * .6, .1, .6), (s * .9, .15, LIP)], .014, hexc("E9DCC0"), seg=4)
    return dict(parts={"body": [g], **parts}, origins=origins, budget=2200)


def washing_1(name):
    """Between two chimneys: sheets, a striped towel, a tiny jumper and the postman's other trousers."""
    tr = [(-.26, 0, 0), (.26, 0, 0), (.3, -.4), (.36, -1.15), (.1, -1.15), (.02, -.45), (-.02, -.45), (-.1, -1.15), (-.36, -1.15), (-.3, -.4)]
    trousers = [garment(tr, NAVY, .1, cuts=(-.09, -.3, -.5, -.7, -.9), steps=2, paint_by=lambda x, z: CORAL if z > -.09 else (hexc("3E5490") if x > 0 else NAVY), shape_fn=lambda p: Vector((p.x, p.y + .14 * math.sin(p.z * 2.4) * -p.z, p.z)))]; q = garment([(-.1, 0, 0), (.1, 0, 0), (.1, -.22, 0), (-.1, -.22, 0)], MUSTARD, .03, steps=1); trousers.append(move(q, (.22, -.04, -.62), (0, 8, 0)))
    items = [(.15, towel(.95, 1.3, [CREAM, CORAL])), (.31, [move(o, scale=.62) for o in shirt(MUSTARD, hexc("E58B3A"))]), (.5, towel(1.5, 1.5, [hexc("DCE7F2"), hexc("C5D6EC")], 4)), (.72, trousers), (.83, sock([RED, CREAM])), (.89, sock([SKYBLUE, NAVY], .85, -1))]
    g, parts, origins = line_parts((-3.45, 0, 2.95), (3.4, 0, 3.15), .38, items)
    stack(g, (-4, 0, 0), .95, .8, 2.75, [("plain", TERRACOTTA), ("crown", hexc("E8C98F"))], BRICKS); stack(g, (4, 0, 0), .9, .8, 2.95, [("tall", TERRACOTTA)], BRICKS[::-1])
    for x, z in ((-3.48, 2.95), (3.45, 3.15)): g.box((x, 0, z), (.12, .1, .1), IRON, b=.02)
    return dict(parts={"body": [g], **parts}, origins=origins, budget=2800)


def bunting(name):
    """Six metres of swag, bows at the ends; the whole string swings as one cloth around its ends."""
    g, knots, sag = Geo(), Geo(), .75; at = lambda t: Vector(((t - .5) * 6, 0, -sag * 4 * t * (1 - t))); g.tube([at(i / 18) for i in range(19)], .02, CREAM, seg=5); cols = [CORAL, MUSTARD, TEAL, hexc("F4EBDD"), hexc("E77FB0"), hexc("7C6AB8")]; n = 14; flags = []
    for i in range(n):
        t = (i + .6) / (n + .2); p = at(t); d = at(t + .01) - at(t - .01); c = cols[i % 6]; c2 = CREAM if c != cols[3] else CORAL; kind = i % 3; zs = [-.1, -.2, -.3]
        by = (lambda x, z, c=c, c2=c2: c2 if -.2 < z < -.1 or -.4 < z < -.3 else c) if kind == 0 else (lambda x, z, c=c, c2=c2: c2 if z > -.05 else c); o = garment([(-.17, 0, 0), (.17, 0, 0), (0, -.46, 0)], c, .02, cuts=zs if kind == 0 else (-.05, -.25), steps=1, paint_by=by, shape_fn=lambda p, i=i: Vector((p.x, p.y + .05 * math.sin(i * 1.9) * p.z * 2, p.z)))
        bits = [o] + ([ball((x, -.005, z), (.032, .012, .032), color=c2, sub=1) for x, z in ((-.07, -.13), (.07, -.13), (0, -.26))] if kind == 1 else []); flags += [move(b, p + Vector((0, 0, .025)), (0, -math.degrees(math.atan2(d.z, d.x)), rnd(-8, 8))) for b in bits]
    for s in (-1, 1):
        for a in (-1, 1): knots.tube([(s * 3, 0, 0), (s * 3 + a * .16, -.03, .1), (s * 3 + a * .2, -.02, -.02), (s * 3, 0, 0)], .03, CORAL, seg=5, steps=3); knots.tube([(s * 3, 0, 0), (s * 3 + a * .06, -.03, -.16), (s * 3 + a * .12, -.02, -.3)], .022, CORAL, seg=5)
        knots.ball((s * 3, -.02, 0), .05, MUSTARD, sub=1)
    return dict(parts={"body": [knots], "cloth_0": [g, *flags]}, wet=False, budget=1500)


# ---- things adrift --------------------------------------------------------------------------------------------------
def hull(g, L, B, H, outer, inner, stations=12, strakes=5, rocker=.18, stern=.62):
    """Clinker hull along Y, bow at -Y, keel lowest at z = 0. outer: one colour per strake, keel first."""
    def P(t, s):  # t bow..stern, s keel..gunwale
        b = B / 2 * (1 - (1 - min(1, t / .55)) ** 2.2) ** .8 if t < .55 else B / 2 * (1 - (1 - stern) * ((t - .55) / .45) ** 1.8)
        keel = rocker * (abs(t - .5) * 2) ** 2.4; top = H + .20 * (1 - t) ** 3 * H * 2 + .05 * t; w = math.sin(s * math.pi / 2) ** .62; return Vector((b * w, (t - .5) * L, keel + (top - keel) * (1 - math.cos(s * math.pi / 2)) ** .9))
    for side in (-1, 1):
        def Q(t, s, o=0): p = P(t, s); n = Vector((.75 * s + .2, 0, -.6 * (1 - s) - .1)); p = p + n * o; return Vector((p.x * side, p.y, p.z))
        for k in range(strakes):
            a, b = k / strakes, (k + 1) / strakes; ring = [[Q(i / stations, a, .035), Q(i / stations, b, .012), Q(i / stations, a, .0)] for i in range(stations + 1)]; pts = [p for r in ring for p in r]; fs, cs = [], []; c = outer[k % len(outer)]
            for i in range(stations):
                j = i * 3; q = [(j + 1, j + 4, j + 3, j), (j, j + 3, j + 5, j + 2)]
                for f, cc in zip(q, (vary(c, .03), shadeof(c, .6))): fs.append(f if side < 0 else f[::-1]); cs.append(cc)
            g.add(pts, fs, cs)
        pts = [Q(i / stations, s / 4, -.03) for i in range(stations + 1) for s in range(5)]; fs = [(i * 5 + s, i * 5 + s + 1, i * 5 + s + 6, i * 5 + s + 5) for i in range(stations) for s in range(4)]; g.add(pts, fs if side > 0 else [f[::-1] for f in fs], inner)
        g.tube([Q(i / stations, 1, .02) + Vector((0, 0, .01)) for i in range(stations + 1)], .035, WOOD, seg=6)
    tr = [P(1, s / 5) for s in range(6)]; shape = [Vector((p.x, p.y, p.z)) for p in tr] + [Vector((-p.x, p.y, p.z)) for p in reversed(tr[1:])]; g.poly(shape[::-1], outer[-1]); g.poly([p + Vector((0, -.05, 0)) for p in shape], inner)
    g.tube([P(0, s / 5) + Vector((0, -.03, 0)) for s in range(6)] + [P(0, 1) + Vector((0, -.06, .14))], .045, WOOD, seg=6); return P


def boat_row(name):
    """A rowing boat, bow to the front, with a cushion, a lantern and somebody's shopping."""
    g, glow = Geo(), Geo(); WT = [hexc("3C6E8F"), hexc("F4EBDD"), CORAL, hexc("F4EBDD"), CORAL]
    with g.at((0, 0, -.22)):
        P = hull(g, 3.4, 1.45, .62, [TEAL, TEAL, hexc("F4EBDD"), hexc("F4EBDD"), CORAL], WOOD_PALE)
        for t, z, b in ((.3, .42, .5), (.56, .4, .61), (.86, .46, .5)): g.box((0, (t - .5) * 3.4, z), (b * 2, .3, .05), WOOD, b=.015)
        for k in range(5): g.box((0, -1.0 + k * .48, .13 + (.06 if k in (0, 4) else 0)), (.6, .3, .03), vary(WOOD_PALE))
        for s in (-1, 1):
            x = P(.45, 1).x * s; g.lathe([(.03, 0), (.03, .1)], (x, -.16, .64), col=BRASS, seg=6); g.tube([(x * .35, .5, .66), (x, -.16, .74), (x * 1.9, -1.25, .42 if s > 0 else .62)], .028, WOOD_PALE, seg=6); e = Vector((x * 1.9, -1.25, .42 if s > 0 else .62)); d = (e - Vector((x, -.16, .74))).normalized(); g.board(e, e + d * .62, .17, .03, CORAL, bev=.01)
        g.box((0, .22, .47), (.44, .3, .1), MUSTARD, b=.04); g.take(move(garment([(-.16, 0), (.16, 0), (.2, .3), (-.2, .3)], hexc("E7D3B4"), .2, cuts=(.2,), steps=1), (.1, 1.15, .5))); g.tube([(0, 1.25, .75), (.08, 1.3, 1.02), (.2, 1.28, 1.1)], .045, hexc("D9A86C"), seg=6); g.ball((.2, 1.2, .84), (.1, .08, .1), LEAF, sub=1)
        g.tube([(0, -1.75, .95), (0, -1.9, 1.35), (0, -2.1, 1.38)], .022, IRON, seg=5, steps=2)
        with g.at((0, -2.1, 1.02)): g.lathe([(.1, 0), (.11, .03), (.07, .05)], col=BRASS, seg=8); g.lathe([(.11, .22), (.09, .28), (.03, .33), (.03, .36)], col=BRASS, seg=8)
    glow.lathe([(.07, 0), (.095, .08), (.07, .18)], (0, -2.1, 1.07 - .22), col=[AMBER_LOW, AMBER_TOP], seg=8)
    return dict(parts={"body": [g], "glow_0": [glow]}, wet=False, budget=1900)


def tub(g, outer, inner=hexc("FFF8EC"), feet=BRASS, L=1.8, W=.86, H=.62, taps=True):
    """Roll-top bath along Y, tap end at +Y, standing on its claws at z = 0."""
    n = 18; pts, fs, cs = [], [], []; rows = [(.18, .62, outer), (.26, .84, outer), (.42, .97, outer), (H + .1, 1.02, outer), (H + .15, 1.1, inner), (H + .2, 1.07, inner), (H + .2, .99, inner), (H + .1, .93, inner), (.36, .86, inner), (.28, .6, inner)]
    for z, k, c in rows:
        for i in range(n): a = 2 * math.pi * i / n; sy = math.sin(a); rise = .16 * max(0, -sy) ** 2 * (z / (H + .2)) ** 2; pts.append((W / 2 * k * math.copysign(abs(math.cos(a)) ** .75, math.cos(a)), L / 2 * (k * .9 + .1 * (z / (H + .2))) * math.copysign(abs(sy) ** .85, sy), z + rise))
    for j in range(len(rows) - 1):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; fs.append((a, b, b + n, a + n)); cs.append(rows[j + 1][2] if rows[j][2] == outer and rows[j + 1][2] == inner else rows[j][2])
    fs += [tuple(reversed(range(n))), tuple((len(rows) - 1) * n + i for i in range(n))]; cs += [outer, inner]; g.add(pts, fs, cs)
    for sx in (-1, 1):
        for y in (-.5, .5): g.tube([(sx * W * .3, y, .3), (sx * W * .44, y * 1.12, .24), (sx * W * .45, y * 1.2, .1), (sx * W * .46, y * 1.28, .03)], .05, feet, seg=6, radii=[.06, .07, .045, .04]); g.ball((sx * W * .47, y * 1.32, .04), (.06, .075, .045), feet, sub=1)
    if taps:
        for sx in (-1, 1): g.lathe([(.035, 0), (.03, .16), (.05, .17), (.02, .22)], (sx * .13, L / 2 - .02, H + .16), col=BRASS, seg=7); [g.box((sx * .13, L / 2 - .02, H + .36), s, BRASS, b=.012) for s in ((.15, .035, .035), (.035, .15, .035))]
        g.tube([(0, L / 2 - .02, H + .16), (0, L / 2 - .02, H + .42), (0, L / 2 - .16, H + .5), (0, L / 2 - .28, H + .4)], .032, BRASS, seg=7, steps=2)


def bathtub(name):
    """Somebody has gone to sea in it: broom for a mast, best towel for a sail."""
    g = Geo()
    with g.at((0, 0, -.26), (0, 0, 0)):
        tub(g, hexc("E9796A")); g.lathe([(.034, .3), (.028, 2.5)], (0, -.12, 0), col=WOOD_PALE, seg=7); g.box((0, -.12, 2.54), (.5, .13, .1), WOOD, b=.03)
        for i in range(9): g.add([(-.24 + i * .053, -.17, 2.58), (-.185 + i * .053, -.17, 2.58), (-.21 + i * .062, -.2 - .02 * (i % 2), 2.84 + .04 * (i % 3)), (-.24 + i * .053, -.07, 2.58), (-.185 + i * .053, -.07, 2.58)], [(0, 1, 2), (1, 4, 2), (4, 3, 2), (3, 0, 2)], vary(hexc("E7C56B"), .1))
        g.tube([(-.62, -.14, 2.3), (.62, -.14, 2.26)], .022, WOOD, seg=6); g.tube([(0, -.12, 2.5), (0, .85, .9)], .01, CREAM, seg=4); g.box((.3, .3, .86), (.3, .12, .05), WOOD_PALE); g.ball((.3, .3, .91), (.07, .05, .035), hexc("F2B6C0"), sub=1)
        foam = smooth_union([ball((.09 * math.sqrt(i) * math.cos(i * 2.4) * .9, .09 * math.sqrt(i) * math.sin(i * 2.4) * 1.9, .7 + .04 * (i % 3)), rnd(.11, .16), sub=2) for i in range(13)], .035, relax=2, target=300); g.take(paint_soft(foam, lambda co, n, c: mix(hexc("CDBBE6"), hexc("FFFFFF"), n.z * .5 + .55)))
    sail = towel(1.15, 1.35, [CREAM, TEAL], 8)[0]
    for v in sail.data.vertices: v.co.y -= .22 * math.sin(math.pi * min(1, -v.co.z / 1.35)) * math.cos(v.co.x * 2)
    move(sail, (0, -.15, 2.01)); return dict(parts={"body": [g], "cloth_0": [sail]}, origins={"cloth_0": (0, -.15, 2.02)}, wet=False, budget=1700)


def phonebox_top(name):
    """The top of a teal telephone kiosk with a scalloped crown and a brass ear trumpet for a finial. The light still comes on."""
    g, glow = Geo(), Geo(); C, C2 = hexc("1F8A8C"), hexc("2FA6A0"); w = 1.0
    for rot in (0, 90, 180, 270):
        with g.at((0, 0, 0), (0, 0, rot)), glow.at((0, 0, 0), (0, 0, rot)):
            y = -w / 2; sh = [(x, z - .6) for x, z in outline(.7, 1.75, .35)]
            with g.at((0, y, 0)), glow.at((0, y, 0)):
                frame(g, sh, .13, .05, C, back=.08); glow.poly([(x, -.002, z) for x, z in sh], [mix(AMBER_LOW, AMBER_TOP, (z + .6) / 1.75) for _, z in sh])
                for x in (-.13, .13): g.box((x, .01, .2), (.035, .05, 1.65), C2, skip="+y-z+z")
                for z in (-.2, .14, .48, .82): g.box((0, .01, z), (.7, .05, .035), C2, skip="+y-x+x")
                g.poly([(-.49, -.0, 1.15), (.49, -.0, 1.15), (.49, 0, 1.5), (-.49, 0, 1.5)], C); g.box((0, -.03, 1.36), (.84, .07, .2), CREAM, b=.025); g.tube([(-.16, -.09, 1.33), (-.08, -.09, 1.4), (.08, -.09, 1.4), (.16, -.09, 1.33)], .03, C, seg=6); [g.ball((s * .17, -.09, 1.32), (.045, .03, .04), C, sub=1) for s in (-1, 1)]
                for k in range(5): g.lathe([(.11, 0), (.11, .06)], ((k - 2) * .225, -.09, 1.54), (90, 0, 0), C2, 9)
            g.box((w / 2 - .02, -w / 2 + .02, .45), (.16, .16, 2.1), C, b=.04)
    g.box((0, 0, 1.6), (1.28, 1.28, .12), C, b=.04); g.lathe([(.66, 0), (.62, .12), (.5, .24), (.3, .36), (.16, .42), (.18, .48), (.12, .54), (.1, .62)], (0, 0, 1.66), col=[C2, C2, C2, C2, BRASS, BRASS, BRASS], seg=16)
    g.tube([(0, 0, 2.24), (0, 0, 2.42), (0, -.08, 2.56), (0, -.24, 2.6)], .04, BRASS, seg=8, steps=2, radii=[.04, .045, .06, .08]); g.lathe([(.07, 0), (.1, .06), (.17, .12), (.22, .13), (.21, .15), (.12, .11), (0, .03)], (0, -.22, 2.6), (90, 0, 0), [BRASS, BRASS, BRASS, BRASS, shadeof(BRASS, .85), shadeof(BRASS, .5)], 12)
    return dict(parts={"body": [g, pigeon_at((.36, .3, 1.83), -50, .9, 300)], "glow_0": [glow]}, bend=wonky(.07, 0, 0, 5, 0, 3), budget=2500)


def postbox_top(name):
    """A pillar box up to its collection times, with one last letter stuck in its mouth."""
    g = Geo(); R = hexc("D9413B")
    g.lathe([(.36, LIP), (.36, .52), (.4, .55), (.4, .62), (.37, .65), (.37, .7), (.46, .74), (.47, .82), (.4, .92), (.22, 1.02), (.1, 1.05), (.1, 1.1), (.14, 1.15), (.1, 1.22), (0, 1.25)], col=[R, R, hexc("F2C14E"), R, R, R, R, shadeof(R, 1.12), shadeof(R, 1.15), R, hexc("F2C14E"), hexc("F2C14E"), hexc("F2C14E"), hexc("F2C14E")], seg=20)
    g.box((0, -.35, .36), (.4, .08, .13), shadeof(R, .82), b=.02); g.box((0, -.395, .36), (.32, .02, .05), SOOT); g.box((.03, -.47, .365), (.24, .24, .015), CREAM, (14, 4, 6)); g.box((.1, -.54, .36), (.05, .05, .02), CORAL, (14, 4, 6)); g.box((0, -.365, .08), (.24, .03, .26), CREAM, b=.01)
    for k in range(3): g.box((0, -.385, .15 - k * .06), (.17, .01, .018), INK)
    for k in range(10): a = k * math.pi / 5; g.box((.465 * math.cos(a), .465 * math.sin(a), .78), (.02, .07, .07), hexc("F2C14E"), (0, 0, math.degrees(a)), b=.01)
    return dict(parts={"body": [g, pigeon_at((-.02, .08, 1.2), 20, .85, 300)]}, bend=wonky(-.09, 0, 0, 0, 0, 1.5), budget=1600)


def bus_top(name):
    """The upper deck of a mustard double-decker, nose down in the flood with the lights on and a garden starting on its roof."""
    g, glow = Geo(), Geo(); C, CR = hexc("EDB033"), hexc("FFF0D2"); L, W = 8.6, 2.5
    S = [(-1, -.9), (-1, .0), (-1, .62), (-.97, .78), (-.86, .93), (-.62, 1.03), (-.3, 1.07), (0, 1.08), (.3, 1.07), (.62, 1.03), (.86, .93), (.97, .78), (1, .62), (1, .0), (1, -.9)]  # rounded roof section
    ys = [(-L / 2, .80, -.10), (-L / 2 + .12, .91, -.03), (-L / 2 + .45, 1, 0), (-L / 4, 1, .02), (0, 1, .03), (L / 4, 1, .02), (L / 2 - .45, 1, 0), (L / 2 - .12, .93, -.03), (L / 2, .84, -.08)]; n = len(S); pts = [(x * W / 2 * k, y, z + (d if z > .7 else 0)) for y, k, d in ys for x, z in S]; fs, cs = [], []
    for j in range(len(ys) - 1):
        for i in range(n - 1): a = j * n + i; fs.append((a, a + 1, a + n + 1, a + n)[::-1]); cs.append(C if i in (0, 13) else CR if i in (1, 12) else CR if i in (2, 11) else C)
    g.add(pts, [tuple(reversed(f)) for f in fs], cs); g.poly([pts[i] for i in reversed(range(n))], C); g.poly([pts[(len(ys) - 1) * n + i] for i in range(n)], C)
    for s in (-1, 1):
        for i in range(6):
            y = -L / 2 + 1.15 + i * 1.26
            with g.at((s * W / 2, y, 0), (0, 0, 90 * s)), glow.at((s * W / 2, y, 0), (0, 0, 90 * s)):
                sh = [(-.5, -.12), (.5, -.12), (.5, .42), (.42, .52), (-.42, .52), (-.5, .42)]; frame(g, sh, .06, .04, hexc("4A5266"), back=.02, b=.012); pane(g, glow, sh, i != 4 - (s > 0) * 3)
                if i in (1, 3): g.box((0, -.03, .43), (1.0, .02, .16), hexc("4A5266"))
        g.box((s * (W / 2 + .015), 0, .66), (.05, L - .9, .06), hexc("B9593F"), b=.015); g.box((s * (W / 2 + .015), 0, -.2), (.05, L - .5, .07), hexc("B9593F"), b=.015)
    for y, rot in ((-L / 2 - .0, 0), (L / 2, 180)):
        with g.at((0, y, 0), (0, 0, rot)), glow.at((0, y, 0), (0, 0, rot)):
            for x in (-.5, .5): sh = [(x - .42, -.12), (x + .42, -.12), (x + .42, .45), (x - .42, .45)]; frame(g, sh, .06, .05, hexc("4A5266"), b=.012); pane(g, glow, sh, True)
    with g.at((0, -L / 2 - .02, .74)): g.box((0, 0, .02), (1.1, .12, .3), INK, b=.04); g.lathe([(.12, 0), (.13, .02), (.02, .03)], (-.3, -.07, -.04), (90, 0, 0), MUSTARD, 10); g.tube([(.05, -.07, -.05), (.18, -.07, .06), (.3, -.07, -.03), (.44, -.07, .08)], .018, CREAM, seg=4)
    for x, y in ((-.5, 1.2), (-.2, 1.55), (.1, 1.1), (.35, 1.6), (-.1, 2.0), (.5, 2.1)): g.ball((x, y, 1.1), (rnd(.2, .34), rnd(.2, .34), .12), vary(LEAF, .16), sub=1); g.tube([(x, y, 1.1), (x + .04, y, 1.4)], .012, LEAF, seg=4); g.ball((x + .04, y, 1.42), .06, random.choice([CORAL, CREAM, MUSTARD, hexc("F08AA0")]), sub=1)
    for y in (-2.4, -.6): g.box((0, y, 1.1), (.7, .5, .1), shadeof(C, .85), b=.04)
    g.box((.55, -1.5, 1.28), (.62, .42, .34), hexc("8A4B2E"), (0, 0, 14), b=.04); g.box((.55, -1.5, 1.3), (.64, .08, .36), BRASS, (0, 0, 14)); g.tube([(.42, -1.52, 1.46), (.45, -1.53, 1.56), (.62, -1.48, 1.56), (.66, -1.47, 1.46)], .02, WOOD_DARK, seg=5)
    return dict(parts={"body": [g, cat((-.45, -1.4, 1.07), 40, hexc("E58B3A"), CREAM)], "glow_0": [glow]}, bend=lambda p: (lambda a, b: Vector((p.x * math.cos(b) - p.z * math.sin(b), p.y * math.cos(a) - p.z * math.sin(a), p.z * math.cos(a) * math.cos(b) + p.y * math.sin(a) + p.x * math.sin(b))))(math.radians(3.2), math.radians(-3)) + Vector((0, 0, .28)), budget=2700)


def weathercock(name):
    """A fat copper cockerel on an arrow, over a compass cross with a ball on every end."""
    g, v = Geo(), Geo(); g.lathe([(.22, LIP), (.2, 0), (.09, .25), (.05, .3), (.045, 2.2), (.1, 2.24), (.1, 2.32), (.04, 2.36), (.03, 2.95)], col=[IRON, IRON, IRON, IRON, IRON, BRASS, BRASS, IRON], seg=9)
    for a, c in ((0, BRASS), (90, COPPER), (180, BRASS), (270, COPPER)):
        with g.at((0, 0, 1.75), (0, 0, a)): g.tube([(0, 0, 0), (.55, 0, 0)], .025, IRON, seg=5); g.ball((.58, 0, 0), .07, c, sub=1); g.tube([(0, 0, -.3), (.18, 0, -.26), (.28, 0, -.1), (.2, 0, -.02), (.16, 0, -.1)], .016, IRON, seg=4, steps=2)
    v.tube([(-.75, 0, 2.6), (.7, 0, 2.6)], .03, BRASS, seg=6); v.add([(-.72, -.03, 2.44), (-.72, -.03, 2.76), (-1.08, -.03, 2.6), (-.72, .03, 2.44), (-.72, .03, 2.76), (-1.08, .03, 2.6)], [(0, 1, 2), (5, 4, 3), (0, 2, 5, 3), (2, 1, 4, 5), (1, 0, 3, 4)], BRASS)
    for z in (-.1, .1): v.board((.45, 0, 2.6), (.85, 0, 2.6 + z * 1.9), .03, .13, COPPER, up=(0, 1, 0))
    body = smooth_union([ball((.02, 0, 3.02), (.36, .17, .25), (0, -14, 0), COPPER, 3), ball((-.24, 0, 3.26), (.13, .11, .2), (0, 24, 0), COPPER, 2), ball((-.3, 0, 3.44), (.12, .1, .11), color=COPPER, sub=2)] + [tube([(.22, 0, 3.05), (.42 + k * .03, 0, 3.3 + k * .09), (.62 + k * .02, 0, 3.22 + k * .13), (.74 + k * .01, 0, 2.98 + k * .15)], .06, (hexc("8E4A3A"), hexc("B85C3E"), VERDIGRIS, hexc("4E9788"))[k], seg=7, steps=3, radii=[.09, .085, .07, .03]) for k in range(4)], .022, relax=2, target=620)
    bits = [body, lathe([(.045, 0), (0, .16)], (-.41, 0, 3.43), (0, -98, 0), BRASS, 7)] + [ball((-.36 + k * .075, 0, 3.565 + .02 * (k == 1)), (.05, .03, .07), color=RED, sub=1) for k in range(3)] + [ball((-.4, 0, 3.33), (.035, .03, .07), color=RED, sub=1)] + [ball((-.37, s * .09, 3.47), .022, color=INK, sub=1) for s in (-1, 1)] + [tube([(.0, s * .05, 2.82), (.0, s * .05, 2.6)], .025, BRASS, seg=5) for s in (-1, 1)] + [ball((.08, s * .15, 3.04), (.2, .05, .13), (0, -20, 0), hexc("B85C3E"), 2) for s in (-1, 1)]
    return dict(parts={"body": [g], "vane": [v, *bits]}, origins={"vane": (0, 0, 2.4)}, bend=wonky(.04, 0, 0, 0, 0, 3), budget=1700)


def sign(name, emblem):
    """A crooked post with a curly bracket; the shop sign hangs from it on two rings and swings."""
    g, s = Geo(), Geo(); P = hexc("2F4C66"); g.lathe([(.13, LIP), (.11, .2), (.075, .3), (.065, 2.85), (.11, 2.9), (.12, 3.0), (.04, 3.08), (.08, 3.18), (0, 3.28)], (.62, 0, 0), col=[P, P, P, P, BRASS, BRASS, P, BRASS], seg=9)
    g.tube([(.62, 0, 2.7), (-.62, 0, 2.7)], .035, P, seg=6); g.ball((-.65, 0, 2.7), .06, BRASS, sub=1); g.tube([(.6, 0, 2.2), (.3, 0, 2.3), (.08, 0, 2.55), (.2, 0, 2.66), (.3, 0, 2.55), (.2, 0, 2.48)], .025, P, seg=5, steps=3); g.tube([(.6, 0, 2.75), (.4, 0, 2.98), (.1, 0, 3.02), (0, 0, 2.88), (.12, 0, 2.82)], .02, P, seg=5, steps=3)
    for x in (-.42, .18): s.tube([(x + .05 * math.cos(a * math.pi / 3), 0, 2.64 + .06 * math.sin(a * math.pi / 3)) for a in range(6)], .012, BRASS, seg=4, closed=True)
    emblem(s); return dict(parts={"body": [g], "cloth_sign": [s]}, origins={"cloth_sign": (0, 0, 2.68)}, bend=wonky(-.05, .03, 0, 0, 1, 3), budget=1500)


def board_shape(s, col, rim, w=1.0, h=.84):
    """A thick painted board with a moulded rim, hanging under the rings."""
    sh = [(x - .12, z + 1.74) for x, z in [(-w * .35, 0), (w * .35, 0), (w / 2, h * .25), (w / 2, h * .72), (w * .36, h), (-w * .36, h), (-w / 2, h * .72), (-w / 2, h * .25)]]; 
    s.poly([(x, -.03, z) for x, z in sh], col); s.poly([(x, .03, z) for x, z in reversed(sh)], col); frame(s, sh, .06, .065, rim, back=.065)
    with s.at((0, 0, 0), (0, 0, 180)): frame(s, [(-x, z) for x, z in reversed(sh)], .06, .065, rim, back=0)


def sign_boot(s):
    board_shape(s, hexc("F6E3C0"), TEAL)
    for y in (-.1, .03):
        o = garment([(-.17, .3, 0), (.1, .3, 0), (.1, .02), (.13, -.08), (.3, -.12), (.37, -.22), (.34, -.31, 0), (.05, -.31, 0), (.04, -.27, 0), (-.06, -.27, 0), (-.07, -.31, 0), (-.18, -.31, 0), (-.16, -.1)], CORAL, .07, cuts=(.19, -.22), steps=2, paint_by=lambda x, z: CREAM if z > .19 else (hexc("7E2F3E") if z < -.22 else CORAL)); s.take(move(o, (-.2, y, 2.15)))


def sign_teapot(s):
    board_shape(s, TEAL, hexc("F2C14E")); C = hexc("F6E3C0"); c = Vector((-.14, 0, 2.1))
    s.lathe([(.1, -.23), (.2, -.18), (.26, -.02), (.22, .12), (.12, .18), (.14, .2), (.1, .25), (.03, .27), (.045, .31), (0, .34)], c, col=[C, C, CORAL, C, C, C, CORAL, CORAL, CORAL], seg=14); s.tube([c + Vector(p) for p in ((-.22, 0, -.08), (-.36, 0, .02), (-.38, 0, .14), (-.45, 0, .18))], .05, C, seg=7, steps=2, radii=[.07, .05, .04, .035]); s.tube([c + Vector(p) for p in ((.2, 0, .1), (.36, 0, .12), (.36, 0, -.08), (.2, 0, -.12))], .03, CORAL, seg=6, steps=3)
    for k in range(5): s.ball(c + Vector((.255 * math.sin(k * .6 - 1.2), -.255 * math.cos(k * .6 - 1.2), .0)), (.03, .03, .03), MUSTARD, sub=1)


def sign_fish(s):
    c = Vector((-.12, 0, 2.2)); B, B2 = hexc("5C93C9"), hexc("F4EBDD")
    s.take(smooth_union([ball(c, (.44, .13, .24), color=B, sub=3), ball(c + Vector((.46, 0, .12)), (.18, .04, .1), (0, -42, 0), CORAL, 2), ball(c + Vector((.46, 0, -.12)), (.18, .04, .1), (0, 42, 0), CORAL, 2), ball(c + Vector((.02, 0, .25)), (.2, .04, .12), (0, 14, 0), CORAL, 2)], .02, relax=2, target=560)); s.c = [[B2 if s.v[i].z < c.z - .07 + .05 * math.sin(s.v[i].x * 14) and s.v[i].x < c.x + .34 else k for i, k in zip(f, cs)] for f, cs in zip(s.f, s.c)]
    for y in (-1, 1): s.ball(c + Vector((-.28, y * .1, .06)), (.055, .03, .055), CREAM, sub=2); s.ball(c + Vector((-.285, y * .128, .06)), (.028, .012, .03), INK, sub=1); [s.ball(c + Vector((-.02 + k * .12, y * (.115 - .012 * k), .05 - .05 * (k % 2))), (.05, .02, .035), shadeof(B, .78), sub=1) for k in range(3)]
    for x in (-.3, .3): s.tube([(x - .12, 0, 2.6), (x * .5 - .12, 0, 2.43)], .01, BRASS, seg=4)
    s.tube([c + Vector((-.43, 0, -.02)), c + Vector((-.5, 0, -.06)), c + Vector((-.46, 0, -.12))], .016, CORAL, seg=5)


def townhall(name):
    """Mizzle town hall: a clock tower far too grand for its building, stopped at ten to four, with a copper cap."""
    g, glow, gclock = Geo(), Geo(), Geo(); ST, TR, ST2 = hexc("E0906F"), hexc("FFF0D2"), hexc("A8645C"); W, D, H = 10.5, 6, 3.6
    r = Gable(W, D, 2.7, over=.5, end=.35, sag=.12, dip=.15)
    with g.at((0, .6, H)): gable_walls(g, r, LIP - H, ST, foot=ST2); r.build(g, TILES_BLUE, rows=7, across=16, point=.3, moss=.04, barge=TR, gutter=TR)
    F = .6 - D / 2
    for p, s, c in (((0, F - .12, H - .1), (W + .5, .4, .22), TR), ((0, F - .06, H - .32), (W + .3, .3, .22), shadeof(TR, .93)), ((0, F - .06, .22), (W + .25, .3, .2), TR)): g.box(p, s, c, b=.04)
    for i in range(6): x = (-4.95, -3.75, -2.55, 2.55, 3.75, 4.95)[i]; g.box((x, F - .08, 1.75), (.3, .22, 2.9), shadeof(TR, .97), b=.03); g.box((x, F - .12, 3.12), (.44, .3, .16), TR, b=.03)
    for i, x in enumerate((-4.35, -3.15, 3.15, 4.35)):
        with g.at((x, F - .02, .62)), glow.at((x, F - .02, .62)): sash(g, glow, .72, 2.0, TR, arch=1, curtain=(None, CORAL, TEAL, None)[i], lit=i != 3, t=.1)
    for x in (-3.4, 3.4):
        with g.at((0, .6, H)), glow.at((0, .6, H)): dormer_on(g, glow, r, x, -2.1, 1.2, .85, TILES_BLUE, TR, trim=TR, round_top=True, rows=3)
    # the tower
    tw, ty, th = 3.5, -2.2, 8.6
    with g.at((0, ty, 0)):
        g.box((0, 0, (th + LIP) / 2), (tw, tw, th - LIP), ST, skip="-z"); [g.box((0, 0, z), (tw + o, tw + o, h), c, b=.05) for z, o, h, c in ((.2, .3, .3, TR), (3.55, .3, .28, TR), (5.0, .22, .2, TR), (th - .3, .36, .24, shadeof(TR, .93)), (th, .7, .36, TR))]
        for rot in (0, 90, 180, 270):
            with g.at((0, 0, 0), (0, 0, rot)), glow.at((0, ty, 0), (0, 0, rot)), gclock.at((0, ty, 0), (0, 0, rot)):
                y = -tw / 2
                for sx in (-1, 1):
                    for k in range(11): g.box((sx * (tw / 2 - .14), y, .7 + k * .7), (.5 if k % 2 else .34, .14, .62), vary(TR, .05), skip="+y")
                if rot != 180:
                    with g.at((0, y - .01, .7)), glow.at((0, y - .01, .7)): sash(g, glow, 1.2, 2.45, TR, arch=1, t=.16, curtain=RED if rot == 0 else None, bars=2)
                for x in (-.75, 0, .75):
                    with g.at((x, y - .01, 3.85)), glow.at((x, y - .01, 3.85)): sash(g, glow, .42, .9, TR, arch=1, t=.07, bars=0, sill=False)
                c = circle(1.08, 20)
                with g.at((0, y, 6.75)): frame(g, c, .26, .2, TR, b=.07); frame(g, [(x * .95, z * .95) for x, z in c], .05, .12, BRASS, b=.01)
                gclock.poly([(x * .98, y - .05, z + 6.75) for x, z in c], [mix(hexc("FFE9B0"), hexc("FFF6DC"), z / 2.2 + .5) for x, z in c])
                for k in range(12): a = math.radians(k * 30); big = k % 3 == 0; g.box((.88 * math.sin(a), y - .075, 6.75 + .88 * math.cos(a)), (.085 if big else .05, .03, .24 if big else .14), INK, (0, k * 30, 0), skip="+y")
                if rot: g.board((0, y - .08, 6.75), (.42, y - .08, 6.95), .03, .1, INK); g.board((0, y - .1, 6.75), (-.7, y - .1, 7.05), .03, .07, INK)
                else:
                    g.box((0, y - .5, 3.35), (2.1, 1.1, .2), TR, b=.05)  # balcony for speeches
                    for k in range(9): g.lathe([(.05, 0), (.07, .12), (.04, .24), (.06, .4)], ((k - 4) * .24, y - .95, 3.45), col=TR, seg=6)
                    g.box((0, y - .95, 3.9), (2.15, .16, .1), TR, b=.03); g.box((-.95, y - .5, 3.9), (.14, 1.0, .1), TR, b=.03); g.box((.95, y - .5, 3.9), (.14, 1.0, .1), TR, b=.03)
                    with g.at((0, y - 1.06, 3.8)): g.take(garment([(-.95, 0, 0), (.95, 0, 0), (.8, -.35), (.4, -.5), (0, -.56), (-.4, -.5), (-.8, -.35)], CORAL, .05, cuts=(-.14, -.28, -.42), steps=2, paint_by=lambda x, z: (CORAL, CREAM, TEAL, MUSTARD)[sum(z < c for c in (-.14, -.28, -.42))]))
        # belfry: open arches, a bell, then the cap
        for sx in (-1, 1):
            for sy in (-1, 1): g.box((sx * 1.2, sy * 1.2, th + 1.0), (.46, .46, 1.8), TR, b=.05); g.lathe([(.14, 0), (.2, .12), (.07, .22), (.16, .42), (.1, .56), (0, .66)], (sx * 1.6, sy * 1.6, th + .18), col=BRASS, seg=8)
        for rot in (0, 90, 180, 270):
            with g.at((0, 0, 0), (0, 0, rot)):
                arc = [(.97 * math.cos(math.pi * i / 8), .75 * math.sin(math.pi * i / 8)) for i in range(9)]; pts = [(x, -1.4, th + 1.15 + z) for x, z in arc] + [(x / .97 * 1.2, -1.4, th + 2.0) for x, z in arc]; g.add(pts, [(i, i + 9, i + 10, i + 1) for i in range(8)], TR)
        g.lathe([(.1, 1.45), (.18, 1.4), (.26, 1.1), (.34, .75), (.48, .55), (.46, .5), (.3, .6)], (0, 0, th), col=BRASS, seg=14); g.box((0, 0, th + 1.5), (2.4, .16, .16), WOOD_DARK); g.box((0, 0, th + 2.05), (3.3, 3.3, .24), TR, b=.06);
        COP = [hexc(h) for h in ("63B39C", "56A391", "74C0A6", "4E9788", "6AB8A4")]
        dome = profile([(0, 1.62), (.3, 1.72), (.8, 1.6), (1.4, 1.2), (1.9, .72), (2.3, .42), (2.6, .3)]); cap = lambda u, v: (lambda z, a: Vector((dome(z) * math.cos(a), dome(z) * math.sin(a), th + 2.15 + z)))(2.6 * (1 - v), 2 * math.pi * u)
        tiles(g, cap, lambda j: (8, 10, 12, 16, 18, 20, 20, 20, 20)[j], 9, COP, lift=.04, point=.9, closed=True, wob=.1)
        z = th + 4.7; g.lathe([(.34, 0), (.4, .1), (.3, .2), (.26, .75), (.38, .85), (.3, .95), (.05, 1.35), (.16, 1.5), (.16, 1.58), (.03, 1.7), (.02, 2.4), (0, 2.45)], (0, 0, z), col=[BRASS, BRASS, TR, BRASS, BRASS, COP[0], BRASS, BRASS, BRASS, IRON, IRON], seg=12)
        g.lathe([(.34, 0), (.36, .04), (.24, .17), (.1, .24), (0, .26)], (0, 0, z + 2.0), col=[CORAL, CORAL, RED, CORAL], seg=8)  # an umbrella finial, naturally
    C = Vector((0, ty - tw / 2 - .1, 6.75)); hh, hm = Geo(), Geo()
    with hh.at(C): hh.board((0, 0, -.12), (0, 0, .5), .04, .13, INK, up=(0, -1, 0)); hh.add([(-.13, -.03, .42), (.13, -.03, .42), (0, -.03, .68)], [(0, 1, 2)], INK)
    with hm.at(C + Vector((0, -.05, 0))): hm.board((0, 0, -.2), (0, 0, .86), .04, .08, INK, up=(0, -1, 0)); hm.lathe([(.1, 0), (.1, .05), (.05, .08)], (0, 0, 0), (90, 0, 0), BRASS, 10)
    return dict(parts={"body": [g], "glow_0": [glow], "glow_clock": [gclock], "clockhand_h": [hh], "clockhand_m": [hm]}, origins={"clockhand_h": C, "clockhand_m": C + Vector((0, -.05, 0))}, bend=wonky(.012, .05, .02, 1.2, 4, 14), budget=10500)


def roofs_far(name):
    """Sixty metres of skyline: gables, stacks, a chapel and the gasworks, lit here and there."""
    g, glow = Geo(), Geo(); x = -30; PAL = [(TILES_RED, hexc("C98A78")), (TILES_BLUE, hexc("A9A0B8")), (TILES_PLUM, hexc("B58A98")), (TILES_TEAL, hexc("C9AE90")), (TILES_GOLD, hexc("A98EA0"))]; i = 0
    while x < 30:
        w = rnd(2.8, 5.2); w = min(w, 30.2 - x) if 30 - x - w > 1.5 else 30.2 - x; cols, wall = PAL[(i * 3 + i // 4) % 5]; h = rnd(1.4, 3.4); rise = rnd(1.8, 3.6); d = 4; gable = i % 3 == 1; y = rnd(-.5, 1.2)
        with g.at((x + w / 2, y, h), (0, 0, 90 if gable else 0)):
            r = Gable(d if gable else w, w if gable else d, rise, sag=.15, over=.25, end=.15); gable_walls(g, r, LIP - h, wall, rows=1, foot=shadeof(wall, .7)); n = 5 if gable else max(5, round(w * 1.3)); tiles(g, r.front, n, 5, cols, lift=.08, point=0, deck=None)
            if gable: tiles(g, r.back, n, 5, cols, lift=.08, point=0, deck=None)
            else: skin(g, r.back, 2, 2, shadeof(cols[1], .8))
        face = y - 2 - .02
        for k in range(max(1, int(w / 1.15))):
            X = x + (k + .5) * w / max(1, int(w / 1.15)); lit = random.random() < .62; hh = min(1.1, h - .4)
            if hh > .5: g.box((X, face, .35 + hh / 2), (.72, .08, hh + .16), CREAM, skip="+y"); (glow if lit else g).poly([(X - .27, face - .05, .36), (X + .27, face - .05, .36), (X + .27, face - .05, .34 + hh), (X - .27, face - .05, .34 + hh)], [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP] if lit else [hexc("3A4674")] * 4); g.box((X, face - .06, .35 + hh / 2), (.56, .02, .05), CREAM, skip="+y-x+x")
        if gable: glow.poly([(x + w / 2 + dx, face - .01, h + .3 + dz) for dx, dz in ((-.28, 0), (.28, 0), (.28, .6), (0, .85), (-.28, .6))], [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP, AMBER_TOP])
        cx = x + w * rnd(.15, .3) if i % 2 else x + w * rnd(.7, .85); top = h + rise * (.75 if gable else 1); g.box((cx, y + .4, top), (.8, .6, 2.0), vary(BRICKS[i % 5]), b=0); g.box((cx, y + .4, top + 1.02), (.98, .76, .16), BRICKS[2])
        for q in range(2): g.lathe([(.16, 0), (.12, .42), (.17, .5), (.15, .55)], (cx - .2 + q * .4, y + .4, top + 1.08), col=[TERRACOTTA, TERRACOTTA, SOOT], seg=6)
        if i == 4:  # chapel spire
            with g.at((x + w + .2, y + 1.2, 0)): g.box((0, 0, 3), (2, 2, 7.2), hexc("B9A6B4"), b=.05); g.box((0, 0, 6.6), (2.3, 2.3, .25), CREAM); tiles(g, lambda u, v: Vector((1.25 * v * math.cos(2 * math.pi * u) + .5 * (1 - v) ** 2, 1.25 * v * math.sin(2 * math.pi * u), 6.7 + 5 * (1 - v))), 8, 9, TILES_BLUE, lift=.06, point=0, closed=True); g.ball((.5, 0, 11.8), .18, BRASS, sub=1)
            glow.poly([(x + w + .2 + dx, y + .18, 4.6 + dz) for dx, dz in ((-.3, 0), (.3, 0), (.3, .9), (0, 1.25), (-.3, .9))], [AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP, AMBER_TOP])
        if i == 10: g.lathe([(.75, LIP), (.55, 6), (.5, 8.4), (.66, 8.6), (.62, 8.9), (.42, 8.95)], (x + w, y + 1.5, 0), col=[BRICKS[0], BRICKS[2], CREAM, CREAM, SOOT], seg=10)
        x += w; i += 1
    return dict(parts={"body": [g], "glow_0": [glow]}, bend=lambda p: Vector((p.x + .12 * math.sin(p.x * 1.3) * max(0, p.z) * .3, p.y, p.z + .1 * math.sin(p.x * .7) * min(1, max(0, p.z)))), budget=6000)


ROW = dict(roof_0=roof_0, roof_1=roof_1, roof_2=roof_2, roof_3=roof_3, roof_4=roof_4, chimney_0=chimney_0, chimney_1=chimney_1, chimney_2=chimney_2, chimney_3=chimney_3,
           lamppost=lamppost, washing_0=washing_0, washing_1=washing_1, bunting=bunting, townhall=townhall, roofs_far=roofs_far, bus_top=bus_top, phonebox_top=phonebox_top, postbox_top=postbox_top, boat_row=boat_row, bathtub=bathtub, weathercock=weathercock,
           pigeon=lambda n: dict(parts={n: [pigeon_at((0, 0, 0), 0, 1, 420)]}, wet=False, budget=450), sign_0=lambda n: sign(n, sign_boot), sign_1=lambda n: sign(n, sign_teapot), sign_2=lambda n: sign(n, sign_fish))

if __name__ == "__main__":
    for name in wanted(*ROW): start(name); done(name, **ROW[name](name))
