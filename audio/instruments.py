"""The band. Every player takes (midi note, seconds held, velocity 0..1, rng) and returns mono samples including the ring-out,
peaking near the velocity. Players who sing (whistle, fiddle, trombone, penny whistle) take a whole line instead and glide between notes."""
from functools import lru_cache
from dsp import *


def norm(x, v): return x / (np.max(np.abs(x)) + 1e-9) * v
def release(n, dur, t60, d): return np.where(tt(d) < dur, 1.0, np.exp(-6.908 * np.maximum(tt(d) - dur, 0) / t60))[:n]
def body(x, modes, dry=.5):
    """Wooden box: modes = [(Hz, bandwidth, gain)]"""
    return dry * x + sum(g * reson(x, f, bw) for f, bw, g in modes)


# ---------------------------------------------------------------- struck and plucked

def kalimba(n, dur, v, r):
    f = float(midi(n)) * cents(r.uniform(-3, 3)); T = np.clip(2.3 * (330 / f) ** .5, .7, 3); d = T * 1.1
    x = modal(d, [(f, 1, T), (f * 2.005, .05 * v, T * .4), (f * 5.43, .30 * v, .16), (f * 6.9, .12 * v, .09)], .0007 - .0004 * v, .004, .02)
    thumb = lp(white(.05, r), 1500) * decay(.05, .025, .001); x = mix(d, x, (body(thumb, [(190, 60, 3), (340, 70, 3), (560, 90, 2)], .3), 0, -13)); return norm(x, v)


def musicbox(n, dur, v, r):
    f = float(midi(n)) * cents(r.uniform(-4, 4)); T = np.clip(2.6 * (700 / f) ** .6, .8, 4); d = T
    x = modal(d, [(f, 1, T), (f * 1.0018, .35, T * .8), (f * 2.01, .07, T * .35), (f * 4.02, .05, .3), (f * 5.93, .30 * v, .13), (f * 8.2, .08 * v, .05)], .0002)
    tick = bp(white(.02, r), 900, 4200) * decay(.02, .012, .0005); x = mix(d, x, (body(tick, [(430, 80, 3), (930, 120, 2)], .5), 0, -22)); return norm(x, v)


def glock(n, dur, v, r):
    f = float(midi(n)); T = np.clip(2.4 * (1000 / f) ** .5, .8, 3); d = T
    return norm(modal(d, [(f, 1, T), (f * 1.0012, .3, T), (f * 2.756, .3 * v, T * .35), (f * 5.404, .14 * v, T * .12)], .0005 - .0003 * v), v)


def glass(n, dur, v, r):
    """A wet finger round a wine glass."""
    f = float(midi(n)); d = dur + 1.6; t = tt(d); a = np.minimum(t / .7, 1) ** 1.5 * release(len(t), dur, 1.8, d) * (1 + wander(d, 1.3, r, .12))
    x = sine(f * (1 + wander(d, .8, r, .0007))) + .5 * sine(f * 1.0009, d) + .07 * sine(f * 2.32, d) + .10 * sine(f * 2.0, d); x += .10 * lp(white(d, r), 200) * sine(f, d) * 6
    return norm(x * a, v)


def felt(n, dur, v, r):
    """Upright piano with the practice felt down: soft hammer, two slightly quarrelling strings, a wooden knock."""
    f = float(midi(n)); d = min(dur, 9) + .45; t = tt(d); K = int(min(24, 7500 / f)); k = np.arange(1, K + 1)[:, None]; B = 1.6e-4 * 2 ** ((n - 48) / 11)
    fk = f * k * np.sqrt(1 + B * k * k); cut = (420 + 1300 * v ** 1.4) * (1 + .25 * (n - 60) / 12); a = np.abs(np.sin(np.pi * k * .121)) * np.exp(-fk / cut) * k ** -.35 + 1e-9
    T = 8.5 * (262 / f) ** .75 / (1 + .22 * k + .03 * k * k); t = t[None, :]; x = np.zeros(t.shape[1])
    for det, g, p in ((-.45, .55, 0), (.5, .45, .7)): x += g * (a * (.78 * np.exp(-6.908 * t / (T * .55)) + .22 * np.exp(-6.908 * t / (T * 2))) * np.sin(TAU * fk * cents(det + r.uniform(-.2, .2)) * t + p * k)).sum(0)
    m = secs(.0035 + .002 * (1 - v)); x[:m] *= .5 - .5 * np.cos(np.pi * np.arange(m) / m); x = norm(x * release(len(x), dur, .22, d), 1)
    knock = modal(.12, [(88, 1, .08), (143, .8, .07), (236, .5, .05), (410, .25, .03)], .003) + .25 * lp(white(.12, r), 700) * decay(.12, .03, .002)
    return mix(d, x, (norm(knock, 1), 0, -19 + 4 * v)) * v


VIOLIN = [(276, 30, 1.2), (455, 45, 1.3), (560, 60, 1.0), (850, 120, .7), (1150, 160, .6), (2300, 600, .5)]
CELLO = [(98, 14, 1.2), (175, 24, 1.3), (230, 30, 1.0), (420, 70, .8), (760, 150, .5), (1500, 500, .35)]
BULL = [(61, 10, .8), (101, 14, 1.4), (172, 30, 1.0), (285, 60, .6), (620, 200, .3)]


def pizz(n, dur, v, r, players=3):
    d = 1.1; out = np.zeros(secs(d)); f = float(midi(n))
    for _ in range(players):
        ex = lp(white(.012, r), 1600 + 2600 * v, 1) * decay(.012, .012, .0012); s = pluck(f * cents(r.uniform(-7, 7)), d, ex, .25 + .2 * v, np.clip(.75 * (330 / f) ** .5, .25, 1.0), r.uniform(.14, .2)); add(out, s, secs(r.uniform(.0005, .013)))
    x = body(hp(out, 90), VIOLIN if n > 58 else CELLO, .45); return norm(x * decay(d, 1.3, .001), v)


def uke(n, dur, v, r):
    f = float(midi(n)); d = min(dur, 1.2) + .25; ex = lp(white(.008, r), 2300 + 1500 * v, 1) * decay(.008, .01, .0008)
    x = pluck(f * cents(r.uniform(-4, 4)), d, ex, .42, np.clip(1.1 * (330 / f) ** .5, .4, 1.4), .24); return norm(body(hp(x, 130), [(285, 50, 1.4), (470, 60, .8), (900, 140, .5)], .55) * release(len(x), dur, .10, d), v)


def bass(n, dur, v, r):
    """Upright bass, two fingers, close."""
    f = float(midi(n)); d = min(dur, 2.4) + .18; ex = lp(white(.02, r), 700 + 500 * v, 1) * decay(.02, .02, .003) + .5 * decay(.02, .012, .004)
    x = pluck(f, d, ex, .12 + .12 * v, 2.6, .27); x = warm(norm(body(hp(x, 30), BULL, .6), .8), 1.5)
    thumb = norm(modal(.1, [(105, 1, .05), (240, .6, .03), (530, .2, .02)], .004), 1); return norm(mix(d, x * release(len(x), dur, .12, d), (thumb, 0, -17)), v)


def harp(n, dur, v, r):
    f = float(midi(n)); d = 2.6; ex = lp(white(.01, r), 1500 + 1500 * v, 1) * decay(.01, .012, .002); return norm(body(pluck(f, d, ex, .5, np.clip(2.2 * (300 / f) ** .5, .7, 3), .32), [(220, 40, .8), (390, 60, .8)], .7), v)


def timp(n, dur, v, r):
    f = float(midi(n)); return norm(modal(2.2, [(f, 1, 1.7), (f * 1.504, .55, 1.2), (f * 1.98, .35, .8), (f * 2.44, .2, .5), (f * .85, .3, .12)], .006, .02, .05) + .12 * lp(white(2.2, r), 400) * decay(2.2, .09, .004), v)


# ---------------------------------------------------------------- blown and bowed, one note at a time

def reed(n, dur, v, r, beat=5, dark=0.0):
    """Harmonium and accordion: two brass reeds a few cents apart, bellows that breathe."""
    f = float(midi(n)); d = dur + .22; t = tt(d); bel = np.minimum(t / (.13 - .07 * v), 1) ** 1.3 * release(len(t), dur, .28, d) * (1 + wander(d, 2.2, r, .09)); x = np.zeros(len(t))
    for c, g in ((-beat / 2, .55), (beat / 2, .45)): w = f * cents(c + wander(d, 1.5, r, .8)); x += g * (.65 * pulse(w, .47, ph=r.uniform()) + .35 * saw(w, ph=r.uniform()))
    x = lp(x, (1100 + 1900 * v) * (1 - .5 * dark) + .4 * f, 2); x = peak(peak(x, 640, 4, .9), 1700, -3 * dark, 1); return norm(hp(x, 90) * bel, v)


def strings(n, dur, v, r, players=5, slow=.22):
    """A desk of players, stereo, each with their own vibrato and intonation."""
    f = float(midi(n)); d = dur + .55; t = tt(d); out = np.zeros((len(t), 2)); box = VIOLIN if n >= 60 else CELLO
    for p in range(players):
        vib = np.clip((t - .15) / .5, 0, 1) * np.sin(TAU * np.cumsum(5.1 + r.uniform(-.5, .5) + wander(d, 2, r, .4)) / SR + r.uniform(0, 6)) * r.uniform(7, 13); x = saw(f * cents(r.uniform(-6, 6) + vib + wander(d, 1, r, 4)), ph=r.uniform())
        x = lp(x, 900 + 2600 * v + f * .6, 1); x += .05 * bp(white(d, r), 1500, 5000, 1); a = np.clip((t - r.uniform(0, .03)) / (slow * r.uniform(.8, 1.2)), 0, 1); a = a * a * (3 - 2 * a) * release(len(t), dur + r.uniform(-.02, .04), .6, d)
        out += pan(x * a, (p / max(players - 1, 1) - .5) * 1.1)
    out = lp(peak(peak(body(out, [(m, b, g * .55) for m, b, g in box], .55), 2800, -4, .8), 330, 1.5, .8), 6500, 1); return norm(hp(out, 80), v)


def brass(n, dur, v, r, scoop=35, dark=.0):
    """Soft horn or trombone: the louder the breath, the more partials wake up."""
    return brass_line([(0, dur, n, v)], r, scoop, dark)


def choir(n, dur, v, r, voices=6):
    """The town on its roofs, singing ooh."""
    f = float(midi(n)); d = dur + .7; t = tt(d); out = np.zeros((len(t), 2))
    for p in range(voices):
        vib = np.sin(TAU * np.cumsum(4.8 + r.uniform(-.6, .6) + wander(d, 2, r, .5)) / SR + r.uniform(0, 6)) * r.uniform(8, 16); x = lp(saw(f * cents(r.uniform(-9, 9) + vib + wander(d, 1.2, r, 6)), ph=r.uniform()), 700, 1); k = r.uniform(.93, 1.08)
        x = reson(x, 340 * k, 70) * 2.2 + reson(x, 780 * k, 90) * 1.1 + reson(x, 2500 * k, 200) * .12 + .012 * white(d, r); a = np.clip((t - r.uniform(0, .06)) / .35, 0, 1); out += pan(x * a * a * (3 - 2 * a) * release(len(t), dur, .7, d), (p / (voices - 1) - .5) * 1.4)
    return norm(hp(out, 100), v)


# ---------------------------------------------------------------- singers: a line of (start, dur, note, velocity)

def track(notes, d, slide, swell, r, gap=.03, scoop=0):
    """Pitch (Hz) and breath curves for a legato line."""
    n = secs(d); t = np.arange(n) / SR; m = np.full(n, float(notes[0][2])); a = np.zeros(n)
    for k, (s, l, p, v) in enumerate(notes):
        i, j = secs(s) if s > 0 else 0, min(n, secs(s + l)); m[i:] = p; u = t[i:j] - s; slur = k and s - (notes[k - 1][0] + notes[k - 1][1]) < .04
        e = np.clip(u / swell, 0, 1); e = e * e * (3 - 2 * e) * (1 + .12 * np.sin(np.pi * np.clip(u / l, 0, 1))); x = np.clip((l - u) / gap, 0, 1); a[i:j] = np.maximum(a[i:j], v * (e * (1 - .42 * slur) + .42 * slur) * (x * (1 - .35) + .35 if l > gap else x))
        if scoop and not slur: m[i:] -= scoop / 100 * np.exp(-(t[i:] - s) / .035)
    last = secs(notes[-1][0] + notes[-1][1]); a[last:] = 0; w = np.hanning(max(3, secs(slide) | 1)); w /= w.sum(); pad = len(w) // 2
    m = np.convolve(np.pad(m, pad, 'edge'), w, 'valid')[:n]; w = np.hanning(secs(.03) | 1); w /= w.sum(); a = np.convolve(np.pad(a, len(w) // 2), w, 'valid')[:n]; return m, a


def vibrato(notes, d, rate, depth, r, after=.22):
    n = secs(d); t = np.arange(n) / SR; g = np.zeros(n)
    for s, l, p, v in notes:
        i, j = (secs(s) if s > 0 else 0), min(n, secs(s + l)); g[i:j] = np.clip((t[i:j] - s - after) / .35, 0, 1)
    w = np.hanning(secs(.08) | 1); w /= w.sum(); return np.convolve(np.pad(g, len(w) // 2), w, 'valid')[:n] * depth / 100 * np.sin(TAU * np.cumsum(rate + wander(d, 2, r, rate * .06)) / SR)


def length(notes): return notes[-1][0] + notes[-1][1] + .15
def loudness(notes): return max(n[3] for n in notes)


def whistle_line(notes, r):
    """Somebody whistling with their hands in their pockets."""
    d = length(notes); m, a = track(notes, d, .055, .07, r, .05); f = midi(m + vibrato(notes, d, 5.3, 24, r) + wander(d, 3, r, .05)); w = phase(f)
    air = lp(white(d, r), 260) * np.sin(w) * 3 + bp(white(d, r), 1500, 5200, 1) * .16; return norm((np.sin(w) + .05 * np.sin(2 * w) + .012 * np.sin(3 * w) + air * .16) * a, loudness(notes))


def pennywhistle_line(notes, r):
    d = length(notes); m, a = track(notes, d, .018, .02, r, .02); f = midi(m + vibrato(notes, d, 5.8, 16, r, .18)); w = phase(f)
    return norm((np.sin(w) + .22 * np.sin(2 * w) + .07 * np.sin(3 * w) + .02 * np.sin(4 * w) + (lp(white(d, r), 500) * np.sin(w) * 2 + bp(white(d, r), 1800, 6000, 1) * .25) * .22) * a, loudness(notes))


def fiddle_line(notes, r):
    d = length(notes); m, a = track(notes, d, .03, .035, r, .02); x = np.zeros(secs(d))
    for c, g in ((-2, 1), (5, .3)): x += g * saw(midi(m + vibrato(notes, d, 5.6, 22, r) + c / 100 + wander(d, 4, r, .05)), ph=r.uniform())
    x = lp(x, 3000, 1) + bp(white(d, r), 1200, 5000, 1) * .12; x = body(x, [(f, b * 2.5, g * .45) for f, b, g in VIOLIN], .6); return norm(hp(lp(peak(x, 3000, -5, .8), 6000, 1), 170) * a, loudness(notes))


def brass_line(notes, r, scoop=35, dark=.0):
    """Trombone when dark = 0, horn towards 1."""
    d = length(notes) + .1; m, a = track(notes, d, .07, .055, r, .045, scoop); f = midi(m + vibrato(notes, d, 5.0, 15, r, .35) + wander(d, 5, r, .035)); w = phase(f); top = loudness(notes); g = a / (top + 1e-9); x = np.zeros(len(w)); wake = (300 + 1250 * top * g ** 1.3) * (1 - .45 * dark)
    for k in range(1, int(min(22, 8000 / np.min(f)))): x += np.exp(-np.maximum(k * f - 420, 0) / wake) * np.sin(k * w + .4 * k) * (.75 if k == 1 else 1)
    x = peak(peak(x, 560, 3, .8), 1250, 1.5 - 4 * dark, .9) * a + .02 * lp(white(d, r), 900, 1) * a; return norm(x, top)


def clarinet_line(notes, r):
    d = length(notes); m, a = track(notes, d, .03, .045, r, .03); w = phase(midi(m + vibrato(notes, d, 4.8, 7, r, .4) + wander(d, 4, r, .03))); g = a / (loudness(notes) + 1e-9); x = np.sin(w)
    for k, b in ((2, .04), (3, .52), (4, .05), (5, .25), (6, .04), (7, .12), (9, .05)): x += b * g ** (.3 * k) * np.sin(k * w + k)
    return norm(lp((x + .05 * bp(white(d, r), 600, 3000, 1)) * a, 3800, 1), loudness(notes))


# ---------------------------------------------------------------- things to hit: (velocity, rng) -> mono

def kick(v, r): d = .32; return norm(sine(glide(118, 50, d, .022)) * decay(d, .24, .004) + .10 * lp(white(d, r), 900) * decay(d, .025, .002), v)
def stomp(v, r):
    """A wellington on a wooden deck."""
    d = .36; f = r.uniform(.94, 1.06); return norm(sine(glide(125 * f, 62 * f, d, .018)) * decay(d, .20, .003) + .5 * modal(d, [(148 * f, 1, .12), (236 * f, .7, .09), (415 * f, .35, .05)], .003) + .18 * lp(white(d, r), 1300) * decay(d, .04, .002), v)
def swish(v, r, d=.34):
    """A wire brush drawn round the skin."""
    e = env([(0, 0), (d * .45, 1), (d, 0)], d) ** 1.4; return norm(moving(white(d, r), lambda f, t: band(f, 3000 + 900 * np.sin(t / d * np.pi), 2.6) * .8 + band(f, 900, 1.2) * .25) * e, v)
def brush(v, r):
    d = .26; skin = modal(d, [(196, 1, .11), (322, .55, .08), (455, .25, .05)], .003, .06); wire = bp(white(d, r), 1500, 6500, 1) * (decay(d, .05, .003) + .35 * decay(d, .22, .006)); return norm(skin * .5 + wire * 1.1, v)
def ride(v, r):
    d = .55; f = 3100; x = modal(d, [(f * k, g, t) for k, g, t in ((.31, .25, .25), (.47, .3, .3), (1, .5, .4), (1.342, .45, .35), (1.71, .35, .3), (2.13, .25, .2))], .0006); return norm(x * .4 + bp(white(d, r), 4500, 11000, 1) * decay(d, .30, .002) * .6, v)
def hat(v, r): d = .09; return norm(bp(white(d, r), 5200, 12000, 1) * decay(d, .05, .0015), v)
def shaker(v, r): d = .11; return norm(bp(white(d, r), 3600, 9500, 1) * env([(0, 0), (.03, 1), (.11, 0)], d) ** 1.5, v)
def tamb(v, r): d = .28; return norm(sum(bp(white(d, r), f, f * 1.12, 1) * decay(d, t, .002) for f, t in ((4300, .12), (6100, .2), (8300, .16))), v)
def block(v, r, f=820): d = .09; return norm(modal(d, [(f, 1, .05), (f * 1.52, .4, .03), (f * 2.7, .15, .015)], .0012), v)
def spoons(v, r): d = .07; f = r.uniform(.97, 1.03); return norm(modal(d, [(1350 * f, 1, .03), (2260 * f, .5, .022), (3400 * f, .2, .012)], .0009), v)
def drip(v, r): f = r.uniform(820, 1500); return norm(bubbles(.16, r, 1, f, f * 1.01, lambda r: 0, (.07, .08), .5), v)
def bodhran(v, r): d = .3; return norm(modal(d, [(92, 1, .22), (147, .6, .15), (198, .35, .1), (256, .2, .07)], .004, .12, .02) + .12 * lp(white(d, r), 1400) * decay(d, .03, .002), v)
def swell(d, v, r):
    """Cymbal roll rising over d seconds, then ringing off."""
    L = d + 2.2; e = np.where(tt(L) < d, (tt(L) / d) ** 2.6, np.exp(-6.908 * np.maximum(tt(L) - d, 0) / 2.6)); x = moving(white(L, r), lambda f, t: band(f, 2500 + 3500 * min(t / d, 1), 3.2)); return norm(x * e, v)
