"""Things that turn up in more than one picture: boots, buttons, brollies, frogs, the bell."""
import math
from ink import *


def boot(s, x, y, k=1, color=MARIGOLD, trim=None, turn_=0, ink=None, sx=1):
    """A wellington, toe to the right, about 100 x 110 at k=1, (x, y) is its middle."""
    trim = trim or CREAM; s.push(x, y, turn_, k, sx); w = ink or s.ink
    leg = [(-30, -50, 'c'), (10, -50, 'c'), (11, -20), (13, 4), (30, 14), (48, 22), (52, 38, 'c'), (-32, 40, 'c'), (-33, 10), (-28, -20)]
    s.shape(leg, color, w, shade=(6, 0))
    s.shape(rrect(-35, 35, 90, 15, 7), trim, w * .85, brush=0)
    s.shape(rrect(-35, -56, 50, 15, 6), trim, w * .85, brush=0)
    s.glint([(-19, -32), (-20, -8), (-21, 14)], 5); s.glint([(28, 22), (40, 28)], 4)
    s.pop()


def button(s, x, y, r, color=BUTTER, holes=4, thread=RED, ink=None, spin=20):
    w = ink or s.ink
    s.shape(ellipse(x, y, r), color, w, shade=(-r * .1, -r * .12), amp=r * .02)
    s.stroke(ellipse(x, y, r * .68), max(2, w * .5), dark(color, .35), True, amp=r * .015)
    s.glint(ellipse(x, y, r * .83, None, 0, 195, 265), max(2.5, r * .09))
    c = [(x + math.cos(math.radians(spin + 45 + 90 * i)) * r * .3, y + math.sin(math.radians(spin + 45 + 90 * i)) * r * .3) for i in range(4)]
    if holes == 2: c = [c[0], c[2]]
    for hx, hy in c: s.dot(hx, hy, r * .125, INK)
    if holes == 4:
        for a, b in ((0, 2), (1, 3)): s.stroke([c[a], c[b]], r * .1, thread, amp=0)
    elif thread: s.stroke([c[0], c[1]], r * .13, thread, amp=0)


KINDS = [  # main, second
    (BUTTER, MARIGOLD), ('#3d4a7d', '#e9e6dc'), (RED, CREAM), ('#ef8fb0', '#fbe07a'), (TEAL, WHITE), ('#dd4334', WHITE), ('#f6c9c4', '#fdf2e2'),
    ('#5c6488', '#f9d95c'), (LILAC, '#e8c9ee'), ('#59b8c4', '#f07c5a'), ('#1f8a83', '#7ecb6a'), ('#2c3472', '#f9e08a'), ('#d8392d', '#f0b24a')]


def brolly(s, x, y, R, kind=0, tilt=0, shaft=True, ink=None, underside=True):
    """An open umbrella seen from the side. (x, y) is the middle of the rim."""
    w = ink or s.ink; a, b = KINDS[kind]; s.push(x, y, tilt); H = R * (.98 if kind in (5, 8) else .82)
    if shaft:
        col = {3: '#e8c48c', 1: WOODD, 11: '#8d86c9'}.get(kind, WOOD); t = R * .075
        if kind == 8:
            for i, tx in enumerate((-.62, -.3, .05, .36, .66)):
                pts = [(tx * R + math.sin(q * 1.7 + i) * R * .07, q * R * .2) for q in range(0, 5 + (i % 2))]
                s.stroke(pts, w * 1.5, INK, amp=.6); s.stroke(pts, w * .8, light(a, .4), amp=.2)
        s.shape([(-t, -R * .2, 'c'), (t, -R * .2, 'c'), (t, R * .78), (t * .9, R * .84), (-t * .9, R * .84), (-t, R * .78)], col, w * .8, brush=0)
        if kind != 3:
            hook = [(0, R * .8), (0, R * .95), (R * .05, R * 1.06), (R * .16, R * 1.09), (R * .26, R * 1.02), (R * .28, R * .92)]
            s.stroke(hook, R * .17 + w * .9, INK, amp=.3); s.stroke(hook, R * .17 - w * .5, {1: WOODD, 2: CREAM, 4: CORAL, 11: LILAC}.get(kind, col), amp=.2)
    ang = [-90, -55, -19, 19, 55, 90]; ends = [(R * math.sin(math.radians(q)), R * .13 * math.cos(math.radians(q))) for q in ang]
    def rib(i, n=12):
        ex, ey = ends[i]; out = []
        for k in range(n + 1):
            q = math.radians(90 * k / n); out.append((ex * math.sin(q), -H + (H + ey) * (1 - math.cos(q))))
        return out
    def scallop(i, n=8):
        p, q = ends[i], ends[i + 1]; dip = R * .085 * (1 if kind != 5 else .1)
        return [(p[0] + (q[0] - p[0]) * k / n, p[1] + (q[1] - p[1]) * k / n - math.sin(math.pi * k / n) * dip) for k in range(n + 1)]
    rim = [p for i in range(5) for p in scallop(i)[:-1]] + [ends[5]]
    dome = rib(0)[::1] + rim[1:] + rib(5)[::-1][1:]
    dome = even(dome, True, 3)
    if underside:
        s.shape(ellipse(0, R * .02, R * .97, R * .14), dark(a, .5), w * .8, brush=0)
    s.raw(f'<path d="{d(dome)}" fill="{CREAM}"/>'); s.clip(dome)
    for i in range(5):
        panel = rib(i) + scallop(i)[1:] + rib(i + 1)[::-1][1:]
        col = a
        if kind in (2, 0): col = a if i % 2 == 0 else b
        if kind == 6: col = a if i % 2 == 0 else mix(a, b, .55)
        if kind == 8: col = mix(a, b, .2 + .15 * (i % 2))
        if kind == 9: col = ['#5ab9c5', '#f2b03f', '#e7654f', '#79b85a', '#8c62ad'][i]
        if kind == 12: col = [a, dark(a, .12), a, light(a, .1), dark(a, .1)][i]
        if i >= 3: col = dark(col, .13 if i == 3 else .2)
        if i == 0: col = light(col, .1)
        s.raw(f'<path d="{d([(px + s.miss[0], py + s.miss[1]) for px, py in panel])}" fill="{col}"/>')
    if kind == 1:
        for i in range(21):
            q = -R + 2 * R * i / 20; s.stroke([(q * math.sin(math.radians(90 * k / 8)), -H + (H + R * .12) * (1 - math.cos(math.radians(90 * k / 8)))) for k in range(9)], 2.0, '#c9cfe4', opacity=.75, amp=.2)
    if kind in (4, 5):
        for px, py, pr in ((-.62, -.28, .12), (-.25, -.55, .13), (-.2, -.12, .11), (.16, -.34, .14), (.52, -.5, .1), (.58, -.1, .12), (.08, -.74, .09), (-.86, -.04, .08), (.86, -.06, .07)):
            if kind == 5: s.dot(px * R, py * R - R * .05, pr * R * 1.25, WHITE, pr * R * 1.05)
            else: s.dot(px * R, py * R, pr * R, WHITE)
    if kind == 3:
        for px, py in ((-.55, -.25), (0, -.4), (.5, -.22)):
            for q in range(5): s.dot(px * R + math.cos(q * 1.257) * R * .1, py * R + math.sin(q * 1.257) * R * .1, R * .075, b)
            s.dot(px * R, py * R, R * .06, CORAL)
    if kind == 7:
        s.fill([(R * .06, -R * .7, 'c'), (R * .26, -R * .66, 'c'), (R * .08, -R * .38, 'c'), (R * .28, -R * .38, 'c'), (-R * .12, R * .1, 'c'), (-R * .02, -R * .24, 'c'), (-R * .2, -R * .22, 'c')], b)
    if kind == 10:
        for px, py, q in ((-.7, -.1, .13), (-.36, -.16, .15), (0, -.18, .16), (.37, -.16, .15), (.71, -.1, .13), (-.22, -.52, .11), (.22, -.52, .11)):
            s.dot(px * R, py * R, q * R, b, q * R * 1.25); s.dot(px * R, py * R + q * R * .1, q * R * .66, '#2d56a8', q * R * .85); s.dot(px * R, py * R + q * R * .2, q * R * .3, BUTTER)
    if kind == 11:
        for px, py, q in ((-.7, -.15, .03), (-.45, -.42, .045), (-.3, -.08, .03), (.02, -.6, .035), (.1, -.2, .05), (.45, -.1, .035), (.72, -.18, .03), (.55, -.45, .03), (-.1, -.36, .025)):
            s.fill([(px * R + math.cos(math.radians(k * 36 - 90)) * q * R * (2.3 if k % 2 == 0 else .9), py * R + math.sin(math.radians(k * 36 - 90)) * q * R * (2.3 if k % 2 == 0 else .9), 'c') for k in range(10)], b)
        s.dot(.3 * R, -.48 * R, .13 * R, b); s.dot(.36 * R, -.52 * R, .115 * R, dark(a, .13))
    if kind == 12:
        for px, py, q, col, tn in ((-.45, -.2, .17, '#f0b24a', 12), (.14, -.45, .15, '#6fae9c', -14), (.4, -.04, .15, '#f4e3bd', 8), (-.1, .0, .12, '#4c62a6', -6), (-.22, -.62, .1, '#e58f9c', 20)):
            sq = turn([(px * R - q * R, py * R - q * R, 'c'), (px * R + q * R, py * R - q * R, 'c'), (px * R + q * R, py * R + q * R, 'c'), (px * R - q * R, py * R + q * R, 'c')], tn, px * R, py * R)
            s.fill(sq, col); s.stitches([p[:2] for p in sq], True, INK, 1.8, 5, 4)
    s.marks([(-R * .9, -H), (R * .2, 0)], light(a, .5), 1, -50, .45); s.unclip()
    for i in range(1, 5): s.stroke(rib(i), w * .45 if kind != 9 else w * .8, INK if kind == 9 else dark(a, .55), opacity=.85, amp=.4)
    s.stroke(dome, w, INK, True, amp=.5)
    if kind == 6:
        for i in range(11):
            q = math.radians(-90 + 18 * i); s.shape(ellipse(R * math.sin(q) * .98, R * .13 * math.cos(q) + R * .05, R * .12), WHITE if i % 2 else b, w * .6, brush=0)
    s.shape([(-R * .045, -H + R * .02, 'c'), (-R * .03, -H - R * .16), (R * .03, -H - R * .16), (R * .045, -H + R * .02, 'c')], {3: '#e8c48c', 5: WHITE}.get(kind, BRASS), w * .75, brush=0)
    s.glint([(p[0] * .82, -H * .82 + (p[1] + H) * .82) for p in rib(1)[4:9]], max(2.5, R * .05), opacity=.75)
    s.pop()


def closed(s, x, y, L, kind=0, tilt=0, ink=None):
    """A folded umbrella standing on its spike: (x, y) is the spike tip, L its length."""
    w = ink or s.ink; a, b = KINDS[kind]; s.push(x, y, tilt); q = L * .085
    s.shape([(-L * .012, 0, 'c'), (L * .012, 0, 'c'), (L * .02, -L * .12, 'c'), (-L * .02, -L * .12, 'c')], BRASS, w * .7, brush=0)
    s.stroke([(0, -L * .6), (0, -L * .86)], L * .035 + w, INK, amp=.2); s.stroke([(0, -L * .6), (0, -L * .86)], L * .035 - w * .3, WOOD, amp=.1)
    hook = [(0, -L * .82), (0, -L * .92), (L * .035, -L * .985), (L * .085, -L * .985), (L * .115, -L * .93), (L * .112, -L * .88)]
    s.stroke(hook, L * .06 + w * .9, INK, amp=.2); s.stroke(hook, L * .06 - w * .5, {1: WOODD, 2: CREAM, 4: CORAL, 11: LILAC}.get(kind, WOOD), amp=.1)
    s.shape([(-L * .02, -L * .1, 'c'), (L * .02, -L * .1, 'c'), (q * .95, -L * .34), (q * 1.1, -L * .6), (q * .5, -L * .68, 'c'), (0, -L * .655), (-q * .5, -L * .68, 'c'), (-q * 1.1, -L * .6), (-q * .95, -L * .34)], a, w, shade=(4, 0))
    s.stroke([(0, -L * .13), (q * .25, -L * .35), (q * .2, -L * .63)], w * .5, dark(a, .5)); s.stroke([(-L * .006, -L * .15), (-q * .45, -L * .35), (-q * .5, -L * .6)], w * .4, dark(a, .5))
    s.stroke([(-q * 1.02, -L * .43), (0, -L * .41), (q * 1.02, -L * .45)], w * 1.1, b if kind != 5 else WHITE); s.pop()


def frog(s, x, y, k=1, skin=LEAF, belly='#f3eab8', spots=MOSS, mood='smug', ink=None, cheeks=True, sx=1, arms=True, look=(2, 0)):
    """A round, pleased frog sitting square to us, about 120 wide at k=1; (x, y) is the middle of its bottom."""
    w = ink or s.ink; s.push(x, y, 0, k, sx)
    for sd in (-1, 1):
        s.shape([(sd * 26, -38), (sd * 56, -46), (sd * 68, -22), (sd * 60, -4), (sd * 30, -2)], dark(skin, .1), w, brush=0)
        s.shape([(sd * 36, -10), (sd * 60, -13), (sd * 76, -5), (sd * 74, 2), (sd * 50, 4), (sd * 34, 2)], skin, w * .9, brush=0)
    s.shape([(0, -98), (34, -92), (54, -70), (54, -34), (40, -6), (0, 1), (-40, -6), (-54, -34), (-54, -70), (-34, -92)], skin, w, shade=(7, 5), brush=1)
    s.clip([(0, -98), (34, -92), (54, -70), (54, -34), (40, -6), (0, 1), (-40, -6), (-54, -34), (-54, -70), (-34, -92)])
    s.fill(ellipse(0, -18, 33, 30), belly)
    for px, py, r in ((-43, -50, 6), (44, -44, 7), (38, -28, 4), (-46, -32, 4), (0, -92, 6), (14, -86, 4)): s.dot(px, py, r, spots, r * .8)
    s.unclip()
    if arms:
        for sd in (-1, 1): s.shape([(sd * 24, -34), (sd * 35, -34), (sd * 34, -8), (sd * 38, 1), (sd * 18, 1), (sd * 24, -10)], skin, w * .8, brush=0)
    for sd in (-1, 1):
        s.shape(ellipse(sd * 27, -96, 20, 20), skin, w, brush=0); s.shape(ellipse(sd * 27, -97, 13.5), WHITE, w * .6, brush=0, under=None)
        if mood == 'shut': s.fill(ellipse(sd * 27, -97, 13.5), skin); s.stroke([(sd * 27 - 12, -96), (sd * 27, -90), (sd * 27 + 12, -96)], w * .7)
        else: s.dot(sd * 27 + look[0], -96 + look[1], 7.5, INK, 8.5); s.dot(sd * 27 + look[0] + 3, -100 + look[1], 2.6, WHITE)
        if mood == 'smug': s.clip(ellipse(sd * 27, -97, 13.5)); s.raw(f'<rect x="{sd * 27 - 16}" y="-114" width="32" height="11" fill="{skin}"/>'); s.unclip(); s.stroke([(sd * 27 - 13, -102.5), (sd * 27 + 13, -102.5)], w * .6)
        if cheeks: s.dot(sd * 40, -64, 7, ROSE, 5, .9)
    m = {'smug': [(-36, -70), (-22, -60), (0, -57), (24, -60), (39, -72)], 'shut': [(-32, -68), (-16, -59), (0, -57), (16, -59), (32, -68)], 'open': [(-32, -70), (0, -62), (32, -70)]}[mood]
    if mood == 'open': s.shape([(-30, -70, 'c'), (0, -65), (30, -70, 'c'), (20, -50), (0, -44), (-20, -50)], '#a03a44', w * .8, brush=0); s.fill([(-12, -52), (0, -56), (12, -52), (0, -46)], CORAL)
    else: s.stroke(m, w * .85)
    s.pop()


def bell(s, x, y, k=1, color=BUTTER, tilt=0, ink=None):
    """A brass shop bell, about 100 tall at k=1, hanging from (x, y)."""
    w = ink or s.ink; s.push(x, y, tilt, k)
    s.stroke(ellipse(0, 8, 10), w * 1.9, INK, True); s.stroke(ellipse(0, 8, 10), w * .7, BRASSD, True)
    s.shape(ellipse(4, 88, 11), BRASSD, w, brush=0)
    s.shape([(-12, 20), (12, 20), (28, 42), (33, 66), (48, 82, 'c'), (-48, 82, 'c'), (-33, 66), (-28, 42)], color, w, shade=(7, 3, BRASSD))
    s.stroke([(-38, 70), (0, 74), (38, 70)], w * .5, dark(color, .4)); s.glint([(-17, 34), (-23, 50), (-25, 62)], 6); s.pop()


def star(x, y, r, n=5, inner=.45, spin=-90): return [(x + math.cos(math.radians(spin + 180 * k / n)) * r * (1 if k % 2 == 0 else inner), y + math.sin(math.radians(spin + 180 * k / n)) * r * (1 if k % 2 == 0 else inner), 'c') for k in range(2 * n)]


def drop(x, y, r, stretch=1.75):
    """Raindrop outline: round at the bottom, point at the top."""
    return [(x, y - r * stretch, 'c'), (x + r * .52, y - r * .78), (x + r * .97, y - r * .02), (x + r * .7, y + r * .72), (x, y + r), (x - r * .7, y + r * .72), (x - r * .97, y - r * .02), (x - r * .52, y - r * .78)]


def cloud(x, y, k): return [(x - 60 * k, y + 8 * k), (x - 58 * k, y - 14 * k), (x - 34 * k, y - 22 * k), (x - 20 * k, y - 42 * k), (x + 12 * k, y - 42 * k), (x + 28 * k, y - 24 * k), (x + 54 * k, y - 20 * k), (x + 62 * k, y + 4 * k), (x + 40 * k, y + 14 * k), (x - 40 * k, y + 15 * k)]
