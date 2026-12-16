"""Soggy Bottom, everything that grows: reeds, rushes, cattails, lilies, willows, alders, the drowned oak."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from place_kit import *

DEEP, SAGE, GOLD, STRAW, BUTTER = hexc("2F6A68"), hexc("6F9A58"), hexc("D9A63E"), hexc("F0C862"), hexc("FFE9A6")
ROSE, RUST, VELVET = hexc("D98B6A"), hexc("A8573A"), hexc("6B3A2A")


# ---- waterside blades: one mesh each, one-sided (the foliage shader culls nothing), at most 120 triangles ---------------
def stalk(root, lean, length, stops, seed, a1, fat=.1):
    """A thin stem that swells into a feathery seed head and nods downwind: one strip of 9 triangles."""
    dark, light = seed; T = (0, .3, .55, .74, .86, 1)
    P = arc(root, lean, length, 2, a1, 20, 1.6); P = [P[round(t * 20)] for t in T]; wide = (.036, .03, .025, .03, fat, 0); cols = [stops[0], ramp(stops, .4), ramp(stops, .72), mix(stops[-1], dark, .6), mix(dark, light, .5), light]
    f = Vector((math.cos(lean + .9), math.sin(lean + .9), .2)); s = UP * .8 + Vector((math.cos(lean), math.sin(lean), 0)) * .45
    return ribbon(P, lambda t: wide[round(t * 5)], lambda t, u: cols[round(t * 5)], f, soft=lambda p, n, t: s + n * .25, both=False)


def reeds(name, stalks, leaves, height, stops, seed, spread=.17, nod=48, leaf=(40, 75)):
    start(name); out = []
    for i in range(stalks):
        a = i * 2.4 + uni(-.3, .3); r = spread * math.sqrt((i + .5) / stalks); out.append(stalk((r * math.cos(a), r * math.sin(a), -.45), uni(-.9, .9) if i % 3 else a, height * uni(.78, 1.04) + .45, stops, seed, nod * uni(.7, 1.3), uni(.085, .12)))
    for i in range(leaves): a = i * 2.2 + .6; out.append(blade((spread * .5 * math.cos(a), spread * .5 * math.sin(a), -.4), a, height * uni(.62, .9) + .4, uni(.055, .075), lambda t: ramp(stops, t), 5, 3, uni(*leaf), uni(-.6, .6)))
    done(name, {"body": out}, budget=120, strength=.05, blotch=.03, dist=.35)


def reeds_0(n): reeds(n, 6, 6, 1.95, [DEEP, SAGE, GOLD, STRAW], (hexc("D9A066"), hexc("FFE8C0")))
def reeds_1(n): reeds(n, 7, 4, 2.2, [hexc("3A6E5E"), hexc("A8923E"), GOLD, BUTTER], (hexc("D98F78"), hexc("FFD9C0")), .2, 62)
def reeds_2(n): reeds(n, 4, 8, 1.5, [DEEP, hexc("8BA552"), GOLD, BUTTER], (hexc("E0AE60"), hexc("FFF0C4")), .13, 40, (50, 95))


def rushes(name, count, height, width, bends, stops, tufts=0, spread=.15):
    start(name); out, seeds = [], []
    for i in range(count):
        a = i * 2.39996; k = math.sqrt((i + .5) / count); L = height * uni(.72, 1.05) + .4; root = Vector((spread * k * math.cos(a), spread * k * math.sin(a), -.4)); a1 = bends[0] + (bends[1] - bends[0]) * k * uni(.7, 1.2)
        out.append(blade(root, a + uni(-.3, .3), L, width * uni(.8, 1.2), lambda t: ramp(stops, t), 5, 2 + 10 * k, a1, uni(-.6, .6)))
    for i in range(tufts):
        a = i * 2.2 + 1; root = Vector((spread * .5 * math.cos(a), spread * .5 * math.sin(a), -.4)); L = height * uni(.95, 1.15) + .4; P = arc(root, a, L, 3, 18, 4); out.append(ribbon([P[0], P[2], P[4]], lambda t: .022, lambda t, u: ramp(stops, t * .7), (0, -1, 0), soft=lambda p, n, t: UP + n * .2, both=False))
        for s in (-1, 1): q = Vector((math.cos(a + s * .9), math.sin(a + s * .9), .55)); seeds.append(dab(P[4] - UP * .05, q, UP - q * .5, uni(.11, .15), RUST, hexc("E3A266"), UP, width=.5, both=False))
    done(name, {"body": out + ([dabs(seeds)] if seeds else [])}, budget=120, strength=.05, blotch=.03, dist=.35)


def rushes_0(n): rushes(n, 11, 1.3, .045, (8, 42), [hexc("27595C"), hexc("3F7F5C"), hexc("8DB254"), hexc("DDE08A")])
def rushes_1(n): rushes(n, 8, 1.15, .04, (6, 38), [hexc("2B5560"), hexc("47795A"), hexc("9DA94C"), hexc("E8CF74")], 3)
def rushes_2(n): rushes(n, 11, 1.1, .07, (30, 105), [hexc("2C6460"), hexc("5E9A50"), hexc("B8C860"), hexc("F3EDA0")], spread=.13)


def cattail(name):
    start(name); out = []
    for i, (x, y, h, lean, a1) in enumerate(((0, 0, 1.95, .3, 12), (.1, .05, 1.5, 1.0, 24), (-.09, .05, 1.65, 3.2, 18))):
        P = arc((x, y, -.45), lean, h + .45, 2, a1, 8); out.append(ribbon([P[0], P[4], P[8]], lambda t: .03 - .012 * t, lambda t, u: ramp([DEEP, SAGE, hexc("D6B45E")], t), (0, -1, 0), soft=lambda p, n, t: UP + n * .2, both=False))
        d = Vector((math.cos(lean), math.sin(lean), 0)); q = math.radians(a1 * .85); axis = UP * math.cos(q) + d * math.sin(q); m = axis.to_track_quat('Z', 'Y').to_euler()
        out.append(xform(lathe([(0, 0), (.042, .03), (.044, .25), (0, .29)], seg=5, caps=False, colors=[mix(VELVET, COOL, .3), VELVET, hexc("A9683F")]), P[6], [math.degrees(v) for v in m]))
    for i, a in enumerate((.7, 2.0, 3.4, 4.9)): out.append(blade((.05 * math.cos(a), .05 * math.sin(a), -.4), a, uni(1.5, 1.95), .06, lambda t: ramp([DEEP, SAGE, hexc("A9BD58"), BUTTER], t), 5, 3, uni(45, 80), uni(-.4, .4)))
    done(name, {"body": out}, budget=120, strength=.05, blotch=.03, dist=.35, angle=80)


# ---- lilies ----------------------------------------------------------------------------------------------------------
def pad(at, r, turn, color, tilt=(0, 0)):
    """A floating leaf with a notch and a curled, paler rim."""
    at = Vector(at); n = 11; vs, cs = [at + UP * .02], [mix(color, hexc("E8F0A0"), .35)]
    for ring, (k, z) in enumerate(((.62, .022), (1, .05))):
        for i in range(n): a = turn + .28 + (2 * math.pi - .56) * i / (n - 1); w = 1 + .05 * math.sin(a * 3 + turn); vs.append(at + Vector((math.cos(a) * r * k * w, math.sin(a) * r * k * w, z + (.015 * math.sin(a * 2 + turn) if ring else 0)))); cs.append(color if not ring else mix(color, hexc("C9D97A"), .5))
    fs = [(0, 1 + i, 2 + i) for i in range(n - 1)] + [(1 + i, 1 + n + i, 2 + n + i, 2 + i) for i in range(n - 1)]; b = len(vs)
    for i in range(n): p = vs[1 + n + i]; vs.append(Vector((p.x * .97 + at.x * .03, p.y * .97 + at.y * .03, -.03))); cs.append(hexc("7A4A52"))
    fs += [(1 + n + i, b + i, b + i + 1, 2 + n + i) for i in range(n - 1)]; return vmesh(vs, fs, cs)


def lily(at, size, petal=hexc("FFF1E6"), blush=hexc("F28B8B")):
    items, at = [], Vector(at)
    for ring, (count, up, s) in enumerate(((7, .45, 1), (5, 1.1, .78))):
        for i in range(count): a = 2 * math.pi * (i + ring * .5) / count; d = Vector((math.cos(a), math.sin(a), up)); items.append(dab(at + UP * .03, d, UP - d * .3, size * s, blush, petal, (UP + d * .4), width=.62))
    return [dabs(items), ball(at + UP * size * .32, size * .2, color=MUSTARD, sub=1)]


def lily_patch(name):
    start(name); out = []
    for x, y, r, c in ((0, 0, .62, "5C9A5E"), (.98, .28, .46, "7BAA58"), (-.86, .42, .5, "4C8F68"), (.3, -.94, .42, "86AC52"), (-.62, -.7, .36, "5C9A5E"), (.28, .98, .4, "4C8F68"), (1.28, -.55, .32, "9AB557"), (-1.42, -.2, .28, "86AC52")): out.append(pad((x, y, 0), r, uni(0, 6), hexc(c)))
    out += lily((.18, .14, .02), .3) + lily((-.98, .5, .02), .24, hexc("FFE3EC"), hexc("E86F8E")); out.append(ball((.95, .3, .12), (.07, .07, .11), color=hexc("F28B8B"), sub=1))
    done(name, {"body": out}, budget=700, strength=.05, ao=.45)


# ---- trees -----------------------------------------------------------------------------------------------------------
def limb(points, r0, r1, color, seg=7, n=8, tip=None):
    """A tapering branch with bark that cools towards the roots."""
    P = spline(points, n); o = tube(P, 1, color, seg, radii=[r0 + (r1 - r0) * (i / n) ** .7 for i in range(n + 1)]); tip = tip or mix(color, WARM, .25); lo, hi = P[0].z, max(p.z for p in P)
    return paint_fn(o, lambda co, nn, c: mix(mix(c, COOL, .25), tip, min(1, max(0, (co.z - lo) / max(hi - lo, .01)))))


def roots(r, count, reach, color, spin=0, height=.9):
    out = []
    for i in range(count): a = spin + 2 * math.pi * i / count + uni(-.25, .25); d = Vector((math.cos(a), math.sin(a), 0)); k = uni(.8, 1.2); out.append(limb([d * r * .35 + UP * height, d * r * .95 + UP * height * .35, d * reach * k - UP * .1, d * reach * k * 1.35 - UP * .55], r * .42, r * .16, color, 5, 4))
    return out


def weeping(start_, heading, rise, reach, drop, width, stops, seed, inner_shade=hexc("2F6A6A")):
    """One curtain strand: springs up out of a branch, arches over and hangs, with leaflets along both edges."""
    d = Vector((math.cos(heading), math.sin(heading), 0)); s = Vector(start_); q = Vector((-d.y, d.x, 0)); kink = uni(-.22, .22); wind = Vector((.22, 0, 0)) * drop / 4
    P = spline([s, s + d * reach * .5 + UP * rise, s + d * reach + UP * rise * .3, s + d * reach * 1.14 - UP * drop * .36 + q * kink * .5, s + d * reach * 1.1 - UP * drop * .7 + wind * .5 + q * kink, s + d * reach * 1.04 - UP * drop + wind + q * kink * .5], 7)
    col = lambda t, u: ramp(stops, min(1, max(0, t + .09 * noise.noise(Vector((seed, t * 5, u)))))); face = lambda t: (d * max(.15, min(1, t * 2.2)) + UP * max(0, 1 - t * 2.2)).normalized(); soft = lambda p, n, t: (d * min(1, .4 + t) + UP * max(.25, .9 - t))
    w = lambda t: width * .6 * min(1, .5 + 2 * t) * (1 if t < .6 else max(0, (1 - t) / .4) ** .75); items = []; Q = spline(P, 11); T = tangents(Q)
    for i in range(3, 12):                                                                                                            # long willow leaves, left and right in turn
        side = 1 if (i + seed) % 2 else -1; t = i / 11; f = Vector(face(t)); acr = T[i].cross(f).normalized(); ax = T[i] + acr * side * uni(.22, .42) + f * uni(.02, .16); size = width * uni(1.9, 2.6) * (1 if t < .85 else .8)
        base = col(min(1, t), side); items.append(dab(Q[i] - T[i] * size * .45 - acr * side * width * .06, ax, f, size, mix(base, stops[2], .25), mix(col(min(1, t + .18), 0), BUTTER, .12 + .25 * max(0, side * .5)), soft(Q[i], None, t), width=uni(.2, .28), curl=.06))
    return [ribbon(P, w, lambda t, u: mix(col(t, u), inner_shade, .3), face, soft=soft), dabs(items)]


def willow(name, trunk, sprays, tones, inner, thick=.6):
    """sprays: [(branch end, strand count, reach, how far it hangs)], each a fountain of hanging strands."""
    start(name); bark = hexc("7F5E4C"); foot = Vector((trunk[1][0], trunk[1][1], 0)); wood = [limb(trunk, thick, thick * .5, bark, 9, 9)] + [xform(o, foot) for o in roots(thick, 6, thick * 1.5, bark, .3, .8)]; fork = Vector(trunk[-1]); caps, out = [], []
    for k, (end, count, reach, hang) in enumerate(sprays):
        end = Vector(end); wood.append(limb([fork - UP * .4, fork.lerp(end, .5) + UP * .25, end], thick * .42, .09, bark, 6, 5)); caps.append((end + UP * .12, (reach * .85, reach * .8, reach * .5)))
        for i in range(count):
            a = 2 * math.pi * i / count + k * .7 + uni(-.14, .14); deep = i % 3 == 2; d = Vector((math.cos(a), math.sin(a), 0)); away = Vector((end.x, end.y, 0)); k2 = 1 + .22 * (d.dot(away.normalized()) if away.length > .2 else 0)
            base = end + d * reach * .12 + UP * uni(.0, .25); h = min(hang * uni(.62, 1.08) * k2, base.z - uni(-.02, .5)); out += weeping(base, a, reach * uni(.42, .62), reach * k2 * uni(.8, 1.08) * (.72 if deep else 1), h, uni(.26, .36), inner if deep else tones, i + k * 17)
    mop = leaf_masses(caps, [inner[2], tones[2], tones[1], tones[0]], .6, .5, sub=1, center=fork, hang=1.3, width=(.24, .34), core=.7)
    done(name, {"body": wood + mop + out}, budget=5000, strength=.08, tide=.35)


WILLOW = [hexc("F0DA74"), hexc("B4C95A"), hexc("6FA968"), hexc("3F8A7C"), hexc("A9D283")]
WILLOW_IN = [hexc("7FA552"), hexc("458663"), hexc("2F6A6A"), hexc("3A7A70")]
def willow_0(n): willow(n, [(-1.6, .1, -.6), (-1.45, 0, .5), (-.85, 0, 2.3), (-.1, 0, 3.8), (.2, 0, 4.6)], [((.5, 0, 6.3), 12, 1.25, 4.4), ((-1.35, -.2, 5.4), 10, 1.1, 4.2), ((2.3, -.3, 5.2), 11, 1.15, 5.0), ((.5, -1.5, 5.0), 9, 1.0, 3.8), ((.8, 1.6, 5.2), 7, 1.1, 4.4)], WILLOW, WILLOW_IN)
def willow_1(n): willow(n, [(.8, 0, -.6), (.75, 0, .5), (.4, .1, 1.7), (-.05, 0, 2.8), (-.15, 0, 3.2)], [((-.2, 0, 4.5), 13, 1.1, 3.2), ((-1.5, -.2, 3.7), 11, .95, 3.4), ((1.25, .1, 3.7), 10, .95, 2.9), ((-.3, -1.2, 3.5), 8, .85, 2.6), ((-.2, 1.3, 3.6), 8, .9, 3.0)], [hexc("F7E28C"), hexc("D2CB5E"), hexc("8FB35C"), hexc("4F9474"), hexc("C9DA80")], [hexc("92A850"), hexc("559059"), hexc("346E66"), hexc("43806A")], .5)


ALDERS = {
    "alder_0": ([((0, 0, 3.25), (1.25, 1.2, 1.05)), ((-1.05, -.3, 2.5), (.95, .9, .8)), ((1.1, -.1, 2.55), (.95, .9, .8)), ((.1, -.8, 2.25), (.9, .75, .7)), ((.15, .85, 2.45), (.95, .85, .8))], [hexc("28626A"), hexc("4F9160"), hexc("A9C458"), hexc("F6E88C")]),
    "alder_1": ([((.2, 0, 4.0), (.95, .9, 1.0)), ((-.55, -.3, 2.95), (1.05, .95, .95)), ((.85, .05, 2.75), (1.05, 1.0, .9)), ((.1, -.65, 1.95), (1.05, .85, .7)), ((-.1, .75, 2.3), (1.05, .9, .9))], [hexc("6A6E62"), hexc("C99A44"), hexc("F7C04E"), hexc("FFF0B0")]),
    "alder_2": ([((-.35, 0, 2.3), (1.05, 1.0, .85)), ((.85, -.2, 1.95), (.95, .9, .75)), ((-1.3, -.15, 1.7), (.7, .7, .6)), ((.2, -.75, 1.6), (.8, .65, .55)), ((.2, .7, 1.85), (.95, .8, .7))], [hexc("27596C"), hexc("43927A"), hexc("93C878"), hexc("F0F2B0")])}


def alder(name):
    start(name); blobs, tones = ALDERS[name]; bark = hexc("86604C"); top = Vector(blobs[0][0]); wood = roots(.3, 4, .5, bark, .5, .5)
    for i, a in enumerate((.4, 2.5, 4.4)): d = Vector((math.cos(a), math.sin(a), 0)); wood.append(limb([d * .16 - UP * .55, d * .2 + UP * .5, d * .42 + UP * top.z * .5, Vector((top.x, top.y, 0)) + d * .7 + UP * top.z * .82], .21, .08, bark, 6, 5))
    done(name, {"body": wood + leaf_masses(blobs, tones, .52, 1.0, core=.84)}, budget=2600, strength=.06, tide=.25)


def alder_0(n): alder(n)
def alder_1(n): alder(n)
def alder_2(n): alder(n)


def oak_drowned(name):
    """A great bare oak that has stood in water for eleven years, with a nest, a swing and its last few leaves."""
    start(name); bark = hexc("7C6A68"); pale = hexc("C9B49E"); out = [limb([(.2, 0, -.6), (.1, 0, .9), (-.25, 0, 2.3), (.05, .1, 3.8), (.5, .1, 5.0)], 1.0, .5, bark, 10, 8, pale)] + roots(1.0, 7, 1.75, bark, .2, 1.1)
    out.append(limb([(.45, .1, 4.7), (.62, .3, 5.6), (.3, .5, 6.5), (.45, .6, 7.4)], .4, .07, bark, 7, 6, pale))
    arms = [([(-.2, 0, 2.5), (-1.5, -.2, 3.4), (-2.9, -.3, 3.6), (-4.1, -.5, 4.7)], .42, .1), ([(.1, .1, 3.6), (1.5, .2, 4.2), (2.9, 0, 4.2), (4.2, -.2, 5.3)], .4, .1), ([(.4, .1, 4.7), (-.4, .3, 6.0), (-1.5, .3, 6.9), (-2.0, .2, 8.2)], .38, .08), ([(.5, .1, 4.8), (1.4, 0, 6.1), (1.5, -.2, 7.4), (2.5, -.1, 8.6)], .36, .08), ([(.4, 0, 4.4), (.5, -1.2, 5.3), (.2, -2.3, 5.6), (.5, -3.2, 6.5)], .28, .07), ([(.4, .2, 4.3), (.2, 1.5, 5.2), (-.4, 2.6, 5.8), (-.3, 3.3, 6.9)], .28, .07)]
    for P, a, b in arms: out.append(limb(P, a, b, bark, 7, 7, pale))
    tips = []
    for P, n in ((arms[0][0], 4), (arms[1][0], 4), (arms[2][0], 4), (arms[3][0], 4), (arms[4][0], 2), (arms[5][0], 2)):
        Q = spline(P, 10); T = tangents(Q)
        for i in range(n):
            k = 4 + int(i * 6 / n) + (i == n - 1); k = min(k, 10); side = T[k].cross(Vector((0, -1, 0))).normalized() * (1 if i % 2 else -1); d = (T[k] * .7 + side * .8 + UP * .45 + Vector((0, uni(-.5, .5), 0))).normalized(); L = uni(.9, 1.6) * (1 - i * .08); e = Q[k] + d * L + UP * .25
            out.append(limb([Q[k], Q[k] + d * L * .5, e], .1, .025, bark, 4, 3, pale)); tips.append((e, d))
    items = []
    for e, d in tips:
        for _ in range(6 if rnd() < .8 else 0): p = e + Vector((uni(-.3, .3), uni(-.3, .3), uni(-.4, .2))); c = ramp([hexc("C9573A"), hexc("E8923E"), hexc("F2C04E")], rnd()); items.append(dab(p, Vector((uni(-1, 1), uni(-1, 1), uni(-1.2, .2))), Vector((uni(-.4, .4), -1, uni(.1, .8))), uni(.32, .5), c, mix(c, BUTTER, .4), (UP + Vector((uni(-.4, .4), -.6, 0))), width=.55))
    nest = [lathe([(.12, -.1), (.42, 0), (.55, .22), (.46, .26), (.3, .1), (0, .06)], (2.86, 0, 4.42), color=hexc("A9814A"), seg=9, caps=False)] + [ball((2.86 + x, y, 4.62), (.11, .11, .14), color=hexc("9ED4D0"), sub=1) for x, y in ((-.1, -.06), (.12, .02), (0, .12))]
    for i in range(10): a = i * .63; nest.append(beam((2.86 + .5 * math.cos(a), .5 * math.sin(a), 4.52 + uni(-.05, .05)), (2.86 + .5 * math.cos(a + .9), .5 * math.sin(a + .9), 4.6 + uni(-.08, .12)), .05, .05, vary(hexc("C79B58"))))
    swing = [tube([(x, -.3, 3.62), (x * 1.005, -.3, 1.0)], .028, hexc("E0C48A"), 4) for x in (-2.75, -3.35)] + [box((-3.05, -.3, .97), (.95, .34, .09), color=CORAL, bevel=.03, seg=1)]
    done(name, {"body": out + nest + ([dabs(items)] if items else []), "swing": swing}, origins={"swing": (-3.05, -.3, 3.62)}, budget=3500, strength=.12, tide=.45)


NAMES = ["reeds_0", "reeds_1", "reeds_2", "rushes_0", "rushes_1", "rushes_2", "cattail", "lily_patch", "willow_0", "willow_1", "alder_0", "alder_1", "alder_2", "oak_drowned"]
for name in wanted(*NAMES): globals()[name](name)
