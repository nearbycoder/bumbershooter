"""Cuts the trailer from the takes tools/trailer.sh filmed.   .venv/bin/python tools/trailer.py TAKES OUT.mp4
The edit is CUTS, MUSIC and WORDS below, everything on the bar lines of the game's own music. In points are found by ear: every take comes with a list of
the sounds in it (Dev/AudioDev.cs), so "the fwip lands .35 s into the cut" stays true when somebody changes how long a boot flies."""
import subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent; sys.path.insert(0, str(ROOT / 'audio')); sys.dont_write_bytecode = True
from dsp import SR, add, lufs, true_peak, save_wav  # noqa: E402
from film import clip, two, follow  # noqa: E402

B, R, G, E = 240 / 92, 2.4, 120 / 116, 240 / 108                # one bar in Soggy Bottom, Chimney Row, Gale Point, the Eye

# take, seconds, how to find the in point: a time in the take, or (sound, seconds into the cut it should be heard at)
CUTS = [
    ('open', 1.5 * B, .4), ('fire', B, ('fire', 2.1)), ('hit', B, ('fwip', .4)), ('look', B, ('hop', 1.75)), ('tongue', .7 * B, ('tongue', .95)), ('one', 1.8 * B, ('bank', .45)),
    ('volley', B, 1.2), ('kit', B, .55), ('tower', .5 * B, 2.1), ('dot', .5 * B, ('splash_l', .12)),
    ('row', R, .5), ('crew', .5 * R, .6), ('sonic', 1.5 * R, ('sonic', 1.55)),
    ('gale', 2 * G, .25), ('float', 2 * G, 2.4), ('galecrew', G, 1.1),
    ('eye', E, .8), ('eyefire', E, 1), ('cash', .5 * E, ('bell', .08)), ('black', 1.5 * E, .6),
    ('red', 12, .2),
]
# cut it starts with, seconds after, piece, stems with their gains, first bar, bars, seconds of ring at the end
MUSIC = [
    ('open', 0, 'bottom', (1.5, 0, 0, 0), B, 0, 7, .05), ('look', 0, 'bottom', (0, .9, 0, 0), B, 3.5, 3.5, .05),
    ('volley', 0, 'bottom', (1, 1, 1.15, 1), B, 16, 3, .05), ('row', 0, 'row', (1, 1, 1.1, 1), R, 24, 3, .05), ('gale', 0, 'gale', (1, 1, 1.1, 1), G, 56, 5, .05), ('eye', 0, 'eye', (1, 1, 1.15, 1), E, 24, 4, .12),
    ('red', 5, 'bottom', (1, 1, .9, 1), B, 22, 2, 3.4),
]
EXTRA = [('row', -.5, 'place_0', .5), ('eye', -.6, 'place_0', .45), ('red', .95, 'red_0', 1.2), ('red', 5, 'ceremony_0', .25)]      # sounds nobody in the takes made
LOUD = dict(open=1.5, fire=1.5, hit=1.5, look=1.6, tongue=1.6, one=1.4, kit=1.1, sonic=1.1, red=1.2)                                  # boots and frogs over the music; .8 for the rest
# cut, in, out, what, text, and where (parts of the picture)
WORDS = [
    ('open', .5, 2.05, 'strip', 'It has rained for eleven years.', .5, .92), ('open', 2.15, 3.85, 'strip', 'Last night, every umbrella blew away.', .5, .92),
    ('one', .55, 1.9, 'strip', "That's one.", .2, .62), ('one', 2.05, 4.6, 'strip', '999,999 to go.', .2, .62),
    ('row', .1, 2.35, 'name', 'Chimney Row', .5, .2), ('gale', .1, 2.02, 'name', 'Gale Point', .5, .2), ('eye', .1, 2.2, 'name', 'The Eye', .5, .2),
    ('red', 2, 4.6, 'strip', 'Nan would like hers back.', .66, .82),
    ('red', 5, 12, 'logo', '', .6, .34), ('red', 6.3, 12, 'tag', 'Play free in your browser', .6, .7), ('red', 7.6, 12, 'strip', 'nearbycoder.github.io/bumbershooter', .6, .83),
]
INK, CREAM, GOLD, YOLK = '#1c2350', '#fff6dc', '#f9cf58', '#f9c440'


# ---------------------------------------------------------------- the takes
class Take:
    def __init__(self, path, sounds):
        self.path = path; self.rows = [(k, float(t), name, float(a), float(b), float(c)) for k, t, name, a, b, c in (ln.split() for ln in open(sounds))]
    def when(self, sound): return next(t for k, t, name, *_ in self.rows if k == 'v' and name.rsplit('_', 1)[0] == sound)
    def start(self, how): return how if isinstance(how, (int, float)) else max(0, self.when(how[0]) - how[1])


def takes(folder):
    names = [ln.split('film=')[1].split(',')[0] for ln in open(ROOT / 'tools/trailer.shots') if 'film=' in ln and ln[0] != '#']
    return {n: Take(folder / f'{n}.mp4', folder / f'sound_{i}.txt') for i, n in enumerate(names)}


# ---------------------------------------------------------------- sound
def curve(n, points): return np.interp(np.arange(n) / SR, [p[0] for p in points], [p[1] for p in points])


def sound(all_, at, end):
    out = np.zeros((int(end * SR), 2)); BEDS = ('rain_', 'wind_l', 'wind_h', 'marsh', 'harbour', 'eye_air')
    for (name, length, how), t0 in zip(CUTS, at.values()):
        take = all_[name]; a = take.start(how); loud = LOUD.get(name, .75)
        for k, t, what, vol, pitch, p in take.rows:
            if k != 'v' or not a - .03 <= t < a + length - .04: continue
            x = clip(what); x = x if x.ndim == 1 else x.mean(1); n = int(len(x) / pitch); y = np.interp(np.arange(n) * pitch, np.arange(len(x)), x) * vol * loud; q = (p + 1) * np.pi / 4
            left = a + length - t; y *= curve(len(y), [(0, 1), (left + .15, 1), (left + .6, 0)]); add(out, np.stack([y * np.cos(q), y * np.sin(q)], 1), int((t0 + t - a) * SR))
        runs = {}
        for k, t, what, vol, into, pitch in take.rows:
            if k == 'm' and what.startswith(BEDS) and a - .1 <= t <= a + length + .1: runs.setdefault(what, []).append((t, vol, into, pitch))
        for what, rows in runs.items():
            x = two(clip(what))
            for track in follow(rows):
                r = np.array(track); n = int((r[-1, 0] - r[0, 0]) * SR)
                if n < 100: continue
                s = np.arange(n) / SR + r[0, 0]; i = np.clip(np.interp(s, r[:, 0], r[:, 2]) * SR, 0, len(x) - 1).astype(int); g = np.interp(s, r[:, 0], r[:, 1]) * curve(n, [(0, 0), (.1, 1), (n / SR - .1, 1), (n / SR, 0)]); add(out, x[i] * g[:, None] * min(1.3, loud), max(0, int((t0 + r[0, 0] - a) * SR)))
    for cut, after, piece, stems, bar, first, bars, ring in MUSIC:
        for i, g in enumerate(stems):
            if not g: continue
            x = two(clip(f'{piece}_{i + 1}')); a = int((.04 + first * bar) * SR); n = int((bars * bar + ring) * SR); x = x[a:a + n]; slow = cut == 'look'
            add(out, x * curve(len(x), [(0, 0), (B if slow else .006, 1), (bars * bar, 1), (bars * bar + ring, .0)])[:, None] * g, int((at[cut] + after) * SR))
    for cut, after, what, g in EXTRA: add(out, two(clip(what)) * g, int((at[cut] + after) * SR))
    return master(out[:int(end * SR)], end)


def master(x, end):
    """-14 LUFS with the peaks held at -1 dB, the way the video sites want it."""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    x = x * curve(len(x), [(0, 0), (.05, 1), (end - .9, 1), (end - .05, 0)])[:, None]
    for _ in range(3):
        x *= 10 ** ((-14 - lufs(x)) / 20); over = np.minimum(1, .86 / np.maximum(1e-6, np.abs(x).max(1))); w = int(.006 * SR); x *= uniform_filter1d(minimum_filter1d(over, w * 2 + 1), w)[:, None]
    return np.clip(x, -.89, .89)


# ---------------------------------------------------------------- words, cut from paper
def face(size, name='LondrinaSolid-Black'): return ImageFont.truetype(str(ROOT / f'art/ui/fonts/{name}.ttf'), int(size))


def shadow(im, off, blur, strength=.35):
    """A short soft one, down and to the right."""
    pad = int(off + blur * 3); w, h = im.width + pad * 2, im.height + pad * 2; out = Image.new('RGBA', (w, h)); a = Image.new('L', (w, h)); a.paste(im.getchannel('A'), (pad + off, pad + off))
    a = a.filter(ImageFilter.GaussianBlur(blur)).point(lambda v: int(v * strength)); out.paste(Image.new('RGBA', (w, h), INK), (0, 0), a); layer = Image.new('RGBA', (w, h)); layer.paste(im, (pad, pad)); return Image.alpha_composite(out, layer)


def strip(text, u, fill=CREAM, size=58, label=False):
    """A strip of torn paper, or a luggage label with a hole and a play mark."""
    f = face(size * u, 'LondrinaSolid-Regular' if not label else 'LondrinaSolid-Black'); w = int(f.getlength(text)); px, py = int(46 * u), int(20 * u); lead = int(118 * u) if label else 0; W, H = w + px * 2 + lead, int(size * u * 1.12) + py * 2; m = int(8 * u); r = np.random.default_rng(len(text))
    im = Image.new('RGBA', (W + m * 2, H + m * 2)); d = ImageDraw.Draw(im); j = lambda k: r.uniform(-k, k) * u
    if label: edge = [(m, m + H * .28), (m + H * .24, m), (m + W * .5, m + 2 * u), (m + W, m + j(2)), (m + W - 2 * u, m + H), (m + W * .4, m + H - 2 * u), (m + H * .24, m + H), (m, m + H * .72)]
    else: edge = [(m + W * i / 7, m + j(2)) for i in range(8)] + [(m + W + (4 * u if i % 2 else -5 * u), m + H * i / 5) for i in range(1, 5)] + [(m + W * (7 - i) / 7, m + H + j(2)) for i in range(8)] + [(m + (-4 * u if i % 2 else 5 * u), m + H * (5 - i) / 5) for i in range(1, 5)]
    d.polygon(edge, fill=fill); d.line(edge + edge[:2], fill=INK, width=max(2, int(5 * u)), joint='curve')
    if label:
        c, q = (m + H * .36, m + H / 2), 11 * u; d.ellipse((c[0] - q, c[1] - q, c[0] + q, c[1] + q), fill='#8a5a2c', outline=INK, width=int(5 * u)); x, y, s = m + H * .72 + 14 * u, m + H / 2, 25 * u; d.polygon([(x, y - s), (x + s * 1.6, y), (x, y + s)], fill='#f0654f'); d.line([(x, y - s), (x + s * 1.6, y), (x, y + s), (x, y - s), (x + s * 1.6, y)], fill=INK, width=int(6 * u), joint='curve')
    d.text((m + px + lead, m + H / 2), text, font=f, fill=INK, anchor='lm'); return shadow(im, int(5 * u), 4 * u)


def letters(text, u, size=190):
    """One picture per letter, like the logo: cream above, yolk below, a fat navy edge, each a little crooked."""
    f = face(size * u); out, x = [], 0; r = np.random.default_rng(7); o = int(13 * u)
    for i, ch in enumerate(text):
        adv = f.getlength(ch)
        if ch != ' ':
            W, H = int(adv + o * 4), int(size * u * 1.5); mask = Image.new('L', (W, H)); ImageDraw.Draw(mask).text((o * 2, H * .78), ch, font=f, fill=255, anchor='ls')
            fat = Image.new('L', (W, H)); ImageDraw.Draw(fat).text((o * 2, H * .78), ch, font=f, fill=255, anchor='ls', stroke_width=o, stroke_fill=255); im = Image.new('RGBA', (W, H)); im.paste(INK, (0, 0), fat)
            paint = Image.new('RGBA', (W, H), CREAM); p = ImageDraw.Draw(paint); y = H * .78 - size * u * .27; p.polygon([(0, y + 5 * u), (W * .3, y - 4 * u), (W * .6, y + 6 * u), (W, y - 3 * u), (W, H), (0, H)], fill=GOLD); im.paste(paint, (0, 0), mask)
            out.append((shadow(im.rotate(r.uniform(-4, 4), Image.BICUBIC), int(7 * u), 3 * u, .5), x + adv / 2, r.uniform(-5, 5) * u))
        x += adv + 3 * u
    return out, x


def svg(name, width):
    raw = subprocess.run(['rsvg-convert', '-w', str(int(width)), str(ROOT / f'art/ui/svg/{name}.svg')], stdout=subprocess.PIPE, check=True).stdout; from io import BytesIO; return Image.open(BytesIO(raw)).convert('RGBA')


def back(t, span=.24, over=1.9):
    k = min(1, max(0, t / span)) - 1; return 1 + k * k * ((over + 1) * k + over)


def put(frame, im, x, y, scale=1, turn=0):
    if scale <= .01: return
    if scale != 1 or turn: im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.BILINEAR).rotate(turn, Image.BICUBIC, expand=True)
    x, y = int(x - im.width / 2), int(y - im.height / 2)
    if -im.width < x < frame.width and -im.height < y < frame.height: frame.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


class Word:
    def __init__(self, start, end, kind, text, x, y, w, h):
        self.t0, self.t1, self.kind, self.x, self.y, self.u = start, end, kind, x * w, y * h, h / 1080; u = self.u; self.still = None; self.lean = (len(text) % 3 - 1) * 1.1 - .6
        if kind == 'strip': self.im = strip(text, u, size=44 if '/' in text else 58)
        if kind == 'tag': self.im = strip(text, u, YOLK, 78, True)
        if kind == 'name': self.letters, self.wide = letters(text, u)
        if kind == 'logo': k = 1060 * u / 1072; self.k = k; self.im = svg('logo', 1072 * k); self.o = [svg(f'canopy_{i}', 202 * k) for i in (0, 1)]; self.boot = svg('logo_boot', 330 * k)
    def draw(self, f, t):
        if not self.t0 <= t < self.t1: return
        a, out = t - self.t0, min(1, (self.t1 - t) / .1) if self.t1 - t < .1 and self.kind != 'name' else 1
        if self.kind in ('strip', 'tag'): put(f, self.im, self.x, self.y, back(a) * out, self.lean + (1 - min(1, a / .3)) * 5)
        elif self.kind == 'name':
            for i, (im, x, dy) in enumerate(self.letters): put(f, im, self.x - self.wide / 2 + x, self.y + dy, back(a - i * .028, .22, 2.4))
        else:
            k, s = self.k, back(a, .4, 1.6); b = min(1, max(0, (a - .35) / .5)); b = 1 - (1 - b) ** 3; put(f, self.boot, self.x - 1400 * self.u + (1400 + 470) * self.u * b, self.y + (330 - 460 * b) * self.u, 1, (1 - b) * -50)
            put(f, self.im, self.x, self.y, s)
            for i, o in enumerate(self.o): put(f, o, self.x + (-149.8, 34.2)[i] * k * s, self.y + 129 * k * s, s, (1, -1)[i] * (a * 16 + (1 - min(1, a / .9)) ** 3 * 400))


# ---------------------------------------------------------------- the cutting room
BITS, BT709 = 7.4, ['-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709']       # megabits a second at full size
def main(folder, out):
    folder, out = Path(folder), Path(out); out.parent.mkdir(parents=True, exist_ok=True); all_ = takes(folder); at, t = {}, 0
    for name, length, _ in CUTS: at[name] = t; t += length
    end = t; w, h, rate = subprocess.run(['ffprobe', '-v', 'error', '-select_streams', 'v', '-show_entries', 'stream=width,height,r_frame_rate', '-of', 'csv=p=0', str(all_['open'].path)], capture_output=True, text=True, check=True).stdout.strip().split(','); w, h, fps = int(w), int(h), int(rate.split('/')[0])
    print(f'{end:.2f} s, {w}x{h} at {fps}'); wav = folder / 'trailer.wav'; x = sound(all_, at, end); save_wav(wav, x); print(f'{lufs(x):.1f} LUFS, peak {true_peak(x):.1f}')
    words = [Word(at[c] + a, at[c] + b, *rest, w, h) for c, a, b, *rest in WORDS]
    whole = folder / 'trailer.mkv'; enc = subprocess.Popen(['ffmpeg', '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{w}x{h}', '-r', str(fps), '-i', '-', '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'ultrafast', '-crf', '8', *BT709, str(whole)], stdin=subprocess.PIPE)
    n = 0
    for name, length, how in CUTS:
        take = all_[name]; a = take.start(how); last = round((at[name] + length) * fps); print(f'{at[name]:6.2f}  {name:9} from {a:5.2f}  {length:.2f} s')
        dec = subprocess.Popen(['ffmpeg', '-v', 'error', '-ss', f'{round(a * fps) / fps:.5f}', '-i', str(take.path), '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], stdout=subprocess.PIPE); raw = None
        while n < last:
            raw = dec.stdout.read(w * h * 3) or raw; now = n / fps; pic = raw; busy = [q for q in words if q.t0 <= now < q.t1]; dim = min(1, now / .5) * min(1, (end - now) / .5)
            if busy or dim < 1:
                f = Image.frombytes('RGB', (w, h), raw).convert('RGBA')
                for q in busy: q.draw(f, now)
                f = f.convert('RGB'); pic = (np.asarray(f) * dim).astype(np.uint8).tobytes() if dim < 1 else f.tobytes()
            enc.stdin.write(pic); n += 1
        dec.kill()
    enc.stdin.close()
    if enc.wait(): sys.exit('the cut could not be written')
    two = ['-c:v', 'libx264', '-preset', 'slow', '-profile:v', 'high', '-b:v', f'{BITS * w * h / 1920 / 1080:.2f}M', '-maxrate', '16M', '-bufsize', '24M', *BT709, '-passlogfile', str(folder / 'pass')]     # two looks, so the bits go to the skies full of umbrellas
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', str(whole), *two, '-pass', '1', '-an', '-f', 'null', '-'], check=True)
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', str(whole), '-i', str(wav), *two, '-pass', '2', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', str(out)], check=True); whole.unlink()


if __name__ == '__main__': main(*sys.argv[1:3])
