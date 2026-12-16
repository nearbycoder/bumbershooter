"""Round stickers for the ledger, in the order of Core/Stickers.cs."""
from draw import art
from ink import *
from things import *
from type import word

BG = ['#9fd0c4', '#f3c48a', '#8fc3da', '#b9a5dc', '#f6c6a5', '#8fc7a4', '#a9b9e6', '#f0b05a', '#5c6aa8', '#f3e2b4', '#f1b1b4', '#f2d06a']
COUNT = [0]


def sticker(ring, bg):
    def wrap(fn):
        i = COUNT[0]; COUNT[0] += 1
        @art(f'sticker_{i}', 160, 160, page='stickers', scale=1.85, shadow=(3, 3, .42), ink=4.4, grain=1.4)
        def go(s):
            s.shape(ellipse(80, 78, 72), WHITE, 3.4, brush=0, under=None, line='#8f95b5'); b = s.shape(ellipse(80, 78, 63), ring, 4.4, brush=0); s.clip(ellipse(80, 78, 52)); s.raw(f'<rect width="160" height="160" fill="{bg}"/>'); s.marks([(30, 30), (130, 130)], light(bg, .5), 2, -50, .6); fn(s); s.unclip(); s.stroke(ellipse(80, 78, 52), 3.4, INK, True, amp=.5)
        return fn
    return wrap


def rays(s, color, n=12, o=.5):
    for k in range(n): a = k * 2 * math.pi / n; s.fill([(80, 78, 'c'), (80 + math.cos(a) * 90, 78 + math.sin(a) * 90, 'c'), (80 + math.cos(a + math.pi / n) * 90, 78 + math.sin(a + math.pi / n) * 90, 'c')], color, o)


for k in range(12):
    ring, bg = [(CORAL, '#cfe6dc'), (BUTTER, '#e6d4c0'), (TEAL, '#fbe3b0'), (LEAF, '#fdf0d4'), (MARIGOLD, '#d9edf0'), (SKY, '#cfe4b8'), (TEAL, '#b9d7e8'), (CORAL, '#a9a3cf'), (NIGHT, '#8cc5d6'), (PLUM, '#fbe6b8'), (MARIGOLD, '#f5d3cf'), (BUTTER, '#7f7fc0')][k]
    def fn(s, k=k, bg=bg):
        for x, y in ((46, 52), (116, 44), (112, 112), (50, 104), (80, 36)): s.fill(drop(x, y, 4.4), WHITE, .8)
        if k in (9, 10, 11): rays(s, WHITE, 12, .28)
        brolly(s, 78, 84, 35, k, -12 + (k * 7) % 25, ink=4)
    sticker(ring, bg)(fn)


def number(text, size, ring, bg, extra):
    def fn(s):
        rays(s, WHITE, 12, .3); extra(s)
        s.push(80, 84, -5); word(s, text, size, 0, size * .36, WHITE, outline=size * .11); s.pop()
    sticker(ring, bg)(fn)


def few(*items):
    def go(s):
        for x, y, r, k, t in items: brolly(s, x, y, r, k, t, ink=3)
    return go
number('100', 50, TEAL, '#f6d58a', few((58, 50, 14, 0, -14), (102, 112, 14, 2, 160)))
number('1,000', 42, CORAL, '#a9d6cf', few((56, 50, 15, 0, -16), (100, 48, 14, 2, 18), (80, 128, 14, 4, 4)))
number('10k', 54, PLUM, '#f5c0a0', few((48, 56, 15, 3, -20), (80, 42, 15, 5, 0), (112, 56, 15, 4, 20), (60, 122, 14, 0, -8), (104, 122, 14, 2, 10)))
number('100k', 46, NIGHT, '#e98fae', few((44, 60, 15, 6, -24), (68, 42, 15, 7, -8), (96, 42, 15, 8, 8), (118, 60, 15, 5, 24), (52, 118, 14, 9, -12), (82, 126, 14, 3, 0), (112, 118, 14, 1, 12)))


@sticker(BRASS, '#7fb9e0')
def million(s):
    rays(s, '#fff3c0', 14, .7); brolly(s, 80, 62, 34, 12, 0, ink=4); s.push(80, 108, -4); word(s, '1,000,000', 23, 0, 8, '#fff3c0', outline=3.2); s.pop()
@sticker(ROSE, '#f9e2c0')
def pet(s):
    frog(s, 80, 130, .62, ink=7, mood='shut')
    for x, y, k in ((112, 50, 1), (50, 46, .7)): s.shape([(x + a * k, y + b * k, *c) for a, b, *c in ((0, -6), (-8, -14), (-17, -10), (-15, 2), (0, 16, 'c'), (15, 2), (17, -10), (8, -14))], RED, 4, brush=0)
@sticker(LEAF, '#bfe0ea')
def frogs(s):
    for x, y, k, c, sp, m in ((46, 94, .36, '#e8a33c', '#b86f2b', 'smug'), (114, 94, .36, '#86c8d8', '#4b8ea6', 'shut'), (80, 84, .38, '#d986a8', '#a6537a', 'open'), (56, 126, .4, '#f0d35a', '#b59a2b', 'shut'), (104, 126, .4, LEAF, MOSS, 'smug')): frog(s, x, y, k, c, spots=sp, mood=m, ink=10)
@sticker(BUTTER, '#c7b2de')
def crew(s):
    for x, h, c, hat, skin in ((44, 30, BUTTER, 'sou', '#f2c9a4'), (64, 52, NIGHT, 'cap', '#c98e63'), (86, 40, PLUM, 'scarf', '#f0c3a0'), (108, 46, TEAL, 'top', '#8a5a3c')):
        s.shape([(x - 14, 134, 'c'), (x - 10, 126 - h), (x, 120 - h), (x + 10, 126 - h), (x + 14, 134, 'c')], c, 4, brush=0); y = 112 - h; s.shape(ellipse(x, y, 11), skin, 3.8, brush=0); s.dot(x - 4, y, 1.8, INK); s.dot(x + 4, y, 1.8, INK); s.dot(x - 7, y + 4, 2.2, CORAL, opacity=.7); s.dot(x + 7, y + 4, 2.2, CORAL, opacity=.7)
        if hat == 'sou': s.shape([(x - 19, y - 3, 'c'), (x - 10, y - 13), (x, y - 17), (x + 10, y - 13), (x + 19, y - 3, 'c')], BUTTER, 3.8, brush=0)
        if hat == 'cap': s.shape([(x - 11, y - 6, 'c'), (x - 9, y - 16), (x + 8, y - 17), (x + 17, y - 6, 'c')], NIGHT, 3.8, brush=0)
        if hat == 'scarf': s.shape([(x - 14, y + 2), (x - 11, y - 13), (x + 11, y - 13), (x + 14, y + 2), (x + 8, y - 6), (x - 8, y - 6)], CORAL, 3.8, brush=0)
        if hat == 'top': s.shape([(x - 9, y - 8, 'c'), (x - 10, y - 28, 'c'), (x + 10, y - 28, 'c'), (x + 9, y - 8, 'c')], '#3a3550', 3.8, brush=0); s.stroke([(x - 15, y - 7), (x + 15, y - 7)], 6)
@sticker(MARIGOLD, '#b7d9e6')
def five(s):
    boot(s, 80, 80, .44, CORAL, turn_=-24, ink=9)
    for k in range(5): a = math.radians(-90 + k * 72); brolly(s, 80 + math.cos(a) * 37, 80 + math.sin(a) * 37, 13, [0, 2, 4, 3, 5][k], k * 72 * .3 - 20, ink=2.8)
@sticker(SKY, '#fbe1a8')
def floating(s):
    brolly(s, 80, 64, 33, 4, -6, ink=4, shaft=False); s.stroke([(81, 64), (84, 92)], 4.6); s.shape([(74, 108, 'c'), (80, 98), (90, 98), (96, 108, 'c'), (101, 132, 'c'), (70, 132, 'c')], BUTTER, 3.8, brush=0); s.shape(ellipse(85, 92, 9.5), '#f2c39c', 3.4, brush=0); s.dot(82, 92, 1.6, INK); s.dot(89, 92, 1.6, INK); s.stroke([(78, 102), (81, 84)], 5); s.stroke([(76, 88), (80, 80), (90, 80), (95, 88)], 5, MARIGOLD); s.fill(cloud(52, 122, .4), WHITE); s.fill(cloud(112, 126, .5), WHITE)
@sticker(TEAL, '#f6dcb4')
def named(s):
    frog(s, 72, 118, .56, '#e8a33c', spots='#b86f2b', ink=7.6); s.push(88, 108, -8); s.shape([(-34, 0, 'c'), (-22, -13, 'c'), (34, -13, 'c'), (34, 13, 'c'), (-22, 13, 'c')], WHITE, 4, brush=0); s.dot(-22, 0, 3.4, INK); s.stroke([(-10, 3), (-3, -5), (2, 4), (9, -4), (15, 3), (24, -2)], 3.4, TEALD); s.pop()
@sticker(NIGHT, '#8fa4c4')
def redseen(s):
    for x, y in ((46, 48), (66, 108), (116, 96), (106, 46), (50, 84)): s.fill(drop(x, y, 4), WHITE, .7)
    s.stitches([(34, 104), (54, 112), (78, 104), (84, 92)], False, WHITE, 3.4, 7, 7); brolly(s, 86, 78, 32, 12, 20, ink=4)
@sticker(PLUM, '#f4d7a2')
def ringout(s):
    s.shape([(48, 110, 'c'), (47, 78), (58, 58), (80, 52), (102, 58), (113, 78), (112, 110, 'c')], WOOD, 4.4, shade=(6, 3), brush=0); s.shape([(56, 103, 'c'), (56, 78), (66, 66), (78, 64, 'c'), (78, 103, 'c')], CORAL, 3.6, brush=0); s.shape(ellipse(95, 76, 9), CREAM, 3.4, brush=0); s.dot(90, 96, 4, INK); s.dot(102, 96, 4, INK)
    for x, y, q in ((114, 50, 18), (124, 38, 24), (104, 60, 13)): word(s, 'z', q, x, y, INK, 'LondrinaSolid-Black')
@art('sticker_gap', 160, 160, page='stickers', scale=1.85, grain=0)
def gap(s): s.stitches(ellipse(80, 78, 62), True, '#b9a37c', 3.4, 10, 9); s.dot(80, 78, 56, '#b9a37c', opacity=.13)
@art('sticker_peel', 160, 160, page='stickers', scale=1.85, grain=.6, shadow=(3, 3, .3))
def peel(s): s.shape([(96, 10), (148, 60), (120, 64), (94, 42)], '#f4ead2', 4, brush=0)
