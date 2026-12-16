"""Extra helpers for the places: ribbons, leaf masses, planks, stones, windows, hand lettering, and a finishing pass with soft foliage normals."""
import colorsys
from lib import *

UP = Vector((0, 0, 1))
SUN = Vector((-.45, -.5, .74)).normalized()  # where the painted light comes from
COOL, WARM = hexc("3B4A72"), hexc("FFE7B4")
rnd, uni = random.random, random.uniform


# ---- colour ---------------------------------------------------------------------------------------------------------
def vary(c, v=.05, h=.015):
    """A neighbouring mix of the same pigment."""
    a, s, b = colorsys.rgb_to_hsv(*c); return colorsys.hsv_to_rgb((a + uni(-h, h)) % 1, min(1, max(0, s + uni(-v, v))), min(1, max(0, b + uni(-v, v))))


def ramp(stops, t):
    """Colour along [c0, c1, ...] for t in 0..1."""
    t = min(.9999, max(0, t)) * (len(stops) - 1); i = int(t); return mix(stops[i], stops[i + 1], t - i)


def paint_fn(o, fn):
    """lib.paint_fn with shaded (smooth) normals, so light can be painted on without showing the facets."""
    me = o.data; at = me.color_attributes["Col"]; ns = [c.vector.copy() for c in me.corner_normals]
    for l in me.loops:
        c = fn(me.vertices[l.vertex_index].co, ns[l.index], tuple(at.data[l.index].color_srgb[:3]))
        if c: at.data[l.index].color_srgb = (*[min(1, max(0, x)) for x in c[:3]], 1)
    return o


# ---- meshes ---------------------------------------------------------------------------------------------------------
def vmesh(verts, faces, colors, soft=None):
    """Mesh with one colour per vertex, and optionally one lighting normal per vertex."""
    me = bpy.data.meshes.new("m"); me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces]); me.update(); o = wrap(me); paint(o, CREAM)
    at = me.color_attributes["Col"]
    for l in me.loops: at.data[l.index].color_srgb = (*[min(1, max(0, x)) for x in colors[l.vertex_index][:3]], 1)
    for p in me.polygons: p.use_smooth = True
    if soft: set_soft(o, soft)
    return o


def wrap(me): o = bpy.data.objects.new("part", me); bpy.context.scene.collection.objects.link(o); return o


def set_soft(o, normals):
    """Remembers lighting normals (a list, or fn(co)) that done() turns into real split normals."""
    me = o.data; at = me.attributes.get("soft") or me.attributes.new("soft", 'FLOAT_VECTOR', 'POINT')
    for i, v in enumerate(me.vertices): at.data[i].vector = Vector(normals(v.co) if callable(normals) else normals[i]).normalized()
    return o


def xform(objs, loc=(0, 0, 0), rot=(0, 0, 0), scale=1):
    """move() for one piece or a list, which also turns the lighting normals."""
    many = isinstance(objs, (list, tuple)); r = Euler([math.radians(a) for a in rot]).to_matrix()
    for o in (objs if many else [objs]):
        move(o, loc, rot, scale); at = o.data.attributes.get("soft")
        if at:
            for d in at.data: d.vector = r @ Vector(d.vector)
    return objs


def bend(objs, fn):
    """Moves every vertex through fn(co) -> co."""
    for o in (objs if isinstance(objs, (list, tuple)) else [objs]):
        for v in o.data.vertices: v.co = fn(v.co)
        o.data.update()
    return objs


def cut(o, *heights, normal=(0, 0, 1)):
    """Adds edge loops at these heights so paint can change crisply there."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    for h in heights: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector(normal) * h, plane_no=normal)
    bm.to_mesh(o.data); bm.free(); o.data.update(); return o


def weld(objs, d=.002):
    """Joins pieces and merges touching corners, keeping each face's own paint."""
    o = join(objs); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=d); bm.to_mesh(o.data); bm.free(); o.data.update(); return o


def outward(o):
    """Makes every face of a closed shape point outwards."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); o.data.update(); return o


def stain(o, f, color):
    """Paints where f(co) < 0 with a crisp edge, by cutting the mesh along f = 0. color: rgb, or fn(co, rgb) -> rgb."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=[q for q in bm.faces if len(q.verts) > 3]); d = {v: f(v.co) for v in bm.verts}; span = max(abs(x) for x in d.values()) * 1e-3
    for v in d: d[v] = 0 if abs(d[v]) < span else d[v]
    for e in list(bm.edges):
        a, b = e.verts
        if d[a] * d[b] < 0: t = d[a] / (d[a] - d[b]); d[bmesh.utils.edge_split(e, a, t)[1]] = 0
    for q in list(bm.faces):
        z = [v for v in q.verts if d[v] == 0]
        if len(z) >= 2 and len(q.verts) > 3: bmesh.utils.face_split(q, z[0], z[1])
    bmesh.ops.triangulate(bm, faces=[q for q in bm.faces if len(q.verts) > 3]); bm.faces.index_update()
    tagged = {q.index for q in bm.faces if sum(d[v] for v in q.verts) < 0}; bm.to_mesh(o.data); bm.free(); me = o.data; me.update(); at = me.color_attributes["Col"]
    for p in me.polygons:
        if p.index in tagged:
            for li in p.loop_indices: c = color(me.vertices[me.loops[li].vertex_index].co, tuple(at.data[li].color_srgb[:3])) if callable(color) else color; at.data[li].color_srgb = (*[min(1, max(0, x)) for x in c[:3]], 1)
    return o


def lose(o, test):
    """Deletes faces whose centre passes test(co, normal)."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if test(f.calc_center_median(), f.normal)], context='FACES'); bm.to_mesh(o.data); bm.free(); o.data.update(); return o


def spline(points, n):
    """n + 1 points on a smooth curve through points, evenly spaced by parameter."""
    P = [Vector(p) for p in points]; m = len(P) - 1; out = []
    for k in range(n + 1):
        x = k / n * m; i = min(int(x), m - 1); t = x - i; p0, p1, p2, p3 = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, m)]
        out.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    return out


def tangents(P): return [(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized() for i in range(len(P))]


def ribbon(P, width, color, face, fold=0, soft=None, both=True):
    """A strip along P that shows its face towards `face`. width(t), color(t, u) with u = -1..1 across. fold lifts the middle. Both sides get geometry."""
    T = tangents(P); n = len(P); vs, cs, sn, back = [], [], [], []; us = (-1, 0, 1) if fold else (-1, 1); tip = width(1) < 1e-3
    for i, p in enumerate(P):
        t = i / (n - 1); f = Vector(face(t) if callable(face) else face); side = T[i].cross(f); side = side.normalized() if side.length > 1e-6 else Vector((1, 0, 0)); nrm = side.cross(T[i]).normalized(); w = width(t)
        for u in ((0,) if tip and i == n - 1 else us): vs.append(p + side * u * w * .5 + nrm * (fold * w * (1 - abs(u)))); cs.append(color(t, u)); sn.append(Vector(soft(p, nrm, t)) if soft else nrm); back.append(nrm)
    k = len(us); fs = []
    for i in range(n - 1):
        for j in range(k - 1):
            a = i * k + j
            if tip and i == n - 2: fs.append((a, a + 1, (n - 1) * k))
            else: fs.append((a, a + 1, a + k + 1, a + k))
    if both:
        m = len(vs); fs += [tuple(m + x for x in reversed(f)) for f in fs]; vs += [v - n * .003 for v, n in zip(vs, back)]; cs += cs; sn += sn if soft else [-x for x in sn]
    return vmesh(vs, fs, cs, sn)


def dab(at, axis, normal, size, color, tipcolor=None, soft=None, width=.42, both=True, curl=.12):
    """One leaf-shaped brush dab: a curled diamond of 2 triangles a side, pointing along axis."""
    axis = Vector(axis).normalized(); normal = Vector(normal); side = axis.cross(normal).normalized(); n = side.cross(axis).normalized(); tipcolor = tipcolor or color; mid = mix(color, tipcolor, .45)
    vs = [at, at + (axis * .45 + side * width * .5) * size, at + (axis - n * curl) * size, at + (axis * .45 - side * width * .5) * size]; cs = [color, mid, tipcolor, mid]
    fs = [(0, 1, 2), (0, 2, 3)]; s = [Vector(soft or n)] * 4
    if both: fs += [(6, 5, 4), (7, 6, 4)]; vs = vs + [v - n * .004 for v in vs]; cs = cs + cs; s = s + s
    return vs, fs, cs, s


def dabs(items):
    """Joins many dab() results into one mesh."""
    vs, fs, cs, sn = [], [], [], []
    for v, f, c, s in items: b = len(vs); vs += v; fs += [tuple(b + i for i in q) for q in f]; cs += c; sn += s
    return vmesh(vs, fs, cs, sn)


# ---- foliage --------------------------------------------------------------------------------------------------------
def lump(p, seed, amount=.18, scale=1.4): return 1 + noise.noise(Vector(p) * scale + Vector((seed * 3.1, seed * 5.7, seed * 1.3))) * amount * 2


def leaf_masses(blobs, tones, size=.5, cover=1.0, sub=2, lumpy=.16, center=None, hang=.6, core=.86, width=(.5, .72)):
    """Clustered leaf masses. blobs: [(loc, radii)], tones: [shade, middle, light, glint]. Dark soft cores, shingled all over with big curled leaf dabs: painted light above, cool shade beneath."""
    center = Vector(center) if center else sum((Vector(b[0]) for b in blobs), Vector()) / len(blobs); out, items = [], []

    def inside(p, skip, k):
        return any(j != skip and sum(((p[i] - c[i]) / r[i]) ** 2 for i in range(3)) < k for j, (c, r) in enumerate(blobs))

    def shine(n, p): return min(1, max(0, n.dot(SUN) * .5 + .5 + noise.noise(p * 1.3) * .2))
    for k, (c, r) in enumerate(blobs):
        c = Vector(c); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1); vs, cs, sn = [], [], []
        for v in bm.verts:
            d = v.co.normalized(); p = c + Vector((d.x * r[0], d.y * r[1], d.z * r[2])) * lump(d * 2, k, lumpy) * core
            n = (Vector((d.x / r[0], d.y / r[1], d.z / r[2])).normalized() + (p - center).normalized() * .4).normalized(); vs.append(p); sn.append(n); cs.append(ramp(tones[:3], shine(n, p) * .8))
        bm.verts.index_update(); fs = [tuple(v.index for v in f.verts) for f in bm.faces]; bm.free()
        fs = [f for f in fs if not all(inside(vs[i], k, .6) for i in f)]; used = sorted({i for f in fs for i in f}); idx = {a: b for b, a in enumerate(used)}
        if fs: out.append(vmesh([vs[i] for i in used], [tuple(idx[i] for i in f) for f in fs], [cs[i] for i in used], [sn[i] for i in used]))
        area = 4 * math.pi * ((r[0] * r[1]) ** 1.6 / 3 + (r[0] * r[2]) ** 1.6 / 3 + (r[1] * r[2]) ** 1.6 / 3) ** (1 / 1.6); count = int(area / (size * size * .68 * sum(width) / 2) * cover); spin = rnd() * 6
        for i in range(count):
            z = 1 - 2 * (i + .5) / count; q = math.sqrt(1 - z * z); a = i * 2.39996 + spin; d = Vector((q * math.cos(a), q * math.sin(a), z)); p = c + Vector((d.x * r[0], d.y * r[1], d.z * r[2])) * lump(d * 2, k, lumpy) * (core + .02)
            if inside(p, k, .8) or d.z < -.85: continue
            n = Vector((d.x / r[0], d.y / r[1], d.z / r[2])).normalized(); flat = Vector((d.x, d.y, 0)); out_ = flat.normalized() if flat.length > .15 else Vector((math.cos(a), math.sin(a), 0)); down = out_ * max(0, n.z) - UP * math.sqrt(max(0, 1 - n.z * n.z)); side = n.cross(down)
            axis = (down * hang + side * uni(-.75, .75) + n * uni(.25, .6)).normalized(); soft = (n + (p - center).normalized() * .4 + UP * .1).normalized(); l = shine(soft, p); base = ramp(tones[:3], min(1, l * 1.0 + uni(-.14, .1))); tip = mix(ramp(tones, min(1, l * 1.02 + uni(-.08, .14))), tones[3], .25 * l * l)
            items.append(dab(p - axis * size * .25, axis, n, size * uni(.8, 1.25), mix(base, tones[0], .22), tip, soft, width=uni(*width)))
    return out + [dabs(items)]


def arc(root, lean, length, a0, a1, n, ease=1.0):
    """n + 1 points of a stem that starts a0 degrees off vertical and bends to a1, towards the compass angle `lean`."""
    d = Vector((math.cos(lean), math.sin(lean), 0)); P = [Vector(root)]
    for i in range(n): q = math.radians(a0 + (a1 - a0) * ((i + .5) / n) ** ease); P.append(P[-1] + (UP * math.cos(q) + d * math.sin(q)) * length / n)
    return P


def blade(root, lean, length, width, color, segs=4, a0=4, a1=60, twist=0, shape=None, ease=1.0):
    """One bent blade, one-sided: Bumber/Foliage draws both faces. color(t). shape(t) scales the width, 0 at the tip makes a point. Lit as if it were open ground, so a bed of them glows."""
    d = Vector((math.cos(lean), math.sin(lean), 0)); f = Vector((-math.sin(lean) * math.sin(twist) + d.x * math.cos(twist), math.cos(lean) * math.sin(twist) + d.y * math.cos(twist), .25)); s = (UP * .8 + d * .45).normalized()
    shape = shape or (lambda t: 0 if t == 1 else min(1, .72 + t) * (1 if t < .6 else 1 - (t - .6) * 1.1))
    return ribbon(arc(root, lean, length, a0, a1, segs, ease), lambda t: width * shape(t), lambda t, u: color(t), f, soft=lambda p, n, t: (s + n * (.3 if n.z > 0 else -.3)), both=False)


# ---- joinery --------------------------------------------------------------------------------------------------------
def beam(a, b, w, t, color=WOOD, up=None, bevel=0, taper=1, seg=1, ends=True):
    """A plank from a to b, w wide and t thick; `up` is the thickness direction. ends=False leaves out end faces nobody will see."""
    a, b = Vector(a), Vector(b); d = b - a; L = d.length; d.normalize(); up = Vector(up) if up else (UP if abs(d.z) < .9 else Vector((0, -1, 0))); s = d.cross(up).normalized(); n = s.cross(d).normalized(); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: k = taper if v.co.z > 0 else 1; v.co = Vector((v.co.x * w * k, v.co.y * t * k, v.co.z * L))
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(w, t) * .4), segments=seg, profile=.6, affect='EDGES', clamp_overlap=True)
    if not ends: bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.calc_center_median().z) > L * .499], context='FACES')
    m = Matrix((s, n, d)).transposed().to_4x4(); m.translation = (a + b) / 2; bm.transform(m); me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free()
    if me.polygons and m.to_3x3().determinant() < 0: me.flip_normals()
    o = wrap(me); paint(o, color); return o


def pillow(at, normal, w, h, depth, color, up=UP, inset=.22, spin=0):
    """A raised stone or patch on a wall: 10 triangles, no back."""
    n = Vector(normal).normalized(); s = Vector(up).cross(n).normalized(); u = n.cross(s).normalized(); at = Vector(at)
    if spin: s, u = s * math.cos(spin) + u * math.sin(spin), u * math.cos(spin) - s * math.sin(spin)
    j = lambda: uni(.86, 1.08); c = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; o = [(x * w * .5 * j(), y * h * .5 * j()) for x, y in c]; m = min(w, h) * inset
    base = [at + s * x + u * y - n * .02 for x, y in o]; top = [at + s * (x - math.copysign(m, x)) + u * (y - math.copysign(m, y)) + n * depth for x, y in o]
    edge = mix(color, COOL, .22); return vmesh(base + top, [(4, 5, 6, 7)] + [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)], [edge] * 4 + [color, color, mix(color, WARM, .18), mix(color, WARM, .18)])


def window(w=.8, h=1.1, arch=True, frame=CREAM, sill=True, cross=True, depth=.12, shutters=None, seg=6):
    """A chunky window facing -Y with its sill centre at the origin. Returns (wood pieces, glowing panes)."""
    if arch:
        r = w / 2; top = [(r * math.cos(a), h - r + r * math.sin(a)) for a in (math.pi * k / seg for k in range(seg + 1))]; out = [(-r, 0), (r, 0)] + top
    else: out = [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)]
    pane = vmesh([(x, -.035, z) for x, z in out], [tuple(range(len(out)))], [mix(hexc("FFB84A"), hexc("FFE9A0"), min(1, z / h)) for x, z in out]); f = .11 * max(w, .7); wood = []
    n = len(out); vs, fs = [], []
    for x, z in out:
        d = Vector((x, z - h * .5)).normalized()
        for k, y in ((-.02, -.03), (-.02, -depth), (f, -depth), (f, 0)): vs.append((x + d.x * k * (1.25 if not arch else 1), y, z + d.y * k * (1.25 if not arch else 1)))
    for i in range(n):
        a, b = i * 4, ((i + 1) % n) * 4
        for k in range(3): fs.append((a + k, a + k + 1, b + k + 1, b + k))
    wood.append(mesh(vs, fs, frame))
    if cross: wood += [beam((0, -.06, 0), (0, -.06, h), .05, .05, frame, up=(0, -1, 0)), beam((-w / 2, -.06, h * .52), (w / 2, -.06, h * .52), .05, .05, frame, up=(0, -1, 0))]
    if sill: wood.append(box((0, -depth * .8, -.05), (w + f * 3.2, depth * 2.4, .11), color=mix(frame, WARM, .2), bevel=.03, seg=1))
    if shutters:
        for s in (-1, 1):
            g = xform([box((0, 0, h * .48), (w * .52, .06, h * .98), color=shutters, bevel=.02, seg=1), box((0, -.035, h * .25), (w * .4, .03, .07), color=mix(shutters, WARM, .3), bevel=0), box((0, -.035, h * .72), (w * .4, .03, .07), color=mix(shutters, WARM, .3), bevel=0)], (s * (w * .5 + f + w * .26), -.07, 0), (0, uni(-3, 3), s * -14)); wood += g
    return wood, pane


def place(pair, loc, yaw=0, tilt=0):
    """Moves a window() onto a wall: yaw turns it round Z, tilt leans its top back."""
    wood, pane = pair
    for o in wood + [pane]: xform(o, rot=(-tilt, 0, 0)); xform(o, loc, (0, 0, yaw))
    return wood, pane


# ---- lettering ------------------------------------------------------------------------------------------------------
GLYPHS = {  # hand-drawn strokes on a 0..1 square
    "A": ["0,0 .4,1 .8,0", ".15,.35 .65,.35"], "B": ["0,0 0,1 .5,.95 .55,.7 .4,.55 0,.5", ".4,.55 .68,.35 .6,.05 0,0"], "C": [".7,.85 .4,1 .08,.8 0,.45 .15,.1 .45,0 .72,.15"], "D": ["0,0 0,1 .45,.92 .7,.55 .5,.08 0,0"],
    "E": [".6,1 0,1 0,0 .62,0", "0,.52 .5,.54"], "F": [".6,1 0,1 0,0", "0,.52 .48,.54"], "G": [".7,.85 .4,1 .08,.8 0,.45 .15,.1 .45,0 .72,.15 .7,.45 .42,.45"], "H": ["0,0 0,1", ".65,0 .65,1", "0,.5 .65,.52"], "I": ["0,0 0,1"],
    "K": ["0,0 0,1", ".6,1 0,.45 .65,0"], "L": ["0,1 0,0 .58,0"], "M": ["0,0 .08,1 .42,.35 .78,1 .88,0"], "N": ["0,0 0,1 .65,0 .65,1"], "O": [".36,1 .06,.78 0,.45 .14,.1 .4,0 .68,.16 .76,.52 .64,.86 .36,1"], "P": ["0,0 0,1 .5,.94 .58,.7 .42,.48 0,.45"],
    "R": ["0,0 0,1 .5,.94 .58,.7 .42,.5 0,.46", ".3,.48 .65,0"], "S": [".6,.88 .34,1 .05,.84 .1,.6 .5,.46 .62,.2 .35,0 0,.12"], "T": ["0,1 .75,1", ".38,1 .38,0"], "U": ["0,1 .02,.2 .32,0 .62,.2 .65,1"], "V": ["0,1 .36,0 .72,1"], "W": ["0,1 .2,0 .46,.7 .7,0 .94,1"],
    "X": ["0,1 .65,0", ".65,1 0,0"], "Y": ["0,1 .34,.5 .68,1", ".34,.5 .34,0"], "Z": ["0,1 .65,1 0,0 .68,0"], "?": ["0,.8 .25,1 .55,.8 .28,.5 .26,.3", ".26,.08 .26,0"], "1": [".05,.78 .25,1 .25,0"], "2": ["0,.75 .25,1 .55,.78 0,0 .6,0"], "3": ["0,.85 .3,1 .55,.8 .3,.55 .6,.3 .3,0 0,.15"], "-": ["0,.45 .4,.45"], "'": ["0,1 0,.75"]}


def letters(text, height, color, loc=(0, 0, 0), rot=(0, 0, 0), weight=.17, gap=.26, wobble=.04):
    """Hand-painted capitals facing -Y, centred on loc. Returns a mesh."""
    vs, fs, x = [], [], 0
    for ch in text:
        if ch == " ": x += .45; continue
        ox, oz, right = x, uni(-wobble, wobble), 0
        for stroke in GLYPHS[ch]:
            P = [Vector([float(c) for c in q.split(",")]) for q in stroke.split()]; right = max(right, max(p.x for p in P)); n = len(P); b = len(vs); half = weight / 2; closed = n > 4 and (P[0] - P[-1]).length < .02
            for i, p in enumerate(P):
                d0 = (P[i] - P[i - 1]).normalized() if i else ((P[-1] - P[-2]).normalized() if closed else (P[1] - P[0]).normalized()); d1 = (P[i + 1] - P[i]).normalized() if i < n - 1 else ((P[1] - P[0]).normalized() if closed else d0); d = (d0 + d1).normalized() if (d0 + d1).length > .05 else d1; s = Vector((-d.y, d.x)) * min(half / max(.45, abs(d.dot(d1))), half * 1.7)
                if not closed and i == 0: p = p - d0 * half * .6
                if not closed and i == n - 1: p = p + d1 * half * .6
                for q in (p + s, p - s): vs.append(Vector(((ox + q.x), 0, oz + q.y)))
            fs += [(b + i * 2, b + i * 2 + 1, b + i * 2 + 3, b + i * 2 + 2) for i in range(n - 1)]
        x += right + gap
    w = (x - gap) / 2; return xform(mesh([Vector(((v.x - w) * height, 0, (v.z - .5) * height)) for v in vs], fs, color), loc, rot)


# ---- shared pieces --------------------------------------------------------------------------------------------------
def courses(radius, z0, z1, rows, sides, colors, lip=.05, sx=1, sy=1, spin=0, jitter=0, pick=None):
    """Overlapping boards or shingles round a tower: radius(z) is the outline. Each face gets its own mix of paint. colors(row, side) -> rgb."""
    vs, fs, cs = [], [], []
    for i in range(rows):
        za, zb = z0 + (z1 - z0) * i / rows, z0 + (z1 - z0) * (i + 1) / rows; ra, rb = radius(za) + lip, radius(zb) + lip * .15
        for k in range(sides):
            a0, a1 = spin + 2 * math.pi * k / sides, spin + 2 * math.pi * (k + 1) / sides; c = colors(i, k); b = len(vs); dz = uni(-jitter, jitter)
            for a, r, z in ((a0, ra - lip, za), (a1, ra - lip, za), (a1, ra, za + dz), (a0, ra, za + dz), (a1, rb, zb), (a0, rb, zb)): vs.append((r * math.cos(a) * sx, r * math.sin(a) * sy, z))
            cs += [mix(c, COOL, .55)] * 2 + [mix(c, COOL, .05)] * 2 + [mix(c, COOL, .2)] * 2; fs += [(b, b + 1, b + 2, b + 3), (b + 3, b + 2, b + 4, b + 5)]
    return vmesh(vs, fs, cs)


def lantern(at, size=.3):
    """A little oil lamp. Returns (metal pieces, glass)."""
    x, y, z = at; s = size
    return [lathe([(s * .42, 0), (s * .5, s * .12), (s * .3, s * .16)], (x, y, z), seg=6, color=BRASS), lathe([(s * .52, s * .78), (s * .3, s * 1.05), (s * .08, s * 1.2)], (x, y, z), seg=6, color=CORAL), tube([(x - s * .25, y, z + s * 1.1), (x, y, z + s * 1.5), (x + s * .25, y, z + s * 1.1)], s * .05, IRON, 4, steps=2)], lathe([(s * .3, s * .14), (s * .42, s * .45), (s * .34, s * .8)], (x, y, z), seg=6, color=hexc("FFD978"))


def patch(at, normal, w, h, color, spin=0, stitch=CREAM, depth=.02):
    """A sewn-on patch with big stitches round its edge."""
    n = Vector(normal).normalized(); s = UP.cross(n).normalized(); u = n.cross(s); s, u = s * math.cos(spin) + u * math.sin(spin), u * math.cos(spin) - s * math.sin(spin); at = Vector(at) + n * depth; out = [vmesh([at + s * x * w * uni(.46, .54) + u * y * h * uni(.46, .54) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], [color, color, mix(color, WARM, .2), mix(color, WARM, .2)])]
    vs, fs = [], []; k = min(1, min(w, h) * 1.5)
    for side, (d, e, L, off) in enumerate(((s, u, w, h), (u, s, h, w), (s, u, w, -h), (u, s, h, -w))):
        n_ = max(2, round(L / .3))
        for i in range(n_): c = at + n * .012 + d * L * ((i + .5) / n_ - .5) + e * off * .5; b = len(vs); t = e * .075 * k; q = d * .022 * k; vs += [c - q - t, c + q - t, c + q + t, c - q + t]; fs.append((b, b + 1, b + 2, b + 3) if (d.cross(e)).dot(n) > 0 else (b + 3, b + 2, b + 1, b))
    return out + [mesh(vs, fs, stitch)]


def ivy(points, n, size=.3, tones=("2F6A58", "4C8F58", "A9C860")):
    """Dabs of leaf hanging about the given (point, normal) pairs."""
    t = [hexc(c) for c in tones]; out = []
    for i in range(n):
        p, nn = points[i % len(points)]; nn = Vector(nn); p = Vector(p) + Vector((uni(-.3, .3), uni(-.05, .05), uni(-.45, .12))); out.append(dab(p, Vector((uni(-.7, .7), 0, -1)) + nn * .45, nn, size * uni(.7, 1.3), ramp(t, rnd() * .6), ramp(t, .4 + rnd() * .6), (nn + UP * .4), width=.7))
    return dabs(out)


def rock(at, size, color, seed=0, tris_=260, moss=None, chops=6):
    """A water-worn boulder: a lumpy ball with a few sides sliced off, and moss with a soft ragged edge on top."""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1); rg = random.Random(seed * 77 + 5); cuts = [(Vector((rg.uniform(-1, 1), rg.uniform(-1, 1), rg.uniform(-.1, 1))).normalized(), rg.uniform(.6, .84)) for _ in range(chops)]
    for v in bm.verts:
        d = v.co.normalized(); p = d * lump(d, seed, .14, 1.1)
        for n, k in cuts: over = p.dot(n) - k; p -= n * over * .9 if over > 0 else Vector()
        p *= 1 + .05 * noise.noise(p * 4 + Vector((seed, 0, 0))); v.co = Vector((p.x * size[0], p.y * size[1], p.z * size[2])) + Vector(at)
    me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free(); o = wrap(me); fine = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); ns = [v.normal.copy() for v in me.vertices]; quads = [tuple(p.vertices) for p in me.polygons]
    mod(o, 'DECIMATE', ratio=tris_ / 5120); paint(o, color); set_soft(o, lambda co: sum((ns[i] for i in quads[fine.find_nearest(co)[2]]), Vector())); cz, h = at[2], size[2]
    for q in o.data.polygons: q.use_smooth = True
    paint_fn(o, lambda co, n, c: mix(c, hexc("F2DFC4"), .45 * n.dot(SUN)) if n.dot(SUN) > 0 else mix(c, hexc("6A6A92"), -.45 * n.dot(SUN)))
    if moss: stain(o, lambda co: cz + h * (.42 + .4 * noise.noise(co * (1.6 / max(size)) + Vector((seed, 0, 0)))) - co.z, lambda co, c: mix(hexc("4F7A48"), moss, min(1, max(0, (co.z - cz - h * .3) / (h * .55)))))
    return o


def spots(o, at, r, color, direction=(0, 1, 0), n=9):
    """A round blotch of lichen laid on a surface, found by looking along `direction` from `at`."""
    tree = BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); d = Vector(direction).normalized(); s = d.cross(UP if abs(d.z) < .9 else Vector((0, 1, 0))).normalized(); u = s.cross(d); vs = []; k = uni(0, 9)
    for i in range(n + 1):
        w = r * (0 if i == n else 1 + .28 * noise.noise(Vector((i * 1.7 + k, 0, 0)))); a = 2 * math.pi * i / n; h = tree.ray_cast(Vector(at) + (s * math.cos(a) + u * math.sin(a)) * w, d)
        if h[0] is None: return []
        vs.append(h[0] + h[1] * .012)
    return [vmesh(vs, [(i, (i + 1) % n, n) for i in range(n)] if (vs[1] - vs[0]).cross(vs[n] - vs[0]).dot(d) < 0 else [((i + 1) % n, i, n) for i in range(n)], [mix(color, COOL, .1)] * n + [mix(color, WARM, .25)])]


def drape(o, onto, gap=.03, way=(0, 1, 0)):
    """Pushes a flat thing along `way` against the surface behind it."""
    way = Vector(way)
    tree = BVHTree.FromPolygons([v.co.copy() for v in onto.data.vertices], [tuple(p.vertices) for p in onto.data.polygons])
    for v in o.data.vertices:
        h = tree.ray_cast(v.co - way * 20, way)
        if h[0]: v.co = h[0] - way * gap
    o.data.update(); return o


def around(objs, z, n, reach=4, center=(0, 0), start_=0, sweep=2 * math.pi):
    """n (point, normal) pairs found by looking inwards at height z: where weed clings and barnacles sit."""
    out = []
    for o in (objs if isinstance(objs, list) else [objs]):
        tree = BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
        for i in range(n):
            a = start_ + sweep * i / n; d = Vector((math.cos(a), math.sin(a), 0)); h = tree.ray_cast(Vector((center[0], center[1], (z() if callable(z) else z))) + d * reach, -d)
            if h[0]: out.append((h[0], h[1] if h[1].dot(d) > 0 else -h[1]))
    return out


def on_top(objs, points):
    """Drops (x, y) points onto the highest surface below them."""
    trees = [BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]) for o in objs]; out = []
    for x, y in points:
        hits = [h[0] for h in (t.ray_cast(Vector((x, y, 50)), Vector((0, 0, -1))) for t in trees) if h[0]]
        if hits: out.append(max(hits, key=lambda q: q.z))
    return out


def tufts(points, n, size, tones, spread=.12):
    """Little fans of grass at the given points."""
    out = []
    for i in range(n): p = Vector(points[i % len(points)]) + Vector((uni(-spread, spread), uni(-spread, spread), -.02)); a = uni(0, 6.28); d = Vector((math.cos(a), math.sin(a), 0)); c = ramp(tones, rnd()); out.append(dab(p, d * uni(.2, .9) + UP, d * -.6 + UP * .5, size * uni(.6, 1.2), mix(c, tones[0], .6), c, UP + d * .4, width=.22))
    return dabs(out)


# ---- finish ---------------------------------------------------------------------------------------------------------
def wash(o, strength=.13, z0=None, z1=None, blotch=.07, tide=None, tide_color=hexc("4C6B58")):
    """The house gouache with smooth normals: warm light above, cool below, pigment blooms, and a damp green tide line above the water."""
    me = o.data; at = me.color_attributes["Col"]; zs = [v.co.z for v in me.vertices]; lo, hi = (max(min(zs), -.2) if z0 is None else z0), (max(zs) if z1 is None else z1)
    ns = [c.vector.copy() for c in me.corner_normals]
    for l in me.loops:
        co = me.vertices[l.vertex_index].co; c = tuple(at.data[l.index].color_srgb[:3])
        if is_key(c): continue
        t = min(1, max(0, (co.z - lo) / max(hi - lo, 1e-4))) * .6 + (ns[l.index].dot(SUN) * .5 + .5) * .4; b = noise.noise(co * 1.6) * .6 + noise.noise(co * 5.1 + Vector((9, 0, 0))) * .4
        c = mix(c, WARM, strength * (t - .5) * 1.9) if t > .5 else mix(c, COOL, strength * (.5 - t) * 3); c = mix(c, WARM if b > 0 else COOL, abs(b) * blotch * 1.6)
        if tide:
            k = 1 - min(1, max(0, (co.z - tide * .45) / (tide * .75 + noise.noise(co * 2.2) * tide * .3)))
            if k > 0: c = mix(c, tide_color, k * .62)
        at.data[l.index].color_srgb = (*[min(1, max(0, x)) for x in c], 1)
    return o


def soften(o, angle=52):
    """Area-weighted normals with creases over `angle`, and the remembered soft normals on foliage."""
    me = o.data; lim = math.cos(math.radians(angle)); soft = me.attributes.get("soft"); S = [Vector(d.vector) for d in soft.data] if soft else None
    N = [p.normal.copy() for p in me.polygons]; A = [p.area for p in me.polygons]; at = [[] for _ in me.vertices]; out = [None] * len(me.loops)
    for p in me.polygons:
        for v in p.vertices: at[v].append(p.index)
    for p in me.polygons:
        for li in p.loop_indices:
            v = me.loops[li].vertex_index
            if S and S[v].length > .5: out[li] = S[v]; continue
            n = Vector()
            for q in at[v]:
                if N[q].dot(N[p.index]) > lim: n += N[q] * A[q]
            out[li] = n.normalized() if n.length > 1e-12 else N[p.index]
    if soft: me.attributes.remove(me.attributes["soft"])
    for p in me.polygons: p.use_smooth = True
    for e in me.edges: e.use_edge_sharp = False
    me.normals_split_custom_set(out); return o


def occlude(objs, dist, near, rays=48, strength=1.0):
    """Cosine-weighted ambient occlusion into vertex alpha. Hits closer than `near` are ignored, so boards and patches do not dirty each other. Lit panes stay clean."""
    vs, fs = [], []
    for o in objs: b = len(vs); vs += [v.co.copy() for v in o.data.vertices]; fs += [[b + i for i in p.vertices] for p in o.data.polygons]
    tree = BVHTree.FromPolygons(vs, fs); dirs = []
    for i in range(rays): u = (i + .5) / rays; r = math.sqrt(u); a = i * 2.39996; dirs.append(Vector((r * math.cos(a), r * math.sin(a), math.sqrt(1 - u))))
    for o in objs:
        me = o.data; at = me.color_attributes["Col"]; acc = [Vector() for _ in me.vertices]; ao = [1.0] * len(me.vertices)
        for l, c in zip(me.loops, me.corner_normals): acc[l.vertex_index] += c.vector
        if not o.name.startswith(("glow", "lamp")):
            for i, v in enumerate(me.vertices):
                n = acc[i].normalized() if acc[i].length > 1e-6 else UP; q = UP.rotation_difference(n); hit = 0
                for d in dirs:
                    w = q @ d; org = v.co + n * near * .3 + w * near; h = tree.ray_cast(org, w, dist)
                    if h[0] is not None: hit += 1 - h[3] / dist
                ao[i] = max(.18, 1 - strength * (hit / rays) ** .85)
        for l in me.loops: c = at.data[l.index].color_srgb; at.data[l.index].color_srgb = (c[0], c[1], c[2], ao[l.vertex_index])


def done(name, parts, budget=None, strength=.13, tide=None, angle=52, blotch=.07, tide_color=hexc("4C6B58"), dist=None, ao=.85, **kw):
    """lib.finish with smooth gouache, soft foliage normals and the tide line. parts: {object: [pieces]}."""
    ready = {}
    for n, pieces in parts.items():
        flat = []
        for p in (pieces if isinstance(pieces, (list, tuple)) else [pieces]): flat += p if isinstance(p, (list, tuple)) else [p]
        o = join(flat); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3]); bm.to_mesh(o.data); bm.free(); o.data.update()
        soften(o, angle); wash(o, strength, tide=tide, blotch=blotch, tide_color=tide_color); o.name = n; ready[n] = o
    if ao: size = max(max(c[i] for o in ready.values() for c in o.bound_box) - min(c[i] for o in ready.values() for c in o.bound_box) for i in range(3)); occlude(list(ready.values()), dist or max(.35, size * .16), size * .006, strength=ao)
    return finish(name, ready, finish_paint=False, ao=False, budget=budget, **kw)
