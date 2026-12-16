"""Eyes for someone who cannot hear: spectrogram contact sheets and a table of measurements.
  python audio/look.py sheet OUT.png FILE...        python audio/look.py table [FILE...]
  python audio/look.py long OUT.png FILE...         one wide strip per file, for music, and the long-term spectrum of each
  python audio/look.py variants                     how different the takes of each effect are
  python audio/look.py docs                         rewrites the page of measurements at the end of docs/SOUND.md"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from dsp import *

FONT = '/usr/share/fonts/TTF/DejaVuSans.ttf'
STOPS = np.array([[8, 10, 26], [38, 24, 84], [120, 36, 110], [214, 72, 74], [250, 160, 60], [255, 244, 190]], float)


def font(s):
    try: return ImageFont.truetype(FONT, s)
    except OSError: return ImageFont.load_default()


def heat(v):
    v = np.clip(v, 0, 1) * (len(STOPS) - 1); i = np.minimum(v.astype(int), len(STOPS) - 2); f = (v - i)[..., None]; return (STOPS[i] * (1 - f) + STOPS[i + 1] * f).astype(np.uint8)


def panel(x, w, h, title, span=None, floor=70, lo=40, hi=16000):
    """Waveform strip on top, log-frequency spectrogram below. span = seconds across the panel."""
    m = x if x.ndim == 1 else x.mean(1); n = secs(span) if span else len(m); m = np.pad(m, (0, max(0, n - len(m))))[:n]
    wave_h = h // 5; sh = h - wave_h - 16; img = Image.new('RGB', (w, h), (8, 10, 26)); d = ImageDraw.Draw(img)
    win = 2048 if len(m) > SR else 1024; pad = np.pad(m, (win // 2, win)); cols = np.linspace(0, len(m) - 1, w).astype(int); hann = np.hanning(win)
    S = np.abs(np.fft.rfft(np.stack([pad[c:c + win] for c in cols]) * hann, 4 * win)) / hann.sum() * 2
    f = np.geomspace(hi, lo, sh); k = np.clip(f / SR * 4 * win, 0, S.shape[1] - 2); i = k.astype(int); fr = k - i; Z = to_db(S[:, i] * (1 - fr) + S[:, i + 1] * fr) + 3 * np.log2(np.maximum(f, 100) / 1000)
    img.paste(Image.fromarray(heat((Z.T + floor + 12) / floor)), (0, 16 + wave_h))
    step = max(1, len(m) // w); e = np.abs(m[:step * w].reshape(-1, step)) if len(m) >= w else np.abs(m)[:, None]
    for c in range(min(w, len(e))): a = e[c].max() * wave_h / 2; d.line([(c, 16 + wave_h / 2 - a), (c, 16 + wave_h / 2 + a)], fill=(250, 200, 120))
    for g in (100, 1000, 10000):
        y = 16 + wave_h + np.log(hi / g) / np.log(hi / lo) * sh; d.line([(0, y), (6, y)], fill=(255, 255, 255)); d.text((8, y - 6), {100: '100', 1000: '1k', 10000: '10k'}[g], fill=(200, 210, 230), font=font(10))
    d.text((3, 1), f'{title}  {len(x) / SR:.2f}s', fill=(255, 255, 255), font=font(12)); return img


def sheet(out, items, cols=6, w=300, h=220, span=None):
    """items = [(title, samples)]"""
    rows = -(-len(items) // cols); img = Image.new('RGB', (cols * (w + 6), rows * (h + 6)), (40, 44, 60))
    for i, (t, x) in enumerate(items): img.paste(panel(x, w, h, t, span), ((i % cols) * (w + 6) + 3, (i // cols) * (h + 6) + 3))
    Path(out).parent.mkdir(parents=True, exist_ok=True); img.save(out)


def bands(x):
    """Share of the energy in five bands, dB relative to the whole: sub, low, mid, presence (the tiring one), air."""
    m = x if x.ndim == 1 else x.mean(1); P = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR); tot = P.sum() + 1e-20
    return [10 * np.log10(P[(f >= a) & (f < b)].sum() / tot + 1e-9) for a, b in ((20, 90), (90, 400), (400, 2000), (2000, 5000), (5000, 20000))]


def facts(x):
    m = x if x.ndim == 1 else x.mean(1); rms = np.sqrt((m ** 2).mean())
    return dict(len=len(x) / SR, peak=true_peak(x), punch=punch(x), small=punch(hp(x, 400, 4)), lufs=lufs(x) if len(x) > .4 * SR else punch(x), crest=to_db(np.abs(m).max()) - to_db(rms), dc=float(m.mean()), ends=max(abs(m[0]), abs(m[-1])), bands=bands(x))


def portrait(x, n=14):
    """Sound as 24 bands over n moments, dB: for telling variants apart."""
    m = np.pad(x if x.ndim == 1 else x.mean(1), (0, 2048)); f = np.fft.rfftfreq(1024, 1 / SR); e = np.geomspace(60, 12000, 25); h = np.hanning(1024); out = []
    for i in np.linspace(0, min(len(m) - 1024, .5 * SR), n).astype(int): P = np.abs(np.fft.rfft(m[i:i + 1024] * h)) ** 2; out.append([P[(f >= a) & (f < max(b, a + 50))].sum() for a, b in zip(e, e[1:])])
    v = 10 * np.log10(np.array(out) + 1e-12); return np.maximum(v - v.max(), -50)


def variants(root):
    """Mean difference in dB between the variants of each id. Under 2 they are one sound, over 9 they are strangers."""
    ids = {}
    for p in sorted(Path(root).glob('*')):
        if p.suffix in ('.wav', '.ogg'): ids.setdefault(p.stem.rsplit('_', 1)[0], []).append(portrait(load(p)))
    for k, v in ids.items():
        if 1 < len(v) < 20: d = [np.sqrt(((a - b) ** 2).mean()) for i, a in enumerate(v) for b in v[i + 1:]]; print(f'{k:<14} {len(v)} variants  {min(d):4.1f} .. {max(d):4.1f} dB apart')


def table(files):
    print(f"{'file':<18}{'len':>6}{'peak':>7}{'punch':>7}{'lufs':>7}{'crest':>7}{'dc':>8}{'ends':>7}{'small':>7}   sub  low  mid pres  air")
    for p in files:
        a = facts(load(p)); print(f"{Path(p).stem:<18}{a['len']:6.2f}{a['peak']:7.1f}{a['punch']:7.1f}{a['lufs']:7.1f}{a['crest']:7.1f}{a['dc']:8.4f}{a['ends']:7.3f}{a['small']:7.1f}  " + ''.join(f'{b:5.0f}' for b in a['bands']))


def spectrum(x):
    """Average level in third octaves, 31 Hz to 16 kHz, dB relative to the loudest."""
    m = x if x.ndim == 1 else x.mean(1); f, P = signal.welch(m, SR, nperseg=8192); c = 1000 * 2 ** (np.arange(-15, 13) / 3); v = np.array([P[(f >= a / 1.122) & (f < a * 1.122)].sum() for a in c]); return c, 10 * np.log10(v / v.max() + 1e-9)


def long(out, items, w=1800, h=190, floor=70):
    img = Image.new('RGB', (w + 330, len(items) * (h + 4)), (40, 44, 60))
    for i, (t, x) in enumerate(items):
        y = i * (h + 4); img.paste(panel(x, w, h, t, None, floor), (0, y)); d = ImageDraw.Draw(img); c, v = spectrum(x); d.rectangle([w + 6, y, w + 326, y + h], fill=(8, 10, 26))
        for k, a in enumerate(v): X = w + 12 + k * 11; d.rectangle([X, y + h - 14 - max(0, (a + 60) / 60) * (h - 34), X + 8, y + h - 14], fill=(250, 180, 90) if a > -10 else (150, 110, 150))
        for g in (63, 250, 1000, 4000): k = np.argmin(np.abs(c - g)); d.text((w + 10 + k * 11, y + h - 13), {63: '63', 250: '250', 1000: '1k', 4000: '4k'}[g], fill=(200, 210, 230), font=font(10))
        d.text((w + 12, y + 2), f'{lufs(x):.1f} LUFS  peak {true_peak(x):.1f}', fill=(255, 255, 255), font=font(11))
    Path(out).parent.mkdir(parents=True, exist_ok=True); img.save(out)


def docs():
    """One line per id: the average of its takes."""
    root = Path(__file__).parent.parent; audio = root / 'game/Assets/Resources/Audio'; page = root / 'docs/SOUND.md'; head = page.read_text().split('## Measurements')[0]
    files = sorted(p for p in audio.rglob('*') if p.suffix in ('.wav', '.ogg')); size = lambda ps: sum(p.stat().st_size for p in ps) / 1e6; ids = {}
    for p in files: n = p.stem; ids.setdefault((p.parent.name, n.rsplit('_', 1)[0] if p.parent.name == 'Sfx' else n), []).append(facts(load(p)))
    rows = lambda where, loud: [f"| `{k}`{f' x{len(v)}' if len(v) > 1 else ''} | {np.mean([a['len'] for a in v]):.2f} | {max(a['peak'] for a in v):.1f} | {np.mean([a[loud] for a in v]):.1f} | {np.mean([a['small'] for a in v]):.1f} |" for (w, k), v in ids.items() if w == where]
    mixes = []
    for place in ('bottom', 'row', 'gale', 'eye'): x = sum(load(audio / f'Music/{place}_{i}.ogg') for i in (1, 2, 3, 4)); mixes.append(f'`{place}` {lufs(x):.1f} LUFS, peak {true_peak(x):.1f}')
    top = '|---|---|---|---|---|'; out = [head.rstrip(), '', '## Measurements', '',
        'Written by `.venv/bin/python audio/look.py docs`. Peak is true peak in dBFS, the highest of the takes. Loudness of effects is the loudest 100 ms, K-weighted;',
        'of music and beds BS.1770 integrated LUFS. "Small" is the same loudest 100 ms with everything under 400 Hz gone, which is what a telephone plays.', '',
        f'{len(files)} files. Sources: effects {size(p for p in files if p.parent.name == "Sfx"):.1f} MB, music {size(p for p in files if p.parent.name == "Music"):.1f} MB, beds {size(p for p in files if p.parent.name == "Beds"):.1f} MB (Unity encodes them again, see above).', '',
        'All four stems together: ' + '; '.join(mixes) + '.', '', '| effect | s | peak | loudness | small |', top, *rows('Sfx', 'punch'), '', '| music and beds | s | peak | LUFS | small |', top, *rows('Music', 'lufs'), *rows('Beds', 'lufs')]
    page.write_text('\n'.join(out) + '\n')


if __name__ == '__main__':
    cmd, *rest = sys.argv[1:]
    if cmd == 'sheet': sheet(rest[0], [(Path(p).stem, load(p)) for p in rest[1:]])
    elif cmd == 'variants': variants(Path(__file__).parent.parent / 'game/Assets/Resources/Audio/Sfx')
    elif cmd == 'docs': docs()
    elif cmd == 'long': long(rest[0], [(Path(p).stem, load(p)) for p in rest[1:]])
    else: table(rest or sorted(str(p) for p in (Path(__file__).parent.parent / 'game/Assets/Resources/Audio').rglob('*') if p.suffix in ('.wav', '.ogg')))
