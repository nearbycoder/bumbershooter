"""Weather and places that never stop: seamless stereo loops.   .venv/bin/python audio/beds.py
Each file is its loop plus one second (TAIL) that overlaps its own start at equal power; Audio/Loop.cs plays them that way."""
import sys
from concurrent.futures import ProcessPoolExecutor
from music import OUT
from dsp import *
from sfx import ring_round, TAIL
import instruments as I

BEDS = {}
def bed(seconds, loud=-24):
    def put(fn): BEDS[fn.__name__] = (fn, seconds, loud); return fn
    return put


def two(fn): return np.stack([fn(0), fn(1)], 1)
def slow(d, r, rate, depth): return 10 ** (wander(d, rate, r, depth) / 20)


def drops(d, r, per_second, lo, hi, t60=(.006, .028), rise=.5, tilt=1.0):
    """Rain on water, drop by drop: every one a tiny bubble with its own place, pitch and size."""
    out = np.zeros((secs(d), 2))
    for _ in range(int(per_second * d)):
        f = np.exp(r.uniform(np.log(lo), np.log(hi))); T = r.uniform(*t60); t = tt(T * 1.2); b = np.sin(TAU * f * (t + rise * t * t / T)) * np.exp(-6.9 * t / T); b[:20] *= np.linspace(0, 1, min(20, len(b)))[:len(b[:20])]
        add(out, pan(b, r.uniform(-1, 1)), int(r.uniform(0, d - .05) * SR), min(np.exp(r.normal(-1.6, .8)), 1.2) * (lo / f) ** (.5 * tilt))
    return out


def ticks(d, r, per_second, modes, spread=.35):
    """Rain on something hard."""
    out = np.zeros((secs(d), 2)); kinds = [modal(.06, [(f * k, g, t) for f, g, t in modes], .0005) for k in np.linspace(1 - spread, 1 + spread, 24)]
    for _ in range(int(per_second * d)): add(out, pan(kinds[r.integers(24)], r.uniform(-1, 1)), int(r.uniform(0, d - .07) * SR), min(np.exp(r.normal(-1.7, .8)), 1.2))
    return out


def at(x, loud): return x * db(loud - lufs(x))


@bed(16, -27)
def rain_soft(d, r):
    mist = two(lambda c: bp(white(d, r), 900, 5200, 1)) * slow(d, r, .4, 2)[:, None]; return lp(at(drops(d, r, 130, 700, 3000), -24) + at(mist, -28) + at(drops(d, r, 5, 420, 1100, (.03, .07)), -32) + at(two(lambda c: bp(pink(d, r), 180, 700, 1)), -34), 7500, 1)


@bed(16, -24)
def rain_hard(d, r):
    roar = two(lambda c: bp(pink(d, r), 220, 3800, 1)) * slow(d, r, .5, 2.5)[:, None]; return lp(at(roar, -24) + at(drops(d, r, 420, 480, 2400, (.008, .035)), -25) + at(ticks(d, r, 120, [(820, 1, .012), (1900, .5, .007)]), -31) + at(drops(d, r, 9, 300, 800, (.04, .09)), -33), 6500, 1)


@bed(18, -27)
def rain_roof(d, r):
    """Slates, a tin gutter, and a bucket somebody put out years ago."""
    slate = ticks(d, r, 170, [(640, 1, .016), (1370, .6, .011), (2500, .25, .006)]); trickle = drops(d, r, 60, 380, 1300, (.015, .05), .4) * (.6 + .4 * wander(d, .8, r))[:, None]; bucket = np.zeros((secs(d), 2))
    for k in range(13): add(bucket, pan(modal(.5, [(midi(m := r.choice([60, 62, 64, 67, 69, 72])), 1, .35), (midi(m) * 2.7, .3, .12)], .0012), .45), int((k * 1.37 + r.uniform(.2, .9)) * SR), r.uniform(.4, 1))
    return at(slate, -26) + at(trickle, -29) + at(reverb(bucket, room(.5, .5, 3500, 3), False) + bucket, -36) + at(two(lambda c: bp(pink(d, r), 250, 2600, 1)), -32)


def gusty(d, r, centre, octaves, rate, swing, extra=None):
    g = wander(d, rate, r, 1); pts = tt(d)[::441]
    def one(c): h = np.roll(g, int(c * .35 * SR)); hh = h[::441]; return moving(pink(d, r), lambda f, t: band(f, centre * 2 ** (swing * np.interp(t, pts, hh)), octaves), 2048) * 10 ** (h * swing * 5 / 20)
    return two(one)


@bed(20, -25)
def wind_low(d, r): return at(gusty(d, r, 230, 1.8, .35, .55), -25) + at(gusty(d, r, 620, 1.4, .5, .6), -33)


@bed(16, -28)
def wind_high(d, r):
    """Round the corner of a chimney: three thin voices that slide about."""
    return at(gusty(d, r, 900, .28, .55, .40), -30) + at(gusty(d, r, 1380, .22, .7, .35), -33) + at(gusty(d, r, 560, .35, .45, .4), -32) + at(gusty(d, r, 1500, 1.8, .5, .5), -33)


@bed(20, -28)
def marsh(d, r):
    """Reeds leaning on each other, water under them, frogs who are not on the payroll, a long way off."""
    from sfx import croak
    reeds = gusty(d, r, 3000, 1.7, .45, .7); lap = two(lambda c: moving(pink(d, r), lambda f, t: band(f, 340, 1.6), 1024) * np.clip(wander(d, 1.1, r, .9), 0, 1) ** 1.5) ; far = np.zeros((secs(d), 2))
    for _ in range(26):
        f = midi(r.choice([60, 62, 64, 67, 69]) - 5); p = r.uniform(-1, 1); s = r.uniform(.2, d - 1.5); g = r.uniform(.3, 1)
        for k in range(r.integers(1, 4)): L = .13; add(far, pan(croak(L, float(f), 44, env([(0, 0), (.02, 1), (.1, .7), (L, 0)], L), r), p), int((s + k * .24) * SR), g * .8 ** k)
    far = np.tanh(lp(reverb(far, room(1.6, 2, 1800, 9, .03, .3), False), 1500, 1) * 2); return at(reeds, -32) + at(lap, -32) + at(drops(d, r, 7, 380, 1100, (.03, .09)), -35) + at(far, -33)


@bed(20, -26)
def harbour(d, r):
    """Slow wash against piles, halyards slapping a mast, old wood complaining, a bell buoy that has given up."""
    t = tt(d); sea = two(lambda c: moving(pink(d, r), lambda f, s: band(f, 420 + 320 * np.sin(TAU * s / 6.67 + c), 2.2), 2048) * (.35 + .65 * (.5 + .5 * np.sin(TAU * t / 6.67 + c * .6)) ** 2)); rig = np.zeros((secs(d), 2)); s = .4
    while s < d - 1: add(rig, pan(modal(.5, [(1180 * (k := r.uniform(.97, 1.03)), 1, .22), (1930 * k, .5, .14), (3150 * k, .2, .07), (420, .5, .05)], .0005), .5), int(s * SR), r.uniform(.2, 1)); s += r.choice([.17, .2, .9, 1.6, 2.1]) * r.uniform(.8, 1.2)
    wood = np.zeros((secs(d), 2))
    for a, L, f in ((3.1, .9, 96), (8.7, .7, 118), (14.6, 1.1, 84)): tt_ = tt(L); w = saw(f * (1 + .25 * np.sin(np.pi * tt_ / L)) * (1 + wander(L, 25, r, .12))); add(wood, pan(I.body(w, [(330, 40, 1), (610, 60, .8), (1150, 120, .4)], 0) * np.sin(np.pi * tt_ / L) ** 2, -.5), int(a * SR))
    buoy = np.zeros((secs(d), 2))
    for a, g in ((1.6, 1), (2.9, .6), (11.2, .9), (12.3, .5), (17.9, .7)): add(buoy, pan(modal(3, [(392, 1, 2.4), (394, .6, 2.2), (940, .4, 1.1), (1570, .15, .5)], .002), -.7), int(a * SR), g)
    hall = room(1.8, 2.2, 2600, 12, .03, .3); far = lp(reverb(buoy, hall, False), 1600, 1); return at(sea, -26) + at(rig + reverb(rig, hall, False) * .5, -37) + at(wood + reverb(wood, hall, False) * .4, -38) + at(far, -35)


@bed(20, -27)
def eye_air(d, r):
    """Inside the storm's eye: the wind has been taught a chord (G, the key of the music there)."""
    voices = np.zeros((secs(d), 2))
    for m, g in ((43, .8), (50, 1), (55, .9), (62, .8), (69, .55), (74, .5), (79, .3), (86, .18)):
        f = float(midi(m))
        for c in (0, 1): voices[:, c] += lp(white(d, r), 2.2, 1) * 60 * np.sin(phase(f * (1 + wander(d, .3, r, .0012)))) * g * (.6 + .4 * wander(d, .25, r))
    return at(voices, -28) + at(gusty(d, r, 480, 2.4, .3, .4), -31) + at(gusty(d, r, 2600, 1.2, .4, .5), -40)


def render(name):
    fn, seconds, loud = BEDS[name]; n, tail = secs(seconds), secs(TAIL); r = rng([7, *name.encode()]); x = hp(fn(seconds + TAIL, r), 35, 1); x = ring_round(x, n, tail); x *= db(loud - lufs(x)); pk = true_peak(x)
    if pk > -2: x = np.tanh(x * 1.2) / 1.2
    save_ogg(OUT / 'Beds' / f'{name}.ogg', x, 2); heard = np.vstack([x[:n]] * 2); heard[n:n + tail] += x[n:n + tail]; e = [to_db(np.sqrt((heard[i:i + 2205] ** 2).mean())) for i in range(secs(3), 2 * n - 2205, 2205)]; seam = e[len(e) // 2 - 12:len(e) // 2 + 30]
    return f'{name:<10} {lufs(x):6.1f} LUFS  peak {true_peak(x):5.1f}  level round the seam {min(seam):.1f}..{max(seam):.1f}, elsewhere {min(e):.1f}..{max(e):.1f}'


if __name__ == '__main__':
    with ProcessPoolExecutor(8) as pool: print('\n'.join(pool.map(render, sys.argv[1:] or BEDS)))
