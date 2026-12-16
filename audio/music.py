"""Plays audio/score.py with the band from instruments.py and masters the result.   .venv/bin/python audio/music.py [bottom row gale eye title last finale beds]
Mixing is done by number: every part is measured and set to a loudness in LUFS, so a stem is a list of (part, loudness, room).
Every file is loop + RING seconds: the next pass starts on the loop point while the last one rings out, so nothing is folded or faded."""
import re, sys, time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from dsp import *
import instruments as I
import score

OUT = Path(__file__).parent.parent / 'game/Assets/Resources/Audio/Music'
RING, PRE = 4.0, .04          # ring-out after the loop; a breath before it, so nobody who comes in early is cut off
WARM = dict(t60=1.15, size=.9, dark=4200, seed=21, pre=.010, early=.5)
HALL = dict(t60=2.7, size=1.7, dark=4800, seed=33, pre=.022, early=.35)

# ---------------------------------------------------------------- reading the score

PC = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
QUALITY = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'maj7': (0, 4, 7, 11), 'm7': (0, 3, 7, 10), 'maj9': (0, 4, 7, 11, 14), 'add9': (0, 4, 7, 14), 'm9': (0, 3, 7, 10, 14),
           '69': (0, 4, 7, 9, 14), 'm6': (0, 3, 7, 9), '7sus': (0, 5, 7, 10), '9sus': (0, 5, 7, 10, 14), '13': (0, 4, 10, 14, 21), '7b9': (0, 4, 7, 10, 13)}


def pc(s): return (PC[s[0]] + s.count('#') - s[1:].count('b')) % 12
def note(s): m = re.match(r'([A-G][#b]?)(-?\d)', s); return pc(m[1]) + 12 * (int(m[2]) + 1) + (-12 if m[1] == 'Cb' else 0)


def line(text, beats):
    """[(start beat, beats, midi)]; every bar has to add up."""
    out, at = [], 0.0
    for k, bar in enumerate(b for b in text.split('|')):
        t0 = at
        for tok in bar.split():
            n, d = tok.split(':'); d = float(d)
            if n != 'r': out.append((at, d, note(n)))
            at += d
        assert abs(at - t0 - beats) < 1e-6, f'bar {k + 1} has {at - t0} beats: {bar}'
    return out


class Chord:
    def __init__(s, name, at, beats):
        s.name, s.at, s.beats = name, at, beats; top, _, low = name.partition('/'); m = re.match(r'([A-G][#b]?)(.*)', top); s.root = pc(m[1]); s.tones = [(s.root + i) % 12 for i in QUALITY[m[2]]]; s.low = pc(low) if low else s.root


def chords(text, beats):
    out, at = [], 0.0
    for bar in text.split('|'):
        toks = [t.partition(':')[::2] for t in bar.split()]; given = [float(d) for _, d in toks if d]; even = (beats - sum(given)) / max(1, len(toks) - len(given)); assert even >= 0 and (even > 0 or len(given) == len(toks)), bar
        for n, d in toks: d = float(d) if d else even; out.append(Chord(n, at, d)); at += d
    return out


def voicings(chs, lo, hi, n=4, mind=()):
    """The nearest comfortable hand shape from chord to chord: colour notes first, root only when there is room, no mud,
    no minor seconds or ninths inside the hand or against the lines in `mind`."""
    from itertools import combinations
    out, prev = [], None; mid = (lo + hi) / 2
    for c in chs:
        busy = [(m, min(b + d, c.at + c.beats) - max(b, c.at)) for b, d, m, *_ in mind if b < c.at + c.beats and b + d > c.at]; pool = [p for p in range(lo, hi + 1) if p % 12 in c.tones]; best = None; colour = set(c.tones[1:]) if len(c.tones) >= 4 else set(c.tones)
        for v in combinations(pool, n):
            gaps = np.diff(v)
            if gaps.min() < 2 or any(g < 3 and a < 55 for g, a in zip(gaps, v)) or gaps.max() > 9: continue
            have = {p % 12 for p in v}; cost = 3 * len(colour - have) + 4 * (n - len(have)) + abs(np.mean(v) - mid) * .5 + sum(5 for i, a in enumerate(v) for b in v[i + 1:] if b - a in (1, 13)) + sum(3 * o for a in v for m, o in busy if abs(m - a) in (1, 13))
            if prev: cost += sum(abs(a - b) for a, b in zip(v, prev)) * .9 + sum(3 for a, b in zip(v[-1:], prev[-1:]) if abs(a - b) > 4)
            if best is None or cost < best[0]: best = (cost, v)
        prev = best[1]; out.append(prev)
    return out


class Time:
    """Beats to seconds, swing included. Sections of the finale are the same thing with a start, and a last bar that takes `slow` times as long."""
    def __init__(s, bpm, beats=4, bars=1, swing=.5, start=0.0, slow=1.0, **_): s.beat = 60 / bpm; s.beats, s.bars, s.swing, s.start, s.slow = beats, bars, swing, start, slow; s.loop = s(bars * beats) - start; s.n = secs(s.loop + RING)
    def __call__(s, b):
        k = np.floor(b); f = b - k; b = k + (f * 2 * s.swing if f < .5 else s.swing + (f - .5) * 2 * (1 - s.swing)); u = np.clip(b - (s.bars - 1) * s.beats, 0, None) / s.beats if s.slow != 1 else 0
        return s.start + (b + s.beats * (s.slow - 1) * (min(u, 1) ** 2 + 2 * max(u - 1, 0))) * s.beat      # eases into the slower bar


# ---------------------------------------------------------------- playing

def play(t, inst, notes, seed, v=.6, p=0.0, tr=0, loose=.008, late=0.0, hold=1.0, width=0.0, n=None):
    """One player, note by note: a little early, a little late, louder as the line climbs."""
    r = rng(seed); buf = np.zeros((n or t.n, 2)); mean = np.mean([x[2] for x in notes]); drift = 0
    for k, (b, d, m, *a) in enumerate(notes):
        drift = .7 * drift + r.normal(0, loose); vel = np.clip(v * (a[0] if a else 1) * (1 + .012 * (m - mean)) * r.uniform(.9, 1.08), .05, 1); x = inst(m + tr, max(.05, (t(b + d) - t(b)) * hold), vel, r)
        if x.ndim == 1: x = pan(x, np.clip(p + width * (m - mean) / 12 + r.uniform(-.02, .02), -1, 1))
        else: x = x * [1 - max(p, 0), 1 + min(p, 0)]
        add(buf, x, int((t(b) + late + drift + PRE) * SR))
    return buf


def sing(t, inst, notes, seed, v=.7, p=0.0, tr=0, late=.012, n=None, breath=.10):
    """One melodic player: notes joined into phrases, a breath where the line rests, long notes leaned on."""
    r = rng(seed); buf = np.zeros((n or t.n, 2)); phrases = [[]]; mean = np.mean([x[2] for x in notes])
    for b, d, m in notes:
        if phrases[-1] and (b - sum(phrases[-1][-1][:2]) > .01 or b % (t.beats * 2) < .01): phrases.append([])
        phrases[-1].append((b, d, m))
    for ph in phrases:
        at = t(ph[0][0]) + late + r.normal(0, .008); end = t(ph[-1][0] + ph[-1][1])
        ln = [(max(0, t(b) + late + (r.normal(0, .007) if k else 0) - at), t(b + d) - t(b), m + tr, np.clip(v * (1 + .014 * (m - mean)) * (1 + .05 * min(d, 3)) * r.uniform(.94, 1.04), .1, 1)) for k, (b, d, m) in enumerate(ph)]
        s, l, m, a = ln[-1]; ln[-1] = (s, max(.08, l - breath), m, a); add(buf, pan(inst(ln, r), p), int((at + PRE) * SR))
    return buf


def drums(t, kit, seed, bars, first=0, v=.8, n=None, pans=None):
    r = rng(seed); buf = np.zeros((n or t.n, 2)); P = dict(kick=0, stomp=-.05, brush=.12, swish=-.15, shaker=.35, ride=-.3, hat=.25, tamb=-.35, spoons=.4, bodhran=-.12, drip=-.45) | (pans or {}); L = dict(kick=0, stomp=0, brush=-5, swish=-12, shaker=-16, ride=-15, hat=-18, tamb=-15, spoons=-12, bodhran=-3, drip=-11)
    for name, pat in kit.items():
        fn = getattr(I, name)
        for b in range(bars):
            s = pat[b % len(pat)]
            for k, c in enumerate(s):
                if c == '.': continue
                beat = (first + b) * t.beats + k * t.beats / len(s); vel = {'X': 1, 'x': .72, 'o': .42}[c] * v * r.uniform(.88, 1.08); at = t.start + beat * t.beat if len(s) % 3 == 0 and t.beats == 4 else t(beat)
                add(buf, pan(fn(vel, r), P[name]), int((at + r.normal(0, .004) + (.004 if name in ('brush', 'swish') else 0) + PRE) * SR), db(L[name]))
    return buf


def pads(t, inst, chs, vs, seed, v=.5, width=.5, hold=1.0, n=None, loose=.015):
    return play(t, inst, [(c.at, c.beats, m, 1) for c, vv in zip(chs, vs) for m in vv], seed, v, width=width, hold=hold, loose=loose, n=n)


def rock(chs, vs):
    """Left hand, right hand, like a boat tied to something."""
    out = []
    for c, v in zip(chs, vs):
        hold = c.beats
        out.append((c.at, hold, v[0], 1)); out += [(c.at + 1, hold - 1, m, .72) for m in v[2:]] if c.beats >= 2 else [(c.at, hold, m, .7) for m in v[1:]]
        if c.beats >= 3: out.append((c.at + 2, hold - 2, v[1], .8)); out.append((c.at + 2.5, .5, v[2], .5)); out += [(c.at + 3, hold - 3, m, .66) for m in v[2:]]
    return out


def ripple(chs, vs, step=.5, order=(0, 2, 1, 3, 2, 3, 1, 2)):
    return [(c.at + k * step, min(c.beats - k * step, 4 * step), v[order[k % len(order)]], 1 if k % 4 == 0 else .72) for c, v in zip(chs, vs) for k in range(int(c.beats / step))]


def walk(chs, r, lo=28, hi=45):
    """A bass player strolling: root, somewhere sensible, the fifth, then a neighbour of where we are going."""
    out, prev = [], 36
    def near(p, to): return min((q for q in range(lo, hi + 1) if q % 12 == p % 12), key=lambda q: abs(q - to))
    for k, c in enumerate(chs):
        nxt = chs[(k + 1) % len(chs)]; a = near(c.low, prev); goal = near(nxt.low, a); n = int(c.beats)
        steps = [a]
        if n >= 2: steps.append(near(c.tones[1], a + r.choice([-3, 4])) if n > 2 else (goal - 1 if goal - 1 >= lo else goal + 1))
        if n >= 3: steps.append(near(c.tones[2 if len(c.tones) < 5 or r.random() < .7 else 3], a))
        if n >= 4: steps.append(goal + (1 if (steps[-1] > goal and r.random() < .8) or goal - 1 < lo else -1))
        for i, m in enumerate(steps): out.append((c.at + i, .92, m, 1 if i % 2 == 0 else .88))
        prev = steps[-1]
    return out


def strum(chs, vs, pattern):
    """Ukulele: pattern = (beat, length, loudness, direction); strings 9 ms apart."""
    out = []
    for c, v in zip(chs, vs):
        for b, l, g, d in pattern:
            if b < c.beats: out += [(c.at + b + k * .015, l, m, g) for k, m in enumerate(v[::d])]
    return out


def cut(notes, a, b, shift=0): return [(x[0] - a + shift, *x[1:]) for x in notes if a <= x[0] < b]
def repeat(notes, times, every): return [(x[0] + k * every, *x[1:]) for k in times for x in notes]


# ---------------------------------------------------------------- mixing

def blend(n, parts, ir):
    """parts = [(stereo buffer, LUFS, room send dB[, high-pass Hz])] -> one stem with its room."""
    dry = np.zeros((n, 2)); wet = np.zeros((n, 2))
    for buf, loud, send, *low in parts:
        if low: buf = hp(buf, low[0])
        x = buf[:n] * db(loud - lufs(buf)); dry[:len(x)] += x; wet[:len(x)] += x * db(send)
    return dry + reverb(hp(wet, 160), ir, False)


def limiter(mix, ceiling=-1.2):
    """Gain curve (look-ahead 4 ms, release 120 ms) that keeps the sum under the ceiling. Given to every stem alike, so they still add up."""
    from scipy.ndimage import minimum_filter1d
    p = np.abs(signal.resample_poly(mix, 4, 1, axis=0)).reshape(len(mix), 4, 2).max((1, 2)); g = np.minimum(1, db(ceiling) / np.maximum(p, 1e-9)); g = minimum_filter1d(g, secs(.008) | 1)
    d = 0.0; k = np.exp(-64 / (.12 * SR)); coarse = 1 - g[:len(g) // 64 * 64].reshape(-1, 64).min(1); out = np.zeros(len(coarse))
    for i, x in enumerate(coarse): d = max(x, d * k); out[i] = d
    g = np.minimum(g, 1 - np.interp(np.arange(len(g)), np.arange(len(out)) * 64 + 32, out)); w = np.hanning(secs(.005) | 1); w /= w.sum(); return np.minimum(np.convolve(np.pad(g, len(w) // 2, 'edge'), w, 'valid'), 1)[:len(mix)]


def master(stems, loop, target=-16.0, air=2.0):
    """Level and limit the sum as a loop hears itself (ring-out folded round), then hand every stem the same gain."""
    stems = [shelf(s, 2600, air) for s in stems]
    L = secs(loop) if loop else None; mix = sum(stems)
    def heard(x): y = x[:L].copy(); y[:len(x) - L] += x[L:]; return y
    g = db(target - lufs(heard(mix) if L else mix)); g *= db(target - lufs(heard(mix) * g if L else mix * g)); stems = [s * g for s in stems]; mix = mix * g
    if L: r = limiter(np.vstack([heard(mix)] * 2)); tail = len(mix) - L; gain = np.concatenate([r[L:2 * L], r[L:L + tail]])
    else: gain = limiter(mix)
    stems = [s * gain[:, None] for s in stems]; n = len(stems[0]); e = np.ones(n); f = secs(1.2); e[-f:] = np.cos(np.linspace(0, np.pi / 2, f)) ** 2; return [s * e[:, None] for s in stems]


# ---------------------------------------------------------------- 1. Soggy Bottom

def bottom(stem):
    S = score.BOTTOM; t = Time(**S); ir = room(**WARM); ch = chords(S['chords'], 4); tune = line(S['tune'], 4); mind = tune + line(S['counter'], 4) + line(S['kalimba'], 4)
    if stem == 1:
        v = voicings(ch, 52, 72, 4, mind); return blend(t.n, [(pads(t, I.reed, ch, v, 1, .42), -27.5, -9, 130), (play(t, I.kalimba, line(S['kalimba'], 4), 2, .62, .22, width=.25), -21.5, -8),
                                                  (pads(t, I.strings, ch, voicings(ch, 48, 64, 3, mind), 3, .35), -31, -6, 120)], ir)
    if stem == 2:
        v = voicings(ch, 50, 70, 4, mind); return blend(t.n, [(play(t, I.bass, line(S['bass'], 4), 4, .6, late=.004), -22.5, -22), (play(t, I.felt, [x for x in rock(ch, v) if not 32 <= x[0] < 64] + [x for x in ripple(ch, v) if 32 <= x[0] < 64], 5, .42, -.12, width=.35, hold=1.02), -23, -11, 90)], ir)
    if stem == 3: return blend(t.n, [(drums(t, score.DRUMS['bottom'], 6, 24), -24.5, -14)], ir)
    c = line(S['counter'], 4); d = line(S['descant'], 4); g = line(S['glock'], 4)
    return blend(t.n, [(sing(t, I.whistle_line, cut(tune, 0, 32), 7, .7, -.08, 12), -20.5, -9), (sing(t, I.clarinet_line, cut(tune, 32, 64, 32), 8, .66, .10), -20, -10),
                       (play(t, I.reed, cut(tune, 64, 96, 64), 9, .7, .05, hold=.97, loose=.006), -20.5, -10), (sing(t, I.whistle_line, cut(d, 0, 32, 64), 10, .5, -.3, 12), -27, -7),
                       (play(t, I.pizz, cut(c, 0, 32) + cut(c, 64, 96, 64), 11, .5, .3), -26.5, -10), (pads(t, I.strings, *hum(cut(c, 32, 64, 32)), 12, .5), -27, -7), (play(t, I.glock, repeat(g, (0, 2), 32), 13, .4, .4), -31, -5)], ir)


def hum(notes):
    """A single line dressed up as chords, for `pads`."""
    class N: pass
    cs = []
    for b, d, m in notes: c = N(); c.at, c.beats = b, d; cs.append(c)
    return cs, [(m,) for _, _, m in notes]


# ---------------------------------------------------------------- 2. Chimney Row

def row(stem):
    S = score.ROW; t = Time(**S); ir = room(**WARM | dict(t60=1.4, seed=22)); ch = chords(S['chords'], 4); r = rng(40); a, b = line(S['first'], 4), line(S['bridge'], 4); ans = line(S['answer'], 4); mind = repeat(a, (0, 1, 3), 32) + cut(b, 0, 32, 64) + repeat(ans, (0, 1, 3), 32)
    if stem == 1:
        return blend(t.n, [(pads(t, I.strings, ch, voicings(ch, 50, 69, 4, mind), 1, .4), -26.5, -7, 130), (play(t, I.kalimba, repeat(line(S['figure'], 4), (0, 1, 3), 32), 2, .55, .25, width=.2), -23, -7),
                           (pads(t, I.reed, ch, voicings(ch, 53, 67, 3, mind), 3, .3), -31, -9, 150), (sing(t, I.clarinet_line, repeat(ans, (0, 3), 32), 4, .45, -.3), -27.5, -6)], ir)
    if stem == 2:
        return blend(t.n, [(play(t, I.bass, walk(ch, r), 5, .66, late=.003, hold=.95), -21.5, -22), (play(t, I.uke, strum(ch, voicings(ch, 60, 76, 4, mind), [(0, .4, .5, 1), (1, .32, 1, 1), (2, .4, .5, 1), (2.5, .2, .38, -1), (3, .32, .95, 1)]), 6, .5, .28, loose=.004), -25, -13, 150),
                           (play(t, I.felt, [(c.at + (1.5 if c.beats > 2 else .5), .9, m, .9) for c, v in zip(ch, voicings(ch, 53, 70, 3, mind)) for m in v if c.beats >= 2], 7, .36, -.3), -27, -10, 120)], ir)
    if stem == 3: return blend(t.n, [(drums(t, score.DRUMS['row'], 8, 32), -24.5, -13)], ir)
    u = line(S['under'], 4); g = line(S['glock'], 4)
    return blend(t.n, [(sing(t, I.brass_line, repeat(a, (0, 1, 3), 32), 9, .62, .06), -19.5, -10), (sing(t, I.clarinet_line, cut(b, 0, 32, 64), 10, .66, -.15), -20, -9), (sing(t, I.whistle_line, cut(a, 0, 32, 96), 11, .5, -.25, 24), -27, -7),
                       (sing(t, I.whistle_line, cut(ans, 0, 32, 32), 12, .55, -.25, 12), -25, -7), (sing(t, lambda n, r: I.brass_line(n, r, 20, .8), cut(u, 0, 32, 64), 13, .42, .25), -27, -8),
                       (play(t, I.glock, repeat(g, (1, 3), 32), 14, .4, .4), -31, -5)], ir)


# ---------------------------------------------------------------- 3. Gale Point

def gale(stem):
    S = score.GALE; t = Time(**S); ir = room(**WARM | dict(t60=1.5, size=1.2, seed=23)); ch = chords(S['chords'], 6); order = S['order']; T = {k: line(v, 6) for k, v in S['tune'].items()}; D = {k: line(v, 6) for k, v in S['descant'].items()}
    tune = lambda which: [(x[0] + 48 * k, *x[1:]) for k, s in enumerate(order) if s in which for x in T[s]]; loud = lambda c: .55 if order[int(c.at // 48)] == 'C' else 1
    if stem == 1:
        low = [(b * 6, 5.9, m, 1) for b in range(64) for m in ((38, 45) if order[b // 8] != 'B' else (41, 48))]; fig = line(S['figure'], 6)
        return blend(t.n, [(pads(t, I.reed, ch, voicings(ch, 53, 72, 4), 1, .5, hold=.96), -25, -11, 130), (play(t, I.strings, low, 2, .45), -27.5, -9, 60), (play(t, I.kalimba, [(x[0] + 48 * k, *x[1:]) for k, s in enumerate(order) if s in 'AC' for x in fig], 3, .6, .3, 12), -24.5, -7)], ir)
    if stem == 2:
        bass = [x for c in ch for x in ((c.at, 2.6, 24 + c.low + (12 if c.low < 4 else 0), loud(c)), (c.at + 3, 2.4, near_fifth(c), .85 * loud(c))) if x[0] < c.at + c.beats]
        oom = [(c.at + k, .8, m, g * loud(c)) for c, v in zip(ch, voicings(ch, 57, 74, 3)) for k, g in ((2, 1), (5, .85)) if k < c.beats for m in v]
        return blend(t.n, [(play(t, I.bass, bass, 4, .7, loose=.005), -21.5, -22), (play(t, I.reed, oom, 5, .62, -.15, loose=.005), -24.5, -12, 170), (play(t, I.uke, [(a + .5, .5, m, v) for a, _, m, v in oom], 6, .5, .3, loose=.005), -29, -12, 170)], ir)
    if stem == 3:
        k = score.DRUMS['gale']; n = t.n; buf = np.zeros((n, 2))
        for i, s in enumerate(order): buf += drums(t, score.DRUMS['still'] if s == 'C' else k, 70 + i, 8, 8 * i)
        add(buf, pan(I.swell(2.0, .5, rng(7)), .2), int((t(5 * 48) - 2.0 + PRE) * SR), db(-11)); return blend(n, [(buf, -23, -14)], ir)
    desc = [(x[0] + 48 * k, *x[1:]) for k in (1, 2, 5, 6, 7) for x in D[order[k]]]; horn = [(x[0] + 48 * k, *x[1:]) for k, s in enumerate(order) if s == 'B' for x in line(S['horn'], 6)]
    return blend(t.n, [(sing(t, I.fiddle_line, tune('AB'), 8, .7, -.14, breath=.05, late=.004), -20.5, -11), (play(t, I.reed, tune('AB'), 9, .7, .16, hold=.96, loose=.005), -22.5, -12, 200), (sing(t, I.pennywhistle_line, tune('C'), 10, .6, -.2), -22, -6),
                       (sing(t, I.pennywhistle_line, desc, 11, .5, .32, late=.006, breath=.05), -26.5, -8), (sing(t, I.brass_line, horn, 12, .6, .05, breath=.05), -24, -9)], ir)


def near_fifth(c): m = 24 + (c.tones[2] if c.low == c.root else c.root); return m + 12 if m < 28 else m


# ---------------------------------------------------------------- 4. The Eye

def eye(stem):
    S = score.EYE; t = Time(**S); ir = room(**HALL); ch = chords(S['chords'], 4); A, B = line(S['tune']['A'], 4), line(S['tune']['B'], 4); song = lambda ks: [(x[0] + 32 * k, *x[1:]) for k in ks for x in (B if k == 1 else A)]
    c, bc = line(S['counter'], 4), line(S['bcounter'], 4); horns = [(x[0] + 32 * k, *x[1:]) for k in range(4) for x in (bc if k == 1 else c) if x[0] + 32 * k < 124] + [(124 + at, d, m) for at, d, m in line(S['home'], 4)]; mind = song(range(4)) + horns
    if stem == 1:
        return blend(t.n, [(pads(t, lambda n, d, v, r: I.strings(n, d, v, r, 6, .5), ch, voicings(ch, 55, 76, 4, mind), 1, .45, hold=1.04), -24, -7, 140), (play(t, I.glass, [(b * 8, 7.5, m, 1) for b in range(16) for m in ((86, 91) if b % 2 == 0 else (83, 90 if b < 4 or b > 7 else 88))], 2, .4, .0, width=.8), -32.5, -4),
                           (play(t, I.musicbox, repeat(line(S['box'], 4), (0, 2, 3), 32), 3, .5, .3), -25.5, -4)], ir)
    if stem == 2:
        low = [(c.at, c.beats * .96, 24 + c.low + (12 if c.low < 4 else 0), 1) for c in ch]
        return blend(t.n, [(play(t, I.bass, low, 4, .6), -23.5, -20), (pads(t, I.strings, *hum([(a, b, m + 12) for a, b, m, _ in low]), 5, .42), -28, -9, 50), (play(t, I.felt, ripple(ch, voicings(ch, 57, 79, 4, mind)), 6, .46, 0, width=.55, loose=.005), -22.5, -8, 110)], ir)
    if stem == 3:
        buf = drums(t, score.DRUMS['eye'], 7, 32); r = rng(8)
        for b in range(0, 32, 8): add(buf, pan(I.swell(3.2, .5, r), -.2), int((t(32 * (b // 8 + 1)) - 3.2 + PRE) * SR), db(-13))
        tim = [(b * 4 + o, 1, m, g) for b in range(32) for o, g in (((0, 1),) if b % 4 else ((0, 1), (3.5, .6))) for m in ((43,) if b % 4 in (0, 2) else (38,))]; return blend(t.n, [(buf, -25.5, -10), (play(t, I.timp, tim, 9, .55, .15), -27, -8)], ir)
    legato = lambda n, d, v, r: I.strings(n, d, v, r, 7, .12)
    return blend(t.n, [(play(t, legato, song((0, 1, 3)), 10, .72, 0, hold=1.06, loose=.008), -20.5, -8), (play(t, legato, song((3,)), 11, .6, 0, 12, hold=1.06), -25.5, -7), (sing(t, I.whistle_line, song((2,)), 12, .6, -.05, 12), -22, -5),
                       (sing(t, lambda n, r: I.brass_line(n, r, 15, .75), horns, 13, .5, .22), -25, -7), (play(t, I.glock, [(a, d, m) for a, d, m in song((1, 3)) if d >= 1.5], 14, .4, .35, 12), -31, -4)], ir)


# ---------------------------------------------------------------- title and the waiting note

def title(_):
    S = score.TITLE; t = Time(**S); ir = room(**WARM | dict(t60=1.8, size=1.2, seed=24)); ch = chords(S['chords'], 4); tune = line(S['tune'], 4); v = voicings(ch, 55, 74, 4, tune); half = [(c, x) for c, x in zip(ch, v)]
    arp = [(c.at + k * .5, 1.5, x[j], 1 if k == 0 else .75) for c, x in half for k, j in enumerate((0, 2, 1, 3, 2, 1, 2, 1)[:int(c.beats * 2)])]
    return blend(t.n, [(play(t, I.musicbox, tune, 1, .62, .08, 12, loose=.010, width=.2), -19.5, -7), (play(t, I.felt, arp, 2, .34, -.12, width=.4, loose=.010), -24.5, -10, 100), (play(t, I.felt, line(S['bass'], 4), 3, .40, -.2, hold=1.02), -25.5, -12),
                       (pads(t, I.reed, *zip(*[(c, x) for c, x in half if c.at >= 32]), 4, .34), -30, -8, 140), (pads(t, I.strings, *zip(*[(c, x) for c, x in half if c.at >= 16]), 5, .34), -30, -6, 140)], ir)


def last(_):
    """One held G, breathing four times in twenty seconds. Made in a ring so it can hold for as long as it takes."""
    d = score.LAST['seconds'] + RING; n = secs(d); t = tt(d); r = rng(5); breath = .62 + .38 * np.sin(TAU * t / 5 - np.pi / 2); out = np.zeros((n, 2))
    for m, g, p in zip(score.LAST['notes'], (.35, 1, .4), (-.3, .1, .4)):
        f = float(midi(m))
        for c in (-3, 2): out += pan(lp(.6 * pulse(np.full(n, round(f * cents(c) * 20) / 20), .47) + .4 * sine(round(f * cents(c) * 20) / 20, d), 900 + 300 * g) * g * breath, p + c * .08)
    gl = sum(sine(round(midi(m) * 20) / 20, d) * g for m, g in ((79, .5), (91, .16), (86, .05))) * (.6 - .4 * np.sin(TAU * t / 5 - np.pi / 2)); out += pan(gl, -.1); x = out + reverb(out, room(**HALL), False) * .35; L = secs(score.LAST['seconds'])
    x = np.roll(x, -secs(3), 0)[:L]; x = np.vstack([x, x[:n - L]])            # everything inside is periodic in 20 s except the room's first seconds, which are rolled away
    f = secs(RING); u = ((np.arange(f) + .5) / f)[:, None]; x[:f] *= u; x[L:L + f] *= 1 - u; return x        # both passes are the same wave, so the overlap is linear


# ---------------------------------------------------------------- the finale

def finale_times():
    at, out = 0.0, {}
    for name, bpm, bars, slow, text in score.FINALE: out[name] = Time(bpm, 4, bars, start=at, slow=slow); out[name].chords = chords(text, 4) if bars >= 1 else []; at += out[name].loop
    out['end'] = at; return out


def finale(part):
    """Each part is rendered over the whole length; `parts` lists them so the pool can share the work."""
    T = finale_times(); n = secs(T['end'] + 8); ir = room(**HALL); A, B = line(score.A, 4), line(score.B, 4); whole = line(score.A, 4) + [(x[0] + 32, *x[1:]) for x in B if x[0] < 24]
    E, Cl, Su, Do, Th = (T[k] for k in ('erupt', 'cloud', 'sun', 'door', 'there')); sun, high, bone = line(score.SUN, 4), line(score.SUN_HIGH, 4), line(score.SUN_BONE, 4); cloud, door, there = line(score.CLOUD, 4), line(score.DOOR, 4), line(score.THERE, 4)
    desk = lambda p, s: lambda m, d, v, r: I.strings(m, d, v, r, p, s); horn = lambda x, r: I.brass_line(x, r, 18, .7); K = dict(n=n)
    if part == 0:                                                              # the music box, alone, then at the very end
        left = [(0, 4, 60), (2, 2, 67), (4, 4, 65), (6, 2, 72), (8, 4, 64), (10, 2, 69), (12, 4, 64), (14, 2, 71)]; box = [(b + (.03 if b % 4 == 0 else 0), d, m) for b, d, m in A if b < 16]
        end = [(1, 3, 79), (8, 4, 63), (9, 3, 79)]; return [(play(T['alone'], I.musicbox, box, 1, .62, .05, 12, loose=.016, **K), -20, -6), (play(T['alone'], I.musicbox, left, 2, .34, -.2, 0, loose=.016, **K), -28, -6), (play(Th, I.musicbox, there, 3, .6, .05, 0, loose=.012, **K), -19.5, -4)]
    if part == 1:                                                              # violins
        return [(play(E, desk(8, .10), whole, 4, .8, 0, 12, hold=1.05, **K), -21, -7), (play(E, desk(7, .10), whole, 5, .75, 0, 0, hold=1.05, **K), -22.5, -8), (play(Cl, desk(7, .3), cloud, 6, .6, 0, 12, hold=1.04, **K), -23.5, -6),
                (play(Su, desk(8, .10), sun, 7, .9, 0, 12, hold=1.05, **K), -18.5, -6), (play(Su, desk(7, .10), sun, 8, .85, hold=1.05, **K), -20, -7)]
    if part == 2:                                                              # inner strings and pads
        out = []
        for k, (s, g, hi) in enumerate(((E, -24.5, 72), (Cl, -25, 74), (Su, -22.5, 75), (Do, -26.5, 70), (Th, -27, 70))): v = voicings(s.chords, 51, hi, 4, {E: whole, Cl: cloud, Su: sun + bone, Do: door, Th: there}[s]); out.append((pads(s, desk(5, .35 if s is not Su else .2), s.chords, v, 9 + k, .55, hold=1.03, n=n), g, -7, 110))
        v = voicings(E.chords, 53, 70, 3); out.append((pads(E, I.reed, E.chords, v, 15, .5, n=n), -28, -10, 150)); return out
    if part == 3:                                                              # basses, cellos, timpani, bell
        out = []
        for k, (s, g) in enumerate(((E, -21.5), (Cl, -24), (Su, -20), (Do, -25), (Th, -27))):
            low = [(c.at, c.beats * .98, 24 + c.low + (12 if c.low < 4 else 0), 1) for c in s.chords]; out.append((play(s, desk(5, .12), low, 20 + k, .6, 0, 12, **K), g - 1, -10, 45)); out.append((play(s, I.bass, low, 30 + k, .7, **K), g - 1.5, -18))
        hits = [(b * 4, 2, 48 if b % 2 == 0 else 43, 1) for b in range(14)]; roll = [(8 + k * .125, .5, 46, .3 + .7 * k / 64) for k in range(64)]; sunhits = [(b * 4 + o, 2, m, g) for b in range(8) for o, m, g in ((0, 39 if b % 2 == 0 else 46, 1), (2, 46, .6))]
        out += [(play(E, I.timp, hits, 40, .75, .1, **K), -26, -8), (play(Cl, I.timp, roll, 41, .6, .1, loose=.004, **K), -27, -7), (play(Su, I.timp, sunhits, 42, .9, .1, **K), -24, -7)]; return out
    if part == 4:                                                              # trombones and horns
        und = line(score.UNDER, 4); out = [(sing(E, horn, und, 43, .62, .22, **K), -24.5, -7), (sing(Su, I.brass_line, bone, 44, .85, -.12, **K), -20.5, -8), (sing(Su, horn, sun, 45, .7, .25, 0, **K), -24, -7)]
        v = voicings(Su.chords, 51, 68, 3); out.append((pads(Su, lambda m, d, vv, r: I.brass(m, d, vv, r, 12, .75), Su.chords, v, 46, .6, n=n), -25, -7, 120)); return out
    if part == 5:                                                              # the town: voices, whistle, accordion, penny whistle
        v = voicings(Su.chords, 55, 75, 4); v2 = voicings(E.chords[-6:], 55, 72, 3)
        return [(pads(Su, I.choir, Su.chords, v, 47, .7, n=n), -22.5, -6, 150), (pads(E, I.choir, E.chords[-6:], v2, 48, .5, n=n), -27, -6, 150), (sing(E, I.whistle_line, whole, 49, .7, -.2, 12, **K), -24, -7), (play(E, I.reed, whole, 50, .7, .2, 0, hold=.97, **K), -24.5, -10, 180),
                (sing(Do, I.whistle_line, door, 51, .6, -.05, 12, breath=.2, **K), -21.5, -6), (sing(Su, I.pennywhistle_line, high, 52, .6, .3, **K), -25.5, -6)]
    if part == 6:                                                              # piano, harp, glockenspiel, pizzicato
        harp = lambda s, lo, hi: ripple(s.chords, voicings(s.chords, lo, hi, 4), .5); run = [(-.75 + k * .125, 1, m, .5 + .06 * k) for k, m in enumerate((55, 60, 62, 64, 67, 72))]
        pre = [(14.5 + k * .125, .8, m, .6 + .03 * k) for k, m in enumerate((58, 60, 63, 65, 68, 70, 72, 75, 77, 80, 82, 84))]; c = line(score.BOTTOM['counter'], 4); gl = [(a, d, m) for a, d, m in whole if d >= 1.5]
        return [(play(E, I.harp, harp(E, 55, 77), 53, .6, 0, width=.6, **K), -24.5, -8), (play(E, I.harp, run, 54, .7, 0, width=.5, **K), -26, -6), (play(E, I.felt, rock(E.chords, voicings(E.chords, 50, 70, 4)), 55, .6, -.1, width=.4, **K), -26, -10, 100), (play(Cl, I.harp, pre, 56, .7, 0, width=.6, **K), -25, -6), (play(Su, I.harp, harp(Su, 58, 82), 57, .7, 0, width=.6, **K), -24, -7),
                (play(E, I.pizz, [x for x in c if x[0] < 32], 58, .6, .35, **K), -27, -9), (play(Su, I.glock, sun, 59, .6, .3, 24, **K), -28, -5), (play(E, I.glock, gl, 60, .5, .3, 12, **K), -30, -5),
                (play(Do, I.felt, rock(Do.chords, voicings(Do.chords, 51, 70, 4, door)), 61, .40, -.1, width=.35, loose=.014, **K), -24, -9), (play(Th, I.felt, [(b, 4, m, 1) for b, ms in ((0, (51, 58, 65, 67)), (4, (51, 56, 63, 67)), (8, (39, 51, 58, 67, 70)), (12, (63, 70, 79))) for m in ms], 62, .34, -.1, width=.3, loose=.02, **K), -27, -8)]
    beat = drums(E, score.DRUMS['finale'], 63, 14, n=n); big = drums(Su, score.DRUMS['finale'], 64, 8, v=1, n=n); sw = np.zeros((n, 2)); r = rng(65)
    for at, d, v in ((E.start, .5, .6), (Su.start, 5.5, 1), (Do.start, 2.0, .35)): add(sw, pan(I.swell(d, v, r), 0), int((at - d + PRE) * SR))
    for at in (E.start, Su.start): add(sw, pan(I.kick(1, r), 0), int((at + PRE) * SR), 2.2)
    return [(beat, -25, -10), (big, -23.5, -9), (sw, -25.5, -8)]


# ---------------------------------------------------------------- running it

PLACES = dict(bottom=bottom, row=row, gale=gale, eye=eye)
def job(j):
    name, k = j
    if name == 'finale': T = finale_times(); return blend(secs(T['end'] + 8), finale(k), room(**HALL))
    return dict(PLACES, title=title, last=last)[name](k)


QUALITY_OGG = {1: 2, 2: 2, 3: 1, 4: 2.5}; REST = 3.5


def main(want):
    jobs = [(n, k) for n in want for k in (range(1, 5) if n in PLACES else range(8) if n == 'finale' else [0])]
    with ProcessPoolExecutor(9) as pool: done = dict(zip(jobs, pool.map(job, jobs)))
    for n in want:
        t0 = time.time(); parts = [done[j] for j in jobs if j[0] == n]
        if n == 'finale': save_ogg(OUT / 'finale.ogg', master([sum(parts)], None, -15, 3)[0], REST); T = finale_times(); print('finale', {k: round(v.start if k != 'end' else v, 2) for k, v in T.items()}); continue
        if n == 'last': x = parts[0]; save_ogg(OUT / 'last.ogg', x * db(-23 - lufs(x)), 1); continue
        S = getattr(score, n.upper()); loop = S['bars'] * S['beats'] * 60 / S['bpm']; out = master(parts, loop, air=S.get('air', 2))
        for k, x in enumerate(out): save_ogg(OUT / (f'{n}_{k + 1}.ogg' if len(out) > 1 else f'{n}.ogg'), x, QUALITY_OGG[k + 1] if len(out) > 1 else REST)
        print(n, f'loop {loop:.3f}s  stems', [round(lufs(x), 1) for x in out], 'mix', round(lufs(sum(out)), 1), 'peak', round(true_peak(sum(out)), 1), f'{time.time() - t0:.0f}s')


if __name__ == '__main__': main(sys.argv[1:] or ['bottom', 'row', 'gale', 'eye', 'title', 'last', 'finale'])
