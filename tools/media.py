"""Makes the website's and the README's pictures and films from what tools/media.sh photographed.   .venv/bin/python tools/media.py Captures/media
Everything here is written again on every run: site/img and site/media, but never the link card and the icons in site/img, which come with the app's own (art/ui)."""
import os, re, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

os.environ['SVT_LOG'] = '1'; ROOT = Path(__file__).resolve().parent.parent; RAW = Path(sys.argv[1]); IMG = ROOT / 'site/img'; FILM = ROOT / 'site/media'
INK = (28, 35, 80); JELLY, GLASS = 8, 9
HERO, PLACE, FADE = 10, 5, .7                                    # seconds of the loops, and of the dissolve that closes them (the cameras sway with the same period)
# panel, film, the sound to wait for, seconds after it, and the part of the picture to keep: middle x, middle y, height
STRIP = [('fire', 'fire_mate', .045, .56, .5, 1), ('hit', 'fwip', .2, .5, .5, 1), ('hit', 'splash', .1, .5, .5, 1), ('tongue', 'tongue', .16, .56, .54, .92), ('bank', 'bell', .1, .48, .5, 1)]


def ffmpeg(*args): subprocess.run(['ffmpeg', '-y', '-v', 'error', *map(str, args)], check=True)


def save(im, name, quality=82):
    to = IMG / f'{name}.webp'; to.parent.mkdir(parents=True, exist_ok=True); im.save(to, quality=quality, method=6, alpha_quality=88); return to


# ---------------------------------------------------------------- cut-outs
def cut(name, solid=20):
    """The thing itself: whatever else the picture caught is dropped, and with solid the light it throws."""
    a = np.asarray(Image.open(RAW / f'{name}.png').convert('RGBA')).copy(); blobs, n = ndimage.label(ndimage.binary_dilation(a[..., 3] > solid, iterations=6 if solid < 99 else 1))
    if n > 1 or solid > 99: keep = 1 + np.argmax(ndimage.sum(a[..., 3], blobs, range(1, n + 1))); a[blobs != keep] = 0
    return Image.fromarray(a)


def box(im, pad=0):
    x0, y0, x1, y1 = Image.fromarray((np.asarray(im)[..., 3] > 12).astype(np.uint8) * 255).getbbox(); return x0 - pad, y0 - pad, x1 + pad, y1 + pad


def shrink(im, size):
    """Resizes without dark rims: colours count as much as they cover."""
    a = np.asarray(im).astype(np.float32) / 255; a[..., :3] *= a[..., 3:]
    b = np.stack([np.asarray(Image.fromarray(a[..., i]).resize(size, Image.LANCZOS)) for i in range(4)], -1).clip(0, 1); b[..., :3] /= np.maximum(b[..., 3:], 1e-4); return Image.fromarray((b.clip(0, 1) * 255 + .5).astype(np.uint8))


def ink(im, width, thick=0):
    """The game's navy pen round the outside. Light and glow (thinner than half) stay outside the line, and so do hairs thinner than thick."""
    a = np.asarray(im).astype(np.float32) / 255; solid = ndimage.binary_fill_holes(a[..., 3] > .5); solid = ndimage.binary_opening(solid, iterations=thick) if thick else solid; far = ndimage.distance_transform_edt(~solid); line = np.clip(width + .5 - far, 0, 1); line[solid] = np.where(a[..., 3] > .97, 1, 0)[solid]
    edge = ndimage.distance_transform_edt(solid); line = np.where(solid & (edge < 1.5), 1, line)
    al = a[..., 3:]; under = line[..., None] * (1 - al); out = al + under; rgb = (a[..., :3] * al + np.array(INK, np.float32) / 255 * under) / np.maximum(out, 1e-4); return Image.fromarray((np.concatenate([rgb, out], -1).clip(0, 1) * 255 + .5).astype(np.uint8))


def portrait(name, size, pen, frame=None, pad=.02, solid=20, thick=0):
    """One cut-out, inked, size pixels wide. frame: the part of the photograph to show, when several must stay at one scale."""
    im = cut(name, solid); b = frame or box(im); p = int((b[2] - b[0]) * pad) + 14; im = im.crop((b[0] - p, b[1] - p, b[2] + p, b[3] + p)); w = size * 2; im = shrink(im, (w, round(im.height * w / im.width))); return shrink(ink(im, pen * 2, thick), (size, round(im.height / 2)))


def cutouts():
    for k in range(14): save(portrait(f'kind-{k}', 380, 2.2, None, .02, 190 if k == GLASS else 20, 5 if k == JELLY else 0), f'kinds/{k}')
    for k in range(12): save(portrait(f'frog-{k}', 300, 2, (170, 150, 1250, 1230)), f'frogs/{k}')
    save(portrait('wellington', 620, 2.4), 'toy/wellington', 86); save(portrait('stand', 560, 2.4), 'toy/stand', 86); save(portrait('lilypad', 360, 2), 'toy/lilypad')
    cell, frog, small = 184, 320, 130; sheet = Image.new('RGBA', (13 * cell, 4 * cell + frog + small))          # js/toy.js knows this grid
    for k in range(13):
        for i, f in enumerate(('0', '.4', '.75', '1')): sheet.alpha_composite(portrait(f'toy-{k}-{f}', cell, 1.5, (90, 110, 1310, 1330), 0, 190 if k == GLASS else 20, 3 if k == JELLY else 0), (k * cell, i * cell))
    for i, pose in enumerate(('sit', 'crouch', 'smile', 'leap', 'fall', 'gulp')): sheet.alpha_composite(portrait(pose, frog, 2, (80, 186, 1010, 1116), 0), (i * frog, 4 * cell))
    for i, name in enumerate([f'boot-{k}' for k in range(6)] + ['button-0', 'button-1']): sheet.alpha_composite(portrait(name, small, 1.8, (150, 150, 1250, 1250), 0), (i * small, 4 * cell + frog))
    save(sheet, 'toy/toy', 84)


def drawings():
    svg = ROOT / 'art/ui/svg'
    def draw(name, width):
        png = subprocess.run(['rsvg-convert', '-w', str(width), str(svg / f'{name}.svg')], check=True, capture_output=True).stdout; tmp = RAW / 'drawing.png'; tmp.write_bytes(png); return Image.open(tmp).convert('RGBA')
    logo = draw('logo', 1200); save(logo, 'logo', 88); save(logo.resize((720, round(logo.height * .6)), Image.LANCZOS), 'logo-720', 88); wheels = [draw(f'canopy_{k}', 240) for k in (0, 1)]; kicked = draw('logo_boot', 300)
    for k in (0, 1): save(wheels[k], f'toy/canopy-{k}')
    save(kicked, 'toy/kicked'); whole = Image.new('RGBA', (1350, logo.height)); whole.alpha_composite(logo)          # the site turns its own wheels, the README gets them standing still
    for k, x in ((0, .266), (1, .4377)): whole.alpha_composite(wheels[k].resize((226, 226), Image.LANCZOS), (round(x * 1200), round(.549 * logo.height)))
    whole.alpha_composite(kicked.resize((370, 240), Image.LANCZOS), (971, round(.089 * logo.height))); save(whole.resize((900, round(whole.height * 900 / 1350)), Image.LANCZOS), 'logo-whole', 88)
    for name in ('mouse_fire', 'postmark', 'sewn_boot', 'sewn_frog'): save(draw(name, 240), f'draw/{name}', 84)
    grain = np.random.default_rng(4); n = 360; pulp = sum(ndimage.gaussian_filter(grain.normal(0, 1, (n, n)), s, mode='wrap') * s * k for s, k in ((1, 1.3), (3, 1), (14, 1.1)))
    a = np.clip(np.round(np.abs(pulp) * 1.8), 0, 6) * 4.2; Image.fromarray(np.dstack([np.where(pulp[..., None] < 0, (70, 48, 20), (255, 255, 255)), a[..., None]]).astype(np.uint8)).save(IMG / 'paper.webp', lossless=True, method=6)


# ---------------------------------------------------------------- photographs and films
def stills():
    for f in sorted(RAW.glob('still-*.png')):
        im = Image.open(f).convert('RGB'); name = f.stem[6:]
        for w, q in ((1920, 82), (960, 78), (480, 76)): save(im.resize((w, w * 9 // 16), Image.LANCZOS), f'stills/{name}-{w}', q)


def when(film, sound):
    shots = [m for ln in open(ROOT / 'tools/media.shots') if ln[0] != '#' for m in re.findall(r'film=([\w-]+)', ln)]
    for ln in open(RAW / f'sound_{shots.index(film)}.txt'):
        kind, t, name, *_ = ln.split()
        if kind == 'v' and name.startswith(sound): return float(t)


def strip():
    for i, (film, sound, after, x, y, part) in enumerate(STRIP):
        ffmpeg('-ss', round(when(f'strip-{film}', sound) + after, 3), '-i', RAW / f'strip-{film}.mp4', '-frames:v', 1, RAW / 'panel.png'); im = Image.open(RAW / 'panel.png').convert('RGB'); h = im.height * part; w = h
        left = min(max(im.width * x - w / 2, 0), im.width - w); top = min(max(im.height * y - h / 2, 0), im.height - h); save(im.crop((round(left), round(top), round(left + w), round(top + h))).resize((460, 460), Image.LANCZOS), f'strip/{i}', 80)


TAG = ['-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', '-color_range', 'tv', '-an']
def loop(film, seconds, size, kb, poster, shore=None):
    """A film that ends where it begins: its last moments dissolve into its first. kb is how big it may get, AV1 and H.264.
    Most of the rain is wiped off, it costs a fortune and the page has its own. Below the shore (a share of the height) five frames
    are one: ripples cost even more than rain, and a long exposure is how one photographs water."""
    w, h = map(int, size.split(':')); y = np.linspace(0, 1, h)[:, None]; Image.fromarray((np.clip((y - (shore or 2)) / .07, 0, 1) * 255 * np.ones((1, w))).astype(np.uint8)).save(RAW / 'shore.png')
    cut = (f'[0]fps=24,split[a][b];[a]trim=0:{seconds},setpts=PTS-STARTPTS[film];[b]trim={seconds}:{seconds + FADE},setpts=PTS-STARTPTS,format=yuva444p,fade=t=out:st=0:d={FADE}:alpha=1[tail];'
           f'[film][tail]overlay=eof_action=pass,hqdn3d=2:1.5:6:6,scale={size}:flags=lanczos:out_color_matrix=bt709:out_range=tv,format=yuv420p')
    if shore: cut += ',split[dry][wet];[wet]tmix=frames=5,gblur=1.1,format=yuva420p[slow];[1]format=gray[shore];[slow][shore]alphamerge[sea];[dry][sea]overlay=format=yuv420,format=yuv420p'
    FILM.mkdir(parents=True, exist_ok=True); src = RAW / f'{film}.mp4'; rate = [f'{k * 8 // seconds}k' for k in kb]; inputs = ['-i', src, '-i', RAW / 'shore.png', '-filter_complex', cut]
    ffmpeg(*inputs, '-c:v', 'libsvtav1', '-preset', 3, '-b:v', rate[0], '-g', 300, '-svtav1-params', 'tune=0', *TAG, FILM / f'{film}.webm')
    for n in (1, 2): ffmpeg(*inputs, '-c:v', 'libx264', '-preset', 'veryslow', '-b:v', rate[1], '-pass', n, '-passlogfile', RAW / 'pass', '-profile:v', 'high', *(('-movflags', '+faststart', *TAG, FILM / f'{film}.mp4') if n == 2 else ('-an', '-f', 'null', '-')))
    ffmpeg('-ss', seconds, '-i', src, '-frames:v', 1, RAW / 'poster.png'); save(Image.open(RAW / 'poster.png').convert('RGB').resize((w, h), Image.LANCZOS), f'posters/{film}', poster)


def films():
    loop('hero', HERO, '1280:720', (1150, 1250), 74, .75); loop('hero-tall', HERO, '576:1024', (600, 680), 72, .86)
    for k in range(4): loop(f'place-{k}', PLACE, '640:360', (185, 215), 76)
    ffmpeg('-t', 5, '-i', RAW / 'hero.mp4', '-vf', 'fps=12,scale=800:-1:flags=lanczos', '-c:v', 'libwebp_anim', '-quality', 50, '-compression_level', 6, '-loop', 0, IMG / 'readme.webp')


def sounds():
    """The game's own noises, for whoever asks the page for them."""
    (FILM / 'sound').mkdir(parents=True, exist_ok=True)
    for name, clip in dict(fire='fire_2', fwip='fwip_2', splash='splash_s_0', tongue='tongue_0', bank='bank_3', ribbit='ribbit_2', hop='hop_1', heart='heart_0').items():
        ffmpeg('-i', ROOT / f'game/Assets/Resources/Audio/Sfx/{clip}.wav', '-ac', 1, '-c:a', 'libmp3lame', '-q:a', 6, FILM / f'sound/{name}.mp3')


if __name__ == '__main__':
    cutouts(); drawings(); stills(); strip(); sounds(); films(); size = lambda d: sum(f.stat().st_size for f in d.rglob('*') if f.is_file()) / 1e6; print(f'site/img {size(IMG):.1f} MB, site/media {size(FILM):.1f} MB')
