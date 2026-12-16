"""The frog (and her far-away self). Run: blender -b -P art/cast_frog.py -- frog frog_far"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_kit import *
from cast_kit import _m

EYE, EYE_R, LID_R, HINGE = (.113, -.100, .440), .0735, .0812, (0, -.005, .285)
CORNER_Y = -.035                                                                  # how far back the mouth reaches


# ---- anatomy (fields) -----------------------------------------------------------------------------------------------
def lip(p):
    """Height of the mouth line: a wide smile that climbs into the cheeks, a touch higher on her left. Smug."""
    x = p[:, 0]; return .281 + .95 * x * x + 17 * x ** 4 + .050 * x


def gill(p):
    """Lower edge of the jaw opening: meets the mouth line at the corners."""
    t = np.clip((p[:, 1] + .23) / (CORNER_Y + .23), 0, 1.2); return .182 + (lip(p) - .182) * t ** 2.0


rump = ell((0, .080, .148), (.232, .196, .156))
belly = ell((0, -.020, .168), (.202, .172, .172))
skull = ell((0, -.085, .332), (.214, .166, .092))
jowls = both(ell((.118, -.090, .305), (.102, .120, .074)))
socket = both(ell((.110, -.058, .424), (.079, .076, .073)))
torso = melt(.10, rump, belly)
head = melt(.05, melt(.06, skull, jowls), socket)
face = melt(.13, torso, head)
chin = melt(.08, ell((0, -.088, .272), (.199, .163, .064)), ell((0, -.058, .240), (.162, .142, .074)))
hole = lambda p: np.maximum(np.maximum(p[:, 2] - lip(p), gill(p) - p[:, 2]), p[:, 1] - CORNER_Y)
flap = lambda p: np.maximum(face(p) + .0015 + .3 * np.maximum(0, hole(p)) + .3 * np.maximum(0, gill(p) - .003 - p[:, 2]), np.maximum(gill(p) - .018 - p[:, 2], p[:, 1] - CORNER_Y - .022))   # fills the opening exactly, its edges dive under the skin
jaw = melt(.014, chin, flap)
bib = lambda p: np.maximum(np.sqrt((p[:, 0] / .150) ** 2 + ((p[:, 2] - .150) / .170) ** 2) - 1, np.maximum(p[:, 1] * 8, (p[:, 2] - .262) * 8))


def side(s): return lambda f: (lambda p: f(np.stack([p[:, 0] * s, p[:, 1], p[:, 2]], 1)))


# one leg and one arm (her left, +x)
HIP, KNEE, ANKLE = (.140, .125, .115), (.232, -.055, .140), (.240, .110, .036)
thigh = melt(.05, cap(HIP, KNEE, .092, .054), ell((.190, .050, .130), (.070, .118, .078), (0, 0, -24)))
shin = path([KNEE, (.254, .025, .080), ANKLE], [.046, .038, .029], .03)
TOES = [(.222, -.168), (.282, -.200), (.345, -.165)]
foot = melt(.03, path([ANKLE, (.256, .055, .022), (.274, -.050, .016)], [.030, .028, .024], .03), *[cap((x * .35 + .274 * .65, -.07, .014), (x, y + .002, .012), .0160, .0135) for x, y in TOES],
            ell((.278, -.085, .006), (.068, .078, .0095)))
SHOULDER, ELBOW, WRIST = (.137, -.110, .178), (.198, -.130, .108), (.170, -.205, .030)
FINGERS = [(.128, -.246), (.168, -.268), (.210, -.246)]
arm = melt(.03, path([SHOULDER, ELBOW, WRIST], [.052, .041, .030], .05), *[cap((.169, -.208, .020), (x, y + .004, .013), .018, .011) for x, y in FINGERS])

# ---- markings -------------------------------------------------------------------------------------------------------
SPOTS = [((.066, .215, .270), .047), ((-.072, .185, .305), .036), ((-.040, .270, .190), .043), ((.140, .235, .170), .030), ((-.145, .225, .200), .029), ((.030, .120, .365), .031), ((-.045, .075, .395), .019),
         ((.062, .050, .405), .021), ((.145, .150, .270), .021), ((-.155, .140, .280), .022), ((.045, .290, .110), .026), ((-.110, .265, .095), .022)]
THIGH_SPOTS = [((.225, .085, .200), .027), ((.262, .010, .170), .018), ((.225, .145, .150), .016)]
GOLD, WHITE = hexc("F2B233"), hexc("FFFBEF")


def order(P): return P[np.argsort(np.arctan2(P[:, 0], -(P[:, 1] - HINGE[1])))]


def inner(edge, up, colors, depth):
    """From a lip edge round the rim and into the mouth: up = +1 roof, -1 floor."""
    c = np.array(HINGE); d = edge - c; flat = d * (1, 1, 0); n = flat / np.linalg.norm(flat, axis=1)[:, None]; e = np.array([0, 0, 1.])
    R = [edge, edge - n * .010 - e * up * .0036, c + d * (.72, .72, .9) + e * up * depth * .8, c + d * (.30, .30, .5) + e * up * depth]
    return rows(R, colors, flip=up > 0)


def gullet():
    """The dark inside of her head, seen past the jaw when the mouth is wide open (faces look inwards), and a curtain at the corners that closes the crack beside the jaw."""
    c = np.array((0, -.050, .272)); R, PINK = [], hexc("6E2A46")

    def skin_at(o, d): return np.linalg.norm(hit(face, o + d * .6, -d) - o)
    for el in (-60, -20, 20, 50):
        dirs = [np.array((math.sin(a) * math.cos(el), math.cos(a) * math.cos(el), math.sin(el))) for el in [math.radians(el)] for a in (math.radians(k * 21) for k in range(-4, 5))]; R.append(np.array([c + d * min(skin_at(c, d) - .007, 1 / np.linalg.norm(d / (.3, .20, .15))) for d in dirs]))
    out, o = [lit(rows(R, [hexc("54203A"), hexc("5C243E"), PINK]), .8)], np.array((0, CORNER_Y + .006, .272))
    for s in (1, -1):
        D = [np.array((s * math.cos(t), 0, math.sin(t))) for t in map(math.radians, (25, 8, -8, -20, -32, -44))]; out.append(face_to(rows([np.array([o + d * (skin_at(o, d) - k) for d in D]) for k in (.0030, .060)], [PLUM]), (0, -1, 0)))
    return out


def cheek_tuck(s):
    """The little curl at the corner of the smile."""
    q = onto(face, np.array([(s * .22, y, lip(np.array([[s * .21, 0, 0]]))[0]) for y in (-.060, CORNER_Y, CORNER_Y + .016, CORNER_Y + .022)])); q[:, 2] = lip(q) + (.001, .001, .007, .022)
    return q


def frog():
    start("frog"); parts, origins, parents = {}, {"jaw": HINGE}, {"jaw": "body"}
    V, T, C = mold(face, (-.26, -.31, -.01), (.26, .31, .53), .0075, 500, KEY_A, [(bib, KEY_B, .045), (hole, None, .034)])
    b = [skin(V, T, C, normals(face, V))]; edge = order(rim(V, T, lambda P: np.abs(P[:, 2] - lip(P)) < .002)); low = order(rim(V, T, lambda P: np.abs(P[:, 2] - gill(P)) < .002))
    b += [inner(edge, 1, [PLUM, hexc("A8455C"), hexc("A8455C")], .012), rows([low, low * (.55, .45, 1) + (0, 0, -.020)], [KEY_A]), *gullet()]
    b += [settle(patch(face, at, r, KEY_C, n=9 + 2 * (r > .025), aspect=1.12, wobble=.07, seed=i, turn=i * 40 + 20, rings=1 + (r > .028)), b[0], .0020) for i, (at, r) in enumerate(SPOTS)]
    b += [settle(patch(face, (s * .024, -.25, .362), .0062, PLUM, n=7, aspect=1.4, turn=s * 25), b[0]) for s in (1, -1)]
    b += [patch(face, (s * .160, -.21, .352), .024, ROSE, n=12, aspect=1.25, turn=s * 10) for s in (1, -1)]
    b += [ribbon(face, cheek_tuck(s), .008, PLUM, widths=[.004, .009, .007, .002], steps=3) for s in (1, -1)]
    top = lambda p: lip(p) - .003 - p[:, 2]
    V, T, C = mold(jaw, (-.24, -.28, .16), (.24, .12, .37), .007, 180, KEY_B, [(top, None, .034), (lambda p: .020 - p[:, 1], None)])
    edge = order(rim(V, T, lambda P: P[:, 1] < HINGE[1] + .0)); j = [lit(skin(V, T, C, normals(jaw, V)), .66), lit(inner(edge, -1, [PLUM, hexc("C9505F"), hexc("C9505F")], .016), .75), lit(bead((0, -.128, .266), (.104, .084, .022), color=hexc("F58C90"), seg=10, rings=4), .9)]
    parts.update(body=b, jaw=j)
    for n, s in (("L", 1), ("R", -1)):
        e = np.array((s * EYE[0], EYE[1], EYE[2])); look = np.array([s * .10, -1, .16]); look /= np.linalg.norm(look); orb = ell(e, EYE_R); at = e + look * EYE_R; S = side(s)
        parts["eye" + n] = [globe(e, EYE_R, WHITE, 6, 7, (-100, 130)), patch(orb, at, .0425, GOLD, n=14, aspect=1.08, up=.0010), patch(orb, at, .0355, NAVY_INK, n=14, aspect=1.12, up=.0020),
                            patch(orb, at + (.014, 0, .014), .0100, (1, 1, 1), n=8, up=.0026), patch(orb, at + (-.014, 0, -.012), .0048, (1, 1, 1), n=6, up=.0026)]
        parts["lid" + n] = [globe(e, LID_R, KEY_A, 7, 8, (33, 250), tilt=s * 7, rim=.0035)]
        parts["thigh" + n] = [sculpt(S(thigh), (s * .19 - .14, -.16, -.02), (s * .19 + .14, .26, .26), .008, 118, KEY_A)] + [patch(S(thigh), (s * x, y, z), r, KEY_C, n=9, aspect=1.15, wobble=.06, seed=i, up=.0028) for i, ((x, y, z), r) in enumerate(THIGH_SPOTS)]
        parts["shin" + n] = [sculpt(S(shin), (s * .25 - .08, -.13, -.02), (s * .25 + .08, .17, .22), .006, 64, KEY_A)]
        parts["foot" + n] = [sculpt(S(foot), (s * .27 - .12, -.24, -.02), (s * .27 + .12, .16, .09), .0045, 116, KEY_A)] + [bead((s * (x + (.178 - .65 * x) * .16), y + (-.07 - y) * .16, .0150), (.021, .028, .0150), color=KEY_B, seg=6, rings=3) for x, y in TOES]
        parts["arm" + n] = [sculpt(S(arm), (s * .17 - .11, -.29, -.02), (s * .17 + .11, -.03, .27), .005, 112, KEY_A)] + [bead((s * x, y + .006, .0150), (.0185, .022, .0150), color=KEY_B, seg=6, rings=3) for x, y in FINGERS]
        origins.update({"eye" + n: e, "lid" + n: e, "thigh" + n: (s * HIP[0], *HIP[1:]), "shin" + n: (s * KNEE[0], *KNEE[1:]), "foot" + n: (s * ANKLE[0], *ANKLE[1:]), "arm" + n: (s * SHOULDER[0], *SHOULDER[1:])})
        parents.update({"eye" + n: "body", "lid" + n: "body", "thigh" + n: "body", "shin" + n: "thigh" + n, "foot" + n: "shin" + n, "arm" + n: "body"})
    top, back = hit(face, (0, -.045, 1), (0, 0, -1)), hit(face, (0, .6, .8), (0, -.45, -.52))
    print("   ", {n: sum(tris(o) for o in p) for n, p in parts.items()})
    shed(parts, limbs={n + k: (parents[n + k], origins[n + k]) for n in ("thigh", "shin", "foot", "arm") for k in "LR"}, balls={"body": [((s * EYE[0], EYE[1], EYE[2]), EYE_R - .004) for s in (1, -1)]}); print("   ", {n: sum(tris(o) for o in p) for n, p in parts.items()})
    finish("frog", parts, origins, parents, {"head": (tuple(top), "body"), "back": (tuple(back), "body")}, budget=3500)
    print("   head", top, "back", back)
    shots("frog_views", [(0, 8, 1.2), (-90, 8, 1.2), (180, 25, 1.2), (-22, 42, 1.2), (-38, 4, 1.5), (150, 35, 1.2)])
    LEAP = {"body": (-22, 0, 0), "thighL": (160, 0, 14), "thighR": (160, 0, -14), "shinL": (-148, 0, 0), "shinR": (-148, 0, 0), "footL": (128, 0, 0), "footR": (128, 0, 0), "armL": (-80, 0, 0), "armR": (-80, 0, 0), "jaw": (22, 0, 0), "lidL": (0, 0, 0), "lidR": (88, 0, 0)}
    shots("frog_leap", [(-35, 10, 1.2), (-90, 5, 1.2), (150, 30, 1.2)], pose=LEAP); shots("frog_wink", [{"eye": (.5, -1.7, 1.6), "at": (0, 0, .28), "fov": 18}, (-20, 12, 1.8), (-70, 10, 1.6)], pose={"lidL": (62, 0, 0), "jaw": (10, 0, 0)})


def frog_far():
    """One mesh, mid-leap, for the far side of the flood."""
    start("frog_far"); tilt = (16, 0, 0); O = (0, .05, .18); bits = [face]

    def leg(s):
        S = side(s); hip, knee, ank = [np.array((s * q[0], *q[1:])) for q in (HIP, KNEE, ANKLE)]
        turned_ = lambda f: turnf(f, (112, 0, 12 * s), hip); kneed = lambda f: turned_(turnf(f, (-140, 0, 0), knee)); footed = lambda f: kneed(turnf(f, (95, 0, 0), ank))
        return [turned_(S(thigh)), kneed(grow(S(shin), .006)), footed(grow(S(foot), .006))]
    for s in (1, -1): bits += leg(s) + [turnf(grow(side(s)(arm), .004), (-55, 0, 0), (s * SHOULDER[0], *SHOULDER[1:]))]
    f = turnf(melt(.02, *bits), tilt, O, (0, 0, -.05)); back = lambda p: (p - np.array(O) - (0, 0, -.05)) @ _m(tilt) + np.array(O)
    pale = lambda p: np.minimum(bib(back(p)), hole(back(p)))
    V, T, C = mold(f, (-.42, -.45, -.45), (.42, .62, .6), .012, 175, KEY_A, [(pale, KEY_B)]); parts = [skin(V, T, C, normals(f, V))]
    put = lambda at: tuple(np.array(_m(tilt)) @ (np.array(at) - O) + O + (0, 0, -.05))
    for at, r in SPOTS[:5]: parts.append(patch(f, put(at), r * 1.15, KEY_C, n=5, up=.004))
    for s in (1, -1):
        e = np.array((s * EYE[0], EYE[1], EYE[2])); parts += [bead(put(e), EYE_R * 1.02, tilt, WHITE, 6, 3), worn(globe((0, 0, 0), EYE_R * 1.22, KEY_A, 4, 3, (36, 190)), Matrix.Translation(put(e)) @ Matrix.Rotation(math.radians(tilt[0]), 4, 'X')), patch(ell(put(e), EYE_R), put(e + (s * .01, -.08, .010)), .043, NAVY_INK, n=6, up=.006)]
    finish("frog_far", {"frog_far": parts}, budget=350)


# ---- hats: origin on the crown of her head, most of them pushed to the back behind the eyes ---------------------------
CROWN = np.array((0, -.045, .4229))
BACK = Matrix.Translation((0, .088, -.018)) @ Matrix.Rotation(math.radians(-20), 4, 'X')
on_head = lambda p: face(p + CROWN)                                                       # her head, seen from the hat


def worn(o, m=BACK): o.data.transform(m); o.data.update(); return o


def ringf(r, z, n=18, sx=1, sy=1, wob=0, k=3, ph=0): return np.array([((r + wob * math.cos(k * a + ph)) * sx * math.sin(a), -(r + wob * math.cos(k * a + ph)) * sy * math.cos(a), z) for a in (2 * math.pi * i / n for i in range(n))])


def hat(i, parts, dist=.12, big=1.30):
    """Hats are drawn at true scale, then made a third too large, because that is funnier."""
    for o in parts: move(o, (0, -.026, -.014), (0, 0, 0), big)
    finish(f"hat_{i}", {f"hat_{i}": parts}, budget=600, dist=dist)


def hat_0():
    """No hat, but a seedling has moved in."""
    start("hat_0"); L = [tube([(0, .010, -.020), (.004, .012, .022), (-.004, .008, .062), (.002, .004, .086)], .0052, hexc("7FA83C"), 5, radii=[.008, .0055, .0048, .006], steps=2)]
    for a, s, t in ((96, 1.0, 34), (-84, .82, 20)):                                        # two leaves, each with a lit and a shady side
        n = 7; mid = [Vector((0, -.004 - .0155 * i, .014 * math.sin(i / n * 3.6))) for i in range(n)]; w = [.002, .020, .030, .031, .025, .014, .001]; edge = lambda k: np.array([(m + Vector((k * q, 0, .35 * q)))[:] for m, q in zip(mid, w)])
        for under in (False, True): o = rows([edge(-1), np.array([m[:] for m in mid]), edge(1)], [hexc("4F8F3F")] if under else [hexc("A9DC58"), hexc("7CC045")], flip=under); move(o, (0, 0, -.0008 if under else 0), (-t, 0, 0), s); move(o, (.002, .004, .084), (0, 0, a)); L.append(o)
    L.append(bead((.046, .002, .121), .0085, color=hexc("E9FBFF"), seg=6)); hat(0, L, big=1.2)


def hat_1():
    """Sou'wester."""
    start("hat_1"); Y, YD = hexc("FFC93A"), hexc("DE8E1C"); n = 20; c = lathe([(.110, .0), (.110, .040), (.096, .078), (.060, .104), (.016, .112), (0, .112)], seg=n, caps=False, color=Y)
    e = lambda r, z, dz: np.array([(r * math.sin(a) * 1.02, -r * (1 + 8 * (r - .105) * max(0, -math.cos(a))) * math.cos(a), z - dz * max(0, -math.cos(a)) + .030 * max(0, math.cos(a)) ** 2 * (r > .12)) for a in (2 * math.pi * i / n for i in range(n))]); band = lathe([(.111, .002), (.115, .004), (.115, .020), (.111, .022)], seg=n, caps=False, color=hexc("E2493F"))
    hat(1, [worn(o, Matrix.Translation((0, .050, .082)) @ Matrix.Rotation(math.radians(-13), 4, 'X')) for o in (c, band, rows([e(.168, -.006, .040), e(.140, .004, .016), e(.105, .010, 0)], [YD, Y], closed=True), rows([e(.105, .000, 0), e(.168, -.012, .040), e(.172, -.008, .040), e(.168, -.005, .040)], [YD], closed=True), dome((0, 0, .110), (0, 0, 1), .014, YD, 7))], big=1.06)


def hat_2():
    """A borrowed snail shell, worn as a beret."""
    start("hat_2"); n = 37; P, R = [], []
    for i in range(n): t = i / (n - 1); a = t * 2 * math.pi * 2.6; k = math.exp(-1.75 * t); P.append((.088 * k * math.cos(a), .088 * k * math.sin(a), .030 + .062 * (1 - k))); R.append(max(.006, .062 * k))
    o = tube(P, .05, hexc("E98A4E"), 8, radii=R); at = o.data.color_attributes["Col"]; tones = (hexc("F6C58A"), hexc("E8834A"), hexc("F6C58A"), hexc("C9573F"))
    for p in o.data.polygons:
        c = tones[(p.index // 8 // 2) % 4]
        for li in p.loop_indices: at.data[li].color_srgb = (*c, 1)
    hat(2, [worn(move(q, rot=(0, 14, 20)), Matrix.Translation((.012, .072, -.004)) @ Matrix.Rotation(math.radians(-16), 4, 'X')) for q in [o]])


def hat_3():
    """Bobble hat, knitted by somebody's aunt."""
    start("hat_3"); n = 18; R = lambda r, z, k: np.array([((r + (k if i % 2 else -k)) * math.sin(2 * math.pi * i / n), -(r + (k if i % 2 else -k)) * math.cos(2 * math.pi * i / n), z) for i in range(n)]); C, W, T = hexc("EE5D4C"), hexc("FFF3DC"), hexc("2B7C8A")
    parts = [rows([R(.108, -.006, .003), R(.122, -.004, .004), R(.126, .014, .004), R(.118, .032, .004), R(.106, .034, .003)], [W], closed=True), rows([R(.112, .030, .002), R(.112, .050, .002), R(.107, .066, .002), R(.098, .084, .002), R(.084, .100, .002), R(.056, .117, .001), R(.0, .124, 0)], [C, W, T, W, C, C], closed=True)]
    rnd = random.Random(4); c = Vector((.004, 0, .146)); parts.append(bead(c, .032, color=W, seg=6, rings=4))
    for i in range(11): z = 1 - (i + .5) / 6; a = i * 2.4; q = math.sqrt(max(0, 1 - z * z)); d = Vector((q * math.cos(a), q * math.sin(a), z)); parts.append(bead(c + d * .026, .015 + .003 * rnd.random(), color=(W, hexc("FFDCC8"))[i % 2], seg=5, rings=3))
    hat(3, [worn(o) for o in parts])


def hat_4():
    """Teacup and saucer, not a drop spilled."""
    start("hat_4"); W, B = hexc("FFF9F0"), hexc("4A78C8"); n = 15; cup = [lathe([(0, .0), (.050, .0), (.092, .010), (.096, .016), (.088, .016), (.050, .008), (0, .008)], seg=n, caps=False, color=W, colors=[W, W, hexc("F2B233"), W, W, W]), lathe([(.030, .008), (.034, .014), (.054, .036), (.066, .066), (.070, .090), (.073, .092), (.070, .094), (.066, .090)], seg=n, caps=False, color=W, colors=[W, W, B, W, hexc("F2B233"), hexc("F2B233"), W]), lathe([(.067, .090), (.065, .082), (0, .082)], seg=n, caps=False, color=hexc("B8642E"), colors=[W, hexc("C9763A")]),
              tube([(.062, 0, .076), (.086, 0, .080), (.094, 0, .060), (.078, 0, .042), (.056, 0, .040)], .0055, W, 6, steps=2)]
    for i in range(6): a = 2 * math.pi * i / 6 + .3; cup.append(dome((.0600 * math.sin(a), -.0600 * math.cos(a), .052), (math.sin(a), -math.cos(a), -.4), .008, hexc("F26B5B") if i % 2 else hexc("F2B233"), 5, .3))
    hat(4, [worn(o, Matrix.Translation((0, .068, .004)) @ Matrix.Rotation(math.radians(-9), 4, 'X') @ Matrix.Rotation(math.radians(-5), 4, 'Y')) for o in cup])


def hat_5():
    """A very small top hat with a very large opinion of itself."""
    start("hat_5"); H, HL = hexc("2D3158"), hexc("575E96"); n = 18; parts = [lathe([(.050, -.002), (.092, .004), (.096, .010), (.090, .013), (.052, .008)], seg=n, caps=False, color=H, colors=[hexc("1E2140"), HL, HL, H]), lathe([(.054, .004), (.051, .045), (.056, .085), (.064, .112), (.061, .118), (.03, .123), (0, .121)], seg=n, caps=False, color=H, colors=[H, H, HL, HL, H, H]), lathe([(.056, .007), (.058, .010), (.056, .030), (.053, .032)], seg=n, caps=False, color=hexc("EE5D4C"))]
    f = [Vector((.056, -.010, .020)), Vector((.074, -.004, .060)), Vector((.082, .004, .100)), Vector((.074, .012, .134))]
    for flip in (False, True): parts.append(rows([np.array([(v + Vector((w * .0, -w, 0)))[:] for v, w in zip(f, (.002, .013, .015, .002))]), np.array([v[:] for v in f]), np.array([(v + Vector((0, w, 0)))[:] for v, w in zip(f, (.002, .013, .015, .002))])], [hexc("2E9C94"), hexc("7FD0B8")], flip=flip))
    hat(5, [worn(o, Matrix.Translation((.006, .052, .022)) @ Matrix.Rotation(math.radians(-10), 4, 'X') @ Matrix.Rotation(math.radians(10), 4, 'Y')) for o in parts])


def hat_6():
    """Daisy crown."""
    start("hat_6"); parts = []; n = 8; R = .108
    for k in range(2): parts.append(tube([(R * math.sin(a) * (1 + .03 * math.sin(4 * a + k * 3.1)), -R * math.cos(a) * (1 + .03 * math.sin(4 * a + k * 3.1)), .012 + .006 * math.sin(6 * a + k * 3.1)) for a in (2 * math.pi * i / 18 for i in range(18))], .0060, (hexc("5F9A46"), hexc("86B84C"))[k], 3, closed=True))
    for i in range(n):
        a = 2 * math.pi * i / n; d = Vector((math.sin(a), -math.cos(a), .75)).normalized(); c = Vector((R * math.sin(a), -R * math.cos(a), .016)) + d * .006; u = Vector((math.cos(a), math.sin(a), 0)); v = d.cross(u); big = (.031, .026, .029)[i % 3]; ring = []
        for j in range(16): t = 2 * math.pi * j / 16; r = big if j % 2 == 0 else big * .52; ring.append(c + (u * math.cos(t) + v * math.sin(t)) * r - d * (.004 if j % 2 == 0 else -.001))
        for flip in (1, -1): parts.append(mesh([c + d * (.002 * flip)] + [q - d * (.0016 if flip < 0 else 0) for q in ring], [(0, 1 + j, 1 + (j + 1) % 16)[::flip] for j in range(16)], WHITE if i % 3 else hexc("FFD9E4")))
        parts.append(dome(c + d * .001, d, big * .38, hexc("F7B02C"), 5, .6))
    hat(6, [worn(o, Matrix.Translation((0, .030, .088)) @ Matrix.Rotation(math.radians(-10), 4, 'X')) for o in parts], big=1.18)


def hat_7():
    """Aviator goggles, pushed up."""
    start("hat_7"); L, G = hexc("8A4B2E"), hexc("5FC4C4"); parts = []; g = grow(on_head, .002)
    S = [Vector((.010, .050, .06)), Vector((.100, .056, .06)), Vector((.170, .040, -.020)), Vector((.19, .085, -.13)), Vector((.15, .17, -.14)), Vector((.0, .22, -.135))]; parts.append(ribbon(g, [s[:] for s in S] + [(-s.x, s.y, s.z) for s in S[-2::-1]], .030, L, steps=2, thick=.005))
    for s in (1, -1):
        m = Matrix.Translation((s * .060, .030, .096)) @ Euler((math.radians(30), 0, math.radians(s * 14))).to_matrix().to_4x4(); q = lambda o: worn(o, m)
        parts += [q(lathe([(.050, -.014), (.050, .004), (.044, .012)], seg=14, caps=False, color=L)), q(metal(lathe([(.044, .008), (.048, .012), (.047, .022), (.041, .026), (.036, .022)], seg=14, caps=False))), q(lit(lathe([(.037, .022), (.022, .0265), (0, .028)], seg=14, caps=False, color=G, colors=[hexc("2E8FA0"), G]), .85)), q(lit(mesh([(-.020, .004, .0290), (-.010, -.004, .0300), (.012, .018, .0295), (.004, .022, .0285)], [(0, 1, 2, 3)], WHITE, False), .9))]
    parts.append(metal(tube([(-.012, .012, .114), (0, .008, .120), (.012, .012, .114)], .006, seg=6))); hat(7, parts, big=1.06)


def hat_8():
    """Somebody's left wellington."""
    import cast_gear
    start("hat_8"); m = Matrix.Translation((0, .074, .108)) @ Euler((math.radians(180 - 12), math.radians(6), math.radians(14))).to_matrix().to_4x4() @ Matrix.Scale(.66, 4); hat(8, [worn(o, m) for o in cast_gear.boot_parts(260, 16, hexc("EE5D4C"), hexc("FFF0D0"))], .2, 1.12)


def hat_9():
    """Paper boat, yesterday's news."""
    start("hat_9"); P, PD = hexc("FBF3DF"), hexc("DCD2BC"); parts = []; W, H = .150, .112
    def sheet_(y0, y1, z0, z1, s, tint):                                                  # one slanted side of the fold with lines of print
        a = lambda u, z: Vector((u, s * (y0 + (y1 - y0) * (z - z0) / (z1 - z0)), z)); return a, tint
    for s in (1, -1):
        low = lambda u, z: Vector((u, s * (-.060 * (1 - abs(u) / (W * 1.05)) * (1 - .55 * z / H) - .002), z)); hull = [low(-W, .034), low(-W * .55, -.012), low(0, -.022), low(W * .55, -.012), low(W, .034), low(W * .5, .050), low(0, .050), low(-W * .5, .050)]
        c = [(0, 1, 7), (1, 2, 6), (1, 6, 7), (2, 3, 6), (3, 5, 6), (3, 4, 5)]; parts.append(face_to(mesh(hull, c, P, False), (0, -s, .2))); parts.append(face_to(mesh([v * 1 + Vector((0, s * .004, .002)) for v in hull], c, PD, False), (0, s, -.2)))
        pk = [Vector((-W * .56, s * -.040, .046)), Vector((W * .56, s * -.040, .046)), Vector((0, s * -.004, H * 1.28))]; parts += [face_to(mesh([v + Vector((0, d, 0)) for v in pk], [(0, 1, 2)], mix(P, PD, t), False), (0, f, f * s * -.2)) for d, f, t in ((0, -s, .25), (s * .0015, s, .9))]
        for k, (z, w) in enumerate(((.036, .10), (.026, .09), (.016, .085), (.006, .07))): parts.append(face_to(mesh([low(-w, z) + Vector((0, -s * .0012, 0)), low(w * (.9 if k % 2 else .55), z) + Vector((0, -s * .0012, 0)), low(w * (.9 if k % 2 else .55), z + .0038) + Vector((0, -s * .0012, 0)), low(-w, z + .0038) + Vector((0, -s * .0012, 0))], [(0, 1, 2, 3)], hexc("8A879A"), False), (0, -s, .2)))
        y = lambda z: s * (-.040 + .036 * (z - .046) / (H * 1.28 - .046)) - s * .0012
        parts.append(face_to(mesh([(-.050, y(.062), .062), (.050, y(.062), .062), (.042, y(.074), .074), (-.042, y(.074), .074)], [(0, 1, 2, 3)], NAVY_INK, False), (0, -s, .2))); parts.append(face_to(mesh([(-.022, y(.082), .082), (.018, y(.082), .082), (.014, y(.100), .100), (-.018, y(.100), .100)], [(0, 1, 2, 3)], hexc("EE5D4C"), False), (0, -s, .2)))
    hat(9, [worn(o, Matrix.Translation((0, .070, .010)) @ Matrix.Rotation(math.radians(-12), 4, 'X') @ Matrix.Rotation(math.radians(-6), 4, 'Y')) for o in parts])


def hat_10():
    """Crumpet, hot buttered."""
    start("hat_10"); n = 20; top = ringf(.086, .046, n, wob=.003); parts = [rows([ringf(.070, -.004, n), ringf(.092, .004, n, wob=.003), ringf(.096, .022, n, wob=.003), ringf(.092, .040, n, wob=.003), top, ringf(.045, .049, n), ringf(.0, .050, n)], [hexc("B8692F"), hexc("C9803C"), hexc("E8B36A"), hexc("F2CB8A"), hexc("F0C27A"), hexc("EDBB70")], closed=True)]; rnd = random.Random(3)
    for i in range(17): r = .078 * math.sqrt((i + .6) / 17); a = i * 2.4; q = .0062 + .003 * rnd.random(); parts.append(mesh([(r * math.cos(a) + q * math.cos(t), r * math.sin(a) + q * math.sin(t), .0505 - .004 * (r / .08) ** 3) for t in (2 * math.pi * k / 6 for k in range(6))], [tuple(range(6))], hexc("C07A38"), False))
    melt_ = [(.052 + .012 * math.cos(3 * a + 1) + .006 * math.cos(5 * a)) for a in (2 * math.pi * i / 18 for i in range(18))]; parts.append(lit(rows([np.array([(r * math.cos(a), r * math.sin(a), .0500) for r, a in zip(melt_, (2 * math.pi * i / 18 for i in range(18)))]), np.array([(r * .9 * math.cos(a), r * .9 * math.sin(a), .0545) for r, a in zip(melt_, (2 * math.pi * i / 18 for i in range(18)))]), ringf(.0, .0555, 18)[::-1]], [hexc("FFD84F"), hexc("FFE372")], closed=True), .8))
    for a, l in ((250, .030), (290, .022), (40, .026)): a = math.radians(a); d = Vector((math.cos(a), math.sin(a), 0)); parts.append(tube([d * .060 + Vector((0, 0, .0505)), d * .088 + Vector((0, 0, .047)), d * .097 + Vector((0, 0, .036)), d * .0985 + Vector((0, 0, .040 - l))], .007, hexc("FFDB55"), 6, radii=[.006, .0075, .007, .0085]))
    parts.append(box((.004, -.004, .064), (.040, .036, .020), (0, 0, 24), hexc("FFF0A0"), .005, 2)); hat(10, [worn(o, Matrix.Translation((0, .032, .076)) @ Matrix.Rotation(math.radians(-6), 4, 'X') @ Matrix.Rotation(math.radians(5), 4, 'Y')) for o in parts], big=1.2)


def hat_11():
    """Little brass crown."""
    start("hat_11"); n = 20; r = .078; up = lambda q, f: np.array([(q * math.sin(2 * math.pi * i / n), -q * math.cos(2 * math.pi * i / n), f(i)) for i in range(n)]); spike = lambda i: .098 if i % 4 == 0 else (.048 if i % 4 == 2 else .070); parts = [metal(rows([ringf(r, .0, n), ringf(r + .006, .004, n), ringf(r + .006, .020, n), ringf(r, .024, n), up(r + .010, spike)], [BRIGHT], closed=True)), metal(rows([ringf(r - .006, .0, n), ringf(r - .003, .024, n), up(r + .007, spike)], [BRIGHT], closed=True, flip=True), hexc("C98432")), lathe([(.070, .020), (.060, .056), (.03, .074), (0, .078)], seg=14, caps=False, color=hexc("C23B52"))]
    for k in range(5): a = 2 * math.pi * k / 5; d = Vector((math.sin(a), -math.cos(a), 0)); parts.append(metal(bead(d * (r + .011) + Vector((0, 0, .104)), .0115, seg=6))); parts.append(lit(dome(d * (r + .005) + Vector((0, 0, .012)), d, .0085, (hexc("EE5D4C"), hexc("3FB6B0"))[k % 2], 6, .6), .8))
    hat(11, [worn(o, Matrix.Translation((.0, .064, .0)) @ Matrix.Rotation(math.radians(-15), 4, 'X') @ Matrix.Rotation(math.radians(8), 4, 'Y')) for o in parts])


def hats():
    """All twelve on parade (picture only)."""
    stage("hats_a", [("frog", (i * .62, 0, 0), (0, 0, 0), 1) for i in range(6)] + [(f"hat_{i}", tuple(CROWN + (i * .62, 0, 0)), (0, 0, 0), 1) for i in range(6)], [{"eye": (1.2, -5.2, 1.0), "at": (1.55, 0, .33), "fov": 11.5}], cols=1, size=620, wide=3.4)
    stage("hats_b", [("frog", (i * .62, 0, 0), (0, 0, 0), 1) for i in range(6)] + [(f"hat_{i + 6}", tuple(CROWN + (i * .62, 0, 0)), (0, 0, 0), 1) for i in range(6)], [{"eye": (1.2, -5.2, 1.0), "at": (1.55, 0, .33), "fov": 11.5}], cols=1, size=620, wide=3.4, tints=((.95, .62, .25), (1, .95, .85), (.75, .3, .2)))


if __name__ == "__main__":
    for name in wanted("frog", "frog_far", *[f"hat_{i}" for i in range(12)], "hats"): globals()[name]()
