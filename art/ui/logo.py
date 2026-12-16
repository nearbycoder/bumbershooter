"""BUMBERSHOOTER, cut from paper with big scissors. The two O's and the boot are separate, because they move."""
from draw import art
from ink import *
from things import *
from type import letters, path

W, H = 1060, 560
LINE1 = (98, 246, 254); LINE2 = (34, 494, 236)                    # x, baseline, size
TILT1 = [-5, 3, -2, 4, -3, 4]; TILT2 = [-4, 3, 0, 0, -2, 3, -4]; DY1 = [8, -4, 2, -6, 2, 8]; DY2 = [2, -6, 0, 0, -4, 2, 8]
OR = 86                                                         # canopy radius


def layout():
    """[(contours or None for an O, tilt, centre)] for both lines."""
    out = []; x, y, size = LINE1
    for i, ch in enumerate('BUMBER'):
        c, cs, l, r = letters(ch, size, x, y)[0]; out.append(([turn(p, TILT1[i], (l + r) / 2, y - size * .35, dy=DY1[i]) for p in cs], (l + r) / 2, y)); x = r + 13
    x, y, size = LINE2
    for i, ch in enumerate('SHOOTER'):
        if ch == 'O': out.append((None, x + OR + 2, y - size * .36)); x += OR * 2 + 12; continue
        c, cs, l, r = letters(ch, size, x, y)[0]; out.append(([turn(p, TILT2[i], (l + r) / 2, y - size * .35, dy=DY2[i]) for p in cs], (l + r) / 2, y)); x = r + 13
    return out


def cut(contours, seed):
    """Scissors leave long flat facets."""
    return [wobble(even(c, True, 3), True, 1.9, seed + k) for k, c in enumerate(contours)]


@art('logo', W, H, page='logo', scale=1.9, shadow=(8, 9, .4), ink=6, grain=1.3)
def logo(s):
    parts = [(cut(cs, 11 * i), x, y) for i, (cs, x, y) in enumerate(layout()) if cs]; discs = [(x, y) for cs, x, y in layout() if not cs]
    whole = ''.join(path(cs) for cs, _, _ in parts) + ''.join('M' + 'L'.join('%.1f %.1f' % p for p in ellipse(x, y, OR - 4)) + 'Z' for x, y in discs)
    for k in range(10, -1, -2): s.raw(f'<path d="{whole}" transform="translate({k * .5} {k})" fill="{"#1c2350" if k else INK}" stroke="{"#1c2350" if k else INK}" stroke-width="30" stroke-linejoin="round"/>')
    cols = ['#fff3cf', '#ffe9b0', '#fff3cf', '#ffe9b0', '#fff3cf', '#ffe9b0', '#fff3cf', '#ffe9b0', '#fff3cf', '#ffe9b0', '#fff3cf']
    for i, (cs, x, y) in enumerate(parts):
        p = path(cs); s.n += 1; s.defs.append(f'<clipPath id="L{s.n}"><path d="{p}" clip-rule="evenodd"/></clipPath>'); s.raw(f'<path d="{p}" fill="#fff3d4"/><g clip-path="url(#L{s.n})">')
        low = [(q, y - 74 + math.sin(q * .06 + i) * 7) for q in range(int(x - 110), int(x + 116), 6)]; s.raw(f'<path d="{d(low + [(x + 116, y + 60), (x - 110, y + 60)])}" fill="#f9cf58"/>'); low = [(q, y - 26 + math.sin(q * .07 + i * 2) * 5) for q in range(int(x - 110), int(x + 116), 6)]; s.raw(f'<path d="{d(low + [(x + 116, y + 60), (x - 110, y + 60)])}" fill="#f3a73b"/>')
        s.marks([(x - 60, y - 170), (x + 60, y - 30)], WHITE, 1.6, -40, .75); s.marks([(x - 60, y - 90), (x + 60, y)], '#ffe08a', 1.2, -40, .6)
        s.raw(f'<path d="{p}" transform="translate(-5 -5)" fill="none" stroke="#ffffff" stroke-width="5" opacity=".55"/></g>')
    for x, y, q in ((150, 286, 8), (262, 296, 6), (420, 292, 9), (560, 298, 7), (706, 290, 8), (842, 296, 7), (100, 534, 9), (250, 530, 7), (700, 532, 8), (812, 538, 7), (962, 536, 9)):      # rain hanging off the letters
        s.shape(drop(x, y, q, 2.1), '#a9dcec', 3.6, brush=0, line='#1c2350'); s.glint([(x - q * .4, y - 1), (x - q * .3, y + q * .4)], 2.4)


def canopy(s, a, b):
    """An umbrella from above: eight panels, scalloped, a little button on top."""
    c = 112; n = 8; R = 98; s.push(c, c)
    rim = []
    for i in range(n):
        for k in range(10):
            t = math.radians(i * 45 + k * 4.5 + 22.5); q = R * (1 - .115 * math.sin(math.pi * k / 10) ** .8); rim.append((math.cos(t) * q, math.sin(t) * q))
    s.shape(rim, a, 9, brush=0, line='#1c2350'); s.clip(rim)
    for i in range(n):
        q = [(0, 0)] + [(math.cos(math.radians(i * 45 + 22.5 + k * 5)) * R, math.sin(math.radians(i * 45 + 22.5 + k * 5)) * R) for k in range(10)]; s.raw(f'<path d="{d(q)}" fill="{a if i % 2 else b}"/>')
        s.raw(f'<path d="{d([(0, 0)] + q[1:5])}" fill="#2a2f66" opacity=".10"/>')
    s.marks([(-80, -80), (30, 30)], WHITE, 2, -45, .6); s.unclip()
    for i in range(n): t = math.radians(i * 45 + 22.5); s.stroke([(0, 0), (math.cos(t) * R * .98, math.sin(t) * R * .98)], 4.4, '#1c2350', amp=.7)
    s.stroke(rim, 9, '#1c2350', True, amp=.6); s.shape(ellipse(0, 0, 13), CREAM, 5, brush=0, line='#1c2350'); s.glint(ellipse(0, 0, 76, None, 0, 205, 238), 7); s.pop()


@art('canopy_0', 224, 224, page='logo', scale=1.9, grain=1.3)
def c0(s): canopy(s, MARIGOLD, '#fff0c9')
@art('canopy_1', 224, 224, page='logo', scale=1.9, grain=1.3)
def c1(s): canopy(s, CORAL, '#ffe3cf')
@art('logo_boot', 330, 210, page='logo', scale=1.9, ink=8, shadow=(6, 6, .4))
def lboot(s):
    for (a, b) in (((14, 60), (110, 72)), ((4, 100), (104, 104)), ((24, 140), (116, 134))): s.stroke([a, b], 15, '#1c2350', amp=.8); s.stroke([a, b], 7, WHITE, amp=.6)
    boot(s, 206, 104, 1.45, CORAL, turn_=-16, ink=6.6)
