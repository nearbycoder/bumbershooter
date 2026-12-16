"""The workbench: oscillators, modal banks, strings, filters, rooms, loudness. numpy + scipy only, everything seeded."""
import subprocess, wave
import numpy as np
from scipy import signal

SR = 44100
TAU = 2 * np.pi


def rng(seed): return np.random.default_rng(seed)
def secs(d): return max(1, int(round(d * SR)))
def tt(d): return np.arange(secs(d)) / SR
def db(x): return 10 ** (x / 20)
def to_db(x): return 20 * np.log10(np.maximum(np.abs(x), 1e-12))
def midi(n): return 440.0 * 2 ** ((np.asarray(n, float) - 69) / 12)
def cents(c): return 2 ** (c / 1200)


# ---------------------------------------------------------------- envelopes and gluing

def env(points, d, curve=1.0):
    """Piecewise envelope through (time, value); curve > 1 makes every segment sag like a discharging thing."""
    t = tt(d); p = np.array(points, float); i = np.clip(np.searchsorted(p[:, 0], t, 'right') - 1, 0, len(p) - 2)
    u = np.clip((t - p[i, 0]) / np.maximum(p[i + 1, 0] - p[i, 0], 1e-9), 0, 1)
    a, b = p[i, 1], p[i + 1, 1]
    if curve != 1: u = np.where(b < a, 1 - (1 - u) ** curve, u ** (1 / curve) if curve < 1 else u)
    return a + (b - a) * u


def decay(d, t60, attack=.001):
    """Exponential decay that loses 60 dB in t60, with a soft raised-cosine attack."""
    t = tt(d); e = np.exp(-6.908 * t / t60); n = min(secs(attack), len(t))
    e[:n] *= .5 - .5 * np.cos(np.pi * np.arange(n) / n); return e


def fade(x, a=.001, b=.01):
    """Fades both ends so nothing clicks. Works on mono or (n, 2)."""
    x = np.array(x, float); n = min(secs(a), len(x)); m = min(secs(b), len(x))
    w = np.ones(len(x)); w[:n] *= .5 - .5 * np.cos(np.pi * np.arange(n) / n); w[-m:] *= .5 + .5 * np.cos(np.pi * np.arange(1, m + 1) / m)
    return x * (w[:, None] if x.ndim == 2 else w)


def mix(d, *layers):
    """Lays (signal, start seconds, gain dB) on a canvas of d seconds."""
    out = np.zeros(secs(d))
    for l in layers:
        x, at, g = (list(l) + [0, 0])[:3] if isinstance(l, (tuple, list)) else (l, 0, 0)
        i = secs(at) if at > 0 else 0; n = min(len(x), len(out) - i)
        if n > 0: out[i:i + n] += x[:n] * db(g)
    return out


def add(buf, x, i, gain=1.0):
    """Adds x into buf at sample i, clipped to the buffer."""
    if i < 0: x = x[-i:]; i = 0
    n = min(len(x), len(buf) - i)
    if n > 0: buf[i:i + n] += x[:n] * gain


# ---------------------------------------------------------------- sources

def phase(freq, d=None):
    """Phase of a (possibly moving) frequency."""
    f = np.full(secs(d), float(freq)) if np.isscalar(freq) else np.asarray(freq, float)
    return TAU * np.cumsum(f) / SR


def sine(freq, d=None, ph=0): return np.sin(phase(freq, d) + ph)


def glide(a, b, d, tau):
    """Frequency falling (or rising) from a to b with time constant tau."""
    return b + (a - b) * np.exp(-tt(d) / tau)


def saw(freq, d=None, ph=0.0):
    """PolyBLEP saw, -1..1."""
    f = np.full(secs(d), float(freq)) if np.isscalar(freq) else np.asarray(freq, float)
    dt = f / SR; p = (np.cumsum(dt) + ph) % 1.0; y = 2 * p - 1
    a = p < dt; u = p[a] / dt[a]; y[a] -= u + u - u * u - 1
    b = p > 1 - dt; u = (p[b] - 1) / dt[b]; y[b] -= u * u + u + u + 1
    return y


def pulse(freq, width=.5, d=None, ph=0.0): return (saw(freq, d, ph) - saw(freq, d, ph + width)) * .5


def white(d, r): return r.standard_normal(secs(d)) * .33
def pink(d, r):
    n = secs(d); X = np.fft.rfft(r.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR); X *= 1 / np.sqrt(np.maximum(f, 20)); x = np.fft.irfft(X, n)
    return x / np.std(x) * .33
def brown(d, r, floor=25):
    n = secs(d); X = np.fft.rfft(r.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR); X *= 1 / np.maximum(f, floor); X[f < 12] = 0; x = np.fft.irfft(X, n)
    return x / np.std(x) * .33


def wander(d, rate, r, depth=1.0):
    """Smooth random movement around 0, about +-depth, changing `rate` times a second."""
    n = int(d * rate) + 5; k = r.uniform(-1, 1, n); u = tt(d) * rate + r.uniform(0, 1); i = u.astype(int); f = u - i
    a, b, c, e = k[i], k[i + 1], k[i + 2], k[np.minimum(i + 3, n - 1)]
    return depth * .5 * ((2 * b) + (-a + c) * f + (2 * a - 5 * b + 4 * c - e) * f ** 2 + (-a + 3 * b - 3 * c + e) * f ** 3)


def modal(d, modes, strike=0.0008, bend=0.0, bend_tau=.02):
    """A struck thing: modes = [(Hz, gain, t60)], hit by a half-sine push of `strike` seconds (softer mallet = longer = darker).
    bend lifts all pitches by that fraction at first, as a slack skin or bar does when hit hard."""
    t = tt(d); w = TAU * (t + bend * bend_tau * (1 - np.exp(-t / bend_tau))); y = np.zeros(len(t))
    for f, g, t60 in modes:
        if f < SR * .45: y += g * np.exp(-6.908 * t / t60) * np.sin(w * f)
    n = max(2, secs(strike)); push = np.sin(np.pi * (np.arange(n) + .5) / n); push /= push.sum()
    return signal.fftconvolve(y, push)[:len(t)]


def pluck(f, d, excite, bright=.5, t60=1.0, pos=.2):
    """Plucked string (extended Karplus-Strong): the loop holds a two-point smoother and a fractional delay.
    bright 0..1 = how little the highs are damped, pos = where along the string it is plucked."""
    n = secs(d); x = np.zeros(n); e = excite[:n]; x[:len(e)] = e
    period = SR / f; k = int(round(pos * period))
    if k > 0: y = x.copy(); y[k:] -= .9 * x[:-k]; x = y
    s = .5 * (1 - bright); g = 10 ** (-3 * period / SR / t60)          # gain per trip round the string
    delay = period - s; i = int(delay); fr = delay - i                  # smoother delays by s samples
    lag = np.array([-fr * (fr - 1) * (fr - 2) / 6, (fr + 1) * (fr - 1) * (fr - 2) / 2, -(fr + 1) * fr * (fr - 2) / 2, (fr + 1) * fr * (fr - 1) / 6])
    loop = np.convolve([1 - s, s], lag) * g
    a = np.zeros(i + len(loop)); a[0] = 1; a[i - 1:i - 1 + len(loop)] -= loop
    return signal.lfilter([1.0], a, x)


def bubbles(d, r, n, lo, hi, when, t60=(.01, .05), rise=.25, gain=(.2, 1)):
    """A handful of air bubbles singing (Minnaert): each a decaying sine that rises a little as it nears the surface.
    when(r) -> start second."""
    out = np.zeros(secs(d))
    for _ in range(n):
        f = np.exp(r.uniform(np.log(lo), np.log(hi))); T = r.uniform(*t60) * (lo / f) ** .25 * 2; L = min(T * 1.6, d); t = tt(L)
        b = np.sin(TAU * f * (t + rise * t * t / max(T, .01))) * np.exp(-6.908 * t / T); m = min(40, len(b)); b[:m] *= np.linspace(0, 1, m)
        add(out, b, int(when(r) * SR), r.uniform(*gain) * (lo / f) ** .35)
    return out


# ---------------------------------------------------------------- filters

def _sos(kind, f, order):
    f = np.clip(np.asarray(f, float), 8, SR * .48); return signal.butter(order, f, kind, fs=SR, output='sos')
def lp(x, f, order=2): return signal.sosfilt(_sos('lowpass', f, order), x, axis=0)
def hp(x, f, order=2): return signal.sosfilt(_sos('highpass', f, order), x, axis=0)
def bp(x, lo, hi, order=2): return signal.sosfilt(_sos('bandpass', [lo, hi], order), x, axis=0)
def lp0(x, f, order=2): return signal.sosfiltfilt(_sos('lowpass', f, order), x, axis=0)


def biquad(x, b, a): return signal.lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)
def peak(x, f, gain_db, q=1.0):
    A = db(gain_db / 2); w = TAU * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
    return biquad(x, [1 + al * A, -2 * c, 1 - al * A], [1 + al / A, -2 * c, 1 - al / A])
def shelf(x, f, gain_db, high=True, s=.8):
    A = db(gain_db / 2); w = TAU * f / SR; c = np.cos(w); al = np.sin(w) / 2 * np.sqrt((A + 1 / A) * (1 / s - 1) + 2); q = 2 * np.sqrt(A) * al; k = 1 if high else -1
    b = [A * ((A + 1) + k * (A - 1) * c + q), -2 * k * A * ((A - 1) + k * (A + 1) * c), A * ((A + 1) + k * (A - 1) * c - q)]
    a = [(A + 1) - k * (A - 1) * c + q, 2 * k * ((A - 1) - k * (A + 1) * c), (A + 1) - k * (A - 1) * c - q]
    return biquad(x, b, a)
def reson(x, f, bw):
    """Two-pole resonator, unity gain at its peak: one formant, one body mode."""
    r = np.exp(-np.pi * bw / SR); w = TAU * f / SR; g = (1 - r) * np.sqrt(1 - 2 * r * np.cos(2 * w) + r * r)
    return signal.lfilter([g], [1, -2 * r * np.cos(w), r * r], x, axis=0)


def moving(x, shape, n=1024):
    """Time-varying filter by overlap-add: shape(freqs, seconds) -> gain for that moment."""
    h = n // 4; w = np.hanning(n + 1)[:-1]; pad = np.concatenate([np.zeros(n), x, np.zeros(2 * n)]); out = np.zeros(len(pad)); f = np.fft.rfftfreq(n, 1 / SR)
    for i in range(0, len(pad) - n, h): out[i:i + n] += np.fft.irfft(np.fft.rfft(pad[i:i + n] * w) * shape(f, max(0, (i - n / 2) / SR)), n) * w
    return out[n:n + len(x)] / 1.5


def band(f, c, octaves):
    """A bell-shaped band on a log axis, for `moving`."""
    return np.exp(-.5 * (np.log2(np.maximum(f, 1) / max(c, 1)) / (octaves / 2)) ** 2)


def warm(x, drive=1.5, bias=.0):
    """Soft saturation, 4x oversampled: rubber, tape, old amplifiers."""
    u = signal.resample_poly(x, 4, 1, axis=0); y = np.tanh(u * drive + bias) - np.tanh(bias); return signal.resample_poly(y, 1, 4, axis=0)[:len(x)] / np.tanh(drive)


# ---------------------------------------------------------------- rooms

def room(t60=1.0, size=1.0, dark=5000, seed=1, pre=.008, early=.5, d=None):
    """A generated stereo room: a dozen first reflections, then noise that dies faster the higher it is."""
    r = rng(seed); d = d or t60 * 1.15 + pre; n = secs(d); ir = np.zeros((n, 2))
    for c in (0, 1):
        tail = np.zeros(n); t = np.arange(n) / SR; edges = [40, 160, 400, 1000, 2500, 5500, 12000]; mul = [1.0, 1.1, 1.0, .85, .6, .35]
        x = r.standard_normal(n)
        for lo, hi, m in zip(edges[:-1], edges[1:], mul): tail += bp(x, lo, hi, 1) * np.exp(-6.908 * t / (t60 * m))
        tail *= np.clip(t / (.03 * size), 0, 1) ** .7; ir[:, c] += tail * .06
    for k in range(14):
        at = pre + size * .055 * ((k + r.uniform(.2, 1)) / 14) ** 1.2; pan = r.uniform(-.8, .8); g = early * (1 - k / 18) * r.choice([-1, 1]) * .3
        i = secs(at); ir[i, 0] += g * np.sqrt(.5 * (1 - pan)); ir[i, 1] += g * np.sqrt(.5 * (1 + pan))
    ir = hp(lp(ir, dark, 1), 110, 1); ir = np.vstack([np.zeros((secs(pre), 2)), ir])[:n]
    return ir / np.sqrt((ir ** 2).sum() / 2)


def reverb(x, ir, tail=True):
    """Convolves mono or stereo x with a stereo room; returns the wet part only."""
    x2 = x if x.ndim == 2 else np.stack([x, x], 1); y = np.stack([signal.fftconvolve(x2[:, c], ir[:, c]) for c in (0, 1)], 1)
    return y if tail else y[:len(x)]


def pan(x, p):
    """Equal-power pan, -1 left .. 1 right."""
    a = (p + 1) * np.pi / 4; return np.stack([x * np.cos(a), x * np.sin(a)], 1) * 1.2


# ---------------------------------------------------------------- measuring

_K1 = None
def kweight(x):
    """ITU-R BS.1770 K weighting, coefficients worked out for 44.1 kHz."""
    global _K1
    if _K1 is None:
        G, Q, fc = 3.999843853973347, .7071752369554196, 1681.974450955533; K = np.tan(np.pi * fc / SR); Vh = 10 ** (G / 20); Vb = Vh ** .4996667741545416; a0 = 1 + K / Q + K * K
        b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]; a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
        Q, fc = .5003270373238773, 38.13547087602444; K = np.tan(np.pi * fc / SR); a0 = 1 + K / Q + K * K
        _K1 = (b1, a1, [1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0])
    b1, a1, b2, a2 = _K1; return signal.lfilter(b2, a2, signal.lfilter(b1, a1, x, axis=0), axis=0)


def _blocks(x, win, hop):
    y = kweight(x); y = y[:, None] if y.ndim == 1 else y; p = np.vstack([np.zeros((1, y.shape[1])), np.cumsum(y ** 2, 0)]); w, h = secs(win), secs(hop)
    if len(y) < w: return np.array([(y ** 2).sum() / w])
    i = np.arange(0, len(y) - w + 1, h); return ((p[i + w] - p[i]) / w).sum(1)


def lufs(x):
    """Integrated loudness with the two standard gates. Mono counts as one channel."""
    e = _blocks(x, .4, .1); L = -.691 + 10 * np.log10(np.maximum(e, 1e-12)); g = e[L > -70]
    if not len(g): return -99.0
    rel = -.691 + 10 * np.log10(g.mean()) - 10; g = e[(L > -70) & (L > rel)]; return float(-.691 + 10 * np.log10(g.mean()))


def punch(x):
    """How loud a short sound feels: the loudest 100 ms, K weighted."""
    return float(-.691 + 10 * np.log10(max(_blocks(x, .1, .01).max(), 1e-12)))


def true_peak(x): return float(to_db(np.max(np.abs(signal.resample_poly(x, 4, 1, axis=0)))))


# ---------------------------------------------------------------- files

def finish(x, peak_db=-3.0, a=.0007, b=.012, low=28):
    """Last touch for an effect: no DC, no silence dragged along, no clicks at the ends, true peak where the contract wants it."""
    x = hp(x, low, 1); on = np.nonzero(np.abs(x) > np.abs(x).max() * db(-58))[0]
    x = fade(x[:on[-1] + secs(.004)], a, b); x -= x.mean(); x = fade(x, a, b); return x * db(peak_db - true_peak(x))


def save_wav(path, x):
    r = rng(len(x)); y = np.asarray(x) * 32767; y = y + (r.random(y.shape) - r.random(y.shape)) * .5; y[:2] = 0; y[-2:] = 0   # TPDF dither
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), 'wb') as w: w.setnchannels(1 if x.ndim == 1 else 2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(np.clip(np.round(y), -32768, 32767).astype('<i2').tobytes())


def save_ogg(path, x, q=4):
    path.parent.mkdir(parents=True, exist_ok=True); ch = 1 if x.ndim == 1 else 2
    subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', str(ch), '-i', '-', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', '-c:a', 'libvorbis', '-q:a', str(q), str(path)],
                   input=np.asarray(x, '<f4').tobytes(), check=True)


def load(path):
    """Reads any sound file back as float, mono (n,) or stereo (n, 2)."""
    ch = int(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', str(path)], capture_output=True, text=True, check=True).stdout.strip())
    b = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(path), '-f', 'f32le', '-ar', str(SR), '-'], capture_output=True, check=True).stdout
    x = np.frombuffer(b, '<f4').astype(float); return x if ch == 1 else x.reshape(-1, 2)
