"""Puts the sound back on a frame-locked film.   .venv/bin/python audio/film.py OUTDIR
Reads the lists Dev.AudioDev wrote (sound_0.txt ..), mixes them sample for sample from the game's own files into sound_0.wav .., and when the
folder holds as many films as lists, adds each sound to its film (name.mp4 is rewritten in place, the picture is not re-encoded)."""
import subprocess, sys
from functools import lru_cache
from pathlib import Path
from dsp import *

AUDIO = Path(__file__).parent.parent / 'game/Assets/Resources/Audio'


@lru_cache(None)
def clip(name):
    for p in AUDIO.rglob(name + '.*'):
        if p.suffix in ('.wav', '.ogg'): return load(p)
    print('missing', name); return np.zeros(10)


def two(x): return x if x.ndim == 2 else np.stack([x, x], 1) * .7071


def mix(path):
    voices, runs, end = [], {}, 0.0
    for ln in open(path):
        k, t, name, a, b, c = ln.split(); t, a, b, c = float(t), float(a), float(b), float(c)
        if k == 'v': voices.append((t, name, a, b, c))
        elif k == 'm': runs.setdefault(name, []).append((t, a, b, c))
        else: end = t
    out = np.zeros((secs(end), 2))
    for t, name, vol, pitch, p in voices:
        x = clip(name); x = x if x.ndim == 1 else x.mean(1); n = int(len(x) / pitch); y = np.interp(np.arange(n) * pitch, np.arange(len(x)), x) * vol; a = (p + 1) * np.pi / 4; add(out, np.stack([y * np.cos(a), y * np.sin(a)], 1), int(t * SR))
    for name, rows in runs.items():
        x = two(clip(name))
        for track in follow(rows):
            r = np.array(track); n0, n1 = int(r[0, 0] * SR), int(r[-1, 0] * SR); t = np.arange(n0, n1) / SR
            if len(t): at = np.interp(t, r[:, 0], r[:, 2]) * SR; i = np.clip(at.astype(int), 0, len(x) - 2); f = (at - i)[:, None]; add(out, (x[i] * (1 - f) + x[i + 1] * f) * np.interp(t, r[:, 0], r[:, 1])[:, None], n0)
    return out


def follow(rows):
    """Splits one file's rows (time, volume, seconds into the file, pitch) into unbroken readings: a pass and its successor overlap for a while."""
    open_, done = [], []
    for row in rows:
        mine = next((k for k in open_ if row[0] > k[-1][0] and abs(k[-1][2] + (row[0] - k[-1][0]) * row[3] - row[2]) < .05), None)
        if mine: mine.append(row)
        else: open_.append([row])
        done += [k for k in open_ if row[0] - k[-1][0] > .2]; open_ = [k for k in open_ if row[0] - k[-1][0] <= .2]
    return done + open_


if __name__ == '__main__':
    d = Path(sys.argv[1]); lists = sorted(d.glob('sound_*.txt'), key=lambda p: int(p.stem.split('_')[1])); films = sorted((p for p in d.glob('*.mp4')), key=lambda p: p.stat().st_mtime)
    for i, p in enumerate(lists):
        x = mix(p); wav = p.with_suffix('.wav'); print(p.stem, f'{len(x) / SR:.1f}s  {lufs(x):.1f} LUFS  peak {true_peak(x):.1f}'); save_wav(wav, np.clip(x, -1, 1))
        if len(films) == len(lists):
            tmp = films[i].with_suffix('.tmp.mp4'); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', str(films[i]), '-i', str(wav), '-map', '0:v', '-map', '1:a', '-c:v', 'copy', '-c:a', 'aac', '-b:a', '192k', '-shortest', str(tmp)], check=True); tmp.replace(films[i]); print('  added to', films[i].name)
