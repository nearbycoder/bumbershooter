"""The town kit: tiled roofs, sash windows, chimneys, cloth and little people, shared by place_row.py, place_eye.py and mizzle.py.

Everything is collected in a Geo (fast polygon soup with one colour per face or corner) and turned into Blender objects by done(),
which also bends the finished building so that nothing in Mizzle stands quite straight.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from contextlib import contextmanager

SKYBLUE = hexc("8FB6CE")
TERRACOTTA, TERRA_DEEP, RED, DAMP, SOOT = hexc("D4694A"), hexc("A8473D"), hexc("D83A3A"), hexc("3C4A62"), hexc("3A3650")
AMBER_TOP, AMBER_LOW = hexc("FFE7A0"), hexc("FFA94A")
TILES_RED = [hexc(h) for h in ("D8704C", "C95F45", "E28A58", "B95043", "D4694A", "C25A4E")]
TILES_BLUE = [hexc(h) for h in ("5E79A6", "506A98", "6F8BB2", "48608F", "6782A6", "5A6C9E")]
TILES_PLUM = [hexc(h) for h in ("8A5580", "7A4873", "9C6689", "6D3F6B", "8F5C7A", "7B5488")]
TILES_TEAL = [hexc(h) for h in ("3F9490", "34827F", "55A79C", "2E7377", "4A9B8C", "3B8A93")]
TILES_GOLD = [hexc(h) for h in ("D79A4A", "C98A40", "E2AC5C", "BC7A3C", "D19452", "C88E58")]


def rnd(a, b): return random.uniform(a, b)


def vary(c, v=.08, h=.03):
    """The same colour as another tile, brick or plank from the same cart."""
    b = 1 + rnd(-v, v); return tuple(min(1, max(0, x * b + rnd(-h, h) * .5)) for x in c)


def shadeof(c, k): return tuple(min(1, x * k) for x in c)


def profile(table):
    """Height or radius by key points [(key, value), ...], straight in between."""
    def at(z):
        for (z0, r0), (z1, r1) in zip(table, table[1:]):
            if z <= z1: return r0 + (r1 - r0) * max(0, (z - z0) / (z1 - z0))
        return table[-1][1]
    return at


# ---- geometry -------------------------------------------------------------------------------------------------------
class Geo:
    """Coloured polygons gathered under a matrix stack."""

    def __init__(s): s.v, s.f, s.c, s.m = [], [], [], Matrix()

    @contextmanager
    def at(s, loc=(0, 0, 0), rot=(0, 0, 0), scale=1):
        keep = s.m; k = scale if hasattr(scale, "__len__") else (scale,) * 3
        s.m = keep @ Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*k, 1))
        yield s
        s.m = keep

    def add(s, pts, faces, col):
        """col: one colour, or one per face; each of those may itself be a list with one colour per corner."""
        b = len(s.v); s.v += [s.m @ Vector(p) for p in pts]; each = isinstance(col, list); flip, seen = s.m.determinant() < 0, set()
        for i, f in enumerate(faces):
            c = col[i] if each else col; c = list(c) if isinstance(c, list) else [c] * len(f)
            f = [b + k for k in (reversed(f) if flip else f)]; s.c.append(c[::-1] if flip else c)
            if frozenset(f) in seen: n, o = len(s.v), (s.v[f[1]] - s.v[f[0]]).cross(s.v[f[2]] - s.v[f[0]]).normalized() * .004; s.v += [s.v[k] + o for k in f]; f = range(n, n + len(f))  # the back of a sheet gets its own corners, a hair behind
            seen.add(frozenset(f)); s.f.append(list(f))

    def poly(s, pts, col): s.add(pts, [range(len(pts))], [col] if isinstance(col, list) else col)

    def put(s, other, loc=(0, 0, 0), yaw=0.0, bend=None, scale=1):
        """Adds another Geo, bent in its own space first."""
        if bend: other.v = [bend(v) for v in other.v]
        with s.at(loc, (0, 0, yaw), scale): b = len(s.v); s.v += [s.m @ v for v in other.v]; s.f += [[b + k for k in f] for f in other.f]; s.c += other.c

    def take(s, o, color=None):
        """Swallows a library object at the current matrix."""
        me = o.data; cs = me.color_attributes["Col"].data
        s.add([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons], [[color or tuple(cs[l].color_srgb[:3]) for l in p.loop_indices] for p in me.polygons])
        bpy.data.objects.remove(o)

    def box(s, loc, size, col, rot=(0, 0, 0), b=0, taper=1, skip=""):
        """Box centred on loc; b > 0 chamfers it. skip: faces to leave out, e.g. '-z+y'."""
        h = [x / 2 for x in size]; tx, ty = taper if isinstance(taper, tuple) else (taper, taper); b = min(b, min(h) * .9); gone = {(("xyz").index(skip[i + 1]), 1 if skip[i] == "+" else -1) for i in range(0, len(skip), 2)}
        pts, idx, faces = [], {}, []

        def corner(sg, a):
            q = [sg[i] * (h[i] if i == a or not b else h[i] - b) for i in range(3)]; t = q[2] / size[2] + .5; return Vector((q[0] * (1 + (tx - 1) * t), q[1] * (1 + (ty - 1) * t), q[2]))
        for sg in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]:
            for a in range(3 if b else 1): idx[sg, a] = len(pts); pts.append(corner(sg, a))

        def ring(a, sa, c1, c2):  # four corners of the side (axis a, sign sa)
            out = []
            for p, q in ((-1, -1), (1, -1), (1, 1), (-1, 1)): g = [0, 0, 0]; g[a] = sa; g[c1] = p; g[c2] = q; out.append(tuple(g))
            return out
        for a in range(3):
            for sa in (-1, 1):
                if (a, sa) not in gone: faces.append([idx[g, a if b else 0] for g in ring(a, sa, (a + 1) % 3, (a + 2) % 3)])
        if b:
            for a in range(3):
                a2, c = (a + 1) % 3, (a + 2) % 3
                for s1 in (-1, 1):
                    for s2 in (-1, 1):
                        if (a, s1) in gone or (a2, s2) in gone: continue
                        g = [0, 0, 0]; g[a] = s1; g[a2] = s2; g[c] = -1; lo = tuple(g); g[c] = 1; hi = tuple(g); faces.append([idx[lo, a], idx[lo, a2], idx[hi, a2], idx[hi, a]])
            for sg in [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]:
                if not any((a, sg[a]) in gone for a in range(3)): faces.append([idx[sg, 0], idx[sg, 1], idx[sg, 2]])
        for f in faces:  # convex round the centre: turn every face outward
            p = [pts[i] for i in f]; n = (p[1] - p[0]).cross(p[2] - p[0])
            if n.dot(sum(p, Vector()) / len(p)) < 0: f.reverse()
        with s.at(loc, rot): s.add(pts, faces, col)

    def lathe(s, prof, loc=(0, 0, 0), rot=(0, 0, 0), col=CREAM, seg=12, cap=True, flat=False):
        """Spins [(radius, z), ...], bottom to top. col: one colour or one per band."""
        pts, faces, cols = [], [], []; turn = math.pi / seg if flat else 0
        for r, z in prof: pts += [(max(r, 1e-4) * math.cos(2 * math.pi * k / seg + turn), max(r, 1e-4) * math.sin(2 * math.pi * k / seg + turn), z) for k in range(seg)]
        for i in range(len(prof) - 1):
            c = col[min(i, len(col) - 1)] if isinstance(col, list) else col
            for k in range(seg):
                a, b = i * seg + k, i * seg + (k + 1) % seg
                f = [a, b, b + seg, a + seg]
                if prof[i][0] <= 1e-4: f = [a, b + seg, a + seg]
                elif prof[i + 1][0] <= 1e-4: f = [a, b, a + seg]
                faces.append(f); cols.append(c)
        if cap and prof[-1][0] > 1e-4: faces.append([(len(prof) - 1) * seg + k for k in range(seg)]); cols.append(col[-1] if isinstance(col, list) else col)
        with s.at(loc, rot): s.add(pts, faces, cols)

    def tube(s, points, r, col, seg=6, steps=0, radii=None, closed=False): s.take(tube(points, r, col, seg=seg, steps=steps, radii=radii, closed=closed))

    def ball(s, loc, size, col, sub=2, rot=(0, 0, 0)): s.take(ball(loc, size, rot, col, sub))

    def board(s, a, b, w, t, col, up=(0, 0, 1), bev=0):
        """A plank from a to b, w wide and t thick; its thin side follows up."""
        a, b = Vector(a), Vector(b); d = b - a; x = d.normalized(); y = Vector(up).cross(x).normalized(); z = x.cross(y); m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = (a + b) / 2
        keep = s.m; s.m = keep @ m; s.box((0, 0, 0), (d.length, w, t), col, b=bev); s.m = keep

    def bud(s, loc, r, col):
        """An eight-sided dot, for flowers that are only ever seen as flowers."""
        x, y, z = loc; a, b, c = r if hasattr(r, "__len__") else (r,) * 3; s.add([(x + a, y, z), (x, y + b, z), (x - a, y, z), (x, y - b, z), (x, y, z + c), (x, y, z - c)], [f for k in range(4) for f in ((k, (k + 1) % 4, 4), ((k + 1) % 4, k, 5))], col)

    def obj(s, angle=60):
        me = bpy.data.meshes.new("m"); me.from_pydata(s.v, [], s.f); me.update(); o = bpy.data.objects.new("part", me); bpy.context.scene.collection.objects.link(o)
        at = me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER'); me.color_attributes.active_color = at
        at.data.foreach_set("color_srgb", [min(1, max(0, x)) for f in s.c for c in f for x in (*c[:3], 1)]); shade(o, True, angle); return o


# ---- surfaces -------------------------------------------------------------------------------------------------------
def normal_at(fn, u, v, e=.004):
    u0, u1, v0, v1 = max(0, u - e), min(1, u + e), max(0, v - e), min(1, v + e)
    n = (fn(u1, v) - fn(u0, v)).cross(fn(u, v0) - fn(u, v1)); return n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))


def tiles(g, fn, nu, nv, cols, lift=.07, point=.3, wob=.25, closed=False, moss=.0, dark=.72, deck=(5, 3)):
    """Lays overlapping rows of tiles over fn(u, v) (u left to right, v ridge to eaves, seen from outside). nu: count, or function of the row.
    point: how far the lower edge is rounded (0 = straight, cheaper). moss: share of tiles that have gone green.
    deck: grid of the dark boards underneath, which fill the cracks; None where nobody gets that close."""
    if deck: skin(g, fn, deck[0] * (2 if closed else 1), deck[1], shadeof(cols[0], .42), off=-.015)
    for j in range(nv):
        n = nu(j) if callable(nu) else nu; off = .5 / n if j % 2 else 0; h = 1 / nv; v0, v1 = j * h, (j + 1) * h; top = max(0, v0 - h * (.12 + point * .55))
        for k in range(-1 if off and not closed else 0, n):
            a, b = k / n + off, (k + 1) / n + off
            if not closed: a, b = max(a, 0), min(b, 1)
            if b - a < .2 / n: continue
            F = (lambda u, v: fn(u % 1.0 if closed else u, min(v, 1))); slip = rnd(-wob, wob) * h * .3; up = lift * (1 + rnd(-wob, wob)); lo = min(1.0, v1 + slip) if j < nv - 1 else v1
            m = (a + b) / 2; nl, nm, nr = (normal_at(lambda p, q: F(p, q), x, (v0 + v1) / 2) if not closed else normal_at(lambda p, q: fn(p % 1.0, q), x, (v0 + v1) / 2) for x in (a, m, b))
            side = lo - h * point * .55; T0, T1, B0, BM, B1 = F(a, top), F(b, top), F(a, side) + nl * up, F(m, lo) + nm * up, F(b, side) + nr * up
            c = vary(random.choice(cols))
            if random.random() < moss: c = mix(c, vary(MOSS), rnd(.35, .75))
            t, e, lip = shadeof(c, .82), shadeof(c, 1.06), shadeof(c, dark * .8); dn = up * 1.25
            if point: g.add([T0, B0, BM, B1, T1, B0 - nl * dn, BM - nm * dn, B1 - nr * dn], [(0, 1, 2, 3, 4), (1, 5, 6, 2), (2, 6, 7, 3)], [[t, e, shadeof(c, 1.14), e, t], lip, lip])
            else: g.add([T0, B0, B1, T1, B0 - nl * dn, B1 - nr * dn], [(0, 1, 2, 3), (1, 4, 5, 2)], [[t, e, e, t], lip])


def skin(g, fn, nu, nv, col, off=0.0, flip=False):
    """A plain grid over fn, pushed off along its normal. col may be fn(u, v)."""
    pts = [fn(i / nu, j / nv) + normal_at(fn, i / nu, j / nv) * off for j in range(nv + 1) for i in range(nu + 1)]; faces, cols = [], []
    for j in range(nv):
        for i in range(nu):
            a = j * (nu + 1) + i; f = [a, a + nu + 1, a + nu + 2, a + 1]; uv = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
            c = [col(x / nu, y / nv) for x, y in uv] if callable(col) else col
            if flip: f.reverse(); c = c[::-1] if isinstance(c, list) else c
            faces.append(f); cols.append(c)
    g.add(pts, faces, cols)


class Gable:
    """Pitched roof with its ridge along X, centred, eaves line at z = 0 over the walls. Sags, dips and flares like an old one."""

    def __init__(s, w, d, h, over=.35, end=.3, sag=.18, dip=.10, kick=.12): s.w, s.d, s.h, s.over, s.end, s.sag, s.dip, s.kick = w, d, h, over, end, sag, dip, kick

    def z(s, x, y):
        """Roof height over a point."""
        u = min(1, max(0, x / (s.w + 2 * s.end) + .5)); t = abs(y) / (s.d / 2); v = t * (s.d / 2) / (s.d / 2 + s.over)
        return s.h * (1 - t) - s.sag * math.sin(math.pi * u) * (1 - v * .7) - s.dip * math.sin(math.pi * min(1, v)) + s.kick * v ** 3

    def front(s, u, v): x, y = (u - .5) * (s.w + 2 * s.end) * (1 + .02 * v), -v * (s.d / 2 + s.over); return Vector((x, y, s.z(x, y)))

    def back(s, u, v): p = s.front(1 - u, v); return Vector((p.x, -p.y, p.z))

    def soffit(s, g, fn, n=4):
        """Boards under the eaves and the gable overhangs, seen from the street."""
        skin(g, lambda u, v: fn(u, .74 + .26 * v), n, 1, WOOD_DARK, off=-.03, flip=True); e = min(.5, (s.end + .1) / (s.w + 2 * s.end))
        for a in (0, 1 - e) if s.end > .05 else (): skin(g, lambda u, v: fn(a + e * u, v), 1, 4, WOOD_DARK, off=-.03, flip=True)

    def reach(s, x, y, z):
        """How far back from (x, y) on the front slope the roof has climbed to height z (at most to the ridge)."""
        d = 0
        while y + d < -.05 and s.z(x, y + d) < z: d += .05
        return d

    def build(s, g, cols, rows=7, across=12, point=.3, lift=.07, moss=.04, ridge=None, barge=CREAM, caps=None, gutter=IRON):
        for fn, pt in ((s.front, point), (s.back, 0)): tiles(g, fn, across, rows, cols, lift=lift, point=pt, moss=moss, deck=(5, 3) if across > 6 else (2, 2))
        for fn in (s.front, s.back):
            s.soffit(g, fn)
            if gutter: g.tube([fn(u, 1) + Vector((0, 0, -.06)) + (fn(u, 1) - fn(u, .9)).normalized() * .05 for u in (0, .25, .5, .75, 1)], .07, gutter, seg=5)
        n = caps if caps is not None else max(4, round(s.w / .55)); rc = ridge or shadeof(cols[0], .85); L = s.w + 2 * s.end
        for i in range(n):  # ridge caps, each a little out of line
            a, b = s.front(i / n, 0), s.front((i + 1) / n, 0); r = .13 + rnd(-.012, .012); c = vary(rc); lift_ = Vector((0, 0, -.03 + rnd(-.01, .015)))
            arc = [(math.cos(t), math.sin(t)) for t in (-.35, math.pi * .27, math.pi * .73, math.pi + .35)]; pts = [p + lift_ + Vector((0, x * k, z * k)) for p, k in ((a, r * .9), (b, r * 1.15)) for x, z in arc]
            g.add(pts, [(1, 5, 4, 0), (2, 6, 5, 1), (3, 7, 6, 2), (3, 2, 1, 0), (4, 5, 6, 7)], [c, shadeof(c, 1.12), c, c, shadeof(c, .7)])
        for sx in (-1, 1) if barge else (): s.barge(g, sx, barge)

    def barge(s, g, sx, col):
        """The board that closes a gable end, sx -1 or 1."""
        L = s.w + 2 * s.end; path = [(Vector((sx * (L / 2 + .03), y, s.z(sx * L / 2, y)))) for y in [(-1 + i / 4) * (s.d / 2 + s.over) for i in range(9)]]; t, drop = .05, .2
        for a, b in zip(path, path[1:]):
            q = [Vector((ox, 0, oz)) for ox, oz in ((-t, .05), (t, .05), (t, -drop), (-t, -drop))]
            g.add([a + k for k in q] + [b + k for k in q], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)] + [(3, 2, 1, 0)] * (a is path[0]) + [(4, 5, 6, 7)] * (b is path[-1]), col)


def gable_walls(g, roof, z0, col, inset=0, rows=3, gap=.06, foot=None, fine=0):
    """Four walls under a Gable roof whose eaves are at the current z = 0, going down to z0. foot: colour near the waterline.
    fine: 1 gives the front eaves wall more corners to hold shade, 2 the gable at -X (the front once turned by 90),
    -1 spares corners everywhere."""
    w, d = roof.w / 2 - inset, roof.d / 2 - inset; c = lambda z: mix(foot or col, col, min(1, max(0, (z - z0) / max(.1, -z0) * 1.6)))

    def wall(a, b, n, rows):
        zs = [z0 + (-z0) * j / rows for j in range(rows + 1)]; pts, faces, cols = [], [], []
        for j, z in enumerate(zs):
            for i in range(n + 1): p = a.lerp(b, i / n); top = roof.z(p.x, p.y) - gap; pts.append((p.x, p.y, min(z, top) if j < rows else top))
        for j in range(rows):
            for i in range(n): k = j * (n + 1) + i; f = (k, k + 1, k + n + 2, k + n + 1); faces.append(f); cols.append([c(pts[q][2]) for q in f])
        g.add(pts, faces, cols)
    A, B, C, D = Vector((-w, -d, 0)), Vector((w, -d, 0)), Vector((w, d, 0)), Vector((-w, d, 0)); e, n = (2, 4) if fine < 0 else (4, 6); wall(A, B, 9 if fine == 1 else e, rows + 2 * (fine == 1)); wall(B, C, n, rows); wall(C, D, e, rows); wall(D, A, 12 if fine == 2 else n, rows + 4 * (fine == 2))


def brick_panel(g, w, h, cols, bw=.42, bh=.21, y=-.02, mortar=None, hole=None, keep=1.0):
    """Painted bricks in the XZ plane facing -Y, x centred, from z = 0 up. hole(x, z) -> True leaves one out. keep < 1 leaves a ragged patch."""
    rows = max(1, round(h / bh)); n = max(1, round(w / bw)); bh, bw = h / rows, w / n
    cuts = max(1, round(rows / 2.5))
    for j in range(cuts if mortar else 0): z0, z1 = h * j / cuts, h * (j + 1) / cuts; g.poly([(-w / 2, 0, z0), (w / 2, 0, z0), (w / 2, 0, z1), (-w / 2, 0, z1)], mortar)
    for j in range(rows):
        for i in range(-1, n):
            a, b = -w / 2 + (i + (.5 if j % 2 else 0)) * bw, -w / 2 + (i + 1 + (.5 if j % 2 else 0)) * bw; a, b = max(a, -w / 2), min(b, w / 2)
            if b - a < bw * .3 or random.random() > keep or (hole and hole((a + b) / 2, (j + .5) * bh)): continue
            m = .013; c = vary(random.choice(cols), .1); yy = y - rnd(.004, .016) * bool(mortar) - (0 if mortar else rnd(0, .01)); a, b = a - (m - yy) * (a < -w / 2 + .001 and bool(mortar)), b + (m - yy) * (b > w / 2 - .001 and bool(mortar))
            g.poly([(a + m, yy, j * bh + m), (b - m, yy, j * bh + m), (b - m, yy, (j + 1) * bh - m), (a + m, yy, (j + 1) * bh - m)], [shadeof(c, .93), shadeof(c, .93), shadeof(c, 1.05), shadeof(c, 1.05)])


def brick_block(g, w, d, z0, z1, cols, bh=.21, bw=.42, mortar=None):
    """A brick pier standing on the current origin, four painted sides."""
    for rot, a, b in ((0, w, d), (90, d, w), (180, w, d), (270, d, w)):
        with g.at((0, 0, z0), (0, 0, rot)):
            with g.at((0, -b / 2, 0)): brick_panel(g, a, z1 - z0, cols, bw=bw, bh=bh, mortar=mortar or shadeof(cols[0], .62))


def turf(g, edge, n, length, reach=.5, col=hexc("86B454")):
    """Grass folded over a torn edge: overlapping soft tongues in two lengths. edge(t) -> (point on the rim, outward direction), t 0..1."""
    for k in range(n):
        p, o = edge(k / n); q, _ = edge((k + 1) / n); t = q - p; w = t.length * (.62 if k % 2 else .78); t.normalize(); L = length * (rnd(.75, 1.2) if k % 2 else rnd(.35, .6)); c = vary(col, .1, .05); z = Vector((0, 0, 1)); s = rnd(-.25, .25) * w
        row = [(-o * reach + z * .05, 1), (o * length * .10 - z * length * .06, 1), (o * length * .2 - z * L * .62, .72), (o * length * .16 - z * L, .2)]
        pts = [p + a + t * (w * b * side + s * (i == 3)) for i, (a, b) in enumerate(row) for side in (-1, 1)]; g.add(pts, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2)[::-1] for i in range(3)], [c, [shadeof(c, .8), shadeof(c, .8), shadeof(c, 1.04), shadeof(c, 1.04)], shadeof(c, .78)])


# ---- openings -------------------------------------------------------------------------------------------------------
def outline(w, h, arch=0, n=6):
    """Window shape, counter-clockwise seen from the front, sill at z = 0. arch: 0 flat, 1 half round."""
    o = [(-w / 2, 0), (w / 2, 0)]; r = w / 2 * arch
    if not arch: return o + [(w / 2, h), (-w / 2, h)]
    return o + [(w / 2 * math.cos(math.pi * i / n), h - r + r * math.sin(math.pi * i / n)) for i in range(n + 1)]


def circle(r, n=14): return [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n)]


def frame(g, shape, t, depth, col, back=.02, b=.02, open_=False):
    """A moulding round a shape, standing depth proud of the wall. Curved ones lose the outer chamfer, which nobody misses."""
    n = len(shape); P = [Vector((x, 0, z)) for x, z in shape]; out = []; last = n - 1 if open_ else n
    for i in range(n):
        e0, e1 = (P[i] - P[i - 1]).normalized(), (P[(i + 1) % n] - P[i]).normalized(); n0, n1 = Vector((e0.z, 0, -e0.x)), Vector((e1.z, 0, -e1.x)); m = (n0 + n1); out.append(m / max(.35, m.dot(n0)))
    prof = [(t, back), (t - b, -depth), (0, -depth), (0, 0)] if n > 6 else [(t, back), (t, -depth + b), (t - b, -depth), (0, -depth), (0, 0)]; pts = [P[k] + out[k] * o + Vector((0, y, 0)) for o, y in prof for k in range(n)]
    g.add(pts, [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(prof) - 1) for k in range(last)] + ([[i * n for i in range(len(prof))], [i * n + n - 1 for i in reversed(range(len(prof)))]] if open_ else []), col)


def pane(g, glow, shape, lit=True, y=-.015, warm=0.0):
    """The glass: amber gradient into the glow object, or a dark evening reflection into the body."""
    zs = [z for _, z in shape]; lo, hi = min(zs), max(zs); k = rnd(-.06, .06) + warm
    a, b = (mix(AMBER_LOW, hexc("FF8A3C"), max(0, k * 3)), mix(AMBER_TOP, hexc("FFD27A"), max(0, .3 + k * 4))) if lit else (hexc("2E3A66"), hexc("7C93BE"))
    (glow if lit else g).poly([(x, y, z) for x, z in shape], [mix(a, b, ((z - lo) / (hi - lo)) ** .8) for _, z in shape])




def curtains(g, w, h, col, y=-.03):
    """Dark soft shapes in front of the lit glass: mostly a tied-back pair, sometimes a straight pair or a scalloped blind."""
    style = random.random()
    if style < .22:
        n, z = 5, h * rnd(.5, .68)
        for k in range(n): a, b = (k / n - .5) * w, ((k + 1) / n - .5) * w; g.poly([(a, y, z), ((a + b) / 2, y, z - .07), (b, y, z), (b, y, h), (a, y, h)], [shadeof(col, v) for v in (.85, .8, .85, 1.05, 1.05)])
        return
    tie, gap = rnd(.34, .46), rnd(.12, .2)
    for sx in (-1, 1):
        line = [(gap, 1), (gap + .02, .8), (.27, tie + .17), (.40, tie), (.36, tie - .2), (.34, .04)] if style < .8 else [(.22, 1), (.25, .8), (.24, .6), (.27, .4), (.25, .2), (.28, .02)]; pts = [(sx * w * a, y, h * b) for a, b in line] + [(sx * w / 2, y, h * b) for _, b in line]; n = len(line); folds = [shadeof(col, k) for k in (1.05, .92, .8, .72, .82, .9)]
        f = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]; f = [q if sx < 0 else tuple(reversed(q)) for q in f]; g.add(pts, [tuple(reversed(q)) for q in f], [[folds[k % n] if k < n else shadeof(folds[k % n], .72) for k in reversed(q)] for q in f])


SHADES = {"cat": [(-.14, 0), (.1, 0), (.2, .02), (.22, .1), (.13, .07), (.12, .2), (.07, .27), (.07, .37), (.02, .33), (-.04, .33), (-.09, .37), (-.09, .27), (-.14, .16)],
          "plant": [(-.07, 0), (.07, 0), (.1, .14), (.02, .15), (.16, .26), (.03, .24), (.1, .42), (0, .28), (-.08, .46), (-.04, .25), (-.17, .3), (-.03, .15), (-.1, .14)],
          "neighbour": [(-.24, 0), (.24, 0), (.22, .22), (.07, .3), (.13, .4), (.12, .54), (.05, .62), (.02, .68), (-.05, .62), (-.12, .54), (-.13, .4), (-.07, .3), (-.22, .22)]}


def shade_in(g, who, x=0.0, k=1.0, y=-.024): g.poly([(x + a * k, y, b * k) for a, b in SHADES[who]], hexc("6B3A44"))  # somebody or something standing in the lit window


def flowerbox(g, w, col=TEAL, blooms=(CORAL, MUSTARD, CREAM, hexc("E77FB0"))):
    g.box((0, -.17, -.12), (w, .24, .2), col, b=.025, taper=(1.05, 1.1))
    for i in range(round(w / .17)): x = -w / 2 + .1 + i * (w - .2) / max(1, round(w / .17) - 1); g.ball((x + rnd(-.02, .02), -.18 + rnd(-.04, .04), .05 + rnd(0, .03)), (.1, .1, .09), vary(LEAF, .15), sub=1); g.bud((x + rnd(-.05, .05), -.24, .14 + rnd(0, .07)), .06, random.choice(blooms))


def sash(g, glow, w=.95, h=1.35, trim=CREAM, arch=0, lit=True, curtain=None, sill=True, box=None, bars=1, depth=.1, t=.1, warm=0.0, hood=None, who=None):
    """A sash window on the wall plane y = 0 facing -Y, origin at the middle of the sill."""
    sh = outline(w, h, arch); frame(g, sh, t, depth, trim); pane(g, glow, sh, lit, warm=warm)
    if curtain: curtains(g, w, h * (1 - arch * .12), curtain)
    if who: shade_in(g, who, w * .08, w)
    g.box((0, -.055, h * .5), (w, .05, .065), trim, skip="+y-x+x")
    for i in range(bars): x = -w / 2 + w * (i + 1) / (bars + 1); g.box((x, -.045, h * .5), (.04, .04, h * (1 if not arch else .985)), trim, skip="+y-z+z")
    if sill: g.box((0, -.09, -.1), (w + .42, .26, .1), shadeof(trim, .96), b=.025)
    if hood: g.box((0, -.07, h + t + .06), (w + .4, .22, .12), hood, b=.03)
    if box:
        with g.at((0, -.06, -.02)): flowerbox(g, w + .1, box)


def dormer(g, glow, w, h, depth, cols, wall, trim=CREAM, pitch=.62, lit=True, curtain=None, round_top=False, rows=4, across=5, finial=None, warm=0.0):
    """A little house on the roof: window, cheeks and its own tiles. Origin at the middle of its sill, body running back along +Y."""
    H = h + .28; rise = w * pitch
    if round_top:
        arc = [(math.cos(math.pi * i / 8), math.sin(math.pi * i / 8)) for i in range(9)]; zc = .02 + h - w * .37; H = zc; R = w / 2 + .2; fn = lambda u, v: Vector((-math.cos(math.pi * u) * R, -.24 + (depth + .24) * (1 - v), zc + math.sin(math.pi * u) * R))
        g.poly([(-w / 2 - .1, 0, -.25), (w / 2 + .1, 0, -.25)] + [(x * (w / 2 + .1), 0, zc + y * (w / 2 + .1)) for x, y in arc], wall); tiles(g, fn, 9, rows, cols, lift=.05, point=0); frame(g, [(x * (R - .12), zc + y * (R - .12)) for x, y in arc], .12, .28, trim, back=.1, open_=True)
    else:
        with g.at((0, depth / 2, H), (0, 0, 90)):
            r = Gable(depth, w + .2, rise, over=.2, end=.2, sag=.03, dip=.02, kick=.05); r.build(g, cols, rows=rows, across=across, point=.3, lift=.05, barge=trim, gutter=None, caps=4)
        g.poly([(-w / 2 - .1, 0, -.25), (w / 2 + .1, 0, -.25), (w / 2 + .1, 0, H), (0, 0, H + rise - .05), (-w / 2 - .1, 0, H)], wall)
        if finial: g.lathe([(.03, 0), (.04, .12), (.09, .2), (.05, .28), (0, .42)], (0, -.2, H + rise), col=finial, seg=7)
    for sx in (-1, 1): p = [(sx * (w / 2 + .1), 0, -.25), (sx * (w / 2 + .1), depth, -.25), (sx * (w / 2 + .1), depth, H), (sx * (w / 2 + .1), 0, H)]; g.poly(p if sx > 0 else p[::-1], shadeof(wall, .9))
    with g.at((0, -.01, .02)): sash(g, glow, w * .74, h, trim, arch=1 if round_top else 0, lit=lit, curtain=curtain, depth=.08, t=.09, warm=warm)


# ---- roof furniture -------------------------------------------------------------------------------------------------
POTS = {"plain": [(.19, 0), (.155, .1), (.13, .52), (.18, .57), (.18, .66), (.12, .67), (.1, .5)],
        "tall": [(.17, 0), (.13, .1), (.105, .86), (.15, .92), (.15, 1.02), (.1, 1.03), (.08, .85)],
        "squat": [(.22, 0), (.19, .12), (.2, .3), (.25, .35), (.24, .43), (.17, .44), (.15, .3)],
        "crown": [(.16, 0), (.18, .06), (.13, .16), (.14, .46), (.23, .66), (.2, .68), (.13, .5)]}


def dormer_on(g, glow, roof, x, y, w, h, cols, wall, pitch=.62, lift=.12, **kw):
    """Sets a dormer on the front slope of a Gable whose eaves are at the current z = 0, just deep enough to vanish into it."""
    z = roof.z(x, y) + lift; depth = roof.reach(x, y, z + h + .3 + (0 if kw.get("round_top") else w * pitch)) + .12
    with g.at((x, y, z)), glow.at((x, y, z)): dormer(g, glow, w, h, depth, cols, wall, pitch=pitch, **kw)


def pot(g, kind, loc, col, seg=9, tilt=(0, 0, 0), k=1.0, cowl=None):
    p = [(r * k, z * k) for r, z in POTS[kind]]; n = len(p) - 1; g.lathe(p, loc, tilt, [shadeof(col, .85), col, col, shadeof(col, 1.08), shadeof(col, 1.14)][:max(1, n - 2)] + [shadeof(col, 1.1), SOOT], seg)
    if cowl:
        with g.at(loc, tilt):
            z = p[-2][1]
            for a in (0, 120, 240): g.box((.1 * k * math.cos(math.radians(a)), .1 * k * math.sin(math.radians(a)), z + .07), (.025, .025, .2), cowl)
            g.lathe([(.2 * k, z + .13), (.19 * k, z + .18), (0, z + .34)], col=cowl, seg=seg); g.poly([(.2 * k * math.cos(-a * .698), .2 * k * math.sin(-a * .698), z + .13) for a in range(9)], shadeof(cowl, .6))


def stack(g, loc, w, d, h, pots, cols, trim=None, seg=8, below=.7, band=True):
    """Chimney stack: brick pier, corbelled top, one pot per entry (kind, colour[, cowl colour])."""
    with g.at(loc):
        brick_block(g, w, d, -below, h, cols); t = trim or shadeof(cols[0], .8)
        if band: g.box((0, 0, h * .52), (w + .09, d + .09, .12), t)
        g.box((0, 0, h + .05), (w + .14, d + .14, .14), t); g.box((0, 0, h + .19), (w + .3, d + .3, .16), shadeof(t, 1.1), b=.04); g.box((0, 0, h + .31), (w + .04, d + .04, .12), hexc("8F8794"), taper=.8, skip="-z")
        n = len(pots)
        for i, p in enumerate(pots): x = 0 if n == 1 else (i / (n - 1) - .5) * (w - .22); pot(g, p[0], (x, rnd(-.02, .02), h + .34), p[1], seg, (rnd(-4, 4), rnd(-4, 4), 0), 1 + rnd(-.06, .1), p[2] if len(p) > 2 else None)


def aerial(g, loc, h=1.6, yaw=20, lean=6):
    """A television aerial that has seen some weather."""
    with g.at(loc, (lean, lean * .6, yaw)):
        g.tube([(0, 0, -.2), (0, 0, h)], .025, IRON, seg=5); g.tube([(-.55, 0, h - .06), (.6, 0, h)], .02, IRON, seg=4)
        for i, l in enumerate((.42, .36, .34, .3, .26, .2)): x = -.5 + i * .21; g.tube([(x, -l, h - .06 + i * .011), (x, l, h - .06 + i * .011)], .014, hexc("8D97AA"), seg=4)


def cat(loc, yaw=0, col=hexc("3B3452"), belly=None, scale=1.0, tail=1, target=420):
    """A cat sitting upright, tail hanging over the ridge. Faces -Y before yaw."""
    p = [ball((0, .02, .15), (.12, .15, .16), color=col, sub=2), ball((0, -.03, .28), (.095, .1, .13), color=col, sub=2), ball((0, -.07, .44), (.115, .1, .095), color=col, sub=2)]
    p += [lathe([(.05, 0), (.028, .06), (.004, .12)], (sx * .065, -.06, .5), (0, sx * 12, 0), col, seg=8) for sx in (-1, 1)] + [tube([(sx * .05, -.06, .25), (sx * .05, -.13, .12), (sx * .05, -.14, .01)], .032, belly or col, seg=8, radii=[.04, .032, .036]) for sx in (-1, 1)]
    p.append(tube([(0, .14, .07), (tail * .1, .24, .0), (tail * .16, .28, -.14), (tail * .12, .3, -.3), (tail * .2, .31, -.4)], .03, col, seg=8, steps=3, radii=[.045, .04, .035, .035, .03]))
    o = smooth_union(p, .014, relax=2, target=target)
    for sx in (-1, 1): e = ball((sx * .043, -.155, .455), (.017, .01, .02), color=hexc("FFD86B"), sub=1); o = join([o, e])
    n = ball((0, -.172, .425), (.012, .01, .008), color=hexc("F08A8A"), sub=1); return move(join([o, n]), loc, (0, 0, yaw), scale)


SKINS = [hexc(h) for h in ("F2C6A0", "E8B088", "C98B63", "9A6544", "6F4630", "F5D3B5")]
HAIRS = [hexc(h) for h in ("4A3040", "8A4B2E", "E0A84E", "D8D4DC", "C4562F", "2F2A3E")]


def person(g, loc, yaw=0, coat=MUSTARD, skin_=None, hair=None, hat=None, scale=1.0, look=35, arms=("down", "down"), sit=False, seg=8, legs=NAVY, boots=None, wave=None):
    """A storybook resident about 1.2 m tall looking up by look degrees. arms: down, up, eyes (shading the eyes), hip, fwd. sit folds the legs over an edge.
    wave: a Geo that receives the right arm instead, so that it can swing; returns its shoulder point."""
    sk, hr, bt = skin_ or random.choice(SKINS), hair or random.choice(HAIRS), boots or random.choice([CORAL, TEAL, MUSTARD, RED]); shoulder = None
    with g.at(loc, (0, 0, yaw), scale):
        z = 0 if sit else .3
        for sx in (-1, 1):
            if sit: g.tube([(sx * .09, .0, .08), (sx * .1, -.26, .07), (sx * .1, -.3, -.12)], .06, legs, seg=6); g.box((sx * .1, -.35, -.17), (.11, .22, .11), bt)
            else: g.lathe([(.06, .08), (.065, .34)], (sx * .09, 0, 0), col=legs, seg=6, cap=False); g.box((sx * .09, -.04, .07), (.12, .24, .14), bt, b=.04)
        g.lathe([(.2, z), (.235, z + .05), (.19, z + .28), (.14, z + .46), (.07, z + .52)], col=[shadeof(coat, .8), coat, coat, shadeof(coat, 1.08)], seg=seg)
        for k in range(2): g.bud((0, -.195 + k * .035, z + .16 + k * .13), .024, CREAM)
        for i, sx in enumerate((-1, 1)):
            S = Vector((sx * .13, 0, z + .44)); pose = arms[i]
            E = {"down": ((sx * .24, -.02, z + .26), (sx * .25, -.06, z + .1)), "up": ((sx * .27, -.04, z + .62), (sx * .3, -.06, z + .86)), "eyes": ((sx * .3, -.12, z + .58), (sx * .07, -.25, z + .78)), "hip": ((sx * .33, .0, z + .3), (sx * .2, -.07, z + .18)), "fwd": ((sx * .2, -.18, z + .36), (sx * .08, -.34, z + .5))}[pose]
            out = wave if wave and i == 1 else g
            if out is not g: out.m = g.m
            out.tube([S, *E], .05, coat, seg=6, steps=2, radii=[.06, .055, .05]); out.ball(E[1], .052, sk, sub=1)
            if out is not g: shoulder = g.m @ S
        with g.at((0, 0, z + .52), (-look, 0, 0)):
            g.ball((0, -.01, .15), (.155, .15, .16), sk, sub=2)
            for sx in (-1, 1): g.bud((sx * .055, -.15, .17), .022, INK); g.bud((sx * .095, -.125, .12), (.034, .022, .026), mix(sk, CORAL, .5))
            g.bud((0, -.165, .135), .026, mix(sk, CORAL, .2))
            if hat == "bob": g.lathe([(.168, .17), (.175, .22), (.15, .3), (.08, .36), (0, .375)], col=[CREAM, coat, coat, coat], seg=seg); g.ball((0, 0, .39), .05, CREAM, sub=1)
            elif hat == "sou": g.lathe([(.1, .2), (.27, .155), (.17, .23), (.15, .31), (.08, .37), (0, .385)], (0, .03, 0), (12, 0, 0), [shadeof(coat, .7), coat, coat, coat, shadeof(coat, 1.1)], seg)
            elif hat == "top": g.lathe([(.23, .24), (.23, .265), (.13, .27), (.15, .5), (0, .5)], col=[SOOT, SOOT, CORAL, SOOT], seg=seg)
            elif hat == "bun": g.ball((0, .03, .19), (.165, .155, .15), hr, sub=2); g.ball((0, .06, .36), .07, hr, sub=1)
            else: g.ball((0, .035, .19), (.168, .155, .155), hr, sub=2)
    return shoulder


def trombone(g, loc, rot=(0, 0, 0), k=1.0, col=BRASS):
    """Slide forward (-Y), bell forward beside the player's head."""
    with g.at(loc, rot, k):
        g.tube([(0, .0, 0), (0, -.95, 0), (0, -1.0, -.05), (0, -.95, -.1), (0, .0, -.1)], .016, col, seg=6); g.tube([(0, 0, 0), (0, .28, 0), (.03, .36, .03), (.06, .28, .07), (.08, -.1, .08), (.08, -.38, .08)], .02, col, seg=7, radii=[.016, .018, .02, .022, .03, .045])
        with g.at((.08, -.36, .08), (90, 0, 0)): g.lathe([(.04, 0), (.06, .08), (.1, .13), (.17, .165), (.16, .18), (.07, .13), (0, .07)], col=[col, col, shadeof(col, 1.1), shadeof(col, 1.15), shadeof(col, .8), shadeof(col, .45)], seg=12)


# ---- cloth ----------------------------------------------------------------------------------------------------------
def smooth_line(pts, steps=3, closed=True):
    """Rounds a 2D outline with Catmull-Rom; a point given as (x, y, 0) stays a corner."""
    out, n = [], len(pts)
    for i in range(n if closed else n - 1):
        p0, p1, p2, p3 = (Vector(pts[(i + k) % n][:2]) for k in (-1, 0, 1, 2)); c1, c2 = len(pts[i]) > 2, len(pts[(i + 1) % n]) > 2
        if c1: p0 = p1 - (p2 - p1)
        if c2: p3 = p2 + (p2 - p1)
        for s in range(steps): t = s / steps; out.append(p1.lerp(p2, t) if c1 and c2 else .5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    return out


def garment(shape, color=CREAM, thick=.05, cuts=(), vcuts=(), puff=.5, paint_by=None, shape_fn=None, steps=3):
    """Cloth cut from a 2D outline in XZ (hung from z = 0 down), softly padded. cuts / vcuts: heights / x positions of crisp colour borders.
    paint_by(x, z) -> colour per face. shape_fn(co) -> co bends it."""
    pts = smooth_line(shape, steps); bm = bmesh.new(); f = bm.faces.new([bm.verts.new((p[0], 0, p[1])) for p in pts]); f.normal_update()
    if f.normal.y > 0: f.normal_flip()
    top = bmesh.ops.extrude_face_region(bm, geom=[f]); vs = [g for g in top["geom"] if isinstance(g, bmesh.types.BMVert)]; bmesh.ops.translate(bm, verts=vs, vec=(0, thick, 0)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for axis, vals in ((Vector((0, 0, 1)), cuts), (Vector((1, 0, 0)), vcuts)):
        for c in vals: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=axis * c, plane_no=axis)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("part", me); bpy.context.scene.collection.objects.link(o); paint(o, color)
    if paint_by:
        at = me.color_attributes["Col"].data
        for p in me.polygons:
            c = paint_by(p.center.x, p.center.z)
            if c:
                for li in p.loop_indices: at[li].color_srgb = (*c[:3], 1)
    for v in me.vertices:
        if shape_fn: v.co = shape_fn(v.co)
    shade(o, True, 100); return o


def stripes(zs, cols): return lambda x, z: cols[sum(z < c for c in zs) % len(cols)]


def paint_soft(o, fn):
    """fn(co, smooth normal, rgb) -> rgb per vertex: soft gradients without facets."""
    me = o.data; at = me.color_attributes["Col"].data; ns = [v.normal.copy() for v in me.vertices]
    for l in me.loops: c = fn(me.vertices[l.vertex_index].co, ns[l.vertex_index], tuple(at[l.index].color_srgb[:3])); at[l.index].color_srgb = (*[min(1, max(0, x)) for x in c[:3]], 1)
    return o


# ---- finishing ------------------------------------------------------------------------------------------------------
def deform(o, fn):
    for v in o.data.vertices: v.co = fn(v.co)
    o.data.update(); return o


def wonky(lean=.04, sway=.06, bulge=.03, twist=2.0, seed=0, h=6.0):
    """A bend for a whole building: leans, sways, swells upstairs and twists a little, so that windows and walls stay together."""
    def f(p):
        z = max(p.z, 0); k = z / h; a = math.radians(twist) * k; s = 1 + bulge * math.sin(min(1, k) * math.pi); x, y = p.x * s, p.y * s
        x, y = x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a); n = noise.noise_vector(Vector((p.x * .22 + seed * 3.1, p.y * .22, p.z * .3 + seed)))
        return Vector((x + lean * z + sway * math.sin(k * 3.6 + seed) + n.x * .07, y + n.y * .05, p.z + n.z * .07 * min(1, k * 4)))
    return f


def bake(obs, dist, strength=.85, rays=40, floor=True):
    """Ambient occlusion for buildings made of big plain faces: every corner is sampled a little way in from the edge, so a wall does not go
    dark because a window frame sits on its corner. Shared corners are averaged, glow panes stay clear."""
    vs, fs = [], []
    for o in obs.values(): b = len(vs); vs += [v.co.copy() for v in o.data.vertices]; fs += [[b + i for i in p.vertices] for p in o.data.polygons]
    tree = BVHTree.FromPolygons(vs, fs, epsilon=0); dirs = []
    for i in range(rays): z = 1 - (i + .5) / rays; r = math.sqrt(1 - z * z); dirs.append(Vector((r * math.cos(i * 2.39996), r * math.sin(i * 2.39996), z)))
    for n, o in obs.items():
        me = o.data; at = me.color_attributes["Col"].data; acc = [[0.0, 0] for _ in me.vertices]
        for p in me.polygons:
            q, mid, up = Vector((0, 0, 1)).rotation_difference(p.normal), p.center, p.normal * .012; ws = [] if n.startswith("glow") else [q @ d for d in dirs]
            for i in p.vertices:
                v = me.vertices[i].co; pull = (mid - v) * .3; org = v + (pull.normalized() * .3 if pull.length > .3 else pull) + up; hit = 0
                for w in ws:
                    h = tree.ray_cast(org, w, dist)
                    if h[0] is not None: hit += (1 - h[3] / dist) * 1.3
                    elif floor and w.z < 0 < org.z and org.z / -w.z < dist: hit += .5 * (1 - org.z / -w.z / dist)
                a = acc[i]; a[0] += max(0, 1 - strength * hit / rays * 1.25); a[1] += 1
        for l in me.loops: c, a = at[l.index].color_srgb, acc[l.vertex_index]; at[l.index].color_srgb = (c[0], c[1], c[2], a[0] / a[1])


def damp(o, z=.42, col=DAMP, strength=.6):
    """The tide mark: everything near the water is dark and green with eleven years of it."""
    def f(co, n, c):
        edge = z + noise.noise(co * 1.7) * .22
        return None if co.z > edge else mix(c, mix(col, MOSS, .25 + .3 * noise.noise(co * 3)), strength * min(1, (edge - co.z) / .35))
    return paint_fn(o, f)


def done(name, parts, origins=None, parents=None, empties=None, budget=None, bend=None, dist=None, wet=True, finish_=True, ao=.72, weighted=True, preview=True, rays=40, floor=True):
    """Geo and objects -> bent, softly shaded, painted, AO-baked objects -> FBX and preview. Glow panes keep their own light."""
    obs, origins, empties = {}, dict(origins or {}), dict(empties or {})
    for n, pieces in parts.items():
        o = join([p.obj() if isinstance(p, Geo) else p for p in (pieces if isinstance(pieces, (list, tuple)) else [pieces])])
        if any(len(p.vertices) > 4 for p in o.data.polygons): mod(o, 'TRIANGULATE', min_vertices=5)
        if bend: deform(o, bend)
        if weighted: mod(o, 'WEIGHTED_NORMAL', keep_sharp=True, weight=50)
        if not n.startswith("glow"):
            if finish_: gouache(o)
            if wet: damp(o)
        obs[n] = o
    if bend: origins = {n: bend(Vector(p)) for n, p in origins.items()}; empties = {n: (bend(Vector(p)), q) for n, (p, q) in empties.items()}
    if ao:
        size = max(max(v.co[i] for o in obs.values() for v in o.data.vertices) - min(v.co[i] for o in obs.values() for v in o.data.vertices) for i in range(3)); bake(obs, dist or min(1.6, max(.2, size * .2)), ao, rays, floor)
    return finish(name, {n: [o] for n, o in obs.items()}, origins, parents, empties, ao=False, finish_paint=False, budget=budget, preview=preview)
