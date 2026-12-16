"""Soggy Bottom, everything that people built (and one cow): windmill, bridge, punt, gate, signpost, stile, haystack, scarecrow, cottage, stones, hills."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from place_kit import *

LIME, BOARD, CORAL_ROOF, OAK, TEAL_DEEP = hexc("FFF1D6"), hexc("FFEAC4"), hexc("D9604A"), hexc("7A4E38"), hexc("2B7278")
SPLIT = hexc("B98A62")  # weathered timber




# ---- windmill --------------------------------------------------------------------------------------------------------
def windmill(name):
    start(name); HUB = Vector((.86, -2.95, 10.35)); lean = lambda co: Vector((co.x + .008 * max(0, co.z) ** 2, co.y, co.z))
    drum = lambda z: 2.95 - .13 * z + .012 * z * z; body, glow = [], []
    # stone foot, half drowned
    foot = lathe([(drum(z) + (.14 if z < .2 else 0), z) for z in (-.6, .1, .28, 1, 1.8, 2.7, 3.6)], seg=20, color=hexc("DCC7A6"), caps=False); wonk(foot, .05, .8); body.append(foot)
    laid = []
    while len(laid) < 40:
        a, z = uni(0, 2 * math.pi), uni(.3, 3.4)
        if any(abs(z - q) < .42 and abs(math.remainder(a - b, 2 * math.pi)) < .36 for b, q in laid): continue
        laid.append((a, z)); r = drum(z); c = vary([hexc("D3B08C"), hexc("F0DCB6"), hexc("C99A7E"), hexc("B5ABAE")][len(laid) % 4], .04)
        if abs(math.remainder(a + math.pi / 2, 2 * math.pi)) > .42: body.append(pillow((r * math.cos(a), r * math.sin(a), z), (math.cos(a), math.sin(a), .1), uni(.5, .85), uni(.28, .42), .07, c, spin=uni(-.08, .08)))
    # boarded smock, eight sides, every board its own colour
    smock = lambda z: 1.62 + 1.02 * (1 - (z - 3.5) / 7.0) ** 1.7; odd = {(2, 5): TEAL, (7, 6): CORAL, (4, 4): hexc("C99058"), (9, 5): hexc("D9B070"), (5, 1): TEAL, (3, 7): hexc("C99058"), (8, 2): MUSTARD, (1, 0): hexc("C99058"), (6, 5): hexc("E3BE86")}
    body.append(courses(smock, 3.5, 10.5, 13, 8, lambda i, k: vary(odd.get((i, k), mix(BOARD, hexc("F2D4A2"), (i * 7 + k * 3) % 5 / 6)), .025, .005), .075, spin=math.pi / 8, jitter=.02))
    for k in range(8):
        a = math.pi / 8 + k * math.pi / 4; z = [3.95, 5.8, 8, 10.5]
        for p, q in zip(z, z[1:]): body.append(beam([(smock(p) + .03) * math.cos(a), (smock(p) + .03) * math.sin(a), p], [(smock(q) + .03) * math.cos(a), (smock(q) + .03) * math.sin(a), q], .2, .1, mix(LIME, WARM, .3), up=(math.cos(a), math.sin(a), 0)))
    # cap: an upturned boat of coral shingles
    cap = lambda z: 2.18 * max(0, 1 - ((z - 10.4) / 2.55)) ** .62 * (1 + .14 * math.sin((z - 10.4) * 2.2))
    body += [courses(cap, 10.4, 12.75, 7, 14, lambda i, k: vary(mix(CORAL_ROOF, hexc("F08A5E"), ((i * 5 + k * 3) % 7) / 9), .05, .012), .09, sx=1, sy=1.18, jitter=.03), lathe([(1.5, 10.36), (2.25, 10.28), (2.3, 10.42), (2.1, 10.5)], color=mix(LIME, WARM, .3), seg=14)]
    body += [lathe([(.22, 12.6), (.3, 12.75), (.12, 12.95), (.2, 13.2), (.14, 13.42), (.02, 13.75)], color=BRASS, seg=8, caps=False)]
    body += [cyl((0, -1.6, 10.35), .34, 1.1, (90, 0, 0), OAK, 8), box((0, -2.12, 10.35), (1.25, .5, 1.15), color=mix(OAK, WOOD, .5), bevel=.12, seg=1)]
    # balcony all the way round
    deck = 4.05; n = 22
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n; d = Vector((math.cos(a), math.sin(a), 0)); body.append(beam(d * 2.3 + UP * (deck + uni(-.02, .02)), d * (3.62 + uni(-.08, .1)) + UP * (deck - .05 + uni(-.03, .03)), 1.0, .1, vary(mix(SPLIT, WOOD_PALE, rnd() * .6), .04), taper=1))
    for i in range(11):
        a = 2 * math.pi * (i + .5) / 11; d = Vector((math.cos(a), math.sin(a), 0)); lost = i == 6
        body.append(beam(d * 2.55 + UP * 2.75, d * 3.4 + UP * (deck - .08), .16, .16, OAK)); body.append(beam(d * 3.48 + UP * (deck - .1), d * (3.6 + uni(-.06, .06)) + UP * (deck + .98), .13, .13, OAK))
        b = 2 * math.pi * (i + 1.5) / 11; e = Vector((math.cos(b), math.sin(b), 0))
        if not lost: body.append(beam(d * 3.58 + UP * (deck + .95), e * 3.58 + UP * (deck + .95), .16, .1, mix(SPLIT, WARM, .15))); body.append(beam(d * 3.54 + UP * (deck + .5), e * 3.54 + UP * (deck + .47), .08, .06, SPLIT))
    # doors and windows
    def wall(pair, z, yaw): r = (smock(z) * math.cos(math.pi / 8) if z > 3.6 else drum(z)) + .04; q = math.radians(yaw - 90); w, p = place(pair, (r * math.cos(q), r * math.sin(q), z), yaw, 7); body.extend(w); glow.append(p)
    wall(window(.95, 1.35, shutters=TEAL_DEEP), 6.0, 0); wall(window(.72, .95), 8.25, 0); wall(window(.72, .95, shutters=TEAL_DEEP), 7.1, -90); wall(window(.72, 1.0), 6.4, 90); wall(window(.8, 1.0, shutters=TEAL_DEEP), 6.9, 180)
    r = smock(4.2) * math.cos(math.pi / 8); w, _ = place(window(.95, 1.75, cross=False, sill=False), (r * math.cos(math.radians(-135)) + .0, r * math.sin(math.radians(-135)), 4.1), -45, 8); body += w; paint(_, CORAL); body.append(_)
    dr = drum(.6); door, pane = place(window(1.5, 2.75, cross=False, sill=False, frame=hexc("B7A79A"), depth=.22), (0, -dr - .17, -.35), 0, 6); body += door; paint(pane, TEAL_DEEP); body.append(pane)
    for i in range(4): body.append(box((-.56 + i * .375, -dr - .2, .8), (.35, .06, 2.3), (-6, 0, 0), vary(TEAL, .03), .02, 1))
    for z in (.45, 1.45): body.append(box((-.1, -dr - .24 + (z - .8) * .1, z), (1.1, .05, .12), (-6, 0, 0), IRON, .01, 1))
    body.append(lathe([(.03, 0), (.1, .03), (.1, .09), (.03, .12)], (.5, -dr - .24, .98), (90, 0, 0), BRASS, 8))
    # window box, stove pipe, mooring post, lamp
    for x in (-.45, -.22, 0, .22, .45): body.append(ball((x * 1.1, -smock(6.0) - .28, 6.02 + uni(-.02, .05)), uni(.13, .17), color=[CORAL, hexc("F7A7A0"), MUSTARD][int(x * 9) % 3], sub=1))
    body += [box((0, -smock(6.0) - .22, 5.86), (1.25, .26, .2), color=OAK, bevel=.03, seg=1), dabs([dab(Vector((uni(-.6, .6), -smock(6) - .32, 5.95)), (uni(-.6, .6), -.5, -.9), (0, -1, .3), .34, hexc("4C8A5A"), hexc("A5C860")) for _ in range(10)])]
    body += [tube([(1.2, .9, 8.4), (2.1, 1.3, 8.6), (2.25, 1.35, 9.2), (2.2, 1.3, 10.1)], .15, IRON, 7, steps=2), lathe([(.16, 0), (.34, .02), (.04, .28)], (2.2, 1.3, 10.22), color=hexc("7A5A58"), seg=8)]
    lamp_at = (-2.45, -2.95, 5.3); body.append(tube([(-2.44, -2.5, deck - .1), (-2.46, -2.54, 5.6), (-2.47, -2.62, 6.02), (-2.46, -2.95, 5.88)], .045, IRON, 5, steps=3)); lm, lg = lantern(lamp_at, .36); body += lm; glow.append(lg)
    bend(body + glow, lean); sails = windmill_sails(HUB)
    done(name, {"body": body, "sails": sails, "glow_window": glow}, origins={"sails": HUB}, budget=6600, strength=.13, tide=.5)


def windmill_sails(hub):
    out = []; L = 6.0; cloths = [(hexc("FFF0D2"),) * 2, (hexc("FFF0D2"), hexc("F58A72")), (hexc("FFF0D2"),) * 2, (hexc("F9D58C"),) * 2]
    marks = [[(2.0, 1.25, CORAL, .1), (4.35, 1.1, MUSTARD, -.15)], [(3.2, 1.2, TEAL, .2)], [(3.7, 1.3, TEAL, -.12), (1.9, .95, hexc("F7A07A"), .15)], [(2.5, 1.2, CREAM, .12)]]                      # one sail is an old deckchair
    for k in range(4):
        arm = [beam((0, 0, 0), (0, 0, L + .35), .3, .24, OAK, up=(0, -1, 0), bevel=.04, taper=.45), beam((-.42, .06, 1.2), (-.4, .06, L), .07, .07, WOOD, up=(0, -1, 0)), beam((1.5, .12, 1.2), (1.42, .12, L), .09, .07, WOOD, up=(0, -1, 0))]
        for i in range(7): z = 1.25 + i * (L - 1.3) / 6; arm.append(beam((-.5, .03, z + uni(-.04, .04)), (1.56, .1, z + uni(-.06, .06)), .08, .06, vary(WOOD, .04), up=(0, -1, 0)))
        torn = k == 3; top = L - .08; low = 1.2 + (1.45 if torn else .1); nx, nz = 6, 8
        def shape(u, v): z = top - (top - low) * v; x = -.36 + 1.82 * u; y = -.1 - .3 * math.sin(math.pi * u) * math.sin(math.pi * min(1, v * 1.1)) ** .7 - .05 * math.sin(v * 12 + k) * u; return Vector((x, y, z + (.35 * abs(math.sin(u * 8 + 1)) * (v > .99) if torn else .06 * math.sin(u * 7 + k) * (v > .99))))
        vs = [shape(i / nx, j / nz) for j in range(nz + 1) for i in range(nx + 1)]; age = lambda i, j, c: mix(mix(c, hexc("E9B878"), .34 * (j / nz) ** 2), hexc("9FB4B8"), .22 * (i == nx) + .08 * ((i + j) % 2))
        fs = [(j * (nx + 1) + i, (j + 1) * (nx + 1) + i, (j + 1) * (nx + 1) + i + 1, j * (nx + 1) + i + 1) for j in range(nz) for i in range(nx)]
        cells = []
        for q, f in enumerate(fs):                                                                                                  # cell by cell, so stripes stay crisp
            c = cloths[k][q % nx % 2]; col = [age(v % (nx + 1), v // (nx + 1), c) for v in f]; P = [vs[v] for v in f]; cells.append(vmesh(P + [p + Vector((0, .03, 0)) for p in P], [(0, 1, 2, 3), (7, 6, 5, 4)], col + [mix(x, COOL, .18) for x in col]))
        arm.append(weld(cells))
        for z, s, col, spin in marks[k]:
            v = (top - z) / (top - low); u = .5 + uni(-.12, .12); p = shape(u, v); e = .05; n = (shape(u + e, v) - p).cross(shape(u, v - e) - p).normalized(); n = n if n.y < 0 else -n; arm += patch(p + n * .035, n, s, s * uni(.85, 1.15), col, spin)
        out += xform(arm, rot=(0, 45 + 90 * k + (3 if k == 1 else 0), 0))
    out += [lathe([(.1, -.34), (.4, -.26), (.48, -.05), (.48, .24), (.3, .3)], rot=(90, 0, 0), color=CORAL, seg=10), lathe([(.02, -.14), (.2, -.06), (.24, .06), (.1, .1)], (0, -.36, 0), (-90, 0, 0), BRASS, 8)]
    return xform(out, hub, (0, 0, 0))


# ---- bridge ----------------------------------------------------------------------------------------------------------

def bridge(name):
    start(name); W = 1.35; STONE_A = [hexc("CDB79C"), hexc("E4CFAB"), hexc("B7A29C"), hexc("D6AE8C"), hexc("A9A6AE")]; out, glow = [], []
    top = lambda x: .5 + 2.25 * math.cos(min(1, abs(x) / 9.4) * math.pi / 2) ** 1.25 + .07 * math.sin(x * 1.3); arches = [(-4.75, 1.45, 1.2), (0, 1.95, 2.0), (4.75, 1.45, 1.2)]
    cols = [(-8.2, -.6)]
    for c, w, h in arches: cols += [(c - w, -.6)] + [(c - w * math.cos(t), h * math.sin(t)) for t in (math.pi * i / 12 for i in range(13))] + [(c + w, -.6)]
    cols.append((8.2, -.6)); vs, fs, cs, rows = [], [], [], 5
    for side in (-1, 1):
        b = len(vs)
        for x, z0 in cols:
            for j in range(rows): t = j / (rows - 1); z = z0 + (top(x) - z0) * t; vs.append((x, side * (W + .1 * (1 - t) + .05 * noise.noise(Vector((x, z, side)))), z)); cs.append(vary(hexc("C9B294"), .03))
        for i in range(len(cols) - 1):
            for j in range(rows - 1): q = (b + i * rows + j, b + (i + 1) * rows + j, b + (i + 1) * rows + j + 1, b + i * rows + j + 1); fs.append(q if side < 0 else tuple(reversed(q)))
    b2 = len(cols) * rows
    for i in range(len(cols) - 1): fs.append((i * rows, b2 + i * rows, b2 + (i + 1) * rows, (i + 1) * rows))                        # vaults
    for i in range(len(cols) - 1): a, c = i * rows + rows - 1, (i + 1) * rows + rows - 1; fs.append((a, c, b2 + c, b2 + a))           # road
    out.append(vmesh(vs, fs, cs))
    for side in (-1, 1):
        n = (0, side, .06)
        for c, w, h in arches:
            m = 11 if w > 1.6 else 9
            for i in range(m):
                t = math.pi * (i + .5) / m; key = i == m // 2; r = .24 if not key else .3; q = Vector((c - (w + r * .85) * math.cos(t), side * (W + .07), (h + r * .85) * math.sin(t))); d = Vector((-math.cos(t) * h, 0, math.sin(t) * w)).normalized()
                out.append(pillow(q, n, math.pi * (w + h) / 2 / m * .93, r * 2 * uni(.92, 1.15), .12 if not key else .18, vary(hexc("F0DDB8") if not key else hexc("E9B48C"), .035), up=d, inset=.14))
        for i in range(40):
            x = -7.9 + 15.8 * ((i * .618 + (side > 0) * .3) % 1); z = uni(.15, top(x) - .25)
            if any(((x - c) / (w + .72)) ** 2 + (z / (h + .72)) ** 2 < 1 for c, w, h in arches): continue
            out.append(pillow((x, side * (W + .1 * (1 - z / top(x))), z), n, uni(.45, .8), uni(.24, .36), .07, vary(STONE_A[i % 5], .03), spin=uni(-.12, .12)))
        x = -8.1
        while x < 8:                                                                                                                # parapet and its wobbling cap stones
            L = uni(.8, 1.15); x1 = min(x + L, 8.2); lost = side < 0 and 2.2 < x < 3.4; a, e = Vector((x + .02, side * (W - .04), top(x))), Vector((x1 - .02, side * (W - .04), top(x1))); h = .22 if lost else .52; body = beam(a + UP * h * .5, e + UP * h * .5, h, .32, vary(STONE_A[int(x * 7) % 3], .04), up=(0, 1, 0)); out.append(body)
            if not lost: out.append(beam(a + UP * (h + .09 + uni(-.02, .03)), e + UP * (h + .09 + uni(-.02, .03)), .5, .22, vary(hexc("F0DCB6"), .04), bevel=.05))
            x = x1
        for x in (-2.95, 2.95): out += [lathe([(.75, -.6), (.66, .5), (.6, 1.05), (.05, 1.5)], (x, side * (W - .05), 0), color=vary(hexc("BFA893"), .03), seg=7, caps=False)]
    for x in (-8.25, 8.25):
        for side in (-1, 1): z = top(x) - .9; out += [box((x, side * (W - .04), z + .75), (.62, .62, 1.9), (0, uni(-4, 4), 0), vary(hexc("D9C2A0"), .03), .07, 1, .92), ball((x, side * (W - .04), z + 1.95), .3, color=hexc("F0DCB6"), sub=2)]
    out.append(ivy([((x, -W - .12, top(x) + z), (0, -1, 0)) for x in (-6.9, -6.5, -6.1, -5.6, -2.9, -2.7) for z in (.5, .1, -.35)] + [((x, W + .12, top(x) + z), (0, 1, 0)) for x in (2.5, 3.1, 6.4, 6.9) for z in (.4, -.1, -.5)], 88))
    for x, y, z, s in ((3.0, -1.75, -.1, .42), (2.2, -2.1, -.15, .3), (3.75, -2.0, -.2, .26)): out.append(rock((x, y, z), (s * 1.2, s, s * .8), hexc("C9B294"), int(s * 100), 110, moss=hexc("93B04C")))   # the stones that fell in
    out.append(tube([(1.2, -W, top(1.2) + .5), (1.2, -W - .02, top(1.2) + 1.8), (1.1, -W - .3, top(1.2) + 2.2), (.95, -W - .55, top(1.2) + 2.05)], .045, IRON, 6, steps=3)); m, g = lantern((.95, -W - .56, top(1.2) + 1.42), .4); out += m
    done(name, {"body": out, "glow_lamp": [g]}, budget=5000, tide=.42)


# ---- things left about ---------------------------------------------------------------------------------------------------
def punt(name):
    """Bow to -Y. Floats at z = 0."""
    start(name); secs = [(-2.55, .34, .42, .3, .46), (-2.1, .42, .52, .06, .4), (-1.4, .5, .6, -.12, .35), (0, .52, .64, -.16, .32), (1.4, .5, .6, -.12, .34), (2.05, .44, .54, .04, .4), (2.45, .36, .46, .24, .46)]; vs, cs, fs = [], [], []; wood, hull, stripe = hexc("C98F58"), hexc("2E8C8C"), hexc("FFE9BE")
    for y, b, t, z0, z1 in secs:
        m = lambda k: b + (t - b) * k; zz = lambda k: z0 + (z1 - z0) * k
        for x, z, c in ((0, z0, hull), (b, z0, mix(hull, COOL, .3)), (m(.4), zz(.4), hull), (m(.4) + .012, zz(.4), stripe), (m(.86) + .012, zz(.86), stripe), (m(.86), zz(.86), CORAL), (t, z1, CORAL), (t - .07, z1, wood), (b - .05, z0 + .07, mix(wood, COOL, .25)), (0, z0 + .07, mix(wood, COOL, .1))): vs.append((x, y, z)); cs.append(c)
    k = 10
    for i in range(len(secs) - 1):
        for j in range(k - 1): a = i * k + j; fs.append((a, a + k, a + k + 1, a + 1))
    for i, fl in ((0, 0), (len(secs) - 1, 1)): q = (i * k, i * k + 1, i * k + 2, i * k + 4, i * k + 6, i * k + 7, i * k + 9); fs.append(q if not fl else tuple(reversed(q)))
    h = vmesh(vs, fs, cs); out = [h, mirror_x(h)]
    out += [tube([(s * t, y, z1 + .02) for y, b, t, z0, z1 in secs], .045, WOOD_PALE, 5, steps=2) for s in (-1, 1)] + [beam((-.46, y, .47), (.46, y, .47), .1, .07, WOOD_PALE, bevel=.015) for y in (-2.54, 2.44)]
    for y, z in ((-1.0, .24), (.95, .24)): out.append(box((0, y, z), (1.12, .3, .06), color=vary(WOOD_PALE, .03), bevel=.02, seg=1))
    for i in range(5): out.append(box((0, 1.72 + i * .15, .33 + i * .018), (.98 - i * .03, .135, .04), (0, 0, uni(-2, 2)), vary(WOOD, .05), 0))
    for i in range(4): out.append(box((-.3 + i * .2, 0, -.02), (.16, 1.6, .03), (0, 0, uni(-1, 1)), vary(WOOD, .04), 0))
    out += [box((.0, .95, .34), (.78, .36, .16), (0, 0, 3), hexc("F2B233"), .06, 2), tube([(-.5, -1.75, .5), (-.1, .4, .62), (.35, 2.9, .75), (.45, 3.6, .78)], .035, hexc("E8C48C"), 6, steps=2)]
    hamper = [box((0, 0, .16), (.52, .36, .3), color=hexc("D9A55C"), bevel=.04, seg=1), box((0, .02, .345), (.56, .4, .08), (4, 0, 0), hexc("B9793F"), .03, 1), box((0, -.19, .22), (.07, .03, .16), color=CORAL, bevel=0), tube([(-.16, 0, .37), (-.1, 0, .5), (.1, 0, .5), (.16, 0, .37)], .022, hexc("8A5636"), 4, steps=2)]
    out += xform(hamper, (-.12, -.45, .0), (0, 0, 24))
    kettle = [lathe([(.12, 0), (.16, .07), (.12, .17), (.04, .2), (.045, .24), (0, .26)], color=CORAL, seg=9, caps=False), tube([(.13, 0, .06), (.22, 0, .12), (.25, 0, .2)], .025, CORAL, 5), tube([(-.1, 0, .17), (-.08, 0, .32), (.08, 0, .32), (.1, 0, .17)], .016, IRON, 4, steps=2)]; out += xform(kettle, (.18, -1.02, .27), (0, 0, -40))
    out += [drape(letters("DRY-ISH", .14, INK, (s * .7, 1.1, .165), (0, 0, s * 90)), side, .012, (-s, 0, 0)) for s, side in ((1, h), (-1, out[1]))]
    out += [beam((-1.25, -2.9, -.6), (-1.2, -2.95, .95), .13, .13, OAK, bevel=.03, taper=.8), tube([(-1.2, -2.95, .72), (-.95, -2.8, .3), (-.5, -2.6, .3), (-.2, -2.5, .46)], .022, hexc("E8CF9A"), 4, steps=3), lathe([(.1, 0), (.115, .04), (.1, .08)], (-1.205, -2.945, .68), seg=8, color=hexc("E8CF9A"), caps=False)]
    done(name, {"body": out}, budget=1800, strength=.09)


def gate(name):
    """A five-bar gate, half under, hanging off one hinge, with somebody's wellington on the post."""
    start(name); out = []; grey, pale = hexc("B79A7C"), hexc("DCC3A0")
    for x, h, r in ((-1.95, 1.35, -4), (1.95, 1.2, 5)): out += [xform(wonk(box((0, 0, h / 2 - .35), (.3, .3, h + .7), color=hexc("8E6A52"), bevel=.06, seg=1, taper=.88), .03), (x, 0, 0), (0, r, uni(-8, 8)))]
    leaf = [beam((-1.7, 0, z), (1.65, uni(-.03, .03), z + uni(-.03, .03)), .15, .07, vary(mix(grey, pale, i / 5), .03), up=(0, -1, 0), bevel=.018) for i, z in enumerate((-.38, -.1, .18, .48, .8))]; leaf += [beam((-1.66, -.02, -.5), (-1.66, -.02, 1.05), .17, .1, grey, up=(0, -1, 0), bevel=.02), beam((1.62, -.02, -.5), (1.62, -.02, .93), .14, .1, grey, up=(0, -1, 0), bevel=.02), beam((-1.6, -.06, -.36), (1.5, -.06, .78), .12, .06, hexc("C9A47C"), up=(0, -1, 0)), box((1.62, -.07, .62), (.3, .05, .06), color=IRON, bevel=0), box((-1.82, -.07, .72), (.42, .04, .07), color=IRON, bevel=0)]
    out += xform(leaf, (0, 0, 0), (0, 4.5, -3))
    boot = lathe([(.0, 0), (.1, .02), (.115, .16), (.1, .34), (.125, .4), (.13, .46), (.11, .46), (.09, .3)], seg=10, color=CORAL, caps=False, colors=[CREAM, CREAM, CORAL, CORAL, hexc("FFB39A"), CREAM, COOL]); toe = ball((0, -.13, .07), (.105, .18, .085), color=CORAL, sub=2); out += xform([boot, toe], (-2.05, .0, 1.72), (172, 14, 25), 1.55)
    for x, h, r in ((-3.3, .95, 7), (-4.5, .7, -10), (3.2, .9, -6)): out.append(beam((x, 0, -.55), (x + math.sin(math.radians(r)) * h, uni(-.1, .1), h), .16, .16, vary(hexc("A07E62"), .04), bevel=.03, taper=.8))
    out += [tube([(-4.4, 0, .5), (-3.8, 0, .42), (-3.25, 0, .72), (-2.6, 0, .66), (-2.0, 0, .85)], .014, IRON, 4, steps=2), tube([(-4.45, 0, .2), (-3.8, 0, .08), (-3.28, 0, .36), (-2.6, 0, .3), (-2.0, 0, .4)], .014, IRON, 4, steps=2), tube([(2.0, 0, .8), (2.6, 0, .62), (3.12, 0, .7)], .014, IRON, 4, steps=2)]
    out.append(ivy([((-3.3, -.08, .8), (0, -1, .2)), ((-3.1, -.08, .55), (0, -1, .2)), ((1.95, -.18, 1.1), (0, -1, .2)), ((2.1, -.18, .7), (.3, -1, .2)), ((1.95, .18, 1.0), (0, 1, .2))], 34, .2))
    shell = [ball((0, 0, .06), (.05, .1, .04), color=hexc("F0D7A8"), sub=1), lathe([(.075, -.035), (.085, 0), (.075, .035)], (0, .02, .12), (0, 90, 0), hexc("D98B6A"), 8)]; out += xform(shell, (.5, -.04, .85), (0, 4, 78))
    done(name, {"body": out}, budget=1300, tide=.35)


def signpost(name):
    """Four opinions about which way is best."""
    start(name); out = [xform(wonk(lathe([(.13, -.6), (.12, .4), (.1, 1.6), (.09, 2.85), (0, 3.05)], color=hexc("9A7154"), seg=8, caps=False), .04), rot=(0, -5, 0))]
    for word, z, side, dip, w, c, ink, turn in (("MIZZLE", 2.5, 1, -5, 1.5, hexc("FFE7BA"), INK, -9), ("GALE POINT", 2.1, -1, -6, 1.95, TEAL, CREAM, 8), ("ROOFS", 1.68, 1, 4, 1.25, CORAL, CREAM, 10), ("DRY LAND", 1.36, -1, 56, 1.5, MUSTARD, INK, -4)):
        h = .33; pts = [(-.16, -h / 2), (w - .22, -h * .52), (w, uni(-.02, .02)), (w - .22, h * .52), (-.16, h / 2), (-.09, 0)]; n = len(pts); rim = mix(c, COOL, .35)
        arm = vmesh([(x, y, q) for y in (-.035, .035, -.03, .03) for x, q in pts], [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(2 * n + (i + 1) % n, 2 * n + i, 3 * n + i, 3 * n + (i + 1) % n) for i in range(n)], [c] * (2 * n) + [rim] * (2 * n)); size = min(.21, (w - .34) / (len(word) * .92)); cx = (w - .24) / 2
        if side < 0: move(arm, scale=(-1, 1, 1))
        arm = [arm, letters(word, size, ink, (side * cx, -.05, 0)), letters(word, size, ink, (side * cx, .05, 0), (0, 0, 180)), ball((side * .03, -.05, 0), .025, color=IRON, sub=1)]; out += xform(arm, (-.02 - z * .087, -.13, z), (0, side * dip, turn))
    hat = [lathe([(.3, 0), (.26, .03), (.15, .05), (.14, .2), (.1, .25), (0, .26)], color=hexc("7C5A86"), seg=10, caps=False), lathe([(.152, .06), (.15, .1)], color=MUSTARD, seg=10, caps=False)]; out += xform(hat, (-.28, 0, 2.95), (0, 14, 0))
    out += [rock((.3, -.12, -.12), (.42, .34, .32), hexc("B9A79A"), 4, moss=hexc("93B04C")), rock((-.26, .2, -.15), (.32, .3, .28), hexc("CDB79C"), 7, 160), tufts([(.3, -.1, .17), (-.1, -.2, .02)], 14, .3, [hexc("3F7A52"), hexc("8FB553"), hexc("DDE08A")])]
    done(name, {"body": out}, budget=1500, tide=.3)


def stile(name):
    """Steps over a fence that went under."""
    start(name); out = []
    for x, h, r in ((-.62, 1.65, -3), (.62, 1.5, 4)): out.append(xform(box((0, 0, h / 2 - .3), (.2, .2, h + .6), color=hexc("8E6A52"), bevel=.04, seg=1, taper=.85), (x, 0, 0), (0, r, 0)))
    for z, y in ((.32, -.1), (.75, .08)): out.append(box((0, y, z), (.34, 1.5, .1), (0, uni(-3, 3), uni(-7, 7)), vary(WOOD_PALE, .03), .03, 1)); out += [box((s * .02, y + s * .5, z - .5), (.2, .16, .95), color=vary(WOOD, .04), bevel=.03, seg=1) for s in (-1, 1)]
    for s in (-1, 1):
        for i, z in enumerate((.25, .62, 1.0)): out.append(beam((s * .62, 0, z + .05), (s * 2.35, uni(-.1, .1), z - .12 + uni(-.06, .06) - (s > 0) * i * .06), .14, .07, vary(hexc("B79A7C"), .04), up=(0, -1, 0), bevel=.018))
        out.append(beam((s * 2.2, 0, -.55), (s * 2.28, .05, 1.05 - (s > 0) * .25), .17, .17, hexc("9A7154"), bevel=.03, taper=.85))
    out += [ball((-.7, 0, 1.68), .13, color=MUSTARD, sub=1), ivy([((2.2, -.1, .8), (0, -1, .2)), ((1.6, -.06, .5), (0, -1, .2)), ((-2.25, -.1, .9), (0, -1, .2)), ((-1.9, .06, .8), (0, 1, .2))], 34, .2)]
    done(name, {"body": out}, budget=900, tide=.3)


def haystack(name):
    start(name); straw = [hexc("A8753C"), hexc("DDA13E"), hexc("F4C95C"), hexc("FFEBA6")]; out = leaf_masses([((0, 0, .95), (1.65, 1.5, 1.35))], straw, .85, 1.5, hang=1.5, lumpy=.06, core=.9, width=(.24, .36))
    out += leaf_masses([((.05, 0, 1.72), (1.28, 1.15, .95))], [hexc("8C6A4A"), hexc("C99546"), hexc("EBC368"), hexc("FFF0B8")], .95, 1.5, hang=1.7, lumpy=.05, core=.92, center=(0, 0, .6), width=(.24, .34))
    for a in (.5, 2.1, 3.7, 5.3): d = Vector((math.cos(a), math.sin(a), 0)); out += [tube([Vector((.05, 0, 2.78)), d * .75 + UP * 2.5, d * 1.34 + UP * 1.75, d * 1.62 + UP * 1.15], .025, hexc("FFF0C8"), 4, steps=2), rock(tuple(d * 1.68 + UP * 1.0), (.15, .13, .18), hexc("B9A79A"), int(a * 10), 60)]
    for s in (-1, 1): out.append(beam((1.35 + s * .2, -1.75, -.5), (.5 + s * .17, -1.15, 2.35), .07, .07, WOOD_PALE))
    for i in range(7): t = .12 + i * .125; c = Vector((1.35, -1.75, -.5)).lerp(Vector((.5, -1.15, 2.35)), t); out.append(beam(c - Vector((.24, 0, 0)), c + Vector((.24, 0, 0)), .05, .05, WOOD))
    fork = [tube([(0, 0, 0), (0, 0, 1.5)], .03, WOOD, 5)] + [tube([(0, 0, 1.45), (x * .6, 0, 1.55), (x, 0, 1.72), (x, 0, 2.0)], .018, IRON, 4) for x in (-.14, 0, .14)]; out += xform(fork, (-1.3, -.8, 2.05), (-14, 150, 0))
    hen = [ball((0, .02, .19), (.17, .25, .17), color=hexc("FFF3DC"), sub=2), ball((0, -.2, .36), (.085, .09, .11), color=hexc("FFF3DC"), sub=2), dabs([dab(Vector((0, .18, .25)), (x, .8, .75), (0, -.5, 1), .26, hexc("F2DDB4"), hexc("C98B4A"), width=.6) for x in (-.4, 0, .4)] + [dab(Vector((s * .15, -.04, .2)), (s * .2, 1, .15), (s, 0, .2), .24, hexc("F2DDB4"), hexc("D9A55C"), width=.6) for s in (-1, 1)] + [dab(Vector((0, -.28, .37)), (0, -1, -.25), UP, .1, MUSTARD, MUSTARD, width=.7)]), ball((0, -.2, .48), (.02, .07, .05), color=CORAL, sub=1), ball((0, -.28, .3), (.02, .02, .04), color=CORAL, sub=1)] + [ball((s * .07, -.24, .39), .016, color=INK, sub=1) for s in (-1, 1)]; out += xform(hen, (.05, -.05, 2.66), (0, 0, 28))
    done(name, {"body": out}, budget=3400, strength=.08, tide=.3)


# ---- people, of a sort ------------------------------------------------------------------------------------------------------
def scarecrow(name):
    """Wet through, arms out, and not cross about it any more."""
    start(name); coat, dark, lining = hexc("5B7FA0"), hexc("3F5C80"), hexc("D98B6A"); out = [beam((0, 0, -.6), (.06, 0, 2.0), .12, .12, WOOD, bevel=.02), beam((-.98, 0, 1.62), (1.0, 0, 1.5), .09, .09, WOOD, up=(0, -1, 0), bevel=.02)]
    n, rows = 14, 7; vs, cs, fs = [], [], []
    for j in range(rows + 1):
        t = j / rows; z = 1.72 - 1.28 * t
        for i in range(n):
            a = 2 * math.pi * i / n; fold = 1 + .12 * t * math.sin(a * 5 + .5); rx = (.2 + .16 * min(1, t * 4) + .17 * t * t) * fold; ry = (.13 + .12 * min(1, t * 3) + .16 * t * t) * fold; hem = (.16 * abs(math.sin(i * 2.1)) if j == rows else 0); vs.append((.02 + rx * math.cos(a) + .04 * t, ry * math.sin(a), z + hem - .03 * math.sin(t * 9) * (abs(math.cos(a)) > .8))); cs.append(mix(coat, dark, .25 + .55 * t + .15 * math.sin(a * 5 + .5)))
    for j in range(rows):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; fs.append((a, a + n, b + n, b))
    m = len(vs); inner = [(v[0] * .93, v[1] * .93, v[2]) for v in vs]; out.append(vmesh(vs + inner, fs + [tuple(m + i for i in reversed(f)) for f in fs], cs + [lining] * m)); out[-1] = bend(out[-1], lambda co: co)
    for s, z in ((-1, 1.6), (1, 1.52)):
        sl = tube([(s * .1, 0, z - .02), (s * .42, 0, z - .0), (s * .72, 0, z - .02), (s * .93, 0, z - .1), (s * .98, 0, z - .3)], 1, coat, 9, radii=[.17, .155, .15, .165, .175]); paint_fn(sl, lambda co, nn, c: mix(c, dark, .5 * max(0, -nn.z))); out += [sl, tube([(s * .955, 0, z - .2), (s * .985, 0, z - .34)], .185, lining, 9)]
        out.append(dabs([dab(Vector((s * .98 + uni(-.05, .05), uni(-.06, .06), z - .3)), (uni(-.5, .5) + s * .2, uni(-.5, .5), -1), (0, -1, 0), uni(.24, .36), GOLD_STRAW, hexc("FFE9A6"), width=.3) for _ in range(7)]))
    front = lambda x, z: -(.25 + .13 * (1.7 - z)) * math.sqrt(max(.05, 1 - (x / .42) ** 2))
    out += [ball((.02 + .0, front(0, z) - .0, z), (.045, .025, .045), color=c, sub=1) for z, c in ((1.4, BRASS), (1.14, BRASS), (.88, CORAL))] + patch((.22, front(.22, .86) - .02, .86), (.35, -1, .12), .24, .22, MUSTARD, .15) + patch((-.2, front(-.2, 1.2) - .02, 1.2), (-.3, -1, .12), .2, .2, CORAL, -.2) + patch((.6, -.165, 1.53), (0, -1, 0), .2, .18, hexc("8FC2BE"), .1)
    head = ball((.04, -.02, 2.05), (.26, .25, .29), color=hexc("E9C792"), sub=3); wonk(head, .05, 2.5); out += [head, lathe([(.24, 0), (.13, .07), (.12, .11), (.2, .17)], (.04, -.01, 1.7), seg=9, color=hexc("D9AE72"), caps=False), tube([(.04 + .13 * math.cos(a), -.01 + .13 * math.sin(a), 1.79) for a in (i * math.pi / 4 for i in range(8))], .025, CORAL, 4, closed=True)]
    out += [cyl((-.06, -.265, 2.08), .048, .02, (90, 0, 0), INK, 8, bevel=0), cyl((.15, -.245, 2.1), .06, .02, (90, 0, 15), hexc("7C5A86"), 8, bevel=0), tube([(-.07, -.262, 1.93), (.0, -.275, 1.95), (.07, -.272, 1.945), (.14, -.25, 1.91)], .012, INK, 4, steps=2)] + [beam((x, -.275, 1.91), (x + .01, -.275, 1.975), .012, .012, INK) for x in (-.02, .05, .11)]
    out.append(dabs([dab(Vector((.04 + .2 * math.cos(a), -.02 + .2 * math.sin(a), 2.2)), (math.cos(a), math.sin(a), -.9), (math.cos(a), math.sin(a), .3), .24, GOLD_STRAW, hexc("FFE9A6"), width=.3) for a in (i * .55 for i in range(11)) if not 4.0 < a < 5.4]))
    brim = lathe([(.0, 0), (.24, .02), (.44, -.03), (.52, -.12), (.44, .0), (.24, .07), (.2, .22), (.16, .36), (.05, .4), (0, .38)], seg=14, color=hexc("8A5A4C"), caps=False, colors=[hexc("5E3F48")] * 3 + [hexc("A06C54")] * 2 + [MUSTARD] + [hexc("A06C54")] * 3); bend(brim, lambda co: co + UP * (-.09 * math.cos(math.atan2(co.y, co.x) * 2 + .6) * (Vector((co.x, co.y)).length / .5) ** 2) + Vector((.22 * max(0, co.z - .1), 0, 0))); out.append(xform(brim, (.04, -.02, 2.24), (6, 9, 0)))
    scarf = [ribbon(spline([(0, 0, 0), (.1, -.03, -.12), (.28, -.02, -.22), (.5, .04, -.3)], 6), lambda t: .15 + .04 * t, lambda t, u: CORAL if int(t * 6) % 2 else CREAM, (0, -1, .1))]
    done(name, {"body": out, "cloth_scarf": [xform(o, (.1, -.2, 1.8)) for o in scarf]}, origins={"cloth_scarf": (.1, -.2, 1.8)}, budget=2200, tide=.3)


GOLD_STRAW = hexc("DDA13E")


def cow_island(name):
    """There is one dry place left in Soggy Bottom and it is taken."""
    start(name); out = []; n, rings = 22, 5; vs, cs, fs = [(0, 0, .62)], [hexc("B9CF62")], []
    for j in range(1, rings + 1):
        k = j / rings
        for i in range(n): a = 2 * math.pi * i / n; w = 1 + .1 * math.sin(a * 3 + 1) + .05 * math.sin(a * 7); z = .62 * (1 - k ** 2.4) if j < rings else -.55; r = (1.5 * k if j < rings else 1.65) * w; vs.append((r * math.cos(a) * 1.15, r * math.sin(a) * .9, z + .05 * math.sin(a * 5) * k)); cs.append(ramp([hexc("B9CF62"), hexc("8FB553"), hexc("5F8F52"), hexc("7A5A48")], k ** 1.6) if j < rings else hexc("5E4440"))
    fs = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + (j - 1) * n + i, 1 + j * n + i, 1 + j * n + (i + 1) % n, 1 + (j - 1) * n + (i + 1) % n) for j in range(1, rings) for i in range(n)]; out.append(vmesh(vs, fs, cs)); tufts = []
    for i in range(190): a = i * 2.39996; k = min(1, math.sqrt((i + .5) / 150)); w = 1 + .1 * math.sin(a * 3 + 1); d = Vector((math.cos(a) * 1.15, math.sin(a) * .9, 0)); z = .62 * (1 - min(.92, k) ** 2.4) - .03; c = ramp([hexc("4F8A52"), hexc("8FB553"), hexc("CFDD78")], rnd()); tufts.append(dab(d * 1.47 * k * w + UP * z, d * (.25 + k * .7) + Vector((uni(-.5, .5), uni(-.5, .5), 1 - k * .55)), d * -.6 + UP * .5, uni(.28, .5), mix(c, hexc("3F7A52"), .4), c, UP + d * .4, width=.28))
    out.append(dabs(tufts))
    for x, y, c in ((-1.0, -.75, MUSTARD), (-.82, -.9, MUSTARD), (1.15, -.6, CREAM), (1.32, -.38, CREAM), (.2, -1.15, MUSTARD), (-1.4, .15, CREAM)): out += [beam((x, y, .1), (x, y, .55), .02, .02, hexc("5F8F52")), ball((x, y, .57), (.06, .06, .035), color=c, sub=1)]
    hide, ginger, horn = hexc("FFF0D8"), hexc("B8643C"), hexc("F3DFB4"); Z = .5
    feet = ((-.24, -.42), (.24, -.5), (-.26, .62), (.25, .55))
    trunk = smooth_union([ball((0, .12, Z + .92), (.43, .74, .42), color=hide, sub=3), ball((0, -.42, Z + .98), (.36, .38, .38), color=hide, sub=3), ball((0, .68, Z + .98), (.37, .3, .36), color=hide, sub=3), ball((0, .2, Z + .68), (.33, .5, .25), color=hide, sub=3), ball((0, -.72, Z + 1.16), (.2, .28, .24), color=hide, sub=3)] + [lathe([(.0, 0), (.1, .01), (.095, .2), (.13, .45), (.17, .62), (0, .7)], (x, y, .58), color=hide, seg=12, caps=False) for x, y in feet], .05, hide, 1500)
    for cx, cy, cz, r in ((.4, -.15, 1.15, .36), (-.38, .5, 1.0, .4), (-.3, -.42, 1.3, .27), (.3, .72, .9, .24), (.02, .3, 1.42, .24)): stain(trunk, lambda co: (co - Vector((cx, cy, Z + cz))).length - r * (1 + .5 * noise.noise(co * 3)), ginger)
    cow = [trunk, ball((0, .52, Z + .5), (.17, .17, .11), color=hexc("F2A79A"), sub=2)]
    for x, y in feet: cow.append(lathe([(.13, 0), (.115, .12), (.1, .2)], (x, y, .42), seg=8, color=hexc("4A3A44")))
    head = [ball((0, 0, 0), (.2, .22, .23), color=hide, sub=3), ball((0, -.2, -.14), (.175, .15, .14), color=hexc("F2A79A"), sub=2), ball((0, -.1, .17), (.13, .13, .11), color=ginger, sub=2)]
    head += [ball((s * .075, -.335, -.1), (.028, .02, .035), color=hexc("A85A5A"), sub=1) for s in (-1, 1)] + [tube([(-.09, -.335, -.2), (0, -.352, -.185), (.09, -.335, -.2)], .011, hexc("8A4650"), 4)]
    for s in (-1, 1):
        head += [ball((s * .115, -.165, .045), (.062, .05, .062), color=CREAM, sub=2), ball((s * .105, -.205, .03), (.032, .02, .036), color=INK, sub=1), xform(lose(ball((0, 0, 0), (.073, .06, .073), color=ginger if s < 0 else hexc("F0DCC0"), sub=2), lambda co, nn: co.z < -.002), (s * .115, -.165, .048), (14, -s * 8, 0))]
        head += [xform([ball((.12, 0, 0), (.14, .05, .075), color=ginger, sub=2), ball((.13, -.03, 0), (.09, .03, .045), color=hexc("F2A79A"), sub=1)], (s * .17, -.02, .1), (0, 12 if s > 0 else 168, 0)), tube([(s * .1, 0, .18), (s * .2, 0, .25), (s * .22, -.02, .37)], 1, horn, 6, radii=[.045, .036, .008], steps=2)]
    hay = [tube([(.12, -.31, -.18), (.24, -.37, -.2), (.33, -.4, -.27)], .009, hexc("7FA552"), 4), ball((.34, -.4, -.28), (.04, .04, .03), color=MUSTARD, sub=1)]; flat = []
    for p in head + hay: flat += p if isinstance(p, list) else [p]
    neck = Vector((0, -.9, Z + 1.32)); head = xform(flat, neck, (4, 0, 14))
    bell = [tube([(.24 * math.cos(a), -.66 + .12 * math.sin(a), Z + 1.02 + .24 * math.sin(a)) for a in (i * math.pi / 5 for i in range(10))], .028, TEAL, 5, closed=True), lathe([(.085, 0), (.06, .06), (.05, .12), (.0, .14)], (0, -.82, Z + .66), color=BRASS, seg=8)]
    tail = [tube([(0, 0, 0), (.05, .13, -.1), (.07, .15, -.4), (.02, .14, -.62)], .024, hide, 5, steps=3), ball((.02, .14, -.7), (.05, .05, .11), color=ginger, sub=1)]; tail = xform(tail, (.02, .92, Z + 1.15)); cow += bell; big = lambda v: Vector((v[0] * 1.22, v[1] * 1.22, Z + (v[2] - Z) * 1.22)); bend(cow + head + tail, big)
    done(name, {"body": out + cow, "head": head, "tail": tail}, origins={"head": big(neck), "tail": big((.02, .92, Z + 1.15))}, parents={"head": "body", "tail": "body"}, budget=4800, strength=.08, tide=.16)


# ---- far away -------------------------------------------------------------------------------------------------------------
def cottage_far(name):
    start(name); out, glow = [], []; W, D, H = 6.4, 4.2, 2.5; wall = hexc("F7E3C0"); timber = hexc("8A5C46"); thatch = [hexc("8E6242"), hexc("C9924A"), hexc("EBC068"), hexc("FFE9AE")]
    body = box((0, 0, H / 2 - .3), (W, D, H + .6), color=wall, bevel=.08, seg=1, taper=1.04); wonk(body, .08, .5); out.append(body); f = -D / 2 - .06
    for x in (-3.15, -1.5, .55, 1.95, 3.15): out.append(beam((x, f, -.5), (x + uni(-.12, .12), f - .05, H), .2, .12, vary(timber, .04), up=(0, -1, 0)))
    out += [beam((-3.2, f - .02, H - .12), (3.2, f - .02, H - .05), .22, .14, timber, up=(0, -1, 0)), beam((-3.1, f, 1.0), (-1.55, f, 2.2), .15, .1, timber, up=(0, -1, 0)), beam((3.1, f, .9), (2.0, f, 2.2), .15, .1, timber, up=(0, -1, 0))]; half = D / 2 + .65; ridge = 5.1
    def roof(u, v):                                                                                                                # u along the ridge, v 0 eave front .. 1 eave back
        s = v * 2 - 1; x = (u - .5) * (W + 1.3); z = ridge - (ridge - H + .45) * abs(s) ** 1.12 - .35 * math.sin(math.pi * u) * (1 - abs(s)) + .18 * (abs(u - .5) * 2) ** 3 + .06 * math.sin(u * 9 + v * 4); return Vector((x * (1 - .04 * abs(s)), s * half, z))
    nu, nv = 12, 12; vs = [roof(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]; m = len(vs); cs = [ramp(thatch[:3], 1 - abs(j / nv * 2 - 1) ** 1.5 * .9) for j in range(nv + 1) for i in range(nu + 1)]; fs = [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for j in range(nv) for i in range(nu)]
    low = [v - UP * .42 for v in vs]; rim = [j * (nu + 1) + i for j, i in [(0, i) for i in range(nu + 1)] + [(j, nu) for j in range(1, nv + 1)] + [(nv, i) for i in range(nu - 1, -1, -1)] + [(j, 0) for j in range(nv - 1, 0, -1)]]
    fs += [(rim[(k + 1) % len(rim)], rim[k], m + rim[k], m + rim[(k + 1) % len(rim)]) for k in range(len(rim))] + [tuple(m + q for q in reversed(g)) for g in fs[:nu * nv]]; out.append(vmesh(vs + low, fs, cs + [mix(c, COOL, .35) for c in cs])); items = []
    for j in range(7):
        for i in range(22):
            for side in (0, 1):
                v = (j + .5) / 14.6; v = v if not side else 1 - v; u = (i + .5 * (j % 2) + uni(-.25, .25) + .2) / 22; u = min(.985, max(.015, u)); p = roof(u, v); q = roof(u, v - .05 if not side else v + .05); r = roof(u + .02, v); nn = (r - p).cross(q - p).normalized(); nn = nn if nn.z > 0 else -nn; c = ramp(thatch, min(1, max(0, .35 + j * .07 + uni(-.2, .25) - side * .1))); items.append(dab(p + nn * .05, (q - p).normalized() + nn * .12 + Vector((uni(-.12, .12), 0, 0)), nn, uni(.8, 1.1), mix(c, thatch[0], .3), mix(c, thatch[3], .25), nn, width=uni(.26, .4), both=j == 0))
    out += [dabs(items), tube([roof(i / 8, .5) + UP * .1 for i in range(9)], .17, thatch[1], 6)]
    for s in (-1, 1):                                                                                                              # gable ends: timbers and a small lit window
        gx = s * (W / 2 + .1); out += [beam((gx, y, 0), (gx, y * 1.02, H + .9), .18, .12, vary(timber, .04), up=(s, 0, 0)) for y in (-1.1, 1.15)] + [beam((gx, -2.0, 1.5), (gx, 2.0, 1.55), .16, .1, timber, up=(s, 0, 0)), mesh([(gx - s * .05, y, z) for y, z in ((-2.15, H - .1), (2.15, H - .1), (.9, 3.9), (0, 4.45), (-.9, 3.9))], [(0, 1, 2, 3, 4) if s > 0 else (4, 3, 2, 1, 0)], wall)]; wd, p = place(window(.7, .8, arch=False), (gx - s * .02, .05, 2.2), s * 90); out += wd; glow.append(p)
    ch = [box((0, 0, 0), (.85, .85, 2.6), color=hexc("C9745A"), bevel=.06, seg=1, taper=.9), box((0, 0, 1.3), (1.0, 1.0, .2), color=hexc("E0A07C"), bevel=.04, seg=1), lathe([(.2, 1.35), (.24, 1.45), (.17, 1.85), (.22, 1.9)], seg=8, color=CORAL)]; out += xform(ch, (2.15, .25, 5.0), (0, 7, 8))
    for i in range(9): a = i * 2.4; out.append(pillow((2.15 + (i % 3 - 1) * .22, .25 - .42, 4.2 + (i * .37) % 1.7), (0, -1, 0), .28, .14, .03, vary(hexc("E0A07C"), .05)))
    for x, z, w, h, sh in ((-2.35, .75, .95, 1.1, TEAL), (1.22, .75, .95, 1.1, TEAL)): wd, p = place(window(w, h, arch=False, shutters=sh), (x, f - .02, z)); out += wd; glow.append(p)
    dormer = [box((0, .35, .0), (1.5, 1.5, 1.2), color=wall, bevel=.05, seg=1)]; wd, p = place(window(.75, .85), (0, -.42, -.38)); dormer += wd; rf = [vmesh([roof_p for roof_p in (Vector((s * (i / 4) * 1.15, y, 1.12 - (i / 4) ** 1.4 * .85)) for s in (-1, 1) for i in range(5) for y in (-.85, 1.6))], [(b + i * 2, b + i * 2 + 2, b + i * 2 + 3, b + i * 2 + 1) if b else (i * 2 + 1, i * 2 + 3, i * 2 + 2, i * 2) for b in (0, 10) for i in range(4)], [thatch[2]] * 20)]; mod(rf[0], 'SOLIDIFY', thickness=.26, offset=-1); tri = [mesh([(-.75, -.41, .55), (.75, -.41, .55), (0, -.41, 1.0)], [(0, 1, 2)], wall)]
    out += xform(dormer + rf + tri, (-.6, -1.35, 3.6)); glow.append(xform(p, (-.6, -1.35, 3.6))); wd, p = place(window(1.0, 2.2, cross=False, sill=False, frame=timber), (-.5, f - .02, -.45)); out += wd + [paint(p, CORAL)]; out.append(ball((-.2, f - .12, .75), .06, color=BRASS, sub=1))
    out.append(ivy([((2.95, f - .12, z), (0, -1, 0)) for z in (2.3, 1.8, 1.3, .8, .4)] + [((2.5, f - .12, 2.35), (0, -1, 0)), ((3.3, -1.0, 1.9), (1, 0, 0)), ((3.35, -.2, 2.2), (1, 0, 0))], 90, .42)); out += leaf_masses([((-4.3, .3, .5), (1.1, 1.0, .95)), ((-3.6, -1.0, .2), (.8, .7, .65)), ((4.4, .6, .35), (.95, .9, .75))], [hexc("2F6470"), hexc("4C9470"), hexc("9CC56A"), hexc("F0EDA0")], .6, .8, sub=1)
    done(name, {"body": out, "glow_window": glow}, budget=4200, tide=.45)


GRASSES = [hexc("3F7A52"), hexc("8FB553"), hexc("DDE08A")]


def stone_0(name):
    """A boulder in a moss hat."""
    start(name); o = rock((0, 0, .2), (1.0, .78, .78), hexc("BDA99C"), 3, 520, hexc("B4CC5C")); out = [o, rock((1.0, -.35, -.05), (.44, .4, .36), hexc("CDB79C"), 9, 180, hexc("93B04C")), rock((-.95, .1, -.12), (.34, .36, .28), hexc("A99AA6"), 10, 140)]
    for x, z, r in ((-.52, .26, .1), (-.4, .4, .055), (.5, .2, .07)): out += spots(o, (x, -3, z), r, hexc("F0CF86"))
    out.append(tufts(on_top(out[:3], [(.15, .05), (-.3, .1), (.95, -.3), (-.1, -.2), (.1, .1)]), 40, .3, GRASSES)); done(name, {"body": out}, budget=1300, tide=.3)


def stone_1(name):
    """Stepping stones, worn flat."""
    start(name); out = []
    for i, (x, y, r, t) in enumerate(((-.95, .15, .55, 220), (.12, -.14, .46, 200), (1.0, .16, .52, 220))): o = rock((x, y, -.02), (r, r * .85, .34), hexc(("CDB79C", "B9A79E", "C9AB98")[i]), 12 + i * 3, t, hexc("A9C257") if i == 1 else None, 4); cut(o, .2); bend(o, lambda co: Vector((co.x, co.y, min(co.z, .2 + (co.z - .2) * .15)))); out.append(o)
    out += [tufts([(-.5, -.2, .02), (.5, .25, .02), (.2, -.1, .18)], 18, .22, GRASSES)]; done(name, {"body": out}, budget=1000, tide=.16)


def stone_2(name):
    """A standing stone, older than the rain, with a hole somebody looks through."""
    start(name); n = 20; vs, fs = [], []; outer = [(.78 * math.cos(a) * (1 + .1 * math.sin(a * 3 + 1)), .85 + 1.4 * math.sin(a) * (1 + .05 * math.sin(a * 2))) for a in (2 * math.pi * i / n for i in range(n))]; hole = [(.05 + .26 * math.cos(a), 1.32 + .28 * math.sin(a)) for a in (2 * math.pi * i / n for i in range(n))]; loops = [(outer, .3, 1.0), (outer, .42, .9), (hole, .4, 1.28), (hole, .3, 1.0)]
    ring = [(p, -y, k) for p, y, k in loops] + [(p, y, k) for p, y, k in reversed(loops)]
    for P, y, k in ring:
        c = (0, .85) if P is outer else (.05, 1.32)
        for x, z in P: vs.append((c[0] + (x - c[0]) * k, y * (1 - .12 * z), c[1] + (z - c[1]) * k))
    m = len(ring)
    for j in range(m):
        for i in range(n): a, b = j * n + i, j * n + (i + 1) % n; c, d = ((j + 1) % m) * n + (i + 1) % n, ((j + 1) % m) * n + i; fs.append((a, d, c, b))
    o = mesh(vs, fs, hexc("B5A7A6")); mod(o, 'SUBSURF', levels=1); wonk(o, .09, 1.4); paint_fn(o, lambda co, nn, c: mix(mix(c, hexc("E6CFB4"), .45 * max(0, nn.dot(SUN))), hexc("7F7C98"), .4 * max(0, -nn.dot(SUN)))); stain(o, lambda co: 1.9 + .3 * noise.noise(co * 2.4) - co.z, hexc("A9C257")); lichen = [q for x, z, r in ((-.42, .95, .15), (-.3, .7, .08), (.44, .62, .12), (-.55, 1.5, .09), (.42, 1.72, .07)) for q in spots(o, (x, -3, z), r, hexc("F0CF86"))]; xform([o] + lichen, rot=(-4, 7, 0))
    done(name, {"body": [o, *lichen, rock((.8, -.3, -.1), (.4, .34, .3), hexc("CDB79C"), 21, 180, moss=hexc("93B04C")), tufts([(.55, -.35, .0), (-.5, -.3, .0), (0, -.35, .0)] + on_top([o], [(.28, .05), (.15, -.05)]), 34, .34, GRASSES)]}, budget=2100, tide=.3)


def hill(name, ridge, fields, width, depth, hedges, trees, extra):
    """A long soft hill for the horizon: patchwork fields with hedges, seen only from the front. ridge(x) is its skyline."""
    start(name); nx, ny = 48, 10; vs, fs = [], []
    for j in range(ny + 1):
        t = j / ny
        for i in range(nx + 1): x = (i / nx - .5) * width; z = -1 + (ridge(x) + 1) * math.sin(t * math.pi / 2) ** 1.15; vs.append((x, -depth * (1 - t) + 2.5 * math.sin(x * .07), z + .5 * noise.noise(Vector((x * .12, t * 2.4, 3))) * t))
    for j in range(ny):
        for i in range(nx): a = j * (nx + 1) + i; fs.append((a, a + 1, a + nx + 2, a + nx + 1))
    o = mesh(vs, fs, fields[0])
    for k, (f, c) in enumerate(fields[1]): stain(o, f, lambda co, old, c=c: mix(c, WARM, .25 * max(0, min(1, co.z / 12))))
    out = [o]; tree = BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]); ground = lambda x, y: tree.ray_cast(Vector((x, y, 60)), Vector((0, 0, -1)))[0]
    light = lambda co, n, q: mix(mix(q, hexc("EBDD8C"), .5 * max(0, n.dot(SUN))), hexc("3F6A80"), .5 * max(0, -n.dot(SUN)))
    for x0, y0, x1, y1, c in hedges:                                                                                               # a hedge is a lumpy roll with the odd tree grown out of it
        P = [ground(x0 + (x1 - x0) * i / 11 + uni(-.3, .3), y0 + (y1 - y0) * i / 11) for i in range(12)]; out.append(paint_fn(tube([p + UP * .22 for p in P if p], 1, c, 5, radii=[uni(.35, .62) for p in P if p]), light)); trees = trees + [(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, uni(.8, 1.5), vary(c, .04)) for t in (uni(.05, .3), uni(.4, .6), uni(.75, .98))]
    for x, y, s, c in trees:
        h = ground(x, y)
        if h: out += [paint_fn(ball(h + Vector((0, 0, s * .8)), (s * uni(.8, 1.05), s * .8, s * uni(.85, 1.25)), color=c, sub=1), light), paint_fn(ball(h + Vector((s * uni(.4, .7) * (1 if rnd() < .5 else -1), -.2, s * .5)), s * .6, color=c, sub=1), light)]
    out += extra(ground); done(name, {"body": out}, budget=4000, strength=.16, ao=0, blotch=.04)


def hill_far_0(name):
    random.seed(11); ridge = lambda x: 7.5 + 4.6 * math.exp(-((x + 12) / 17) ** 2) + 3.0 * math.exp(-((x - 22) / 13) ** 2) - 8 * max(0, abs(x) / 44 - .62) ** 1.2 * 2.4; g = hexc("6FA07C")
    fields = (hexc("83AE78"), [(lambda co: max(-(co.x + 25 + co.y * .5), co.x + 9 + co.y * .4, co.z - 9), hexc("D9C06A")), (lambda co: max(-(co.x - 1 + co.y * .3), co.x - 15 + co.y * .5, 3.2 - co.z), hexc("A9C47A")), (lambda co: max(-(co.x - 18 - co.y * .2), co.x - 31, co.z - 7.4), hexc("C9AE6A")), (lambda co: max(-(co.x + 7 + co.y * .3), co.x - 2 + co.y * .3, co.z - 5), hexc("5F9A80"))])
    steeple = lambda at: [xform(q, at(-13, -2) - UP * .5) for q in (box((0, 0, 1.3), (1.5, 1.5, 3.2), color=hexc("E9D3B0"), bevel=0), lathe([(1.15, 2.9), (.5, 4.2), (.05, 6.4)], seg=4, color=hexc("7C6A94")), box((2.4, 0, .7), (3.4, 1.7, 2.0), color=hexc("E9D3B0"), bevel=0), mesh([(.6, -1.1, 1.6), (4.3, -1.1, 1.6), (4.3, 1.1, 1.6), (.6, 1.1, 1.6), (.6, 0, 2.9), (4.3, 0, 2.9)], [(0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4)], hexc("C9745A")))]
    hill(name, ridge, fields, 84, 26, [(-25, -22, -20, -3, g), (-9, -22, -3, -2, g), (1, -22, 7, -3, g), (16, -22, 18, -3, g), (-28, -7.5, -10, -6.5, g)], [(-16.5, -2, 1.7, g), (-18.2, -2.4, 1.3, g), (-8.5, -1.5, 1.5, g), (26, -1, 1.8, g), (28, -1.5, 1.4, g), (24.4, -1.6, 1.2, g)], steeple)


def hill_far_1(name):
    random.seed(12); ridge = lambda x: 5.2 + 5.4 * math.exp(-((x - 12) / 14) ** 2) + 2.2 * math.exp(-((x + 20) / 11) ** 2) - 8 * max(0, abs(x) / 40 - .62) ** 1.2 * 2.4; g = hexc("5F9288")
    fields = (hexc("93B582"), [(lambda co: max(-(co.x + 22 + co.y * .4), co.x + 4 + co.y * .5, co.z - 6.4), hexc("C4BE74")), (lambda co: max(-(co.x - 4 + co.y * .4), co.x - 19 + co.y * .2, co.z - 7.2), hexc("DDBB66")), (lambda co: max(-(co.x - 20 + co.y * .2), co.x - 33, co.z - 6), hexc("7FAE86"))]); copse = [(12 + 2.1 * math.cos(i * 2.4) * math.sqrt(i / 3), -1.6 + .7 * math.sin(i * 2.4) * math.sqrt(i / 3), uni(1.3, 2.1), vary(g, .05)) for i in range(11)]
    hill(name, ridge, fields, 78, 24, [(-22, -20, -17, -3, g), (-4, -20, 2, -3, g), (18, -20, 20, -3, g), (3, -6, 18, -6.5, g)], copse + [(-21, -1.5, 1.6, g), (-18.8, -1.8, 1.3, g)], lambda at: [])


NAMES = ["windmill", "bridge", "punt", "gate", "signpost", "stile", "haystack", "scarecrow", "cow_island", "cottage_far", "stone_0", "stone_1", "stone_2", "hill_far_0", "hill_far_1"]
for name in wanted(*NAMES): globals()[name](name)
