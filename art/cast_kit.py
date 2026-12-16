"""Sculpting helpers for the cast (art/cast_*.py), on top of lib.py.

Soft shapes are distance fields: functions taking an (N, 3) array of points and returning signed distances. sculpt() meshes one,
thins it to a triangle budget, slides the vertices back onto the true surface, cuts crisp colour borders into it and gives it the
field's own perfectly smooth normals, so a 400 triangle belly shades like a million.
"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import lib
import numpy as np
import openvdb

NAVY_INK, PLUM, ROSE, BRIGHT = hexc("232845"), hexc("6E2A48"), hexc("F58A78"), hexc("F2AE3C")


# ---- fields ---------------------------------------------------------------------------------------------------------
def _m(rot): return np.array(Euler([math.radians(a) for a in rot]).to_matrix())


def ell(c, r, rot=(0, 0, 0)):
    """Ellipsoid: centre, radii, turn."""
    c, r, m = np.array(c, float), np.array(r if hasattr(r, "__len__") else (r,) * 3, float), _m(rot)

    def f(p):
        q = (p - c) @ m; k = np.linalg.norm(q / r, axis=1); g = np.linalg.norm(q / (r * r), axis=1)
        return np.where(g > 1e-9, k * (k - 1) / np.maximum(g, 1e-9), -r.min())
    return f


def cap(a, b, ra, rb=None):
    """Round cone from a to b."""
    a, b = np.array(a, float), np.array(b, float); rb = ra if rb is None else rb; d = b - a; l2 = max(d @ d, 1e-12)

    def f(p): t = np.clip((p - a) @ d / l2, 0, 1); return np.linalg.norm(p - a - t[:, None] * d, axis=1) - (ra + (rb - ra) * t)
    return f


def path(pts, radii, k=.0):
    """Round cones along points, melted together."""
    return melt(k or .6 * min(radii), *[cap(pts[i], pts[i + 1], radii[i], radii[i + 1]) for i in range(len(pts) - 1)])


def rbox(c, size, r, rot=(0, 0, 0), taper=1.0):
    """Box with round edges. taper scales x and y at the top."""
    c, h, m = np.array(c, float), np.array(size, float) / 2 - r, _m(rot)

    def f(p):
        q = (p - c) @ m
        if taper != 1: s = 1 + (taper - 1) * np.clip(q[:, 2] / (2 * (h[2] + r)) + .5, 0, 1); q = q / np.stack([s, s, np.ones_like(s)], 1)
        q = np.abs(q) - h; return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - r
    return f


def turned(profile, c=(0, 0, 0), rot=(0, 0, 0), squash=(1, 1), r=.0):
    """Solid of revolution round z from a closed-ish outline [(radius, z), ...] bottom to top, squash = x, y scale."""
    P, c, m = np.array(profile, float), np.array(c, float), _m(rot); P = np.vstack([(0, P[0, 1]), P, (0, P[-1, 1])])

    def f(p):
        q = (p - c) @ m; u = np.stack([np.hypot(q[:, 0] / squash[0], q[:, 1] / squash[1]), q[:, 2]], 1); best = np.full(len(u), 1e9); inside = np.zeros(len(u), bool)
        for a, b in zip(P[:-1], P[1:]):
            d = b - a; l2 = d @ d
            if l2 < 1e-12: continue
            t = np.clip((u - a) @ d / l2, 0, 1); best = np.minimum(best, np.linalg.norm(u - a - t[:, None] * d, axis=1))
            cross = (a[1] <= u[:, 1]) != (b[1] <= u[:, 1])
            if abs(d[1]) > 1e-12: inside ^= cross & (u[:, 0] < a[0] + (u[:, 1] - a[1]) / d[1] * d[0])
        return np.where(inside, -best, best) - r
    return f


def half(c, n):
    """Half space: negative on the side away from n."""
    c, n = np.array(c, float), np.array(n, float); n = n / np.linalg.norm(n); return lambda p: (p - c) @ n


def _smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * h * k / 6


def melt(k, *fs):
    """Smooth union."""
    def f(p):
        d = fs[0](p)
        for g in fs[1:]: d = _smin(d, g(p), k)
        return d
    return f


def carve(k, a, *bs):
    """a minus the others, with rounded rims."""
    def f(p):
        d = a(p)
        for b in bs: d = -_smin(-d, b(p), k)
        return d
    return f


def keep(k, a, *bs):
    """Intersection with rounded rims."""
    def f(p):
        d = a(p)
        for b in bs: d = -_smin(-d, -b(p), k)
        return d
    return f


def both(f): return lambda p: f(np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1))          # mirrored in x


def turnf(f, rot, pivot=(0, 0, 0), by=(0, 0, 0)):
    """The field turned round a pivot, then moved."""
    m, o, b = _m(rot), np.array(pivot, float), np.array(by, float); return lambda p: f((p - o - b) @ m + o)


def grow(f, r): return lambda p: f(p) - r


def ripple(f, amount, scale=6, seed=0):
    """Soft hand-made unevenness (sum of sines, so it is cheap and smooth)."""
    rnd = np.random.RandomState(seed); d = rnd.normal(size=(5, 3)); d = d / np.linalg.norm(d, axis=1)[:, None] * scale * rnd.uniform(.6, 1.5, (5, 1)); ph = rnd.uniform(0, 6.28, 5)
    return lambda p: f(p) + amount * np.sin(p @ d.T + ph).sum(1) / 2.5


def grad(f, p, e=1e-3):
    g = np.stack([f(p + np.eye(3)[i] * e) - f(p - np.eye(3)[i] * e) for i in range(3)], 1) / (2 * e); return g


def normals(f, p, e=1e-3): g = grad(f, p, e); return g / np.maximum(np.linalg.norm(g, axis=1), 1e-9)[:, None]


def onto(f, p, n=4):
    """Slides points onto the surface."""
    p = np.array(p, float)
    for _ in range(n): g = grad(f, p); p = p - np.clip(f(p), -.05, .05)[:, None] * g / np.maximum((g * g).sum(1), .05)[:, None]
    return p


def hit(f, org, d, far=3.0):
    """First surface point along a ray from outside, or None."""
    org, d = np.array(org, float), np.array(d, float); d = d / np.linalg.norm(d); t = 0
    for _ in range(300):
        v = f((org + d * t)[None])[0]
        if v < 1e-5: return org + d * t
        t += max(v * .6, 2e-5)
        if t > far: return None


# ---- meshing --------------------------------------------------------------------------------------------------------
def _split(V, T, C, marks):
    """Splits triangles at marked edges {(a, b): new vertex index}."""
    T2, C2 = [], []
    for t, c in zip(T, C):
        m = [marks.get((min(t[i], t[(i + 1) % 3]), max(t[i], t[(i + 1) % 3]))) for i in range(3)]; k = sum(x is not None for x in m)
        if k == 0: out = [t]
        elif k == 1: i = next(i for i in range(3) if m[i] is not None); a, b, d = t[i], t[(i + 1) % 3], t[(i + 2) % 3]; out = [(a, m[i], d), (m[i], b, d)]
        elif k == 2:
            i = next(i for i in range(3) if m[i] is not None and m[(i + 2) % 3] is not None); a, b, d = t[i], t[(i + 1) % 3], t[(i + 2) % 3]; p, q = m[i], m[(i + 2) % 3]; out = [(a, p, q)]
            out += [(p, b, d), (p, d, q)] if np.linalg.norm(V[p] - V[d]) < np.linalg.norm(V[b] - V[q]) else [(p, b, q), (b, d, q)]
        else: a, b, d = t; p, q, r = m; out = [(a, p, r), (p, b, q), (r, q, d), (p, q, r)]
        T2 += out; C2 += [c] * len(out)
    return T2, C2


def _edges(T): return {(min(t[i], t[(i + 1) % 3]), max(t[i], t[(i + 1) % 3])) for t in T for i in range(3)}


def _region(f, V, T, C, locked, r, color, fine):
    """Cuts the line r = 0 into the mesh and paints the inside (r < 0)."""
    for _ in range(3 if fine else 0):                                        # first make the triangles along the border small enough
        v = r(V); E = [(a, b) for a, b in _edges(T) if (v[a] > 0) != (v[b] > 0) and np.linalg.norm(V[a] - V[b]) > fine]
        if not E: break
        mid = onto(f, np.array([(V[a] + V[b]) / 2 for a, b in E])); marks = {e: len(V) + i for i, e in enumerate(E)}; V = np.vstack([V, mid]); T, C = _split(V, T, C, marks)
    v = r(V); best = {}
    for a, b in _edges(T):                                                   # then pull vertices that are nearly on the line onto it
        if (v[a] > 0) == (v[b] > 0): continue
        t = v[a] / (v[a] - v[b])
        for i, s in ((a, t), (b, 1 - t)):
            if s < .28 and i not in locked and s < best.get(i, (9,))[0]: best[i] = (s, V[a] + (V[b] - V[a]) * t)
    V = V.copy()
    for i, (_, p) in best.items(): V[i] = p
    v = r(V); ids = list(best); v[ids] = 0; new, marks = [], {}
    for a, b in sorted(_edges(T)):
        if v[a] * v[b] < 0:
            lo, hi, la = 0., 1., v[a]; t = la / (la - v[b])
            for _ in range(9):
                x = r((V[a] + (V[b] - V[a]) * t)[None])[0]
                if abs(x) < 1e-5: break
                if (x > 0) == (la > 0): lo = t
                else: hi = t
                t = (lo + hi) / 2
            marks[(a, b)] = len(V) + len(new); new.append(V[a] + (V[b] - V[a]) * t)
    if new: V = np.vstack([V, onto(f, np.array(new), 2)])
    T, C = _split(V, T, C, marks); v = np.concatenate([v, np.zeros(len(new))]); locked |= set(marks.values()) | set(ids)
    for i, t in enumerate(T):
        s = v[t[0]] + v[t[1]] + v[t[2]]
        if abs(s) < 1e-9: s = r(V[list(t)].mean(0)[None])[0]
        if s < 0: C[i] = color
    return V, T, C, locked


def mold(f, lo, hi, h, target, color=CREAM, regions=(), sym=False, fine=0, relax=5, eps=2e-3):
    """Meshes field f inside lo..hi at grid step h, thinned to about target triangles: (vertices, triangles, colours). regions: [(border field, colour), ...]
    painted in order; colour None cuts that piece away, an optional third value overrides fine (longest edge along the border)."""
    lo = np.array(lo, float); n = np.ceil((np.array(hi) - lo) / h).astype(int) + 1
    if sym: lo[0] = -h * (n[0] // 2 + .5); n[0] = 2 * (n[0] // 2) + 2
    ax = [lo[i] + np.arange(n[i]) * h for i in range(3)]; G = np.stack(np.meshgrid(*ax, indexing="ij"), -1).reshape(-1, 3)
    D = np.concatenate([f(G[i:i + 200000]) for i in range(0, len(G), 200000)]).reshape(n).astype(np.float32)
    g = openvdb.FloatGrid(float(h * 3)); g.copyFromArray(np.clip(D, -3 * h, 3 * h)); pts, quads = g.convertToQuads(0)
    V = onto(f, lo + np.array(pts, float) * h, 2); me = bpy.data.meshes.new("m"); me.from_pydata(V.tolist(), [], np.array(quads).tolist()); me.update(); o = lib._obj(me)
    q = np.array(quads); mid = V[q].mean(1)[::7]; cr = np.cross(V[q[::7, 1]] - V[q[::7, 0]], V[q[::7, 2]] - V[q[::7, 0]])
    if (cr * grad(f, mid)).sum() < 0: me.flip_normals()
    mod(o, 'TRIANGULATE')
    if target and tris(o) > target: mod(o, 'DECIMATE', ratio=target / tris(o), **(dict(use_symmetry=True, symmetry_axis='X') if sym else {}))
    V = np.array([v.co[:] for v in o.data.vertices]); T = [tuple(p.vertices) for p in o.data.polygons]; nb = [set() for _ in V]
    for a, b in _edges(T): nb[a].add(b); nb[b].add(a)
    for _ in range(relax):                                                   # even out the triangles without leaving the surface
        M = np.array([V[list(s)].mean(0) if s else V[i] for i, s in enumerate(nb)]); N = normals(f, V, eps); d = (M - V) * .5; V = onto(f, V + d - (d * N).sum(1)[:, None] * N, 2)
    bpy.data.objects.remove(o); C, locked = [color] * len(T), set()
    for r, c, *own in regions: V, T, C, locked = _region(f, V, T, C, locked, r, c, own[0] if own else fine)
    T, C = [t for t, c in zip(T, C) if c is not None], [c for c in C if c is not None]; used = sorted({i for t in T for i in t}); new = {i: j for j, i in enumerate(used)}
    return V[used], [tuple(new[i] for i in t) for t in T], C


def sculpt(f, *args, eps=2e-3, **kw):
    """mold() as an object, shaded with the field's own normals."""
    V, T, C = mold(f, *args, eps=eps, **kw); return skin(V, T, C, normals(f, V, eps))


def rim(V, T, near):
    """Vertices on open edges of a cut mesh for which near(points) holds."""
    n = {}
    for t in T:
        for i in range(3): e = (min(t[i], t[(i + 1) % 3]), max(t[i], t[(i + 1) % 3])); n[e] = n.get(e, 0) + 1
    ids = sorted({i for e, k in n.items() if k == 1 for i in e}); P = V[ids]; return P[near(P)]


def rows(R, colors, flip=False, closed=False):
    """Stitches equally long rows of points into a strip, smooth, one colour per band."""
    n = len(R[0]); V = np.vstack(R); T, C = [], []
    for j in range(len(R) - 1):
        for i in range(n if closed else n - 1):
            a, b, c, d = j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i
            for t in ((a, b, c), (a, c, d)):
                if np.linalg.norm(np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]])) > 1e-10: T.append(t[::-1] if flip else t); C.append(colors[min(j, len(colors) - 1)])
    N = np.zeros_like(V)
    for t in T:
        c = np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]])
        for i in t: N[i] += c
    return skin(V, T, C, N / np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None])


def bead(c, r, rot=(0, 0, 0), color=CREAM, seg=6, rings=4):
    """A very cheap round thing with perfect normals."""
    r = np.array(r if hasattr(r, "__len__") else (r,) * 3, float); m = _m(rot); D = [(0, 0, -1)]
    for j in range(1, rings):
        a = math.pi * j / rings
        for i in range(seg): t = 2 * math.pi * (i + .5 * (j % 2)) / seg; D.append((math.sin(a) * math.cos(t), math.sin(a) * math.sin(t), -math.cos(a)))
    D = np.array(D + [(0, 0, 1)]); last = len(D) - 1; T = [(0, 1 + (i + 1) % seg, 1 + i) for i in range(seg)] + [(last, last - seg + i, last - seg + (i + 1) % seg) for i in range(seg)]
    for j in range(rings - 2):
        o = 1 + j * seg
        for i in range(seg):
            a, b, e, d = o + i, o + (i + 1) % seg, o + seg + (i + 1) % seg, o + seg + i; T += [(a, b, d), (b, e, d)] if j % 2 else [(a, b, e), (a, e, d)]
    N = D / r; N = N / np.linalg.norm(N, axis=1)[:, None]; return skin(np.array(c) + (D * r) @ m.T, T, [color] * len(T), N @ m.T)


def skin(V, T, C, N):
    """Mesh from vertices, triangles, a colour per triangle and a normal per vertex."""
    me = bpy.data.meshes.new("m"); me.from_pydata([tuple(v) for v in V], [], [tuple(int(i) for i in t) for t in T]); me.update(); o = lib._obj(me); paint(o, CREAM); at = me.color_attributes["Col"]
    for p, c in zip(me.polygons, C):
        for li in p.loop_indices: at.data[li].color_srgb = (*c[:3], 1)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set_from_vertices([tuple(n) for n in N]); return o


# ---- things that lie on a surface -----------------------------------------------------------------------------------
def patch(f, at, r, color, n=14, aspect=1, turn=0, wobble=.0, up=.0015, seed=0, rings=1):
    """A round painted spot lying on field f at the surface point nearest to at."""
    p = onto(f, np.array([at]), 8)[0]; nrm = normals(f, p[None])[0]; a = np.cross(nrm, (0, 0, 1) if abs(nrm[2]) < .9 else (0, 1, 0)); a /= np.linalg.norm(a); b = np.cross(nrm, a); rnd = random.Random(seed); ph = rnd.random() * 6.28
    V = [p]; t0 = math.radians(turn)
    for j in range(1, rings + 1):
        for i in range(n):
            t = 2 * math.pi * i / n; rr = r * j / rings * (1 + wobble * math.sin(2 * t + ph) + wobble * .6 * math.sin(3 * t + ph * 2)); x, y = rr * math.cos(t) * aspect, rr * math.sin(t); V.append(p + a * (x * math.cos(t0) - y * math.sin(t0)) + b * (x * math.sin(t0) + y * math.cos(t0)))
    V = onto(f, np.array(V), 5); N = normals(f, V); T = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]
    for j in range(rings - 1):
        for i in range(n): q, w, k = 1 + j * n + i, 1 + j * n + (i + 1) % n, n; T += [(q, q + k, w + k), (q, w + k, w)]
    V = V + N * up; t = T[0]
    if np.dot(np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]]), N[0]) < 0: T = [(t[0], t[2], t[1]) for t in T]
    return skin(V, T, [color] * len(T), N)


def face_to(o, d):
    """Turns a flat piece round if it looks away from direction d."""
    if sum((p.normal * p.area for p in o.data.polygons), Vector()).dot(Vector(d)) < 0: o.data.flip_normals()
    return o


def settle(o, ground, up=.0012):
    """Lays a small patch on the real triangles of ground instead of the perfect surface above them."""
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromPolygons([v.co[:] for v in ground.data.vertices], [p.vertices[:] for p in ground.data.polygons]); me = o.data; n = sum((p.normal for p in me.polygons), Vector()).normalized()
    for v in me.vertices:
        at = tree.ray_cast(v.co + n * .02, -n)[0]
        if at: v.co = at + n * up
    return o


def ribbon(f, pts, width, color, up=.002, steps=4, widths=None, closed=False, thick=0):
    """A painted stripe (or with thick a raised strap) that follows points over field f."""
    P = [Vector(p) for p in pts]; n = len(P); W = list(widths) if widths else [width] * n; Q, S = [], []
    for i in range(n if closed else n - 1):
        g = lambda k: P[k % n] if closed else P[min(max(k, 0), n - 1)]
        for s in range(steps):
            t = s / steps; a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2); Q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)); S.append(W[i] * (1 - t) + W[(i + 1) % n] * t)
    if not closed: Q.append(P[-1]); S.append(W[-1])
    Q = onto(f, np.array([q[:] for q in Q]), 6); N = normals(f, Q); m = len(Q)
    D = np.array([Q[(i + 1) % m if closed else min(i + 1, m - 1)] - Q[(i - 1) % m if closed else max(i - 1, 0)] for i in range(m)]); side = np.cross(D, N); side /= np.maximum(np.linalg.norm(side, axis=1), 1e-9)[:, None]; S = np.array(S)[:, None] / 2
    L, R = onto(f, Q + side * S, 4), onto(f, Q - side * S, 4); NL, NR = normals(f, L), normals(f, R); T, k = [], (m if closed else m - 1)
    if thick:
        V = np.vstack([L, L + NL * thick, R + NR * thick, R]); NN = np.vstack([side, (NL + side * .8), (NR - side * .8), -side]); rows = 3
    else: V = np.vstack([L + NL * up, R + NR * up]); NN = np.vstack([NL, NR]); rows = 1
    for j in range(rows):
        for i in range(k): a, b, c, d = j * m + i, j * m + (i + 1) % m, (j + 1) * m + (i + 1) % m, (j + 1) * m + i; T += [(a, b, c), (a, c, d)]
    if thick and not closed: T += [(0, m, 2 * m), (0, 2 * m, 3 * m), (m - 1, 3 * m - 1, 2 * m - 1), (m - 1, 4 * m - 1, 3 * m - 1)]
    top = [t for t in T if rows // 2 == min(t) // m or rows == 1]; e = np.array([np.cross(V[b] - V[a], V[c] - V[a]) for a, b, c in top])
    if sum(np.dot(x, N[t[0] % m]) for x, t in zip(e, top)) < 0: T = [(t[0], t[2], t[1]) for t in T]
    NN = NN / np.maximum(np.linalg.norm(NN, axis=1), 1e-9)[:, None]; return skin(V, T, [color] * len(T), NN)


def globe(c, r, color=CREAM, rows=8, cols=12, el=(-180, 180), squash=(1, 1, 1), tilt=0, rim=0):
    """Part of a ball made of slices that meet at two poles on the x axis: el = first and last slice, degrees up from the front (-y).
    With rim the first slice gets a rounded edge of that thickness (eyelids)."""
    el0, el1 = el; full = el1 - el0 >= 359; V, N, T = [], [], []; cs = [(el0 + (el1 - el0) * j / cols, r) for j in range(cols + (0 if full else 1))]
    if rim: cs = [(el0 + 1.5, r - rim * 2), (el0 - 1.5, r - rim * 1.3), (el0 - 2.5, r - rim * .5)] + cs
    for j, (e, rr) in enumerate(cs):
        a = math.radians(e)
        for i in range(rows + 1):
            b = math.pi * i / rows; d = Vector((math.cos(b), -math.sin(b) * math.cos(a), math.sin(b) * math.sin(a)))
            n = d.copy()
            if rim and j < 3: t = Vector((0, -math.sin(a), -math.cos(a))); n = (d * (-.3, .2, .8)[j] + t * (.7, 1, .6)[j] * math.sin(b)).normalized()
            q = Matrix.Rotation(math.radians(tilt), 3, 'Y'); p, n = q @ (d * rr), q @ n; V.append(Vector(c) + Vector((p.x * squash[0], p.y * squash[1], p.z * squash[2]))); N.append(n)
    m = len(cs); k = rows + 1
    for j in range(m if full else m - 1):
        for i in range(rows):
            a, b, e, g = j * k + i, j * k + i + 1, ((j + 1) % m) * k + i + 1, ((j + 1) % m) * k + i
            if i == 0: T.append((a, e, b))
            elif i == rows - 1: T.append((a, g, b))
            else: T += [(a, g, e), (a, e, b)]
    V, N = np.array([v[:] for v in V]), np.array([n[:] for n in N]); t = T[len(T) // 2]
    if np.dot(np.cross(V[t[1]] - V[t[0]], V[t[2]] - V[t[0]]), N[t[0]]) < 0: T = [(a, c, b) for a, b, c in T]
    return skin(V, T, [color] * len(T), N)


def dab(o, color, inside):
    """Paints faces whose centre satisfies inside(centre)."""
    at = o.data.color_attributes["Col"]
    for p in o.data.polygons:
        if inside(p.center):
            for li in p.loop_indices: at.data[li].color_srgb = (*color[:3], 1)
    return o


# ---- baked light ----------------------------------------------------------------------------------------------------
def lit(o, least=.8):
    """Keeps the baked shadow on this piece from getting darker than least (dial faces, eyes)."""
    at = o.data.attributes.get("Lit") or o.data.attributes.new("Lit", 'FLOAT', 'CORNER'); at.data.foreach_set("value", [least] * len(at.data)); return o


def _bake(objs, **kw):
    plain_bake(objs, **kw)
    for o in objs:
        k = o.data.attributes.get("Lit")
        if not k: continue
        at = o.data.color_attributes["Col"]
        for d, m in zip(at.data, k.data):
            if d.color_srgb[3] < m.value: d.color_srgb = (*d.color_srgb[:3], m.value)
        o.data.attributes.remove(k)


plain_bake = lib.bake_ao; lib.bake_ao = _bake


# ---- triangles nobody can see --------------------------------------------------------------------------------------
def _tree(pieces):
    vs, fs = [], []
    for o in pieces: b = len(vs); vs += [v.co.copy() for v in o.data.vertices]; fs += [[b + i for i in p.vertices] for p in o.data.polygons]
    return BVHTree.FromPolygons(vs, fs)


def _depth(pieces, spot):
    """How far point spot lies under the nearest surface of the pieces, negative outside."""
    at, n, _, d = _tree(pieces).find_nearest(Vector(spot)); return d if (Vector(spot) - at).dot(n) < 0 else -d


def shed(parts, floor=False, limbs=(), balls=()):
    """Drops the faces that no eye outside can reach, so the budget goes to what shows. Only pieces of the same object hide each other,
    so anything may still turn at its joint. floor: it stands on z = 0; an eye that looks up at it is above the ground and half a metre to the side. limbs: {object: (parent, joint)}, loses the end that stays sunk
    in its parent at every angle. balls: {object: [(centre, radius), ...]} of turning eyeballs that cover what is inside them."""
    dirs = []; balls = dict(balls)
    for i in range(240): z = 1 - 2 * (i + .5) / 240; r = math.sqrt(1 - z * z); a = i * 2.39996; dirs.append(Vector((r * math.cos(a), r * math.sin(a), z)))
    for n, (p, joint) in dict(limbs).items(): balls[n] = balls.get(n, []) + [(joint, _depth(parts[p], joint) - .003)]
    for name, pieces in parts.items():
        tree = _tree(pieces)

        def escapes(at, d):
            for _ in range(24):
                q, n, _, _ = tree.ray_cast(at, d)
                if q is None: return not floor or d.z >= 0 or at.z * math.hypot(d.x, d.y) > -.5 * d.z
                if n.dot(d) > 0: return False
                at = q + d * 2e-5
            return False

        def seen(o, p):
            c = [o.data.vertices[i].co for i in p.vertices]; hemi = [d for d in dirs if d.dot(p.normal) > .02]
            if any(r > 0 and all((v - Vector(m)).length < r for v in c) for m, r in balls.get(name, [])): return False
            for i in range(1, len(c) - 1):
                a, u, w = c[0], c[i], c[i + 1]; mid = (a + u + w) / 3; k = min(6, max(2, math.ceil(max((a - u).length, (u - w).length, (w - a).length) / .02)))
                for x in range(k + 1):
                    for y in range(k + 1 - x):
                        s = mid + ((a * (k - x - y) + u * x + w * y) / k - mid) * .96 + p.normal * 2e-4
                        if any(escapes(s, d) for d in hemi): return True
            return False
        for o in list(pieces):
            me = o.data; gone = [p.index for p in me.polygons if not seen(o, p)]
            if not gone: continue
            if len(gone) == len(me.polygons): pieces.remove(o); bpy.data.objects.remove(o); continue
            kill = set(gone); keep_n = [tuple(me.corner_normals[l].vector) for p in me.polygons if p.index not in kill for l in p.loop_indices]
            bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context='FACES'); bm.to_mesh(me); bm.free(); me.normals_split_custom_set(keep_n)
    return parts


# ---- painted materials ----------------------------------------------------------------------------------------------
def by_normal(o, fn):
    """Paints with smooth corner normals: fn(co, normal, rgb) -> rgb or None."""
    me = o.data; at = me.color_attributes["Col"]; ns = me.corner_normals
    for l in me.loops:
        c = fn(me.vertices[l.vertex_index].co, Vector(ns[l.index].vector), tuple(at.data[l.index].color_srgb[:3]))
        if c: at.data[l.index].color_srgb = (*[min(1, max(0, x)) for x in c[:3]], 1)
    return o


def ramp(stops, t):
    for (a, ca), (b, cb) in zip(stops, stops[1:]):
        if t <= b: return mix(ca, cb, min(1, max(0, (t - a) / (b - a))))
    return stops[-1][1]


def metal(o, base=BRIGHT, shine=hexc("FFE9AC"), deep=None, sun=(-.45, -.75, .50)):
    """Painted reflections: bright sky on top, a thin dark horizon line, a warm bounce underneath, and a streak of light towards sun."""
    deep = deep or mix(base, hexc("6A2A22"), .62); sun = Vector(sun).normalized(); st = [(-1, mix(base, deep, .55)), (-.60, mix(base, hexc("FF9A50"), .18)), (-.30, deep), (-.12, mix(base, deep, .35)), (.15, base), (.55, mix(base, shine, .35)), (.80, shine), (1, mix(base, shine, .55))]

    def f(co, n, c):
        if is_key(c): return None
        g = max(0, n.dot(sun)); return mix(ramp(st, n.z), shine, min(1, 1.05 * g ** 5))
    return by_normal(o, f)


def dome(c, n, r, color=BRASS, seg=6, tall=.7):
    """Rivet, button, stud: half a ball on a surface."""
    n = Vector(n).normalized(); a = n.orthogonal().normalized(); b = n.cross(a); V, N = [], []
    for e in (0, 48):
        for i in range(seg): t = 2 * math.pi * i / seg; d = (a * math.cos(t) + b * math.sin(t)) * math.cos(math.radians(e)); V.append(Vector(c) + d * r + n * (math.sin(math.radians(e)) * r * tall)); N.append((d * (1 if e else .8) + n * (math.sin(math.radians(e)) + .35)).normalized())
    V.append(Vector(c) + n * r * tall); N.append(n); T = []
    for i in range(seg): j = (i + 1) % seg; T += [(i, j, seg + j), (i, seg + j, seg + i), (seg + i, seg + j, 2 * seg)]
    return skin(np.array([v[:] for v in V]), T, [color] * len(T), np.array([v[:] for v in N]))


# ---- joints with a tilt ---------------------------------------------------------------------------------------------
def tilt_joint(name, turns):
    """After finish(): gives objects a rest rotation (so a code-side turn round their own axis follows the tilt) and exports again. turns: {object: matrix}."""
    for n, m in turns.items(): o = bpy.data.objects[n]; m = m.to_3x3(); o.data.transform(m.inverted().to_4x4()); o.rotation_euler = m.to_euler()
    for o in bpy.context.scene.objects: o.select_set(o.type in {'MESH', 'EMPTY'})
    bpy.context.view_layer.update(); bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_mesh_modifiers=True, colors_type='SRGB', prioritize_active_color=True, bake_anim=False, add_leaf_bones=False)


# ---- extra pictures -------------------------------------------------------------------------------------------------
def shots(name, views, pose=None, size=640, cols=3, look=None, wide=1):
    """After finish(): more views of the model, optionally posed, in Captures/art/<name>.png.
    views: [(yaw, pitch[, zoom]), ...] or {"eye": (x, y, z), "at": (x, y, z), "fov": degrees}. pose: {object: (rx, ry, rz)} added to the rest pose."""
    sc = bpy.context.scene; cam = sc.camera; keepers = {}; pv = bpy.data.materials["pv"]; pv.use_backface_culling = True                        # as the engine does
    if os.environ.get("BS_CHECK") and "chk" not in pv.node_tree.nodes:                                          # BS_CHECK=1 shows faces that look the wrong way in magenta
        nt = pv.node_tree; out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); old = out.inputs[0].links[0].from_socket; g = nt.nodes.new("ShaderNodeNewGeometry"); e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (1, 0, 1, 1); m = nt.nodes.new("ShaderNodeMixShader"); m.name = "chk"; nt.links.new(g.outputs["Backfacing"], m.inputs[0]); nt.links.new(old, m.inputs[1]); nt.links.new(e.outputs[0], m.inputs[2]); nt.links.new(m.outputs[0], out.inputs[0])
    if os.environ.get("BS_CHECK"): pv.use_backface_culling = False
    for n, r in (pose or {}).items(): o = bpy.data.objects[n]; keepers[n] = o.rotation_euler.copy(); o.rotation_euler = [math.radians(a) for a in r]
    bpy.context.view_layer.update(); obs = [o for o in sc.objects if o.type == 'MESH' and not o.hide_render]; pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]; lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)]); mid = Vector(look) if look else (lo + hi) / 2; rad = (hi - lo).length / 2
    W = int(size * wide); sc.render.resolution_x = W; sc.render.resolution_y = size; ims = []; cam.data.clip_start = .01; cam.data.clip_end = 200
    for i, v in enumerate(views):
        if isinstance(v, dict): cam.data.sensor_fit = 'VERTICAL'; cam.data.lens_unit = 'FOV'; cam.data.angle_y = math.radians(v["fov"]); e = Vector(v["eye"]); d = e - Vector(v["at"]); cam.location = e
        else: cam.data.sensor_fit = 'AUTO'; cam.data.lens_unit = 'MILLIMETERS'; cam.data.lens = 60; yaw, pit = math.radians(v[0]), math.radians(v[1]); d = Vector((math.sin(yaw) * math.cos(pit), -math.cos(yaw) * math.cos(pit), math.sin(pit))); cam.location = mid + d * rad * 3.6 / (v[2] if len(v) > 2 else 1)
        cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); f = os.path.join(PREVIEW, f"{name}_{i}.png"); sc.render.filepath = f; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); a = np.empty(size * W * 4, dtype=np.float32); im.pixels.foreach_get(a); ims.append(a.reshape(size, W, 4)); os.remove(f)
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    rows = [np.concatenate(ims[i:i + cols], 1) for i in range(0, len(ims), cols)]; a = np.concatenate(rows[::-1], 0); im = bpy.data.images.new("pv", a.shape[1], a.shape[0]); im.pixels.foreach_set(a.ravel()); im.filepath_raw = os.path.join(PREVIEW, name + ".png"); im.file_format = 'PNG'; im.save()
    for n, r in keepers.items(): bpy.data.objects[n].rotation_euler = r


def stage(name, cast, views, tints=None, **kw):
    """Photographs exported models together: cast = [(model, location, rotation, scale or (x, y, z)[, parts to hide[, pose]]), ...]."""
    start(name)
    for model, loc, rot, sc, *more in cast:
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, model + ".fbx")); new = [o for o in bpy.data.objects if o not in old]; s3 = sc if hasattr(sc, "__len__") else (sc,) * 3
        holder = bpy.data.objects.new("holder", None); bpy.context.scene.collection.objects.link(holder); holder.matrix_world = Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*s3, 1))
        for o in new:
            b = o.name.split(".")[0]
            if more and b in more[0]: o.hide_render = True
            if len(more) > 1 and b in more[1]: o.rotation_euler = [a + math.radians(d) for a, d in zip(o.rotation_euler, more[1][b])]
            if o.parent is None: o.parent = holder; o.matrix_parent_inverse = Matrix.Identity(4)
    bpy.context.view_layer.update(); render_preview(name, 64, *([tints] if tints else [])); shots(name, views, **kw)
