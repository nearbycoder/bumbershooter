"""The friends who shoot along with you, and Nan. Run: blender -b -P art/cast_folk.py -- mate_0 mate_1 mate_2 mate_3 mate_4 nan"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_kit import *

WHITE, TIN, TIN_LIGHT, TIN_DARK = hexc("FFF9EC"), hexc("93A7B8"), hexc("E6F1F2"), hexc("46597A")


# ---- tailoring ------------------------------------------------------------------------------------------------------
def coat(profile, at=(0, 0, 0), squash=(1, 1), folds=0, deep=.0, top=1.0, rot=(0, 0, 0), seed=0):
    """A coat: an outline spun round z, flattened by squash, with soft folds that deepen from height top to the hem."""
    f = turned(profile, at, rot, squash, .012); z0 = profile[0][1] + at[2]
    if not folds: return f

    def g(p): a = np.arctan2(p[:, 0], -p[:, 1]); k = np.clip((top - p[:, 2]) / (top - z0), 0, 1) ** 1.3; return f(p) - deep * k * (np.cos(a * folds + seed) + .4 * np.cos(a * (folds // 2 + 2) + seed * 2))
    return g


def span(f, pad=.02, lo=(-.75, -.75, -.02), hi=(.75, .75, 1.9), h=.05):
    """Tight bounds of a field, by sampling."""
    ax = [np.arange(lo[i], hi[i] + h, h) for i in range(3)]; G = np.stack(np.meshgrid(*ax, indexing="ij"), -1).reshape(-1, 3); P = G[f(G) < h * .9]; return P.min(0) - h * .5 - pad, P.max(0) + h * .5 + pad


def cloth(f, target, color, regions=(), h=.014, **kw): lo, hi = span(f); return sculpt(f, lo, hi, h, int(target * .82), color, regions, **kw)


def garment(f, hem, target, color, regions=(), band=None, wave=.008, k=7, lining=None, fine=.07):
    """A coat cut clean along a wavy hem, with a darker lining inside. band = (colour, width) for the trimmed edge."""
    cut = below(hem, wave, k); lo, hi = span(f); V, T, C = mold(f, lo, hi, .014, int(target * .78), color, ([(below(hem + band[1], wave, k), band[0])] if band else []) + list(regions) + [(cut, None)], fine=fine)
    r = rim(V, T, lambda P: np.abs(cut(P)) < .03); r = r[np.argsort(np.arctan2(r[:, 0], -r[:, 1]))]; c = r.mean(0); dark = lining or mix(color, hexc("2A2048"), .62)
    return [lit(skin(V, T, C, normals(f, V)), .72), rows([r, (r - c) * 0 + c + (0, 0, .09)], [dark], closed=True)]


def enlarge(parts, at, k):
    """Bigger heads are friendlier."""
    for o in parts: o.data.transform(Matrix.Translation(Vector(at)) @ Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(at)))
    return parts


def below(z, wave=.0, k=6): return lambda p: p[:, 2] - z - wave * np.cos(np.arctan2(p[:, 0], -p[:, 1]) * k)


def legs(x, y, top, trouser, rubber, trim, r=.052, size=1.0, knee=0):
    """Two short legs in wellingtons, feet on the ground."""
    out = []
    for s in (1, -1):
        c = np.array((s * x, y, 0)); z = size; f = melt(.04, cap(c + (0, .02 * z, .06 * z), c + (0, .02 * z, .19 * z), .052 * z, .058 * z), ell(c + (s * .012, -.055 * z, .042 * z), (.055 * z, .100 * z, .044 * z), (0, 0, s * 10)))
        lo, hi = c - (.09 * z, .18 * z, .01), c + (.09 * z, .10 * z, .30 * z); cut = lambda p, t=.20 * z: t - p[:, 2]
        V, T, C = mold(keep(.01, f, lambda p: .002 - p[:, 2]), lo, hi, .009 * z, 84, rubber, [(lambda p: p[:, 2] - .020 * z, trim), (cut, None)]); out.append(skin(V, T, C, normals(f, V)))
        out.append(lathe([(.056 * z, .185 * z), (.066 * z, .188 * z), (.066 * z, .208 * z), (.035 * z, .210 * z)], (s * x, y + .02 * z, 0), seg=8, caps=False, color=trim)); out.append(tube([(s * x, y + .02 * z, .17 * z), (s * (x + knee), y + .01 * z, (top + .17 * z) / 2), (s * x * .8, y + .02, top)], r, trouser, 7))
    return out


def sleeves(sh, grip, fore, r, sleeve, cuff, glove, droop=.12, out=.10, target=100, hand=.048, cuffs=True):
    """Both arms reaching for a launcher: sh = her left shoulder, grip for the right hand, fore for the left."""
    parts = []
    for s, to in ((-1, grip), (1, fore)):
        a, b = np.array((s * sh[0], sh[1], sh[2])), np.array(to, float); e = (a + b) / 2 + (s * out, .03, -droop); d = (b - e) / np.linalg.norm(b - e); w = b - d * hand * 1.1; f = path([a, e, w], r, .05); lo = np.minimum(np.minimum(a, e), w) - .14; hi = np.maximum(np.maximum(a, e), w) + .14
        parts.append(sculpt(f, lo, hi, .012, target, sleeve)); m = Vector((0, 0, 1)).rotation_difference(Vector(d)).to_matrix().to_4x4()
        if cuffs: parts.append(move_m(lathe([(r[2] * .8, -.028), (r[2] * 1.12, -.030), (r[2] * 1.22, -.018), (r[2] * 1.20, .012), (r[2] * .95, .020), (r[2] * .6, .010)], seg=8, caps=False, color=cuff), Matrix.Translation(w) @ m))
        g = melt(.02, ell(b, (hand * .95, hand * 1.05, hand * 1.05)), cap(b + (-s * hand * .3, 0, hand * .6), b + (-s * hand * 1.1, -hand * .3, hand * .9), hand * .36, hand * .32)); parts.append(sculpt(g, b - hand * 1.8, b + hand * 1.8, hand * .16, 60, glove))
    return parts


def move_m(o, m): o.data.transform(m); return o


def features(f, eye=(.052, .03), c=(0, 0, 0), size=.016, cheek=.030, blush=ROSE, smile=.05, mouth=-.045, tall=1.45, brow=None, gape=False, drop=-.055):
    """Dot eyes with a glint, rosy cheeks and a small smile painted on a head field. c = centre of the face, on its front."""
    out = []; c = np.array(c, float)
    for s in (1, -1):
        e = c + (s * eye[0], 0, eye[1]); out.append(patch(f, e, size, NAVY_INK, n=9, aspect=1 / tall, up=.004)); out.append(patch(f, e + (size * .25, 0, size * .55), size * .30, (1, 1, 1), n=5, up=.006))
        if cheek: out.append(patch(f, c + (s * (eye[0] + cheek * 1.25), .02, eye[1] + drop), cheek, blush, n=11, aspect=1.15, up=.0025))
        if brow: out.append(ribbon(f, [c + (s * (eye[0] - size * 1.6), 0, eye[1] + size * 3.0), c + (s * eye[0], 0, eye[1] + size * 3.7), c + (s * (eye[0] + size * 1.9), 0, eye[1] + size * 2.9)], size * .8, brow, up=.004, steps=2, widths=[size * .5, size * .95, size * .3]))
    if smile: pts = [c + (smile * t, 0, mouth + smile * .42 * t * t) for t in (-1, -.5, 0, .5, 1)]; out.append(ribbon(f, pts, .009, PLUM, up=.004, steps=2, widths=[.003, .009, .011, .009, .003]))
    return [lit(o, .72) for o in out]


def buttons(f, pts, r, color, n=8): P = onto(f, np.array(pts), 6); N = normals(f, P); return [dome(p, d, r, color, n, .55) for p, d in zip(P, N)]


def back_belt(f, z, reach, color, button, width=.048):
    """Half belt across the small of the back, a button at either end."""
    P = [(reach * math.sin(math.radians(a)), reach * math.cos(math.radians(a)), z + .010 * math.cos(math.radians(a * 2))) for a in (-38, -19, 0, 19, 38)]; return [ribbon(f, P, width, color, steps=2, thick=.007)] + buttons(grow(f, .006), [(p[0] * .93, p[1], p[2]) for p in (P[0], P[-1])], width * .34, button)


def along(profile, at=(0, 0, 0), seg=14, color=BRIGHT, **kw):
    """Lathe lying along -y (muzzle forward): [(radius, distance forward), ...] from back to front."""
    return lathe(profile, at, (90, 0, 0), color, seg, caps=False, **kw)


def wrap_up(name, body, head, arms, launcher, neck, shoulder, push=0, big=1, budget=3500):
    enlarge(head, neck, big); launcher = [move(o, (0, -push, 0)) for o in launcher]
    parts = shed(dict(body=body, head=head, arms=arms, launcher=launcher), floor=True); print("   ", [sum(tris(o) for o in p) for p in parts.values()]); finish(name, parts, {"head": neck, "arms": shoulder, "launcher": shoulder}, {"head": "body", "arms": "body", "launcher": "arms"}, budget=budget, dist=.35)
    shots(name + "_views", [(-28, 6, 1.15), (25, 12, 1.15), (150, 12, 1.1)], size=800)


# ---- 0 Dot ----------------------------------------------------------------------------------------------------------
def mate_0():
    """Small girl, enormous mac."""
    start("mate_0"); Y, YD, SKIN, HAIR, RED = hexc("FFC52E"), hexc("E8951F"), hexc("FFD0A8"), hexc("E0632C"), hexc("EA5548")
    body = legs(.085, .0, .28, hexc("4C6FA8"), RED, hexc("B3323E"), .045, .95); f = coat([(.300, .060), (.284, .165), (.262, .30), (.225, .45), (.175, .60), (.110, .690)], squash=(1.04, .92), folds=7, deep=.011, top=.55)
    body += garment(f, .165, 400, Y, band=(YD, .030)); body += buttons(f, [(.01, -.3, z) for z in (.30, .41, .52)], .020, hexc("2F3E6E")); body += back_belt(f, .455, .30, hexc("FFD75C"), hexc("2F3E6E")) + [ribbon(f, [(0, .3, z) for z in (.19, .30, .43)], .009, YD, steps=2)]; body.append(ribbon(f, [(-.006, -.3, z) for z in (.19, .35, .50, .64)], .007, YD, steps=2))
    for s in (1, -1): body.append(ribbon(f, [(s * .10, -.3, .375), (s * .145, -.28, .37), (s * .185, -.25, .375)], .046, hexc("FFD75C"), steps=2, thick=.006))
    h = melt(.03, ell((0, -.015, .805), (.150, .140, .138)), ell((0, -.06, .755), (.105, .085, .070))); head = [lit(cloth(h, 240, SKIN, h=.011), .86)]; head += features(h, (.054, .028), (0, -.17, .775), .0165, .032, smile=.042, mouth=-.030, brow=HAIR); head.append(bead((0, -.162, .790), (.018, .016, .015), color=hexc("F5A98C"), seg=7))
    for s in (1, -1):
        for i in range(3): head.append(patch(h, (s * (.030 + .012 * i), -.16, .772 - .010 * (i % 2)), .0032, hexc("D9824F"), n=5, up=.003))
        P = [Vector(v) for v in ((s * .125, -.02, .775), (s * .205, -.02, .760), (s * .270, -.03, .725), (s * .315, -.03, .735))]
        for i in range(3): head.append(bead(P[i].lerp(P[i + 1], .5), (.048 - i * .006, .034, .033), (0, s * (8 + i * 6), 0), HAIR if i % 2 == 0 else hexc("F07C3E"), 7, 4))
        head.append(bead(P[3] - Vector((s * .012, 0, 0)), .017, color=RED, seg=6)); head.append(bead(P[3] + Vector((s * .025, 0, .004)), (.028, .020, .022), color=HAIR, seg=6))
    head.append(cloth(melt(.02, ell((0, -.095, .872), (.085, .050, .030)), ell((.06, -.10, .862), (.05, .04, .03))), 90, HAIR, h=.011))
    crown = turned([(.175, .0), (.170, .05), (.145, .115), (.085, .155), (.02, .168)], (0, .010, .855), (-9, 4, 0), (1, 1.02), .006)
    n = 22
    def edge(r, z, dz): return np.array([((r + .4 * max(0, r - .165) * max(0, -math.cos(a))) * math.sin(a) * 1.02, .012 - r * (1 + .10 * max(0, math.cos(a)) + 4.4 * max(0, r - .165) * max(0, -math.cos(a))) * math.cos(a), z - dz * (.35 + .65 * max(0, -math.cos(a))) + .050 * max(0, math.cos(a)) ** 2) for a in [2 * math.pi * i / n for i in range(n)]])
    head.append(cloth(crown, 260, Y, [(below(.892), YD)], h=.012, fine=.04)); head.append(rows([edge(.165, .880, 0), edge(.215, .868, .03), edge(.275, .842, .10), edge(.285, .830, .112)], [Y, Y, YD], closed=True, flip=True)); head.append(rows([edge(.285, .830, .112), edge(.272, .830, .104), edge(.160, .862, .0)], [YD, hexc("D97F1E")], closed=True, flip=True)); head.append(dome((0, .006, 1.016), (0, .15, 1), .020, YD, 8))
    S = (0, -.02, .585); L = Vector((-.02, 0, .56)); arms = sleeves((.130, -.02, .600), (-.045, -.335, .535), (.030, -.540, .515), [.070, .078, .074], Y, YD, SKIN, .055, .09, 100, .040)
    P = lambda y, dz=0, dx=0: Vector((L.x + dx, y, L.z + dz)); teal, tl, td = hexc("3F9C9A"), hexc("BFF0E2"), hexc("1F4F60"); tool = [metal(along([(.044, .10), (.050, .105), (.050, .60)], P(0), 10), teal, tl, td), along([(.030, .102), (0, .101)], P(0), 10, INK)]
    for y in (.16, .36, .585): tool.append(metal(along([(.048, y - .022), (.064, y - .018), (.064, y + .018), (.048, y + .022)], P(0), 10), teal, tl, td))
    k = lambda w, h, y, up=0: np.array([(L.x + x * w, -y, L.z + up + z * h) for x, z in ((-1, -1), (-.0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0))]); tool.append(metal(flat_(rows([k(.045, .045, .59), k(.070, .065, .63), k(.112, .098, .70), k(.114, .100, .80), k(.130, .116, .805), k(.130, .116, .845), k(.114, .100, .848)], [teal], closed=True)), teal, tl, td)); tool.append(flat_(rows([k(.114, .100, .848), k(.105, .092, .80), k(.04, .04, .66), k(.001, .001, .65)], [hexc("244A58"), INK], closed=True)))
    tool.append(tube([P(-.12), P(-.02, -.01), P(.06, -.05), P(.10, -.115), P(.055, -.150), P(.02, -.115)], .016, hexc("A8683C"), 7, steps=3)); tool += [tube([tuple(P(y) + Vector((.056 * math.cos(a), 0, .056 * math.sin(a)))) for a in [2 * math.pi * i / 10 for i in range(10)]], .006, hexc("FFF0D0"), 4, closed=True) for y in (-.205, -.218, -.231)]
    wrap_up("mate_0", body, head, arms, tool, (0, 0, .69), S, .10, 1.06)


def flat_(o): return shade(o, True, 30)


# ---- 1 Barnaby ------------------------------------------------------------------------------------------------------
def mate_1():
    """Postman, mostly vertical."""
    start("mate_1"); NAVYC, NL, SKIN, RED, GREY = hexc("2C4690"), hexc("4B6CC0"), hexc("9E6644"), hexc("E2493F"), hexc("7486A6"); TAN = hexc("C98A4B")
    body = legs(.070, .0, .56, GREY, hexc("33395C"), hexc("1F2440"), .042, 1.0, .012)
    for s in (1, -1): body.append(lathe([(.050, .258), (.054, .262), (.054, .275), (.050, .28)], (s * .072, .012, 0), seg=8, caps=False, color=hexc("F2B233")))
    cape = coat([(.244, .40), (.235, .50), (.225, .62), (.195, .82), (.160, 1.00), (.115, 1.12), (.060, 1.185)], squash=(1.05, .88), folds=8, deep=.011, top=.95, seed=1); body += garment(cape, .50, 400, NAVYC, band=(RED, .034), wave=.006, k=8, lining=hexc("B3323E")); body.append(ribbon(cape, [(0, -.3, z) for z in (.53, .75, .95, 1.10)], .008, hexc("1D2F66"), steps=2)); body += [ribbon(cape, [(x * (2.1 - z), .3, z) for z in (.53, .70, .88, 1.04)], .008, hexc("1D2F66"), steps=2) for x in (-.06, .06)]; body += buttons(cape, [(s * .028, -.3, z) for z in (1.06, .95, .84) for s in (1, -1)], .014, BRIGHT)
    body.append(lathe([(.062, 1.165), (.092, 1.175), (.098, 1.200), (.078, 1.222)], (0, 0, 0), seg=12, caps=False, color=RED)); body.append(lit(tube([(0, 0, 1.17), (0, -.006, 1.28)], .045, SKIN, 8), .7))
    strap_ = [(.215, -.02, .70), (.16, -.14, .86), (.03, -.19, 1.02), (-.11, -.10, 1.10), (-.12, .04, 1.10), (.0, .17, .98), (.15, .14, .82), (.215, .02, .70)]; body.append(ribbon(grow(cape, .006), strap_, .034, TAN, steps=3, thick=.006)); sat = (.268, .0, .62); body.append(box(sat, (.090, .250, .190), (0, -4, 0), TAN, .022, 2)); body.append(box((.300, 0, .665), (.050, .262, .125), (0, -4, 0), hexc("DDA35F"), .018, 1)); body.append(metal(box((.330, 0, .612), (.012, .038, .034), bevel=.004, seg=1)))
    for i, (y, a, z, c) in enumerate(((-.075, -14, .735, WHITE), (-.02, 6, .755, hexc("FFE3B8")), (.035, -5, .742, WHITE), (.080, 13, .728, hexc("BFE0EA")))): body.append(box((.262 + .01 * (i % 2), y, z), (.010, .105, .080), (a, 0, 4), c, 0)); body.append(dome((.268 + .01 * (i % 2), y, z + .012), (1, 0, 0), .011, RED, 6, .3))
    h = melt(.035, ell((0, 0, 1.415), (.098, .100, .150)), ell((0, -.030, 1.345), (.080, .080, .075))); nose = path([(0, -.085, 1.415), (0, -.145, 1.385)], [.022, .026], .01); both_ = melt(.02, h, nose); head = [lit(cloth(both_, 280, SKIN, h=.010), .7)]; blush = hexc("CF6A50"); head += features(h, (.044, .030), (0, -.13, 1.405), .0150, .024, blush, .036, -.072, brow=hexc("2A1D24"), drop=-.048); head.append(patch(nose, (0, -.18, 1.39), .014, blush, n=8, up=.002))
    for s in (1, -1): head.append(bead((s * .100, .012, 1.40), (.016, .026, .034), color=mix(SKIN, blush, .25), seg=7))
    head.append(cloth(ell((0, .025, 1.455), (.104, .095, .085)), 110, hexc("2A1D24"), [(lambda p: p[:, 2] - 1.425, hexc("3A2830"))], h=.012)); for_cap = (-6, 5, 0); C = (0, .004, 1.492)
    head.append(lathe([(.104, .0), (.109, .004), (.110, .045), (.106, .050)], C, for_cap, NAVYC, 16, caps=False, colors=[RED])); head.append(lathe([(.106, .045), (.140, .080), (.146, .095), (.130, .112), (.07, .124), (0, .126)], C, for_cap, NAVYC, 16, caps=False, colors=[NL, NL, NAVYC, NAVYC, NL])); head.append(metal(dome((.012, -.112, 1.545), (0, -1, .2), .024, BRIGHT, 8, .4)))
    vis = lambda r, z: np.array([(q * math.sin(a), -q * math.cos(a), z + .02 * (1 - math.cos(a))) for a in np.linspace(-1.25, 1.25, 9) for q in [.106 + (r - .106) * min(1, (1.25 - abs(a)) / .5)]]) + np.array((0, .004, 1.49)); head += [rows([vis(.106, .012), vis(.165, -.018), vis(.168, -.026)], [hexc("1E2238"), hexc("4A5478")], flip=True), rows([vis(.168, -.026), vis(.106, .006)], [hexc("1E2238")], flip=True)]
    S = (0, -.01, 1.06); Z = 1.02; arms = sleeves((.130, -.01, 1.065), (-.05, -.400, Z - .03), (.035, -.620, Z - .035), [.058, .052, .046], NAVYC, RED, hexc("F4E3C1"), .10, .10, 100, .040); gold, gl = hexc("FFC04A"), hexc("FFF0BE"); x = -.02
    g = lambda o: metal(o, gold, gl); tool = [g(along([(.020, .10), (.020, .50), (.023, .58), (.032, .68), (.050, .76), (.085, .83), (.135, .872), (.150, .880)], (x, 0, Z), 18)), g(along([(.148, .876), (.158, .880), (.156, .890), (.146, .888)], (x, 0, Z), 18)), along([(.148, .889), (.089, .846), (.040, .77), (.02, .66), (0, .655)], (x, 0, Z), 18, hexc("B87A2E"), colors=[hexc("D9973F"), hexc("B0702F"), hexc("6E3E2A"), INK])]
    tool += [g(tube([(x, .08, Z - .075), (x, -.48, Z - .075)], .013, seg=6)), g(tube([(x, -.46, Z - .075), (x, -.52, Z - .070), (x, -.545, Z - .038), (x, -.52, Z - .006), (x, -.46, Z)], .014, seg=6, steps=2)), g(tube([(x, -.10, Z), (x, .10, Z), (x, .165, Z - .012), (x, .185, Z - .038), (x, .165, Z - .064), (x, .08, Z - .075)], .015, seg=6, steps=2))]
    for y in (-.20, -.36): tool.append(g(tube([(x, y, Z), (x, y, Z - .075)], .010, seg=6)))
    tool += [lathe([(.026, -.02), (.030, 0), (.026, .02)], (x, -.12, Z), (90, 0, 0), RED, 10)]
    wrap_up("mate_1", body, head, arms, tool, (0, 0, 1.25), S, .20, 1.18)


# ---- 2 Mrs Plum -----------------------------------------------------------------------------------------------------
def mate_2():
    """Baker, as round as her buns."""
    start("mate_2"); PC, PD, SKIN, SCARF, AP = hexc("8E3A78"), hexc("5F2356"), hexc("F8C3A2"), hexc("EE5D4C"), hexc("FFF6E4"); body = legs(.125, .02, .30, hexc("E8A9A0"), hexc("2E8C8C"), hexc("1D5A66"), .056, 1.05)
    f = melt(.06, coat([(.385, .080), (.400, .200), (.425, .34), (.425, .48), (.385, .62), (.300, .75), (.190, .85)], squash=(1, .93), folds=9, deep=.008, top=.48), ell((0, -.10, .70), (.27, .25, .15))); apron = lambda p: np.maximum(np.maximum(np.abs(p[:, 0]) - .205 - .10 * np.clip(.55 - p[:, 2], 0, 1), p[:, 1]), .262 + .010 * np.cos(p[:, 0] * 60) - p[:, 2]); ap = lambda p: np.maximum(apron(p), p[:, 2] - .70)
    body += garment(f, .195, 368, PC, [(ap, AP)], band=(PD, .035), wave=.006, k=9); g = grow(f, .004); body.append(ribbon(g, [(.46 * math.sin(a), -.43 * math.cos(a), .545) for a in [2 * math.pi * i / 21 for i in range(21)]], .050, hexc("F2B233"), closed=True, steps=1, thick=.008))
    for s in (1, -1): body.append(ribbon(g, [(s * .17, -.4, .70), (s * .175, -.3, .79), (s * .120, -.12, .86)], .040, AP, steps=2)); body.append(move(bead((s * .045, .425, .555), (.055, .020, .038), (0, s * 20, 0), hexc("F2B233"), 7, 4)))
    body += [patch(f, (-.06, -.5, .40), .05, hexc("FFFDF6"), 9, 1.3, 20, .2, up=.003), ribbon(g, [(.06, -.5, .42), (.11, -.5, .42), (.16, -.5, .42)], .075, hexc("FBE3C0"), steps=1, thick=.005)]; pin = [lathe([(.0, -.19), (.016, -.185), (.020, -.15), (.014, -.125), (.044, -.120), (.047, -.10), (.047, .10), (.044, .120), (.014, .125), (.020, .15), (.016, .185), (0, .19)], (.335, -.235, .545), (18, 12, 0), hexc("E3B073"), 8, caps=False, colors=[hexc("C9573F")] * 3 + [hexc("C08650"), hexc("F0C78C"), hexc("F0C78C"), hexc("F0C78C"), hexc("C08650")] + [hexc("C9573F")] * 3)]; body += pin
    body.append(lit(tube([(0, -.02, .84), (0, -.03, .93)], .085, SKIN, 9), .7)); body.append(lathe([(.10, .845), (.150, .850), (.160, .872), (.130, .890), (.09, .885)], (0, -.02, 0), seg=11, caps=False, color=hexc("F4B7C8")))
    h = melt(.05, ell((0, -.02, 1.045), (.165, .150, .140)), both(ell((.075, -.065, .995), (.082, .078, .068))), ell((0, -.075, .950), (.07, .05, .035))); head = [lit(cloth(h, 215, SKIN, h=.012), .7)]; head += features(h, (.055, .030), (0, -.19, 1.035), .0150, .040, hexc("F58A78"), .050, -.052, brow=hexc("9A6A5A"), drop=-.048); head.append(bead((0, -.185, 1.040), (.026, .022, .022), color=hexc("F5A58C"), seg=8))
    sc = melt(.03, ell((0, .015, 1.075), (.186, .172, .160)), ell((0, .16, 1.00), (.06, .06, .05))); face = lambda p: np.maximum(np.sqrt((p[:, 0] / .145) ** 2 + ((p[:, 2] - 1.025) / .128) ** 2) - 1, p[:, 1] - .02); lo, hi = span(sc); V, T, C = mold(sc, lo, hi, .012, 208, SCARF, [(face, None, .035)]); head.append(skin(V, T, C, normals(sc, V))); r = rim(V, T, lambda P: P[:, 1] < .05); r = r[np.argsort(np.arctan2(r[:, 0], r[:, 2] - 1.025))]; head.append(rows([r, r * (.93, 1, 1) + (0, .028, 0) + (0, 0, .07 * 1.025 - .07 * 1.0)], [hexc("B93F45")], closed=True, flip=True))
    for i, (x, y, z) in enumerate(((0, -.12, 1.215), (.085, -.07, 1.20), (-.09, -.06, 1.205), (.155, -.03, 1.125), (-.155, -.03, 1.12), (.04, .05, 1.235), (-.05, .12, 1.20), (.11, .10, 1.16), (-.14, .09, 1.14), (.175, .06, 1.04), (-.17, .06, 1.03), (.03, .18, 1.12), (.09, .165, 1.05), (-.085, .165, 1.05))): head.append(patch(sc, (x, y, z), .019, AP, n=8, up=.003))
    for s in (1, -1): head.append(bead((s * .050, -.130, .905), (.058, .022, .034), (0, s * 24, 0), SCARF, 8, 4))
    head += [bead((0, -.140, .915), (.024, .022, .024), color=hexc("B93F45"), seg=7)]; head += [bead(q, (.050, .030, .026), color=hexc("C9C2CC"), seg=7) for q in ((.055, -.135, 1.150), (-.045, -.138, 1.152), (.0, -.145, 1.160))]
    S = (0, -.05, .80); Z = .755; arms = sleeves((.250, -.06, .800), (-.10, -.490, Z - .045), (.06, -.690, Z - .050), [.092, .080, .060], PC, AP, SKIN, .07, .13, 90, .048); x = -.03; tool = [lathe([(.0, -.06), (.022, -.055), (.028, -.01), (.018, .03), (.020, .05)], (x, -.06, Z), (90, 0, 0), hexc("C9573F"), 10, caps=False)]
    tool.append(along([(.020, .10), (.066, .105), (.072, .125), (.072, .50), (.066, .52)], (x, 0, Z), 10, colors=[hexc("C08650"), hexc("D9A062"), hexc("F0C78C"), hexc("D9A062")])); tool += [metal(along([(.070, y - .014), (.080, y - .010), (.080, y + .010), (.070, y + .014)], (x, 0, Z), 10), TIN, TIN_LIGHT, TIN_DARK) for y in (.17, .44)]; nn = 16; co, cl = hexc("E0794A"), hexc("FFE3C8")
    R = lambda r, y, k=0: np.array([(x + (r + (k if i % 2 else -k)) * math.sin(2 * math.pi * i / nn), -y, Z + (r + (k if i % 2 else -k)) * math.cos(2 * math.pi * i / nn)) for i in range(nn)])
    tool += [metal(rows([R(.030, .515), R(.078, .520, .004), R(.098, .56, .010), R(.112, .62, .013), R(.120, .650, .004), R(.140, .655, .012), R(.168, .72, .016), R(.176, .75, .004), R(.188, .755), R(.186, .768), R(.172, .766)], [co], closed=True, flip=True), co, cl), rows([R(.172, .766), R(.150, .70, .01), R(.10, .63, .008), R(.03, .58), R(.001, .58)], [hexc("F0A070"), hexc("B0563A"), hexc("6E3038"), INK], closed=True, flip=True)]
    wrap_up("mate_2", body, head, arms, tool, (0, -.02, .90), S, .12, 1.10)


# ---- 3 Ozzie --------------------------------------------------------------------------------------------------------
def mate_3():
    """Young sweep with his brush on his back."""
    start("mate_3"); CO, CD, SKIN, HAIR, SCF = hexc("3C7A5C"), hexc("22483F"), hexc("C98A5C"), hexc("2A2032"), hexc("F2B233"); body = legs(.085, .0, .50, hexc("5A5470"), hexc("7A4A36"), hexc("4A2C2A"), .050, 1.05, .016)
    f = melt(.04, coat([(.228, .270), (.215, .380), (.200, .52), (.170, .68), (.165, .82), (.150, .93), (.090, 1.015)], squash=(1.08, .84), folds=6, deep=.010, top=.62, seed=2), both(ell((.12, 0, .95), (.09, .075, .07)))); open_ = lambda p: np.maximum(np.abs(p[:, 0] - .0) - .020 - .30 * np.clip(.78 - p[:, 2], 0, 1) * .35 - .16 * np.clip(p[:, 2] - .84, 0, 1), p[:, 1]); body += garment(f, .385, 420, CO, [(open_, hexc("F4E3C1"), .04)], band=(CD, .032), wave=.012, k=5); body += buttons(f, [(-.045, -.3, z) for z in (.60, .70, .80)], .015, hexc("E2493F"))
    for (x, y, z, s, c, t) in ((.115, -.3, .56, .075, hexc("EE5D4C"), 12), (-.135, -.3, .78, .060, hexc("F2B233"), -10), (-.10, -.3, .47, .055, hexc("5B7FC4"), 6), (-.085, .3, .60, .085, hexc("F2B233"), 8)):
        q = [onto(f, np.array([(x + s / 2 * (a * math.cos(math.radians(t)) - b * math.sin(math.radians(t))), y, z + s / 2 * (a * math.sin(math.radians(t)) + b * math.cos(math.radians(t))))]), 8)[0] for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; N = normals(f, np.array(q)); P = np.array(q) + N * .004; body.append(face_to(mesh(P, [(0, 1, 2, 3)], c), Vector(N.mean(0))))
        for i in range(4):
            a, b = P[i], P[(i + 1) % 4]
            for k in (.28, .72): m = a + (b - a) * k; d = (m - P.mean(0)); d /= np.linalg.norm(d); u = (b - a) / np.linalg.norm(b - a) * .0025; n_ = N.mean(0) * .0015; body.append(face_to(mesh([m - d * .008 - u + n_, m + d * .004 - u + n_, m + d * .004 + u + n_, m - d * .008 + u + n_], [(0, 1, 2, 3)], hexc("FFF0D0"), False), Vector(N.mean(0))))
    body += [lit(tube([(0, 0, 1.0), (0, -.01, 1.10)], .050, SKIN, 8), .7), lathe([(.085, .965), (.112, .985), (.112, 1.030), (.080, 1.062), (0, 1.052)], (0, -.005, 0), (6, 0, 0), SCF, 12, caps=False), box((.055, -.105, .945), (.050, .016, .13), (10, 12, 0), SCF, .008, 1), box((.020, -.112, .955), (.045, .016, .10), (10, -14, 0), hexc("D9921F"), .008, 1)]
    a, b = Vector((.20, .155, .46)), Vector((-.20, .175, 1.36)); d = (b - a).normalized(); body.append(tube([a, b], .014, hexc("D9A86C"), 6)); m = Matrix.Translation(b) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4(); n = 16; br = lambda r, z, k=0: np.array([(m @ Vector(((r - (k if i % 2 else 0)) * math.cos(2 * math.pi * i / n), (r - (k if i % 2 else 0)) * math.sin(2 * math.pi * i / n), z)))[:] for i in range(n)]); bris, bl = hexc("3A3148"), hexc("6B5E80"); body += [rows([br(.02, -.045), br(.10, -.035, .012), br(.185, -.030, .030), br(.190, .010, .030), br(.11, .050, .012), br(.02, .060)], [bris, bl, hexc("8C7FA6"), bl, bris], closed=True), move_m(metal(lathe([(.020, -.075), (.036, -.07), (.036, -.03), (.02, -.02)], seg=8, caps=False)), m), move_m(metal(dome((0, 0, .055), (0, 0, 1), .030, BRIGHT, 8)), m)]
    h = melt(.03, ell((0, -.012, 1.205), (.125, .122, .128)), ell((0, -.045, 1.150), (.090, .080, .065))); head = [lit(cloth(h, 220, SKIN, h=.011), .7)]; head += features(h, (.048, .028), (0, -.15, 1.185), .0150, .026, hexc("E0704F"), .050, -.045, brow=HAIR, drop=-.046); head.append(bead((0, -.150, 1.195), (.019, .018, .016), color=hexc("D9875A"), seg=7)); head += [patch(h, (.060, -.14, 1.120), .018, hexc("6A4A48"), 9, 1.4, 20, .2, up=.0032), patch(h, (-.095, -.10, 1.235), .016, hexc("6A4A48"), 9, 1.3, -20, .2, up=.0032)]
    for s in (1, -1): head.append(bead((s * .126, .0, 1.190), (.018, .028, .034), color=mix(SKIN, hexc("E0704F"), .25), seg=7))
    for i in range(11): a = math.radians(48 + 264 * i / 10); head.append(bead((.112 * math.sin(a), -.110 * math.cos(a) + .010, 1.262 - .030 * (i % 2)), (.046, .046, .042), color=HAIR if i % 2 else hexc("41324A"), seg=6, rings=3))
    C, tip = (.012, .005, 1.275), (4, -9, 0); hat, hl = hexc("33365A"), hexc("53598A"); head += [lathe([(.115, -.004), (.205, .010), (.212, .020), (.200, .026), (.125, .020)], C, tip, hat, 14, caps=False, colors=[hexc("23253F"), hl, hl, hat]), lathe([(.122, .016), (.118, .09), (.126, .17), (.140, .235), (.136, .250), (.06, .262), (0, .258)], C, tip, hat, 14, caps=False, colors=[hat, hat, hl, hl, hat, hat]), lathe([(.125, .020), (.128, .024), (.125, .066), (.120, .070)], C, tip, hexc("E2493F"), 14, caps=False), box((.085, -.112, 1.405), (.055, .012, .060), (0, -2, 38), hexc("5B9F7A"), .004, 1)]
    S = (0, -.01, .93); Z = .885; arms = sleeves((.165, -.01, .935), (-.055, -.370, Z - .035), (.035, -.560, Z - .050), [.062, .056, .050], CO, SCF, hexc("4A4358"), .09, .10, 100, .042); x = -.02; clay = [hexc("A34C36"), hexc("C9693F"), hexc("DE8450"), hexc("E8935F")]; t = lambda o: metal(o, TIN, TIN_LIGHT, TIN_DARK)
    tool = [along([(.040, .06), (.058, .07), (.052, .14), (.060, .42), (.082, .45), (.084, .49), (.064, .50)], (x, 0, Z), 10, colors=[clay[0], clay[1], clay[2], clay[3], clay[3], clay[1]]), along([(.056, .075), (0, .07)], (x, 0, Z), 12, INK), t(along([(.050, .49), (.050, .57)], (x, 0, Z), 12))]
    cowl = path([(x, -.55, Z), (x, -.63, Z + .015), (x, -.70, Z + .030)], [.075, .100, .120], .03); cut = lambda p: p[:, 1] + .735 + .25 * (p[:, 2] - Z); lo, hi = np.array((x - .15, -.90, Z - .14)), np.array((x + .15, -.45, Z + .18)); V, T, C2 = mold(cowl, lo, hi, .011, 170, TIN, [(cut, None, .070)]); tool.append(t(skin(V, T, C2, normals(cowl, V)))); r = rim(V, T, lambda P: P[:, 1] < -.65); r = r[np.argsort(np.arctan2(r[:, 0] - x, r[:, 2] - Z - .03))]; mid = r.mean(0); tool += [t(rows([r - (r - mid) * .06 + (0, .012, 0), r + (r - mid) * .10, r + (r - mid) * .10 + (0, -.016, 0), r - (r - mid) * .06 + (0, -.016, 0)], [TIN], closed=True, flip=True)), rows([r - (r - mid) * .06 + (0, -.016, 0), mid + (r - mid) * .6 + (0, .10, 0), np.repeat(mid[None] + (0, .14, 0), len(r), 0)], [hexc("5E6E88"), INK], closed=True, flip=True)]
    tool += [t(box((x, -.655, Z + .165), (.012, .17, .085), (-8, 0, 0), bevel=0)), bead((x, -.60, Z + .215), .020, color=hexc("E2493F"), seg=7), tube([(x, .10, Z - .05), (x, .02, Z - .02), (x, -.07, Z)], .022, hexc("A8683C"), 7, steps=2)]
    wrap_up("mate_3", body, head, arms, tool, (0, 0, 1.08), S, .10, 1.15)


# ---- 4 The Captain --------------------------------------------------------------------------------------------------
def mate_4():
    """Broad, weathered, nine tenths moustache."""
    start("mate_4"); OR, OD, SKIN, CR, WH = hexc("EE6A35"), hexc("B8402C"), hexc("EBA37C"), hexc("F7E4B8"), hexc("FFFAF0"); body = legs(.145, .0, .36, hexc("3A4470"), hexc("2F7D74"), hexc("F2B233"), .060, 1.25)
    f = melt(.08, coat([(.366, .170), (.360, .290), (.355, .42), (.345, .58), (.340, .74), (.300, .90), (.180, 1.02)], squash=(1.08, .80), folds=6, deep=.010, top=.55, seed=3), both(ell((.27, -.01, .87), (.15, .14, .13))), ell((0, -.10, .62), (.29, .22, .24))); body += garment(f, .290, 300, OR, band=(OD, .035), wave=.004, k=6); body.append(ribbon(f, [(-.035, -.5, z) for z in (.32, .50, .68, .85, .97)], .010, OD, up=.006, steps=2))
    g = grow(f, .003); body += back_belt(f, .62, .5, hexc("F58248"), CR, .060) + [ribbon(f, [(0, .5, z) for z in (.32, .45, .59)], .010, OD, steps=2)]
    for z in (.45, .60, .75): body.append(ribbon(g, [(-.085, -.5, z), (-.035, -.5, z + .004), (.030, -.5, z)], .020, CR, steps=2, thick=.008)); body += [bead(onto(f, np.array([(.040, -.5, z)]))[0] - (0, .008, 0), (.030, .014, .013), (0, 8, 0), hexc("A8683C"), 6, 3)]
    for s in (1, -1): body.append(ribbon(g, [(s * .14, -.5, .425), (s * .20, -.45, .42), (s * .26, -.40, .425)], .075, hexc("F58248"), steps=1, thick=.007))
    body.append(lathe([(.12, .985), (.185, 1.000), (.195, 1.040), (.150, 1.085), (.02, 1.075)], (0, -.005, 0), (5, 0, 0), hexc("2E4A86"), 10, caps=False, colors=[hexc("22386B"), hexc("3A5CA3"), hexc("2E4A86"), hexc("22386B")]))
    h = melt(.04, ell((0, -.015, 1.200), (.160, .150, .165)), ell((0, -.05, 1.125), (.135, .110, .080))); head = [lit(cloth(h, 190, SKIN, h=.013), .78)]; head += features(h, (.058, .028), (0, -.18, 1.205), .0150, .036, hexc("E2614F"), 0, 0, drop=-.040); head.append(bead((0, -.185, 1.200), (.036, .034, .032), color=hexc("E8806A"), seg=9, rings=5))
    stache = melt(.02, *[path([(s * .012, -.172, 1.150), (s * .085, -.180, 1.130), (s * .165, -.155, 1.125), (s * .225, -.130, 1.165), (s * .245, -.125, 1.205)], [.036, .048, .038, .022, .008], .03) for s in (1, -1)]); head.append(lit(cloth(stache, 188, WH, h=.011), .65))
    for s in (1, -1): head += [ribbon(stache, [(s * .03, -.26, 1.160), (s * .10, -.26, 1.140), (s * .17, -.24, 1.135)], .005, hexc("CFC6D2"), steps=2, widths=[.002, .006, .002]), bead((s * .062, -.160, 1.262), (.042, .020, .016), (0, s * -10, 0), WH, 7, 4), bead((s * .160, -.005, 1.165), (.026, .045, .075), (0, 0, 0), WH, 7, 5), bead((s * .172, .0, 1.215), (.018, .028, .034), color=SKIN, seg=7)]
    beard = melt(.03, ell((0, -.095, 1.070), (.100, .070, .055)), ell((0, -.02, 1.09), (.145, .12, .045))); head.append(cloth(beard, 100, hexc("F3EBE6"), h=.014))
    crown = turned([(.182, .0), (.180, .06), (.155, .120), (.09, .155), (.02, .165)], (0, .014, 1.292), (-9, 0, 0), (1, 1), .006); brow = lambda p: p[:, 2] - 1.312 - .055 * np.clip((.012 - p[:, 1]) / .18, 0, 1) ** 2; head.append(cloth(crown, 170, CR, [(below(1.337), hexc("2E4A86")), (brow, None)], h=.013, fine=.06)); n = 16
    def edge(r, z, dz): return np.array([(r * math.sin(a) * 1.0, .012 - r * (1 + 4 * max(0, r - .176) * max(0, -math.cos(a))) * math.cos(a), z - dz * (.15 + .85 * max(0, -math.cos(a))) + .022 + .055 * max(0, math.cos(a)) ** 2) for a in [2 * math.pi * i / n for i in range(n)]])
    head.append(rows([edge(.176, 1.300, 0), edge(.225, 1.285, .03), edge(.275, 1.262, .10), edge(.283, 1.250, .11)], [CR, CR, hexc("E3C78E")], closed=True, flip=True)); head.append(rows([edge(.283, 1.250, .11), edge(.270, 1.250, .10), edge(.172, 1.280, 0), np.repeat([[0, .012, 1.345]], n, 0)], [hexc("C9A566"), hexc("9A7648")], closed=True, flip=True)); head.append(dome((0, .036, 1.460), (0, 0, 1), .022, hexc("E3C78E"), 8))
    S = (0, -.02, .90); Z = .86; arms = sleeves((.320, -.02, .900), (-.085, -.480, Z - .045), (.065, -.700, Z - .060), [.100, .086, .072], OR, CR, SKIN, .09, .12, 100, .056); x = -.02; br = lambda o: metal(o); wh = hexc("F4EFE2")
    tool = [br(along([(.030, -.06), (.050, -.058), (.054, -.045), (.046, -.03), (.034, .0), (.032, .10), (.034, .40)], (x, 0, Z), 9)), along([(.046, -.052), (.0, -.03)], (x, 0, Z), 12, INK)] + [br(along([(.034, y - .018), (.048, y - .012), (.048, y + .012), (.034, y + .018)], (x, 0, Z), 9)) for y in (.10, .30)]; horn = path([(x, -.38, Z), (x, -.50, Z + .005), (x, -.58, Z + .030), (x, -.64, Z + .050)], [.055, .075, .115, .150], .05); cut = lambda p: p[:, 1] + .665 + .12 * (p[:, 2] - Z); lo, hi = np.array((x - .19, -.86, Z - .17)), np.array((x + .19, -.33, Z + .24)); V, T, C2 = mold(horn, lo, hi, .013, 190, wh, [(lambda p: -p[:, 1] - .470, hexc("2E8C8C")), (cut, None, .082)]); tool.append(skin(V, T, C2, normals(horn, V))); r = rim(V, T, lambda P: P[:, 1] < -.6); r = r[np.argsort(np.arctan2(r[:, 0] - x, r[:, 2] - Z - .045))]; mid = r.mean(0)
    tool += [br(rows([r - (r - mid) * .05 + (0, .014, 0), r + (r - mid) * .09 + (0, .004, 0), r + (r - mid) * .09 + (0, -.016, 0), r - (r - mid) * .05 + (0, -.018, 0)], [BRIGHT], closed=True, flip=True)), rows([r - (r - mid) * .05 + (0, -.018, 0), mid + (r - mid) * .75 + (0, .05, 0), mid + (r - mid) * .35 + (0, .13, 0), np.repeat(mid[None] + (0, .15, 0), len(r), 0)], [hexc("E2493F"), hexc("B3323E"), hexc("5A1F30")], closed=True, flip=True)]
    for s in (1, -1): tool.append(br(tube([(x + s * .10, -.52, Z + .0), (x + s * .155, -.53, Z + .0), (x + s * .155, -.60, Z + .02), (x + s * .125, -.62, Z + .02)], .009, seg=5)))
    wrap_up("mate_4", body, head, arms, tool, (0, -.01, 1.06), S, .22, 1.10)


# ---- Nan ------------------------------------------------------------------------------------------------------------
def nan():
    """Small, upright, missing nothing."""
    start("nan"); CARD, CD, SK, SKD, SKIN, WH = hexc("E86A8A"), hexc("B8426A"), hexc("3B8C92"), hexc("25606E"), hexc("F7C9AC"), hexc("FBF6F4"); body = []
    for s in (1, -1): f = melt(.02, ell((s * .078, -.045, .034), (.056, .098, .040)), ell((s * .078, .02, .045), (.048, .05, .045))); body.append(sculpt(keep(.005, f, lambda p: .002 - p[:, 2]), (s * .078 - .09, -.17, -.01), (s * .078 + .09, .10, .12), .010, 96, hexc("F4B7C8"), [(below(.016), hexc("C97A94"))])); body.append(bead((s * .078, -.095, .082), (.030, .026, .022), color=WH, seg=7)); body.append(lit(tube([(s * .070, .015, .05), (s * .066, .01, .30)], .034, hexc("E8C4A8"), 7), .7))
    skirt = coat([(.224, .120), (.215, .225), (.205, .34), (.180, .48), (.150, .60), (.14, .68)], squash=(1, .86), folds=10, deep=.009, top=.60); body += garment(skirt, .225, 300, SK, band=(SKD, .032), wave=.003, k=10); g0 = grow(skirt, .0015)
    for z in (.335, .420): body.append(ribbon(g0, [(.26 * math.sin(a), -.24 * math.cos(a), z) for a in [2 * math.pi * i / 14 for i in range(14)]], .010, hexc("F2B233"), closed=True, steps=2))
    top = melt(.05, coat([(.180, .450), (.178, .535), (.175, .62), (.172, .74), (.155, .86), (.085, .945)], squash=(1, .84)), both(ell((.115, 0, .870), (.072, .068, .062))), both(ell((.058, -.095, .765), (.070, .055, .062)))); vee = lambda p: np.maximum(np.abs(p[:, 0]) - .012 - .30 * np.clip(p[:, 2] - .70, 0, .25), p[:, 1]); body += garment(top, .535, 420, CARD, [(vee, hexc("FFF3DC"))], band=(CD, .028), wave=.002, k=6); g = grow(top, .0015); body += [ribbon(g, [(s * .030, -.3, .56), (s * .022, -.3, .70), (s * .050, -.3, .80), (s * .090, -.2, .895), (s * .085, -.05, .945)], .020, CD, steps=3, thick=.003) for s in (1, -1)]; body += buttons(grow(top, .004), [(.026, -.3, z) for z in (.60, .665, .73)], .011, hexc("FFE39A"))
    body += [ribbon(g, [(s * .075, -.3, .640), (s * .105, -.3, .636), (s * .135, -.25, .640)], .052, hexc("F08AA4"), steps=2, thick=.004) for s in (1, -1)]; body.append(lit(tube([(0, 0, .92), (0, -.008, 1.02)], .045, SKIN, 8), .7))
    for i in range(11): a = math.radians(-100 + 200 * i / 10); body.append(bead((.070 * math.sin(a), -.015 - .072 * math.cos(a), .945 - .020 * math.cos(a)), .0105, color=WH, seg=6))
    L = path([(.160, .0, .885), (.215, -.03, .760), (.130, -.155, .690)], [.056, .050, .042], .04); body.append(sculpt(L, (.05, -.24, .60), (.30, .08, .97), .011, 120, CARD)); body.append(sculpt(melt(.015, ell((.085, -.178, .690), (.036, .030, .032)), cap((.10, -.18, .70), (.06, -.195, .715), .013, .011)), (.0, -.25, .62), (.16, -.10, .76), .008, 80, SKIN)); body.append(move_m(lathe([(.036, -.018), (.050, -.014), (.050, .014), (.036, .018)], seg=9, caps=False, color=CD), Matrix.Translation((.122, -.160, .690)) @ Vector((0, 0, 1)).rotation_difference(Vector((-.8, -.5, 0))).to_matrix().to_4x4()))
    h = melt(.04, ell((0, -.015, 1.130), (.128, .122, .125)), both(ell((.055, -.065, 1.085), (.058, .052, .050)))); head = [lit(cloth(h, 260, SKIN, h=.011), .7)]; head += features(h, (.046, .018), (0, -.16, 1.130), .0125, .030, hexc("F58A78"), .042, -.058, drop=-.040); head.append(bead((0, -.152, 1.118), (.018, .018, .016), color=hexc("F2A88E"), seg=7))
    hair = melt(.03, ell((0, .022, 1.165), (.142, .128, .128)), ell((0, .03, 1.295), (.070, .066, .058)), both(ell((.085, -.055, 1.215), (.062, .050, .042)))); lo, hi = span(hair); V, T, C = mold(hair, lo, hi, .011, 330, WH, [(lambda p: np.maximum(np.sqrt((p[:, 0] / .112) ** 2 + ((p[:, 2] - 1.105) / .105) ** 2) - 1, p[:, 1]), None, .03)]); head.append(skin(V, T, C, normals(hair, V))); lil = hexc("D6CCE2")
    for s in (1, -1): head += [ribbon(hair, [(s * .012, -.2, 1.232), (s * .065, -.2, 1.262), (s * .125, -.10, 1.225), (s * .150, .0, 1.170)], .005, lil, steps=3, widths=[.002, .006, .005, .002]), bead((s * .128, -.005, 1.105), (.016, .024, .030), color=hexc("F2B59A"), seg=7), bead((s * .131, -.012, 1.072), .009, color=hexc("FFE39A"), seg=6)]
    head += [ribbon(hair, [(.062 * math.cos(a), -.2 + .0 * a, 1.300 + .035 * math.sin(a)) for a in (2.6, 1.9, 1.2, .5, -.2)], .005, lil, steps=2, widths=[.002, .006, .006, .004, .002]), tube([(-.085, .02, 1.335), (.085, .03, 1.270)], .005, hexc("2E8C8C"), 5), bead((-.090, .02, 1.337), .010, color=hexc("F2B233"), seg=6)]
    for s in (1, -1): head.append(metal(tube([(s * .049 + .036 * math.cos(a), -.160 + .12 * abs(s * .049 + .036 * math.cos(a)) ** 1.0 * .6, 1.142 + .033 * math.sin(a)) for a in [2 * math.pi * i / 14 for i in range(14)]], .0042, seg=5, closed=True))); head.append(metal(tube([(s * .085, -.150, 1.145), (s * .122, -.085, 1.150), (s * .132, -.01, 1.135)], .0035, seg=4))); head.append(tube([(s * .130, -.02, 1.130), (s * .142, -.05, 1.05), (s * .120, -.06, .975)], .0028, hexc("F2AE3C"), 4, steps=2))
    head.append(metal(tube([(-.014, -.158, 1.145), (0, -.164, 1.150), (.014, -.158, 1.145)], .0040, seg=4)))
    A = path([(-.160, .0, .885), (-.222, -.02, .770), (-.205, -.110, .680)], [.056, .050, .042], .04); arm = [sculpt(A, (-.31, -.20, .58), (-.05, .08, .97), .011, 120, CARD), sculpt(melt(.015, ell((-.198, -.142, .655), (.032, .036, .034)), cap((-.19, -.15, .67), (-.165, -.165, .695), .013, .011)), (-.27, -.22, .58), (-.12, -.06, .74), .008, 90, SKIN), move_m(lathe([(.036, -.018), (.050, -.014), (.050, .014), (.036, .018)], seg=9, caps=False, color=CD), Matrix.Translation((-.203, -.112, .679)) @ Vector((0, 0, 1)).rotation_difference(Vector((.15, -.8, -.55))).to_matrix().to_4x4())]
    enlarge(head, (0, 0, .985), 1.30); [move(o, (0, 0, -.045)) for o in head]; parts = shed({"body": body, "head": head, "armR": arm}, floor=True); print("   ", [sum(tris(o) for o in p) for p in parts.values()]); finish("nan", parts, {"head": (0, 0, .940), "armR": (-.155, 0, .880)}, {"head": "body", "armR": "body"}, budget=3500, dist=.3); shots("nan_views", [(-25, 6, 1.15), (25, 12, 1.6), (150, 12, 1.1)], size=800)


if __name__ == "__main__":
    for name in wanted("mate_0", "mate_1", "mate_2", "mate_3", "mate_4", "nan"): globals()[name]()
