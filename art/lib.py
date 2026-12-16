"""Shared Blender helpers for Bumbershooter models. Run scripts with: blender -b -P art/<script>.py -- [names...]

Style: a rainy storybook in gouache. Smooth, chunky, slightly wonky, painted vertex colours, baked AO. See docs/ART.md.
Front is -Y, up is +Z, metres, origin on the ground/water contact point.

Typical use:
    import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from lib import *
    for name in wanted("punt"):
        start(name)
        hull = box((0, 0, .1), (1.1, 3.2, .3), bevel=.08, color=WOOD, seg=3); wonk(hull, .02)
        ...
        finish(name, {"body": [hull, ...], "oar": [oar]}, origins={"oar": (0, 0, .4)}, parents={"oar": "body"})
"""
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix, Euler, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.environ.get("BS_MODELS", os.path.join(ROOT, "game/Assets/Resources/Models"))
PREVIEW = os.environ.get("BS_PREVIEW", os.path.join(ROOT, "Captures/art"))


# ---- palette (sRGB) -------------------------------------------------------------------------------------------------
def hexc(h): h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


KEY_A, KEY_B, KEY_C = (1, 0, 1), (0, 1, 0), (0, 0, 1)  # swapped for per-object tints by Bumber/Toon
CREAM, PAPER, INK = hexc("FFF3DC"), hexc("F4E3C1"), hexc("2B3150")
MUSTARD, CORAL, TEAL, NAVY = hexc("F2B233"), hexc("F26B5B"), hexc("2E8C8C"), hexc("2F3E6E")
WOOD, WOOD_DARK, WOOD_PALE = hexc("A8683C"), hexc("6E4128"), hexc("D9A86C")
BRASS, COPPER, IRON, VERDIGRIS = hexc("E0A83A"), hexc("C9693F"), hexc("4A5266"), hexc("5FA893")
STONE, STONE_WARM, SLATE, BRICK = hexc("9AA3AD"), hexc("C4B49B"), hexc("5C6684"), hexc("B9593F")
GRASS, MOSS, REED, LEAF = hexc("8FB04A"), hexc("6C8A3E"), hexc("D9AE4A"), hexc("5F9A58")
GLOW = hexc("FFD27A")


# ---- scene ----------------------------------------------------------------------------------------------------------
def wanted(*names):
    """Names given after -- on the command line, else all."""
    pick = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return [n for n in names if not pick or n in pick]


def start(name, seed=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    random.seed(seed if seed is not None else sum(ord(c) * (i + 1) for i, c in enumerate(name)))
    print("== " + name)


def _obj(me, name="part"):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def mesh(verts, faces, color=CREAM, smooth=True):
    """Raw mesh from python lists."""
    me = bpy.data.meshes.new("m"); me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces]); me.validate(); me.update()
    o = _obj(me); paint(o, color); shade(o, smooth); return o


def _from_bm(bm, color, smooth=True):
    me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free(); o = _obj(me); paint(o, color); shade(o, smooth); return o


def _xf(loc, rot): return Matrix.Translation(loc) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()


def box(loc, size, rot=(0, 0, 0), color=CREAM, bevel=.03, seg=2, taper=1.0):
    """Rounded box centred on loc. taper scales the top in x and y (number or (x, y))."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    tx, ty = taper if isinstance(taper, tuple) else (taper, taper)
    for v in bm.verts:
        if v.co.z > 0: v.co.x *= tx; v.co.y *= ty
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * .45), segments=seg, profile=.6, affect='EDGES', clamp_overlap=True)
    bm.transform(_xf(loc, rot)); return _from_bm(bm, color)


def ball(loc, size, rot=(0, 0, 0), color=CREAM, sub=3):
    """Ellipsoid, size = radii (number or 3). sub 2 = 320 tris, 3 = 1280."""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
    s = size if hasattr(size, "__len__") else (size,) * 3
    for v in bm.verts: v.co = Vector((v.co.x * s[0], v.co.y * s[1], v.co.z * s[2]))
    bm.transform(_xf(loc, rot)); return _from_bm(bm, color)


def lathe(profile, loc=(0, 0, 0), rot=(0, 0, 0), color=CREAM, seg=20, caps=True, colors=None):
    """Spins [(radius, z), ...] (bottom to top for outward faces) round Z. colors: optional colour per profile band (len(profile) - 1)."""
    vs, fs, bands = [], [], []
    for r, z in profile:
        for k in range(seg): a = 2 * math.pi * k / seg; vs.append((max(r, 0) * math.cos(a), max(r, 0) * math.sin(a), z))
    for i in range(len(profile) - 1):
        for k in range(seg): a, b = i * seg + k, i * seg + (k + 1) % seg; fs.append((a, b, b + seg, a + seg)); bands.append(i)
    if caps:
        for i, flip in ((0, True), (len(profile) - 1, False)):
            if profile[i][0] > 1e-4: ring = [i * seg + k for k in range(seg)]; fs.append(tuple(reversed(ring)) if flip else tuple(ring)); bands.append(0 if flip else len(profile) - 2)
    me = bpy.data.meshes.new("m"); me.from_pydata(vs, [], fs); me.update(); o = _obj(me); paint(o, color)
    if colors:
        at = me.color_attributes["Col"]
        for p, b in zip(me.polygons, bands):
            for li in p.loop_indices: at.data[li].color_srgb = (*colors[min(b, len(colors) - 1)][:3], 1)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6); bm.transform(_xf(loc, rot)); bm.to_mesh(me); bm.free()
    shade(o, True); return o


def cyl(loc, r, h, rot=(0, 0, 0), color=CREAM, seg=16, r2=None, bevel=.01):
    """Cylinder standing on loc (base centre), optional top radius."""
    r2 = r if r2 is None else r2; b = min(bevel, min(r, max(r2, .001)) * .4, h * .3)
    prof = [(0, 0), (r - b, 0), (r, b), (r2, h - b), (max(r2 - b, 0), h), (0, h)] if b > 1e-4 else [(0, 0), (r, 0), (r2, h), (0, h)]
    return lathe(prof, loc, rot, color, seg, caps=False)


def tube(points, radius, color=CREAM, seg=8, closed=False, radii=None, steps=0):
    """Sweeps a circle along points (steps > 0 smooths them with Catmull-Rom). radii: radius per point."""
    P = [Vector(p) for p in points]; R = list(radii) if radii else [radius] * len(P)
    if steps:
        Q, S, n = [], [], len(P)
        for i in range(n if closed else n - 1):
            p0, p1, p2, p3 = P[(i - 1) % n if closed else max(i - 1, 0)], P[i], P[(i + 1) % n], P[(i + 2) % n if closed else min(i + 2, n - 1)]
            for s in range(steps):
                t = s / steps; Q.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)); S.append(R[i] * (1 - t) + R[(i + 1) % n] * t)
        if not closed: Q.append(P[-1]); S.append(R[-1])
        P, R = Q, S
    vs, fs, n, up = [], [], len(P), None
    for i, p in enumerate(P):
        a = P[(i - 1) % n] if closed or i else p; b = P[(i + 1) % n] if closed or i < n - 1 else p; d = (b - a).normalized() if (b - a).length > 1e-9 else Vector((0, 0, 1))
        if up is None: up = d.orthogonal().normalized()
        up = up - d * up.dot(d); up = up.normalized() if up.length > 1e-6 else d.orthogonal().normalized(); side = d.cross(up)
        for k in range(seg): an = 2 * math.pi * k / seg; vs.append(p + (up * math.cos(an) + side * math.sin(an)) * R[i])
    for i in range(n if closed else n - 1):
        for k in range(seg): a, b = i * seg + k, i * seg + (k + 1) % seg; c, e = ((i + 1) % n) * seg + (k + 1) % seg, ((i + 1) % n) * seg + k; fs.append((a, b, c, e))
    if not closed: fs.append(tuple(reversed(range(seg)))); fs.append(tuple((n - 1) * seg + k for k in range(seg)))
    return mesh(vs, fs, color)


def sheet(width, height, nx=8, nz=8, fn=None, color=CREAM, thick=0):
    """Grid in the XZ plane, centred in x, hanging down from z=0, facing -Y. fn(u, v, co) -> co shapes it (u, v 0..1)."""
    vs, fs = [], []
    for j in range(nz + 1):
        for i in range(nx + 1): u, v = i / nx, j / nz; c = Vector(((u - .5) * width, 0, -v * height)); vs.append(fn(u, v, c) if fn else c)
    for j in range(nz):
        for i in range(nx): a = j * (nx + 1) + i; fs.append((a, a + nx + 1, a + nx + 2, a + 1))
    o = mesh(vs, fs, color)
    if thick: mod(o, 'SOLIDIFY', thickness=thick, offset=0)
    return o


# ---- editing --------------------------------------------------------------------------------------------------------
def mod(o, kind, **kw):
    """Adds and applies a modifier."""
    m = o.modifiers.new(kind, kind)
    for k, v in kw.items(): setattr(m, k, v)
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.modifier_apply(modifier=m.name); o.select_set(False); return o


def move(o, loc=(0, 0, 0), rot=(0, 0, 0), scale=1):
    """Scales, turns, then moves the mesh data."""
    s = scale if hasattr(scale, "__len__") else (scale,) * 3
    o.data.transform(_xf(loc, rot) @ Matrix.Diagonal((*s, 1)))
    if s[0] * s[1] * s[2] < 0: o.data.flip_normals()
    o.data.update(); return o


def copy(o):
    n = o.copy(); n.data = o.data.copy(); bpy.context.scene.collection.objects.link(n); return n


def mirror_x(o): return move(copy(o), scale=(-1, 1, 1))


def smooth_union(objs, voxel=.03, color=None, target=None, relax=4):
    """Melts parts into one soft skin (voxel remesh), keeping the nearest painted colours. target = triangle budget."""
    src = join([copy(o) for o in objs]); cs = src.data.color_attributes["Col"]
    tree = BVHTree.FromPolygons([v.co.copy() for v in src.data.vertices], [tuple(p.vertices) for p in src.data.polygons]); col = [tuple(cs.data[p.loop_start].color_srgb[:3]) for p in src.data.polygons]
    o = join(objs); mod(o, 'REMESH', mode='VOXEL', voxel_size=voxel, use_smooth_shade=True)
    if relax: mod(o, 'SMOOTH', factor=.5, iterations=relax)
    if target and tris(o) > target: mod(o, 'DECIMATE', ratio=target / tris(o))
    if "Col" in o.data.color_attributes: o.data.color_attributes.remove(o.data.color_attributes["Col"])
    paint(o, color or CREAM)
    if not color:
        at = o.data.color_attributes["Col"]
        for p in o.data.polygons:
            hit = tree.find_nearest(p.center)
            for li in p.loop_indices: at.data[li].color_srgb = (*col[hit[2]], 1)
    bpy.data.objects.remove(src); shade(o, True, 180); return o


def wonk(o, amount=.02, scale=1.2, seed=0):
    """Hand-made wobble."""
    for v in o.data.vertices: v.co += noise.noise_vector(v.co * scale + Vector((seed * 7.3, seed * 1.7, 0))) * amount
    o.data.update(); return o


def join(objs):
    objs = [o for o in objs if o]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    objs[0].select_set(False); return objs[0]


def shade(o, smooth=True, angle=42):
    """Smooth with creases where faces meet sharper than angle."""
    for p in o.data.polygons: p.use_smooth = smooth
    if smooth:
        bm = bmesh.new(); bm.from_mesh(o.data)
        for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle))
        bm.to_mesh(o.data); bm.free()
    return o


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


# ---- painting -------------------------------------------------------------------------------------------------------
def paint(o, color):
    me = o.data; at = me.color_attributes.get("Col") or me.color_attributes.new("Col", 'BYTE_COLOR', 'CORNER'); me.color_attributes.active_color = at
    for d in at.data: d.color_srgb = (*color[:3], 1)
    return o


def paint_fn(o, fn):
    """fn(co, normal, rgb) -> rgb, or None to leave it. For crisp shapes cut the mesh there; colours are per corner."""
    me = o.data; at = me.color_attributes["Col"]
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co; c = fn(co, p.normal, tuple(at.data[li].color_srgb[:3]))
            if c: at.data[li].color_srgb = (*[min(1, max(0, x)) for x in c[:3]], 1)
    return o


def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))


def is_key(c): return any(abs(c[0] - k[0]) + abs(c[1] - k[1]) + abs(c[2] - k[2]) < .02 for k in (KEY_A, KEY_B, KEY_C))


def gouache(o, strength=.12, warm=hexc("FFE9C0"), cool=hexc("46507A"), blotch=.05, z0=None, z1=None):
    """The house finish: warmer and lighter on top, cooler and darker at the bottom, faint blotches. Leaves key colours alone."""
    zs = [v.co.z for v in o.data.vertices]; lo, hi = (min(zs) if z0 is None else z0), (max(zs) if z1 is None else z1)

    def f(co, n, c):
        if is_key(c): return None
        t = (co.z - lo) / max(hi - lo, 1e-4); t = min(1, max(0, t * .75 + (n.z * .5 + .5) * .25)); b = noise.noise(co * 2.3) * blotch
        c = mix(c, warm, strength * (t - .5) * 2) if t > .5 else mix(c, cool, strength * (.5 - t) * 3)
        return tuple(x * (1 + b) for x in c)
    return paint_fn(o, f)


def bake_ao(objs, rays=40, dist=None, floor=True, strength=.85):
    """Ray-cast ambient occlusion into vertex alpha, all objects shadowing each other."""
    vs, fs = [], []
    for o in objs:
        b = len(vs); vs += [o.matrix_world @ v.co for v in o.data.vertices]; fs += [[b + i for i in p.vertices] for p in o.data.polygons]
    if not fs: return
    size = max((max(v[i] for v in vs) - min(v[i] for v in vs)) for i in range(3)); dist = dist or max(.25, size * .25); tree = BVHTree.FromPolygons(vs, fs, epsilon=0); dirs = []
    for i in range(rays): z = 1 - (i + .5) / rays; r = math.sqrt(1 - z * z); a = i * 2.39996; dirs.append(Vector((r * math.cos(a), r * math.sin(a), z)))
    for o in objs:
        me = o.data; at = me.color_attributes["Col"]; acc = [Vector() for _ in me.vertices]; ao = []; rot = o.matrix_world.to_3x3()
        for p in me.polygons:
            for i in p.vertices: acc[i] += p.normal * p.area
        for i, v in enumerate(me.vertices):
            n = rot @ acc[i]; n = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1)); q = Vector((0, 0, 1)).rotation_difference(n); org = o.matrix_world @ v.co + n * size * .004; hit = 0
            for d in dirs:
                w = q @ d; h = tree.ray_cast(org, w, dist)
                if h[0] is not None: hit += (1 - h[3] / dist) * 1.3
                elif floor and w.z < 0 < org.z and org.z / -w.z < dist: hit += .5 * (1 - (org.z / -w.z) / dist)
            ao.append(max(0, 1 - strength * hit / rays * 1.25))
        for l in me.loops: c = at.data[l.index].color_srgb; at.data[l.index].color_srgb = (c[0], c[1], c[2], ao[l.vertex_index])


# ---- output ---------------------------------------------------------------------------------------------------------
def _empty(name, loc):
    e = bpy.data.objects.new(name, None); e.empty_display_size = .05; bpy.context.scene.collection.objects.link(e); e.location = loc; return e


def finish(name, parts, origins=None, parents=None, empties=None, ao=True, finish_paint=True, preview=True, budget=None, dist=None):
    """Joins parts {object name: [pieces]}, sets joint origins, parents, AO, checks the budget, exports FBX and a preview PNG.
    empties: {name: (loc, parent or None)}. All pieces and points are in model space."""
    origins, parents, empties, obs = origins or {}, parents or {}, empties or {}, {}
    for n, pieces in parts.items():
        o = join(pieces if isinstance(pieces, (list, tuple)) else [pieces]); o.name = n; o.data.name = n; obs[n] = o
        if any(len(p.vertices) > 4 for p in o.data.polygons): mod(o, 'TRIANGULATE')
        if finish_paint: gouache(o)
    bpy.context.view_layer.update()
    if ao: bake_ao(list(obs.values()), dist=dist)
    count = sum(tris(o) for o in obs.values())
    print(f"   {name}: {count} tris" + (f"  (budget {budget})" if budget else "") + ("  OVER BUDGET" if budget and count > budget else ""))
    for n, at in origins.items(): obs[n].data.transform(Matrix.Translation(-Vector(at))); obs[n].location = at
    for n, (loc, _) in empties.items(): obs[n] = _empty(n, loc)
    bpy.context.view_layer.update()
    links = dict(parents); links.update({n: p for n, (_, p) in empties.items() if p})
    for n, p in links.items(): c, q = obs[n], obs[p]; c.parent = q; c.matrix_parent_inverse = Matrix.Identity(4); c.location = Vector(origins.get(n, empties[n][0] if n in empties else (0, 0, 0))) - Vector(origins.get(p, empties[p][0] if p in empties else (0, 0, 0)))
    os.makedirs(OUT, exist_ok=True); bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_mesh_modifiers=True, colors_type='SRGB', prioritize_active_color=True, bake_anim=False, add_leaf_bones=False)
    if preview: render_preview(name)
    return obs


def render_preview(name, size=640, tints=((.45, .78, .35), (.98, .92, .7), (.2, .45, .3))):
    """Front three-quarter and back three-quarter views with the painted colours and AO, side by side: Captures/art/<name>.png"""
    import numpy as np
    bpy.context.view_layer.update(); sc = bpy.context.scene; obs = [o for o in sc.objects if o.type == 'MESH']
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]; lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)]); mid = (lo + hi) / 2; rad = (hi - lo).length / 2
    m = bpy.data.materials.new("pv"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
    at = N("ShaderNodeVertexColor"); at.layer_name = "Col"; cur = at.outputs[0]
    for k, t in zip((KEY_A, KEY_B, KEY_C), tints):
        d = N("ShaderNodeVectorMath"); d.operation = 'DISTANCE'; L(at.outputs[0], d.inputs[0]); d.inputs[1].default_value = k; c = N("ShaderNodeMath"); c.operation = 'LESS_THAN'; L(d.outputs["Value"], c.inputs[0]); c.inputs[1].default_value = .1
        mx = N("ShaderNodeMixRGB"); L(c.outputs[0], mx.inputs[0]); L(cur, mx.inputs[1]); mx.inputs[2].default_value = (*[x ** 2.2 for x in t], 1); cur = mx.outputs[0]
    mul = N("ShaderNodeMixRGB"); mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = .8; L(cur, mul.inputs[1]); L(at.outputs[1], mul.inputs[2])
    b = N("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = .55; L(mul.outputs[0], b.inputs["Base Color"]); out = N("ShaderNodeOutputMaterial"); L(b.outputs[0], out.inputs[0])
    for o in obs: o.data.materials.clear(); o.data.materials.append(m)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (.55, .68, .78, 1); bg.inputs[1].default_value = .75

    def light(rot, e, col): l = bpy.data.lights.new("l", 'SUN'); l.energy = e; l.color = col; l.angle = .2; ob = bpy.data.objects.new("l", l); ob.rotation_euler = [math.radians(a) for a in rot]; sc.collection.objects.link(ob)
    light((48, 0, -35), 3.2, (1, .93, .8)); light((70, 0, 150), 1.2, (.6, .75, 1))
    cam = bpy.data.cameras.new("c"); cam.lens = 60; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co; cam.clip_start = rad * .05; cam.clip_end = rad * 20
    sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = size; os.makedirs(PREVIEW, exist_ok=True); ims = []
    for i, yaw in enumerate((-32, 148)):
        d = Vector((math.sin(math.radians(yaw)), -math.cos(math.radians(yaw)), .42)).normalized(); co.location = mid + d * rad * 3.75; co.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        f = os.path.join(PREVIEW, f"{name}_{i}.png"); sc.render.filepath = f; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); a = np.empty(size * size * 4, dtype=np.float32); im.pixels.foreach_get(a); ims.append(a.reshape(size, size, 4)); os.remove(f)
    im = bpy.data.images.new("pv", size * 2, size); im.pixels.foreach_set(np.concatenate(ims, 1).ravel()); im.filepath_raw = os.path.join(PREVIEW, name + ".png"); im.file_format = 'PNG'; im.save()
