"""The Eye: sculpted clouds and the tender bits of town that float among them. blender -b -P art/place_eye.py -- [names]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from town import *
from place_row import tub
from mathutils.kdtree import KDTree

# ---- clouds ---------------------------------------------------------------------------------------------------------
SUNLIT, BLUSH, PEARL, MAUVE, SLATEY = hexc("FFFBF2"), hexc("FFDCD3"), hexc("EFC6DA"), hexc("B9A5DA"), hexc("7E7DB8")
RAMP = [(0, SLATEY), (.2, MAUVE), (.42, PEARL), (.62, BLUSH), (.82, SUNLIT), (2, SUNLIT)]


def cloud(name, lumps, voxel, target):
    """lumps: (x, y, z, r[, squash]). Every lump grows a head of smaller billows and all melt together. The light mesh keeps the
    normals and creases of the sculpted one, and is painted by height, light and crease."""
    start(name); parts = []
    for i, (x, y, z, r, *sq) in enumerate(lumps):
        s = sq[0] if sq else .86; parts.append(ball((x, y, z), (r, r * .9, r * s), (0, 0, rnd(0, 90)), sub=3)); n = 10 if r > 1.2 else 8
        for k in range(n):
            t = 1 - (k + .5) / n * 1.15; a = k * 2.39996 + i * 1.7 + rnd(-.25, .25); q = math.sqrt(max(0, 1 - t * t)); rr = r * rnd(.44, .68) * (1 - .25 * max(0, -t)); d = r * .7
            parts.append(ball((x + q * math.cos(a) * d, y + q * math.sin(a) * d * .9, z + t * d * s), rr, sub=2))
    fine = smooth_union(parts, voxel, relax=3)
    for v in fine.data.vertices:  # a soft flat keel, so it sits on the mirror
        if v.co.z < .5: v.co.z = v.co.z * .25 if v.co.z < 0 else v.co.z * (1 - .75 * (1 - v.co.z / .5) ** 2)
    fine.data.update(); o = copy(fine); mod(o, 'DECIMATE', ratio=min(1, target / tris(o)))
    lo, hi = min(v.co.z for v in fine.data.vertices), max(v.co.z for v in fine.data.vertices); bake_ao([fine], rays=36, dist=max(.6, (hi - lo) * .22), floor=False, strength=1.0)
    crease = [1.0] * len(fine.data.vertices); at = fine.data.color_attributes["Col"].data
    for l in fine.data.loops: crease[l.vertex_index] = at[l.index].color_srgb[3]
    tree = KDTree(len(fine.data.vertices))
    for i, v in enumerate(fine.data.vertices): tree.insert(v.co, i)
    tree.balance(); out = o.data.color_attributes["Col"].data; col, normals = [], []
    for v in o.data.vertices:
        near = tree.find_n(v.co, 5); clear = sum(crease[i] for _, i, _ in near) / len(near); n = sum((fine.data.vertices[i].normal for _, i, _ in near), Vector()).normalized(); normals.append(n)
        h = (v.co.z - lo) / (hi - lo); clear = min(1, max(0, (clear - .35) / .55)); light = (h * .55 + (n.z * .5 + .5) * .42 + (n.x * .5 + .5) * .08 + noise.noise(v.co * .9) * .05) * (.62 + .38 * clear)
        (a, ca), (b, cb) = next((p, q) for p, q in zip(RAMP, RAMP[1:]) if light <= q[0]); c = mix(ca, cb, max(0, light - a) / (b - a)); col.append((*mix(c, hexc("D79FC6"), (1 - clear) * .3 * min(1, h * 2)), .55 + .45 * clear))
    for l in o.data.loops: out[l.index].color_srgb = col[l.vertex_index]
    shade(o, True, 180); o.data.normals_split_custom_set_from_vertices(normals); bpy.data.objects.remove(fine); finish(name, {name: [o]}, ao=False, finish_paint=False, budget=target + 50)


CLOUDS = {
    "cloud_0": ([(-5.7, 0, .8, 1.15), (-3.7, .2, 1.5, 1.85), (-1.3, -.2, 2.2, 2.3), (1.5, .3, 3.0, 2.6), (4.0, 0, 1.8, 1.95), (5.9, .1, .9, 1.2), (2.7, .2, 4.9, 1.45), (-2.5, .2, 3.5, 1.35), (.1, -1.8, 1.0, 1.25), (2.7, -1.6, .9, 1.15), (-3.0, -1.4, .7, .95)], .10, 3200),
    "cloud_1": ([(0, 0, 1.6, 2.2), (-1.9, .1, 1.0, 1.5), (2.1, 0, 1.0, 1.45), (.3, .1, 3.8, 2.05), (-1.4, 0, 4.8, 1.45), (1.6, .1, 5.6, 1.55), (.1, .1, 6.9, 1.7), (-.6, 0, 8.1, 1.2), (1.7, 0, 6.6, .8), (-3.3, 0, .5, .8), (3.4, .1, .4, .7), (.5, -1.4, 1.0, 1.1)], .095, 3000),
    "cloud_2": ([(-1.3, 0, 1.1, 1.25), (.55, .1, 1.7, 1.6), (2.1, 0, .95, 1.05), (-.4, 0, 2.8, .95), (-2.6, 0, .5, .65), (3.0, 0, .4, .5), (.5, -1.0, .7, .8)], .06, 1800),
    "cloud_3": ([(-.55, 0, .85, .95), (.75, .05, .7, .8), (.1, .1, 1.75, .72), (-1.55, 0, .35, .5), (1.6, 0, .3, .42), (.1, -.6, .45, .5)], .042, 1200),
    "cloud_4": ([(-.1, 0, .55, .62), (-.85, 0, .35, .45), (.7, 0, .38, .46), (.15, 0, .95, .36), (-1.35, 0, .16, .22)], .03, 700),
}

# ---- bits of town ---------------------------------------------------------------------------------------------------
def earth(shape, depth, seed, target=900, roots=9):
    """A torn-off clod: grass on top at z = 0, layers of soil below, roots and pebbles hanging out. shape: outline radius by angle.
    Returns lib objects."""
    parts = []; SOIL, SOIL2 = hexc("8A5A45"), hexc("6B4250")
    for k in range(26): a = k * 2.39996; q = math.sqrt((k + .5) / 26); r = shape(a) * q * .82; d = depth * (1 - q ** 1.7); parts.append(ball((r * math.cos(a), r * math.sin(a), -.22 - d * .42), (shape(a) * .30, shape(a) * .30, .22 + d * .55), (0, 0, rnd(0, 90)), SOIL, 2))
    n = 40; top = [(shape(2 * math.pi * k / n) * math.cos(2 * math.pi * k / n), shape(2 * math.pi * k / n) * math.sin(2 * math.pi * k / n)) for k in range(n)]
    slab = mesh([(x, y, -.05) for x, y in top] + [(x * .96, y * .96, -.42) for x, y in top], [tuple(range(n))] + [tuple(reversed(range(n, 2 * n)))] + [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)], SOIL); parts.append(slab)
    o = smooth_union(parts, .085, color=SOIL, relax=3, target=target)

    def soil(co, n_, c):
        e = co.z + noise.noise(co * 1.9 + Vector((seed, 0, 0))) * .13
        return GRASS_TOP if n_.z > .55 and e > -.28 else hexc("A97A4E") if e > -.34 else mix(SOIL, SOIL2, min(1, max(0, (-e - .3) / depth * 1.3))) if math.sin(e * 9 + seed) > -.75 else hexc("B98B66")
    paint_fn(o, soil); bits = [o]; lip = Geo(); bits.append(lip)
    turf(lip, lambda t: (lambda a: (Vector((shape(a) * math.cos(a), shape(a) * math.sin(a), 0)), Vector((math.cos(a), math.sin(a), 0))))(2 * math.pi * t), 46, .42, .24)
    for k in range(roots):
        a = k * 2.39996 + seed; q = .25 + .6 * ((k * .37) % 1); r = shape(a) * q; z = -.3 - depth * (1 - q ** 1.7) * .85; L = rnd(.5, 1.15) * depth * .6; s = rnd(-.25, .25); P = [(r * math.cos(a), r * math.sin(a), z + .2), (r * math.cos(a) * 1.05, r * math.sin(a) * 1.05, z - L * .35), (r * math.cos(a) + s * .7, r * math.sin(a), z - L * .7), (r * math.cos(a) + s * 1.5, r * math.sin(a) + s * .4, z - L)]
        bits.append(tube(P, .05, vary(hexc("C79A78"), .1), seg=5, steps=2, radii=[.075, .05, .035, .008]))
        if k % 2: m = Vector(P[1]); bits.append(tube([m, m + Vector((.16, .05, -.12)), m + Vector((.22, .12, -.36))], .03, hexc("B98B6E"), seg=4, radii=[.035, .022, .006]))
    for k in range(7): a = k * 2.1 + seed * 2; r = shape(a) * .93; bits.append(ball((r * math.cos(a), r * math.sin(a), -.36 - .1 * (k % 3)), (.13, .13, .1), (k * 30, 20, 0), vary(hexc("B9B3C6"), .08), 1))
    return bits


GRASS_TOP = hexc("94BD55")


def tuft(g, x, y, k=1.0, col=LEAF, z=0):
    for i in range(5): a = i * 1.2566 + x * 7; g.add([(x + .05 * k * math.cos(a + 1.5), y + .05 * k * math.sin(a + 1.5), z - .03), (x - .05 * k * math.cos(a + 1.5), y - .05 * k * math.sin(a + 1.5), z - .03), (x + .14 * k * math.cos(a), y + .14 * k * math.sin(a), z + (.26 + .07 * (i % 2)) * k)], [(0, 1, 2), (2, 1, 0)], vary(col, .12))


def daisy(g, x, y, h=.22, col=CREAM, z=0):
    g.tube([(x, y, z - .02), (x + .02, y, z + h)], .012, LEAF, seg=4); g.lathe([(.07, 0), (.075, .012), (.03, .02)], (x + .02, y, z + h), (20, 0, 0), [col, col], 7); g.ball((x + .02, y - .006, z + h + .02), .028, MUSTARD, sub=1)


def picket(g, pts, col=CREAM, every=.27, h=.72, gaps=()):
    """Picket fence along ground points, some boards missing or slipped."""
    P = [Vector((*p, 0)) for p in pts]; i = 0
    for a, b in zip(P, P[1:]):
        L = (b - a).length; n = max(1, round(L / every)); yaw = math.degrees(math.atan2((b - a).y, (b - a).x))
        for z in (.22, .52): g.board(a + Vector((0, 0, z)), b + Vector((0, 0, z + rnd(-.02, .02))), .04, .07, shadeof(col, .9))
        for k in range(n):
            i += 1
            if i in gaps: continue
            p = a.lerp(b, (k + .5) / n); hh = h * rnd(.93, 1.07)
            with g.at(p, (0, rnd(-4, 4), yaw)): w = .075; pts_ = [(-w, 0), (w, 0), (w, hh), (0, hh + .13), (-w, hh)]; c = vary(col, .04); g.add([(x, -.05, z) for x, z in pts_] + [(x, -.015, z) for x, z in pts_], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5), (1, 6, 7, 2), (2, 7, 8, 3), (3, 8, 9, 4), (4, 9, 5, 0)], c)


def island_0(name):
    """Somebody's front garden, torn out by the roots: fence, gate left open, letterbox on a post, washing-up bowl of geraniums."""
    sh = lambda a: 2.15 + .22 * math.sin(a * 2 + .6) + .13 * math.sin(a * 5 + 2) + .5 * abs(math.cos(a)) ** 2; bits = earth(sh, 1.9, 1, 1000); g = Geo(); RB = hexc("D9413B")
    picket(g, [(-2.35, -.5), (-2.1, .9), (-1.0, 1.75), (.9, 1.75), (2.1, 1.0)], gaps=(4, 13)); picket(g, [(-2.3, -.6), (-1.5, -1.45), (-.45, -1.78)], gaps=(3,))
    for x, y in ((-.42, -1.8), (.52, -1.8)): g.box((x, y, .48), (.13, .13, 1.05), CREAM, b=.02); g.ball((x, y, 1.06), .1, MUSTARD, sub=2)
    with g.at((.5, -1.78, .1), (0, 0, -128)):
        for k in range(5): g.box((-.1 - k * .17, 0, .36), (.11, .035, .66 + .12 * math.sin(math.pi * k / 4)), vary(TEAL, .05))
        for z in (.18, .52): g.box((-.43, .03, z), (.82, .035, .07), TEAL)
    for k in range(5): a = -.3 + k * .12; g.lathe([(.26, 0), (.25, .045), (.2, .06)], (.05 + .12 * math.sin(k * 1.4), -1.55 + k * .62, -.02), (0, 0, k * 40), vary(hexc("C9BFD2"), .06), 7)
    with g.at((1.55, -1.05, 0), (0, 6, -8)):  # letterbox on a post, flag up, a letter peeping out
        g.box((0, 0, .5), (.12, .12, 1.2), WOOD, b=.02); arc = [(.2 * math.cos(math.pi * i / 8), .2 * math.sin(math.pi * i / 8)) for i in range(9)]; sec = [(.2, -.16)] + arc + [(-.2, -.16)]
        g.add([(x, -.34, 1.26 + z) for x, z in sec] + [(x, .34, 1.26 + z) for x, z in sec], [(i, i + 11, (i + 1) % 11 + 11, (i + 1) % 11) for i in range(11)] + [tuple(range(11)), tuple(reversed(range(11, 22)))], RB); g.box((0, -.4, 1.22), (.3, .2, .012), CREAM, (10, 0, 5)); g.box((.23, .05, 1.42), (.02, .04, .34), BRASS); g.box((.23, -.03, 1.54), (.025, .2, .12), MUSTARD); g.lathe([(.04, 0), (.04, .03)], (0, -.34, 1.36), (90, 0, 0), BRASS, 8)
    g.lathe([(.28, 0), (.36, .2), (.39, .22), (.37, .24), (.33, .2)], (-1.45, .25, 0), col=SKYBLUE, seg=12)
    for i in range(10): a = i * 2.4; r = .075 * math.sqrt(i) * 1.2; g.ball((-1.45 + r * math.cos(a), .25 + r * math.sin(a), .27 + .03 * (i % 3)), .1, vary(LEAF, .14), sub=1); g.ball((-1.45 + r * 1.2 * math.cos(a + .5), .25 + r * 1.2 * math.sin(a + .5), .37 + .04 * (i % 3)), .06, random.choice([CORAL, RED, hexc("F08AA0")]), sub=1)
    g.lathe([(.16, .0), (.13, .6), (.1, 1.3)], (1.0, .85, 0), col=WOOD_DARK, seg=7); crown = smooth_union([ball((1.0 + x, .85 + y, z), r, color=vary(LEAF, .06), sub=3) for x, y, z, r in ((0, 0, 1.95, .62), (-.45, .1, 1.65, .42), (.46, 0, 1.7, .44), (.1, -.3, 1.65, .42), (.05, .1, 2.45, .4))], .06, relax=2, target=420); paint_soft(crown, lambda co, n, c: mix(hexc("3E7A5C"), hexc("A8C95A"), min(1, max(0, (co.z - 1.3) / 1.5 * .6 + n.z * .35))))
    for k in range(9): a = k * 2.4; q = Vector((math.cos(a) * .62, math.sin(a) * .5, 1.75 + .13 * (k % 5))); g.ball(Vector((1.0, .85, 0)) + q, .075, hexc("F2574C"), sub=1)
    for x, y, k in ((-.9, -.8, 1), (-1.9, -.2, .9), (.75, -.6, 1.1), (-.5, 1.2, 1), (1.9, .2, 1), (-.75, .5, .8), (.6, .3, .7), (1.1, -1.5, .9)): tuft(g, x, y, k)
    for i, (x, y) in enumerate(((-.8, -.45), (-1.15, -.75), (.9, -.95), (.55, 1.35), (-.35, .85), (1.75, -.5), (.5, -.2))): daisy(g, x, y, .2 + .03 * (i % 3), (CREAM, hexc("F2B6C0"), MUSTARD)[i % 3])
    return dict(parts={"body": [g, crown, *bits]}, budget=5000)


def island_1(name):
    """A corner of a back garden: an apple tree with a swing, a lawnmower path, garden gnome fishing over the edge."""
    sh = lambda a: 1.75 + .2 * math.sin(a * 3 + 1) + .12 * math.sin(a * 4) + .25 * math.cos(a) ** 2; bits = earth(sh, 1.7, 4, 850, 8); g, sw = Geo(), Geo(); BK = hexc("7A5148")
    g.tube([(-.35, .35, -.2), (-.4, .35, .7), (-.2, .3, 1.5), (.05, .25, 2.2)], .2, BK, seg=8, steps=2, radii=[.28, .19, .17, .12]); g.tube([(-.28, .32, 1.35), (.35, .1, 1.95), (1.35, -.1, 2.2)], .1, BK, seg=7, steps=2, radii=[.14, .1, .06]); g.tube([(-.3, .33, 1.3), (-.8, .5, 1.9)], .1, BK, seg=6, radii=[.12, .07])
    for k in range(4): a = k * 1.6 + .5; g.tube([(-.35, .35, .12), (-.35 + .35 * math.cos(a), .35 + .35 * math.sin(a), .02), (-.35 + .6 * math.cos(a), .35 + .6 * math.sin(a), -.08)], .07, BK, seg=5, radii=[.13, .08, .03])
    crown = smooth_union([ball(p, r, color=LEAF, sub=3) for p, r in (((0, .25, 2.75), .85), ((-.85, .45, 2.35), .62), ((.75, .05, 2.6), .62), ((1.3, -.1, 2.45), .42), ((-.25, -.3, 2.4), .55), ((.1, .75, 2.5), .55), ((.15, .25, 3.35), .5))], .085, relax=2, target=620); paint_soft(crown, lambda co, n, c: mix(hexc("C2708A"), hexc("FFE3E4"), min(1, max(0, (co.z - 1.9) / 2.1 * .65 + n.z * .35 + noise.noise(co * 3) * .12))))
    for k in range(12): a = k * 2.4; g.ball((.1 + math.cos(a) * rnd(.5, .95), .2 + math.sin(a) * rnd(.4, .8), 2.2 + .12 * k), (.12, .12, .08), hexc("8DB65A"), sub=1)
    hp = Vector((.82, -.02, 2.06))
    for x in (-.2, .2): sw.tube([(hp.x + x, hp.y, hp.z), (hp.x + x, hp.y, .62)], .014, hexc("E9DCC0"), seg=4)
    sw.box((hp.x, hp.y, .6), (.56, .24, .05), RED, b=.015); sw.take(move(ball((0, 0, 0), (.09, .07, .1), color=hexc("C98B5A"), sub=2), (hp.x, hp.y, .73))); sw.ball((hp.x, hp.y - .02, .88), .075, hexc("C98B5A"), sub=2); [sw.ball((hp.x + s * .06, hp.y, .95), .032, hexc("A86E42"), sub=1) for s in (-1, 1)]; [sw.ball((hp.x + s * .03, hp.y - .09, .89), .012, INK, sub=1) for s in (-1, 1)]; [sw.ball((hp.x + s * .08, hp.y - .1, .66), (.035, .07, .035), hexc("A86E42"), sub=1) for s in (-1, 1)]  # a bear that has been waiting
    with g.at((-.95, -1.12, 0), (0, 0, 25)):  # the gnome
        g.lathe([(.14, 0), (.17, .06), (.13, .26), (.07, .34)], col=[TEAL, TEAL, TEAL], seg=9); g.ball((0, -.01, .42), .1, SKINS[0], sub=2); g.lathe([(.11, .46), (.07, .62), (0, .82)], (0, .01, 0), (-6, 0, 0), RED, 9); g.lathe([(.0, .14), (.07, .24), (.095, .36), (.08, .42)], (0, -.05, 0), (-8, 0, 0), CREAM, 8); g.ball((0, -.115, .42), .025, CORAL, sub=1); g.tube([(.1, -.1, .22), (.12, -.5, .55), (.12, -.95, .62)], .012, WOOD_PALE, seg=4); g.tube([(.12, -.95, .62), (.12, -.97, -1.1)], .006, CREAM, seg=3); g.lathe([(.05, 0), (.05, .07), (0, .1)], (.12, -.97, -1.2), col=CORAL, seg=6)
    with g.at((.95, -.95, 0), (0, 0, -35)): g.lathe([(.18, 0), (.22, .3), (.2, .31)], col=hexc("8D97AA"), seg=10); g.tube([(.2, 0, .12), (.36, 0, .2), (.44, 0, .36)], .03, hexc("8D97AA"), seg=6); g.lathe([(.07, 0), (.08, .02)], (.45, 0, .36), (0, 30, 0), hexc("8D97AA"), 8); g.tube([(-.2, 0, .1), (-.34, 0, .25), (-.15, 0, .46), (.12, 0, .34)], .018, hexc("8D97AA"), seg=5, steps=2)
    picket(g, [(-1.6, .5), (-.9, 1.35), (.3, 1.55), (1.3, 1.1)], hexc("A9CDB4"), gaps=(5, 9))
    for x, y, k in ((-1.2, -.3, 1), (.4, -1.3, 1), (1.5, .3, .9), (-.1, -.7, .8), (.5, .8, 1), (-1.4, .2, .7)): tuft(g, x, y, k)
    for i, (x, y) in enumerate(((-.5, -.7), (.15, -1.05), (1.2, -.3), (-1.25, -.75), (.7, .5))): daisy(g, x, y, .18 + .03 * (i % 3), (CREAM, MUSTARD, hexc("F2B6C0"))[i % 3])
    return dict(parts={"body": [g, crown, *bits], "cloth_swing": [sw]}, origins={"cloth_swing": hp}, budget=4600)


def wedge_bricks(g, pts): [g.box(p, (.3, .16, .13), vary(hexc("C06A50"), .1), (rnd(-14, 14), rnd(-14, 14), rnd(-25, 25)), b=.015) for p in pts]


def door(name):
    """A front door with nothing behind it but light. Step, boots, milk, and it is not locked."""
    g, d, glow = Geo(), Geo(), Geo(); C, TR = hexc("2E7F8C"), hexc("FFF0D2"); w, h = 1.0, 2.12
    for s in (-1, 1): g.box((s * .68, 0, 1.25), (.26, .3, 2.3), TR, b=.03); g.box((s * .68, -.03, .26), (.34, .36, .24), shadeof(TR, .94), b=.03); g.box((s * .68, -.02, 2.42), (.34, .36, .12), TR, b=.03); g.tube([(s * .68, -.2, 2.48), (s * .68, -.3, 2.6), (s * .68, -.3, 2.74)], .06, TR, seg=6, radii=[.04, .08, .1])
    arc = [(math.cos(math.pi * i / 10), math.sin(math.pi * i / 10)) for i in range(11)]
    frame(g, [(x * .53, 2.36 + y * .5) for x, y in arc], .12, .16, TR, back=.15, b=.03); glow.poly([(x * .53, -.02, 2.36 + y * .5) for x, y in arc], [mix(AMBER_LOW, AMBER_TOP, y) for x, y in arc])
    for a in (45, 90, 135): g.board((0, -.04, 2.38), (.5 * math.cos(math.radians(a)), -.04, 2.38 + .47 * math.sin(math.radians(a))), .04, .035, TR, up=(0, -1, 0))
    g.poly([(-.8, .12, 2.3), (.8, .12, 2.3), (.8, .12, 2.98), (-.8, .12, 2.98)], shadeof(TR, .88))
    g.lathe([(.12, 0), (.12, .04)], (0, -.02, 2.38), (90, 0, 0), TR, 10); g.box((0, 0, 2.32), (1.1, .2, .1), TR, b=.02)
    hood = lambda u, v: Vector(((u - .5) * 2.05 * (1 + .04 * v), .16 - .72 * v, 3.12 + .1 - .34 * v + .16 * math.sin(math.pi * u))); tiles(g, hood, 9, 3, TILES_RED, lift=.05, point=.3); skin(g, hood, 5, 1, TR, off=-.04, flip=True); g.box((0, .12, 3.05), (1.9, .2, .22), TR, b=.04); g.tube([hood(u / 6, 1) + Vector((0, -.02, -.03)) for u in range(7)], .045, TR, seg=6)
    glow.poly([(-.55, .07, .14), (.55, .07, .14), (.55, .07, 2.3), (-.55, .07, 2.3)], [hexc("FFC766"), hexc("FFC766"), hexc("FFF2C4"), hexc("FFF2C4")])
    st = [(0, -.18, -.06, 1.7, 1.0, .18), (0, -.52, -.24, 2.0, .95, .18)]; [g.box((x, y, z), (a, b, c), hexc("D6CBDD"), b=.05) for x, y, z, a, b, c in st]; wedge_bricks(g, [(-.6, -.1, -.42), (.45, -.3, -.44), (-.15, -.2, -.5), (.2, .05, -.62)])
    with g.at((0, .16, .1), (0, 0, 180)):  # round the back it is simply a hall: striped paper, a hat rail, a coat with the wearer out
        for k in range(10): a = -.8 + k * .16; g.poly([(a, 0, 0), (a + .16, 0, 0), (a + .16, 0, 2.85), (a, 0, 2.85)], (hexc("E9A99F"), hexc("F8DCCB"))[k % 2])
        g.box((0, -.02, .1), (1.6, .04, .2), TR, b=.01); g.box((0, -.02, .95), (1.6, .05, .06), TR, b=.01); g.box((.1, -.03, 1.98), (1.1, .05, .12), WOOD_DARK, b=.01)
        for x in (-.3, .1, .5): g.tube([(x, -.05, 1.98), (x, -.15, 1.95), (x, -.17, 2.03)], .016, BRASS, seg=5)
        g.lathe([(.2, 0), (.23, .25), (.17, .8), (.07, 1.02), (.03, 1.1)], (-.3, -.19, .86), col=[shadeof(MUSTARD, .85), MUSTARD, MUSTARD, shadeof(MUSTARD, 1.1)], seg=9); g.lathe([(.2, 0), (.13, .03), (.12, .13), (.06, .16), (0, .16)], (.5, -.16, 1.96), (64, 0, 0), [hexc("7C6AB8"), CREAM, hexc("7C6AB8"), hexc("7C6AB8")], 10)
        with g.at((.12, -.01, 1.42)): frame(g, circle(.17, 12), .05, .05, BRASS, back=.01); g.poly([(a, -.01, b) for a, b in circle(.17, 12)], hexc("BFD9E0")); g.poly([(-.1, -.015, .01), (.1, -.015, .01), (.06, -.015, .08), (0, -.015, .11), (-.06, -.015, .08)], CORAL); g.box((0, -.015, -.04), (.012, .01, .1), INK)
    HI = Vector((-.5, -.02, .05)); ang = -38
    with d.at(HI, (0, 0, ang)), glow.at((0, 0, 0)):
        d.box((w / 2, 0, h / 2 + .03), (w, .07, h), C, b=.015)
        for x, z, a, b in ((.28, .5, .32, .62), (.72, .5, .32, .62), (.28, 1.25, .32, .5), (.72, 1.25, .32, .5)): frame(d, [(x - a / 2, z - b / 2), (x + a / 2, z - b / 2), (x + a / 2, z + b / 2), (x - a / 2, z + b / 2)], .035, .065, shadeof(C, 1.18), back=0, b=.012)
        for x in (.28, .72): frame(d, [(x - .16 + p[0] * .32, 1.68 + p[1] * .3) for p in ((0, 0), (1, 0), (1, 1), (0, 1))], .035, .065, shadeof(C, 1.18), back=0, b=.012); d.poly([(x - .16, -.045, 1.68), (x + .16, -.045, 1.68), (x + .16, -.045, 1.98), (x - .16, -.045, 1.98)], AMBER_TOP)
        d.box((.5, -.05, .92), (.3, .03, .085), BRASS, b=.012); d.box((.5, -.068, .92), (.22, .01, .025), SOOT); d.lathe([(.02, 0), (.02, .05), (.05, .07), (.045, .1), (0, .115)], (.9, -.035, 1.0), (90, 0, 0), BRASS, 9)
        d.ball((.5, -.06, 1.5), (.06, .035, .07), BRASS, sub=2); d.tube([(.5 + .075 * math.cos(a), -.085, 1.43 + .075 * math.sin(a)) for a in [math.pi * (.75 + 1.5 * i / 8) for i in range(9)]], .016, BRASS, seg=5)
    g.box((.02, -.4, .045), (.85, .42, .035), hexc("B98A52"), b=.012); g.box((.02, -.4, .062), (.62, .26, .01), CORAL)
    for i, x in enumerate((.62, .78)): g.lathe([(.055, 0), (.06, .14), (.032, .2), (.036, .25)], (x, -.45 + .1 * i, .03), col=[CREAM, CREAM, CREAM], seg=9); g.lathe([(.04, .25), (.04, .27)], (x, -.45 + .1 * i, .03), col=(SKYBLUE, RED)[i], seg=8)
    for x, a in ((-.72, 8), (-.53, -14)):
        with g.at((x, -.42, .03), (0, 0, a)): g.box((0, -.05, .045), (.13, .3, .09), MUSTARD, b=.04); g.lathe([(.06, .04), (.065, .3), (.075, .31)], (0, .04, 0), col=[MUSTARD, CREAM], seg=8)
    for s in (-1, 1): g.lathe([(.14, 0), (.19, .26), (.21, .28), (.17, .28)], (s * 1.02, -.2, -.14), col=TERRACOTTA, seg=10); g.lathe([(.02, .25), (.02, .42)], (s * 1.02, -.2, -.14), col=WOOD_DARK, seg=5); [g.ball((s * 1.02, -.2, -.14 + z), r, vary(LEAF, .08), sub=2) for z, r in ((.55, .19), (.83, .15), (1.06, .11))]
    return dict(parts={"body": [g], "door": [d], "glow_0": [glow]}, origins={"door": HI}, wet=False, budget=3200)


def stairs(name):
    """Eleven steps, a runner with brass rods, a strip of papered wall with a picture, and then sky. One slipper was left behind."""
    g, glow = Geo(), Geo(); n, W = 11, 1.3; TR, RUN = hexc("FFF0D2"), hexc("D8534A"); at = lambda i: (math.sin(i * .16) * .28 * i / n * 2, -1.5 + i * .31, i * .21, -i * 2.6)
    for i in range(n):
        x, y, z, yaw = at(i)
        with g.at((x, y, z), (0, rnd(-1, 1), yaw)):
            g.box((0, .0, .19), (W + .08, .38, .06), vary(WOOD, .07), b=.02); g.box((0, .02, .08), (W, .3, .17), TR if i < n - 1 else shadeof(TR, .95)); g.box((0, -.005, .225), (.72, .37, .014), RUN); g.box((0, -.193, .11), (.72, .014, .23), shadeof(RUN, .86)); [g.box((s * .3, -.005, .234), (.05, .37, .006), MUSTARD) for s in (-1, 1)]; g.tube([(-.42, -.155, .245), (.42, -.155, .245)], .013, BRASS, seg=5)
            for s in (-1, 1): g.lathe([(.035, .22), (.022, .34), (.042, .5), (.02, .62), (.03, .98)], (s * .58, 0, 0), col=TR, seg=6, cap=False)
    for s in (-1, 1):
        rail = []
        for i in range(n): x, y, z, yaw = at(i); a = math.radians(yaw); rail.append((x + s * .58 * math.cos(a), y + s * .58 * math.sin(a), z + 1.01))
        g.tube([Vector(rail[0]) + Vector((0, -.3, -.12)), *rail, Vector(rail[-1]) + Vector((.05, .25, .24))], .05, hexc("8A3F33"), seg=7, radii=[.05] * (n + 1) + [.03])
        p = Vector(rail[0]) + Vector((0, -.3, 0)); g.lathe([(.1, -1.0), (.1, -.82), (.06, -.76), (.085, -.45), (.06, -.2), (.09, -.12), (.09, -.02), (.05, 0), (.11, .08), (.08, .17), (0, .2)], p, col=[TR] * 7 + [BRASS] * 3, seg=9)
    # torn end: splintered boards reaching on, and the string boards under the flight
    x, y, z, yaw = at(n)
    for k in range(6): g.board((x - .55 + k * .2, y - .22, z + .06), (x - .57 + k * .21 + rnd(-.05, .05), y + rnd(.1, .42), z + rnd(.1, .2)), .15, .035, vary(WOOD_PALE, .1))
    for s in (-1, 1):
        for i in range(n - 1): a, b = at(i), at(i + 1); g.board((a[0] + s * .62, a[1], a[2] - .06), (b[0] + s * .62, b[1] + .06, b[2] - .04), .06, .28, TR)
    # papered wall that came along on the right hand side
    cols = [hexc("F3C9C4"), hexc("F9E2D2")]
    for k in range(9):
        i = 2 + k * .62; x, y, z, yaw = at(i); top = z + 2.35 - abs(k - 4) * .12 + rnd(-.2, .18); x += .78; y2 = at(i + .62); c = cols[k % 2]; P = [(x, y, z - .05), (y2[0] + .78, y2[1], y2[2] - .05), (y2[0] + .78, y2[1], top + rnd(-.12, .12)), (x, y, top)]
        g.poly(P[::-1], [shadeof(c, 1), shadeof(c, 1), shadeof(c, .9), shadeof(c, .9)]); Q = [(p[0] + .12, p[1], p[2]) for p in P]; g.poly(Q, hexc("9A5A50")); g.add([*P, *Q], [(3, 7, 6, 2), (0, 4, 7, 3), (5, 1, 2, 6)], hexc("B56A58")); g.board((P[0][0] - .02, P[0][1], P[0][2] + .4), (P[1][0] - .02, P[1][1], P[1][2] + .4), .05, .1, TR, up=(0, 0, 1))
        if k % 2 == 0 and 0 < k < 8: g.ball((x - .015, (y + y2[1]) / 2, z + 1.0), (.012, .05, .07), CORAL, sub=1)
    b, inside = Geo(), lambda u, v: (lambda i: i * .21 - .22 < v < i * .21 + 1.62 - abs((i - 2) / .62 - 4) * .12)((u + 1.485) / .31)  # and its brick side
    with b.at((0, -.015, .3), (0, 0, 90)): brick_panel(b, 1.74, 3.4, [hexc("C8745C"), hexc("B8624E"), hexc("D68A6E")], hole=lambda u, v: not inside(u, v), keep=.93)
    g.put(b, bend=lambda p: Vector((at((p.y + 1.5) / .31)[0] + .9 + p.x, p.y, p.z)))
    x, y, z, yaw = at(4.6)
    with g.at((x + .76, y, z + 1.45), (4, 0, -90 + yaw * .4)): frame(g, [(-.26, -.2), (.26, -.2), (.26, .2), (-.26, .2)], .07, .06, BRASS, back=.02); g.poly([(-.26, -.015, -.2), (.26, -.015, -.2), (.26, -.015, .2), (-.26, -.015, .2)], hexc("BFD9E0")); g.poly([(-.26, -.02, -.2), (.26, -.02, -.2), (.26, -.02, -.06), (-.26, -.02, -.1)], hexc("5C93A9")); g.ball((.03, -.03, .04), (.1, .012, .07), RED, sub=2); g.box((.03, -.03, -.04), (.014, .01, .14), INK)  # one red dot
    x, y, z, yaw = at(7.1)
    with g.at((x + .74, y, z + 1.35), (0, 0, -90)), glow.at((x + .74, y, z + 1.35), (0, 0, -90)): g.tube([(0, 0, -.12), (0, -.14, -.1), (0, -.16, .0)], .022, BRASS, seg=6, steps=2); g.lathe([(.06, 0), (.065, .03)], (0, .01, -.12), (90, 0, 0), BRASS, 9); glow.lathe([(.14, 0), (.07, .17)], (0, -.16, .0), col=[AMBER_TOP], seg=10); glow.c = [[AMBER_LOW, AMBER_LOW, AMBER_TOP, AMBER_TOP] if len(c) == 4 else c for c in glow.c]
    x, y, z, yaw = at(3)
    with g.at((x - .2, y - .02, z + .235), (0, 0, 28)): g.box((0, 0, .025), (.12, .3, .04), hexc("7C6AB8"), b=.018); g.ball((0, -.07, .06), (.065, .1, .05), hexc("9B89D0"), sub=2); g.ball((0, -.13, .11), .035, CREAM, sub=1)
    wedge_bricks(g, [(-.5, -1.55, -.2), (.2, -1.45, -.24), (.55, -1.2, -.2), (-.1, -1.2, -.3)])
    return dict(parts={"body": [g], "glow_0": [glow]}, wet=False, budget=4500)


def bath_floating(name):
    """Still running. Foam over the rim, a shower head on a bent pipe, a towel that will never dry."""
    g = Geo(); tub(g, hexc("7FC3BE"), L=1.9, W=.95); foam = []
    for i in range(16): a = i * 2.4; r = .1 * math.sqrt(i); foam.append(ball((r * math.cos(a) * .85, -.1 + r * math.sin(a) * 1.8, .78 + .05 * (i % 4)), rnd(.13, .2), sub=2))
    for p, r in (((.5, -.35, .74), .14), ((.56, -.3, .58), .1), ((.55, -.42, .46), .07), ((-.48, .1, .78), .13)): foam.append(ball(p, r, sub=2))
    f = smooth_union(foam, .04, relax=2, target=620); paint_soft(f, lambda co, n, c: mix(hexc("CDBBE6"), hexc("FFFFFF"), min(1, max(0, n.z * .5 + .55))))
    for i in range(7): a = i * 1.9; g.ball((.25 * math.cos(a) + .1, -.2 + .6 * math.sin(a), 1.08 + .17 * i), .035 + .022 * (i % 3), (hexc("E9DCFF"), hexc("FFE1EC"), hexc("D8F3F5"))[i % 3], sub=2)
    g.tube([(.22, .95, .78), (.22, .98, 1.5), (.22, .92, 2.05), (.2, .6, 2.25), (.18, .3, 2.12)], .028, BRASS, seg=7, steps=3); g.lathe([(.16, 0), (.17, .02), (.05, .08), (.03, .13)], (.18, .27, 2.0), (12, 0, 0), BRASS, 12); [g.tube([(.18 + x, .27 + y, 1.96), (.18 + x * 1.2, .24 + y, 1.96 - l)], .007, hexc("BFE4EE"), seg=3) for x, y, l in ((-.08, 0, .5), (.07, .04, .7), (0, -.07, .4), (.02, .08, .85), (-.05, .06, .65))]
    t = garment([(-.2, 0, 0), (.2, 0, 0), (.2, -.75, 0), (-.2, -.75, 0)], MUSTARD, .03, cuts=(-.1, -.2, -.3, -.55, -.62, -.69), steps=1, paint_by=lambda x, z: CREAM if -.2 < z < -.1 or -.69 < z < -.62 else MUSTARD, shape_fn=lambda p: Vector((p.x, p.y + .03 * math.sin(p.x * 14), p.z))); move(t, (-.56, -.35, .87), (0, 8, 90)); g.box((-.5, -.35, .86), (.12, .4, .035), MUSTARD, b=.01)
    g.lathe([(.13, 0), (.15, .02), (.13, .02)], (-.2, .55, .82), col=WOOD, seg=8)
    return dict(parts={"body": [g, f], "cloth_0": [t]}, origins={"cloth_0": (-.56, -.35, .87)}, wet=False, budget=2800)


def clock_floating(name):
    """Grandfather clock, leaning on nothing, pendulum still going, a moon on its dial."""
    g, pend, hh, hm, glow = Geo(), Geo(), Geo(), Geo(), Geo(); W1, W2 = hexc("8A4534"), hexc("6A3238")
    g.box((0, 0, .1), (.78, .5, .2), W2, b=.04); g.box((0, 0, .42), (.68, .42, .5), W1, b=.03); g.box((0, 0, .7), (.74, .48, .09), W2, b=.03)
    for s in (-1, 1): g.box((s * .235, 0, 1.28), (.09, .34, 1.12), W1, b=.02); g.lathe([(.035, .75), (.022, .85), (.028, 1.28), (.022, 1.72), (.035, 1.82)], (s * .25, -.18, 0), col=[BRASS, W2, W2, BRASS], seg=7)
    g.box((0, .13, 1.28), (.5, .08, 1.12), hexc("4A2434")); g.box((0, 0, 1.86), (.74, .46, .1), W2, b=.03); g.box((0, 0, 2.2), (.68, .42, .62), W1, b=.03); g.box((0, 0, 2.54), (.8, .52, .08), W2, b=.025)
    for s in (-1, 1): g.tube([(s * .36, -.2, 2.58), (s * .26, -.2, 2.78), (s * .1, -.2, 2.8), (s * .06, -.2, 2.7), (s * .13, -.2, 2.66)], .05, W1, seg=7, steps=3); g.lathe([(.04, 2.58), (.06, 2.66), (.03, 2.72), (.05, 2.78), (0, 2.9)], (s * .33, 0, 0), col=BRASS, seg=8); g.ball((s * .28, -.2, .0), (.09, .09, .07), BRASS, sub=2)
    g.lathe([(.045, 2.6), (.08, 2.72), (.03, 2.82), (.06, 2.9), (0, 3.05)], (0, -.08, 0), col=BRASS, seg=8); g.box((0, .02, 2.66), (.62, .2, .18), W1, b=.03)
    c = circle(.24, 20); frame(g, [(x, z + 2.2) for x, z in c], .045, .26, BRASS, back=0, b=.015); glow.poly([(x, -.222, z + 2.2) for x, z in c], [mix(hexc("FFE9B0"), hexc("FFF8E4"), z * 2 + .5) for x, z in c])
    for k in range(12): a = math.radians(k * 30); g.box((.195 * math.sin(a), -.226, 2.2 + .195 * math.cos(a)), (.022 if k % 3 == 0 else .012, .008, .05 if k % 3 == 0 else .03), INK, (0, k * 30, 0), skip="+y")
    g.lathe([(.055, 0), (.055, .006)], (0, -.226, 2.1), (90, 0, 0), hexc("F2C14E"), 10); [g.box((s * .3, -.215, 2.2 + t * .25), (.05, .02, .05), BRASS, (0, 45, 0)) for s in (-1, 1) for t in (-1, 1)]
    C = Vector((0, -.235, 2.2))
    with hh.at(C): hh.board((0, 0, -.03), (0, 0, .12), .012, .03, INK, up=(0, -1, 0))
    with hm.at(C + Vector((0, -.015, 0))): hm.board((0, 0, -.05), (0, 0, .19), .012, .02, INK, up=(0, -1, 0)); hm.lathe([(.022, 0), (.015, .015)], (0, 0, 0), (90, 0, 0), BRASS, 8)
    P = Vector((0, -.02, 1.8)); pend.board(P, P + Vector((0, 0, -.72)), .02, .03, BRASS, up=(0, -1, 0)); pend.lathe([(.13, 0), (.135, .02), (.09, .05), (0, .06)], P + Vector((0, .02, -.8)), (90, 0, 0), hexc("F2C14E"), 16)
    for s in (-1, 1): g.tube([(s * .12, .03, 1.8), (s * .12, .03, 1.25 + s * .12)], .006, BRASS, seg=3); g.lathe([(.035, 0), (.035, .2), (.01, .22)], (s * .12, .03, 1.04 + s * .12), col=BRASS, seg=8)
    frame(g, [(-.14, .3), (.14, .3), (.14, .55), (-.14, .55)], .03, .23, W2, back=0, b=.01)
    return dict(parts={"body": [g], "pendulum": [pend], "clockhand_h": [hh], "clockhand_m": [hm], "glow_clock": [glow]}, origins={"pendulum": P, "clockhand_h": C, "clockhand_m": C + Vector((0, -.015, 0))}, wet=False, budget=1900, bend=lambda p: Vector((p.x + .05 * math.sin(p.z * 1.4), p.y, p.z)))


def piano(name):
    """Upright piano, lid open, two candles lit, the sheet music just turning over. Mug rings included."""
    g, glow, c0 = Geo(), Geo(), Geo(); W1, W2 = hexc("7A3B42"), hexc("55293F"); GD = BRASS
    g.box((0, .18, .62), (1.5, .5, 1.24), W1, b=.04); g.box((0, .16, 1.28), (1.6, .6, .07), W2, b=.025); g.box((0, -.02, .05), (1.56, .72, .1), W2, b=.03); g.box((0, -.2, .66), (1.5, .4, .1), W1, b=.025)
    for s in (-1, 1): g.box((s * .72, -.2, .76), (.07, .4, .16), W1, b=.025); g.lathe([(.06, .1), (.04, .2), (.065, .34), (.035, .5), (.06, .62)], (s * .68, -.33, 0), col=[GD, W2, W2, GD], seg=8); g.tube([(s * .5, -.08, 1.0), (s * .5, -.2, 1.0), (s * .5, -.22, 1.05)], .014, GD, seg=5); g.lathe([(.045, 0), (.05, .015)], (s * .5, -.22, 1.05), col=GD, seg=8); g.lathe([(.022, 0), (.02, .15)], (s * .5, -.22, 1.06), col=CREAM, seg=6); glow.lathe([(.0, 0), (.02, .03), (0, .09)], (s * .5, -.22, 1.21), col=[AMBER_LOW, AMBER_TOP], seg=6)
    n = 22; kw = 1.34 / n
    for k in range(n): g.box((-.67 + (k + .5) * kw, -.24 + (.0), .735 - (.014 if k in (7, 9, 12) else 0)), (kw * .9, .27, .035), vary(hexc("FFF8E8"), .02), skip="-z+y")
    for k in range(n - 1):
        if k % 7 not in (2, 6): g.box((-.67 + (k + 1) * kw, -.185, .765), (kw * .5, .16, .04), INK, skip="-z")
    g.box((0, -.085, .78), (1.36, .02, .05), RED); frame(g, [(-.6, .84), (.6, .84), (.6, 1.18), (-.6, 1.18)], .05, .11, W2, back=-.06, b=.015)
    for s in (-1, 1): g.poly([(s * .3 + x * .15, -.082, 1.01 + z * .12) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))], hexc("E2A24A"))
    g.poly([(-.6, -.075, .84), (.6, -.075, .84), (.6, -.075, 1.18), (-.6, -.075, 1.18)], hexc("8E4A4C")); frame(g, [(.43 * math.cos(a), 1.01 + .11 * math.sin(a)) for a in [2 * math.pi * i / 16 for i in range(16)]], .015, .1, GD, back=-.07, b=.005)
    g.box((0, -.13, .86), (.62, .08, .03), W2, b=.01)
    for i, (x, r) in enumerate(((-.13, -3), (.12, 4))):
        with c0.at((x, -.15, .88), (-12, r, 0)): c0.add([(-.12, 0, 0), (.12, 0, 0), (.12, 0, .3), (-.12, 0, .3), (-.12, .012, 0), (.12, .012, 0), (.12, .012, .3), (-.12, .012, .3)], [(0, 1, 2, 3), (5, 4, 7, 6), (3, 2, 6, 7)], CREAM); [c0.box((0, -.004, .07 + k * .06), (.19, .004, .008), INK, skip="+y") for k in range(4)]; [c0.ball((-.07 + k * .045, -.006, .08 + .06 * ((k * 2 + i) % 4)), (.014, .005, .011), INK, sub=1) for k in range(4)]
    g.lathe([(.12, 0), (.16, .16), (.1, .24), (.13, .28)], (.5, .18, 1.31), col=TEAL, seg=11); [(g.tube([(.5, .18, 1.5), (.5 + .14 * math.cos(a), .18 + .1 * math.sin(a), 1.76 + .05 * (i % 3))], .01, LEAF, seg=4), g.ball((.5 + .15 * math.cos(a), .18 + .11 * math.sin(a), 1.8 + .05 * (i % 3)), .06, (CORAL, CREAM, hexc("F2B6C0"), MUSTARD)[i % 4], sub=1)) for i, a in enumerate([k * 1.05 for k in range(6)])]
    with g.at((-.42, .15, 1.315), (0, 0, -18)): frame(g, [(-.1, 0), (.1, 0), (.1, .26), (-.1, .26)], .03, .03, GD, b=.008); g.poly([(-.1, -.006, 0), (.1, -.006, 0), (.1, -.006, .26), (-.1, -.006, .26)], hexc("E9D3B0")); g.ball((.0, -.01, .12), (.035, .01, .045), hexc("8A5A45"), sub=1); g.box((0, .06, .12), (.03, .12, .2), W2, (-20, 0, 0))
    for x in (-.08, .08): g.box((x, -.28, .1), (.05, .16, .03), GD, b=.01)
    with g.at((.12, -.85, 0), (0, 0, 14)): g.lathe([(.22, .5), (.24, .53), (.23, .6), (.17, .63)], col=[W2, CORAL, shadeof(CORAL, 1.1)], seg=14); g.lathe([(.05, .18), (.04, .5)], col=GD, seg=8); [g.tube([(0, 0, .22), (.14 * math.cos(a), .14 * math.sin(a), .14), (.22 * math.cos(a), .22 * math.sin(a), .02)], .028, W2, seg=5) for a in (0, 2.09, 4.19)]
    return dict(parts={"body": [g], "cloth_music": [c0], "glow_0": [glow]}, origins={"cloth_music": (0, -.15, .88)}, wet=False, budget=2200)


def bed(name):
    """Brass bed, patchwork quilt slipping off one side, the pillow still dented, a book and a hot-water bottle."""
    g, q = Geo(), Geo(); BR = hexc("EBB544"); L, W = 2.0, 1.35
    for y, h in ((L / 2, 1.35), (-L / 2, .92)):
        for s in (-1, 1): g.lathe([(.05, -.12), (.035, -.08), (.035, .1), (.045, .12), (.035, .14), (.035, h), (.055, h + .02), (.07, h + .08), (.045, h + .14), (0, h + .16)], (s * W / 2, y, 0), col=BR, seg=9)
        g.tube([(-W / 2, y, h - .22), (-W / 3, y, h - .12), (0, y, h + .08), (W / 3, y, h - .12), (W / 2, y, h - .22)], .03, BR, seg=7, steps=3); g.tube([(-W / 2, y, .5), (W / 2, y, .5)], .024, BR, seg=6)
        for k in range(5): x = (k - 2) * W / 6; top = h - .02 - abs(k - 2) * .1 + (.04 if k == 2 else 0); g.tube([(x, y, .5), (x, y, top)], .016, BR, seg=5); g.ball((x, y, (.5 + top) / 2), .035, hexc("F7D98C"), sub=1)
    g.box((0, 0, .34), (W - .04, L - .04, .1), WOOD, b=.02); g.box((0, 0, .5), (W, L - .06, .26), hexc("FFF6E6"), b=.09, taper=.98)
    for s in (-1, 1):  # pillows, one with the dent of a head
        o = smooth_union([box((0, 0, 0), (.58, .42, .17), bevel=.07, color=CREAM, seg=3)], .04, relax=8, color=CREAM if s < 0 else hexc("F9E3E0"), target=200)
        if s < 0:
            for v in o.data.vertices: v.co.z -= .07 * math.exp(-(v.co.x ** 2 + v.co.y ** 2) / .02) * (v.co.z > 0)
        g.take(move(o, (s * .32, .68, .73), (-12, 0, s * 4)))
    # the quilt: a thick patchwork sheet draped over the mattress, longer on the right
    nx, ny = 9, 8; PATCH = [CORAL, MUSTARD, TEAL, hexc("F6E3C0"), hexc("7C6AB8"), hexc("E77FB0"), hexc("5C93C9"), hexc("A9CDB4"), RED]
    def Q(u, v):
        s = (u - .42) * 2.35; y = .42 - v * 1.48; hw = W / 2 + .03; top = .665 + .03 * math.sin(u * 9 + v * 4) + .04 * math.exp(-((v - .25) ** 2) / .02); r = .09
        x = max(-hw, min(hw, s)); over = abs(s) - hw; z = top
        if over > 0: z = top - over * .97; x = math.copysign(hw + .05 + .05 * math.sin(v * 11 + over * 5) + over * .12, s)
        elif -over < r: z = top - (r + over) ** 2 * 2.2
        if y < -L / 2 + .06: z -= .02
        return Vector((x, y + (.09 * math.sin(u * 6) * (v > .9)), z))
    cols = {}
    for j in range(ny):
        for i in range(nx):
            k = (i * 4 + j * 7 + (i * j) % 3) % len(PATCH); c = PATCH[k]; e = .0; u0, u1, v0, v1 = i / nx, (i + 1) / nx, j / ny, (j + 1) / ny; um, vm = (u0 + u1) / 2, (v0 + v1) / 2; n = normal_at(Q, um, vm); rim = [Q(u0, v0), Q(um, v0), Q(u1, v0), Q(u1, vm), Q(u1, v1), Q(um, v1), Q(u0, v1), Q(u0, vm)]; mid = Q(um, vm) + n * .045
            f = [((a + 1) % 8, a, 8) for a in range(8)]; q.add(rim + [mid], f, [[shadeof(c, .78), shadeof(c, .78), shadeof(c, 1.08)] if (i + j) % 3 else [shadeof(c, .78), shadeof(c, .78), mix(c, CREAM, .55)]] * 8)
    edge = [Q(i / 18, 1) for i in range(19)]; q.tube([p + Vector((0, -.01, -.0)) for p in edge], .03, CREAM, seg=5); q.tube([Q(i / 18, 0) + Vector((0, .01, .02)) for i in range(19)], .05, CREAM, seg=6)
    for u in (0, 1): q.tube([Q(u, i / 8) for i in range(9)], .028, CREAM, seg=5)
    with g.at((-.2, .12, .74), (6, -4, 24)): g.box((0, 0, 0), (.36, .26, .035), RED, b=.01); g.box((0, 0, .02), (.33, .23, .03), CREAM)
    for s in (-1, 1):
        with g.at((-.95, -.3 + s * .12, .03), (0, 0, 80 + s * 12)): g.box((0, 0, .0), (.11, .28, .035), hexc("7C6AB8"), b=.015); g.ball((0, -.06, .035), (.06, .1, .045), hexc("9B89D0"), sub=2)
    g.box((-.95, -.25, -.05), (.75, .95, .04), hexc("E9A0A8"), b=.02); g.box((-.95, -.25, -.026), (.55, .75, .012), CREAM)
    return dict(parts={"body": [g], "cloth_quilt": [q]}, origins={"cloth_quilt": (0, 0, .66)}, wet=False, budget=3600)


def bicycle(name):
    """A heavy black roadster painted sky blue by somebody's aunt, loaf and flowers in the basket. Both wheels turn. Front at -Y."""
    g, wf, wb = Geo(), Geo(), Geo(); C = hexc("3FA0B8"); F, B = Vector((0, -.58, .36)), Vector((0, .52, .36)); seat, bb, head = Vector((0, .2, .88)), Vector((0, .08, .32)), Vector((0, -.4, .86))
    for o, c in ((wf, F), (wb, B)):
        o.tube([c + Vector((0, .34 * math.cos(2 * math.pi * i / 22), .34 * math.sin(2 * math.pi * i / 22))) for i in range(22)], .032, hexc("3A3650"), seg=6, closed=True); o.tube([c + Vector((0, .305 * math.cos(2 * math.pi * i / 22), .305 * math.sin(2 * math.pi * i / 22))) for i in range(22)], .014, CREAM, seg=4, closed=True); o.lathe([(.03, -.05), (.04, 0), (.03, .05)], c, (0, 90, 0), BRASS, 7)
        for k in range(10): a = math.pi * 2 * k / 10; o.tube([c + Vector((.03 * (-1) ** k, 0, 0)), c + Vector((0, .3 * math.cos(a), .3 * math.sin(a)))], .0055, hexc("C9D2E0"), seg=3)
    T = lambda a, b, r=.024, c=C: g.tube([a, b], r, c, seg=7)
    T(head, bb); T(head + Vector((0, .02, -.06)), seat + Vector((0, -.02, -.1))); T(seat, bb); [T(bb + Vector((s * .03, 0, 0)), B + Vector((s * .06, 0, 0)), .016) for s in (-1, 1)]; [T(seat + Vector((s * .02, 0, -.06)), B + Vector((s * .06, 0, 0)), .014) for s in (-1, 1)]; [T(head + Vector((s * .03, -.02, -.1)), F + Vector((s * .06, 0, 0)), .017) for s in (-1, 1)]
    g.tube([head + Vector((0, .02, -.14)), head + Vector((0, -.06, .22))], .028, C, seg=7); g.tube([head + Vector((-.3, .2, .24)), head + Vector((-.24, .0, .27)), head + Vector((0, -.06, .24)), head + Vector((.24, .0, .27)), head + Vector((.3, .2, .24))], .018, hexc("C9D2E0"), seg=6, steps=3); [g.tube([head + Vector((s * .292, .14, .25)), head + Vector((s * .31, .27, .235))], .028, WOOD_DARK, seg=6) for s in (-1, 1)]
    g.tube([seat, seat + Vector((0, .02, .1))], .018, hexc("C9D2E0"), seg=6); g.take(smooth_union([ball(seat + Vector((0, .08, .13)), (.12, .13, .05), color=hexc("8A4534"), sub=3), ball(seat + Vector((0, -.08, .135)), (.045, .14, .035), color=hexc("8A4534"), sub=3)], .018, target=160))
    g.lathe([(.09, -.01), (.09, .01)], bb + Vector((.07, 0, 0)), (0, 90, 0), BRASS, 12); [(g.tube([bb + Vector((s * .08, 0, 0)), bb + Vector((s * .1, s * .12, -.1 * s))], .013, hexc("C9D2E0"), seg=5), g.box(bb + Vector((s * .15, s * .12, -.1 * s)), (.1, .07, .025), WOOD_DARK)) for s in (-1, 1)]
    for c, a0, a1 in ((F, 20, 160), (B, 10, 190)): P = [c + Vector((0, .4 * math.cos(math.radians(a)), .4 * math.sin(math.radians(a)))) for a in [a0 + (a1 - a0) * i / 10 for i in range(11)]]; pts = [p + Vector((x, 0, 0)) for p in P for x in (-.045, .045)]; f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(10)]; g.add(pts, f + [x[::-1] for x in f], C)
    b0 = head + Vector((0, -.26, .02)); g.lathe([(.12, 0), (.18, .24), (.195, .25), (.17, .24)], b0, col=[hexc("D9A86C"), hexc("B98A52")], seg=10); [g.lathe([(.126 + k * .02, 0), (.132 + k * .02, .02)], b0 + Vector((0, 0, .05 + k * .075)), col=hexc("B98A52"), seg=10, cap=False) for k in range(3)]
    g.tube([b0 + Vector((.02, .04, .1)), b0 + Vector((.1, .08, .48))], .045, hexc("D9954E"), seg=7, radii=[.05, .045]); g.ball(b0 + Vector((.1, .08, .48)), .046, hexc("D9954E"), sub=1)
    for i in range(7): a = i * 2.4; p = b0 + Vector((-.05 + .09 * math.cos(a), -.03 + .08 * math.sin(a), .3 + .03 * (i % 3))); g.ball(p - Vector((0, 0, .05)), .06, vary(LEAF, .15), sub=1); g.ball(p, .05, (CORAL, CREAM, MUSTARD, hexc("E77FB0"))[i % 4], sub=1)
    g.box(B + Vector((0, .03, .46)), (.16, .4, .025), hexc("C9D2E0")); g.box(B + Vector((0, .03, .53)), (.26, .3, .12), CORAL, b=.02); g.box(B + Vector((0, .03, .53)), (.27, .03, .125), CREAM); g.ball(head + Vector((.12, .0, .3)), .035, BRASS, sub=1); g.lathe([(.05, 0), (.04, .06), (0, .08)], head + Vector((0, -.1, .06)), (90, 0, 0), BRASS, 8)
    return dict(parts={"body": [g], "wheelF": [wf], "wheelB": [wb]}, origins={"wheelF": F, "wheelB": B}, wet=False, budget=2600)


def teatable(name):
    """Tea for two, still laid, cloth lifting in the updraught, a chair pushed back as if somebody has just gone to look at something."""
    g, cl = Geo(), Geo(); g.lathe([(.06, .06), (.05, .2), (.09, .34), (.045, .5), (.06, .68)], col=WOOD, seg=9); [g.tube([(0, 0, .18), (.2 * math.cos(a), .2 * math.sin(a), .14), (.36 * math.cos(a), .36 * math.sin(a), 0)], .035, WOOD, seg=6, steps=2) for a in (.5, 2.6, 4.7)]
    g.lathe([(.5, .69), (.52, .71), (.5, .735)], col=WOOD, seg=20); n = 40; rings = [(0, .75), (.36, .752), (.53, .745)]; pts = [(0, 0, .755)]
    def skirt(a, k): f = math.sin(a * 8 + .5); return (.535 + .02 * f + (.045 + .035 * f) * k * 2.2) , .745 - .34 * k * (1 + .16 * math.cos(a * 4)) + .16 * k * max(0, math.cos(a - .6)) ** 3
    rows = [[(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z) for i in range(n)] for r, z in rings[1:]] + [[(skirt(2 * math.pi * i / n, k)[0] * math.cos(2 * math.pi * i / n), skirt(2 * math.pi * i / n, k)[0] * math.sin(2 * math.pi * i / n), skirt(2 * math.pi * i / n, k)[1]) for i in range(n)] for k in (.33, .66, .8, 1.0)]; CH = [hexc("FFF6E6"), hexc("E86A5E"), hexc("F3A79A")]
    for r in rows: pts += r
    f, cs = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], [CH[0]] * n
    for j in range(len(rows) - 1):
        for i in range(n): a, b = 1 + j * n + i, 1 + j * n + (i + 1) % n; f.append((a, a + n, b + n, b)); c = CH[0] if (i // 2) % 2 == 0 else CH[2]; c = CH[1] if j == 3 else c; cs.append(c)
    cl.add(pts, f, cs); cl.add(pts, [x[::-1] for x in f[n * 3:]], [shadeof(c, .75) for c in cs[n * 3:]]); Z = .757
    P = Vector((.06, .1, Z)); BL = hexc("5C93C9"); g.lathe([(.07, 0), (.12, .04), (.14, .12), (.11, .19), (.06, .22), (.065, .235), (.03, .26), (.025, .28), (0, .3)], P, col=[CREAM, BL, CREAM, CREAM, BL, CREAM, BL, BL], seg=14); g.tube([P + Vector((-.12, 0, .09)), P + Vector((-.2, 0, .12)), P + Vector((-.22, 0, .19)), P + Vector((-.26, 0, .21))], .025, CREAM, seg=6, steps=2, radii=[.035, .027, .02, .018]); g.tube([P + Vector((.12, 0, .17)), P + Vector((.21, 0, .17)), P + Vector((.2, 0, .07)), P + Vector((.12, 0, .05))], .015, BL, seg=5, steps=3)
    for x, y, c in ((-.3, -.16, CORAL), (.32, -.12, TEAL)): g.lathe([(.05, 0), (.105, .018), (.1, .022)], (x, y, Z), col=CREAM, seg=12); g.lathe([(.03, .02), (.058, .05), (.065, .095), (.055, .09), (.04, .08)], (x, y, Z), col=[c, c, CREAM, hexc("A8683C")], seg=12); g.tube([(x + .06, y, Z + .085), (x + .1, y, Z + .075), (x + .06, y, Z + .04)], .009, c, seg=4)
    g.lathe([(.06, 0), (.04, .02), (.02, .08), (.15, .1), (.16, .11)], (-.1, -.3, Z), col=[hexc("F2B6C0")] * 4, seg=14); g.lathe([(.11, .112), (.115, .16), (.1, .18)], (-.1, -.3, Z), col=[hexc("E9C07A"), hexc("FFF6E6")], seg=12); g.ball((-.1, -.3, Z + .2), .025, RED, sub=1); [g.ball((-.1 + .085 * math.cos(a), -.3 + .085 * math.sin(a), Z + .185), .018, hexc("F08AA0"), sub=1) for a in [k * 1.05 for k in range(6)]]
    g.lathe([(.035, 0), (.05, .06), (.03, .12), (.04, .14)], (-.2, .22, Z), col=TEAL, seg=8); [(g.tube([(-.2, .22, Z + .1), (-.2 + .06 * math.cos(a), .22 + .06 * math.sin(a), Z + .28)], .006, LEAF, seg=3), g.ball((-.2 + .065 * math.cos(a), .22 + .065 * math.sin(a), Z + .3), .035, c, sub=1)) for a, c in ((0, MUSTARD), (2.1, CORAL), (4.2, CREAM))]
    for loc, yaw, c in (((-.95, -.35, 0), 110, TEAL), ((.78, .55, 0), -48, CORAL)):
        with g.at(loc, (0, 0, yaw)):
            g.lathe([(.22, .42), (.235, .45), (.2, .49)], col=[WOOD, c], seg=14); [g.tube([(.15 * a, .15 * b, .43), (.21 * a, .21 * b + (.02 if b > 0 else 0), 0)], .024, WOOD_DARK, seg=6) for a in (-1, 1) for b in (-1, 1)]
            g.tube([(-.2, .12, .45), (-.23, .22, .75), (-.15, .27, 1.0), (0, .28, 1.07), (.15, .27, 1.0), (.23, .22, .75), (.2, .12, .45)], .024, WOOD_DARK, seg=6, steps=2); g.tube([(-.1, .17, .46), (-.06, .25, .75), (0, .27, .84), (.06, .25, .75), (.1, .17, .46)], .016, WOOD_DARK, seg=5, steps=2)
    with g.at((-.95, -.35, 1.02), (0, 0, 110)): g.take(move(garment([(-.16, .04, 0), (.16, .04, 0), (.2, -.36), (.02, -.4), (-.2, -.34)], MUSTARD, .05, cuts=(-.1, -.2, -.3), steps=2, paint_by=stripes((-.1, -.2, -.3), [MUSTARD, CREAM])), (0, .2, 0)))
    return dict(parts={"body": [g], "cloth_table": [cl]}, origins={"cloth_table": (0, 0, .75)}, wet=False, budget=3300)


EYE = dict(door=door, stairs=stairs, island_0=island_0, island_1=island_1, bath_floating=bath_floating, clock_floating=clock_floating, piano=piano, bed=bed, bicycle=bicycle, teatable=teatable)

if __name__ == "__main__":
    for name in wanted(*CLOUDS, *EYE):
        if name in CLOUDS: cloud(name, *CLOUDS[name]); continue
        start(name); spec = {"wet": False, **EYE[name](name)}; done(name, **spec)
