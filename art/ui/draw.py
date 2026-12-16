#!/usr/bin/env python3
"""Draws every interface picture: SVG sources into svg/, rasterised at 2x, printed on paper, packed into atlases.  Run through build.sh."""
import json, math, os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image, ImageFilter
from ink import *

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '../../game/Assets/Resources/Ui'); SVG = os.path.join(HERE, 'svg')
SCALE = 2; ALL = {}
PAD = 6                                                            # extra margin around anything with a shadow


def art(name, w, h, page='kit', border=None, shadow=None, grain=1.0, ink=6, scale=SCALE, amp=1.0, miss=(1.5, 1.2)):
    """Registers a picture. border = (left, bottom, right, top) for nine-slicing. shadow = (dy, blur, strength)."""
    def wrap(fn):
        if border and shadow: borders = tuple(b + PAD if b else 0 for b in border)
        else: borders = border
        ALL[name] = dict(fn=fn, w=w, h=h, page=page, border=borders, shadow=shadow, grain=grain, ink=ink, scale=scale, amp=amp, miss=miss); return fn
    return wrap


# ------------------------------------------------------------------ paper

def noise(h, w, cell, rng):
    g = rng.random((h // cell + 3, w // cell + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC))


def printed(im, amount, seed):
    """Gouache on cold-pressed paper: soft mottling, tooth, and ink that did not quite take."""
    a = np.asarray(im).astype(np.float32) / 255; h, w = a.shape[:2]; rng = np.random.default_rng(seed)
    blot = noise(h, w, 46, rng) * .5 + noise(h, w, 17, rng) * .3 + noise(h, w, 6, rng) * .2 - .5
    tooth = noise(h, w, 2, rng) * .6 + rng.random((h, w)) * .4 - .5
    tone = 1 + amount * (blot * .10 + tooth * .055)
    lum = a[..., :3].mean(-1); ink = np.clip(1 - lum * 2.6, 0, 1)
    rgb = a[..., :3] * tone[..., None]
    speck = np.clip((noise(h, w, 3, rng) - .80) * 5, 0, 1) * ink * .16 * amount
    rgb = rgb + (np.array([.98, .93, .82]) - rgb) * speck[..., None]
    out = np.dstack([np.clip(rgb, 0, 1), a[..., 3]]); return Image.fromarray((out * 255 + .5).astype(np.uint8), 'RGBA')


def shadowed(im, dy, blur, strength, scale):
    """A short soft navy shadow under the thing, so that it lies on whatever is behind it."""
    al = im.getchannel('A'); sh = Image.new('L', im.size, 0); sh.paste(al, (int(1.5 * scale), int(dy * scale)))
    sh = sh.filter(ImageFilter.GaussianBlur(blur * scale)).point(lambda v: int(v * strength))
    base = Image.new('RGBA', im.size, (26, 30, 66, 255)); base.putalpha(sh); return Image.alpha_composite(base, im)


def render(name):
    o = ALL[name]; s = Sheet(o['w'], o['h'], abs(hash_(name)) % 99991, o['ink'], o['miss'], o['amp'])
    if o['shadow']: s.w += PAD * 2; s.h += PAD * 2; s.push(PAD, PAD); o['fn'](s); s.pop()
    else: o['fn'](s)
    p = os.path.join(SVG, name + '.svg'); open(p, 'w').write(s.svg()); png = os.path.join(TMP, name + '.png')
    subprocess.run(['rsvg-convert', '-z', str(o['scale']), p, '-o', png], check=True)
    im = Image.open(png).convert('RGBA')
    if o['grain']: im = printed(im, o['grain'], abs(hash_(name)) % 9973)
    if o['shadow']: im = shadowed(im, *o['shadow'], o['scale'])
    return name, im


def hash_(t):
    h = 7
    for c in t: h = (h * 31 + ord(c)) & 0x7fffffff
    return h


# ------------------------------------------------------------------ packing

def pack(ims, size, gap=6):
    """Skyline packing into square pages, tallest first."""
    pages = []
    for name, im in sorted(ims.items(), key=lambda kv: (-kv[1].height, -kv[1].width)):
        w, h = im.width + gap, im.height + gap
        for pg in pages:
            spot = place(pg, w, h, size)
            if spot: break
        else:
            pg = dict(sky=[(0, 0, size)], items=[]); pages.append(pg); spot = place(pg, w, h, size)
            if not spot: raise SystemExit(f'{name} does not fit')
        x, y = spot; pg['items'].append((name, x, y, im))
        sky = []
        for sx, sy, sw in pg['sky']:
            if sx + sw <= x or sx >= x + w: sky.append((sx, sy, sw)); continue
            if sx < x: sky.append((sx, sy, x - sx))
            if sx + sw > x + w: sky.append((x + w, sy, sx + sw - x - w))
        sky.append((x, y + h, w)); pg['sky'] = sorted(sky)
    return pages


def place(pg, w, h, size):
    best = None
    for x, _, _ in pg['sky']:
        if x + w > size: continue
        y = max(sy for sx, sy, sw in pg['sky'] if sx < x + w and sx + sw > x)
        if y + h <= size and (best is None or (y, x) < (best[1], best[0])): best = (x, y)
    return best


def main():
    global TMP
    os.makedirs(SVG, exist_ok=True); os.makedirs(OUT, exist_ok=True); TMP = tempfile.mkdtemp()
    import kit, icons, cards, stickers, logo                      # they register their pictures
    only = sys.argv[1:]
    if only:                                                      # a look at a few pictures, nothing is packed
        dst = os.path.join(HERE, '../../Captures/ui-art'); os.makedirs(dst, exist_ok=True)
        for n in [n for n in ALL if any(n.startswith(q) for q in only)]: render(n)[1].save(os.path.join(dst, n + '.png')); print(n)
        return
    for f in os.listdir(SVG): os.remove(os.path.join(SVG, f))
    with ThreadPoolExecutor(16) as ex: ims = dict(ex.map(render, ALL))
    index = []
    for page in dict.fromkeys(o['page'] for o in ALL.values()):
        group = {n: ims[n] for n in ims if ALL[n]['page'] == page}; size = 2048
        pages = pack(group, size)
        for k, pg in enumerate(pages):
            used = max(sy for _, sy, _ in pg['sky']); hgt = 1024 if used <= 1024 else size; sheet = Image.new('RGBA', (size, hgt), (0, 0, 0, 0)); file = f'{page}_{k}'
            for n, x, y, im in pg['items']:
                sheet.paste(im, (x, y)); o = ALL[n]; b = o['border'] or (0, 0, 0, 0); z = o['scale']
                index.append(dict(name=n, sheet=file, x=x, y=hgt - y - im.height, w=im.width, h=im.height, scale=z, l=b[0] * z, b=b[1] * z, r=b[2] * z, t=b[3] * z))
            sheet.save(os.path.join(OUT, file + '.png'), optimize=True); print(file, size, hgt, len(pg['items']))
    Image.fromarray(kit.cloth()).save(os.path.join(OUT, 'cloth.png'))
    json.dump(dict(items=index), open(os.path.join(OUT, 'atlas.json'), 'w'), separators=(',', ':'))


if __name__ == '__main__':
    sys.modules['draw'] = sys.modules['__main__']; main()
