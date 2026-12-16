"""Upgrade, tab, menu and weather icons. One family, 96 x 96, shown between 48 and 110."""
from draw import art
from ink import *
from things import *
from type import word

SH = (2.5, 2.5, .36)


def icon(name, w=96, h=96, ink=5): return art('icon_' + name, w, h, shadow=SH, ink=ink)


def speed(s, pts, w=4.4):
    for a, b in pts: s.stroke([a, b], w, amp=.4)


@icon('vane')
def vane(s):
    s.stroke([(48, 92), (47, 40)], 8); s.stroke([(48, 90), (47, 42)], 3, WOOD, amp=.2); s.stroke([(30, 62), (66, 60)], 5.5)
    s.dot(29, 62, 5, INK); s.dot(67, 60, 5, INK)
    s.shape([(10, 30, 'c'), (26, 38, 'c'), (64, 34, 'c'), (64, 22, 'c'), (90, 38, 'c'), (66, 56, 'c'), (65, 45, 'c'), (28, 49, 'c'), (12, 58, 'c'), (20, 44, 'c')], MARIGOLD, shade=(0, 4)); s.shape([(37, 22), (48, 8), (59, 20, 'c'), (48, 23)], CORAL, 4, brush=0); s.stroke([(48, 23), (47, 32)], 4)


@icon('rate_sky')
def rate_sky(s): brolly(s, 56, 44, 30, 0, 14, ink=4.4); speed(s, [((6, 34), (20, 32)), ((3, 48), (17, 47)), ((8, 62), (24, 60))])


@icon('hop')
def hop(s):
    """A frog at full stretch, side on."""
    s.stitches([(8, 88), (10, 60), (20, 42)], False, INK, 5, 7, 8)
    s.shape([(40, 56), (26, 62), (22, 74), (12, 88), (4, 92, 'c'), (20, 94), (30, 84), (38, 74), (52, 68)], MOSS, 4.4, brush=0)
    s.shape([(24, 60), (32, 40), (52, 24), (74, 22), (90, 36), (84, 50), (62, 58), (46, 68), (30, 70)], LEAF, 5, shade=(2, 5)); s.fill([(44, 64), (62, 52), (82, 44), (82, 50), (62, 57), (46, 66)], '#f3eab8')
    s.shape([(60, 52), (66, 66), (80, 74), (88, 70), (78, 62), (72, 50)], LEAF, 4.4, brush=0)
    s.shape(ellipse(69, 20, 11), LEAF, 4.4, brush=0); s.dot(70, 20, 6.6, WHITE); s.dot(72, 20, 3.4, INK); s.stroke([(70, 44), (80, 43), (88, 37)], 3.8)


@icon('stack')
def stack(s):
    closed(s, 34, 92, 92, 0, 0, 4); closed(s, 64, 92, 92, 4, 0, 4); closed(s, 49, 94, 94, 2, 0, 4.2)
    s.shape([(14, 60, 'c'), (48, 65), (84, 60, 'c'), (84, 71, 'c'), (48, 76), (14, 71, 'c')], LEATHER, 4.2, brush=0); s.shape(rrect(42, 61, 14, 16, 4), BRASS, 3.4, brush=0)


@icon('knack')
def knack(s):
    """Throws them in by itself: a brolly on its way into the Stand."""
    s.stitches([(12, 60), (18, 26), (44, 12), (62, 26)], False, INK, 5, 7, 8); closed(s, 64, 64, 50, 2, 8, 3.8)
    s.shape([(40, 58, 'c'), (88, 58, 'c'), (84, 76), (82, 90, 'c'), (46, 90, 'c'), (44, 76)], TEAL, 5, shade=(5, 0)); s.shape(rrect(36, 52, 56, 10, 5), BRASS, 4.4, brush=0); s.fill(drop(64, 78, 5), BRASS)


@icon('burst')
def burst(s):
    for r, w in ((40, 4.4), (25, 4.4)): s.stitches(ellipse(48, 48, r), True, INK, w, 10, 8)
    for a in (-90, 30, 150):
        x, y = 48 + math.cos(math.radians(a)) * 26, 48 + math.sin(math.radians(a)) * 26; boot(s, x, y, .28, [CORAL, BUTTER, TEAL][(a + 90) // 120], turn_=a + 90 - 20, ink=13)
    s.dot(48, 48, 4.5, INK)


@icon('boots')
def boots(s): boot(s, 37, 42, .66, BUTTER, ink=7); boot(s, 55, 56, .66, CORAL, ink=7)


@icon('crank')
def crank(s):
    s.stroke(ellipse(40, 54, 33, None, 0, 150, 350), 4.4); s.stroke([(66, 24, 'c'), (73, 44, 'c'), (54, 40, 'c')], 4.4)
    s.shape(ellipse(40, 54, 17), BRASS, 5, shade=(3, 3), brush=0); s.dot(40, 54, 6, INK); s.shape([(38, 46, 'c'), (70, 66, 'c'), (66, 76, 'c'), (33, 61, 'c')], STEEL, 4.6, brush=0); s.shape(rrect(62, 60, 20, 27, 8), CORAL, 4.8, shade=(3, 0), brush=0)


@icon('rate')
def rate(s): boot(s, 59, 50, .58, CORAL, turn_=-14, ink=7.4); speed(s, [((6, 26), (30, 24)), ((4, 44), (26, 42)), ((6, 62), (30, 60)), ((14, 80), (34, 77))], 5)


@icon('bell')
def bell_(s): bell(s, 48, 6, .86, tilt=0, ink=5.6); s.stroke([(10, 40), (5, 52), (8, 64)], 4.4); s.stroke([(86, 40), (91, 52), (88, 64)], 4.4)


@icon('autobell')
def autobell(s): bell(s, 44, 16, .74, tilt=12, ink=6.2); s.shape(ellipse(70, 70, 18), CREAM, 4.6, brush=0); s.stroke([(70, 58), (70, 70), (79, 74)], 4.4); s.stroke([(60, 8), (74, 10), (84, 22)], 4.4)


@icon('stir')
def stir(s):
    """The storm as a cup of tea."""
    s.shape([(52, 42), (60, 46), (86, 12), (84, 4), (74, 6)], STEEL, 4.6, shade=(2, 2), brush=0)
    s.shape(ellipse(46, 56, 40, 24), NIGHT, 5, brush=0); s.shape(ellipse(46, 53, 34, 18), LILAC, 4, brush=0)
    s.stroke([(46 + math.cos(a * .55) * (30 - a * 1.35), 53 + math.sin(a * .55) * (15 - a * .68)) for a in range(22)], 5, WHITE, amp=.4)
    s.shape([(60, 60, 'c'), (70, 58, 'c'), (63, 74, 'c'), (74, 74, 'c'), (54, 95, 'c'), (58, 80, 'c'), (49, 80, 'c')], BUTTER, 4, brush=0); s.stroke([(10, 20), (20, 30)], 4.4); s.stroke([(32, 10), (36, 24)], 4.4)


@icon('cash')
def cash(s):
    for x, y, r, c in ((34, 62, 20, CORAL), (63, 66, 21, BUTTER), (50, 36, 19, TEAL)): button(s, x, y, r, c, 4 if c == BUTTER else 2, RED if c == BUTTER else CREAM, 4.6)


@icon('all')
def all_(s):
    """Everything I can afford: a full basket."""
    for x, c, t in ((36, 0, -10), (60, 4, 12)): closed(s, x, 70, 62, c, t, 3.6)
    boot(s, 50, 38, .42, CORAL, turn_=-16, ink=9)
    b = s.shape([(12, 52, 'c'), (84, 52, 'c'), (76, 88), (70, 91, 'c'), (26, 91, 'c'), (20, 88)], WOOD, 5, shade=(6, 0), brush=0); s.clip(b)
    for k in range(6): s.stroke([(4 + k * 17, 50), (16 + k * 13, 92)], 2.4, WOODD); s.stroke([(10, 58 + k * 9), (90, 58 + k * 9)], 2.4, WOODD)
    s.unclip(); s.shape(rrect(8, 47, 80, 11, 5), light(WOOD, .25), 4.4, brush=0)


# ------------------------------------------------------------------ menus

@icon('play')
def play(s): s.shape([(24, 12, 'c'), (84, 47, 'c'), (26, 86, 'c')], CORAL, 6, shade=(5, 3))
@icon('settings')
def settings(s):
    pts = []
    for k in range(8):
        for da, r in ((-13, 28), (-9, 39), (9, 39), (13, 28)): a = math.radians(k * 45 + da); pts.append((48 + math.cos(a) * r, 48 + math.sin(a) * r, 'c'))
    s.shape(pts, BRASS, 5.4, shade=(4, 3)); s.shape(ellipse(48, 48, 12), CREAM, 5, brush=0)
def horn(s): s.shape([(10, 36, 'c'), (28, 36, 'c'), (54, 16, 'c'), (54, 80, 'c'), (28, 60, 'c'), (10, 60, 'c')], BUTTER, 5.4, shade=(4, 3))
@icon('sound')
def sound(s): horn(s); s.stroke(ellipse(54, 48, 15, None, 0, -48, 48), 5); s.stroke(ellipse(54, 48, 30, None, 0, -48, 48), 5)
@icon('mute')
def mute(s): horn(s); s.stroke([(66, 38), (86, 58)], 6, RED); s.stroke([(86, 38), (66, 58)], 6, RED)
@icon('music')
def music(s): s.shape([(34, 22, 'c'), (78, 12, 'c'), (78, 26, 'c'), (34, 36, 'c')], CORAL, 4.6, brush=0); s.stroke([(34, 24), (34, 74)], 5.4); s.stroke([(78, 16), (78, 64)], 5.4); s.shape(ellipse(25, 75, 13, 10, -20), CORAL, 5, brush=0); s.shape(ellipse(69, 66, 13, 10, -20), CORAL, 5, brush=0)
@icon('new')
def new(s):
    """Turn over a new leaf."""
    s.shape([(18, 78, 'c'), (14, 44), (38, 16), (80, 12, 'c'), (82, 52), (56, 78)], LEAF, 5.4, shade=(5, 4)); s.stroke([(10, 88), (24, 72), (62, 32)], 4.6); s.stroke([(36, 58), (34, 42)], 3.6); s.stroke([(46, 50), (62, 52)], 3.6)
@icon('look')
def look(s): s.shape([(6, 48, 'c'), (26, 26), (48, 20), (70, 26), (90, 48, 'c'), (70, 70), (48, 76), (26, 70)], WHITE, 5.4, brush=0); s.shape(ellipse(48, 47, 18), TEAL, 5, brush=0); s.dot(48, 47, 8, INK); s.dot(53, 41, 4, WHITE)
@icon('invert')
def invert(s):
    for x, f in ((30, 1), (66, -1)): s.shape([(x - 4 * f * f * 2, 48 + 34 * f, 'c'), (x + 8, 48 + 34 * f, 'c'), (x + 8, 48 - 10 * f, 'c'), (x + 20, 48 - 10 * f, 'c'), (x, 48 - 38 * f, 'c'), (x - 20, 48 - 10 * f, 'c'), (x - 8, 48 - 10 * f, 'c')], SKY if f > 0 else CORAL, 5, brush=0)
@icon('calm')
def calm(s):
    """Reduce motion: a snail."""
    s.shape([(8, 82, 'c'), (20, 72), (60, 74), (72, 60), (72, 42), (84, 42), (88, 60), (80, 80), (66, 86), (14, 86, 'c')], BUTTER, 5, brush=0); s.shape(ellipse(40, 50, 27), CORAL, 5.2, shade=(4, 4)); s.stroke([(40 + math.cos(a * .6) * (20 - a * 1.15), 51 + math.sin(a * .6) * (20 - a * 1.15)) for a in range(17)], 4.4)
    s.stroke([(76, 42), (72, 26)], 4.4); s.stroke([(82, 42), (88, 28)], 4.4); s.dot(72, 24, 4.4, INK); s.dot(89, 26, 4.4, INK)
@icon('full')
def full(s):
    s.shape(rrect(12, 18, 72, 54, 7), WOOD, 5.2, brush=0); s.shape(rrect(21, 27, 54, 36, 4), SKY, 4.2, brush=0); s.clip(rrect(21, 27, 54, 36, 4)); s.fill([(18, 66, 'c'), (36, 46), (52, 56), (66, 44), (80, 66, 'c')], TEAL); s.unclip(); s.stroke(rrect(21, 27, 54, 36, 4), 4.2, INK, True); s.stroke([(32, 86), (64, 86)], 6); s.stroke([(48, 72), (48, 86)], 6)
@icon('leave')
def leave(s):
    s.shape([(22, 88, 'c'), (22, 26), (34, 10), (60, 10), (70, 26), (70, 88, 'c')], '#7d5033', 5, brush=0); s.shape([(26, 86, 'c'), (26, 28), (36, 16), (44, 14), (46, 92, 'c')], RED, 4.8, brush=0); s.dot(40, 54, 3.6, BUTTER); s.stroke([(12, 89), (86, 89)], 5.4); s.stroke([(58, 52), (90, 52)], 5); s.stroke([(80, 42, 'c'), (90, 52, 'c'), (80, 62, 'c')], 5)
@icon('close')
def close(s): s.stroke([(22, 22), (74, 74)], 17); s.stroke([(74, 22), (22, 74)], 17); s.stroke([(22, 22), (74, 74)], 8, CORAL); s.stroke([(74, 22), (22, 74)], 8, CORAL)
@icon('pause')
def pause(s): s.shape(rrect(20, 16, 20, 62, 7), CORAL, 5.2, brush=0); s.shape(rrect(54, 16, 20, 62, 7), CORAL, 5.2, brush=0)
@icon('hand')
def hand(s): s.shape([(30, 88, 'c'), (22, 66), (10, 50), (16, 42), (30, 50), (27, 20), (35, 15), (42, 22), (43, 12), (52, 9), (57, 18), (60, 14), (68, 16), (70, 28), (74, 26), (80, 30), (78, 56), (68, 88, 'c')], BUTTER, 5, shade=(4, 0)); s.stroke([(42, 24), (43, 42)], 3.6); s.stroke([(56, 20), (56, 42)], 3.6); s.stroke([(69, 28), (67, 46)], 3.6)
@icon('roll')
def roll(s):
    """The kit, rolled up and tied."""
    s.shape([(20, 26, 'c'), (80, 26, 'c'), (80, 72, 'c'), (20, 72, 'c')], '#f1e2bd', 5, brush=0)
    for x, c in ((32, RED), (41, NIGHT), (59, NIGHT), (68, RED)): s.raw(f'<rect x="{x - 2}" y="27" width="4.5" height="44" fill="{c}"/>')
    s.stroke([(20, 26), (80, 26)], 5); s.stroke([(20, 72), (80, 72)], 5); s.shape(ellipse(20, 49, 11, 23), LEATHER, 5, brush=0); s.stroke(ellipse(20, 49, 4.5, 12), 3, '#f1e2bd', True); s.shape(rrect(45, 20, 11, 58, 4), LEATHER, 4.4, brush=0); s.shape(rrect(41, 42, 19, 15, 4), BRASS, 4, brush=0)
@icon('float')
def float_(s): brolly(s, 48, 46, 36, 4, 0, ink=5); s.stroke([(16, 92), (16, 74)], 4.6); s.stroke([(9, 80, 'c'), (16, 72, 'c'), (23, 80, 'c')], 4.6); s.stroke([(80, 92), (80, 74)], 4.6); s.stroke([(73, 80, 'c'), (80, 72, 'c'), (87, 80, 'c')], 4.6)
@icon('boot')
def boot_(s): boot(s, 44, 47, .78, CORAL, turn_=-18, ink=6.6)
@icon('pencil')
def pencil(s): s.shape([(12, 84, 'c'), (18, 62, 'c'), (66, 14, 'c'), (82, 30, 'c'), (34, 78, 'c')], BUTTER, 5, shade=(3, 3), brush=0); s.fill([(12, 84, 'c'), (15, 73, 'c'), (23, 81, 'c')], INK); s.stroke([(18, 62), (34, 78)], 4); s.shape([(62, 18, 'c'), (70, 10), (86, 26), (78, 34, 'c')], CORAL, 4.6, brush=0)
@icon('hat')
def hat_(s):
    """Names out of a hat."""
    s.shape([(34, 44, 'c'), (30, 14, 'c'), (60, 8, 'c'), (64, 42, 'c')], WHITE, 4.4, brush=0); s.stroke([(38, 22), (54, 19)], 3.4); s.stroke([(39, 31), (50, 29)], 3.4)
    s.shape([(20, 38, 'c'), (48, 43), (76, 38, 'c'), (72, 78), (48, 84), (24, 78)], NIGHT, 5, shade=(5, 0), brush=0); s.stroke([(22, 48), (48, 53), (74, 48)], 8, CORAL, amp=.3)
    s.shape([(6, 80), (24, 74), (48, 80), (72, 74), (90, 80), (74, 91), (48, 93), (22, 91)], NIGHT, 5, brush=0)
@icon('tick')
def tick(s): s.stroke([(16, 50), (38, 74), (80, 20)], 19); s.stroke([(16, 50), (38, 74), (80, 20)], 9, LEAF)
@icon('arrow', 60, 60)
def arrow(s): s.shape([(8, 22, 'c'), (28, 22, 'c'), (28, 8, 'c'), (52, 29, 'c'), (28, 50, 'c'), (28, 37, 'c'), (8, 37, 'c')], '#ffffff', 4.4, brush=0)
@icon('waits', 96, 96)
def waits(s): s.stroke(ellipse(48, 50, 34), 4.6); s.stroke([(48, 30), (48, 50), (62, 58)], 5); s.dot(48, 50, 4, INK)


def water(s, y, color, pts): s.shape(pts, color, 5, shade=(0, -4))
@art('quality_0', 170, 110, shadow=SH, ink=5)
def q0(s): s.shape([(20, 66), (40, 46), (88, 42), (132, 50), (148, 66), (126, 84), (80, 90), (38, 84)], SKY, 5, shade=(0, -5)); s.stroke(ellipse(84, 66, 24, 8), 3.4, WHITE, True); s.fill(drop(84, 36, 7), '#6fa9c6'); s.stroke(drop(84, 36, 7), 3.6, INK, True)
@art('quality_1', 170, 110, shadow=SH, ink=5)
def q1(s):
    s.shape([(10, 64), (34, 40), (90, 32), (142, 42), (158, 66), (134, 92), (78, 98), (28, 90)], TEAL, 5, shade=(0, -6)); s.shape([(58, 66), (74, 56), (96, 60), (100, 72), (84, 80), (64, 78)], LEAF, 4, brush=0); frog(s, 82, 70, .36, ink=10); s.stroke([(128, 60), (126, 26)], 4.4); s.shape(rrect(121, 14, 10, 24, 5), '#7d5033', 4, brush=0); s.stroke([(24, 74), (44, 76)], 3.4, WHITE)
@art('quality_2', 170, 110, shadow=SH, ink=5)
def q2(s):
    s.shape([(8, 98, 'c'), (10, 58), (34, 30), (66, 18), (92, 28), (94, 44, 'c'), (78, 40), (68, 52), (84, 70), (120, 66), (160, 52, 'c'), (162, 98, 'c')], '#3f84a8', 5, shade=(0, -8)); s.stroke([(30, 46), (52, 32), (74, 32)], 5, WHITE); s.stroke([(24, 70), (40, 54), (56, 48)], 4, WHITE); brolly(s, 128, 54, 19, 2, 12, ink=3.6); s.stroke([(96, 86), (130, 82), (150, 78)], 3.6, WHITE)


# ------------------------------------------------------------------ tabs: each one a thing that sticks out of its pocket

TAB = dict(w=130, h=150)
def tab(name): return art('tab_' + name, 130, 150, shadow=(3, 3, .4), ink=5.4)
@tab('brollies')
def t0(s): closed(s, 38, 150, 132, 4, -9, 4.6); closed(s, 84, 152, 134, 0, 8, 4.6); closed(s, 61, 154, 146, 2, 0, 4.8)
@tab('frogs')
def t1(s): frog(s, 65, 138, .84, ink=6.2)
@tab('crew')
def t2(s):
    """The Wellington, bell up."""
    s.push(6, 6, 0); s.shape([(50, 144, 'c'), (44, 84, 'c'), (76, 82, 'c'), (78, 144, 'c')], WOOD, shade=(6, 0), brush=2, dirn=85); s.shape([(40, 88, 'c'), (36, 60), (20, 30, 'c'), (100, 28, 'c'), (84, 60), (80, 87, 'c')], BRASS, shade=(9, 0), brush=1)
    s.shape(ellipse(60, 29, 42, 13), '#59402f', 5, brush=0); s.pop(); boot(s, 66, 24, .5, CORAL, turn_=-6, ink=9.5); s.push(6, 6); s.stroke(ellipse(60, 29, 42, 13, 0, 8, 172), 12); s.stroke(ellipse(60, 29, 42, 13, 0, 8, 172), 5, light(BRASS, .2)); s.stroke([(41, 88), (80, 87)], 5); s.stroke([(80, 112), (102, 106)], 9); s.shape(ellipse(107, 104, 10), CORAL, 4.6, brush=0); s.pop()
@tab('ledger')
def t3(s):
    s.push(65, 76, 5); s.shape(rrect(-44, -60, 92, 124, 8), '#fff4d8', 5, brush=0)
    for k in range(4): s.stroke([(46, -50 + k * 4), (46, 56)], 1.6, '#b9a37c')
    s.shape(rrect(-50, -64, 90, 126, 9), '#4f6fa8', shade=(6, 3), brush=2); s.shape(rrect(-50, -64, 16, 126, 5), '#36508a', 5, brush=0); s.shape([(-20, -44, 'c'), (28, -44, 'c'), (28, -8, 'c'), (-20, -8, 'c')], CREAM, 4, brush=0); brolly(s, 4, -22, 13, 12, 0, ink=2.6); s.shape([(18, -66, 'c'), (30, -66, 'c'), (30, -34, 'c'), (24, -42, 'c'), (18, -34, 'c')], RED, 4, brush=0); s.pop()
@tab('onward')
def t4(s):
    for tn, c, x in ((-13, SKY, 52), (9, '#f2c27c', 76)):
        s.push(x, 84, tn); s.shape(rrect(-38, -56, 76, 112, 3), '#fffaf0', 5, brush=0); p = rrect(-30, -48, 60, 92, 2); s.fill(p, c); s.clip(p); s.fill([(-34, 10), (-10, -8), (12, 8), (34, -6), (34, 50, 'c'), (-34, 50, 'c')], TEAL if c == SKY else PLUM); s.dot(12, -26, 10, BUTTER if c == SKY else CORAL); s.unclip(); s.stroke(p, 3, INK, True); s.pop()
    s.shape([(32, 30), (66, 20), (66, 12, 'c'), (92, 28, 'c'), (68, 46, 'c'), (67, 37), (34, 46)], CORAL, 5, brush=0)
