"""Every sound effect in docs/SOUND.md, made from nothing.   .venv/bin/python audio/sfx.py [id ...]
A sound is a function (variant, rng) -> mono samples. Family: wet, rubbery, woody, brassy, toy-like. Attacks take a few
milliseconds and the 2 to 5 kHz region stays low, because some of these play thousands of times an hour."""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from dsp import *
import instruments as I

OUT = Path(__file__).parent.parent / 'game/Assets/Resources/Audio/Sfx'
SOUNDS = {}


def sound(count=1, peak_db=-3.0, ogg=False, ends=(.0007, .012), name=None, every=0):
    """every: seconds from one go to the next when it is held as a loop (silence is added)."""
    def put(fn): SOUNDS[name or fn.__name__] = (fn, count, peak_db, ogg, ends, every); return fn
    return put


_wet = room(.16, .35, 3800, 5, .004, .9, .2)
def pond(x, g=-20, d=None):
    """The same small wet place round every sound: first reflections off water."""
    y = signal.fftconvolve(x, _wet.mean(1)); y = y * db(g); y[:len(x)] += x; return y[:secs(d)] if d else y
def vary(r, pct): return 1 + r.uniform(-pct, pct) / 100
def noise_band(d, r, centre, octaves): return moving(white(d, r), lambda f, t: band(f, centre(t) if callable(centre) else centre, octaves), 512)


# ---------------------------------------------------------------- the Wellington

def thoonk(d, r, low, tall=1.0, air=0, wob=0):
    """Boot leaves a brass bell: a cork out of a very big bottle, a puff, a wobbling rubber tail."""
    cork = sine(glide(low * 2.5, low, d, .020)) * decay(d, .19, .0025) + .30 * sine(glide(low * 5, low * 2, d, .016)) * decay(d, .09, .003)
    pipe = modal(d, [(low * k * tall, g, t) for k, g, t in ((3.45, 1, .085), (5.2, .7, .06), (7.9, .45, .042), (11.6, .3, .03), (16.5, .18, .02), (23, .10, .014))], .0007, .30, .010)
    pop = sine(glide(400 * tall, 880 * tall, d, .017)) * decay(d, .105, .004) + .4 * sine(glide(760 * tall, 1500 * tall, d, .014)) * decay(d, .06, .003)      # the cork itself: small speakers hear only this
    puff = noise_band(d, r, lambda t: 520 + 1300 * np.exp(-t / .045), 2.2) * env([(0, 0), (.010, 1), (d, 0)], d) * decay(d, .15, .001)
    rate = 21 * vary(r, 12); t = tt(d); wb = np.sin(TAU * rate * t + r.uniform(0, 6)) * np.exp(-t / .11); f = low * 1.62 * (1 + .17 * wb)
    rubber = warm((sine(f) + .5 * sine(2 * f) + .18 * sine(3 * f)) * (.7 + .3 * wb) * env([(0, 0), (.035, 1), (d, 0)], d) * decay(d, .46, .001), 1.6)
    coil = sum(sine(glide(a * 1.5, a, d, .03)) * g for a, g in ((690, 1), (1130, .6), (1710, .3))) * (1 + .7 * np.sin(TAU * 43 * t)) * decay(d, .12, .004)
    return warm(mix(d, (cork, 0, 0), (pop, .003, -2), (pipe / np.abs(pipe).max(), 0, -2), (puff, 0, 3 + air), (rubber, 0, -8 + wob), (coil, .004, -29)), 1.15)


@sound(4)
def fire(i, r): return lp(pond(thoonk(.44, r, [96, 88, 104, 92][i], [1, 1.10, .93, 1.04][i], [0, 2.5, -1.5, 1][i], [0, 2, 1, -2][i]), -19), 7000, 1)


@sound(3)
def fire_mate(i, r): return lp(hp(pond(thoonk(.27, r, [142, 158, 133][i], .9, 2, -2), -11), 120, 1), 3600, 1)


@sound(3)
def crank(i, r):
    d = .30; out = np.zeros(secs(d)); n = 5
    for k in range(n):
        at = .232 * (k / (n - 1)) ** .92 + r.uniform(-.003, .003); up = 1 + .035 * k; f = [1, 1.06, .95][i] * up
        tick = modal(.05, [(760 * f, 1, .022), (1480 * f, .7, .016), (2350 * f, .5, .012), (3700 * f, .25, .008), (290 * f, .5, .03)], .0003); add(out, tick, secs(at + .001), .65 + .35 * (k / n))
        add(out, modal(.03, [(520 * f, 1, .014), (1150 * f, .7, .01), (2600 * f, .3, .007)], .0004), secs(at + .013), .3)
    spring = sine(np.linspace(172, 236, secs(d)) * [1, 1.05, .96][i]) * env([(0, 0), (.1, 1), (.24, .9), (.3, 0)], d) * (1 + .4 * np.sin(TAU * 19 * tt(d)))
    return pond(lp(out / np.abs(out).max() + spring * .07 + noise_band(d, r, 900, 2) * .06 * env([(0, 0), (.1, 1), (.3, 0)], d), 8000, 1), -18)


@sound(2)
def load(i, r):
    d = .34; s = .15; t = tt(s); f = [420, 470][i] * (1 + .55 * np.sin(np.pi * t / s) ** 1.2) * (1 + .03 * np.sign(np.sin(TAU * 58 * t)) * r.uniform(.8, 1.2)) * (1 + wander(s, 60, r, .03))
    squeak = saw(f); squeak = reson(squeak, 760, 160) + reson(squeak, 1350, 260) * .8 + reson(squeak, 2400, 400) * .4; squeak *= env([(0, 0), (.02, .7), (.11, 1), (s, 0)], s)
    pop = sine(np.linspace(250, 620, secs(.07))) * decay(.07, .055, .002); thud = sine(glide(190, 92, .14, .02)) * decay(.14, .12, .003) + .5 * modal(.14, [(410, 1, .04), (730, .7, .03), (1450, .35, .02)], .0007)
    return pond(mix(d, (squeak, 0, -9), (pop, .155, -3), (thud, .16, 0), (noise_band(.1, r, 1000, 2.2) * decay(.1, .05, .004), .155, -4)), -17)


@sound(1)
def ready(i, r): return pond(modal(.9, [(1568, 1, .75), (1572, .4, .7), (784, .25, .3), (1568 * 2.74, .22, .25), (1568 * 5.2, .06, .08)], .0002), -18)


@sound(1)
def empty(i, r):
    d = .26; flap = np.zeros(secs(d))
    for k, at in enumerate((0, .034, .075, .124)): add(flap, sine(glide(230, 150, .06, .01)) * decay(.06, .035, .004), secs(at + .001), .8 ** k)
    return pond(lp(noise_band(d, r, lambda t: 750 - 1200 * t, 1.6) * env([(0, 0), (.012, 1), (d, 0)], d, 2) + flap * .20, 4500, 1), -20)


# ---------------------------------------------------------------- umbrellas

@sound(5)
def hit(i, r):
    """Boot meets taut canopy."""
    d = .24; f = [172, 186, 161, 178, 194][i]; skin = modal(d, [(f * k, g * vary(r, 25), t) for k, g, t in ((1, .9, .13), (1.593, .65, .10), (2.136, .55, .085), (2.653, .5, .07), (3.16, .42, .055), (4.06, .3, .045), (5.6, .2, .03), (7.4, .11, .02), (10.2, .08, .014))], .0005, .42, .010)
    slap = noise_band(d, r, lambda t: 680 + 1100 * np.exp(-t / .018), 2.1) * decay(d, .06, .0012); boot = sine(glide(170, 84, d, .014)) * decay(d, .10, .002); t = tt(d)
    cloth = noise_band(d, r, 780, 1.6) * env([(0, 0), (.03, 1), (d, 0)], d, 2) * (1 + .8 * np.sin(TAU * 37 * t + i))
    return lp(pond(warm(mix(d, (skin / np.abs(skin).max(), 0, 0), (slap, 0, 9), (boot, 0, -5), (cloth, 0, -4)), 1.2), -19), 6500, 1)


def ratchet(r, n, span, lo, hi, d):
    out = np.zeros(secs(d))
    for k in range(n):
        u = k / (n - 1); f = lo * (hi / lo) ** u * vary(r, 4); add(out, modal(.03, [(f, 1, .012), (f * 1.83, .6, .008), (f * .46, .4, .016)], .0003), secs(span * u ** .80 + .001), .35 + .65 * u)
    return out


@sound(5)
def fwip(i, r):
    """Ribs run down the shaft, cloth follows, the runner clacks home."""
    d = .30; s = [.105, .092, .118, .100, .110][i]; k = [1, 1.08, .94, 1.04, .97][i]
    whoosh = noise_band(d, r, lambda t: 420 * k * 2 ** (2.2 * min(t / s, 1) - 1.8 * np.clip((t - s) / .1, 0, 1)), 1.5) * env([(0, 0), (s * .9, 1), (s + .03, .35), (d, 0)], d) ** 1.5
    clack = modal(.1, [(540 * k, 1, .045), (905 * k, .8, .035), (1490 * k, .5, .024), (2380 * k, .25, .015), (3600 * k, .1, .009)], .0005, .05); puff = sine(glide(210, 108, .12, .016)) * decay(.12, .085, .003) + .5 * lp(white(.12, r), 800) * decay(.12, .06, .003)
    return lp(pond(mix(d, (ratchet(r, 9, s * .95, 900 * k, 1700 * k, d), 0, -13), (whoosh, 0, 3), (clack / np.abs(clack).max(), s, -3), (puff, s, -5)), -19), 7000, 1)


@sound(5)
def thunk(i, r):
    """Spike into wet mud, then the shaft shivers."""
    d = .46; k = [1, .89, 1.12, .95, 1.06][i]; t = tt(d); thup = sine(glide(172 * k, 64 * k, d, .019)) * decay(d, .16, .002); mud = noise_band(d, r, lambda t: 330 + 700 * np.exp(-t / .02), 2.4) * decay(d, .085, .002)
    squelch = bubbles(d, r, 6, 260, 900, lambda r: .012 + r.exponential(.03), (.02, .05), .5); wb = np.sin(TAU * (17.5 - 8 * t) * t + 1) * np.exp(-t / .14); f = 226 * k * (1 + .055 * wb)
    shaft = (sine(f) + .35 * sine(f * 2.71)) * (.62 + .38 * wb) * env([(0, 0), (.014, 1), (d, 0)], d) * decay(d, .40, .001); tick = modal(d, [(470 * k, 1, .06), (760 * k, .6, .04), (1120 * k, .5, .025), (2050 * k, .25, .011)], .0005)
    return lp(pond(warm(mix(d, (thup, 0, 0), (mud, 0, 6), (squelch / np.abs(squelch).max(), 0, -6), (shaft, 0, -11), (tick / np.abs(tick).max(), 0, 1)), 1.25), -20), 6000, 1)


@sound(1)
def float_open(i, r):
    """Your own canopy fills: a fat fwoomp, ribs lock, the cloth hums."""
    d = .75; t = tt(d); whoomp = noise_band(d, r, lambda t: 260 + 700 * np.exp(-((t - .08) / .06) ** 2), 1.9) * env([(0, 0), (.085, 1), (.2, .3), (d, 0)], d, 1.5); thump = sine(glide(190, 72, .3, .03)) * decay(.3, .22, .006)
    clack = modal(.12, [(470, 1, .05), (820, .8, .04), (1390, .5, .025), (2500, .2, .014)], .0005); hum = noise_band(d, r, 300, .5) * env([(0, 0), (.12, 1), (d, 0)], d) * (1 + .6 * np.sin(TAU * 11 * t))
    return lp(pond(mix(d, (whoomp, 0, 6), (thump, .075, -1), (clack, .092, -3), (ratchet(r, 7, .085, 700, 1500, .2), 0, -15), (hum, 0, -3)), -16), 4200, 1)


@sound(1)
def float_close(i, r):
    d = .42; whoosh = noise_band(d, r, lambda t: 1500 * 2 ** (-2 * min(t / .2, 1)), 1.6) * env([(0, 0), (.06, 1), (.19, .5), (d, 0)], d, 1.5); clack = modal(.1, [(500, 1, .05), (860, .6, .04), (1420, .25, .02)], .0014)
    return lp(pond(mix(d, (whoosh, 0, 2), (ratchet(r, 8, .16, 1600, 800, .25), 0, -13), (clack, .185, -2), (sine(glide(180, 95, .15, .02)) * decay(.15, .1, .004), .185, -4)), -18), 4200, 1)


# ---------------------------------------------------------------- water

def splash(d, r, n, lo, hi, spread, spray, plunge=0, t60=(.015, .06)):
    """Bubbles do the talking; spray is a soft veil on top; plunge is the hole in the water closing."""
    b = bubbles(d, r, n, lo, hi, lambda r: r.gamma(1.6, spread / 2), t60, .4); b /= np.abs(b).max(); t = tt(d)
    veil = noise_band(d, r, lambda t: 1300 + 900 * np.exp(-t / spread), 2.4) * np.minimum(t / .004, 1) * np.exp(-6.9 * t / spray)
    out = mix(d, (b, 0, -2), (veil, 0, 0))
    if plunge: out = mix(d, out, (sine(glide(plunge * 2.1, plunge, .3, .02)) * decay(.3, .20, .004), 0, -1), (np.sin(TAU * (plunge * 1.5 * t + plunge * 2.2 * t * t)) * env([(0, 0), (.05, 0), (.1, 1), (.26, 0), (d, 0)], d), 0, -7))
    return lp(pond(out, -17), 6500, 1)


@sound(4)
def splash_s(i, r): return splash(.42, r, 16, 520, 2300, .05, .14)
@sound(3)
def splash_m(i, r): return splash(.80, r, 46, 320, 1900, .13, .36, [118, 132, 108][i])
@sound(2)
def splash_l(i, r):
    d = 1.5; a = splash(d, r, 110, 200, 1600, .26, .75, [74, 82][i], (.02, .09)); late = bubbles(d, r, 40, 600, 2400, lambda r: .35 + r.gamma(2, .16), (.01, .04), .4)
    return mix(d, a / np.abs(a).max(), (late / np.abs(late).max(), 0, -11))


@sound(5)
def wade(i, r):
    d = .62; slosh = noise_band(d, r, lambda t: 380 + 800 * np.sin(np.pi * min(t / .45, 1)) ** 2, 1.8) * env([(0, 0), (.09, .7), (.2, 1), (d, 0)], d, 1.4); b = bubbles(d, r, 15, 300, 1300, lambda r: .05 + r.gamma(2, .07), (.02, .06), .4)
    step = sine(glide(130, 70, .2, .03)) * decay(.2, .14, .012); return lp(pond(mix(d, (slosh, 0, 2), (b / np.abs(b).max(), 0, -7), (step, .02, -6)), -18), 3600, 1)


# ---------------------------------------------------------------- frogs

def boing(d, f0, up, r, rate=23, deep=.07, t60=.24):
    t = tt(d); f = f0 * (1 + up * (1 - np.exp(-t / .055))) * (1 + deep * np.sin(TAU * rate * t) * np.exp(-t / .09)); x = sine(f) + .5 * sine(2 * f, ph=.5) + .28 * sine(3 * f) + .14 * sine(4 * f) + .08 * sine(6 * f); return warm(x * decay(d, t60, .006) * .7, 1.4)


@sound(4)
def hop(i, r):
    d = .34; f = [176, 198, 186, 212][i]; drips = bubbles(d, r, 2 + i % 2, 950, 1700, lambda r: r.uniform(.11, .20), (.03, .05), .5)
    return lp(pond(mix(d, (boing(d, f, .62, r), 0, 0), (drips / np.abs(drips).max(), 0, -9), (noise_band(d, r, 1100, 2.4) * decay(d, .06, .004), 0, -2)), -18), 6000, 1)


@sound(3)
def land(i, r):
    d = .28; k = [1, 1.1, .92][i]; plap = modal(d, [(205 * k, 1, .07), (377 * k, .6, .05), (690 * k, .5, .035), (1180 * k, .35, .02), (2000 * k, .2, .013)], .0008, .3, .01); wet = noise_band(d, r, lambda t: 600 + 1400 * np.exp(-t / .015), 2.2) * decay(d, .055, .0015)
    b = bubbles(d, r, 6, 420, 1500, lambda r: .01 + r.exponential(.035), (.02, .045), .4); return lp(pond(mix(d, (plap / np.abs(plap).max(), 0, -1), (wet, 0, 6), (b / np.abs(b).max(), 0, -8)), -18), 6000, 1)


@sound(3)
def tongue(i, r):
    """thlip: breath, a wet upward lick, a small pop when it sticks."""
    d = .25; k = [1, 1.12, .9][i]; t = tt(.085); f = 250 * k * 2 ** (2.3 * (t / .085) ** 1.6); lick = (np.sin(phase(f)) + .4 * np.sin(2 * phase(f))) * env([(0, 0), (.02, .7), (.07, 1), (.085, 0)], .085)
    th = noise_band(.07, r, lambda t: 2300 - 18000 * t, 1.4) * env([(0, 0), (.012, 1), (.07, 0)], .07); pop = sine(np.linspace(430 * k, 720 * k, secs(.05))) * decay(.05, .045, .0015); back = sine(glide(900 * k, 330 * k, .1, .03)) * env([(0, 0), (.02, 1), (.1, 0)], .1)
    return lp(pond(mix(d, (th, 0, -5), (lick, .012, -3), (pop, .098, 0), (back, .12, -10)), -17), 4200, 1)


def croak(d, f, rate, e, r, rasp=.5):
    """A throat bag: short puffs at `rate` ring a round resonance at f. The rattle makes it a frog, the pitch makes it happy."""
    n = secs(d); f = np.broadcast_to(np.asarray(f, float), n) if not np.isscalar(f) else np.full(n, f); rt = np.full(n, float(rate)) if np.isscalar(rate) else rate; p = np.cumsum(rt) / SR; u = p % 1.0; w = phase(f)
    puff = np.exp(-u * 3.6) * np.minimum(u / .07, 1); x = (np.sin(w) + .42 * np.sin(2 * w + .6) + .28 * np.sin(3 * w) + .16 * np.sin(5 * w + 1) + .08 * np.sin(8 * w)) * ((1 - rasp) * .55 + rasp * puff) + .16 * lp(white(d, r), 3000, 1) * puff
    return warm(x * e, 1.5)


@sound(5)
def ribbit(i, r):
    """C major pentatonic: each croak steps up a note or two, like a question that is pleased with itself."""
    a, b = [(60, 64), (62, 67), (64, 67), (55, 60), (67, 72)][i]; d1, d2 = .13, .20; fa = midi(a) * (1 + .10 * np.sin(np.pi * tt(d1) / d1)); fb = midi(b) * (1 - .06 * np.exp(-tt(d2) / .02) + .05 * tt(d2) / d2)
    one = croak(d1, fa, 46, env([(0, 0), (.025, 1), (.095, .8), (d1, 0)], d1), r); two = croak(d2, fb, 39, env([(0, 0), (.018, 1), (.12, .8), (d2, 0)], d2), r)
    return lp(pond(peak(mix(.42, (one, 0, -2), (two, .135, 0)), 1400, 3), -16), 6500, 1)


@sound(2)
def pet(i, r):
    d = .78; t = tt(d); rt = 25 + 6 * np.sin(np.pi * t / d) - 3 * t; f = [132, 147][i] * (1 + .16 * np.clip((t - .45) / .3, 0, 1) ** 2 + .03 * np.sin(TAU * 2.2 * t)); x = croak(d, f, rt, env([(0, 0), (.12, .8), (.4, 1), (.62, .75), (d, 0)], d), r, .7)
    return lp(pond(peak(hp(x, 170, 1), 750, 9), -18), 3600, 1)


@sound(3)
def zoom(i, r):
    d = .42; t = tt(d); k = [1, 1.14, .9][i]; u = np.clip(t / .27, 0, 1); f = 240 * k * 2 ** (2.35 * u ** 1.5); e = env([(0, 0), (.17, .75), (.25, 1), (.31, 0), (d, 0)], d) ** 1.4; x = (sine(f) + .22 * sine(2 * f) + .07 * sine(3 * f)) * e
    wind = moving(white(d, r), lambda fr, s: band(fr, 420 * 2 ** (2.6 * min(s / .28, 1) ** 1.3), 1.2), 512) * env([(0, 0), (.22, 1), (.3, .4), (d, 0)], d); plip = bubbles(.12, r, 1, 1150 * k, 1200 * k, lambda r: 0, (.05, .06), .4); return lp(pond(mix(d, (x, 0, -5), (wind, 0, 1), (plip / np.abs(plip).max(), .29, -10)), -15), 4500, 1)


@sound(2)
def sonic(i, r):
    """A polite sonic boom: pillow, air rushing back in, one bubble."""
    d = .8; k = [1, 1.12][i]; boom = warm(sine(glide(105 * k, 44 * k, d, .05)) * decay(d, .42, .010), 1.6); air = noise_band(d, r, lambda t: 240 + 900 * np.exp(-((t - .10) / .07) ** 2), 1.7) * env([(0, 0), (.03, 1), (.16, .5), (d, 0)], d, 1.6)
    t = tt(.16); b = np.sin(phase(300 * k * 2 ** (1.5 * t / .16))) * env([(0, 0), (.02, 1), (.16, 0)], .16); return lp(pond(mix(d, (boom, 0, 0), (air, 0, 5), (b, .13, -8)), -15), 5500, 1)


# ---------------------------------------------------------------- the Stand, buttons, money

@sound(5)
def bank(i, r):
    """All five are tuned to C5 so code can play tunes with the pitch. Handle knocks, brass pot answers."""
    f = 523.25; d = 1.05; g = [vary(r, 55) for _ in range(6)]; ring = modal(d, [(f, 1, .95), (f * 1.0045, .55 * g[0], .9), (f * 2.0, .40 * g[1], .55), (f * 2.43, .26 * g[2], .38), (f * 3.01, .20 * g[3], .30), (f * 4.2, .20 * g[4], .20), (f * 5.6, .14 * g[5], .13), (f * 7.9, .08, .07), (f * .5, .18, .35)], .00035 + .00004 * i)
    k = [1, 1.2, .84, 1.1, .92][i]; clonk = modal(.16, [(312 * k, g[0], .06), (545 * k, .62 * g[1], .05), (905 * k, .45, .032), (1500 * k, .3, .020), (2450 * k, .15, .012)], .0006, .05); thud = sine(glide(170 * k, 96 * k, .16, .015)) * decay(.16, .10, .002)
    return lp(pond(mix(d, (ring / np.abs(ring).max(), .002, -5), (clonk / np.abs(clonk).max(), 0, 0), (thud, 0, -6)), -17), 8000, 1)


@sound(3)
def flap(i, r):
    d = .09; k = [1, 1.15, .87][i]; return lp(pond(mix(d, (modal(d, [(610 * k, 1, .026), (1080 * k, .9, .018), (1820 * k, .6, .012), (3000 * k, .25, .007)], .0004), 0, 0), (modal(.04, [(760 * k, 1, .014), (1900 * k, .5, .01)], .0005), .016, -7), (noise_band(.05, r, 1900, 2) * decay(.05, .02, .002), 0, 3)), -20), 8000, 1)


@sound(2)
def bell(i, r):
    """Shop bell in C. Two close partials in every pair make the shimmer."""
    f = 1046.5; d = 2.3; hit = modal(d, [(f, 1, 1.9), (f * 1.0028, .7, 1.7), (f * 2.003, .42, 1.2), (f * 2.011, .3, 1.1), (f * 2.76, .30, .8), (f * 2.774, .2, .75), (f * 4.1, .18, .5), (f * 5.43, .12, .28), (f * .5, .12, .8)], .00015)
    tink = modal(.05, [(2500, .5, .012), (1300, 1, .02)], .0012); t2 = [.115, .15][i]; x = mix(d, (hit, 0, 0), (hit, t2, [-3.5, -5][i]), (tink, 0, -12), (tink, t2, -15)); return pond(lp(x, 11000, 1), -14)


def button_click(r, f, hard=1.0): return modal(.09, [(f, 1, .035), (f * 2.62, .5 * hard, .018), (f * 4.3, .16 * hard, .008), (f * .41, .25, .02)], .00025)


@sound(4)
def button(i, r):
    f = midi([84, 86, 88, 91][i]); tin = modal(.2, [(f * .5, .5, .10), (f * .75, .15, .06)], .0014); return lp(pond(mix(.22, (button_click(r, f), 0, 0), (tin, .001, -12)), -18), 9000, 1)


@sound(4)
def buttons(i, r):
    """A handful into a biscuit tin: they land in a rush, then the last few settle."""
    d = 1.0; out = np.zeros(secs(d)); n = [30, 36, 26, 32][i]; notes = [79, 81, 84, 86, 88, 91, 93]
    for _ in range(n): at = r.gamma(1.9, .105); add(out, button_click(r, midi(r.choice(notes)) * vary(r, 2), .7), secs(.004 + min(at, .85)), r.uniform(.25, 1) * np.exp(-at * 1.2))
    tin = I.body(out, [(392, 22, 1.0), (587, 30, .9), (880, 45, .7), (1320, 70, .6), (2350, 140, .5)], 0); rush = noise_band(d, r, 2400, 2.2) * env([(0, 0), (.06, 1), (.35, .25), (d, 0)], d, 1.5)
    return lp(pond(mix(d, (out / np.abs(out).max(), 0, 0), (tin / np.abs(tin).max(), 0, -5), (rush, 0, -9)), -15), 10000, 1)


def stud(r, k=1.0):
    """Press stud: two small clicks, the second lower and fatter."""
    d = .10; return mix(d, (modal(.05, [(1280 * k, 1, .014), (2250 * k, .7, .010), (3900 * k, .3, .006), (640 * k, .4, .02)], .0003), 0, -6), (modal(.07, [(560 * k, 1, .035), (980 * k, .7, .022), (1650 * k, .45, .013), (2900 * k, .2, .008)], .0005), .021, 0), (sine(glide(230, 130, .06, .01)) * decay(.06, .04, .002), .021, -5))


def chime(notes, r, d, play=I.kalimba, v=.75):
    out = np.zeros(secs(d))
    for at, n, g in notes: add(out, play(n, .5, v, r), secs(at) if at else 0, g)
    return fade(out, .0003, min(.25, d / 3))


@sound(2)
def buy(i, r): a, b = [(79, 84), (81, 86)][i]; return pond(mix(1.0, (stud(r, [1, 1.06][i]), 0, -1), (chime([(0, a, .8), (.085, b, 1)], r, 1.0), .055, -6)), -15)


_hall = room(1.3, 1.0, 5200, 11, .012, .5)
def air(x, g=-12): y = reverb(x, _hall).mean(1) * db(g); y[:len(x)] += x; return y


@sound(1, ends=(.0007, .3))
def buy_big(i, r):
    """Stud, then a tiny brass band that has been waiting behind the door."""
    d = 1.8; out = np.zeros(secs(d)); s = .07
    for at, ln, ns in ((s, .09, (67, 72)), (s + .12, .09, (67, 72)), (s + .24, .85, (67, 72, 76, 79))):
        for n in ns: add(out, I.brass(n - 12, ln, .62 if ln < .2 else .75, r, 25, .25), secs(at + r.uniform(0, .008)), .34)
    sparkle = chime([(0, 84, .6), (.06, 88, .6), (.12, 91, .7), (.18, 96, .9)], r, 1.4, I.glock, .6); x = mix(d, (stud(r, .9), 0, 0), (out, 0, 0), (sparkle, s + .26, -11), (sine(glide(160, 65, .3, .03)) * decay(.3, .25, .003), s + .24, -4)); return air(x, -13)[:secs(2.4)]


@sound(1)
def refuse(i, r): d = .34; return lp(pond(mix(d, (modal(d, [(196, .8, .12), (311, .6, .10), (520, .7, .08), (890, .45, .05), (1330, .2, .03)], .0012, .10), 0, 0), (boing(d, 150, -.22, r, 17, .04, .22), .006, -6)), -18), 3500, 1)


# ---------------------------------------------------------------- cloth and paper

def canvas(d, r, rate0, rate1, c0, c1):
    """Stiff canvas turning over itself: brown cloth noise that flaps at a changing rate."""
    t = tt(d); p = TAU * np.cumsum(np.linspace(rate0, rate1, len(t))) / SR; flapw = .35 + .65 * np.abs(np.sin(p / 2)) ** 1.5; return moving(white(d, r), lambda f, s: band(f, c0 + (c1 - c0) * s / d, 1.9), 512) * flapw


@sound(1)
def ui_open(i, r): d = .52; return lp(pond(mix(d, (canvas(d, r, 30, 13, 700, 420) * env([(0, 0), (.05, .6), (.3, 1), (.38, .3), (d, 0)], d), 0, 2), (sine(glide(170, 88, .18, .02)) * decay(.18, .13, .004), .31, -3), (stud(r, .8), .02, -9)), -18), 6000, 1)
@sound(1)
def ui_close(i, r): d = .46; return lp(pond(mix(d, (canvas(d, r, 13, 32, 420, 760) * env([(0, 0), (.06, .7), (.25, 1), (.31, .1), (d, 0)], d), 0, 1), (stud(r, .95), .30, -1), (sine(glide(160, 100, .12, .02)) * decay(.12, .08, .004), .3, -6)), -18), 6000, 1)
@sound(3)
def ui_move(i, r): d = .075; k = [1, 1.1, .92][i]; return lp(mix(d, (noise_band(d, r, 950 * k, 1.5) * env([(0, 0), (.010, 1), (d, 0)], d, 2.2), 0, 0), (modal(d, [(720 * k, 1, .02), (1600 * k, .4, .01)], .0008), 0, -9)), 6000, 1)
@sound(2)
def ui_click(i, r): return lp(pond(stud(r, [1.1, 1.22][i]), -20), 9000, 1)


@sound(1, ends=(.001, .4))
def ceremony(i, r):
    """First of a kind: the canopy blooms, then light runs up it."""
    d = 3.2; bloom = float_open(0, r); pad = np.zeros(secs(d)); up = chime([(.10 + .105 * k, n, .55 + .05 * k) for k, n in enumerate((60, 67, 74, 76, 79, 84, 86, 91))], r, d); top = chime([(.10 + .105 * k + .05, n, .5) for k, n in enumerate((72, 79, 86, 88, 91, 96))], r, d, I.glock, .6)
    for n in (48, 55, 64, 67, 74): add(pad, I.strings(n, 1.5, .5, r, 4, .7).mean(1), 0, .30)
    spark = bubbles(d, r, 22, 1900, 4200, lambda r: r.uniform(.5, 1.6), (.03, .12), .05); return air(mix(d, (bloom / np.abs(bloom).max(), 0, -3), (up, 0, -5), (top, 0, -15), (pad, .05, -5), (spark / np.abs(spark).max(), 0, -25)), -10)[:secs(3.6)]


@sound(1, ends=(.001, .15))
def sticker(i, r):
    d = 1.2; peel = np.zeros(secs(.3))
    for _ in range(70): at = r.uniform(0, 1) ** .7 * .24; f = 700 + 5200 * at * r.uniform(.7, 1.2); add(peel, modal(.012, [(f, 1, .006)], .0006), secs(.002 + at), r.uniform(.2, 1) * (.4 + at * 2.5))
    peel = peel / np.abs(peel).max() + noise_band(.3, r, lambda t: 700 + 3800 * t, 1.5) * env([(0, 0), (.2, 1), (.25, 0), (.3, 0)], .3) * .7; pop = sine(np.linspace(260, 640, secs(.06))) * decay(.06, .05, .0015)
    return lp(pond(mix(d, (peel, 0, -9), (pop, .25, 0), (sine(glide(180, 100, .1, .015)) * decay(.1, .07, .002), .255, -4), (chime([(0, 79, .8), (.13, 86, 1)], r, .9), .30, -7)), -14), 6000, 1)


@sound(1, ends=(.02, .8))
def place(i, r):
    """Arriving: the wind swells up and opens into a warm chord, with the red figure on top."""
    d = 5.2; t = tt(d); e = env([(0, 0), (1.9, 1), (2.5, .55), (3.6, .12), (d, 0)], d, 1.3); wind = moving(pink(d, r), lambda f, s: band(f, 260 * 2 ** (2.2 * min(s / 2.1, 1)), 1.6) + .5 * band(f, 180, 1.5)) * e; chord = np.zeros(secs(d))
    for n, g in ((36, .5), (48, .6), (55, .6), (64, .55), (67, .5), (71, .3), (74, .4)): add(chord, I.strings(n, 2.1, .5, r, 5, .9).mean(1), secs(1.5), g * .4); add(chord, I.reed(n, 2.0, .35, r), secs(1.6), g * .12)
    return air(mix(d, (wind, 0, -2), (chord, 0, -3), (chime([(0, 67, .8), (.36, 74, 1)], r, 2.2), 2.25, -10)), -8)[:secs(d)]


# ---------------------------------------------------------------- the wireless

def bakelite(x, lo=260, hi=3300): return warm(hp(lp(x, hi, 2), lo, 2) * 1.1, 1.6)


@sound(1, every=2)
def ring(i, r):
    """Brr-brr, then patience."""
    d = 1.2; out = np.zeros(secs(d))
    for s in (.02, .36):
        for k in range(9): up = 1.0 if k % 2 else 1.19; add(out, modal(.09, [(587 * up, 1, .05), (587 * 2.4 * up, .5, .03), (260, .5, .03), (1170, .3, .02), (2600, .12, .012)], .0004), secs(s + k * .0285 + r.uniform(-.001, .001)), .6 + .4 * np.sin(np.pi * (k + 1) / 10))
    y = lp(pond(mix(d, (out / np.abs(out).max(), 0, 0), (bakelite(noise_band(d, r, 300, .8)) * (np.abs(out) > .02), 0, -8)), -16), 7000, 1)[:secs(d)]; return y * env([(0, 1), (1.0, 1), (1.15, 0), (d, 0)], d)


@sound(1)
def radio_on(i, r):
    d = .5; tune = sine(glide(1500, 480, d, .09)) * env([(0, 0), (.05, 0), (.09, 1), (.26, 0), (d, 0)], d); static = bakelite(white(d, r)) * env([(0, 0), (.03, 0), (.05, 1), (.2, .4), (d, 0)], d, 1.5) * (1 + .5 * wander(d, 40, r)); return pond(mix(d, (stud(r, .85), 0, 0), (static, 0, -7), (tune, 0, -20)), -18)
@sound(1)
def radio_off(i, r):
    d = .34; static = bakelite(white(d, r)) * env([(0, 0), (.005, 1), (.09, 0), (d, 0)], d, 1.5); return pond(mix(d, (static, 0, -9), (stud(r, .75), .05, 0), (sine(glide(700, 180, .16, .03)) * decay(.16, .12, .003), .05, -17)), -18)


TAIL = 1.0   # every looping bed and held sound carries one extra second that overlaps its own beginning (see Audio/Loop in C#)
def ring_round(x, n, tail):
    """Equal-power ends: played again every n samples, the overlap sums to a steady level."""
    x = np.array(x[:n + tail]); u = (np.arange(tail) + .5) / tail; w = np.sin(u * np.pi / 2); w2 = np.cos(u * np.pi / 2)
    if x.ndim == 2: w, w2 = w[:, None], w2[:, None]
    x[:tail] *= w; x[n:n + tail] *= w2; return x


@sound(1, ogg=True, ends=None)
def radio_hiss(i, r):
    n, tail = secs(5), secs(TAIL); d = 6.0; x = bakelite(pink(d, r), 350, 2800) * (1 + .18 * wander(d, 3, r)) + .03 * sine(96, d) + .012 * sine(1000 + 14 * wander(d, 1, r)); crackle = np.zeros(secs(d))
    for _ in range(24): add(crackle, modal(.01, [(r.uniform(700, 2100), 1, .006)], .0005), int(r.uniform(0, d - .1) * SR), r.uniform(.05, .25))
    return ring_round(x + crackle, n, tail)


@sound(1, ogg=True, ends=None)
def wind_rise(i, r):
    """Lifted: warm air with two faint flute tones in it."""
    n, tail = secs(7), secs(TAIL); d = 8.0; t = tt(d); g = wander(d, .9, r, .45); a = moving(pink(d, r), lambda f, s: band(f, 420 * 2 ** np.interp(s, t[::441], g[::441]), 1.5) + .35 * band(f, 1300 * 2 ** np.interp(s, t[::441], g[::441]), .9)); f2 = wander(d, .7, r, .012)
    sing = sum(lp(white(d, r), 24) * np.sin(phase(f * (1 + f2))) * q for f, q in ((392, 1), (587, .7), (784, .35))); return ring_round(a * (1 + .5 * g) + sing * 2.2, n, tail)


# ---------------------------------------------------------------- weather, the Red One, the last boot

def rumble(d, r, claps, dark, low=26):
    out = np.zeros(secs(d))
    for at, g, t60, c in claps: L = d - at; x = moving(brown(L, r), lambda f, t: 1 / (1 + (f / (c * np.exp(-t / (t60 * .5)) + dark)) ** 2.2), 2048) * env([(0, 0), (.06, 1), (L, 1)], L) * np.exp(-6.9 * tt(L) / t60) * (1 + .55 * wander(L, 7, r)); add(out, x, secs(at) if at else 0, g)
    return hp(warm(out / np.abs(out).max(), 1.3), low, 2)


@sound(3, ogg=True, ends=(.05, .6))
def thunder_far(i, r):
    d = 4.6; c = [[(0, .7, 3.5, 160), (.5, 1, 3.2, 220), (1.3, .6, 3, 140)], [(0, 1, 3.6, 200), (.9, .8, 3, 160)], [(0, .5, 3, 130), (.35, .8, 3.4, 190), (.8, 1, 3.3, 210), (1.9, .5, 2.4, 120)]][i]; return rumble(d, r, c, 90)


@sound(2, ogg=True, ends=(.004, .6))
def thunder_near(i, r):
    """Cloth being torn by a giant, then furniture. No sharp crack."""
    d = 4.8; tear = moving(white(d, r), lambda f, t: band(f, 240 + 1100 * np.exp(-t / .16), 2.4), 1024) * env([(0, 0), (.03, 1), (d, 1)], d) * np.exp(-6.9 * tt(d) / .9) * (1 + .8 * wander(d, 26, r)); body_ = rumble(d, r, [[(0, 1, 3.4, 420), (.22, .8, 3.2, 300), (.75, .9, 3.4, 260), (1.6, .5, 2.8, 170)], [(0, .9, 3.2, 380), (.4, 1, 3.6, 320), (1.1, .7, 3, 210)]][i], 110); return mix(d, (body_, 0, 0), (tear, 0, -4))


@sound(1, ends=(.0007, .6), every=6)
def red(i, r):
    """The Red One passes. Two notes, far from home."""
    x = chime([(0, 79, .8), (.52, 86, 1)], r, 3.6, I.musicbox, .6); return air(x, -5)[:secs(3.6)]


@sound(1, ogg=True, ends=(.0007, 1.2))
def last_hit(i, r):
    """The one that counts: a thwap with all the time in the world, then a glass note (the G that `last` holds)."""
    d = 6.0; f = 128; skin = modal(1.2, [(f * k, g, t) for k, g, t in ((1, 1, .55), (1.593, .6, .42), (2.136, .42, .33), (2.653, .28, .26), (3.16, .15, .2))], .0026, .35, .03); boom = sine(glide(150, 58, 1.2, .05)) * decay(1.2, .7, .004); slap = noise_band(.5, r, lambda t: 520 + 800 * np.exp(-t / .05), 1.8) * decay(.5, .20, .003)
    gl = I.glass(79, 3.6, .6, r) ; x = mix(d, (skin / np.abs(skin).max(), 0, 0), (boom, 0, -2), (slap, 0, 0), (gl, .25, -8), (I.glass(67, 3.4, .5, r), .4, -13)); return lp(air(x, -7), 5000, 1)[:secs(d)]


@sound(1)
def heart(i, r): d = .42; return pond(mix(d, (sine(np.linspace(330, 660, secs(.07))) * decay(.07, .065, .003), 0, 0), (chime([(0, 88, .6)], r, .42), .045, -11)), -16)


# ---------------------------------------------------------------- neighbours: Music.Weather lets one speak up now and then, a long way off

_far = room(2.0, 2.4, 2600, 14, .03, .25)
def distant(x, hz, g=0): y = reverb(lp(x, hz, 1), _far).mean(1); y /= np.abs(y).max(); y[:len(x)] += lp(x, hz, 1) / np.abs(x).max() * db(g - 6); return y


@sound(2, ends=(.005, .4))
def curlew(i, r):
    """Over the marsh at dusk: two lifts, then the bubbling."""
    d = 2.6; out = np.zeros(secs(d))
    def call(a, b, L, g, at): t = tt(L); f = a + (b - a) * (t / L) ** 1.8; add(out, (np.sin(phase(f)) + .08 * np.sin(2 * phase(f))) * np.sin(np.pi * t / L) ** .7, secs(at), g)
    call(1050, 1680, .42, .8, .02); call(1080, 1800, .46, 1, .62)
    for k in range([7, 5][i]): call(1500 + 30 * k, 1980 - 25 * k, .085, .75 * .9 ** k, 1.2 + k * .115)
    return distant(out, 3200, 6)


@sound(3, ends=(.005, .4))
def gull(i, r):
    """Furious about something."""
    out = np.zeros(secs(2.2)); n = [1, 4, 3][i]
    for k in range(n):
        L = [.75, .24, .36][i] * r.uniform(.92, 1.08); t = tt(L); f = [760, 900, 820][i] * (1 + .42 * np.sin(np.pi * np.clip(t / L * 1.25, 0, 1)) - .12 * t / L) * (1 + wander(L, 30, r, .02)); x = saw(f) + .4 * saw(f * .5); x = reson(x, 1500, 420) + .7 * reson(x, 2500, 600) + .3 * reson(x, 850, 250); add(out, x * np.sin(np.pi * t / L) ** .5, secs(.01 + k * [0, .31, .5][i]), .9 ** k)
    return distant(out, 2600, 4)


@sound(2, ends=(.005, .3))
def pigeon(i, r):
    """On a chimney pot, in good voice: coo-COOO-coo."""
    out = np.zeros(secs(2.0)); at = .02
    for L, f, g in [((.22, 330, .6), (.55, 390, 1), (.30, 345, .6)), ((.2, 350, .6), (.2, 365, .7), (.6, 385, 1))][i]: t = tt(L); w = f * (1 + .06 * np.sin(np.pi * t / L)) * (1 + .012 * np.sin(TAU * 24 * t)); add(out, (np.sin(phase(w)) + .18 * np.sin(2 * phase(w)) + .06 * lp(white(L, r), 900)) * np.sin(np.pi * t / L) ** .6, secs(at), g); at += L + .07
    return distant(out, 1300, 6)


@sound(1, ogg=True, ends=(.003, 1.5))
def clock(i, r):
    """The town hall still thinks it knows the time. Two strokes, F."""
    out = np.zeros(secs(6.5))
    for at, g in ((.01, 1), (2.1, .9)): add(out, modal(4.4, [(87.3, .5, 4), (174.6, 1, 3.6), (208, .55, 3), (262, .45, 2.4), (349.2, .7, 2), (351, .3, 2), (523, .3, 1.2), (700, .2, .8), (1050, .08, .4)], .003), secs(at), g)
    return distant(out, 1500, 2)


# ---------------------------------------------------------------- talking: one syllable per letter

VOWEL = dict(a=(760, 1250, 2600), e=(540, 1850, 2550), i=(350, 2150, 2900), o=(490, 900, 2500), u=(360, 980, 2400), y=(330, 2000, 2700))
CARRY = dict(b='a', c='e', d='e', f='e', g='o', h='a', j='a', k='e', l='e', m='e', n='e', p='i', q='u', r='a', s='e', t='i', v='e', w='u', x='e', z='e')
HISS = dict(c=(4200, .5), f=(3600, .35), h=(1400, .35), j=(2600, .4), k=(1900, .4), p=(900, .35), q=(1300, .35), s=(4700, .55), t=(3600, .4), v=(2800, .18), x=(3800, .45), z=(4300, .3))
NASAL = 'mnlwr'; STOP = 'bdgkptqcj'


def syllable(letter, r, f0, tract, bright, d):
    """Buzz, three moving formants, a little breath. Consonants are the first 25 ms leaning on where the mouth comes from."""
    v = letter if letter in VOWEL else CARRY[letter]; goal = VOWEL[v]; start = dict(m=(300, 1000, 2200), n=(320, 1500, 2400), l=(360, 1150, 2700), w=(310, 650, 2200), r=(340, 1100, 1600)).get(letter, (300, goal[1] * .85, goal[2])) if letter not in VOWEL else goal
    t = tt(d); lean = wander(d, 12, r, .012) + .05 * np.sin(np.pi * t / d) - .03 * t / d; src = lp(saw(f0 * (1 + lean)), 1600, 1) + .018 * white(d, r); on = .012 if letter in STOP else .004
    def shape(f, s):
        u = np.clip((s - on) / .028, 0, 1); F = [a + (b - a) * u for a, b in zip(start, goal)]; return sum(g * 1 / np.sqrt(1 + ((f - x * tract) / (bw * tract)) ** 2) for x, bw, g in zip(F, (75, 95, 160), (1, .62 * bright, .30 * bright)))
    x = moving(src, shape, 512) * env([(0, 0), (on, .02), (on + .014, 1), (d * .62, .85), (d, 0)], d) * (1 - .35 * (letter in NASAL) * np.exp(-t / .02)); x /= np.abs(x).max()
    if letter in HISS: c, g = HISS[letter]; L = .034; x = mix(d, x, (noise_band(L, r, c, .9) * env([(0, 0), (.004 if letter in STOP else .012, 1), (L, 0)], L), 0, to_db(g) - 2))
    return x


@sound(26, peak_db=-4, name='voice_you')
def voice_you(i, r): return lp(syllable(chr(97 + i), r, 262 * vary(r, 3), 1.14, 1.0, .086), 6000, 1)
@sound(26, peak_db=-4, name='voice_nan')
def voice_nan(i, r):
    x = syllable(chr(97 + i), r, 172 * vary(r, 3), 1.0, .85, .100); return bakelite(x * (1 + .06 * np.sin(TAU * 31 * tt(len(x) / SR)[:len(x)])), 230, 3000)


def render(job):
    name, i = job; fn, count, pk, ogg, ends, every = SOUNDS[name]; r = rng([i + 1, *name.encode()]); x = fn(i, r); tag = f'{name}_{chr(97 + i)}' if count == 26 else f'{name}_{i}'
    x = x * db(pk - true_peak(x)) if ends is None else finish(x, pk, *ends)
    if every: x = np.pad(x, (0, secs(every) - len(x)))
    (save_ogg if ogg else save_wav)(OUT / (tag + ('.ogg' if ogg else '.wav')), x); return tag


if __name__ == '__main__':
    want = sys.argv[1:] or list(SOUNDS)
    with ProcessPoolExecutor(10) as pool: done = list(pool.map(render, [(n, i) for n in want for i in range(SOUNDS[n][1])]))
    print(len(done), 'files')
