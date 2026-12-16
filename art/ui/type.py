"""Letters as point lists, so that words can be cut, bent and inked like everything else."""
import os
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
from ink import even

HERE = os.path.dirname(os.path.abspath(__file__)); cache = {}


class Flat(BasePen):
    def __init__(self, gs): super().__init__(gs); self.all = []; self.cur = []
    def _moveTo(self, p): self.cur = [p]
    def _lineTo(self, p): self.cur.append(p)
    def _curveToOne(self, a, b, c):
        p = self.cur[-1]
        for k in range(1, 9):
            t = k / 8; u = 1 - t; self.cur.append(tuple(u ** 3 * p[i] + 3 * u * u * t * a[i] + 3 * u * t * t * b[i] + t ** 3 * c[i] for i in (0, 1)))
    def _qCurveToOne(self, a, c):
        p = self.cur[-1]
        for k in range(1, 7):
            t = k / 6; u = 1 - t; self.cur.append(tuple(u * u * p[i] + 2 * u * t * a[i] + t * t * c[i] for i in (0, 1)))
    def _closePath(self):
        if len(self.cur) > 2: self.all.append(self.cur)
        self.cur = []
    _endPath = _closePath


def font(name):
    if name not in cache:
        f = TTFont(os.path.join(HERE, 'fonts', name + '.ttf'))
        if 'fvar' in f:
            from fontTools.varLib import instancer
            f = instancer.instantiateVariableFont(f, {'wght': 800})
        cache[name] = f
    return cache[name]


def letters(text, size, x=0, y=0, face='LondrinaSolid-Black', track=0, centre=False):
    """[(char, [contours], left, right)], baseline at y."""
    f = font(face); gs = f.getGlyphSet(); cmap = f.getBestCmap(); k = size / f['head'].unitsPerEm; out = []; at = x
    for ch in text:
        g = gs[cmap.get(ord(ch), '.notdef')]; pen = Flat(gs); g.draw(pen)
        out.append((ch, [[(at + px * k, y - py * k) for px, py in c] for c in pen.all], at, at + g.width * k)); at += g.width * k + track
    if centre:
        o = (at - track - x) / 2; out = [(c, [[(px - o, py) for px, py in q] for q in cs], l - o, r - o) for c, cs, l, r in out]
    return out


def path(contours): return ''.join('M' + 'L'.join('%.1f %.1f' % p for p in even(c, True, 2.0)) + 'Z' for c in contours)


def word(s, text, size, x, y, color, face='LondrinaSolid-Black', track=0, centre=True, outline=0, line='#28305a', opacity=1):
    p = path([c for _, cs, _, _ in letters(text, size, x, y, face, track, centre) for c in cs])
    if outline: s.raw(f'<path d="{p}" fill="{line}" stroke="{line}" stroke-width="{outline * 2}" stroke-linejoin="round"/>')
    s.raw(f'<path d="{p}" fill="{color}" opacity="{opacity:g}"/>')
