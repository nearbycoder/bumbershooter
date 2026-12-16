"""The kit roll itself: cloth, hems, pockets, labels, tags, studs, keys, and the small things on the HUD."""
import numpy as np
from draw import art, noise
from ink import *
from things import *
from type import word

SOFT = (3, 3, .34); LOW = (5, 5, .36)


def cloth(n=512, pitch=8):
    """A tile of waxed canvas in grey, tinted in the game."""
    y, x = np.mgrid[0:n, 0:n].astype(np.float32); u, v = x / pitch, y / pitch
    over = ((np.floor(u) + np.floor(v)) % 2) == 0
    warp = np.sin((u % 1) * np.pi) ** .6; weft = np.sin((v % 1) * np.pi) ** .6
    t = np.where(over, warp * (.86 + .14 * np.sin((v % 1) * np.pi)), weft * (.80 + .14 * np.sin((u % 1) * np.pi)))
    rng = np.random.default_rng(5); per = lambda c: (lambda g: np.asarray(__import__('PIL.Image', fromlist=['Image']).fromarray(np.tile(g, (3, 3))).resize((n * 3, n * 3), 3))[n:2 * n, n:2 * n])(rng.random((n // c, n // c)).astype(np.float32))
    threads = np.repeat(rng.random(n // pitch), pitch)[None, :] * .5 + np.repeat(rng.random(n // pitch), pitch)[:, None] * .5
    g = .80 + t * .13 + (threads - .5) * .10 + (per(64) - .5) * .12 + (per(16) - .5) * .05
    return (np.clip(np.dstack([g, g, g]), 0, 1) * 255).astype(np.uint8)


# ------------------------------------------------------------------ roll

@art('hem', 160, 52, border=(0, 8, 0, 8))
def hem(s):
    top = [(x, 7 + math.sin(x / 160 * 6.2832) * .8) for x in range(-4, 165, 4)]; bot = [(x, 45 + math.sin(x / 160 * 12.566 + 1) * .7) for x in range(-4, 165, 4)]
    s.fill(top + bot[::-1], LEATHER, smooth=False); s.fill([(x, y + 25) for x, y in top] + bot[::-1], LEATHERD, .35, smooth=False); s.fill(top + [(x, y + 6) for x, y in top][::-1], light(LEATHER, .35), .6, smooth=False)
    for y in (15, 37):
        for x in range(0, 160, 16): s.raw(f'<path d="M{x + 3} {y + 1.6}L{x + 12.5} {y + 1}" stroke="{INK}" stroke-width="4.4" stroke-linecap="round" opacity=".4"/><path d="M{x + 3} {y + .4 * (x % 3 - 1)}L{x + 12.5} {y - .3}" stroke="{CREAM}" stroke-width="3.2" stroke-linecap="round"/>')
    for l in (top, bot): s.raw(f'<path d="{d(l, False)}" stroke="{INK}" stroke-width="5" fill="none"/>')


@art('rollend', 150, 420, border=(0, 130, 0, 130), amp=.6)
def rollend(s):
    L, R, T, B = 24, 126, 34, 386
    s.fill([(x + 8, y + 10) for x, y in rrect(L, T, R - L, B - T, 20)], '#161a3c', .28)
    s.shape([(L, T, 'c'), (R, T, 'c'), (R, B, 'c'), (L, B, 'c')], '#f1e2bd', 5, brush=0, amp=0)
    for x, w, c, o in ((34, 6, RED, .9), (46, 3, NIGHT, .9), (60, 10, TEALD, .85), (74, 3, NIGHT, .9), (86, 6, RED, .9), (101, 3, NIGHT, .9), (113, 9, TEALD, .85)): s.raw(f'<rect x="{x - w / 2}" y="{T}" width="{w}" height="{B - T}" fill="{c}" opacity="{o}"/>')
    s.raw(f'<rect x="{R - 30}" y="{T}" width="28" height="{B - T}" fill="{INK}" opacity=".2"/><rect x="{L + 2}" y="{T}" width="11" height="{B - T}" fill="{INK}" opacity=".3"/><rect x="{L + 26}" y="{T}" width="9" height="{B - T}" fill="#fff" opacity=".35"/>')
    for x in (L, R): s.raw(f'<path d="M{x} {T}V{B}" stroke="{INK}" stroke-width="5"/>')
    for y, c in ((T, 1), (B, 0)):
        s.shape(ellipse(75, y, 51, 17), LEATHER if c else LEATHERD, 5, brush=0, amp=.5)
        if c:
            s.stroke([(75 + math.cos(a * .5) * (44 - a * 1.75), y + math.sin(a * .5) * (14 - a * .56)) for a in range(0, 25)], 3.4, '#f1e2bd', amp=.3)


@art('strap', 120, 300, shadow=LOW)
def strap(s):
    """A leather tie that hangs off the rolled end."""
    s.shape([(40, 12, 'c'), (78, 12, 'c'), (80, 120), (76, 220), (70, 270), (58, 288), (47, 268), (43, 190), (42, 100)], LEATHER, shade=(6, 0), brush=2, dirn=85)
    s.stitches([(50, 24), (52, 120), (53, 200), (57, 262)], width=3); s.stitches([(69, 24), (70, 120), (68, 200), (63, 262)], width=3)
    s.shape(rrect(27, 74, 66, 50, 10), BRASS, shade=(4, 3), brush=0); s.fill(rrect(41, 88, 38, 22, 4), LEATHERD); s.stroke(rrect(41, 88, 38, 22, 4), 4, INK, True); s.shape([(56, 80), (64, 80), (64, 116), (56, 116)], BRASSD, 4, brush=0)
    for y in (150, 178, 206): s.dot(60, y, 4.2, INK)


def pocketpath(w, h): return [(10, 16, 'c'), (w * .25, 12), (w * .5, 14), (w * .75, 12), (w - 10, 16, 'c'), (w - 9, h * .5), (w - 11, h - 24), (w - 24, h - 11), (w * .5, h - 10), (24, h - 11), (11, h - 24), (9, h * .5)]


@art('pocket', 168, 168, border=(60, 60, 60, 60), shadow=(4, 5, .45), amp=.5)
def pocket(s):
    """Grey, tinted to the cloth of the place."""
    p = pocketpath(168, 168); b = s.shape(p, '#eeeeee', 5, brush=0, line='#3a3f55', under=None)
    s.clip(b); s.raw('<rect x="0" y="0" width="168" height="40" fill="#fff" opacity=".9"/><path d="M0 40.5H168" stroke="#555a70" stroke-width="3" opacity=".75"/><rect x="0" y="146" width="168" height="22" fill="#4a4f66" opacity=".28"/>'); s.unclip()


@art('pocketstitch', 168, 168, border=(60, 60, 60, 60), grain=0)
def pocketstitch(s):
    def run(a, b, n):
        for i in range(n):
            t, u = (i + .22) / n, (i + .78) / n; s.raw('<path d="M%.1f %.1fL%.1f %.1f" stroke="%s" stroke-width="3" stroke-linecap="round"/>' % (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u, CREAM))
    run((12, 32), (156, 32), 9); run((20, 44), (20, 140), 6); run((148, 44), (148, 140), 6); run((36, 149), (132, 149), 6)
    for x in (20, 148): run((x, 141), (x + (16 if x < 80 else -16), 149), 1)


def running(s):
    """A needle that sews lines of running stitch: one for smooth lines, with the stitch length to suit."""
    def run(p, w=4.5, closed=False, gaps='12 10'): s.raw(f'<path d="{d(spline(p, closed), closed=closed)}" fill="none" stroke="{CREAM}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round" stroke-dasharray="{gaps}"/>')
    return run


def sewnbrolly(run, x, y, R, tilt=0):
    """An open umbrella in stitches, (x, y) is the middle of its rim."""
    c, q = math.cos(math.radians(tilt)), math.sin(math.radians(tilt)); at = lambda *p: [(x + (u * c - v * q) * R, y + (u * q + v * c) * R) for u, v in p]
    run(at((-1, 0), (-.87, -.56), (-.46, -.95), (0, -1.06), (.46, -.95), (.87, -.56), (1, 0)))
    run(at((-1, 0), (-.76, -.15), (-.5, -.02), (-.26, -.15), (0, -.02), (.26, -.15), (.5, -.02), (.76, -.15), (1, 0)))
    run(at((0, -1.06), (-.37, -.63), (-.5, -.02))); run(at((0, -1.06), (.37, -.63), (.5, -.02))); run(at((0, -1.24), (0, -1.06)))
    return at


@art('sewn', 220, 240, grain=0)
def sewn(s):
    """An umbrella in running stitch: the mark on a pocket that is still sewn shut."""
    run = running(s); at = sewnbrolly(run, 110, 118, 92); run(at((0, .09), (0, .78), (.04, 1.04), (.26, 1.09), (.39, .89)))


@art('sewn_frog', 420, 300, grain=0)
def sewn_frog(s):
    """Embroidery for a bare stretch of cloth: a frog sits out the rain on his pad."""
    run = running(s); at = sewnbrolly(run, 236, 110, 88, -12); run(at((0, .09), (0, 1.42)))
    run([(150, 186), (141, 160), (152, 138), (172, 140), (182, 156), (204, 156), (214, 140), (234, 138), (245, 160), (236, 186)])                        # two eyes and the brow between
    run([(150, 186), (136, 214), (142, 246)]); run([(236, 186), (250, 214), (244, 246)]); run([(160, 196), (178, 208), (194, 210), (212, 207), (228, 194)])
    run([(168, 248), (172, 226), (193, 218), (214, 226), (218, 248)]); run([(142, 246), (122, 232), (112, 246), (126, 258)]); run([(244, 246), (264, 232), (274, 246), (260, 258)])
    run([(196, 266), (60, 262), (40, 274), (110, 290), (240, 293), (340, 284), (356, 270), (300, 259), (250, 262)])
    for x, y in ((163, 160), (223, 160)): s.dot(x, y, 5, CREAM)
    for x, y in ((62, 60), (36, 128), (96, 124), (110, 40), (368, 60), (386, 130), (330, 168), (392, 206), (28, 206), (76, 196)): run([(x, y), (x - 7, y + 22)], gaps='40 1')


@art('sewn_boot', 420, 300, grain=0)
def sewn_boot(s):
    """The same for the crew: a boot on its way to somebody's umbrella."""
    run = running(s); at = sewnbrolly(run, 322, 104, 66, 28); run(at((0, .09), (0, .78), (.04, 1.04), (.26, 1.09), (.39, .89)))
    t = math.radians(-24); c, q = math.cos(t), math.sin(t); B = lambda *p: [(150 + (u * c - v * q) * 1.35, 186 + (u * q + v * c) * 1.35) + tuple(r) for u, v, *r in p]
    run(B((14, -38), (14, -14), (18, 6), (40, 14), (54, 23), (58, 34))); run(B((-34, -38), (-30, -18), (-35, 8), (-37, 34)))
    run(B((-38, -58, 'c'), (18, -58, 'c'), (17, -43, 'c'), (-38, -43, 'c')), closed=True); run(B((-40, 39, 'c'), (62, 39, 'c'), (60, 53, 'c'), (-40, 53, 'c')), closed=True)
    for x, y, l in ((84, 178, 62), (96, 214, 76), (116, 248, 60)): run([(x, y), (x - l, y + l * .44)])
    for r in (200, 236, 272, 308, 344): run([(262 + 13 * math.cos(math.radians(r - 45)), 168 + 13 * math.sin(math.radians(r - 45))), (262 + 34 * math.cos(math.radians(r - 45)), 168 + 34 * math.sin(math.radians(r - 45)))], gaps='40 1')


@art('recess', 120, 120, border=(40, 40, 40, 40), grain=0)
def recess(s):
    """The dark behind a pocket."""
    b = rrect(8, 8, 104, 104, 18); s.fill(b, '#14183a', .34); s.clip(b)
    for k in range(6): s.raw(f'<path d="{d([(x, y + 3 + k * 3) for x, y in b])}" fill="none" stroke="#0b0e28" stroke-width="{14 - k * 2}" opacity=".09"/>')
    s.unclip(); s.raw(f'<path d="{d(wobble(even(b, True), True, .8, 3))}" fill="none" stroke="#14183a" stroke-width="3" opacity=".55"/>')


@art('label', 128, 72, border=(28, 26, 28, 26), shadow=(2.5, 2.5, .4), amp=.8)
def label(s):
    s.shape([(9, 10, 'c'), (64, 8), (119, 9, 'c'), (120, 36), (119, 62, 'c'), (64, 63), (8, 62, 'c'), (9, 36)], '#fffdf6', 3, brush=0, under=None)


@art('strip', 160, 88, border=(52, 34, 52, 34), shadow=(3, 4, .4), amp=.8)
def strip(s):
    """Torn strip of paper for prompts."""
    p = [(14, 12, 'c'), (80, 9), (146, 12, 'c'), (140, 24, 'c'), (149, 36, 'c'), (141, 50, 'c'), (148, 62, 'c'), (143, 75, 'c'), (80, 78), (15, 75, 'c'), (20, 62, 'c'), (11, 50, 'c'), (19, 36, 'c'), (12, 24, 'c')]
    s.shape(p, '#fffdf6', 4, brush=0, under=None)


def tagpath(w, h): return [(10, h / 2 - 9, 'c'), (30, 9, 'c'), (w * .6, 8), (w - 10, 9, 'c'), (w - 9, h / 2), (w - 10, h - 11, 'c'), (w * .6, h - 10), (30, h - 11, 'c'), (10, h / 2 + 7, 'c')]


@art('tag', 190, 72, shadow=(3, 3, .42), amp=.7)
def tag(s):
    """Price tag in plain paper, for what is still too dear."""
    s.shape(tagpath(190, 72), '#fffdf6', 4, brush=0, under=None); s.shape(ellipse(32, 35, 9.5), '#f3c9a0', 2.6, brush=0); s.dot(32, 35, 4.6, INK)
@art('tag_lit', 190, 72, shadow=(3, 3, .42), amp=.7)
def tag_lit(s): s.shape(tagpath(190, 72), BUTTER, 4, brush=1, under=None, shade=(0, 5, '#eda83e')); s.shape(ellipse(32, 35, 9.5), LEATHER, 2.6, brush=0); s.dot(32, 35, 4.6, INK)


@art('tagfill', 190, 72, amp=.7, grain=1.6)
def tagfill(s):
    """What you have saved so far: a wash of paint over the tag."""
    s.fill([(x, y) for x, y, *_ in tagpath(190, 72)], '#ffffff', smooth=False); s.clip([(x, y) for x, y, *_ in tagpath(190, 72)]); s.marks([(10, 8), (180, 64)], '#d9d9d9', 2, 0, .5); s.unclip()


@art('string', 60, 60)
def string(s): s.stroke([(52, 50), (34, 46), (16, 30), (10, 12), (22, 8), (34, 22), (52, 46)], 3.4, '#b98a5a', amp=.6); s.stroke([(50, 48), (33, 43), (17, 28)], 1.4, '#e4c398', amp=.4)


@art('stud', 44, 44, shadow=(2, 2, .5))
def stud(s): s.shape(ellipse(21, 20, 14), BRASS, 3.5, shade=(-3, -3), brush=0); s.stroke(ellipse(21, 20, 7.5), 2.2, BRASSD, True, amp=.2); s.dot(17, 15, 3.4, WHITE, 2.4, .9)


@art('focus', 132, 132, border=(44, 44, 44, 44), grain=0)
def focus(s):
    """Tailor's chalk around whatever you are about to touch."""
    for k, (w, o, c) in enumerate(((13, .22, '#fff6c8'), (7, .95, '#ffe678'), (3, .9, '#fffdf0'))): s.raw(f'<path d="{d(wobble(even(rrect(12, 12, 108, 108, 24), True), True, 1.3 if k else .6, 7 + k))}" fill="none" stroke="{c}" stroke-width="{w}" opacity="{o}"/>')


@art('pip_on', 24, 36, grain=0)
def pip_on(s): s.raw(f'<path d="M9 28L15.5 8" stroke="{INK}" stroke-width="9.5" stroke-linecap="round" opacity=".55" transform="translate(1 1.6)"/><path d="M9 28L15.5 8" stroke="#fff" stroke-width="7" stroke-linecap="round"/><path d="M9.6 24L11.2 19M12 16.5L13.6 11.5" stroke="#000" stroke-width="1.6" opacity=".22" stroke-linecap="round"/>')


@art('pip_off', 24, 36, grain=0)
def pip_off(s): s.raw(f'<path d="M9 28L15.5 8" stroke="#11153a" stroke-width="2" stroke-dasharray="3 4" opacity=".5"/><circle cx="9" cy="28" r="2.7" fill="#11153a" opacity=".75"/><circle cx="15.5" cy="8" r="2.7" fill="#11153a" opacity=".75"/>')


def stamped(s, w, h, text, size, color, tilt):
    s.push(w / 2, h / 2, tilt); s.stroke(rrect(-w * .42, -h * .33, w * .84, h * .66, 10), 5, color, True, .9, amp=1.2); s.stroke(rrect(-w * .42 + 8, -h * .33 + 8, w * .84 - 16, h * .66 - 16, 6), 2, color, True, .8)
    word(s, text, size, 0, size * .35, color, track=2); s.pop()


@art('stamp_full', 190, 110, grain=3.2)
def stamp_full(s):
    """On a scrap of paper, because red ink drowns in the darker cloths."""
    s.push(95, 55, -9); s.shape([(-86, -40, 'c'), (0, -43), (85, -39, 'c'), (87, 0), (84, 41, 'c'), (0, 43), (-87, 39, 'c'), (-85, 0)], '#fffdf6', 3.4, brush=0, under=None); s.pop(); stamped(s, 190, 110, 'TIP TOP', 44, RED, -9)
@art('stamp_paid', 190, 110, grain=3.2)
def stamp_paid(s): stamped(s, 190, 110, 'PAID', 52, TEALD, -7)


@art('bulge', 120, 60, grain=0)
def bulge(s):
    for k in range(8): s.dot(60, 30, 56 - k * 5, '#0b0e28', 20 - k * 1.8, .07)


# ------------------------------------------------------------------ keys and pads

@art('key', 84, 84, border=(30, 30, 30, 28), shadow=(2, 2, .4), amp=.7)
def key(s):
    s.shape(rrect(8, 8, 68, 66, 15), '#d9c7a0', 4.5, brush=0); s.shape(rrect(13, 9, 58, 54, 12), '#fffbee', 2.6, brush=0, line='#8d7f6b', under=None)


def mouse(s, hot):
    p = [(38, 8), (60, 18), (66, 46), (62, 78), (38, 92), (14, 78), (10, 46), (16, 18)]; s.shape(p, '#fffbee', 4.5, brush=0)
    s.clip(p); s.fill([(0, 0, 'c'), (38, 0, 'c'), (38, 44, 'c'), (0, 44, 'c')] if hot else [(0, 0, 'c'), (1, 0, 'c'), (1, 1, 'c')], CORAL); s.unclip()
    s.stroke([(38, 10), (38, 44)], 4); s.stroke([(11, 44), (38, 46), (65, 44)], 4); s.shape(rrect(32, 18, 12, 20, 6), BUTTER if not hot else CREAM, 3, brush=0); s.stroke(p, 4.5, INK, True, amp=.4)


@art('mouse_fire', 76, 100, shadow=SOFT)
def mouse_fire(s): mouse(s, True)
@art('mouse_look', 130, 100, shadow=SOFT)
def mouse_look(s):
    s.push(27, 0); mouse(s, False); s.pop()
    for w, c in ((15, CREAM), (6.5, INK)):
        for sd in (-1, 1): s.stroke([(65 + sd * 44, 36, 'c'), (65 + sd * 54, 48, 'c'), (65 + sd * 44, 60, 'c')], w, c, amp=.3)


@art('pad', 80, 80, shadow=(2, 2, .4))
def pad(s): s.shape(ellipse(40, 38, 29), '#fffbee', 5, shade=(-3, -4, '#dccba6'), brush=0)
@art('trigger', 84, 76, shadow=(2, 2, .4))
def trigger(s): s.shape([(10, 62, 'c'), (10, 34), (22, 14), (44, 8), (68, 12), (75, 30), (74, 62, 'c')], '#fffbee', 5, shade=(-3, -4, '#dccba6'), brush=0)
@art('stick', 96, 96, shadow=(2, 2, .4))
def stick(s):
    s.shape(ellipse(48, 46, 25), '#fffbee', 5, shade=(-3, -4, '#dccba6'), brush=0); s.stroke(ellipse(48, 46, 15), 3, '#8d7f6b', True)
    for a in range(0, 360, 90): q = turn([(40, 9, 'c'), (48, 3, 'c'), (56, 9, 'c')], a, 48, 46); s.stroke(q, 4.5)


@art('dpad', 88, 88, shadow=(2, 2, .4))
def dpad(s):
    p = [(32, 8), (56, 8), (56, 32), (80, 32), (80, 56), (56, 56), (56, 80), (32, 80), (32, 56), (8, 56), (8, 32), (32, 32)]
    s.shape([(x, y - 2, 'c') for x, y in p], '#fffbee', 5, shade=(-3, -4, '#dccba6'), brush=0); s.shape([(36, 60, 'c'), (52, 60, 'c'), (44, 71, 'c')], CORAL, 2.6, brush=0)


@art('finger', 92, 104, shadow=SOFT)
def finger(s):
    """One finger in a mustard mitten."""
    s.shape([(30, 98, 'c'), (26, 74), (14, 56), (20, 46), (34, 52), (34, 22), (44, 12), (53, 22), (54, 46), (70, 48), (80, 60), (76, 80), (68, 98, 'c')], BUTTER, 5, shade=(4, 0)); s.stroke([(54, 46), (55, 60)], 3.5); s.stroke([(67, 50), (67, 62)], 3.5)
    s.stroke([(28, 14), (24, 6)], 4.5, CORAL); s.stroke([(44, 6), (44, 1)], 4.5, CORAL); s.stroke([(60, 14), (65, 6)], 4.5, CORAL)


# ------------------------------------------------------------------ HUD

@art('purse', 128, 128, shadow=LOW)
def purse(s): button(s, 63, 60, 52, BUTTER, 4, RED, 6)
@art('btn', 44, 44, shadow=(1.5, 1.5, .45), ink=3.4)
def btn(s): button(s, 22, 21, 17, BUTTER, 4, RED, 3.2)


@art('drop', 84, 124, ink=5, grain=.4)
def drop_(s): s.raw(f'<path d="{d(wobble(spline(drop(42, 82, 31), True), True, .7, 5))}" fill="none" stroke="{INK}" stroke-width="15" stroke-linejoin="round" opacity=".92"/><path d="{d(wobble(spline(drop(42, 82, 31), True), True, .7, 5))}" fill="none" stroke="{WHITE}" stroke-width="5.4" stroke-linejoin="round"/>')
@art('dropfill', 84, 124, grain=.4)
def dropfill(s): s.fill(drop(42, 82, 27), '#ffffff'); s.glint([(25, 80), (28, 92), (36, 100)], 5, '#ffffff')
@art('dropspot', 24, 24, grain=0)
def dropspot(s): s.dot(12, 12, 7.4, INK, opacity=.92); s.dot(12, 12, 3.8, WHITE)
@art('flare', 200, 200, grain=0)
def flare(s):
    for a in range(0, 360, 45):
        q = turn([(100, 24), (100, 8 if a % 90 else 2)], a, 100, 100); s.stroke(q, 13, INK, opacity=.92, amp=.3); s.stroke(q, 5.6, '#ffffff', amp=.2)
@art('boot_tiny', 44, 46, ink=3.4)
def boot_tiny(s): boot(s, 18, 23, .36, CORAL, ink=14)
@art('boot_gone', 44, 46, ink=3.4, grain=0)
def boot_gone(s):
    s.push(18, 23, 0, .36); s.stroke([(-30, -56, 'c'), (12, -56, 'c'), (13, 4), (30, 14), (50, 22), (54, 50, 'c'), (-34, 50, 'c'), (-33, 10)], 15, INK, True, .8); s.stroke([(-30, -56, 'c'), (12, -56, 'c'), (13, 4), (30, 14), (50, 22), (54, 50, 'c'), (-34, 50, 'c'), (-33, 10)], 6, WHITE, True, .8); s.pop()


@art('needle', 130, 40, shadow=(3, 2, .4))
def needle(s):
    s.shape([(8, 15), (20, 9), (40, 11), (96, 15), (124, 19, 'c'), (96, 22), (40, 25), (20, 27), (8, 22)], STEEL, 4, shade=(0, 4), brush=0); s.stroke([(17, 18), (33, 18)], 5, INK); s.glint([(48, 15), (90, 17)], 2.4)
@art('threadend', 40, 40)
def threadend(s): s.stroke([(38, 18), (22, 22), (12, 14), (18, 6), (26, 14), (14, 30), (4, 34)], 4.4, '#ffffff', amp=.5)
@art('stitch_on', 88, 18, grain=0)
def stitch_on(s):
    for i in range(4): x = i * 22; s.raw(f'<path d="M{x + 4.5} {9.6 + (i % 2) * .9}L{x + 17.5} {8.2 + (i % 3) * .5}" stroke="{INK}" stroke-width="10" stroke-linecap="round" opacity=".85"/><path d="M{x + 4.5} {9.6 + (i % 2) * .9}L{x + 17.5} {8.2 + (i % 3) * .5}" stroke="#fff" stroke-width="5.6" stroke-linecap="round"/>')
@art('stitch_off', 88, 18, grain=0)
def stitch_off(s):
    for i in range(4): x = i * 22; s.raw(f'<path d="M{x + 4.5} 9L{x + 17.5} 9" stroke="{INK}" stroke-width="5" stroke-linecap="round" opacity=".5"/>')
@art('red', 80, 80, shadow=(2, 2, .4), ink=3.6)
def red(s): brolly(s, 37, 43, 28, 12, 8, ink=3.6)
@art('wind', 72, 52, ink=5)
def wind(s):
    for q in ([(8, 20), (34, 20), (48, 14), (44, 5), (35, 9)], [(4, 32), (46, 32), (64, 26), (62, 14), (52, 15)], [(14, 43), (38, 43), (48, 47)]): s.stroke(q, 9.5, INK); s.stroke(q, 4.4, WHITE, amp=.4)
@art('spark', 60, 60, ink=4)
def spark(s): s.shape(star(30, 30, 25, 4, .34), BUTTER, 4, brush=0)
@art('ray', 300, 820, scale=.6, grain=1.2)
def ray(s):
    """One flat wedge of a sunburst. The near end melts away, because the brolly hangs there."""
    s.defs.append('<linearGradient id="g" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".2" stop-color="#fff"/><stop offset=".62" stop-color="#fff" stop-opacity=".8"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>')
    edge = lambda sd: [(150 + sd * (38 + (820 - y) / 820 * 104) + s.r.uniform(-2.5, 2.5), y) for y in range(820, -1, -40)]
    s.raw(f'<path d="{d(spline(edge(-1)) + spline(edge(1))[::-1])}" fill="url(#g)"/>')


@art('dotsoft', 64, 64, grain=0)
def dotsoft(s): s.defs.append('<radialGradient id="g"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient>'); s.raw('<circle cx="32" cy="32" r="31" fill="url(#g)"/>')
@art('glim', 64, 64, grain=.4)
def glim(s):
    """The firefly that knows what to buy next. Head up, lantern down."""
    s.shape(ellipse(32, 42, 12, 14), '#ffe98a', 4, shade=(-2, -3, '#ffc94a'), brush=0); s.glint([(26, 38), (26, 46)], 3); s.shape([(21, 32, 'c'), (32, 35), (43, 32, 'c'), (41, 20), (32, 15), (23, 20)], NIGHT, 4, brush=0)
    s.dot(28, 22, 3, WHITE); s.dot(36, 22, 3, WHITE); s.stroke([(28, 15), (24, 7), (19, 6)], 2.8, amp=.2); s.stroke([(36, 15), (40, 7), (45, 6)], 2.8, amp=.2)
@art('glim_wing', 44, 30, grain=0)
def glim_wing(s): p = [(4, 20), (16, 6), (34, 4), (41, 13), (30, 23), (14, 25)]; s.fill(p, WHITE, .8); s.stroke(p, 2.8, INK, True, .9, amp=.2)
@art('white', 8, 8, border=(2, 2, 2, 2), grain=0)
def white(s): s.raw('<rect width="8" height="8" fill="#fff"/>')


@art('swash', 1000, 300, scale=1, grain=1.5)
def swash(s):
    """One wide pass of a nearly dry brush behind the place's name."""
    for k in range(46):
        y = 34 + k * 5.1 + s.r.uniform(-2, 2); e = abs(k - 23) / 23; x0 = 40 + e * e * 90 + s.r.uniform(-20, 40); x1 = 960 - e * e * 150 + s.r.uniform(-70, 20)
        q = [(x0, y + 8), (x0 + 160, y), (500, y - 4), (x1 - 160, y - 2), (x1, y - 10)]; s.raw(f'<path d="{d(wobble(spline(q), False, 1.5, s.seed()), False)}" fill="none" stroke="#fff" stroke-width="{s.r.uniform(4.6, 8.5):.1f}" stroke-linecap="round" opacity="{s.r.uniform(.75, 1):.2f}"/>')


# ------------------------------------------------------------------ bigger paper

@art('luggage', 620, 330, scale=1.5, shadow=(6, 7, .42), amp=1.4, ink=5)
def luggage(s):
    """The label that swings in with a new kind of brolly."""
    p = [(22, 128, 'c'), (96, 20, 'c'), (340, 17), (598, 22, 'c'), (602, 160), (597, 304, 'c'), (340, 308), (96, 305, 'c'), (22, 198, 'c')]
    b = s.shape(p, CREAM, 5, brush=2, under=None, dirn=2); s.clip(b); s.stroke([(112, 38, 'c'), (582, 38, 'c'), (582, 288, 'c'), (112, 288, 'c'), (44, 188, 'c'), (44, 138, 'c')], 3.2, RED, True, .8); s.unclip()
    s.shape(ellipse(74, 163, 22), LEATHER, 4.5, brush=0); s.dot(74, 163, 10, '#1a1e42')


@art('cord', 340, 130, scale=1.5)
def cord(s):
    """From the eye of the label to the tip of the brolly, with a loop thrown over it."""
    for y, c in ((22, '#8a5c36'), (0, '#c4925f')):
        p = [(328, 44), (250, 84 + y * .5), (150, 88 + y), (70, 56 + y * .6), (34, 30 + y * .3)]; s.stroke(p, 10, INK); s.stroke(p, 5, c); s.stroke(p, 1.6, '#ecd0a4', opacity=.8)
    p = ellipse(22, 24, 15, 11, -20); s.stroke(p, 10, INK, True); s.stroke(p, 5, '#c4925f', True)


@art('sheet', 260, 260, scale=1.5, border=(80, 80, 80, 80), shadow=(6, 8, .42), amp=1.2, ink=5)
def sheet(s):
    b = s.shape([(16, 18, 'c'), (130, 14), (244, 17, 'c'), (247, 130), (243, 240, 'c'), (130, 244), (17, 241, 'c'), (14, 130)], '#fffaf0', 5, brush=0, under=None)


@art('clip', 260, 130, shadow=(4, 4, .45))
def clip(s):
    s.shape([(40, 60, 'c'), (64, 34), (196, 34), (220, 60, 'c'), (236, 112, 'c'), (24, 112, 'c')], STEEL, shade=(0, 8), brush=2, dirn=0); s.shape([(98, 40), (96, 18), (110, 8), (150, 8), (164, 18), (162, 40)], BRASS, shade=(5, 0), brush=0); s.dot(130, 24, 6, INK); s.stroke([(46, 88), (214, 88)], 3.5, dark(STEEL, .4))


def page(s, left):
    """One side of the ledger: ruled paper with a soft gutter."""
    w, h = 300, 300; e = (lambda x: x) if left else (lambda x: w - x)
    b = s.shape([(e(16), 18, 'c'), (e(150), 14), (e(296), 22, 'c'), (e(296), 284, 'c'), (e(150), 284), (e(17), 282, 'c'), (e(13), 150)], '#fff8e6', 5, brush=0, under=None); s.clip(b)
    for k in range(9): s.raw(f'<rect x="{e(300) - (0 if not left else k * 5 + 4)}" y="0" width="{k * 5 + 4}" height="300" fill="#6b5a4a" opacity=".035"/>')
    s.raw(f'<path d="M{e(296)} 20V286" stroke="{INK}" stroke-width="4" opacity=".7"/>'); s.unclip()


@art('page_l', 300, 300, border=(80, 80, 60, 80), shadow=(6, 6, .42), amp=1)
def page_l(s): page(s, True)
@art('page_r', 300, 300, border=(60, 80, 80, 80), shadow=(6, 6, .42), amp=1)
def page_r(s): page(s, False)
@art('rule', 120, 10, border=(8, 0, 8, 0), grain=0)
def rule(s): s.raw(f'<path d="M4 5.4L30 4.8L60 5.3L90 4.7L116 5.2" stroke="#8aa0b8" stroke-width="2.4" stroke-linecap="round" fill="none" opacity=".75"/>')


@art('bubble', 180, 130, border=(60, 50, 60, 50), shadow=(4, 5, .38), amp=1.0)
def bubble(s): s.shape([(40, 12), (90, 9), (140, 12), (168, 34), (170, 64), (165, 96), (140, 115), (90, 118), (40, 115), (14, 96), (10, 64), (13, 34)], '#fffdf6', 5, brush=0, under=None)
@art('tail', 60, 56)
def tail(s):
    p = [(58, 8, 'c'), (30, 20), (6, 48, 'c'), (34, 46), (58, 40, 'c')]; s.fill(p, '#fffdf6'); s.stroke([(50, 8, 'c'), (30, 20), (6, 48, 'c'), (34, 46), (52, 41, 'c')], 5); s.raw('<rect x="51" y="10" width="9" height="30" fill="#fffdf6"/>')


# ------------------------------------------------------------------ wireless

@art('wireless', 300, 270, shadow=LOW)
def wireless(s):
    for x in (70, 226): s.shape(rrect(x - 18, 238, 36, 18, 7), LEATHERD, brush=0)
    s.shape([(24, 240, 'c'), (20, 130), (44, 56), (104, 26), (150, 22), (196, 26), (256, 56), (280, 130), (276, 240, 'c'), (150, 246)], WOOD, shade=(12, 6, WOODD), brush=3)
    s.stroke([(38, 150), (48, 90), (90, 48)], 4, light(WOOD, .4), opacity=.8)
    s.shape([(48, 226, 'c'), (46, 134), (66, 78), (112, 52), (188, 52), (234, 78), (254, 134), (252, 226, 'c'), (150, 230)], '#f7e7c3', 4.5, brush=0)
    g = [(64, 206, 'c'), (64, 136), (80, 96), (112, 74), (160, 74, 'c'), (160, 206, 'c')]; b = s.shape(g, '#c96f55', 4.5, brush=0); s.clip(b)
    for k in range(-6, 22): s.raw(f'<path d="M{k * 11} 60L{k * 11 + 150} 210M{k * 11 + 150} 60L{k * 11} 210" stroke="{CREAM}" stroke-width="1.8" opacity=".5"/>')
    s.unclip(); s.stroke(g, 4.5, INK, True); s.shape(ellipse(206, 112, 32), CREAM, 4.5, brush=0)
    for k in range(9): a = math.radians(200 + k * 17.5); s.stroke([(206 + math.cos(a) * 23, 112 + math.sin(a) * 23), (206 + math.cos(a) * 28, 112 + math.sin(a) * 28)], 2.6, amp=0)
    for x, c in ((184, RED), (228, TEAL)): s.shape(ellipse(x, 182, 16), c, 4.5, shade=(-2, -3), brush=0); s.stroke([(x, 182), (x + 6, 172)], 3.4, CREAM)
@art('dialhand', 64, 64, ink=4)
def dialhand(s): s.stroke([(32, 36), (32, 10)], 4.4, RED); s.dot(32, 32, 5.5, INK)
@art('windkey', 76, 76, shadow=(2, 2, .4))
def windkey(s): s.shape(ellipse(22, 37, 15, 13), BRASS, 4.5, shade=(3, 3), brush=0); s.shape(ellipse(52, 37, 15, 13), BRASS, 4.5, shade=(3, 3), brush=0); s.dot(22, 37, 5.5, INK); s.dot(52, 37, 5.5, INK); s.shape(ellipse(37, 37, 8), BRASSD, 4, brush=0)
@art('aerial', 60, 170)
def aerial(s): s.stroke([(30, 164), (27, 110), (36, 70), (32, 22)], 10, INK); s.stroke([(30, 164), (27, 110), (36, 70), (32, 22)], 4.4, STEEL, amp=.5); s.shape(ellipse(32, 17, 11), CORAL, 4.5, brush=0)
@art('buzz', 70, 90, ink=5)
def buzz(s):
    for k, r in enumerate((20, 38, 56)): q = ellipse(4, 45, r, r * .9, 0, -42, 42); s.stroke(q, 10, INK, opacity=.85); s.stroke(q, 5, WHITE, amp=.4)


# ------------------------------------------------------------------ touch and switches

@art('ring', 300, 300, grain=0)
def ring(s):
    s.dot(150, 150, 132, '#1b2150', opacity=.2); s.stroke(ellipse(150, 150, 132), 10, INK, True, .5); s.stitches(ellipse(150, 150, 132), True, WHITE, 4.5, 16, 12)
@art('knob', 150, 150, shadow=(5, 5, .4))
def knob(s): s.shape(ellipse(74, 70, 58), '#fffaf0', 5, shade=(-5, -6, '#e3d3ad'), brush=0); s.stitches(ellipse(74, 70, 45), True, '#b9a37c', 3, 9, 7)
@art('round', 240, 240, shadow=(6, 7, .42))
def round_(s):
    """Big rubber-edged button, tinted."""
    s.shape(ellipse(119, 114, 101), '#ffffff', 6, shade=(-7, -9, '#d4d4dc'), brush=0, under=None); s.stroke(ellipse(119, 114, 84), 3.4, '#9a9db0', True, .7)
@art('track', 150, 70, shadow=(2, 2, .35))
def track(s): s.shape(rrect(12, 12, 124, 44, 21), '#ffffff', 5, shade=(0, -6, '#cfcfd8'), brush=0, under=None)
@art('thread', 120, 20, border=(12, 0, 12, 0), grain=0)
def thread(s): s.raw(f'<path d="M6 10H114" stroke="{INK}" stroke-width="11" stroke-linecap="round"/><path d="M6 10H114" stroke="#fff" stroke-width="5.6" stroke-linecap="round"/>')
@art('slot', 420, 130, shadow=(4, 5, .4))
def slot(s):
    """The big label on the title screen."""
    p = [(12, 62, 'c'), (44, 16, 'c'), (220, 12), (404, 15, 'c'), (408, 62), (403, 110, 'c'), (220, 114), (44, 111, 'c')]; s.shape(p, BUTTER, 6, brush=3, under=None, shade=(0, 8, '#eda83e')); s.shape(ellipse(44, 63, 11), LEATHER, 4, brush=0); s.dot(44, 63, 5, '#1a1e42')
