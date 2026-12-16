"""The Stand and the other fixtures of the camp: lily pads, weathervanes, perches, Nan's wireless.
Run: blender -b -P art/cast_stand.py -- stand lilypad vane perch_0 perch_1 perch_2 perch_3 perch_4 wireless"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_kit import *
from cast_kit import _m

PATINA, WALNUT, ENAMEL, ENAMEL_LIGHT, CORAL_RED, CREAMY, BULB = hexc("4FAF9C"), hexc("8A4B2B"), hexc("24396E"), hexc("3C62A8"), hexc("EE5D4C"), hexc("FFF6DF"), hexc("FFE9A8")


def patina(o): return metal(o, PATINA, hexc("D4F4DA"), hexc("1F4F58"))


def polar(r, a, z): return Vector((r * math.sin(math.radians(a)), -r * math.cos(math.radians(a)), z))       # a = 0 is the front


def drop(a, z, r, size, n, color):
    """An embossed raindrop on a round wall: a = degrees from the front, n = outward slope (up)."""
    out = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), n)).normalized(); side = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0)); up = out.cross(side) * -1
    if up.z < 0: up = -up
    c = polar(r, a, z); V, N = [c + out * size * .42], [out]
    for i in range(8):
        t = 2 * math.pi * i / 8; w = math.sin(t) * (1 - .55 * max(0, math.cos(t)) ** 1.5); h = math.cos(t) * (1.75 if math.cos(t) > 0 else 1); V.append(c + side * w * size + up * h * size - out * .004); N.append((side * w + up * h * .7 + out * .5).normalized())
    T = [(0, 1 + i, 1 + (i + 1) % 8) for i in range(8)]
    if (V[T[0][1]] - V[0]).cross(V[T[0][2]] - V[0]).dot(out) < 0: T = [(x, z_, y) for x, y, z_ in T]
    return skin(np.array([v[:] for v in V]), T, [color] * 8, np.array([v[:] for v in N]))


def frog_foot(a):
    """A cast brass leg with a three-toed frog foot, pointing out at angle a."""
    f = melt(.05, path([(0, -.30, .135), (0, -.44, .140), (0, -.480, .095), (0, -.45, .035)], [.050, .052, .042, .036], .05), *[melt(.02, cap((0, -.45, .030), (x, y, .022), .026, .020), ell((x, y, .026), (.036, .038, .028))) for x, y in ((-.085, -.565), (0, -.600), (.085, -.565))], ell((0, -.42, .145), (.075, .06, .035)))
    f = keep(.006, f, lambda p: -p[:, 2]); o = sculpt(f, (-.16, -.67, -.02), (.16, -.22, .31), .010, 88, BRIGHT); metal(o); move(o, rot=(0, 0, a)); return o


WAIST = [(.640, .330), (.720, .306), (.800, .292), (.870, .292), (.930, .304), (.990, .330), (1.040, .368)]      # height, radius


def lobe(a, z0, z1):
    """One plump rib of the fluted waist, at angle a."""
    R = []
    for t in (0, .2, .8, 1):
        z = z0 + (z1 - z0) * t; w = math.sin(math.pi * (.06 + .88 * t)) ** .45; r = np.interp(z, *zip(*WAIST)) - .002; R.append(np.array([polar(r + .019 * w * math.cos(math.radians(80 * u)), a + 8.6 * w * u, z)[:] for u in (-1, -.55, 0, .55, 1)]))
    return rows(R, [PATINA])


def stand():
    start("stand"); body = []
    body += [frog_foot(a) for a in (45, 135, 225, 315)]
    # drip tray with a puddle in it
    body.append(patina(lathe([(.36, .155), (.47, .170), (.535, .205), (.550, .240)], seg=20, caps=False))); body.append(metal(lathe([(.550, .236), (.571, .243), (.566, .266), (.546, .262)], seg=20, caps=False)))
    body.append(patina(lathe([(.546, .262), (.520, .222), (.500, .214)], seg=20, caps=False))); body.append(lit(lathe([(.505, .222), (.44, .222), (.30, .222)], color=hexc("69B7C6"), seg=20, caps=False, colors=[hexc("A9DDDD"), hexc("4C9FB5")]), .75))
    # the urn: foot, belly with enamel and raindrops, waist, flared mouth
    body.append(metal(lathe([(.300, .200), (.315, .225), (.300, .255), (.265, .275)], seg=20, caps=False)))
    body.append(patina(lathe([(.265, .270), (.285, .300), (.325, .350)], seg=20, caps=False)))
    body.append(lathe([(.325, .350), (.354, .410), (.368, .490), (.358, .570), (.334, .632)], seg=20, caps=False, color=ENAMEL)); by_normal(body[-1], lambda co, n, c: ramp([(.35, hexc("1B2A58")), (.48, ENAMEL), (.60, ENAMEL_LIGHT), (.64, hexc("5F8CCB"))], co.z))
    for z, r in ((.350, .330), (.632, .338)): body.append(metal(lathe([(r - .010, z - .020), (r + .013, z - .010), (r + .013, z + .010), (r - .012, z + .020)], seg=20, caps=False)))
    body.append(patina(lathe([(.330, .640), (.302, .735), (.291, .835), (.304, .930), (.342, 1.010), (.400, 1.072)], seg=20, caps=False)))
    body.append(metal(lathe([(.394, 1.062), (.430, 1.074), (.441, 1.106), (.424, 1.140), (.394, 1.146), (.376, 1.132)], seg=20, caps=False))); body.append(lathe([(.378, 1.134), (.340, 1.060), (.270, .900), (.250, .60), (0, .58)], seg=16, caps=False, color=INK, colors=[hexc("5E7F78"), hexc("34505A"), hexc("232E48"), hexc("1B2038")]))
    for a in range(0, 360, 30):
        if a: body.append(metal(drop(a, .478, .366, .036, -.05, BRIGHT), BRIGHT))
        body.append(metal(drop(a + 15, .548, .358, .020, .2, BRIGHT), hexc("CFE9E6"), (1, 1, 1), hexc("5F8CCB"))); body.append(metal(drop(a + 15, .425, .357, .017, -.25, BRIGHT), hexc("CFE9E6"), (1, 1, 1), hexc("5F8CCB")))
        body.append(dome(polar(.436, a + 15, 1.106), polar(1, a + 15, .1), .012, hexc("FFDF8A"), 4))
    # plump ribs round the waist and a coral band
    body += [metal(lobe(a, .675, .985), hexc("7FCDB6"), hexc("EAFBE4"), hexc("2A6A68")) for a in range(10, 370, 20)]
    body.append(lathe([(.306, .806), (.325, .812), (.325, .852), (.306, .858)], seg=20, caps=False, color=CORAL_RED))
    # front medallion: enamel oval with a golden brolly
    m = Matrix.Translation((0, -.335, .500)) @ Euler((math.radians(90), 0, 0)).to_matrix().to_4x4(); put = lambda o: (o.data.transform(m), o)[1]
    body.append(metal(put(move(lathe([(.085, .0), (.110, .022), (.110, .040), (.098, .050), (.088, .046)], seg=16, caps=False), scale=(1, 1.25, 1))))); body.append(lit(put(move(lathe([(.090, .046), (0, .054)], seg=16, caps=False, color=CREAMY), scale=(1, 1.25, 1))), .85))
    can = [(-.062, .008)] + [(-.062 * math.cos(math.pi * i / 10), .008 + .062 * math.sin(math.pi * i / 10)) for i in range(1, 10)] + [(.062, .008), (.041, .018), (.0207, .008), (0, .018), (-.0207, .008), (-.041, .018)]
    body.append(lit(put(mesh([(x, y, .057) for x, y in can], [tuple(reversed(range(len(can))))], CORAL_RED, False)), .9)); face_to(body[-1], (0, -1, 0)); body.append(lit(put(tube([(0, .075, .056), (0, -.050, .056), (.004, -.066, .056), (.016, -.072, .056), (.028, -.064, .056), (.030, -.052, .056)], .0045, hexc("8A4B2B"), 5)), .9))
    # arch at the back: two posts growing out of the tray, scrolls, a frog on top
    Y = .34
    for s in (1, -1):
        P = [(s * .36, Y - .02, .20), (s * .50, Y, .50), (s * .56, Y, 1.00), (s * .60, Y, 1.50), (s * .66, Y, 1.86), (s * .66, Y, 2.22), (s * .50, Y, 2.42), (s * .26, Y, 2.48), (0, Y, 2.50)]
        body.append(patina(tube(P, .03, seg=5, steps=2, radii=[.040, .036, .033, .031, .030, .028, .028, .028, .030])))
        for z, x in ((.62, .515), (1.22, .575), (1.74, .640)): body.append(metal(lathe([(.030, -.030), (.048, -.014), (.048, .014), (.030, .030)], (s * x, Y, z), seg=6, caps=False)))
        scroll = [Vector((s * (.462 + r * math.cos(t)), Y, 1.63 - r * math.sin(t))) for t, r in ((i * math.pi / 4.8, .135 * (1 - i / 14.4) + .016) for i in range(14))]; body.append(metal(tube(scroll, .016, seg=5, radii=[.018 - .006 * i / 13 for i in range(13)] + [.022])))
    # bell on a bracket, left as you look at it
    H = Vector((-.860, Y - .12, 1.560)); body.append(metal(tube([(-.590, Y, 1.420), (-.650, Y - .03, 1.60), (-.760, Y - .09, 1.690), (-.850, Y - .12, 1.660), (H.x, H.y, H.z + .010)], .016, seg=6, steps=2))); body.append(metal(lathe([(.0, -.02), (.022, -.016), (.028, 0), (.022, .016), (0, .02)], (-.755, Y - .088, 1.690), seg=7, caps=False)))
    bell = [metal(lathe([(.146, -.246), (.119, -.218), (.096, -.160), (.080, -.086), (.052, -.050), (.024, -.032), (0, -.012)], H, seg=16, caps=False)), metal(lathe([(.132, -.258), (.142, -.266), (.152, -.258), (.150, -.246), (.140, -.240)], H, seg=16, caps=False), hexc("FFC85A")),
            lathe([(0, -.07), (.078, -.120), (.100, -.200), (.134, -.258)], H, seg=16, caps=False, color=hexc("6E4128"), colors=[hexc("4A2B2C"), hexc("6E4128"), hexc("A86A33")]), metal(tube([H + Vector((0, 0, .022)), H + Vector((.018, 0, .004)), H + Vector((0, 0, -.016)), H + Vector((-.018, 0, .004))], .006, seg=4, closed=True, steps=2)), metal(lathe([(.088, -.116), (.092, -.108), (.090, -.099), (.080, -.092)], H, seg=16, caps=False), CORAL_RED, hexc("FFB09A"), hexc("8A2B3A"))]
    clapper = [tube([H + Vector((0, 0, -.075)), H + Vector((0, 0, -.245))], .008, hexc("8A4B2B"), 5), metal(bead(H + Vector((0, 0, -.262)), .030, color=BRIGHT, seg=8, rings=5)), tube([H + Vector((0, 0, -.28)), H + Vector((.006, 0, -.40)), H + Vector((0, 0, -.50))], .007, hexc("FFF0D0"), 5, steps=2), lathe([(.0, -.600), (.020, -.604), (.026, -.560), (.016, -.516), (.010, -.496), (0, -.492)], H, seg=7, caps=False, color=CORAL_RED, colors=[hexc("B93B3B"), hexc("B93B3B"), CORAL_RED, hexc("FFD27A"), hexc("FFD27A")])]
    # counter board
    B = Vector((0, Y - .075, 2.05)); board = [box(B + Vector((0, .030, 0)), (1.50, .050, .42), color=hexc("1A2144"), bevel=.012, seg=1)]
    for z in (.225, -.225): board.append(lit(metal(box(B + Vector((0, .010, z)), (1.60, .085, .050), color=BRIGHT, bevel=.016, seg=1), hexc("FFBE4E"), hexc("FFE9AC"), hexc("E09A38")), .9))
    for s in (1, -1): board.append(lit(metal(box(B + Vector((s * .775, .010, 0)), (.050, .085, .46), color=BRIGHT, bevel=.016, seg=1), hexc("FFBE4E"), hexc("FFE9AC"), hexc("E09A38")), .9))
    for sx in (1, -1):
        for sz in (1, -1): board.append(metal(dome(B + Vector((sx * .775, -.032, sz * .225)), (0, -1, 0), .034, seg=7, tall=.6))); board.append(dome(B + Vector((sx * .775, -.050, sz * .225)), (0, -1, 0), .016, CORAL_RED, 6, .7))
        board.append(patina(box(B + Vector((sx * .62, .055, 0)), (.07, .04, .40), bevel=0)))
    glow = []
    for s in (1, -1):
        x = s * .44; board.append(metal(tube([B + Vector((x, .0, .240)), B + Vector((x, .0, .33)), B + Vector((x, -.06, .385)), B + Vector((x, -.14, .375)), B + Vector((x, -.175, .335))], .011, seg=5, steps=2)))
        L = B + Vector((x, -.178, .345)); tilt = (-24, 0, 0); board.append(patina(lathe([(.105, -.085), (.096, -.055), (.062, -.014), (.020, .008), (0, .026)], L, tilt, seg=13, caps=False))); glow += [lit(lathe([(0, -.050), (.060, -.052), (.102, -.083)], L, tilt, seg=13, caps=False, color=BULB), 1), lit(bead(L + Vector((0, .032, -.072)), .040, color=hexc("FFFDF0"), seg=7, rings=4), 1)]
        board.append(metal(lathe([(.101, -.089), (.111, -.084), (.101, -.077)], L, tilt, seg=13, caps=False)))
    parts = shed(dict(body=body + finial((0, Y, 2.515)), bell=bell, clapper=clapper, board=board, glow=glow), floor=True); print("   ", [sum(tris(o) for o in p) for p in parts.values()])
    finish("stand", parts, {"bell": H, "clapper": H + Vector((0, 0, -.07)), "board": B + Vector((0, .005, 0)), "glow": B}, {"bell": "body", "clapper": "bell", "board": "body", "glow": "board"}, {"mouth": ((0, 0, 1.13), "body")}, budget=6000, dist=.5)
    shots("stand_views", [{"eye": (0, -6.2, 1.5), "at": (0, 0, 1.36), "fov": 27}, {"eye": (-2.6, -4.2, 1.6), "at": (0, 0, 1.38), "fov": 34}, {"eye": (-.7, -1.5, 1.6), "at": (0, 0, 1.0), "fov": 60}], size=900)


def finial(at):
    """A small golden frog, very pleased with itself."""
    f = melt(.03, ell((0, .02, .060), (.075, .070, .060)), ell((0, -.030, .105), (.070, .060, .038)), both(ell((.040, -.030, .140), (.027, .027, .027))), both(ell((.075, .010, .035), (.030, .060, .035))), both(cap((.050, -.050, .070), (.050, -.075, .010), .018, .014)), both(ell((.085, -.050, .010), (.030, .045, .010))))
    o = metal(sculpt(f, (-.14, -.13, -.02), (.14, .12, .19), .007, 182, BRIGHT), hexc("FFC24A")); out = [o]
    for s in (1, -1): out.append(dome((s * .040, -.054, .145), (s * .1, -1, .15), .012, NAVY_INK, 7, .4))
    out += [metal((lathe([(.0, -.03), (.055, -.030), (.062, -.018), (.050, -.004), (0, 0)], seg=10, caps=False)))]; return [move(q, at, scale=1.4) for q in out]


# ---- lily pad -------------------------------------------------------------------------------------------------------
def lilypad():
    start("lilypad"); n = 15; gap = 26; A = [math.radians(gap / 2 + (360 - gap) * i / n) for i in range(n + 1)]; wob = lambda a: 1 + .035 * math.sin(3 * a + 1) + .02 * math.sin(5 * a)
    ring = lambda r, z, dz=0: np.array([(r * wob(a) * math.sin(a), -r * wob(a) * math.cos(a), z + dz * math.sin(2 * a + .6)) for a in A]); deep, mid, pale, edge = hexc("2F7F55"), hexc("4FA85A"), hexc("9CCB62"), hexc("C9D872")
    top = rows([ring(.0, .031), ring(.22, .022, .003), ring(.44, .020, .006), ring(.515, .038, .012), ring(.545, .062, .016)], [mid], flip=True); lit(top, .82)
    paint_fn(top, lambda co, nn, c: ramp([(.0, pale), (.10, mid), (.34, mix(mid, deep, .45)), (.46, mid), (.55, edge)], co.xy.length)); under = rows([ring(.545, .062, .016), ring(.535, .030, .012), ring(.46, -.020)], [hexc("A8557A"), hexc("7E3A66")], flip=True); parts = [top, under]
    for a, s in ((0, 1), (-1, -1)):                                                        # the two cut sides of the notch
        side = [r[a] for r in (ring(.0, .031), ring(.22, .022, .003), ring(.44, .020, .006), ring(.515, .038, .012), ring(.545, .062, .016), ring(.535, .030, .012), ring(.46, -.020), ring(.0, -.030))]; parts.append(face_to(mesh(side, [tuple(range(8))], hexc("8E4470"), False), (-s, 0, 0)))
    for i in range(9):
        a = math.radians(32 + 37 * i); d, s = Vector((math.sin(a), -math.cos(a), 0)), Vector((math.cos(a), math.sin(a), 0)); parts.append(mesh([d * .05 - s * .006 + Vector((0, 0, .033)), d * .05 + s * .006 + Vector((0, 0, .033)), d * .27 + s * .004 + Vector((0, 0, .0262)), d * .43 + Vector((0, 0, .0245)), d * .27 - s * .004 + Vector((0, 0, .0262))], [(0, 1, 2, 3, 4)], hexc("A9D27C"), False)); face_to(lit(parts[-1], .9), (0, 0, 1))
    parts += blossom(Vector((-.36, .31, .040)), .165); finish("lilypad", {"lilypad": parts}, budget=300, dist=.3); shots("lilypad_views", [(-30, 45, 1.3), (20, 15, 1.2)], cols=2)


def blossom(at, r):
    """Water lily: two rings of cupped petals, pink to white."""
    out = []
    for ring_, n, tilt, k in ((0, 7, 24, 1), (1, 5, 56, .78)):
        for i in range(n):
            a = 2 * math.pi * (i + .5 * ring_) / n; d, s = Vector((math.sin(a), -math.cos(a), 0)), Vector((math.cos(a), math.sin(a), 0)); e = math.radians(tilt); f = d * math.cos(e) + Vector((0, 0, 1)) * math.sin(e); u = Vector((0, 0, 1)) * math.cos(e) - d * math.sin(e); R = r * k
            o = mesh([at + f * R * .10, at + f * R * .55 - s * R * .30 + u * R * .06, at + f * R * 1.0 + u * R * .16, at + f * R * .55 + s * R * .30 + u * R * .06, at + f * R * .55 - u * R * .03], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], (1, 1, 1)); face_to(o, u); pale, hot = (hexc("FFF3EE"), hexc("F58BB0")) if ring_ == 0 else (hexc("FFFDF6"), hexc("FFC3D2"))
            if ring_ == 0: out.append(face_to(mesh([at + f * R * .10, at + f * R * .55 - s * R * .30 + u * R * .05, at + f * R * .99 + u * R * .15, at + f * R * .55 + s * R * .29 + u * R * .05, at + f * R * .55 - u * R * .06], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)], hexc("F8A9C4"), False), -u))
            out.append(lit(paint_fn(o, lambda co, n_, c: mix(hot, pale, min(1, (co - at).length / R / .9))), .7))
    return out + [lit(dome(at + Vector((0, 0, r * .12)), (0, 0, 1), r * .22, hexc("F7B733"), 6, 1), .8)]


# ---- weathervane ----------------------------------------------------------------------------------------------------
LETTERS = {"N": [[(0, 0), (0, 1)], [(0, 1), (.7, 0)], [(.7, 0), (.7, 1)]], "E": [[(0, 0), (0, 1)], [(0, 1), (.65, 1)], [(0, .5), (.5, .5)], [(0, 0), (.65, 0)]], "S": [[(.65, .9), (.1, .95)], [(.1, .95), (.05, .55)], [(.05, .55), (.65, .45)], [(.65, .45), (.6, .05)], [(.6, .05), (0, .08)]], "W": [[(0, 1), (.2, 0)], [(.2, 0), (.42, .7)], [(.42, .7), (.64, 0)], [(.64, 0), (.84, 1)]]}


def flat(pts, y, t, color):
    """A plate cut out of the xz plane, both faces and the edge."""
    n = len(pts); V = [(x, y - t / 2, z) for x, z in pts] + [(x, y + t / 2, z) for x, z in pts]; area = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)); f, b = tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1)); e = [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]
    if area < 0: f, b, e = f[::-1], b[::-1], [q[::-1] for q in e]
    return mesh(V, [f, b] + e, color)


def vane():
    start("vane"); post = [Vector(p) for p in ((.05, .0, -.5), (.03, 0, .3), (-.04, .02, 1.05), (.045, -.02, 1.95), (0, 0, 2.96))]; TOP = 2.96; body = []
    body.append(paint_fn(tube(post, .04, seg=5, steps=2, radii=[.062, .058, .050, .042, .026]), lambda co, n, c: ramp([(-.5, hexc("3F3A46")), (.25, hexc("5E4436")), (.9, hexc("A8683C")), (2.6, hexc("C98A55"))], co.z)))
    for z, x in ((.42, .020), (1.42, .002)): body.append(lathe([(.054, -.03), (.066, -.02), (.054, .03)], (x, 0, z), seg=6, caps=False, color=hexc("F4E3C1")))
    body.append(metal(lathe([(.02, -.05), (.062, -.02), (.062, .02), (.02, .05)], (0, 0, 2.52), seg=6, caps=False)))
    for a, ch in ((0, "S"), (90, "E"), (180, "N"), (270, "W")):
        d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0)); body.append(metal(tube([d * .04 + Vector((0, 0, 2.52)), d * .40 + Vector((0, 0, 2.52))], .013, seg=4)))
        for p, q in LETTERS[ch]:
            P, Q = Vector((p[0] * .16 - .055, 0, p[1] * .18)), Vector((q[0] * .16 - .055, 0, q[1] * .18)); D = (Q - P).normalized(); S = Vector((-D.z, 0, D.x)) * .016; at = d * .40 + Vector((0, 0, 2.54)); pts = [P - S - D * .012, Q - S + D * .012, Q + S + D * .012, P + S - D * .012]
            for y in (-.008, .008): body.append(face_to(mesh([v + at + Vector((0, y, 0)) for v in pts], [(0, 1, 2, 3)], INK, False), (0, y, 0)))
    Z = TOP + .06; arrow = [metal(lathe([(.0, -.07), (.038, -.05), (.046, 0), (.030, .05), (.014, .07)], (0, 0, TOP), seg=6, caps=False)), metal(tube([(0, -.46, Z), (0, .40, Z)], .020, seg=6))]
    side = lambda o: move(o, rot=(0, 0, 90)); up = lambda pts, dy=0: [(x, z + Z) for x, z in pts]
    arrow.append(side(flat(up([(-.40, -.135), (-.74, 0), (-.40, .135), (-.455, 0)]), 0, .055, CORAL_RED))); arrow.append(side(flat(up([(.26, 0), (.44, .165), (.70, .20), (.60, .0), (.70, -.20), (.44, -.165)]), 0, .038, KEY_A))); arrow.append(side(flat(up([(.40, -.020), (.40, .020), (.63, .022), (.63, -.022)]), 0, .050, CREAM)))
    c = Vector((0, 0, Z + .10)); arrow.append(tube([c - Vector((0, 0, .10)), c + Vector((0, 0, .36))], .012, hexc("8A4B2B"), 4)); n = 8; R = lambda r, z, sc=0: np.array([(r * math.sin(2 * math.pi * i / n), -r * math.cos(2 * math.pi * i / n), c.z + z + (sc if i % 2 else 0)) for i in range(n)])
    arrow += [rows([R(.205, .10, .030), R(.165, .205), R(.085, .275), R(.001, .300)], [KEY_A], closed=True), rows([R(.205, .10, .030), R(.001, .22)], [KEY_A], closed=True, flip=True), metal(bead(c + Vector((0, 0, .37)), .026, seg=5))]
    print("   ", sum(tris(o) for o in body), sum(tris(o) for o in arrow)); finish("vane", {"body": body, "arrow": arrow}, {"arrow": (0, 0, TOP)}, {"arrow": "body"}, budget=500, dist=.4); shots("vane_views", [(-35, 5, 1.1), {"eye": (1.2, -2.2, 2.4), "at": (0, 0, 2.95), "fov": 36}], cols=2)


# ---- perches --------------------------------------------------------------------------------------------------------
def plank(c, size, color, rot=(0, 0, 0), b=.012): return wonk(box(c, size, rot, color, b, 1), .006, 3, c[0] * 5 + c[2])


def perch_0():
    """Barrel."""
    start("perch_0"); n = 16; parts = []; prof = [(.30, -.5), (.355, -.25), (.375, .02), (.365, .28), (.325, .53)]; o = lathe(prof, seg=n, caps=False, color=WOOD)
    at = o.data.color_attributes["Col"]
    for p in o.data.polygons:
        k = int(math.floor(math.atan2(p.center.y, p.center.x) / (2 * math.pi) * n + n)) // 2; c = (hexc("B9743F"), hexc("9C5A34"), hexc("C98A4E"), hexc("8A4D30"))[(k * 7) % 4]
        for li in p.loop_indices: at.data[li].color_srgb = (*c, 1)
    parts.append(o); parts.append(lathe([(.325, .53), (.315, .555), (.290, .552), (.285, .520)], seg=n, caps=False, color=hexc("D9A86C"))); parts.append(lathe([(.286, .550), (.0, .552)], seg=n, caps=False, color=hexc("C08650")))
    for x in (-.19, -.065, .06, .185): parts.append(box((x, 0, .552), (.008, 2 * math.sqrt(.28 ** 2 - x * x) * .97, .006), color=hexc("6E4128"), bevel=0))
    for z, r in ((-.02, .378), (.40, .352)): parts.append(metal(lathe([(r - .006, z - .035), (r + .008, z - .030), (r + .006, z + .030), (r - .012, z + .035)], seg=n, caps=False), hexc("6F7F9A"), hexc("DCEBF2"), hexc("2B3150")))
    for a in (20, 200): parts.append(dome((.386 * math.sin(math.radians(a)), -.386 * math.cos(math.radians(a)), -.02), polar(1, a, 0), .016, hexc("A9B8C8"), 5))
    parts.append(metal(lathe([(.0, -.03), (.028, -.03), (.028, 0), (.018, .03), (0, .03)], (0, -.385, .12), (90, 0, 0), seg=8, caps=False))); parts.append(metal(box((0, -.425, .155), (.07, .014, .020), bevel=.005, seg=1))); parts.append(moss(.38, n)); finish("perch_0", {"perch_0": parts}, budget=700, dist=.3)


def moss(r, n, color=None):
    """A tide line of green at the water."""
    return lathe([(r + .004, -.10), (r + .010, -.02), (r + .006, .035), (r - .004, .05)], seg=n, caps=False, color=color or hexc("5C8A4E"), colors=[hexc("35564A"), hexc("5C8A4E"), hexc("8FB04A")])


def crate(c, size, yaw, tone, n=3):
    """Open-slatted fruit crate."""
    x, y, z = size; out = [box((0, 0, 0), (x * .9, y * .9, z * .9), color=hexc("4A3038"), bevel=0)]
    for sy in (1, -1):
        for i in range(n): out.append(plank((0, sy * (y / 2 - .012), -z / 2 + z * (i + .5) / n), (x, .024, z / n * .80), mix(tone, hexc("FFE0A8"), .12 * ((i * 7 + (sy > 0)) % 3)), b=0))
    for sx in (1, -1):
        for i in range(n): out.append(plank((sx * (x / 2 - .012), 0, -z / 2 + z * (i + .5) / n), (.024, y * .96, z / n * .80), mix(tone, hexc("5A3A40"), .15 * ((i + (sx > 0)) % 2)), b=0))
        for sy in (1, -1): out.append(box((sx * (x / 2 - .028), sy * (y / 2 + .004), 0), (.055, .022, z * 1.02), color=mix(tone, hexc("FFE7B8"), .35), bevel=0))
    for o in out: move(o, c, (0, 0, yaw))
    return out


def perch_1():
    """Two crates, the top one askew, with oranges nobody has eaten."""
    start("perch_1"); parts = crate((0, 0, -.20), (.78, .62, .60), 4, hexc("A8683C"), 3) + crate((.02, .0, .30), (.66, .54, .44), -11, hexc("D08A4A"), 3)
    for i in range(4): parts.append(move(plank((-.245 + i * .163, 0, 0), (.150, .55, .028), (hexc("E3AD6B"), hexc("CF9350"), hexc("EBBB7C"), hexc("D69C58"))[i]), (.02, 0, .536), (0, 0, -11)))
    for x, y, r in ((.46, -.26, .055), (.50, -.15, .05)): parts.append(bead((x, y, .02), r, color=hexc("F58A3C"), seg=6, rings=4))
    m = Matrix.Translation((.02, 0, .30)) @ Matrix.Rotation(math.radians(-11), 4, 'Z'); lab = mesh([m @ Vector(v) for v in ((-.16, -.287, -.10), (.16, -.287, -.10), (.16, -.287, .10), (-.16, -.287, .10))], [(0, 1, 2, 3)], CREAMY, False); parts.append(lab); parts.append(mesh([m @ Vector((.0 + .07 * math.cos(a) * (1 + .12 * math.cos(3 * a)), -.290, .07 * math.sin(a))) for a in [2 * math.pi * i / 12 for i in range(12)]], [tuple(range(12))], hexc("F58A3C"), False)); parts.append(mesh([m @ Vector(v) for v in ((.0, -.292, .06), (.05, -.292, .085), (.075, -.292, .06), (.03, -.292, .05))], [(3, 2, 1, 0)], hexc("5F9A58"), False)); face_to(parts[-1], (0, -1, 0))
    finish("perch_1", {"perch_1": parts}, budget=700, dist=.3)


def perch_2():
    """An upturned tin bath."""
    start("perch_2"); n = 16; e = lambda r, z, sx=1.42: np.array([(r * sx * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z) for i in range(n)]); tin, lite, dark = hexc("8FA6B4"), hexc("E4F1F0"), hexc("46597A")
    o = rows([e(.385, -.10, 1.36), e(.365, .05, 1.36), e(.330, .30, 1.38), e(.300, .50, 1.40), e(.270, .545, 1.42), e(.0, .552)], [tin], closed=True); parts = [metal(o, tin, lite, dark)]
    parts.append(metal(tube([tuple(v) for v in e(.392, -.07, 1.36)], .024, seg=5, closed=True), tin, lite, dark)); parts.append(metal(tube([tuple(v) for v in e(.352, .20, 1.37)], .009, seg=3, closed=True), tin, lite, dark))
    for s in (1, -1): parts.append(metal(tube([(s * .475, -.09, .28), (s * .555, -.07, .265), (s * .570, 0, .26), (s * .555, .07, .265), (s * .475, .09, .28)], .014, seg=4, steps=2), BRIGHT))
    for a in (200, 250, 310): parts.append(dome((.345 * 1.37 * math.cos(math.radians(a)), .345 * math.sin(math.radians(a)), .22), (math.cos(math.radians(a)), math.sin(math.radians(a)), .1), .014, dark, 6))
    parts.append(mesh([(.12 + .10 * math.cos(t) * (1 + .1 * math.sin(3 * t)), .02 + .075 * math.sin(t), .5535) for t in [2 * math.pi * i / 9 for i in range(9)]], [tuple(range(9))], hexc("C9693F"), False)); parts += [bead((-.16, .09, .575), (.045, .032, .024), (0, 0, 20), hexc("FFC9CF"), 7, 4)]
    finish("perch_2", {"perch_2": parts}, budget=700, dist=.3)


def perch_3():
    """Step ladder with a chimney pot for company."""
    start("perch_3"); parts = []; red = hexc("E2594A")
    for s in (1, -1): parts += [plank((s * .25, -.13, .02), (.055, .080, 1.10), red, (-14, 0, 0)), plank((s * .23, .22, .0), (.045, .060, 1.08), hexc("B93F45"), (17, 0, 0))]
    for i, z in enumerate((-.22, .05, .30)): parts.append(plank((0, -.165 - .245 * (.25 - z) + .04, z), (.50, .15, .035), (hexc("F2C078"), hexc("E0A35C"), hexc("F2C078"))[i]))
    parts.append(plank((0, .03, .530), (.64, .40, .042), hexc("F6CB86"), b=.014)); parts.append(plank((0, .24, .12), (.46, .03, .05), hexc("E0A35C")))
    for sx in (1, -1):
        for y in (-.10, .16): parts.append(dome((sx * .25, y, .551), (0, 0, 1), .013, hexc("8A4B2B"), 5))
    clay = [hexc("8E3F38"), hexc("C0603F"), hexc("D9774A"), hexc("E8935F"), hexc("F2B27C")]; parts.append(lathe([(.15, -.5), (.145, .0), (.118, .30), (.150, .33), (.150, .375), (.120, .385)], (.46, .10, 0), (0, 4, 0), seg=12, caps=False, color=clay[2], colors=clay)); parts.append(lathe([(.120, .385), (.100, .30), (0, .28)], (.46, .10, 0), (0, 4, 0), seg=12, caps=False, color=hexc("33242E")))
    finish("perch_3", {"perch_3": parts}, budget=700, dist=.3)


def perch_4():
    """Ship's bollard in three turns of rope."""
    start("perch_4"); n = 14; iron, lite, dark = hexc("3D5A86"), hexc("C5DDF0"), hexc("1F2A4C"); parts = [metal(lathe([(.36, -.5), (.34, -.10), (.265, .02), (.245, .22), (.265, .34), (.345, .40), (.372, .46), (.350, .525), (.29, .55), (0, .55)], seg=n, caps=False), iron, lite, dark)]
    parts.append(lathe([(.366, .440), (.378, .455), (.378, .475), (.364, .492)], seg=n, caps=False, color=CREAM)); rope = []
    for i in range(37): t = i / 36; a = t * 3.1 * 2 * math.pi + .6; r = .292 + .012 * math.sin(a * 2); rope.append((r * math.cos(a), r * math.sin(a), .065 + .205 * t))
    a = .6; tail = [(.62, .34, -.22), (.50, .30, -.06), (.36, .26, .03)]; o = tube(tail + rope[2:], .034, hexc("E8C88A"), 5); at = o.data.color_attributes["Col"]
    for p in o.data.polygons:
        c = hexc("F6DDA4") if (p.index // 5) % 2 else hexc("CFA062")
        for li in p.loop_indices: at.data[li].color_srgb = (*c, 1)
    parts.append(o); finish("perch_4", {"perch_4": parts}, budget=700, dist=.3)


# ---- Nan's wireless -------------------------------------------------------------------------------------------------
def wireless():
    start("wireless"); body = []
    half_ = [(.0, .020), (.110, .020), (.138, .030), (.150, .056), (.151, .120), (.147, .165), (.132, .202), (.102, .232), (.060, .249), (.0, .255)]; O = np.array([(x, 0, z) for x, z in half_] + [(-x, 0, z) for x, z in half_[-2:0:-1]]); c0 = np.array((0, 0, .130)); ol = lambda k, y: c0 + (O - c0) * (1 - k / .13) + (0, y, 0)
    cream, deep = hexc("F9E9C6"), hexc("5A2C22"); back_ = rows([ol(0, -.052), ol(-.002, .0), ol(0, .052), ol(.008, .068), ol(.022, .074), ol(.13, .075)], [WALNUT], closed=True, flip=True); body.append(by_normal(back_, lambda co, n, c: ramp([(-1, deep), (.1, WALNUT), (.8, hexc("B8703C")), (1, hexc("C98552"))], n.z)))
    body.append(rows([ol(-.001, -.054), ol(.002, -.068), ol(.010, -.0765), ol(.022, -.0785)], [cream], closed=True)); body.append(face_to(mesh(ol(.022, -.0785), [tuple(range(len(O)))], cream, False), (0, -1, 0))); body.append(metal(rows([ol(-.001, -.046), ol(-.006, -.048), ol(-.006, -.056), ol(-.001, -.058)], [BRIGHT], closed=True)))
    for k, (x0, z0) in enumerate(((.02, .0), (-.05, .01), (.09, .02))): body.append(mesh([(x0 * 1.0 + t, .0765, .07 + z0 + w) for t, w in ((-.02, 0), (.02, 0), (.02, .006), (-.02, .006))], [(3, 2, 1, 0)], INK, False)); face_to(body[-1], (0, 1, 0))
    # cloth grille behind three cream bars, sunburst like a rising sun
    c = Vector((-.052, -.0785, .128)); G = lambda r, y, n=20: np.array([(c.x + r * math.cos(2 * math.pi * i / n), y, c.z + r * math.sin(2 * math.pi * i / n)) for i in range(n)]); body.append(face_to(rows([G(.066, -.0795), G(.001, -.0795)], [hexc("C9573F")], closed=True), Vector((0, -1, 0)))); body.append(metal(tube([tuple(v) for v in G(.068, -.079)], .0055, seg=5, closed=True)))
    for i in range(9):
        x = c.x - .052 + .013 * i; h = math.sqrt(.064 ** 2 - (x - c.x) ** 2)
        if i % 2: body.append(face_to(mesh([(x - .0035, -.0800, c.z - h), (x + .0035, -.0800, c.z - h), (x + .0035, -.0800, c.z + h), (x - .0035, -.0800, c.z + h)], [(0, 1, 2, 3)], hexc("E88C5A"), False), (0, -1, 0)))
    for k, (z, w) in enumerate(((-.030, .112), (0, .128), (.030, .112))): body.append(box((c.x, -.083, c.z + z), (w, .008, .010), color=hexc("FFF3D6"), bevel=.0035, seg=1))
    # dial face
    d = Vector((.078, -.0785, .142)); F = lambda r, y, n=20: np.array([(d.x + r * math.cos(2 * math.pi * i / n), y, d.z + r * math.sin(2 * math.pi * i / n)) for i in range(n)]); body.append(metal(tube([tuple(v) for v in F(.052, -.079)], .0055, seg=5, closed=True))); body.append(lit(face_to(rows([F(.051, -.0800), F(.030, -.0800), F(.001, -.0800)], [hexc("FFE3A0"), hexc("2E8C8C")], closed=True), Vector((0, -1, 0))), .9))
    for i in range(12): a = math.radians(-120 + 240 * i / 11); s_, c_ = math.sin(a), math.cos(a); body.append(lit(move(box((0, 0, 0), (.0028, .0015, .010 if i % 3 else .015), color=NAVY_INK, bevel=0), (d.x + .041 * s_, -.0805, d.z + .041 * c_), (0, math.degrees(a), 0)), .9))
    dial = [metal(lathe([(.022, 0), (.024, .006), (.020, .014), (.010, .017), (0, .0172)], (d.x, -.080, d.z), (90, 0, 0), seg=16, caps=False)), box((d.x, -.0985, d.z + .007), (.004, .004, .020), color=CORAL_RED, bevel=.001, seg=1)]; dial.append(face_to(mesh([(d.x - .003, -.0818, d.z + .020), (d.x + .003, -.0818, d.z + .020), (d.x, -.0818, d.z + .046)], [(0, 1, 2)], CORAL_RED, False), (0, -1, 0)))
    for x, col in ((.048, CORAL_RED), (.078, hexc("FFF3D6")), (.108, hexc("2E8C8C"))): body.append(lathe([(.0115, 0), (.0115, .008), (.008, .012), (0, .0125)], (x, -.078, .052), (90, 0, 0), color=col, seg=10, caps=False))
    for sx in (1, -1):
        for sy in (1, -1): body.append(metal(bead((sx * .112, sy * .045, .012), (.020, .020, .013), seg=8, rings=4)))
    K = Vector((.152, 0, .100)); key = [metal(tube([K, K + Vector((.030, 0, 0))], .006, seg=7)), metal(lathe([(.011, -.004), (.014, 0), (.011, .004)], K + Vector((.004, 0, 0)), (0, 90, 0), seg=10))]
    for s in (1, -1): key.append(metal(tube([K + Vector((.030, 0, 0)), K + Vector((.038, 0, s * .018)), K + Vector((.054, 0, s * .026)), K + Vector((.068, 0, s * .016)), K + Vector((.062, 0, s * .004)), K + Vector((.034, 0, 0))], .0052, seg=6, steps=2)))
    A = Vector((-.088, .030, .238)); aerial = [metal(tube([A, A + Vector((-.012, 0, .060)), A + Vector((-.030, 0, .120)), A + Vector((-.012, 0, .158)), A + Vector((-.034, .004, .205)), A + Vector((-.062, .006, .262))], .0036, hexc("C9D6DE"), 6, radii=[.0045, .0042, .0038, .0034, .0030, .0026]), hexc("AEBECB"), (1, 1, 1)), metal(bead(A + Vector((-.062, .006, .266)), .0085, seg=7), CORAL_RED, hexc("FFC0B0")), metal(lathe([(.014, -.010), (.014, .004), (.007, .012)], A, seg=9, caps=False))]
    handle = [(-.068, .0, .240), (-.064, 0, .276), (-.030, 0, .294), (.030, 0, .294), (.064, 0, .276), (.068, 0, .240)]; body.append(tube(handle, .0075, hexc("9C4A32"), 6, steps=2))
    print("   ", {k: sum(tris(o) for o in v) for k, v in dict(body=body, dial=dial, key=key, aerial=aerial).items()})
    finish("wireless", dict(body=body, dial=dial, key=key, aerial=aerial), {"dial": (d.x, -.080, d.z), "key": K, "aerial": A}, {"dial": "body", "key": "body", "aerial": "body"}, budget=2500); shots("wireless_views", [(-18, 8, 1.2), (30, 20, 1.2)], cols=2, size=800)


def parade():
    """Every small thing from above and behind (picture only; BS_CHECK=1 to look for inside-out faces)."""
    import glob
    names = ["frog", "frog_far", "boot", "boot_far", "hand", "stand", "lilypad", "vane", "wireless", "nan", "wellington"] + [f"mate_{i}" for i in range(5)] + [f"perch_{i}" for i in range(5)] + [f"button_{i}" for i in range(4)] + [f"hat_{i}" for i in range(12)]
    for n in names: stage("check_" + n, [(n, (0, 0, 0), (0, 0, 0), 1)], [(-35, 20, 1.1), (145, 45, 1.1)], size=360, cols=2)


if __name__ == "__main__":
    for name in wanted("stand", "lilypad", "vane", "perch_0", "perch_1", "perch_2", "perch_3", "perch_4", "wireless"): globals()[name]()
    if "parade" in sys.argv: parade()
