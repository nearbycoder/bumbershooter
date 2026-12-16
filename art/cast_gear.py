"""Your kit: the Wellington (first-person launcher), the hand that holds it, wellington boots, coat buttons.
Run: blender -b -P art/cast_gear.py -- wellington hand boot boot_far button_0 button_1 button_2 button_3"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_kit import *
import cast_kit
from cast_kit import _m

WALNUT, WALNUT_DARK, WALNUT_LIGHT = hexc("8A4B2B"), hexc("5A2C22"), hexc("B8703C")
LEATHER, LEATHER_DARK, STITCH, STEEL, RED, CREAMY = hexc("A34E33"), hexc("6E2F28"), hexc("FFE3A8"), hexc("7E8BA3"), hexc("E2493F"), hexc("FFF6DF")


# ---- boots ----------------------------------------------------------------------------------------------------------
BOOT_LEG = keep(.016, melt(.07, cap((0, .060, -.085), (0, .066, .40), .058, .076), melt(.035, ell((0, -.062, -.108), (.062, .115, .060)), ell((0, -.112, -.104), (.073, .070, .064)), ell((0, .062, -.120), (.061, .062, .060)))), lambda p: np.maximum(-.166 - p[:, 2], p[:, 2] - .36))


def sole(n, grow=0.0):
    """Outline of the boot near the ground as n points, pushed out by grow."""
    P = []
    for i in range(n): a = 2 * math.pi * i / n; d = np.array((math.sin(a) * .55, -math.cos(a), 0)); c = np.array((0, -.035 - .075 * math.cos(a), -.138)); h = hit(BOOT_LEG, c + d * .3, -d); P.append(h + d / np.linalg.norm(d) * grow)
    return np.array(P)


def boot_parts(target=158, n=14, a=KEY_A, b=KEY_B, top=.152, glint=True):
    """Rubber boot round its centre of mass, toe to -y, opening at height top."""
    V, T, C = mold(BOOT_LEG, (-.10, -.21, -.18), (.10, .18, .38), .006, target, a, [(lambda p: top - p[:, 2], None)]); parts = [skin(V, T, C, normals(BOOT_LEG, V))]
    r = .0575 + .018 * (top + .085) / .485; cy = .060 + .006 * (top + .085) / .485; ring = lambda k, z: np.array([((r + k) * math.sin(2 * math.pi * i / n), cy - (r + k) * math.cos(2 * math.pi * i / n), z) for i in range(n)])
    parts.append(rows([ring(-.001, top - .014), ring(.0085, top - .011), ring(.0105, top + .002), ring(.0075, top + .015), ring(-.0035, top + .016)], [b], closed=True)); parts.append(rows([ring(-.0035, top + .016), ring(-.016, top - .004), ring(-r + .001, top - .05)], [mix(INK, (0, 0, 0), .2)], closed=True))
    o = sole(n); flat = lambda q, z: q * (1, 1, 0) + (0, 0, z); parts.append(rows([flat(o * (.02, .5, 1), -.171), flat(sole(n, .0075), -.166), flat(sole(n, .0075), -.146), flat(sole(n, -.002), -.139), flat(sole(n, -.018), -.134)], [b], closed=True))
    if glint: parts += [lit(ribbon(BOOT_LEG, P, .01, hexc("FFF7E4"), widths=W, steps=2, up=.0016), .9) for P, W in (([(.030, -.175, -.070), (.050, -.150, -.058), (.058, -.110, -.054)], (.003, .012, .003)), ([(.052, .020, .115), (.052, .020, .06), (.050, .016, .015)], (.004, .010, .003)))]
    return parts


def boot():
    start("boot"); finish("boot", {"boot": boot_parts()}, budget=450)
    shots("boot_views", [(-90, 5), (-30, 25), (150, 40)])


def boot_far():
    start("boot_far"); n = 5; R = lambda r, y, z, ry: np.array([(r * math.sin(2 * math.pi * i / n + .3), y - ry * math.cos(2 * math.pi * i / n + .3), z) for i in range(n)])
    finish("boot_far", {"boot_far": [rows([R(.066, -.03, -.17, .15), R(.072, -.03, -.135, .155), R(.058, .03, -.06, .085), R(.072, .064, .17, .074), R(.001, .064, .13, .001)], [KEY_B, KEY_A, KEY_A, INK], closed=True)]}, budget=60)


# ---- the Wellington -------------------------------------------------------------------------------------------------
def spun(profile, color=BRIGHT, seg=24, at=(0, 0, 0), **kw):
    """Lathe lying along y: profile of (radius, y), listed from the player (+y) to the muzzle (-y)."""
    return lathe([(r, -y) for r, y in profile], at, (90, 0, 0), color, seg, **kw)


def studs(n, r, y, size=.0055, z=0, x=0, color=BRIGHT, a0=0, a1=360):
    out = []
    for i in range(n): a = math.radians(a0 + (a1 - a0) * i / (n if a1 - a0 == 360 else n - 1)); d = Vector((math.sin(a), 0, math.cos(a))); out.append(dome(Vector((x, y, z)) + d * r, d, size, color, 6))
    return out


def spring(a, b, r, wire, turns, color=COPPER, per=9, seg=5):
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); n = int(turns * per); return tube([a.lerp(b, i / n) + (u * math.cos(2 * math.pi * i / per) + w * math.sin(2 * math.pi * i / per)) * r for i in range(n + 1)], wire, color, seg)


def strap(P, width, thick, steps=5):
    """A hanging leather strap with a row of cream stitches down both edges."""
    Q = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for s in range(steps): t = s / steps; Q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    Q.append(P[-1]); T = [(Q[min(i + 1, len(Q) - 1)] - Q[max(i - 1, 0)]).normalized() for i in range(len(Q))]; W = [Vector((1, 0, 0))] * len(Q); N = [t.cross(w).normalized() for t, w in zip(T, W)]
    row = lambda sx, sz: np.array([(q + w * sx + n * sz)[:] for q, w, n in zip(Q, W, N)]); h, k = width / 2, thick / 2
    out = [rows([row(-h, -k), row(-h, k), row(h, k), row(h, -k)], [LEATHER_DARK, LEATHER, LEATHER_DARK], closed=False), rows([row(h, -k), row(-h, -k)], [LEATHER_DARK])]
    for i in range(len(Q) - 1):
        for e in (-1, 1):
            for z in (1, -1):
                a, b = Q[i].lerp(Q[i + 1], .22), Q[i].lerp(Q[i + 1], .72); w = W[i] * (e * h * .72); n = N[i] * z * (k + .0006); d = W[i] * .0016; out.append(mesh([a + w + n - d, a + w + n + d, b + w + n + d, b + w + n - d], [(0, 1, 2, 3) if z > 0 else (3, 2, 1, 0)], STITCH, False)); lit(out[-1], .75)
    return out


GRIP, FORE = (0, .050, -.006), (.018, -.215, -.018)                                       # middle of what each hand holds
AXIS = .050                                                                            # height of the barrel over the grip


def wellington():
    metal = lambda o, *a: cast_kit.metal(o, *a, sun=(.50, .45, .74))                    # light over your left shoulder
    start("wellington"); Z = AXIS; body = []
    # stock: one sculpted piece of walnut from the butt to the fore-end
    butt = melt(.05, path([(0, .020, -.004), (0, .110, -.010), (0, .205, -.030)], [.034, .040, .052], .06), rbox((0, .225, -.048), (.072, .085, .168), .030, (8, 0, 0)), ell((0, .16, .012), (.030, .075, .030)))
    fore = keep(.02, rbox((0, -.205, Z - .030), (.126, .250, .110), .045), lambda p: p[:, 2] - Z + .012)
    stock = melt(.05, butt, fore, rbox((0, -.030, .010), (.072, .13, .075), .030), cap((0, -.02, -.02), (0, .035, -.085), .026, .030))
    stock = keep(.01, stock, lambda p: p[:, 1] - .262)
    body.append(sculpt(stock, (-.10, -.36, -.17), (.10, .30, .12), .0075, 800, WALNUT))
    for x, z, y0, y1, w in ((.030, .030, .24, .03, .0028), (.036, .006, .245, -.02, .0036), (.040, -.028, .25, .06, .003), (.036, -.060, .25, .12, .0034), (.034, -.085, .25, .17, .0028), (.012, .060, .22, .06, .003)):
        for s in (1, -1): body.append(ribbon(stock, [(s * x * 1.4, y0 + (y1 - y0) * t, z + .010 * math.sin(t * 5 + x * 90 + s)) for t in (0, .33, .66, 1)], w, WALNUT_DARK if (x * 1000) % 4 > 1 else WALNUT_LIGHT, widths=[.001, w, w, .0008], steps=4, up=.0008))
    plate = grow(stock, .0055); V, T, C = mold(plate, (-.08, .18, -.17), (.08, .29, .08), .006, 210, BRIGHT, [(lambda p: p[:, 1] - .226 - .012 * np.cos((p[:, 2] + .045) * 38), None, .02)]); body.append(lit(metal(skin(V, T, C, normals(plate, V))), .78))
    body += [dome((0, .270, z), (0, 1, 0), .0075, STEEL, 8) for z in (.0, -.095)]
    # leather wrap round the wrist with cream stitches
    wrist = grow(stock, .0045); wave = lambda p: .004 * np.sin(p[:, 0] * 60 + p[:, 2] * 40)
    V, T, C = mold(wrist, (-.09, .0, -.16), (.09, .17, .09), .006, 330, LEATHER, [(lambda p: p[:, 1] - .052 + wave(p), None), (lambda p: .122 - p[:, 1] + wave(p), None)]); body.append(skin(V, T, C, normals(wrist, V)))
    for y in (.059, .115): body += [lit(ribbon(wrist, [(.2 * math.sin(a + e), y, .2 * math.cos(a + e) - .01) for e in (0, .07)], .003, STITCH, steps=1, up=.0010), .7) for a in [2 * math.pi * i / 22 for i in range(22)]]
    # boiler: copper belly with brass hoops
    belly = spun([(0, .030), (.030, .029), (.047, .020), (.054, .004), (.066, -.020), (.071, -.055), (.068, -.095), (.058, -.120), (.052, -.130)], COPPER, 26, (0, 0, Z), caps=False); body.append(metal(belly, COPPER, hexc("FFD9B0")))
    for y, r in ((.002, .0575), (-.108, .0675)): body.append(metal(spun([(r - .006, y + .011), (r + .004, y + .009), (r + .006, y), (r + .004, y - .009), (r - .006, y - .011)], BRIGHT, 26, (0, 0, Z), caps=False))); body += studs(10, r + .005, y, .0048, Z, color=hexc("FFE39A"))
    # barrel
    barrel = spun([(.046, -.120), (.046, -.300), (.052, -.306), (.052, -.318)], hexc("B9855A"), 24, (0, 0, Z), caps=False); body.append(metal(barrel, hexc("B5673F"), hexc("FFDDB8")))
    for y in (-.150, -.292): body.append(metal(spun([(.045, y + .008), (.053, y + .006), (.053, y - .006), (.045, y - .008)], BRIGHT, 24, (0, 0, Z), caps=False)))
    # two copper springs on steel rods along the top
    for s in (1, -1):
        x, z = s * .038, Z + .062; body += [tube([(x, -.100, z), (x, -.318, z)], .0048, STEEL, 6), metal(spring((x, -.128, z), (x, -.296, z), .0145, .0042, 8, per=7, seg=4), hexc("E07A45"), hexc("FFE0C0"))]
        for y in (-.112, -.306): body.append(metal(box((x, y, z - .008), (.024, .018, .042), color=BRIGHT, bevel=.006, seg=1)))
    # pressure dial on a brass neck, tipped back towards you
    D, tip = Vector((.0, -.020, Z + .128)), 52; m = Matrix.Translation(D) @ Euler((math.radians(-tip), 0, 0)).to_matrix().to_4x4() @ Matrix.Rotation(math.pi, 4, 'Z')
    def dial(o): o.data.transform(m); return o
    body.append(metal(tube([(0, -.048, Z + .055), (0, -.048, Z + .085), (0, -.036, Z + .108), (0, -.024, Z + .122)], .011, BRIGHT, 8)))
    case = dial(lathe([(0, -.024), (.030, -.024), (.041, -.016), (.044, .000), (.044, .010), (.041, .015), (.036, .013), (.035, .006)], color=BRIGHT, seg=24, caps=False)); body.append(metal(case))
    body.append(lit(dial(lathe([(.0355, .0062), (.018, .0062), (0, .0062)], color=CREAMY, seg=24, caps=False)), 1))
    for a0, a1, c in ((-130, -50, RED), (-50, 40, MUSTARD), (40, 130, hexc("6FAE62"))):
        k = max(3, int((a1 - a0) / 14)); A = [math.radians(a0 + (a1 - a0) * i / k) for i in range(k + 1)]; body.append(lit(dial(rows([np.array([(.032 * math.sin(a), .032 * math.cos(a), .0072) for a in A]), np.array([(.024 * math.sin(a), .024 * math.cos(a), .0072) for a in A])], [c], flip=True)), 1))
    for i in range(9): a = math.radians(-130 + 260 * i / 8); body.append(dial(box((.0285 * math.sin(a), .0285 * math.cos(a), .0078), (.0022, .008 if i % 2 == 0 else .005, .0012), (0, 0, -math.degrees(a)), INK, 0)))
    hand_ = [dial(mesh([(-.0030, -.007, .0105), (.0030, -.007, .0105), (.0012, .026, .0105), (-.0012, .026, .0105)], [(0, 1, 2, 3)], RED, False)), dial(dome((0, 0, .0085), (0, 0, 1), .0055, BRIGHT, 8))]
    # boot-shaped maker's plate on both cheeks of the stock
    for s in (1, -1):
        q = lambda y, z: (s * .07, y, z); prof = [(.034, .030), (.034, -.002), (.040, -.012), (.039, -.020), (-.004, -.020), (-.010, -.014), (-.006, -.004), (.008, .000), (.012, .006), (.012, .030)]; c = np.array([np.mean([p[0] for p in prof]), np.mean([p[1] for p in prof])])
        cy, cz = .128, -.020
        body.append(lit(patch(stock, (s * .06, cy + .016, cz + .004), .036, hexc("1F6E74"), n=20, aspect=1.25, up=.0030, turn=0), .85)); body.append(patch(stock, (s * .06, cy + .016, cz + .004), .039, BRIGHT, n=20, aspect=1.23, up=.0020))
        P = onto(stock, np.array([q(cy + y, cz + z) for y, z in prof]), 8); N = normals(stock, P); body.append(lit(mesh(P + N * .0068, [tuple(range(len(P)))[::s]], hexc("FFE39A")), .95))
    # strap
    S = [Vector(v) for v in ((.044, .215, -.105), (.066, .15, -.168), (.070, .04, -.205), (.064, -.09, -.190), (.056, -.20, -.130), (.052, -.262, -.030))]; body += strap(S, .030, .0035)
    for y, z in ((.222, -.095), (-.262, -.020)): body.append(metal(box((.046, y, z), (.018, .022, .022), color=BRIGHT, bevel=.006)))
    # trigger and guard
    body += [metal(tube([(0, .006, -.028), (0, -.004, -.062), (0, -.046, -.070), (0, -.072, -.050), (0, -.078, -.018)], .0052, BRIGHT, 6, steps=4)), tube([(0, -.030, -.018), (0, -.038, -.040), (0, -.030, -.056)], .0050, RED, 6, steps=3)]
    # crank on the left: ratchet wheel, bent arm, worn knob
    C = Vector((.078, -.050, Z)); teeth = []
    for i in range(24): r = .031 if i % 2 else .0245; a = 2 * math.pi * i / 24; teeth.append((r * math.cos(a), r * math.sin(a)))
    wheel = mesh([(.004 + C.x, C.y + a, C.z + b) for a, b in teeth] + [(.013 + C.x, C.y + a, C.z + b) for a, b in teeth], [tuple(range(24))[::-1], tuple(range(24, 48))] + [(i, (i + 1) % 24, 24 + (i + 1) % 24, 24 + i) for i in range(24)], BRASS); crank = [metal(wheel)]
    body.append(metal(lathe([(.020, 0), (.020, .010), (.013, .014), (.010, .022)], (.062, C.y, C.z), (0, 90, 0), BRIGHT, 16)))
    crank += [metal(dome(C + Vector((.013, 0, 0)), (1, 0, 0), .014, BRIGHT, 10)), metal(tube([C + Vector((.018, 0, 0)), C + Vector((.030, .012, .012)), C + Vector((.034, .058, .052)), C + Vector((.036, .078, .070))], .0075, hexc("C9793F"), 8, steps=3), hexc("D88A4A"))]
    K = C + Vector((.036, .078, .070)); crank += [metal(lathe([(.0115, -.004), (.0125, .000), (.0115, .006)], K, (0, 90, 0), BRIGHT, 12)), paint_fn(lathe([(.009, .004), (.017, .010), (.0205, .022), (.0195, .036), (.0130, .047), (0, .050)], K, (0, 90, 0), WALNUT_LIGHT, 14, caps=False), lambda co, n, c: ramp([(0, WALNUT_DARK), (.016, hexc("A85C33")), (.034, hexc("E3A562")), (.050, hexc("FAD9A0"))], co.x - K.x))]
    # the bell
    prof = [(.050, -.306), (.053, -.330), (.058, -.360), (.067, -.395), (.082, -.430), (.104, -.460), (.134, -.484), (.160, -.496), (.172, -.502)]
    outer = spun(prof, BRIGHT, 36, (0, 0, Z), caps=False); bell = [metal(outer)]
    lipring = spun([(.168, -.494), (.178, -.494), (.184, -.502), (.183, -.511), (.176, -.516), (.168, -.512), (.163, -.505)], BRIGHT, 36, (0, 0, Z), caps=False); bell.append(metal(lipring, hexc("EDB84E")))
    inn = spun([(.164, -.506), (.130, -.486), (.098, -.462), (.076, -.430), (.062, -.395), (.054, -.350), (0, -.345)], hexc("A86A33"), 30, (0, 0, Z), caps=False, colors=[hexc("C98A3A"), hexc("A8662F"), hexc("7E4527"), hexc("5A2E24"), hexc("3A2028"), hexc("2A1A26")]); bell.append(inn)
    bell.append(metal(spun([(.054, -.326), (.064, -.330), (.066, -.338), (.063, -.346), (.056, -.348)], COPPER, 30, (0, 0, Z), caps=False), COPPER, hexc("FFD9B0")))
    for i in range(14): a = 2 * math.pi * i / 14; d = Vector((math.sin(a), .55, math.cos(a))); bell.append(dome((.147 * math.sin(a), -.488, Z + .147 * math.cos(a)), d, .0062, hexc("FFE39A"), 6))
    boots = {}
    for n, s, c in (("L", 1, None), ("R", -1, None)):
        B = boot_parts(150, 12, top=-.02); tilt = Matrix.Translation((s * .060, -.548, Z + .020)) @ Euler((math.radians(-90 - 12), 0, 0)).to_matrix().to_4x4() @ Euler((0, 0, math.radians(s * 20))).to_matrix().to_4x4() @ Matrix.Scale(.92, 4)
        for o in B: o.data.transform(tilt)
        boots["boot" + n] = B
    parts = dict(body=body, crank=crank, bell=bell, dialhand=hand_, **boots); print("   ", {n: sum(tris(o) for o in p) for n, p in parts.items()})
    finish("wellington", parts, {"crank": C, "bell": (0, -.306, Z), "dialhand": m @ Vector((0, 0, .0085)), "bootL": (.066, -.40, Z), "bootR": (-.066, -.40, Z)}, {n: "body" for n in ("crank", "bell", "dialhand", "bootL", "bootR")},
           {"grip": (GRIP, "body"), "fore": (FORE, "body")}, budget=9000)
    tilt_joint("wellington", {"dialhand": m})
    shots("wellington_fp", [{"eye": (.20, .47, .27), "at": (.20, -.53, .13), "fov": 62}], size=900, cols=1, wide=16 / 9); shots("wellington_views", [(148, 30, 1.2), (-60, 15, 1.1), (90, 5), (0, 0)], cols=2)


# ---- the hand -------------------------------------------------------------------------------------------------------
def hand():
    """Right hand closed round a bar that lies along y through the origin."""
    start("hand"); WOOL, WOOL_LIGHT, WAX, WAX_DARK = hexc("2B7C8A"), hexc("FFF0D0"), hexc("F4AE2B"), hexc("C9801F"); parts = []
    fingers = melt(.014, *[path([(-.054, y, -.026), (-.030, y - .004, -.064), (.018, y - .006, -.071), (.053, y - .004, -.044), (.060 - b, y, -.006 - b)], [.027, .026, .0245, .0225, .0195]) for y, b in ((-.050, .004), (-.016, 0), (.018, .005))])
    back = melt(.03, ell((-.063, -.004, .002), (.030, .062, .050), (0, 0, 6)), cap((-.062, .040, -.008), (-.077, .085, -.026), .034, .031))
    thumb = path([(-.058, .030, .022), (-.036, .000, .054), (-.004, -.034, .066), (.014, -.058, .060)], [.027, .0265, .0245, .0215], .015); mitt = carve(.012, melt(.016, melt(.022, back, fingers), thumb), cap((0, -.2, 0), (0, .2, 0), .0395))
    along = lambda p: (p - np.array((-.062, .040, -.008))) @ (np.array((-.015, .045, -.018)) / .0507)
    parts.append(sculpt(mitt, (-.14, -.11, -.12), (.10, .13, .11), .005, 385, WOOL, [(lambda p: .002 - along(p), WOOL_LIGHT, .02), (lambda p: .018 - along(p), WOOL, .02)]))
    w, e = Vector((-.078, .096, -.030)), Vector((-.200, .410, -.190)); d = (e - w).normalized(); m = Matrix.Translation(w) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4(); n = 16

    def ring(r, z, wob=0, seed=0, rib=0): return np.array([(m @ Vector(((r + wob * math.sin(3 * a + seed) + (rib if i % 2 else -rib)) * math.cos(a), (r + wob * math.sin(2 * a + seed) + (rib if i % 2 else -rib)) * math.sin(a), z)))[:] for i, a in enumerate(2 * math.pi * k / n for k in range(n))])
    parts.append(rows([ring(.030, -.026, 0, 0, .0012), ring(.0375, -.016, 0, 0, .0016), ring(.0385, .010, 0, 0, .0016), ring(.037, .03, 0, 0, .0016)], [WOOL], closed=True))
    parts.append(rows([ring(.040, .040), ring(.050, .010), ring(.0525, .004), ring(.0565, .006), ring(.0580, .016), ring(.0565, .050), ring(.0545, .054)], [WAX_DARK, WAX_DARK, hexc("FFC650"), hexc("FFC650"), hexc("FFC650"), WAX_DARK], closed=True))
    sleeve = rows([ring(.0545, .054), ring(.056, .085, .0015, 1), ring(.0605, .110, .003, 2), ring(.0575, .135, .002, 3), ring(.064, .175, .004, 4), ring(.0610, .205, .002, 5), ring(.069, .250, .004, 6), ring(.072, .330, .002, 7), ring(.074, .385)], [WAX], closed=True); inv = m.inverted()
    folds = [(.054, 0), (.075, .5), (.108, 1), (.135, 0), (.172, 1), (.205, .1), (.25, 1), (.385, .6)]; tone = [(z, mix(hexc("D9871F"), hexc("FFC23E"), k)) for z, k in folds]; parts.append(paint_fn(sleeve, lambda co, n, c: ramp(tone, (inv @ co).z)))
    parts.append(rows([ring(.074, .385), ring(.001, .39)], [WAX_DARK], closed=True)); b = m @ Vector((-.020, .056, .032)); nrm = (b - (m @ Vector((0, 0, .032)))).normalized(); parts += [dome(b, nrm, .011, hexc("E2493F"), 10, .5)]
    print("   ", [tris(o) for o in parts]); finish("hand", {"hand": parts}, budget=1200, dist=.16)
    stage("held", HELD, [{"eye": (.20, .47, .27), "at": (.20, -.53, .13), "fov": 62}, (140, 35, 1.3)], cols=1, size=900, wide=16 / 9, tints=((.91, .30, .24), (1, .93, .78), (.2, .45, .3)))


HELD = [("wellington", (0, 0, 0), (0, 0, 0), 1), ("hand", GRIP, (0, 0, 0), 1), ("hand", FORE, (0, 0, 0), (-1, 1, 1))]

# ---- coat buttons ---------------------------------------------------------------------------------------------------
def disc(holes, r=.045, n=12):
    """A sewn button lying flat: dished face, thick rim, dark holes with a cross of thread."""
    ring = lambda q, z: np.array([(q * math.cos(2 * math.pi * i / n), q * math.sin(2 * math.pi * i / n), z) for i in range(n)]); parts = [rows([ring(r * .94, 0), ring(r, .006), ring(r * .93, .013), ring(r * .74, .0125), ring(r * .66, .009)], [KEY_A], closed=True), mesh(ring(r * .66, .009), [tuple(range(n))], KEY_A)]
    parts += [mesh([(x + .0072 * math.cos(2 * math.pi * i / 5), y + .0072 * math.sin(2 * math.pi * i / 5), .0096) for i in range(5)], [tuple(range(5))], NAVY_INK, False) for x, y in holes]; return parts


def thread(a, b, w=.0026, z=.0108):
    a, b = Vector((*a, z)), Vector((*b, z)); d = (b - a).normalized(); s = Vector((-d.y, d.x, 0)) * w; return mesh([a - s, b - s, b + s, a + s], [(0, 1, 2, 3)], CREAMY, False)


def button_0(): start("button_0"); finish("button_0", {"button_0": disc([(-.013, 0), (.013, 0)]) + [thread((-.013, 0), (.013, 0))]}, budget=120)


def button_1(): start("button_1"); h = .0115; finish("button_1", {"button_1": disc([(h, h), (-h, h), (h, -h), (-h, -h)], n=10) + [thread((-h, -h), (h, h)), thread((-h, h), (h, -h), z=.0114)]}, budget=120)


def button_2():
    """Duffel toggle."""
    start("button_2"); finish("button_2", {"button_2": [lathe([(0, -.045), (.009, -.043), (.0145, -.028), (.0105, 0), (.0145, .028), (.009, .043), (0, .045)], (0, 0, .0145), (90, 0, 0), KEY_A, 7, caps=False, colors=None), lathe([(.0135, -.007), (.0155, 0), (.0135, .007)], (0, 0, .0145), (90, 0, 0), CREAMY, 7, caps=False)]}, budget=120)


def button_3():
    """Pea-coat button with a cream anchor."""
    start("button_3"); n = 11; r = .045; ring = lambda q, z: np.array([(q * math.cos(2 * math.pi * i / n), q * math.sin(2 * math.pi * i / n), z) for i in range(n)]); parts = [rows([ring(r * .94, 0), ring(r, .006), ring(r * .90, .013), ring(r * .82, .0105)], [KEY_A], closed=True), mesh(ring(r * .82, .0105), [tuple(range(n))], KEY_A)]; z = .0122
    q = lambda pts: mesh([(x, y, z) for x, y in pts], [tuple(range(len(pts)))], CREAMY, False); parts += [q([(-.0028, -.022), (.0028, -.022), (.0028, .016), (-.0028, .016)]), q([(-.012, .006), (.012, .006), (.012, .0115), (-.012, .0115)]), q([(-.004, .016), (.004, .016), (.004, .025), (-.004, .025)]), q([(-.026, -.006), (-.014, -.0245), (-.004, -.028), (-.004, -.021), (-.013, -.016)]), q([(.026, -.006), (.013, -.016), (.004, -.021), (.004, -.028), (.014, -.0245)])]
    finish("button_3", {"button_3": parts}, budget=120)


if __name__ == "__main__":
    for name in wanted("boot", "boot_far", "wellington", "hand", "button_0", "button_1", "button_2", "button_3"): globals()[name]()
