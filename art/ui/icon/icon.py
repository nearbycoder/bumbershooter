#!/usr/bin/env python3
"""The app icon: Crumpet peeking out under a marigold in the rain. One drawing, cut for every shop window.  Run through build.sh."""
import io, math, os, re, struct, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../../..'); sys.path.insert(0, os.path.join(HERE, '..'))
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from ink import *
from things import brolly, frog, drop
from draw import printed

UNITY = os.path.join(ROOT, 'game/Assets/Settings/Icons'); SITE = os.path.join(ROOT, 'site/img'); N = 1024; WIDE = 236
O = ((380.2, 409), (564.2, 409))          # where the umbrellas sit in the logo, as in TitleScreen
DEEP, MID, PALE, HOUSE = '#27447f', '#3f78a8', '#8fc7cf', (43, 49, 80)


def weather(s, small):
    """Wet evening blue, a paler glow where the sun would be, slanting rain. Wider than the icon, because Android slides it about."""
    s.raw(f'<rect x="-300" y="-300" width="1700" height="1700" fill="{DEEP}"/>')
    for r, c in ((760, mix(DEEP, MID, .45)), (590, MID), (420, mix(MID, PALE, .45))): s.fill(ellipse(512, 560, r, r * .94), c)
    for i in range(11 if small else 46):
        x = -260 + (i * 397 % 1640); y = -300 + (i * 613 % 1300); l = 150 + i * 37 % 90; s.stroke([(x, y), (x - l * .26, y + l)], 24 if small else 13, PALE, opacity=.55, amp=.4)


def pond(s, small):
    s.shape([(-300, 900), (-80, 884), (130, 872), (330, 890), (520, 876), (720, 894), (900, 874), (1120, 890), (1330, 876), (1330, 1400, 'c'), (-300, 1400, 'c')], '#2f8f98', 34 if small else 24, shade=(0, 26, '#5cbcb4'), brush=0, under=None)
    if small: return
    for x, y, w in ((236, 946, 180), (776, 956, 200), (500, 992, 170)): s.stroke([(x - w / 2, y), (x, y + 12), (x + w / 2, y - 2)], 14, '#c9ece2', opacity=.9)


def crumpet(s, small):
    """Back to front: the inside of the umbrella, its stick, her face, the canopy pulled down over her brow, the paw that holds it."""
    w = 34 if small else 25; R = 410 if not small else 424; x, y, tilt = 516, 470, -6; skin, jaw = '#8cc456', '#f3eab8'; cx = 512 if small else 486
    s.push(x, y, tilt); s.shape(ellipse(0, R * .03, R * .965, R * .15), '#8a4a1c', w, brush=0)
    if not small: s.shape([(262, -20, 'c'), (308, -20, 'c'), (308, 560), (262, 560)], WOOD, w, brush=0)
    s.pop()
    for sd in (-1, 1): s.shape(ellipse(cx + sd * 158, 596, 132, 134), skin, w, brush=0)
    face = [(cx, 566), (cx + 170, 580), (cx + 292, 668), (cx + 318, 790), (cx + 262, 910), (cx + 120, 980), (cx, 990), (cx - 120, 980), (cx - 262, 910), (cx - 318, 790), (cx - 292, 668), (cx - 170, 580)]
    s.shape(face, skin, w, shade=(22, 14), brush=0 if small else 1); s.clip(face); s.fill([(cx - 330, 818), (cx - 180, 862), (cx, 876), (cx + 180, 862), (cx + 330, 818), (cx + 300, 1010), (cx - 300, 1010)], jaw)
    if not small:
        for px, py, r in ((-262, 716, 24), (-236, 772, 15), (250, 694, 26), (6, 610, 20), (44, 640, 12)): s.dot(cx + px, py, r, MOSS, r * .8)
    s.unclip()
    for sd in (-1, 1):
        ex, ey = cx + sd * 158, 596; s.fill(ellipse(ex + 2, ey + 2, 122, 124), skin); s.dot(ex, ey + 3, 106, dark(skin, .42) if not small else WHITE); s.dot(ex, ey + 3, 97, WHITE)      # one skin over brow and cheek
        r = 62 if not small else 66; s.dot(ex + 8, ey + 10, r, INK, r * 1.08); s.dot(ex + 30, ey - 16, r * (.36 if not small else .44), WHITE)
        if not small: s.dot(ex - 14, ey + 38, r * .16, WHITE)
        s.dot(cx + sd * 236, 772, 46 if small else 40, '#f09a94', 28 if not small else 34, .95)
    s.stroke([(cx - 196, 744), (cx - 110, 806), (cx, 824), (cx + 110, 806), (cx + 196, 744)], w * 1.02)
    if not small: s.stroke([(cx - 216, 752), (cx - 196, 742), (cx - 182, 726)], w * .8); s.stroke([(cx + 216, 752), (cx + 196, 742), (cx + 182, 726)], w * .8); s.dot(cx - 22, 700, 7, dark(skin, .5)); s.dot(cx + 22, 700, 7, dark(skin, .5))
    brolly(s, x, y - 16, R, 0, tilt, shaft=False, ink=w, underside=False)
    px, py = 848, 796
    for dx, dy, rx, ry in () if small else ((-30, -44, 60, 28), (-38, 4, 64, 29), (-28, 50, 56, 27)): s.shape(ellipse(px + dx, py + dy, rx, ry), skin, w * .8, shade=(8, 6), brush=0)
    for dx, dy, r in ((78, 596, 34), (956, 524, 30)) if not small else ((74, 600, 48),): s.shape(drop(dx, dy, r), '#d5f0f2', w * .66, brush=0)


def draw(small=False, layers=('weather', 'crumpet', 'pond'), wide=False):
    """wide: the same drawing with room all round it, for layers that get cropped."""
    s = Sheet(N, N, 7, 27, (6, 5), 3)
    for l in layers: globals()[l](s, small)
    out = s.svg(); return out.replace(f'viewBox="0 0 {N} {N}"', f'viewBox="{-WIDE} {-WIDE} {N + 2 * WIDE} {N + 2 * WIDE}"') if wide else out


def raster(svg, size, grain=1.1):
    png = subprocess.run(['rsvg-convert', '-w', '1024', '-h', '1024'], input=svg.encode(), stdout=subprocess.PIPE, check=True).stdout
    im = Image.open(io.BytesIO(png)).convert('RGBA'); im = printed(im, grain, 5) if grain else im
    return im if size == 1024 else im.resize((size, size), Image.LANCZOS)


def tile(im, radius=.225, inset=0, edge=20):
    """Rounded like a pebble, with the ink line of everything else round it."""
    n = 1024; big = Image.new('L', (n * 2, n * 2), 0); ImageDraw.Draw(big).rounded_rectangle((8, 8, n * 2 - 8, n * 2 - 8), radius * n * 2, 255); hole = Image.new('L', (n * 2, n * 2), 0); e = edge * 2
    ImageDraw.Draw(hole).rounded_rectangle((e, e, n * 2 - e, n * 2 - e), radius * n * 2 - e * .8, 255); mask = big.resize((n, n), Image.LANCZOS); hole = hole.resize((n, n), Image.LANCZOS)
    out = Image.new('RGBA', (n, n), (28, 35, 80, 255)); out.paste(im, (0, 0), hole); out.putalpha(mask)
    if not inset: return out
    k = round(n * (1 - 2 * inset)); back = Image.new('RGBA', (n, n), (0, 0, 0, 0)); small = out.resize((k, k), Image.LANCZOS); sh = Image.new('RGBA', (n, n), (20, 24, 60, 0)); al = Image.new('L', (n, n), 0); at = (n - k) // 2
    al.paste(small.getchannel('A'), (at, at + 12)); sh.putalpha(al.filter(ImageFilter.GaussianBlur(16)).point(lambda v: int(v * .4))); back = Image.alpha_composite(back, sh); top = Image.new('RGBA', (n, n), (0, 0, 0, 0)); top.paste(small, (at, at)); return Image.alpha_composite(back, top)


def shrink(im, size): return im.resize((size, size), Image.LANCZOS)


def ico(images, path):
    """PNG entries, largest last; Windows has read these since Vista."""
    data = []
    for im in images: b = io.BytesIO(); im.save(b, 'PNG'); data.append(b.getvalue())
    out = struct.pack('<HHH', 0, 1, len(images)); at = 6 + 16 * len(images)
    for im, d in zip(images, data): out += struct.pack('<BBBBHHII', im.width % 256, im.height % 256, 0, 0, 1, 32, len(d), at); at += len(d)
    open(path, 'wb').write(out + b''.join(data))


def main():
    for p in (UNITY, SITE): os.makedirs(p, exist_ok=True)
    full, small = draw(), draw(True); open(os.path.join(HERE, 'icon.svg'), 'w').write(full); open(os.path.join(HERE, 'icon_small.svg'), 'w').write(small)
    front, back = draw(layers=('crumpet',)), draw(layers=('weather', 'pond')); open(os.path.join(HERE, 'icon_front.svg'), 'w').write(front); open(os.path.join(HERE, 'icon_back.svg'), 'w').write(back)
    F, S = raster(full, 1024), raster(small, 1024, .6); T, TS = tile(F), tile(S, edge=34)
    T.save(os.path.join(UNITY, 'icon.png')); shrink(TS, 128).save(os.path.join(UNITY, 'icon_small.png')); tile(F, .225, .098, 12).save(os.path.join(UNITY, 'icon_mac.png')); F.convert('RGB').save(os.path.join(UNITY, 'icon_ios.png'))
    # Android: both layers are 108 dp, of which the middle 66 to 72 are ever seen
    front = raster(draw(layers=('crumpet', 'pond'), wide=True), 432); front.save(os.path.join(UNITY, 'icon_android_front.png')); mono(front).save(os.path.join(UNITY, 'icon_android_mono.png'))
    raster(draw(layers=('weather',), wide=True), 432).convert('RGB').save(os.path.join(UNITY, 'icon_android_back.png'))
    sign = Image.new('RGBA', (640, 360), (0, 0, 0, 0)); sign.alpha_composite(tile(F, .5).resize((272, 272), Image.LANCZOS), (22, 44)); name = mark(318); sign.alpha_composite(name, (306, (360 - name.height) // 2)); sign.save(os.path.join(UNITY, 'banner_front.png'))
    F.resize((640, 640), Image.LANCZOS).crop((0, 0, 8, 360)).resize((640, 360)).filter(ImageFilter.GaussianBlur(30)).convert('RGB').save(os.path.join(UNITY, 'banner_back.png'))
    launch = Image.new('RGB', (2048, 1152), HOUSE); hole = tile(F, .5, 0, 14).resize((560, 560), Image.LANCZOS); launch.paste(hole, (744, 296), hole); launch.save(os.path.join(UNITY, 'launch.png'))
    shrink(T, 512).save(os.path.join(SITE, 'icon-512.png')); shrink(T, 192).save(os.path.join(SITE, 'icon-192.png')); shrink(F, 180).convert('RGB').save(os.path.join(SITE, 'apple-touch-icon.png'))
    ico([shrink(TS, 16), shrink(TS, 32), shrink(TS, 48)], os.path.join(SITE, 'favicon.ico'))
    body = re.sub(r' d="([^"]+)"', lambda m: f' d="{thin(m[1])}"', small[small.index('>') + 1:-6]); open(os.path.join(SITE, 'favicon.svg'), 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {N} {N}"><clipPath id="tile"><rect width="{N}" height="{N}" rx="230"/></clipPath><g clip-path="url(#tile)">{body}</g></svg>')


def art(name, width):
    return Image.open(io.BytesIO(subprocess.run(['rsvg-convert', '-w', str(round(width)), os.path.join(HERE, '../svg', name + '.svg')], stdout=subprocess.PIPE, check=True).stdout)).convert('RGBA')


def mark(width, boot=False):
    """The logo as the title shows it, umbrellas spun into place, with or without the boot that flies over."""
    k = width / 1060; over = round(60 * k) if boot else 0; out = Image.new('RGBA', (round(width) + over * 3, round(560 * k) + over), (0, 0, 0, 0)); name = art('logo', width); out.alpha_composite(name, (0, over))
    for i, (x, y) in enumerate(O): c = art(f'canopy_{i}', 202 * k).rotate(11 + 19 * i, Image.BICUBIC); out.alpha_composite(c, (round(x * k - c.width / 2), round(y * k - c.height / 2) + over))
    if boot: b = art('logo_boot', 330 * k).rotate(14, Image.BICUBIC, True); out.alpha_composite(b, (out.width - b.width, 0))
    return out


def thin(path, e=1.6):
    """A favicon needs a tenth of the points: drops every point that a straight line already passes."""
    def keep(p):
        if len(p) < 3: return p
        (ax, ay), (bx, by) = p[0], p[-1]; l = math.hypot(bx - ax, by - ay); far = [abs((bx - ax) * (ay - y) - (ax - x) * (by - ay)) / l if l > 1 else math.hypot(x - ax, y - ay) for x, y in p]; i = max(range(len(p)), key=far.__getitem__)
        return [p[0], p[-1]] if far[i] < e else keep(p[:i + 1])[:-1] + keep(p[i:])
    out = ''
    for part in re.findall(r'M[^M]+', path): pts = [(float(x), float(y)) for x, y in re.findall(r'(-?[\d.]+)[ ,]+(-?[\d.]+)', part)]; out += 'M' + 'L'.join(f'{x:.0f} {y:.0f}' for x, y in keep(pts)) + ('Z' if 'Z' in part else '')
    return out


def mono(im):
    """For themed icons: the ink whole, the paint as a tint."""
    ink = im.convert('L').point(lambda v: 255 if v < 70 else 235 - v if v < 130 else 96); ink = ImageChops.multiply(ink, im.getchannel('A')); out = Image.new('RGBA', im.size, (255, 255, 255, 0)); out.putalpha(ink); return out


if __name__ == '__main__': main()
