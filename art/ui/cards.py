"""Four postcards, one for each place, and their back."""
from draw import art
from ink import *
from things import *
from type import word, letters, path

W, H = 500, 340; X0, Y0, X1, Y1 = 20, 18, 480, 320


def card(name): return art('card_' + name, W, H, page='cards', scale=1.5, shadow=(5, 6, .42), ink=4, grain=1.2, amp=1.2)


def bands(s, y0, y1, a, b, n=7, amp=7):
    """A wet-into-wet sky in steps."""
    for k in range(n):
        y = y0 + (y1 - y0) * k / n; top = [(x, y + math.sin(x * .013 + k * 1.9) * amp * (k > 0) + math.sin(x * .04 + k * 4) * amp * .3 * (k > 0)) for x in range(X0 - 10, X1 + 20, 12)]
        s.raw(f'<path d="{d(top + [(X1 + 10, y1 + 34), (X0 - 10, y1 + 34)])}" fill="{mix(a, b, k / (n - 1))}"/>')


def hairs(s, box, color, n, opacity, dirn=2, w=2):
    x0, y0, x1, y1 = box; a = math.radians(dirn)
    for _ in range(n):
        x, y, l = s.r.uniform(x0, x1), s.r.uniform(y0, y1), s.r.uniform(18, 70); s.raw('<path d="M%.1f %.1fL%.1f %.1f" stroke="%s" stroke-width="%.1f" stroke-linecap="round" opacity="%.2f"/>' % (x, y, x + math.cos(a) * l, y + math.sin(a) * l, color, w * s.r.uniform(.6, 1.3), opacity * s.r.uniform(.5, 1)))


def rain(s, n, opacity=.5, slant=12, color=WHITE):
    for _ in range(n):
        x, y, l = s.r.uniform(X0, X1), s.r.uniform(Y0, Y1), s.r.uniform(9, 22); s.raw('<path d="M%.1f %.1fl%.1f %.1f" stroke="%s" stroke-width="1.7" stroke-linecap="round" opacity="%.2f"/>' % (x, y, l * slant / 40, l, color, opacity * s.r.uniform(.5, 1)))


def flock(s, items, ink=3):
    for x, y, r, k, t in items: brolly(s, x, y, r, k, t, ink=ink)


def title(s, text, size, x, y, fill, tilt=-4, drop_=INK):
    """Cut-out lettering, every letter at its own angle."""
    s.push(x, y, tilt); ls = letters(text, size, 0, 0, track=2)
    for pas in (0, 1):
        for i, (c, cs, l, r) in enumerate(ls):
            if not cs: continue
            a = [-3, 2, -1, 3, -2, 1][i % 6]; yy = [0, -3, 1, -2, 2, 0][i % 6]; cx = (l + r) / 2; q = path([turn(p, a, cx, -size * .35, dy=yy) for p in cs])
            if pas == 0: s.raw(f'<path d="{q}" fill="{drop_}" stroke="{drop_}" stroke-width="{size * .16:.1f}" stroke-linejoin="round"/><path d="{q}" fill="{drop_}" stroke="{drop_}" stroke-width="{size * .16:.1f}" stroke-linejoin="round" transform="translate(2.5 4)"/>')
            else: s.raw(f'<path d="{q}" fill="{fill}"/>')
    s.pop()


def begin(s):
    p = [(10, 9, 'c'), (250, 6), (490, 9, 'c'), (492, 170), (490, 330, 'c'), (250, 333), (10, 331, 'c'), (8, 170)]; s.shape(p, '#fffaf0', 4.5, brush=0, under=None); s.frame = rrect(X0 + 3, Y0 + 3, X1 - X0 - 6, Y1 - Y0 - 6, 4); s.clip(wobble(even(s.frame, True), True, 1, 4))
def end(s): s.unclip(); s.stroke(s.frame, 3.4, INK, True, amp=.8)


def mill(s, x, y, k, spin=20):
    s.push(x, y, 0, k); s.shape([(-26, 0, 'c'), (-17, -78), (17, -78), (26, 0, 'c')], '#f4e6c8', 4.4, shade=(8, 0, '#cdbf9f'), brush=1); s.shape([(-21, -76, 'c'), (0, -106), (21, -76, 'c')], CORAL, 4.4, shade=(5, 0), brush=0); s.shape(rrect(-7, -26, 14, 26, 5), '#7d5033', 3.6, brush=0); s.shape(ellipse(0, -52, 6), SKY, 3.4, brush=0)
    for a in range(4):
        q = spin + a * 90; s.stroke(turn([(0, -82), (0, -150)], q, 0, -82), 4.2); s.shape(turn([(3, -94, 'c'), (19, -94, 'c'), (17, -148, 'c'), (3, -148, 'c')], q, 0, -82), WHITE, 3.4, brush=0, amp=.4)
        for j in range(3): s.stroke(turn([(3, -106 - j * 13), (18, -106 - j * 13)], q, 0, -82), 2)
    s.shape(ellipse(0, -82, 6), BRASS, 3.6, brush=0); s.pop()


def reed(s, x, y, h, lean=6, col='#d9a33c', head=True):
    s.stroke([(x, y), (x + lean * .3, y - h * .5), (x + lean, y - h)], 3.6, INK); s.stroke([(x, y), (x + lean * .3, y - h * .5), (x + lean, y - h)], 1.8, col, amp=.2)
    if head: s.shape(rrect(x + lean - 4, y - h - 14, 8, 20, 4), '#8c5a36', 3, brush=0)


@card('0')
def bottom(s):
    """Soggy Bottom: a drowned meadow with a windmill, first thing in the drizzle."""
    begin(s); bands(s, Y0, 196, '#7fb0b4', '#ffe49a', 8); hairs(s, (X0, 40, X1, 180), WHITE, 34, .3)
    s.dot(330, 172, 26, '#fff3c4', opacity=.9); s.dot(330, 172, 40, '#fff3c4', opacity=.35)
    s.fill([(20, 196, 'c'), (20, 172), (90, 150), (170, 168), (260, 158), (350, 172), (430, 152), (482, 164), (482, 200, 'c')], '#8fb59a'); s.fill([(20, 200, 'c'), (20, 184), (110, 176), (210, 186), (330, 180), (482, 186), (482, 204, 'c')], '#6f9f7c')
    s.raw(f'<rect x="{X0}" y="194" width="470" height="130" fill="#8fc3bb"/>'); bands2 = [(196, '#f5dd9a', .75), (206, '#cfe0b2', .7), (222, '#a6d0bd', .7), (250, '#7db4b2', .8), (286, '#5f9ea3', .85)]
    for y, c, o in bands2: s.raw(f'<path d="{d([(x, y + math.sin(x * .05 + y) * 2) for x in range(10, 496, 8)] + [(490, 330), (10, 330)])}" fill="{c}" opacity="{o}"/>')
    s.fill([(312, 206, 'c'), (348, 206, 'c'), (340, 268), (320, 268)], '#fff3c4', .7); mill(s, 396, 204, .92, 24); s.fill([(374, 208, 'c'), (420, 208, 'c'), (413, 262), (398, 284), (381, 262)], '#f4e6c8', .75); s.fill([(380, 262), (398, 288), (414, 262)], CORAL, .6); hairs(s, (350, 218, 420, 284), '#93c6bd', 13, .9, 0, 3)
    for x, y, r in ((84, 168, 30), (112, 160, 25), (62, 178, 22)): s.shape(ellipse(x, y, r, r * .86), MOSS if x != 112 else LEAF, 4, shade=(4, 5), brush=1)
    s.shape([(84, 190), (92, 190), (94, 216, 'c'), (80, 216, 'c')], '#7d5033', 3.6, brush=0); s.stroke([(54, 216), (78, 219), (120, 216)], 3, WHITE, opacity=.8)
    for x in range(210, 300, 20): s.stroke([(x, 198), (x + 1, 214)], 4.6, INK); s.stroke([(x, 198), (x + 1, 214)], 2.2, WOOD, amp=0)
    s.stroke([(206, 203), (296, 205)], 4.6, INK); s.stroke([(206, 203), (296, 205)], 2.2, WOOD, amp=0)
    s.shape([(150, 262, 'c'), (164, 278), (250, 280), (276, 258, 'c'), (250, 266), (172, 268)], CORAL, 4, shade=(0, 5), brush=0); s.stroke([(148, 284), (200, 290), (286, 282)], 3, WHITE, opacity=.8)
    frog(s, 212, 270, .42, ink=9)
    for x, h, l in ((30, 92, 8), (44, 118, 10), (58, 80, 4), (440, 84, -8), (454, 120, -9), (470, 96, -12)): reed(s, x, 326, h, l)
    for x in range(22, 90, 9): s.stroke([(x, 328), (x + s.r.uniform(-8, 8), 280 + s.r.uniform(-14, 14))], 4, '#4f7f55')
    for x in range(412, 482, 9): s.stroke([(x, 328), (x + s.r.uniform(-8, 8), 284 + s.r.uniform(-14, 14))], 4, '#4f7f55')
    s.shape(ellipse(344, 296, 34, 10), LEAF, 3.8, brush=0); s.shape(star(352, 286, 9, 6, .6), ROSE, 3, brush=0); flock(s, [(252, 128, 25, 0, 16), (150, 122, 18, 2, -12), (332, 92, 13, 1, 20), (450, 60, 12, 0, -10)]); rain(s, 60, .5)
    title(s, 'SOGGY BOTTOM', 45, 34, 78, '#fff6dc'); end(s)


def house(s, x, y, w, h, wall, roof, k=0, lit=((0, 0), (1, 0))):
    """A terrace end poking out of the flood."""
    s.shape([(x, y, 'c'), (x, y - h, 'c'), (x + w / 2, y - h - w * .55, 'c'), (x + w, y - h, 'c'), (x + w, y, 'c')], wall, 4, shade=(6, 0), brush=1); s.shape([(x - 7, y - h + 5, 'c'), (x + w / 2, y - h - w * .62, 'c'), (x + w + 7, y - h + 5, 'c'), (x + w + 2, y - h + 13, 'c'), (x + w / 2, y - h - w * .46, 'c'), (x - 2, y - h + 13, 'c')], roof, 3.8, brush=0)
    for cx in (0, 1):
        on = (cx, k) != (0, 1); p = rrect(x + w * (.17 + cx * .42), y - h + 12, w * .26, 24, 3); s.shape(p, '#ffd469' if on else '#4d4b80', 3.4, brush=0); s.stroke([(x + w * (.30 + cx * .42), y - h + 13), (x + w * (.30 + cx * .42), y - h + 35)], 2); s.stroke([(x + w * (.17 + cx * .42), y - h + 24), (x + w * (.43 + cx * .42), y - h + 24)], 2)
def stack_(s, x, y, w=20, h=30, pots=2):
    s.shape(rrect(x, y - h, w, h, 2), '#b65a4c', 3.8, shade=(5, 0), brush=0); s.shape(rrect(x - 3, y - h - 5, w + 6, 8, 2), '#c9715c', 3.4, brush=0)
    for k in range(pots): s.shape([(x + 2 + k * w / pots, y - h - 5, 'c'), (x + 3 + k * w / pots, y - h - 17, 'c'), (x - 3 + (k + 1) * w / pots, y - h - 17, 'c'), (x - 2 + (k + 1) * w / pots, y - h - 5, 'c')], '#e39a63', 3, brush=0)


@card('1')
def row(s):
    """Chimney Row: everyone on their roofs at dusk, with the lamps on."""
    begin(s); bands(s, Y0, 214, '#5a4f93', '#ffb973', 8); hairs(s, (X0, 30, X1, 190), '#ffe1c0', 30, .22)
    s.dot(404, 70, 22, '#fff0c2'); s.dot(412, 64, 19, '#6b5b9b')
    for x, y in ((60, 48), (96, 112), (286, 40), (340, 96), (458, 120), (230, 92)): s.fill(star(x, y, 4.5, 4, .35), '#fff0c2')
    far = [(16, 214, 'c')]; r = s.r
    for k in range(16): x = 16 + k * 30; h = r.uniform(14, 40); far += [(x, 200 - h, 'c'), (x + 14, 186 - h, 'c'), (x + 28, 200 - h, 'c')]
    s.fill(far + [(494, 214, 'c')], '#7c5f9c')
    for x in range(30, 480, 37): s.raw(f'<rect x="{x}" y="{196 + (x % 3) * 3}" width="5" height="6" fill="#ffd469" opacity=".9"/>')
    stack_(s, 64, 148, 22, 22); stack_(s, 398, 132, 24, 26); stack_(s, 256, 150, 20, 24, 2); house(s, 34, 232, 98, 62, '#a9587a', '#5d4a8c'); house(s, 226, 232, 84, 56, '#5f86a8', '#8c3f5c', 1); house(s, 352, 232, 112, 70, '#c9785c', '#4f4a86'); house(s, 132, 236, 92, 44, '#d9a35c', '#75406b')
    for x, y, k in ((75, 92, .24), (268, 84, .3), (414, 66, .28)): s.fill(cloud(x + 10, y - 2, k * 1.3), '#d9c3e4', .75)
    s.raw(f'<rect x="{X0}" y="232" width="470" height="96" fill="#5a4d8e"/>')
    for y, c, o in ((233, '#ffb973', .55), (250, '#b06f93', .55), (276, '#5b4a8c', .6), (300, '#43407c', .8)): s.raw(f'<path d="{d([(x, y + math.sin(x * .06 + y) * 2) for x in range(10, 496, 8)] + [(490, 330), (10, 330)])}" fill="{c}" opacity="{o}"/>')
    for x, w in ((54, 24), (96, 24), (150, 22), (190, 22), (242, 20), (278, 20), (374, 28), (422, 28)):
        for k in range(5): s.raw(f'<path d="M{x + r.uniform(-4, 2):.1f} {240 + k * 11}h{w * r.uniform(.5, 1):.1f}" stroke="#ffd469" stroke-width="4" stroke-linecap="round" opacity="{.8 - k * .13:.2f}"/>')
    s.stroke([(132, 176), (182, 196), (232, 182)], 3.4); s.stroke([(310, 182), (332, 190), (354, 168)], 3.4)
    for x, y, c in ((142, 181, RED), (156, 187, BUTTER), (170, 191, TEAL), (184, 192, WHITE), (198, 190, CORAL), (213, 186, SKY), (318, 186, BUTTER), (332, 188, RED), (344, 178, TEAL)): s.shape([(x - 6, y, 'c'), (x + 6, y, 'c'), (x, y + 13, 'c')], c, 2.6, brush=0, amp=.3)
    s.shape([(170, 152), (182, 146), (194, 152), (196, 166, 'c'), (168, 166, 'c')], INK, 2, brush=0); s.shape([(171, 152, 'c'), (170, 141, 'c'), (177, 146, 'c'), (184, 141, 'c'), (184, 152, 'c')], INK, 2, brush=0); s.stroke([(196, 164), (207, 158), (205, 148)], 4)
    s.stroke([(332, 296), (331, 212)], 7); s.stroke([(332, 296), (331, 214)], 3, '#3f9f98', amp=.2); s.dot(331, 198, 30, '#ffd469', opacity=.28); s.shape([(321, 210, 'c'), (317, 190, 'c'), (345, 190, 'c'), (341, 210, 'c')], '#ffe695', 3.8, brush=0); s.shape([(313, 190, 'c'), (331, 176), (349, 190, 'c')], '#3f9f98', 3.6, brush=0)
    s.shape([(84, 282, 'c'), (96, 304), (186, 306), (206, 280, 'c'), (184, 288), (104, 290)], TEAL, 4, shade=(0, 6), brush=0); brolly(s, 158, 236, 36, 4, 7, ink=3.4); frog(s, 142, 293, .42, '#e8a33c', spots='#b86f2b', ink=9); s.stroke([(80, 308), (140, 314), (214, 306)], 3, WHITE, opacity=.6)
    flock(s, [(308, 128, 20, 5, 18), (206, 116, 14, 3, -14), (120, 132, 12, 4, 14), (452, 172, 13, 3, 20)]); title(s, 'CHIMNEY ROW', 46, 34, 80, '#ffe9b8'); end(s)


def wave(s, y, amp, color, foam, phase, k=.03, shade=-7):
    top = [(x, y - abs(math.sin(x * k + phase)) ** .8 * amp) for x in range(6, 500, 5)]; s.shape(top + [(498, 340), (4, 340)], color, 3.8, shade=(0, shade), brush=0, under=None)
    for x in range(20, 480, 26):
        yy = y - abs(math.sin(x * k + phase)) ** .8 * amp; s.stroke([(x, yy + 9), (x + 11, yy + 7 + s.r.uniform(-2, 3))], 3.4, foam, opacity=.85)


@card('2')
def gale(s):
    """Gale Point: the pier, the huts, the ferry lying down, and a great deal of weather."""
    begin(s); bands(s, Y0, 220, '#3d3868', '#e9789b', 8, 10)
    for x, y, k, c in ((90, 64, 1.05, '#5a4d86'), (240, 52, 1.3, '#4c4379'), (410, 70, 1.15, '#5f4f88'), (330, 100, .7, '#76598f'), (150, 110, .6, '#7c5c90')): s.fill(cloud(x, y, k), c); s.fill(cloud(x - 4, y - 5, k * .86), light(c, .12))
    bolt = [(330, 66, 'c'), (346, 68, 'c'), (334, 108, 'c'), (350, 108, 'c'), (316, 176, 'c'), (326, 124, 'c'), (312, 124, 'c')]; s.dot(330, 120, 60, '#ffe9b0', opacity=.16); s.shape(bolt, '#fff0a8', 3.4, brush=0, amp=.4)
    s.push(424, 204, -19); s.shape([(-62, -2, 'c'), (-50, 28), (46, 28), (70, -8, 'c')], '#f4efe2', 4, shade=(0, 8), brush=0); s.shape([(-34, -2, 'c'), (-30, -26, 'c'), (34, -28, 'c'), (42, -6, 'c')], WHITE, 3.8, brush=0); s.shape([(-4, -27, 'c'), (-2, -50, 'c'), (18, -51, 'c'), (20, -28, 'c')], RED, 3.8, shade=(5, 0), brush=0); s.raw(f'<path d="M-3 -42L19 -43" stroke="{CREAM}" stroke-width="5"/>'); s.stroke([(-56, 8), (58, 4)], 4, TEAL)
    for x in range(-24, 34, 14): s.dot(x, -14, 4, INK); s.dot(x, -14, 2.2, '#ffd469')
    s.pop(); wave(s, 238, 13, '#3c8b8b', WHITE, .4, .032)
    for x in (46, 78, 112, 146, 180, 212): s.stroke([(x, 186), (x + s.r.uniform(-5, 5), 256)], 7); s.stroke([(x, 186), (x, 250)], 2.8, WOOD, amp=.5)
    s.stroke([(46, 246), (78, 196), (112, 246), (146, 196), (180, 246), (212, 196)], 3.2); s.shape([(14, 178, 'c'), (110, 174), (232, 183, 'c'), (232, 194, 'c'), (110, 187), (14, 190, 'c')], WOOD, 4, shade=(0, 3), brush=0)
    for k, (x, c, y) in enumerate(((40, RED, 178), (86, TEAL, 177), (132, BUTTER, 178))):
        b = s.shape([(x, y, 'c'), (x, y - 36, 'c'), (x + 19, y - 56, 'c'), (x + 38, y - 36, 'c'), (x + 38, y, 'c')], WHITE, 3.8, brush=0); s.clip(b)
        for j in range(4): s.raw(f'<rect x="{x + j * 10}" y="{y - 60}" width="5" height="64" fill="{c}"/>')
        s.unclip(); s.stroke(b, 3.8, INK, True, amp=.3); s.shape(rrect(x + 12, y - 24, 14, 24, 2), dark(c, .3), 3.2, brush=0); s.shape([(x - 6, y - 33, 'c'), (x + 19, y - 61, 'c'), (x + 44, y - 33, 'c'), (x + 38, y - 30, 'c'), (x + 19, y - 50, 'c'), (x, y - 30, 'c')], dark(c, .12), 3.4, brush=0)
    s.stroke([(206, 184), (205, 104)], 6); s.stroke([(206, 184), (205, 106)], 2.4, WHITE, amp=.1)
    for k in range(5): s.shape([(207 + k * 17, 106 - k * 3 - 11 + k, 'c'), (224 + k * 17, 103 - k * 3 - 10 + k, 'c'), (224 + k * 17, 103 - k * 3 + 10 - k, 'c'), (207 + k * 17, 106 - k * 3 + 11 - k, 'c')], MARIGOLD if k % 2 == 0 else WHITE, 3.2, brush=0, amp=.3)
    wave(s, 272, 20, '#2f7580', WHITE, 1.4, .026); frog(s, 330, 268, .46, '#86c8d8', spots='#4b8ea6', mood='open', ink=8.6); s.shape([(284, 258, 'c'), (296, 282), (366, 282), (380, 256, 'c'), (352, 264), (312, 266)], BUTTER, 4, shade=(0, 5), brush=0); wave(s, 304, 22, '#265f70', WHITE, 2.6, .022)
    flock(s, [(270, 138, 22, 7, 28), (390, 130, 16, 6, 22), (452, 100, 13, 8, 34), (180, 92, 13, 6, 18), (118, 112, 10, 7, 24)]); rain(s, 80, .5, 34); title(s, 'GALE POINT', 48, 34, 82, '#ffd9e2'); end(s)


@card('3')
def eye(s):
    """The Eye: sun down the middle of the storm, and all the lost umbrellas going round."""
    begin(s); s.raw(f'<rect x="{X0}" y="{Y0}" width="470" height="310" fill="#7d6bb0"/>'); cx, cy = 262, 128
    for k in range(9):
        t = k / 8; rx, ry = 300 - t * 236, 210 - t * 172; c = mix('#8a72bd', '#f3a4b4', t * 2) if t < .5 else mix('#f3a4b4', '#ffdf92', t * 2 - 1); pts = [(cx + math.cos(a / 40 * 6.2832) * rx * (1 + .05 * math.sin(a * 1.9 + k)), cy + math.sin(a / 40 * 6.2832) * ry * (1 + .06 * math.sin(a * 2.3 + k * 2))) for a in range(40)]; s.fill(pts, c)
        for a in range(0, 360, 24): q = math.radians(a + k * 13); s.raw('<path d="%s" fill="none" stroke="%s" stroke-width="%.1f" stroke-linecap="round" opacity=".42"/>' % (d([(cx + math.cos(q + u * .05) * rx * .96, cy + math.sin(q + u * .05) * ry * .96) for u in range(5)], False), light(c, .5), 5 - t * 2.5))
    for r, o in ((62, .5), (44, .7), (27, 1)): s.dot(cx, cy, r, '#fff7d8', r * .72, o)
    for x0, x1, w in ((cx - 24, 150, 34), (cx + 4, 268, 46), (cx + 24, 382, 34)): s.raw(f'<path d="M{x0} {cy}L{x1 - w} 300L{x1 + w} 300L{x0 + 10} {cy}Z" fill="#fff3c4" opacity=".28"/>')
    for k, (x, y, q, c) in enumerate(((60, 262, 1.0, '#d9c4e6'), (190, 284, 1.1, '#f1d9e2'), (330, 282, 1.15, '#e6d0ea'), (456, 262, 1.0, '#cbb5e0'), (110, 306, 1.2, '#fbeee9'), (260, 314, 1.3, '#fff4ea'), (410, 308, 1.25, '#f4e2ec'))): s.shape(cloud(x, y, q), c, 3.6, shade=(0, -9, mix(c, '#a58cc8', .5)), brush=0)
    ring_ = [(a, 1.0) for a in range(0, 360, 27)] + [(a + 12, .74) for a in range(0, 360, 36)] + [(a + 5, .53) for a in range(0, 360, 45)]; cyc = [9, 0, 10, 4, 2, 11, 6, 5, 3, 8, 1]
    for i, (a, q) in enumerate(sorted(ring_, key=lambda v: v[1])):
        t = math.radians(a); x, y = cx + math.cos(t) * 196 * q, cy + 4 + math.sin(t) * 104 * q; r = 15 * q * q + 2.4
        if X0 + 16 < x < X1 - 14 and not (y < 92 and x < 250) and not (y > 190 and 190 < x < 340) and not (y > 168 and (x < 130 or x > 360)) and x < 444: brolly(s, x, y + r * .4, r, cyc[i % 11], 22 * math.cos(t + 1), ink=2.2 + q)
    s.push(96, 226, -9); s.shape(rrect(-17, -58, 34, 60, 3), RED, 4, shade=(4, 0), brush=0); s.shape(rrect(-11, -50, 9, 20, 2), '#ffd98a', 2.8, brush=0); s.shape(rrect(2, -50, 9, 20, 2), '#ffd98a', 2.8, brush=0); s.dot(10, -22, 2.6, BUTTER); s.stroke([(-24, 4), (25, 4)], 5); s.pop()
    s.push(424, 224, 10); s.shape([(-34, -14, 'c'), (-28, 8), (24, 10), (36, -18, 'c')], WHITE, 4, shade=(0, 6, '#c9c4dc'), brush=0); s.stroke([(-38, -14), (40, -18)], 5.4); s.stroke([(-24, 12), (-28, 20)], 4.4); s.stroke([(22, 13), (26, 21)], 4.4); s.stroke([(-28, -16), (-28, -28), (-18, -28)], 4); s.pop(); frog(s, 424, 218, .3, ink=11, mood='shut')
    s.push(264, 262); s.stroke([(0, 0), (1, -26)], 3.4); s.shape([(-9, 12, 'c'), (-7, -8), (0, -13), (7, -8), (9, 12, 'c')], BUTTER, 3.4, brush=0); s.shape(ellipse(0, -17, 5.5), '#f2c39c', 3, brush=0); s.pop(); brolly(s, 264, 228, 24, 12, 0, ink=3.2, shaft=False)
    title(s, 'THE EYE', 54, 36, 84, '#fff3cf'); end(s)


@card('back')
def back(s):
    """Face down until you get there."""
    p = [(10, 9, 'c'), (250, 6), (490, 9, 'c'), (492, 170), (490, 330, 'c'), (250, 333), (10, 331, 'c'), (8, 170)]; s.shape(p, '#f3e6c6', 4.5, brush=3, under=None); s.stroke([(250, 44), (251, 296)], 3, '#b59a6c')
    for k in range(5): s.stroke([(276, 178 + k * 28), (462, 178 + k * 28)], 2.6, '#b59a6c')
    word(s, 'POST CARD', 30, 130, 52, '#b59a6c', track=3)
    s.shape(rrect(392, 30, 72, 88, 2), '#fffaf0', 3.4, brush=0); s.shape(rrect(399, 37, 58, 74, 2), SKY, 2.8, brush=0); brolly(s, 428, 78, 22, 12, -6, ink=2.6)
    s.stroke(ellipse(362, 84, 36), 3.4, '#7d86ab', True, .9); s.stroke(ellipse(362, 84, 26), 2.4, '#7d86ab', True, .9)
    for k in range(4): s.stroke([(392, 62 + k * 13), (410, 58 + k * 13), (428, 66 + k * 13), (446, 60 + k * 13), (462, 64 + k * 13)], 2.8, '#7d86ab', opacity=.75)


@art('postmark', 190, 130, page='cards', scale=1.5, grain=3)
def postmark(s):
    """Red ink on a thin breath of cream, so that it reads on every sky."""
    s.push(66, 66, -12)
    for grow, c, o in ((5, CREAM, .75), (0, '#c8321f', .95)):
        s.stroke(ellipse(0, 0, 50), 5 + grow, c, True, o); s.stroke(ellipse(0, 0, 36), 3 + grow, c, True, o)
        for k in range(4): s.stroke([(54, -26 + k * 16), (74, -32 + k * 16), (92, -22 + k * 16), (112, -30 + k * 16)], 4 + grow, c, opacity=o)
        if grow: s.dot(0, 0, 33, CREAM, opacity=.8)
    word(s, 'BEEN', 25, 0, 8.5, '#c8321f'); s.pop()


@art('pin', 64, 76, shadow=(5, 5, .4))
def pin(s): s.stroke([(30, 40), (22, 70)], 6); s.stroke([(30, 40), (23, 67)], 2.4, STEEL, amp=0); s.shape(ellipse(34, 24, 19), RED, 5, shade=(4, 4), brush=0); s.glint([(24, 20), (28, 13), (35, 11)], 4.4)
