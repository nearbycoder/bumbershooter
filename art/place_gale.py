"""Gale Point: a crooked pier with a tea-room, beach huts on stilts, a ferry that gave up, and everything the storm has not taken yet."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from place_kit import *

TIMBER, TIMBER_WET, WHITE, SEA, PLUM, PINK = hexc("A98674"), hexc("6E5560"), hexc("FFF1DE"), hexc("3E9C92"), hexc("6A4A78"), hexc("F58FA0")
KELP = ("3E4A3C", "6E7A3A", "B5A64A")


def shell(sheet_, gap=.02, dark=.2):
    """Gives a one-sided sheet a back, so cloth can be seen from behind."""
    o = copy(sheet_); o.data.flip_normals(); paint_fn(o, lambda co, n, c: mix(c, COOL, dark))
    for v in o.data.vertices: v.co += v.normal * gap
    return [sheet_, o]


def grid(f, nu, nv, color):
    """Sheet from f(u, v) -> point, color(i, j) -> rgb per cell so stripes stay crisp. Faces along du x dv."""
    P = [[Vector(f(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]; o = mesh([p for r in P for p in r], [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for j in range(nv) for i in range(nu)], WHITE); at = o.data.color_attributes["Col"]
    for p in o.data.polygons:
        c = color(p.index % nu, p.index // nu)
        for li in p.loop_indices: at.data[li].color_srgb = (*c, 1)
    return o


def weed(points, n, size=.5):
    """Kelp hanging off things at the tide line: long curled straps, a few to each point."""
    t = [hexc(c) for c in KELP]; out = []
    for i in range(int(n * 1.3)): p, nn = points[i % len(points)]; nn = Vector(nn); p = Vector(p) + Vector((uni(-.12, .12), uni(-.12, .12), uni(-.08, .16))) * min(1, size * 2); out.append(dab(p, Vector((uni(-.3, .3), uni(-.3, .3), -1)) + nn * uni(.15, .5), nn, size * uni(.6, 1.4), ramp(t, rnd() * .6), ramp(t, .4 + rnd() * .6), nn + UP * .4, width=uni(.16, .24), curl=.16, both=False))
    return dabs(out)


def lifebelt(at, r=.36, yaw=0, tilt=0):
    n = 12; o = tube([(r * math.cos(2 * math.pi * i / n), 0, r * math.sin(2 * math.pi * i / n)) for i in range(n)], r * .26, WHITE, 6, closed=True); paint_fn(o, lambda co, nn, c: None); at_ = o.data.color_attributes["Col"]
    for p in o.data.polygons:
        if (p.index // 6) % 3 == 0:
            for li in p.loop_indices: at_.data[li].color_srgb = (*CORAL, 1)
    return xform(o, at, (tilt, 0, yaw))


def gull(at, yaw=0, s=1.0):
    """A far-away gull: two lumps and a beak."""
    return xform([ball((0, .03, .13), (.1, .17, .1), color=WHITE, sub=1), ball((0, .09, .16), (.105, .16, .07), color=hexc("9AA6C0"), sub=1), ball((0, -.11, .24), (.07, .075, .07), color=WHITE, sub=1), lathe([(.028, 0), (0, .11)], (0, -.16, .235), (95, 0, 0), MUSTARD, 4)], at, (0, 0, yaw), s)


def starfish(r=.17):
    return vmesh([Vector(((r if i % 2 == 0 else r * .44) * math.cos(i * math.pi / 5), (r if i % 2 == 0 else r * .44) * math.sin(i * math.pi / 5), .012)) for i in range(10)] + [Vector((0, 0, r * .3))], [(i, (i + 1) % 10, 10) for i in range(10)], [CORAL] * 10 + [hexc("FFB08A")])


# ---- pier ----------------------------------------------------------------------------------------------------------------
def pier(name):
    """Runs along X: the shore end at -20, the tea-room at +20. Its long side faces -Y."""
    start(name); body, glow, flag = [], [], []; W = 1.65
    cy = lambda x: .9 * math.sin(x * .17 + .6) + .25 * math.sin(x * .61); cz = lambda x: 2.75 + .22 * math.sin(x * .5 + 1) + .02 * x - 1.0 * math.exp(-((x + 5.2) / 1.9) ** 2); bents = [-20 + 2.85 * i for i in range(13)]
    for k, x in enumerate(bents):
        y, z = cy(x), cz(x); lean = uni(-.18, .18); wet = mix(TIMBER_WET, TIMBER, .25)
        for s in (-1, 1): q = y + s * (W - .15); body.append(tube([(x + lean, q + s * .42, -.65), (x + lean * .5, q + s * .2, z * .5), (x, q, z + (.1 if k % 3 else .55))], .17, vary(wet, .04), 6)); body.append(weed([((x + lean * .8, q + s * .33, .85), (0, -1, .1)), ((x + lean * .8, q + s * .33, .7), (.8 * s, .4, .1))], 5, .7))
        body += [beam((x, y - W - .25, z - .26), (x, y + W + .25, z - .22), .22, .22, vary(TIMBER, .05)), beam((x + lean, y - W - .2, .55), (x, y + W, z - .4), .14, .09, vary(TIMBER, .05), up=(1, 0, 0))]
        if k % 2: body.append(beam((x + lean - .1, y + W + .2, .55), (x - .1, y - W, z - .4), .14, .09, vary(TIMBER, .05), up=(1, 0, 0)))
        if k and k != 5 and k % 2 == 0: p = bents[k - 1]; body.append(beam((p, cy(p) - W + .05, .7), (x, y - W + .05, z - .5), .13, .08, vary(TIMBER, .05), up=(0, -1, 0)))
    for a, b in zip(bents, bents[1:]):
        for s in (-1, 0, 1): body.append(beam((a, cy(a) + s * (W - .4), cz(a) - .12), (b, cy(b) + s * (W - .4), cz(b) - .12), .1, .16, vary(TIMBER_WET, .04), ends=False))
    x = -20.2; lost = {14, 25, 26, 27, 30, 33, 34, 47, 58, 59}; i = 0
    while x < 14.6:
        if i not in lost:
            tired = 24 <= i <= 35; y = cy(x); slope = math.degrees(math.atan(cy(x + .1) * 10 - y * 10)); c = vary(mix(hexc("C7A48C"), hexc("E6CBA8"), rnd() ** 2), .04); body.append(xform(box((0, 0, 0), (.4, 2 * W + uni(-.15, .3), .09), color=c, bevel=0), (x + .22, y + uni(-.08, .08), cz(x + .22) + uni(-.015, .02)), (uni(-9, 9) if tired else uni(-1, 1), 0 if not tired else uni(-8, 8), slope + uni(-2.5, 2.5) * (3 if tired else 1))))
        x += .462; i += 1
    body += [beam((-5.9, cy(-5.5) - W + .2, 1.75), (-5.2, cy(-5.5) - W - .35, .2), .36, .08, hexc("C7A48C"), up=(1, -1, 0)), beam((-3.6, cy(-3.6) + .4, 2.3), (-4.3, cy(-3.6) - .2, .4), .36, .08, hexc("D9BB98"), up=(1, -1, 0))]
    posts = [-19.6 + 1.43 * j for j in range(24)]
    for s in (-1, 1):
        gone = {10, 11} if s < 0 else {3, 11, 12, 17}; P = {j: (Vector((x, cy(x) + s * W, cz(x))), Vector((x + uni(-.05, .05), cy(x) + s * (W + uni(0, .1)), cz(x) + 1.02))) for j, x in enumerate(posts) if j not in gone}
        for j, (a, b) in P.items():
            body.append(beam(a, b, .11, .11, vary(WHITE, .03), ends=False))
            if j + 1 in P: body.append(beam(b, P[j + 1][1], .13, .09, vary(WHITE, .03), ends=False)); body.append(beam(a.lerp(b, .5), P[j + 1][0].lerp(P[j + 1][1], .5), .08, .05, vary(mix(WHITE, TIMBER, .25), .03), up=(0, -1, 0), ends=False))
    body.append(beam((-6.6, cy(-6.6) - W, 3.0), (-5.6, cy(-5.6) - W - .4, 2.2), .12, .08, WHITE))
    lamps = [-16.8, -9.7, -1.1, 6.1, 13.2]; heads = []
    for j, x in enumerate(lamps): s = -1; r = uni(-.16, .16); b = Vector((x, cy(x) + s * (W + .12), cz(x) - .2)); t = b + Vector((r, 0, 2.9)); heads.append(t); body += [tube([b, b.lerp(t, .5), t], .06, hexc("3F6F78"), 6, radii=[.09, .06, .05]), lathe([(.12, 0), (.16, .05), (.1, .1)], t - UP * .02, color=hexc("3F6F78"), seg=8), lathe([(.2, .4), (.12, .5), (.03, .62)], t, color=hexc("3F6F78"), seg=8)]; glow.append(ball(t + UP * .25, (.18, .18, .19), color=hexc("FFDC8E"), sub=1))
    for a, b in zip(heads, heads[1:] + [Vector((15.2, -1.3, 7.2))]):
        L = [a.lerp(b, t) + UP * (-1.0 * math.sin(math.pi * t) * (1 if t < 1 else 0)) for t in (i / 10 for i in range(11))]; body.append(tube(L, .014, INK, 3))
        for q in L[1:-1:1]: glow.append(lathe([(0, -.15), (.06, -.07), (.03, .0), (0, .01)], q, seg=5, color=[hexc("FFE39A"), hexc("FFB48A"), hexc("FF9DB0")][int(q.x * 7) % 3], caps=False))
    # entrance arch at the shore end
    x = -19.4; y = cy(x); z = cz(x)
    for s in (-1, 1): body += [box((x, y + s * (W + .05), z + 1.35), (.34, .34, 2.9), (0, 0, 3), vary(SEA, .03), .05, 1), ball((x, y + s * (W + .05), z + 2.95), .22, color=MUSTARD, sub=1)]
    sign = [grid(lambda u, v: ((u - .5) * 3.7, 0, .35 * math.sin(math.pi * u) + (v - .5) * .78), 8, 1, lambda i, j: CORAL)] ; sign = shell(sign[0], .1, .1); sign += [letters("PI", .5, WHITE, (-.72, -.035, .22), (0, -5, 0)), letters("E", .5, WHITE, (.28, -.035, .3)), letters("R", .5, WHITE, (.95, -.04, .06), (0, 24, 0))]; body += xform(sign, (x, y, z + 2.75), (0, 0, -90))
    # tea-room: an eight-sided pavilion with a lit window in every wall
    c = Vector((17.6, cy(17) * .4, cz(16.5) - .05)); R = 2.75; tea = [lathe([(0, -.16), (R + .75, -.16), (R + .8, 0), (0, .02)], seg=8, color=hexc("D9BB98"), rot=(0, 0, 22.5), caps=False)]
    for k in range(8): a = math.pi / 8 + k * math.pi / 4; d = Vector((math.cos(a), math.sin(a), 0)); tea += [tube([d * (R + .55) - UP * (c.z + .65), d * (R + .3) - UP * .1], .19, TIMBER_WET, 6), beam(d * R, d * R + UP * 2.75, .26, .2, WHITE, up=d), beam(d * (R + .68), d * (R + .68) + UP * .95, .1, .1, WHITE)]; e = Vector((math.cos(a + math.pi / 4), math.sin(a + math.pi / 4), 0)); (k != 3) and tea.append(beam(d * (R + .68) + UP * .95, e * (R + .68) + UP * .95, .12, .09, WHITE)); tea.append(weed([(d * (R + .5) - UP * (c.z - .35), d)], 4, .55))
    ap = R * math.cos(math.pi / 8)
    for k in range(8):
        yaw = k * 45; q = math.radians(yaw - 90); d = Vector((math.cos(q), math.sin(q), 0)); wall = grid(lambda u, v: ((u - .5) * 2 * R * math.sin(math.pi / 8), 0, v * 2.75), 6, 1, lambda i, j: [hexc("7FC4BC"), hexc("E8F2DE")][i % 2]); tea.append(xform(wall, d * ap, (0, 0, yaw)))
        if k == 6: w, p = place(window(1.15, 2.1, cross=True, sill=False), d * (ap + .02) + UP * .05, yaw)
        else: w, p = place(window(1.15, 1.35), d * (ap + .02) + UP * .85, yaw)
        tea += w; glow.append(xform(p, c))
    roof = lambda z: 3.3 * max(0, 1 - (z - 2.65) / 2.6) ** .8 * (1 - .26 * math.sin((z - 2.65) / 2.6 * math.pi)); tea += [courses(roof, 2.62, 4.5, 6, 16, lambda i, k: vary(CORAL if (k // 2) % 2 else WHITE, .03), .1, spin=math.pi / 8), lathe([(R - .3, 2.8), (3.36, 2.63)], seg=16, rot=(0, 0, 22.5), color=hexc("E9C6B4"), caps=False), lathe([(.5, 5.1), (1.0, 5.06)], seg=8, color=hexc("E9C6B4"), caps=False), lathe([(.62, 4.45), (.58, 5.05), (.74, 5.08)], seg=8, color=WHITE, caps=False), courses(lambda z: .95 * max(0, 1 - (z - 5.05) / 1.1) ** .8, 5.05, 6.1, 3, 8, lambda i, k: vary(CORAL, .04), .06), lathe([(.05, 6.0), (.12, 6.2), (.04, 6.35), (.03, 7.5)], color=BRASS, seg=6)]
    for k in range(8): a = k * math.pi / 4; glow.append(xform(vmesh([Vector((.6 * math.cos(a + s * .25), .6 * math.sin(a + s * .25), z)) for s, z in ((-1, 4.6), (1, 4.6), (1, 4.95), (-1, 4.95))], [(0, 1, 2, 3)], [hexc("FFD27A")] * 4), c))
    board = [box((0, 0, 0), (1.9, .1, .62), (0, -4, 0), INK, .03, 1), letters("TEAS", .4, hexc("FFE39A"), (0, -.07, 0), (0, -4, 0))]; tea += xform(board, (0, -ap - .95, 2.95)) + [tube([(s * .7, -ap - .95, 3.2), (s * .7, -ap - .5, 3.55)], .02, IRON, 4) for s in (-1, 1)]
    body += xform(tea, c); body += gull(c + Vector((-.45, -.55, 5.02)), 20, 1.3) + gull((heads[1].x, heads[1].y, heads[1].z + .6), 60, 1.3) + gull((-12.6, cy(-12.6) + W, cz(-12.6) + 1.05), -30, 1.3)
    f = grid(lambda u, v: (u * 1.5, .16 * math.sin(u * 7) * u, -(v * .62 + .1 * u) * (1 - .25 * u)), 6, 2, lambda i, j: PINK if i % 2 else WHITE); f.data.flip_normals(); at = c + UP * 7.45
    done(name, {"body": body, "cloth_flag": xform(shell(f), at), "glow_window": glow}, origins={"cloth_flag": at}, budget=8500, strength=.14, tide=.9, dist=2.2)


# ---- beach huts ------------------------------------------------------------------------------------------------------------
def hut(name, a, b, roof_c, trim, style, lean):
    """A striped beach hut on stilts, door to -Y. The floor is 1.25 m above the water."""
    start(name); W, D, H, F = 2.2, 2.3, 2.0, 1.25; out, glow, extra = [], [], {}; nb = 9
    for sx in (-1, 1):
        for sy in (-1, 1): k = uni(.05, .25); out += [tube([(sx * (W / 2 - .12 + k), sy * (D / 2 - .15) + (0 if sy > 0 else -.35), -.6), (sx * (W / 2 - .15), sy * (D / 2 - .15) + (0 if sy > 0 else -.3), F)], .1, vary(TIMBER_WET, .05), 6), weed([((sx * (W / 2 - .06 + k * .5), sy * (D / 2 - .15) + (0 if sy > 0 else -.33), .6), (0, sy, 0))], 4, .55)]
    for y in (-D / 2 - .3, D / 2 - .1): out.append(beam((-W / 2 + .05, y, .35), (W / 2 - .1, y, F - .15), .1, .07, TIMBER, up=(0, -1, 0)))
    for i in range(7): out.append(box((0, -D / 2 - .52 + i * .46, F), (W + .34 + uni(-.1, .1), .44, .09), (0, 0, uni(-1, 1)), vary(hexc("D9BB98"), .04), 0))
    hw, hd = W / 2, D / 2
    top = {"gable": lambda x: H + 1.15 * (1 - abs(x) / hw), "barrel": lambda x: H + .75 * math.sqrt(max(0, 1 - (x / hw) ** 2)), "hip": lambda x: H, "shed": lambda x: H + .35 + .55 * x / hw}[style]
    def boards(n, width, hgt, place_, skip=lambda i: False):
        for i in range(n):
            if skip(i): continue
            x0, x1 = (i / n - .5) * width, ((i + 1) / n - .5) * width; c = vary([a, b][i % 2], .025); t = uni(0, .025); m = vmesh([(x0 + .008, -t, 0), (x1 - .008, -t, 0), (x1 - .008, -t, hgt(x1)), (x0 + .008, -t, hgt(x0)), (x0, .05, 0), (x1, .05, 0), (x1, .05, hgt(x1)), (x0, .05, hgt(x0))], [(0, 1, 2, 3), (4, 5, 6, 7)], [mix(c, COOL, .12)] * 2 + [c] * 2 + [mix(c, COOL, .6)] * 4); out.append(place_(m))
    boards(nb, W, top, lambda m: xform(m, (0, -hd, F))); boards(nb, W, lambda x: top(-x), lambda m: xform(m, (0, hd, F), (0, 0, 180))); boards(nb, D, lambda x: top(-hw + .02), lambda m: xform(m, (-hw, 0, F), (0, 0, -90))); boards(nb, D, lambda x: top(hw - .02), lambda m: xform(m, (hw, 0, F), (0, 0, 90)))
    for sx in (-1, 1):
        for sy in (-1, 1): out.append(beam((sx * hw, sy * hd, F), (sx * hw, sy * hd, F + (top(sx * hw * .98) if style != "hip" else H)), .13, .13, trim))
    e = .3                                                                                                                         # roofs
    if style == "gable":
        for s in (-1, 1):
            for i in range(5): p, q = i / 5, (i + 1) / 5; P = lambda t: Vector((s * (hw + e) * (1 - t), 0, F + H - .28 + 1.5 * t)); out.append(xform(box((0, 0, 0), ((P(p) - P(q)).length * 1.12, D + 2 * e + .15 + uni(-.06, .06), .08), color=vary(roof_c, .045), bevel=0), (P(p) + P(q)) / 2 + UP * .1, (0, s * math.degrees(math.atan2(1.5, hw + e)) + s * 4, 0)))
            for y in (-hd - e, hd + e): out.append(beam((s * (hw + e + .04), y, F + H - .32), (0, y, F + H + 1.3), .24, .08, trim, up=(0, -1, 0)))
            for i in range(5): t = (i + .5) / 5; out.append(cyl((s * (hw + e) * (1 - t), -hd - e - .05, F + H - .48 + 1.56 * t), .13, .05, (90, 0, 0), trim, 8, bevel=0))
        out.append(lathe([(.05, 0), (.09, .08), (.04, .18), (.1, .3), (0, .46)], (0, -hd - e, F + H + 1.35), seg=7, color=trim)); out += gull((0, .5, F + H + 1.3), 35, 1.35)
    elif style == "barrel":
        roof = grid(lambda u, v: ((hw + .24) * -math.cos(math.pi * u), (v - .5) * (D + .8), F + H - .12 + .98 * math.sin(math.pi * u)), 12, 5, lambda i, j: vary(roof_c, .035) if j % 2 else vary(mix(roof_c, WARM, .3), .03)); roof.data.flip_normals() if roof.data.polygons[30].normal.z < 0 else None; out += shell(roof, .1, .3)
        for y in (-hd - .42, hd + .42): out.append(tube([((hw + .26) * -math.cos(math.pi * i / 10), y, F + H - .12 + 1.0 * math.sin(math.pi * i / 10)) for i in range(11)], .085, trim, 5))
    elif style == "hip":
        r = lambda z: 1.95 * max(0, 1 - z / 2.3) ** 1.15 + .02; out += [xform(courses(r, 0, 2.2, 7, 4, lambda i, k: vary(mix(roof_c, WARM, .12 * (i % 2)), .04), .09, spin=math.pi / 4, jitter=.02), (0, 0, F + H - .12)), xform(lathe([(1.3, .1), (1.98, .01)], seg=4, rot=(0, 0, 45), color=hexc("8A6A90"), caps=False), (0, 0, F + H - .12)), lathe([(.04, 0), (.03, 1.0)], (0, 0, F + H + 2.0), seg=5, color=trim)]
        at = Vector((0, 0, F + H + 2.95)); fl = grid(lambda u, v: (u * .95, .1 * math.sin(u * 6) * u, -v * .42 * (1 - u * .85) - .05 * u), 5, 2, lambda i, j: MUSTARD if i % 2 else CORAL); fl.data.flip_normals(); extra["cloth_flag"] = (xform(shell(fl), at), at)
    else:
        for i in range(6): y = -hd - .35 + (D + .7) * (i + .5) / 6; out.append(xform(box((0, 0, 0), (W + .75, (D + .7) / 6 * .94, .09), color=vary(roof_c, .05), bevel=0), (0, y, F + H + .4 + uni(-.015, .02)), (0, -math.degrees(math.atan2(.55, hw)), uni(-1, 1))))
        out += [beam((-hw - .36, -hd - .38, F + H + .18), (hw + .36, -hd - .38, F + H + .72), .2, .08, trim, up=(0, -1, 0)), tube([(.7, .5, F + H + .5), (.7, .5, F + H + 1.45), (.95, .5, F + H + 1.6)], .1, IRON, 7), lathe([(.2, 0), (.04, .16)], (1.0, .5, F + H + 1.62), (0, 20, 0), IRON, 7)]
    f = -hd - .045                                                                                                                   # door, window, ladder
    dx, dw = (-.48, .82) if style == "shed" else (0, 1.0); leaf = {"gable": hexc("FFE3A8"), "barrel": CORAL, "hip": hexc("5FA8B0"), "shed": hexc("FFE9C6")}[style]; pale = mix(leaf, WARM, .35)
    n = 5; out += [box((dx + (i - 2) * dw / n, f + uni(-.012, .012), F + .86 + uni(-.015, .015)), (dw / n - .012, .07, 1.66), color=vary(leaf, .025), bevel=0) for i in range(n)] + [beam((dx + s * (dw / 2 + .05), f, F), (dx + s * (dw / 2 + .05), f, F + 1.78), .1, .11, trim, up=(0, -1, 0)) for s in (-1, 1)] + [beam((dx - dw / 2 - .12, f, F + 1.78), (dx + dw / 2 + .12, f, F + 1.78), .12, .13, trim, up=(0, -1, 0)), ball((dx + dw * .34, f - .07, F + .85), .05, color=BRASS, sub=1)]
    if style == "gable": out += [beam((-.4, f - .06, F + z), (.4, f - .06, F + z), .11, .04, CORAL, up=(0, -1, 0)) for z in (.35, 1.4)]
    elif style == "barrel": out += [beam((-.38, f - .05, F + .15), (.38, f - .05, F + .75), .1, .04, pale, up=(0, -1, 0)), beam((.38, f - .06, F + .15), (-.38, f - .06, F + .75), .1, .04, pale, up=(0, -1, 0)), xform(tube([(.15 * math.cos(a), 0, .15 * math.sin(a)) for a in (i * math.pi / 5 for i in range(10))], .035, BRASS, 5, closed=True), (0, f - .05, F + 1.25))]; glow.append(cyl((0, f - .04, F + 1.25), .15, .02, (90, 0, 0), hexc("FFD27A"), 10, bevel=0))
    elif style == "hip": out += [box((0, f - .045, F + .88), (1.0, .05, .07), color=trim, bevel=0)] + [letters("3", .42, WHITE, (0, f - .06, F + 1.32))]
    else: out += [beam((dx - .34, f - .06, F + z), (dx + .34, f - .06, F + z), .1, .04, CORAL, up=(0, -1, 0)) for z in (.4, 1.35)] + [xform(starfish(), (dx, f - .05, F + .88), (90, 0, 8), 1.1)]
    if style in ("shed", "gable"): w, p = place(window(.62, .72, arch=False) if style == "shed" else window(.5, .5, sill=False), (.5 if style == "shed" else 0, f + .02, F + (.95 if style == "shed" else 2.1))); out += w; glow.append(p)
    else: w, p = place(window(.66, .72, arch=True), (hw + .03, 0, F + .9), 90); out += w; glow.append(p)
    lx = {"gable": .0, "barrel": .35, "hip": -.3, "shed": -.48}[style]
    for s in (-1, 1): out.append(beam((lx + s * .3, -hd - 1.65, -.5), (lx + s * .27, -hd - .7, F + .05), .13, .07, vary(TIMBER, .04), up=(1, 0, 0)))
    for i in range(5): t = .16 + i * .19; out.append(box((lx, -hd - 1.65 + .95 * t, -.5 + 1.75 * t), (.62, .24, .06), (0, uni(-3, 3), 0), vary(hexc("D9BB98"), .04), 0))
    if style == "gable": out += [lathe([(.13, 0), (.17, .26), (.18, .27)], (-.78, -hd - .5, F + .05), seg=9, color=CORAL), tube([(-.95, -hd - .5, F + .3), (-.78, -hd - .52, F + .46), (-.61, -hd - .5, F + .3)], .014, WHITE, 4, steps=2), beam((-.72, -hd - .46, F + .2), (-.6, -hd - .5, F + .72), .04, .03, MUSTARD)]
    if style == "barrel": out += [lifebelt((-.7, f - .1, F + 1.2), .28), xform(lathe([(.0, 0), (.16, .25), (.2, 1.0), (.13, 1.7), (0, 1.95)], seg=10, color=MUSTARD), (1.02, f - .28, F + .05), (8, 0, 0), (1, .28, 1))]
    if style == "shed": out += [beam((.95, f - .1, F + .05), (1.25, f + .02, F + 2.3), .05, .05, WOOD_PALE), box((1.28, f + .03, F + 2.45), (.17, .04, .5), (0, 7, 0), CORAL, .015, 1), ball((.5, f - .15, F + .3), (.17, .17, .22), color=hexc("F2B233"), sub=2)]
    tilt = lambda o: xform(o, rot=(0, lean, 0)); tilt(out); tilt(glow); parts, org = {"body": out, "glow_window": glow}, {}
    r = Euler((0, math.radians(lean), 0)).to_matrix()
    for k, (p, at) in extra.items(): tilt(p); parts[k] = p; org[k] = r @ at
    done(name, parts, origins=org, budget=2300, tide=.5, dist=1.2)


def hut_0(n): hut(n, hexc("FF7C69"), WHITE, hexc("3F7F8C"), WHITE, "gable", 2.5)
def hut_1(n): hut(n, SEA, hexc("EAF3DC"), hexc("F2B85A"), WHITE, "barrel", -3)
def hut_2(n): hut(n, MUSTARD, hexc("FFF4DA"), PLUM, hexc("F7D9C0"), "hip", 1.5)
def hut_3(n): hut(n, hexc("8E7BC0"), hexc("F6D6DA"), CORAL, hexc("FFF1DE"), "shed", -4)


# ---- ferry -----------------------------------------------------------------------------------------------------------------
def ferry(name):
    """The good ship PROMPT, on her side since the first week. Broadside to -Y, bow to -X, rolled towards you."""
    start(name); out, glow = [], []; navy, cream, red = hexc("34507E"), hexc("FFEBCB"), hexc("D9574A"); n = 16
    def sec(t):                                                                                                                     # t 0 bow .. 1 stern: (x, half beam at deck, at keel, keel z, deck z)
        b = 3.1 * min(1, math.sin(min(1, t * 1.9) * math.pi / 2) ** .75) * (1 if t < .8 else 1 - ((t - .8) / .2) ** 2 * .3); return -11 + 22 * t, b, b * (.25 + .55 * min(1, t * 2.2)), -1.6 + 1.1 * max(0, .16 - t) / .16 + (.7 * ((t - .82) / .18) ** 2 if t > .82 else 0), 2.5 + 1.3 * (1 - t) ** 3 + .5 * max(0, t - .6)
    bands = ((0, 0, red), (.06, .55, red), (.3, .9, red), (.42, .97, red), (.44, 1.0, cream), (.52, 1.02, cream), (.54, 1.03, navy), (.8, 1.02, navy), (1.0, 1.0, navy), (1.0, 1.06, cream), (1.07, 1.06, cream), (1.07, .95, cream), (.99, .94, hexc("C79A72"))); vs, cs, fs = [], [], []; k = len(bands)
    for i in range(n + 1):
        x, b, kb, z0, z1 = sec(i / n); rake = lambda h: -1.1 * max(0, .2 - i / n) / .2 * h
        for h, w, c in bands: half = kb + (b - kb) * min(1, h * 1.5) ** .8 if h else 0; vs.append((x + rake(h), -max(.0, half * w), z0 + (z1 - z0) * h)); cs.append(c)
    for i in range(n):
        for j in range(k - 1): a = i * k + j; fs.append((a + k, a + k + 1, a + 1, a))
    stern = [n * k + j for j in range(k - 2)]; fs.append(tuple(stern)); half = vmesh(vs, fs, cs); hull = [half, move(copy(half), scale=(1, -1, 1))]
    deck = []
    for i in range(n): a, b = sec(i / n), sec((i + 1) / n); za, zb = a[4] - .02, b[4] - .02; ra = -1.1 * max(0, .2 - i / n) / .2; rb = -1.1 * max(0, .2 - (i + 1) / n) / .2; deck.append(((a[0] + ra, a[1] * .96, za), (b[0] + rb, b[1] * .96, zb)))
    V, F, C = [], [], []
    for i, (p, q) in enumerate(deck):
        c = hexc("D9AE82") if i % 2 else hexc("CC9C72"); b = len(V); V += [(p[0], -p[1], p[2]), (q[0], -q[1], q[2]), (q[0], q[1], q[2]), (p[0], p[1], p[2])]; C += [c] * 4; F.append((b, b + 1, b + 2, b + 3))
    out += hull + [vmesh(V, F, C)]
    rust = []
    def port(x, side, z, r=.3):
        t = (x + 11) / 22; _, b, kb, z0, z1 = sec(t); h = (z - z0) / (z1 - z0); y = (kb + (b - kb) * min(1, h * 1.5) ** .8) * 1.02; out.append(xform(tube([(r * math.cos(a), 0, r * math.sin(a)) for a in (i * math.pi / 5 for i in range(10))], .07, BRASS, 5, closed=True), (x, side * (y + .02), z))); p = cyl((0, 0, 0), r, .05, (90, 0, 0), hexc("FFD27A"), 10, bevel=0); rust.extend((x + uni(-.3, .3), side, z - r * .8, uni(.5, 1.2)) for _ in range(2)); glow.append(xform(p, (x, side * (y + .01) + (.0 if side < 0 else .05), z)))
    for i in range(8): (i > 0 and port(-6.6 + i * 1.95, -1, 1.5)); (i % 2 == 0) and port(-6.6 + i * 1.95, 1, 1.5)
    skin = BVHTree.FromPolygons([v.co.copy() for v in half.data.vertices], [tuple(p.vertices) for p in half.data.polygons]); tears = []
    for x, side, z, L in rust + [(-10.2, -1, 1.95, 1.2), (-9.65, -1, 1.85, .8), (8.6, -1, 2.0, 1.4), (9.1, -1, 2.1, 1.0), (4.1, -1, 2.0, 1.1)]:     # rust weeping down the plates
        P = [(x + dx, skin.ray_cast(Vector((x + dx, -20, z - dz)), Vector((0, 1, 0)))[0], z - dz) for dx, dz in ((-.08, 0), (.08, 0), (.05, L * .5), (.0, L), (-.05, L * .5))]
        if all(q[1] for q in P): V = [Vector((a, (q.y - .025) * -side, c)) for a, q, c in P]; tears.append(vmesh(V, [(4, 3, 2), (4, 2, 1, 0)] if side < 0 else [(2, 3, 4), (0, 1, 2, 4)], [hexc("8E4A38"), hexc("8E4A38"), hexc("A8553A"), hexc("7A5360"), hexc("A8553A")]))
    out += tears
    # deckhouse, wheelhouse, funnel
    z = 2.62; house = [box((1.2, 0, z + 1.05), (11.4, 4.0, 2.1), color=cream, bevel=.35, seg=2), box((1.2, 0, z + 2.15), (12.1, 4.7, .16), color=hexc("5FA893"), bevel=.06, seg=1), box((-2.2, 0, z + 3.05), (3.5, 3.2, 1.75), (0, 0, 0), cream, .28, 2, (.92, .95)), box((-2.2, 0, z + 3.98), (4.1, 3.7, .18), color=CORAL, bevel=.06, seg=1)]
    for i in range(7):
        for s in (-1, 1): w, p = place(window(.86, .95, arch=False, sill=False, cross=False, frame=hexc("5FA893")), (-3.6 + i * 1.6, s * 2.0, z + .7), 0 if s < 0 else 180); house += w; glow.append(p)
    for i in range(3):
        for s in (-1, 1): w, p = place(window(.8, .75, arch=False, sill=False, cross=False, frame=hexc("5FA893")), (-3.25 + i * 1.05, s * 1.56, z + 2.75), 0 if s < 0 else 180, 2); house += w; glow.append(p)
    for y in (-.95, 0, .95): w, p = place(window(.75, .75, arch=False, sill=False, cross=False, frame=hexc("5FA893")), (-3.9, y, z + 2.75), -90, 3); house += w; glow.append(p)
    fun = lathe([(1.0, 0), (.95, .9), (.93, 1.0), (.92, 1.6), (.91, 1.7), (.88, 2.5), (1.0, 2.55), (1.0, 2.75), (.8, 2.75), (.75, 2.2)], seg=16, color=MUSTARD, caps=False, colors=[MUSTARD, MUSTARD, WHITE, WHITE, MUSTARD, INK, INK, INK, INK]); house += xform([fun, tube([(.0, -1.02, 1.75), (0, -1.1, 2.2), (0, -1.0, 2.9)], .07, BRASS, 5)], (2.6, 0, z + 2.2), (0, 9, 0), (1.15, .85, 1)); ink = hexc("FFB03A")
    for x, s in ((5.6, .8), (.35, .65)): vent = [tube([(0, 0, 0), (0, 0, .7), (-.12, 0, 1.05), (-.42, 0, 1.15)], .2, cream, 8, steps=3, radii=[.2, .2, .26, .4]), lathe([(.36, 0), (.02, -.1)], (-.43, 0, 1.15), (0, -90, 0), CORAL, 8, caps=False)]; twin = [copy(o) for o in vent]; house += xform(vent, (x, -1.1, z + 2.2), (0, 0, 20), s * 1.3) + xform(twin, (x + .1, 1.1, z + 2.2), (0, 0, -15), s)
    for x in (-.9, 2.4, 5.4): house.append(lifebelt((x + .22, -2.42, z + 2.62), .4))
    for x0, x1 in ((-4.6, 7.0),):                                                                                                  # boat-deck rail
        for s in (-1, 1): m = 9; house += [beam((x0 + (x1 - x0) * i / m, s * 2.25, z + 2.2), (x0 + (x1 - x0) * i / m, s * 2.28, z + 2.95), .06, .06, WHITE) for i in range(m + 1)] + [beam((x0 + (x1 - x0) * i / m, s * 2.28, z + 2.95), (x0 + (x1 - x0) * (i + 1) / m, s * 2.28, z + 2.95), .08, .05, WHITE) for i in range(m)]
    boat = ball((0, 0, 0), (1.25, .5, .42), color=WHITE, sub=2); stain(boat, lambda co: co.z - .12, CORAL); boat2 = copy(boat); house += [xform(boat, (4.4, 1.6, z + 2.75)), xform(boat2, (4.5, -1.55, z + 2.75), (6, 0, 2))]
    mast = [tube([(0, 0, 0), (.1, 0, 3.2), (.3, 0, 5.6)], .09, WOOD, 6, radii=[.13, .1, .05]), beam((-.7, 0, 3.6), (.95, 0, 3.5), .08, .08, WOOD)]; out += xform(mast, (-6.6, 0, 2.9)) + [tube([(-6.3, 0, 8.4), (-8.6, 0, 6.2), (-11.6, 0, 4.1)], .025, INK, 3), tube([(-6.3, 0, 8.4), (-5.0, 0, 7.3), (-3.6, 0, 6.8)], .025, INK, 3)]
    out += house + [box((-8.2, 0, 3.25), (1.5, 1.5, .5), color=hexc("8A5A4C"), bevel=.08, seg=1), box((8.6, 0, 3.0), (2.0, 2.6, .5), color=hexc("8A5A4C"), bevel=.08, seg=1)]
    for s in (-1, 1): m = 6; pts = [sec(i / 22) for i in range(0, 7)]; P = [Vector((p[0] - 1.1 * max(0, .2 - i / 22) / .2, s * p[1] * .97, p[4] + .06)) for i, p in enumerate(pts)]; out += [beam(p, p + UP * .7, .06, .06, WHITE) for p in P] + [beam(p + UP * .7, q + UP * .7, .08, .05, WHITE) for p, q in zip(P, P[1:])]
    nm = drape(letters("PROMPT", .66, cream, (-7.2, 0, 2.15), (0, 2, 0)), hull[0], .05); out.append(nm)
    at = lambda x, z: skin.ray_cast(Vector((x, -20, z)), Vector((0, 1, 0)))[0].y; lean = math.degrees(math.atan2(at(-9.9, 1.8) - at(-9.9, 2.5), .7)); turn = math.degrees(math.atan2(at(-9.5, 2.1) - at(-10.3, 2.1), .8))   # the anchor lies flat on the bow
    anchor_ = [tube([(0, 0, .75), (0, 0, -.35)], .06, IRON, 5), tube([(-.42, 0, 0), (-.28, 0, -.3), (0, 0, -.42), (.28, 0, -.3), (.42, 0, 0)], .06, IRON, 5), beam((-.25, 0, .55), (.25, 0, .55), .07, .07, IRON)]; out += xform(anchor_, (-9.9, at(-9.9, 2.1) - .07, 2.1), (lean, 0, turn))
    out += gull((2.4, -.2, 7.62), 40, 1.6) + gull((-2.9, -1.2, 6.7), -20, 1.5) + gull((-1.4, -1.5, 6.7), 30, 1.5) + gull((6.2, -2.28, 5.6), 10, 1.5) + [lathe([(.3, 0), (.62, .08), (.7, .28), (.5, .22), (0, .12)], (2.75, 0, 7.55), seg=9, color=hexc("B98A52"), caps=False)]
    r = lambda p: xform(p, (0, 0, .35), (11, 4.5, 0)); r(out); r(glow); out += [weed([(h[0], h[1]) for h in (tree.ray_cast(Vector((-8.5 + i * 1.25, -20, uni(.45, 1.0))), Vector((0, 1, 0))) for tree in [BVHTree.FromPolygons([v.co.copy() for v in hull[0].data.vertices], [tuple(p.vertices) for p in hull[0].data.polygons])] for i in range(15)) if h[0]], 50, .8)]
    for x, y, s, sd in ((-7.6, -3.4, 1.1, 3), (-2.4, -4.0, .8, 8), (6.5, -3.9, 1.3, 14)): out.append(rock((x, y, -.15), (s * 1.3, s, s * .7), hexc("6F6688"), sd, 220, moss=hexc("7A8A4A")))
    done(name, {"body": out, "glow_window": glow}, budget=8000, strength=.15, tide=.6, dist=3)


# ---- the sea's furniture -------------------------------------------------------------------------------------------------------
def windsock(name):
    """The sock blows towards +X and hangs on a swivel at the top of the pole."""
    start(name); at = Vector((.0, 0, 5.05)); out = [tube([(-.35, 0, -.6), (-.16, 0, 2.2), (-.02, 0, 4.9), (0, 0, 5.3)], 1, WHITE, 8, radii=[.14, .1, .075, .06], steps=3), lathe([(.5, -.6), (.46, .1), (.3, .28), (.12, .34)], (-.32, 0, 0), seg=9, color=hexc("9A8C9C")), ball((0, 0, 5.38), .13, color=BRASS, sub=2)]
    stain(out[0], lambda co: -math.sin((co.z + .25) * 2.9), CORAL)
    for a in (.6, 2.7, 4.6): out.append(tube([(-.32 + 1.1 * math.cos(a), 1.1 * math.sin(a), -.3), (-.1, 0, 3.1)], .018, INK, 3)); out.append(beam((-.32 + 1.1 * math.cos(a), 1.1 * math.sin(a), -.6), (-.32 + 1.18 * math.cos(a), 1.18 * math.sin(a), .25), .09, .09, WOOD))
    n, m = 14, 12; P = lambda t: Vector((.22 + 3.3 * t, .12 * math.sin(t * 6), -.15 * t - .75 * t * t + .1 * math.sin(t * 9))); rad = lambda t: (.56 - .27 * t) * (1 + .06 * math.sin(t * 22))
    def skin(u, v): a = 2 * math.pi * v; c = P(u); q = Vector((1, 0, -.15 - 1.5 * u)).normalized(); up = Vector((0, 1, 0)).cross(q).normalized() * -1; return c + (up * math.cos(a) + Vector((0, 1, 0)) * math.sin(a)) * rad(u)
    s = grid(skin, m, n, lambda i, j: WHITE if (i // 2) % 2 else CORAL); mod(s, 'WELD', merge_threshold=.001); s.data.update()
    if s.data.polygons[0].normal.dot(s.data.polygons[0].center - P(.04)) < 0: s.data.flip_normals()
    sock = shell(s, .02, .3); sock.append(tube([skin(0, i / 12) for i in range(12)], .035, BRASS, 5, closed=True)); sock += [tube([(0, 0, 0), skin(0, k)], .018, INK, 4) for k in (0, .25, .5, .75)]
    done(name, {"body": out, "sock": xform(sock, at)}, origins={"sock": at}, budget=1400, tide=.4)


def windbreak(name):
    start(name); out, X = [], (-2.3, -.8, .75, 2.25); H = 1.45; tip = [Vector((x + uni(-.08, .08), uni(-.06, .06), H + uni(-.05, .12))) for x in X]
    for x, t in zip(X, tip): out += [beam((x, 0, -.6), t, .08, .08, WOOD_PALE, bevel=.015), ball(t, .065, color=CORAL, sub=1)]
    def f(u, v): i = min(2, int(u * 3)); t = u * 3 - i; a = Vector((X[i], 0, 0)).lerp(Vector((X[i + 1], 0, 0)), t); b = tip[i].lerp(tip[i + 1], t); p = a.lerp(b, v * .86 + .06) + UP * (-.14 * math.sin(math.pi * t) * v); p.y += -.34 * math.sin(math.pi * t) * (.4 + .6 * math.sin(math.pi * v)) ; return p
    cols = [CORAL, WHITE, MUSTARD, WHITE, SEA, WHITE]; c = grid(f, 18, 5, lambda i, j: cols[i % 6]); out += [tube([tip[0] - UP * .1, (-3.0, -.3, .5), (-3.5, -.4, -.4)], .012, INK, 3), tube([tip[-1] - UP * .1, (2.9, -.3, .4), (3.3, -.4, -.4)], .012, INK, 3)]
    done(name, {"body": out, "cloth": shell(c, .02)}, origins={"cloth": (0, 0, H)}, budget=700, tide=.25)


def deckchair(name):
    """Still hoping."""
    start(name); w = .38; out = []
    for s in (-1, 1): out += [beam((s * w, -.62, -.42), (s * w, .62, 1.12), .07, .05, WOOD_PALE, up=(1, 0, 0), bevel=.012), beam((s * (w - .07), .62, -.42), (s * (w - .07), -.42, .5), .07, .05, WOOD, up=(1, 0, 0), bevel=.012), beam((s * (w + .04), -.4, .46), (s * (w + .04), .38, .6), .08, .04, WOOD_PALE, bevel=.01)]
    out += [beam((-w - .05, .6, 1.1), (w + .05, .6, 1.1), .07, .07, WOOD_PALE, bevel=.015), beam((-w - .02, -.43, .5), (w + .02, -.43, .5), .07, .07, WOOD, bevel=.015), beam((-w, -.58, -.36), (w, -.58, -.36), .06, .05, WOOD), beam((-w, .56, -.36), (w, .56, -.36), .06, .05, WOOD)]
    L = spline([(0, .6, 1.13), (0, .33, .72), (0, .1, .25), (0, -.15, .12), (0, -.44, .53)], 12); cols = [SEA, WHITE, SEA, WHITE, CORAL, WHITE, SEA, WHITE, SEA]; c = grid(lambda u, v: L[round(v * 12)] + Vector(((u - .5) * .66, 0, -.02 * math.sin(math.pi * u))), 9, 12, lambda i, j: cols[i])
    if c.data.polygons[40].normal.y > 0: c.data.flip_normals()
    bucket = [lathe([(.1, 0), (.14, .22), (.15, .23)], seg=9, color=MUSTARD), tube([(-.14, 0, .22), (0, -.02, .36), (.14, 0, .22)], .012, WHITE, 4, steps=2)]; out += xform(bucket, (.68, -.3, -.06), (8, -10, 0)); out += [rock((.68, -.28, -.2), (.28, .24, .18), hexc("8C7F9C"), 5, 90)]
    done(name, {"body": out, "cloth": shell(c, .015)}, origins={"cloth": (0, .6, 1.12)}, budget=900, tide=.2)


def buoy(name):
    start(name); out = [lathe([(.0, -.7), (.5, -.62), (.95, -.2), (1.05, .12), (1.0, .3), (.9, .4), (.3, .46), (0, .47)], seg=16, color=CORAL, caps=False, colors=[hexc("7A3F50"), hexc("7A3F50"), CORAL, WHITE, CORAL, CORAL, CORAL]), tube([(1.05 * math.cos(a), 1.05 * math.sin(a), .1) for a in (i * math.pi / 8 for i in range(16))], .09, hexc("E8CF9A"), 6, closed=True)]
    cage = lambda t, a: Vector(((.72 - .46 * t) * math.cos(a), (.72 - .46 * t) * math.sin(a), .4 + 1.75 * t))
    for i in range(4): a = math.pi / 4 + i * math.pi / 2; out.append(tube([cage(0, a), cage(1, a)], .05, WHITE, 5))
    for t in (.36, .7): out.append(tube([cage(t, i * math.pi / 4) for i in range(8)], .035, CORAL, 5, closed=True))
    out += [lathe([(.34, 2.1), (.36, 2.2), (.18, 2.24)], seg=10, color=CORAL), lathe([(.27, 0), (.22, .12), (.16, .3), (.06, .38)], (0, 0, 1.08), seg=10, color=BRASS), lathe([(.2, 2.66), (.26, 2.7), (.05, 2.88), (.05, 2.98)], seg=8, color=CORAL), ball((0, 0, 1.06), .06, color=IRON, sub=1)]; lamp = [lathe([(.14, 2.24), (.21, 2.4), (.19, 2.6), (.12, 2.68)], seg=10, color=hexc("FFD25E"))]
    out.append(weed([((1.02 * math.cos(a), 1.02 * math.sin(a), .12), (math.cos(a), math.sin(a), 0)) for a in (-2.0, -1.2, .4, 2.2)], 22, .5)); tilt = lambda o: xform(o, rot=(7, 9, 0)); tilt(out); tilt(lamp); r = Euler((math.radians(7), math.radians(9), 0)).to_matrix() @ Vector((0, 0, 2.45))
    done(name, {"body": out + gull((-.62, -.52, .5), 70, 1.3), "lamp": lamp}, origins={"lamp": r}, budget=1300, tide=.35, ao=.65)


def rock_0(name):
    """A stack with a lean, weeds round its knees."""
    start(name); c = hexc("6F6688"); R = [rock((0, 0, .75), (.95, .8, 1.55), c, 31, 520, chops=7), rock((.85, -.3, .15), (.7, .6, .65), hexc("7D7396"), 34, 220), rock((-.8, -.35, .0), (.6, .5, .5), hexc("655D80"), 37, 220)]; gull_ = gull((.1, 0, 2.02), 25, 1.6); bend(R, lambda co: co + Vector((.12 * max(0, co.z), 0, 0)))
    for o in R: stain(o, lambda co: co.z - .3 - .2 * noise.noise(co * 2.2), lambda co, q: mix(q, hexc("4F6A4A"), .75))
    done(name, {"body": R + xform(gull_, (.2, 0, .14)) + [weed(around(R, lambda: uni(.2, .5), 14), 44, .5)]}, budget=2200, tide=.2)


def rock_1(name):
    """Low tilted slabs, like a dropped pack of cards."""
    start(name); out = []
    for i, (x, y, s, t) in enumerate(((-1.1, .1, 1.0, 16), (-.1, -.15, 1.15, 12), (1.0, .1, .9, 20))): o = rock((0, 0, 0), (.95 * s, .62 * s, .26 * s), vary(hexc("7D7396"), .04), 41 + i, 220, chops=6); stain(o, lambda co: co.x * .5 + .12 * noise.noise(co * 3) + .05, lambda co, q: mix(q, hexc("56704C"), .7)); out.append(xform(o, (x, y, .22), (uni(-4, 4), -t, uni(-12, 12))))
    out.append(rock((.3, -.85, -.02), (.36, .3, .22), hexc("8E84A6"), 47, 140)); out.append(weed(around(list(out), lambda: uni(.08, .22), 16), 34, .4))
    out.append(xform(starfish(), on_top(out[:3], [(.2, -.3)])[0] + UP * .015, (22, -14, 20)))
    done(name, {"body": out}, budget=1500, tide=.15)


def rock_2(name):
    """Round-shouldered, barnacled, holding a rock pool."""
    start(name); o = rock((0, 0, .2), (1.35, 1.05, .85), hexc("776C90"), 52, 520, chops=8); stain(o, lambda co: co.z - .26 - .2 * noise.noise(co * 2.2), lambda co, q: mix(q, hexc("4F6A4A"), .75)); stain(o, lambda co: (Vector((co.x - .05, (co.y + .1) * 1.2, 0))).length - .52 - .1 * noise.noise(co * 3) if co.z > .6 else 1, lambda co, q: hexc("5FB8B0")); out = [o, rock((1.35, -.35, -.02), (.5, .42, .36), hexc("8E84A6"), 55, 220)]
    for at, n in around(o, lambda: uni(.35, .75), 20, start_=-2.7, sweep=2.2): q = n.to_track_quat('Z', 'Y').to_euler(); out.append(xform(lathe([(.06, -.01), (.035, .05), (.02, .04)], seg=5, color=hexc("F2E2D0")), at, [math.degrees(v) for v in q], uni(.7, 1.4)))
    out.append(weed(around(o, lambda: uni(.15, .42), 18), 40, .48)); done(name, {"body": out}, budget=2000, tide=.2)


def groyne(name):
    """Runs along X, tallest at -X, drowning at +X."""
    start(name); out = []; xs = [-5 + i * 1.12 for i in range(10)]; h = lambda x: 1.55 - .12 * (x + 5) + .12 * math.sin(x * 3)
    for i, x in enumerate(xs): t = uni(-.09, .09); out.append(xform(lathe([(.2, -.6), (.19, h(x) - .12), (.13, h(x)), (0, h(x) + .03)], seg=7, color=vary(TIMBER, .06), caps=False), (x, 0, 0), (math.degrees(t), math.degrees(uni(-.07, .07)), 0))); i % 3 == 1 and out.append(lathe([(.22, h(x) - .42), (.22, h(x) - .3)], (x, t * -1.5, 0), seg=7, color=IRON, caps=False))
    for a, b in zip(xs, xs[1:]):
        for k in range(4):
            z = -.3 + k * .34
            if z < h(b) - .25 and rnd() < .9: out.append(beam((a - .06, -.2, z + uni(-.04, .04)), (b + .06, -.2, z + uni(-.05, .05)), .29, .08, vary(mix(TIMBER, hexc("D9BB98"), .35 * k / 3 + .1), .05), up=(0, -1, 0)))
    out += [weed([((x, -.3, .5), (0, -1, 0)) for x in xs[:7]] + [((x + .5, -.28, .42), (0, -1, 0)) for x in xs[:7]], 52, .45)] + gull((xs[2], 0, h(xs[2]) + .0), 15, 1.3); done(name, {"body": out}, budget=1400, tide=.55)


def rope_posts(name):
    start(name); out = []; X = [(-2.6, 1.0, 4), (-.9, .9, -6), (.85, 1.05, 3), (2.6, .85, -5)]; tops = []
    for x, h, r in X: out += xform([wonk(lathe([(.15, -.6), (.14, h - .06), (.09, h), (0, h + .02)], seg=8, color=vary(TIMBER, .05), caps=False), .02), lathe([(.155, h - .34), (.155, h - .12)], seg=8, color=WHITE, caps=False)], (x, 0, 0), (0, r, 0)); tops.append(Vector((x + math.sin(math.radians(r)) * (h - .25), 0, h - .25)))
    for a, b in zip(tops, tops[1:]): out.append(tube([a, a.lerp(b, .25) - UP * .24, a.lerp(b, .5) - UP * .33, a.lerp(b, .75) - UP * .24, b], .038, hexc("E8C48C"), 5, steps=2))
    for t in tops: out.append(tube([t + Vector((.15 * math.cos(a), .15 * math.sin(a), 0)) for a in (i * math.pi / 3 for i in range(6))], .035, hexc("E8C48C"), 4, closed=True))
    out += [tube([tops[-1], tops[-1] + Vector((.28, -.1, -.35)), tops[-1] + Vector((.5, -.2, -.75))], .035, hexc("E8C48C"), 5, steps=2), weed([((x, -.15, .4), (0, -1, 0)) for x, _, _ in X], 14, .4)]; done(name, {"body": out}, budget=800, tide=.3)


def anchor(name):
    start(name); iron = hexc("55506E"); out = [tube([(0, 0, -.2), (0, 0, 1.0), (0, 0, 2.1)], .12, iron, 8, radii=[.17, .12, .1]), tube([(-.95, 0, .62), (-.82, 0, .18), (-.45, 0, -.15), (0, 0, -.26), (.45, 0, -.15), (.82, 0, .18), (.95, 0, .62)], .12, iron, 8, radii=[.07, .11, .14, .17, .14, .11, .07], steps=3), tube([(0, -.75, 1.75), (0, 0, 1.8), (0, .75, 1.75)], .085, WOOD, 7, radii=[.06, .1, .06]), tube([(.2 * math.cos(a), 0, 2.32 + .2 * math.sin(a)) for a in (i * math.pi / 6 for i in range(12))], .05, iron, 6, closed=True)]
    for s in (-1, 1): out += [ball((0, s * .78, 1.75), .1, color=BRASS, sub=1), outward(mesh([(s * 1.12, 0, 1.12), (s * .74, -.24, .5), (s * .74, .24, .5), (s * 1.08, -.1, .5), (s * 1.08, .1, .5)], [(0, 1, 3), (0, 3, 4), (0, 4, 2), (0, 2, 1), (1, 2, 4, 3)], mix(iron, WARM, .2)))]
    for o in out[:2]: stain(o, lambda co: .16 - noise.noise(co * 2.6), lambda co, q: mix(q, hexc("B8643C"), .65))
    out.append(tube([(.1, 0, 2.5), (.35, -.1, 2.2), (.2, -.2, 1.5), (-.25, -.16, 1.1), (-.12, .2, .9), (.25, .05, .75), (.5, -.35, .3), (1.1, -.7, -.15)], .05, hexc("E8C48C"), 6, steps=4)); xform(out, (0, 0, -.12), (-12, 24, 18)); out += [rock((-.5, -.2, -.2), (.6, .5, .4), hexc("776C90"), 61, 220), weed([((.6, -.3, .25), (0, -1, 0)), ((.1, -.3, .3), (0, -1, 0)), ((.9, 0, .5), (0, -1, 0))], 18, .42)]; done(name, {"body": out}, budget=1500, tide=.35)


def mast(name):
    """All that shows of something that used to be a ship."""
    start(name); pole = [tube([(0, 0, -.7), (0, 0, 3.2), (.1, 0, 7.6)], .16, WOOD, 8, radii=[.2, .15, .08]), beam((-2.1, -.12, 4.9), (2.0, -.12, 5.3), .13, .13, WOOD_DARK, bevel=.03), lathe([(.5, 6.0), (.62, 6.5), (.56, 6.5), (.46, 6.08), (.1, 6.06)], (.08, 0, 0), seg=10, color=hexc("A8683C"), caps=False), tube([(.62 * math.cos(a) + .08, .62 * math.sin(a), 6.5) for a in (i * math.pi / 5 for i in range(10))], .05, WOOD_PALE, 5, closed=True), lathe([(.5, 6.02), (.0, 6.0)], (.08, 0, 0), seg=10, color=WOOD_DARK, caps=False), ball((.1, 0, 7.66), .13, color=BRASS, sub=1)]
    for s in (-1, 1): pole += [tube([(.08 + s * .1, 0, 6.0), (s * 1.5, .35, -.5)], .025, INK, 4), tube([(.08 + s * .1, 0, 6.0), (s * .95, .6, -.5)], .025, INK, 4)] + [tube([(.08 + s * (.1 + (1.4) * k), .35 * k, 6.0 - 6.5 * k), (.08 + s * (.1 + .85 * k), .6 * k, 6.0 - 6.5 * k)], .02, INK, 3) for k in (i / 8 for i in range(1, 8))]
    pole += [tube([(-2.0, -.12, 4.92), (-1.2, -.12, 5.9), (.05, 0, 7.3)], .018, INK, 3), tube([(1.9, -.12, 5.28), (1.1, -.12, 6.1), (.05, 0, 7.3)], .018, INK, 3)]; sail = grid(lambda u, v: (-1.85 + 3.65 * u - .25 * v * (u - .5), -.22 - .55 * math.sin(math.pi * min(1, v * 1.05)) * (.4 + .6 * math.sin(math.pi * u)), 4.85 + .37 * u - (2.7 - .9 * abs(math.sin(u * 5.2 + .6)) * (1 if v > .85 else 0)) * v), 10, 8, lambda i, j: hexc("FFE7C4") if (i // 2) % 2 else hexc("EBA79A")); sail.data.flip_normals() if sail.data.polygons[0].normal.y > 0 else None
    cl = shell(sail, .025); cl += patch((-.45, -.76, 3.6), (0, -1, .05), .6, .55, MUSTARD, .1); P = pole + cl; xform(P, rot=(4, -11, 6)); at = Euler([math.radians(a) for a in (4, -11, 6)]).to_matrix() @ Vector((0, -.12, 5.1))
    done(name, {"body": pole + [rock((.5, -.2, -.2), (.8, .6, .45), hexc("776C90"), 71, 220), weed([((0, -.25, .4), (0, -1, 0)), ((.15, -.2, .35), (.5, -1, 0))], 12, .5)], "cloth_sail": cl}, origins={"cloth_sail": at}, budget=1900, tide=.6)


def icecream_kiosk(name):
    """Shut since June. The other June."""
    start(name); out, glow = [], []; R, F = 1.35, .55; n = 8; pink, mint = hexc("F7A7A8"), hexc("A9DCCB"); ap = R * math.cos(math.pi / 8)
    for k in range(n): a = math.pi / 8 + k * math.pi / 4; d = Vector((math.cos(a), math.sin(a), 0)); k % 2 == 0 and out.append(tube([d * 1.35 - UP * .6, d * 1.2 + UP * F], .12, TIMBER_WET, 6)); out.append(beam(d * R + UP * F, d * R + UP * (F + 2.1), .15, .12, WHITE, up=d))
    out.append(lathe([(0, F - .12), (R + .25, F - .12), (R + .25, F), (0, F + .01)], rot=(0, 0, 22.5), seg=8, color=hexc("D9BB98")))
    for k in range(n):
        yaw = k * 45; q = math.radians(yaw - 90); d = Vector((math.cos(q), math.sin(q), 0)); w2 = R * math.sin(math.pi / 8); out.append(xform(grid(lambda u, v: ((u - .5) * 2 * w2, 0, F + v * 2.1), 4, 2, lambda i, j: (pink if i % 2 else WHITE) if j == 0 else (mint if k % 2 else WHITE)), d * ap, (0, 0, yaw)))
    w, p = place(window(.86, .95, arch=False, cross=False), (0, -ap - .02, F + .95)); out += w; glow.append(p); out += [beam((-.7, -ap - .24, F + .9), (.7, -ap - .24, F + .9), .5, .09, WOOD_PALE, bevel=.02), lathe([(.07, 0), (.05, .16), (.02, .2)], (.4, -ap - .28, F + .94), seg=7, color=CORAL)]
    for s in (-1, 1): w, p = place(window(.5, .6), (s * ap * math.sin(math.pi / 4), -ap * math.cos(math.pi / 4) , F + 1.05), s * 45); out += w; glow.append(p)
    aw = grid(lambda u, v: ((u - .5) * (1.5 + .25 * v), -ap - .05 - .85 * v, F + 2.2 - .38 * v - (.16 * (.5 + .5 * abs(math.sin(u * 7 * math.pi))) if v > .9 else 0)), 7, 3, lambda i, j: WHITE if i % 2 else CORAL); aw.data.flip_normals() if aw.data.polygons[0].normal.z < 0 else None; out += shell(aw, .03, .25); out += [tube([(s * .78, -ap - .86, F + 1.75), (s * .7, -ap, F + 1.35)], .018, WHITE, 4) for s in (-1, 1)]
    out += [courses(lambda z: 1.62 * max(0, 1 - (z - F - 2.05) / 1.15) ** .7, F + 2.05, F + 2.75, 4, 16, lambda i, k: vary(mint if (k // 2) % 2 else WHITE, .03), .07, spin=math.pi / 8), lathe([(R - .2, F + 2.15), (1.67, F + 2.06)], rot=(0, 0, 22.5), seg=16, color=hexc("E9D6CC"), caps=False), lathe([(.75, F + 2.7), (.7, F + 2.85), (.3, F + 2.9)], seg=12, color=WHITE)]
    cone = lathe([(.02, 0), (.22, .55), (.43, 1.15), (.47, 1.2), (.44, 1.28)], seg=14, color=hexc("E5A55A"), caps=False); stain(cone, lambda co: abs(math.sin(math.atan2(co.y, co.x) * 3.5 + co.z * 5)) - .16, hexc("B87438")); stain(cone, lambda co: abs(math.sin(math.atan2(co.y, co.x) * 3.5 - co.z * 5)) - .16, hexc("B87438")); ice = [cone, ball((0, 0, 1.42), (.52, .52, .4), color=hexc("FFB3BC"), sub=3), ball((.06, 0, 1.92), (.42, .42, .36), color=hexc("FFF0D6"), sub=3), ball((.02, 0, 2.3), (.29, .29, .25), color=hexc("B4E2CE"), sub=2), ball((.06, -.05, 2.58), .11, color=hexc("E8394A"), sub=2), tube([(.06, -.05, 2.66), (.12, -.05, 2.8), (.22, -.04, 2.88)], .014, hexc("5F8F52"), 4, steps=2), xform(box((0, 0, 0), (.17, .07, .75), color=hexc("8A5236"), bevel=.02, seg=1), (-.34, -.1, 2.15), (6, -24, 0))]
    for a in (.3, 1.5, 2.9, 4.2, 5.3): ice.append(ball((.47 * math.cos(a), .47 * math.sin(a), 1.2 - .06 * (a % 1)), (.11, .11, .17), color=hexc("FFB3BC"), sub=1))
    out += xform(ice, (0, 0, F + 2.55), (0, 7, 0)); sign = [box((0, 0, 0), (1.15, .07, .42), color=SEA, bevel=.03, seg=1), letters("ICES", .26, WHITE, (0, -.05, 0))]; out += xform(sign, (.1, -ap - .62, F + 2.42), (0, -6, 0)); out += [weed([((math.cos(a) * 1.35, math.sin(a) * 1.35, .45), (math.cos(a), math.sin(a), 0)) for a in (.4, 1.9, 3.5, 5.1)], 14, .4)]
    done(name, {"body": out, "glow_window": glow}, budget=3400, tide=.4, dist=1)


def seagull(name):
    """Hunched. Furious. Wants your chips. Stands on z = 0."""
    start(name); white, grey, tip, leg = hexc("FFF8EA"), hexc("93A4C6"), hexc("3A3F5C"), hexc("F0906A")
    body = smooth_union([ball((0, .02, .25), (.165, .2, .165), (20, 0, 0), white, 3), ball((0, -.1, .31), (.14, .13, .15), color=white, sub=3), ball((0, .2, .24), (.09, .16, .07), (16, 0, 0), white, 2)], .022, white, 620); out = [body]
    for s in (-1, 1):                                                                                                                # wings like the shoulders of an overcoat
        w = ball((0, 0, 0), (.055, .25, .13), color=grey, sub=3); bend(w, lambda co: Vector((co.x, co.y, co.z * (1 - .55 * max(0, co.y / .25)) + (.05 * max(0, -co.y / .25) ** 2)))); mod(w, 'DECIMATE', ratio=.35); stain(w, lambda co: .1 + .25 * co.z - co.y, tip); stain(w, lambda co: abs(co.y - .1 - .25 * co.z) - .012, white); out.append(xform(w, (s * .145, .07, .33), (17, s * -16, s * 7)))
        out += [tube([(s * .06, .02, .14), (s * .068, .04, .07), (s * .068, .0, .014)], .013, leg, 5), dabs([dab(Vector((s * .068, .025, .014)), (x, -1, 0), UP, .11, leg, hexc("F7AE84"), width=.5, curl=0) for x in (-.55, 0, .55)])]
    out.append(dabs([dab(Vector((x * .5, .24, .3)), (x, 1, .12), UP, .18, white, grey, width=.6) for x in (-.14, 0, .14)])); neck = Vector((0, -.16, .4)); skull = ball((0, -.02, .02), (.112, .122, .092), color=white, sub=3); mod(skull, 'DECIMATE', ratio=.35); h = [skull]
    h += [tube([(0, -.11, .025), (0, -.19, .02), (0, -.25, .005), (0, -.262, -.035)], 1, MUSTARD, 8, radii=[.04, .034, .028, .006], steps=2), tube([(0, -.11, -.015), (0, -.18, -.022), (0, -.225, -.022)], 1, hexc("D9922E"), 6, radii=[.03, .022, .006]), ball((0, -.215, -.028), (.014, .016, .012), color=CORAL, sub=1)]
    for s in (-1, 1): h += [ball((s * .062, -.1, .045), (.034, .024, .032), color=hexc("FFE27A"), sub=2), ball((s * .056, -.124, .04), .013, color=INK, sub=1), xform(box((0, 0, 0), (.115, .05, .036), color=tip, bevel=.012, seg=1), (s * .052, -.112, .074), (8, s * -24, s * 14))]
    h.append(dabs([dab(Vector((x, .02, .1)), (x * 5, .9, .5), (0, -1, .4), .085, white, grey, width=.4) for x in (-.03, .0, .035)])); done(name, {"body": out, "head": xform(h, neck)}, origins={"head": neck}, parents={"head": "body"}, budget=2000, strength=.07)


# ---- far away -----------------------------------------------------------------------------------------------------------------
def cliff(name, seed, width, height, extra, dip=0):
    """Chalk with bands of flint and a grass fringe. Seen from -Y."""
    start(name); nx, ny = 56, 12; vs = []; top = lambda x: height * (1 + .16 * noise.noise(Vector((x * .09, seed, 0))) + .05 * noise.noise(Vector((x * .5, seed, 1)))) * max(.06, 1 - (abs(x) / (width / 2)) ** 5) ** .55 - dip * max(0, x)
    for j in range(ny + 3):
        for i in range(nx + 1):
            x = (i / nx - .5) * width; t = min(1, j / ny); g = noise.noise(Vector((x * .28, seed + 5, t * .5))); rib = 2.6 * g + 1.1 * abs(math.sin(x * .55 + seed + 1.2 * noise.noise(Vector((x * .2, seed, 9))))) + .6 * noise.noise(Vector((x * .7, t * 5, seed))); wrap = 9 * (abs(x) / (width / 2)) ** 6
            if j <= ny: p = (x, -3.5 + rib + wrap + 2.2 * t - .8 * (1 - t) ** 4 * 2 + .35 * (j % 2), -1 + (top(x) + 1) * t)
            elif j == ny + 1: p = (x, -3.2 + rib * .9 + wrap + 2.2, top(x) + .5)
            else: p = (x, 7 + wrap, top(x) + .9 + .5 * noise.noise(Vector((x * .2, 2, seed))))
            vs.append(p)
    m = nx + 1; o = mesh(vs, [(j * m + i, j * m + i + 1, (j + 1) * m + i + 1, (j + 1) * m + i) for j in range(ny + 2) for i in range(nx)], hexc("E9DCDC")); paint_fn(o, lambda co, n, c: mix(hexc("F4E2DA"), hexc("8E86B4"), min(1, max(0, .5 - n.x * .55 - (co.z / height - .5) * .45))))
    for k in range(5): z0 = height * (.14 + k * .17); stain(o, lambda co: abs(co.z - z0 - .9 * noise.noise(Vector((co.x * .11, k * 3, seed))) - .05 * co.x * (1 if seed % 2 else -1) * .6) - .17 - .12 * noise.noise(co * .6), lambda co, c: mix(c, hexc("6E6394"), .5))
    edge = lambda co: top(co.x) - .75 - .9 * noise.noise(Vector((co.x * .9, seed, 7))) - co.z; stain(o, edge, lambda co, c: mix(hexc("4F8A6C"), hexc("A9C268"), min(1, max(0, (co.z - top(co.x) + 1.4) / 2.2)))); out = [o]
    for i in range(9): x = (i / 8 - .5) * width * .92 + uni(-1, 1); out.append(rock((x, -6.2 + 8 * (abs(x) / (width / 2)) ** 6 + uni(-.8, .8), .1), (uni(1.1, 2.2), uni(.9, 1.5), uni(.8, 1.7)), hexc("8A80A6"), seed * 10 + i, 130, chops=5))
    parts = {"body": out}; more, glow = extra(top); out += more
    if glow: parts["glow_window"] = glow
    done(name, parts, budget=5200, strength=.12, tide=1.2, tide_color=hexc("4F6474"), dist=4, blotch=.05)


def cliff_0(name):
    def stack(top):                                                                                                                # a sea stack that has lost its cliff
        o = lathe([(2.3, -1), (2.0, .8), (1.65, 2.6), (1.8, 4.6), (1.5, 6.6), (1.75, 8.4), (1.5, 9.6), (.9, 10.1), (0, 10.3)], (24.5, -3.5, 0), seg=14, color=hexc("DCD0DC"), caps=False); wonk(o, 1.1, .35, 4); paint_fn(o, lambda co, n, c: mix(hexc("F4E2DA"), hexc("8E86B4"), min(1, max(0, .5 - n.x * .5 - (co.z / 10 - .5) * .4)))); [stain(o, lambda co: abs(co.z - z - .3 * math.sin(co.x)) - .16, lambda co, c: mix(c, hexc("6E6394"), .5)) for z in (2.2, 4.1, 6.3)]; stain(o, lambda co: 9.2 - .5 * noise.noise(co * 1.2) - co.z, hexc("86AC62")); return [o, rock((22.0, -5.4, 0), (1.2, 1.0, .8), hexc("8A80A6"), 91, 120)], []
    cliff(name, 3, 40, 12.5, stack)


def cliff_1(name):
    def lighthouse(top):
        x, y = 6.0, 1.2; z = top(x) + .3; r = lambda h: 1.5 - .075 * h; o = lathe([(r(h), h) for h in (0, 1.6, 1.75, 3.2, 3.35, 4.8, 4.95, 6.4, 6.55, 7.6)], seg=14, color=WHITE, caps=False, colors=[WHITE, WHITE, CORAL, CORAL, WHITE, WHITE, CORAL, CORAL, WHITE]); L = [o, lathe([(1.45, 7.55), (1.5, 7.75), (.6, 7.8)], seg=14, color=hexc("3F6F78")), lathe([(1.15, 9.2), (1.0, 9.5), (.35, 10.2), (.1, 10.4), (.06, 11.0)], seg=12, color=CORAL), box((-2.3, .3, .9), (2.6, 2.2, 2.2), color=WHITE, bevel=.1, seg=1)] + [beam((.82 * math.cos(a), .82 * math.sin(a), 7.75), (.82 * math.cos(a), .82 * math.sin(a), 9.25), .1, .1, hexc("3F6F78")) for a in (i * math.pi / 3 for i in range(6))] + [tube([(1.42 * math.cos(a), 1.42 * math.sin(a), 8.35) for a in (i * math.pi / 5 for i in range(10))], .05, WHITE, 4, closed=True), mesh([(-3.8, -1.0, 1.9), (-.9, -1.0, 1.9), (-.9, 1.6, 1.9), (-3.8, 1.6, 1.9), (-3.6, .3, 3.2), (-.9, .3, 3.2)], [(0, 1, 5, 4), (2, 3, 4, 5), (3, 0, 4)], hexc("C9605A"))]
        g = [lathe([(.72, 7.8), (.76, 8.5), (.7, 9.2)], seg=12, color=hexc("FFE08A"))]
        for h, a in ((2.4, -100), (5.6, -80)): w, p = place(window(.5, .75), (r(h) * math.cos(math.radians(a)), r(h) * math.sin(math.radians(a)), h), a + 90, 4); L += w; g.append(p)
        w, p = place(window(.6, .7, arch=False), (-2.5, -.83, .8)); L += w; g.append(p); xform(L, (x, y, z)); xform(g, (x, y, z)); return L, g
    cliff(name, 8, 44, 9.5, lighthouse, .12)


NAMES = ["pier", "hut_0", "hut_1", "hut_2", "hut_3", "windsock", "ferry", "cliff_0", "cliff_1", "buoy", "rock_0", "rock_1", "rock_2", "groyne", "windbreak", "deckchair", "icecream_kiosk", "seagull", "anchor", "rope_posts", "mast"]
for name in wanted(*NAMES): globals()[name](name)
