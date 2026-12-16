# Sound contract

All original, synthesised with numpy scripts in `audio/`. No samples. Mono WAV 44.1 kHz for effects (peak about -3 dBFS, no clicks at the ends;
the long soft ones are OGG), stereo OGG (ffmpeg libvorbis) for music and beds. Character: wet, rubbery, woody, brassy, toy-like. Never gunshots.

`Sfx.At/Ui/Hold` ids. `xN` = number of variants (`id_0.wav` …).

| id | sound |
|---|---|
| `fire` x4 | the Wellington: spring *THOONK* + air *pahf* + a rubber wobble tail. Fat low end, short (0.35 s). The most heard sound in the game: satisfying, never tiring |
| `fire_mate` x3 | lighter, further away version |
| `crank` x3 | ratchet click-click-click 0.25 s, one turn |
| `load` x2 | boot squeaks into the bell: rubber *squeak-pop* |
| `ready` | tiny brass *ting*, loaded |
| `empty` | dry rubber *pff* |
| `hit` x5 | boot meets canopy: taut fabric *thwap* |
| `fwip` x5 | umbrella snapping shut: ribs ratchet + fabric *fwip-clack* |
| `thunk` x5 | spike into wet mud: *thup* with a small wobble of the shaft |
| `splash_s` x4, `splash_m` x3, `splash_l` x2 | water |
| `hop` x4 | frog leaves the water, soft rubber *boing* + drip |
| `land` x3 | frog lands, *plap* |
| `tongue` x3 | *thlip* |
| `ribbit` x5 | happy little croaks, musical (tuned around C major pentatonic) |
| `pet` x2 | contented purring croak 0.7 s |
| `zoom` x3 | a frog going absurdly fast past you: rising *zwip* |
| `sonic` x2 | soft sonic *thump* with a bubble, for silly speeds |
| `bank` x5 | brolly dropped into brass: *clonk* + ring (tuned notes, rise by pitch in code) |
| `flap` x3 | one flap of the counter turning |
| `bell` x2 | the Stand's bell, bright shop-bell ding with shimmer |
| `buttons` x4 | a handful of buttons pouring into a tin |
| `button` x4 | single button *tick* (tuned) |
| `buy` x2 | snap of a press stud + soft chime up |
| `buy_big` | new frog/friend/vane: the same, bigger, with a brass flourish |
| `refuse` | gentle damp *bonk* |
| `ui_open`,`ui_close` | canvas roll unrolls / rolls up |
| `ui_move` x3, `ui_click` x2 | cloth tick, stud click |
| `ceremony` | first of a kind: canopy bloom + 1.6 s sparkling rising chord |
| `sticker` | sticker earned: paper peel + pop + two notes |
| `place` | arriving: 2.5 s wind swell into a warm chord |
| `ring` (loop) | wireless buzzing for attention, every 2 s |
| `radio_on`,`radio_off` | click + static |
| `radio_hiss` (loop) | faint carrier under Nan's voice |
| `voice_you_a..z`, `voice_nan_a..z` | 60–90 ms formant syllables, you: young and light, Nan: warm, low, a bit of radio. `Sfx.Mumble` picks by letter |
| `float_open`,`float_close` | your own brolly pops open / shuts |
| `wind_rise` (loop) | in an updraught or floating |
| `wade` x5 | footsteps in shallow water |
| `thunder_far` x3, `thunder_near` x2 | |
| `curlew` x2, `pigeon` x2, `gull` x3, `clock` | somebody else out there: Music plays them now and then, far away, in the place they belong to |
| `red` (one-shot, or held: every 6 s) | the Red One passes: a small, lonely two-note music-box figure (its leitmotif, also in the music) |
| `last_hit` | the final boot: one perfect, slow, warm *thwap*, then a held glass note |
| `heart` | soft pop when petting |
| `rain_soft`,`rain_hard`,`rain_roof`,`wind_low`,`wind_high`,`marsh`,`harbour`,`eye_air` (loops, 12–20 s, seamless) | weather beds |

## Music

All built on one small tune. Its first two notes are the *red* figure: a rising fifth that lands on the ninth, so it is always on its way somewhere and
never arrives. It arrives once in the whole game, at the very end. British seaside in the rain: kalimba, upright piano, pizzicato, ukulele, harmonium,
double bass, brushed kit, glockenspiel, whistling, a trombone on a roof.

Each place has four stems of the same length that come and go with the size of the sky. Stem 1 = pad and lead fragments, 2 = bass and chords, 3 = percussion,
4 = the whole melody and its counter line.

| piece | key | feel | loop |
|---|---|---|---|
| `bottom_1..4` | C | 92 bpm, gentle | 24 bars, 62.61 s |
| `row_1..4` | F | 100 bpm, dusk swing | 32 bars, 76.80 s |
| `gale_1..4` | D minor | 116 bpm in 6/8, a jaunty shanty in a storm | 64 bars, 66.21 s |
| `eye_1..4` | G | 108 bpm, soaring, glowing | 32 bars, 71.11 s |
| `title` | C | 84 bpm, music box and piano | 16 bars, 45.71 s |
| `last` | G | one held, breathing note | 20 s |
| `finale` | C, then E flat | see below | once, 109.5 s |

Music follows the game by itself: title, place, sky, shop, weather, and the held note at 999,999. The story only has to call `Music.Hush(seconds)` (optional,
for another fade time) and `Music.PlayFinale()`.

### The finale, for whoever cuts pictures to it

`Music.FinaleTime` is the second you are hearing (-1 when it is not playing; it follows the game clock in frame-locked films). The moments are constants in `Music`.

| `FinaleTime` | constant | bars | what the band does | what it was written for |
|---|---|---|---|---|
| 0.0 | | 4 bars, 76 bpm: 0.0 3.2 6.4 9.5 | one music box, rain held back | the Red One opens |
| 13.0 | `FinaleBreath` | | nothing at all, and the weather stops too | one breath |
| 15.4 | `FinaleErupt` | 14 bars, 98 bpm, one every 2.45 s | everybody at once, in C | the Stand erupts, the town rises |
| 49.7 | `FinaleCloud` | 4 bars, 94 bpm: 49.7 52.3 54.8 57.4 | drums leave, strings climb over a timpani roll, harp and cymbal from 57 | grey, grey, white |
| 60.5 | `FinaleSun` | 8 bars, 90 bpm, one every 2.67 s | up to E flat, the trombone has the second tune | out into sunlight |
| 82.3 | `FinaleDoor` | 4 bars, 80 bpm: 82.3 85.3 88.3 91.3 | everyone has gone but a piano and somebody whistling | a red front door |
| 95.0 | `FinaleThere` | 4 bars, 72 bpm: 95.0 98.4 101.7 105.0 | music box again: the red figure at 95.9, a bar of nothing | *There* you are |
| 102.5 | `FinaleHome` | | the figure once more, and this time it gets home | hold on the two of them |
| 109.5 | `FinaleEnd` | | last note has gone | credits; 8 s later the sunny Eye plays with everyone in |

Nan's line fits best from 98.4 (the empty bar) and must be over by 101.7.

## How it is put together

- **Where things are.** Effects in `Resources/Audio/Sfx/<id>_0..`, music in `Resources/Audio/Music/`, weather beds in `Resources/Audio/Music/Beds/`.
- **Loops carry their own seam.** Browsers pad compressed audio, so nothing long relies on `AudioSource.loop`. Music files are the loop plus 4 s of ring-out after
  a 0.04 s pre-roll, and `Music` schedules the next pass on the audio clock over the tail of the last. Beds, `wind_rise` and `radio_hiss` end in one second that
  overlaps their own start at equal power (`Loop.cs`). Only `ring` and `red` are plain exact loops, and those are WAV.
- **Calling effects.** `Sfx.At(id, pos, volume, pitch)`, `Sfx.Ui`, `Sfx.Hold` every frame for loops. Call as often as things happen: requests are collected for the frame,
  many of one id become one to three louder, spread-out voices, an id heard all the time steps back by itself, and a soft limiter keeps 3000 hits a second only a few dB above five.
  Levels live in one table at the top of `Sfx.cs`; a caller's volume is for "this one is smaller", not for the mix.
- **In tune.** `bank`, `button`, `bell` and `ribbit` are tuned to C pentatonic, which fits every place. `Sfx.Note(step)` gives the pitch for the n-th step up. `bank` climbs by itself
  when pitch is left at 1, any other pitch is moved to the nearest note in key, and past the seventh step it wanders like a wind chime instead of hammering the top note.
- **Nan.** `Sfx.Mumble(who, letter)` for every letter that appears. It skips what a mouth could not say.
- **Films with sound.** Captures are frame-locked, sound cards are not. Put `do=Dev.AudioDev.Rec` before and `do=Dev.AudioDev.Cut` after a `film=`, then run
  `.venv/bin/python audio/film.py OUTDIR`: it rebuilds the mix sample for sample from the list the game wrote and puts it into the mp4.
  `-bs-live place,seconds[,finale]` records what the sound engine itself mixes, to prove schedules and levels.
- **Making it again.** `.venv/bin/python audio/sfx.py [id ...]`, `audio/music.py [piece ...]` (minutes), `audio/beds.py [id ...]`, then `audio/look.py docs`.
  `audio/look.py sheet|long|table|variants` draws spectrograms and measures. The score itself, as text, is `audio/score.py`.

## Measurements

Written by `.venv/bin/python audio/look.py docs`. Peak is true peak in dBFS, the highest of the takes. Loudness of effects is the loudest 100 ms, K-weighted;
of music and beds BS.1770 integrated LUFS. "Small" is the same loudest 100 ms with everything under 400 Hz gone, which is what a telephone plays.

199 files. Sources: effects 7.6 MB, music 13.6 MB, beds 1.7 MB (Unity encodes them again, see above).

All four stems together: `bottom` -16.0 LUFS, peak -2.1; `row` -16.0 LUFS, peak -1.7; `gale` -16.1 LUFS, peak -1.2; `eye` -16.0 LUFS, peak -2.1.

| effect | s | peak | loudness | small |
|---|---|---|---|---|
| `bank` x5 | 0.68 | -3.0 | -16.3 | -17.8 |
| `bell` x2 | 1.49 | -3.0 | -13.0 | -13.0 |
| `button` x4 | 0.12 | -3.0 | -21.7 | -21.7 |
| `buttons` x4 | 0.92 | -3.0 | -15.9 | -16.1 |
| `buy` x2 | 0.98 | -3.0 | -18.0 | -18.0 |
| `buy_big` | 2.06 | -3.0 | -16.4 | -17.2 |
| `ceremony` | 2.59 | -3.0 | -12.5 | -12.6 |
| `clock` | 5.93 | -2.9 | -12.5 | -29.4 |
| `crank` x3 | 0.36 | -3.0 | -21.0 | -23.0 |
| `curlew` x2 | 3.27 | -3.0 | -9.8 | -9.8 |
| `empty` | 0.28 | -3.0 | -13.4 | -14.5 |
| `fire` x4 | 0.34 | -3.0 | -14.2 | -20.2 |
| `fire_mate` x3 | 0.26 | -3.0 | -14.7 | -19.7 |
| `flap` x3 | 0.12 | -3.0 | -22.4 | -22.8 |
| `float_close` | 0.41 | -3.0 | -19.2 | -22.6 |
| `float_open` | 0.69 | -3.0 | -16.4 | -20.6 |
| `fwip` x5 | 0.29 | -3.0 | -19.3 | -21.1 |
| `gull` x3 | 2.95 | -3.0 | -12.1 | -12.2 |
| `heart` | 0.43 | -3.0 | -17.2 | -20.2 |
| `hit` x5 | 0.23 | -3.0 | -17.6 | -22.1 |
| `hop` x4 | 0.29 | -3.0 | -13.9 | -21.0 |
| `land` x3 | 0.21 | -3.0 | -18.7 | -22.1 |
| `last_hit` | 5.32 | -3.0 | -14.4 | -21.7 |
| `load` x2 | 0.30 | -3.0 | -17.6 | -21.5 |
| `pet` x2 | 0.83 | -3.0 | -17.4 | -21.7 |
| `pigeon` x2 | 2.97 | -3.0 | -10.1 | -12.9 |
| `place` | 5.20 | -3.0 | -12.5 | -13.0 |
| `radio_hiss` | 6.00 | -3.1 | -11.9 | -12.2 |
| `radio_off` | 0.19 | -3.0 | -22.5 | -25.1 |
| `radio_on` | 0.48 | -3.0 | -20.4 | -21.4 |
| `ready` | 0.70 | -3.0 | -9.3 | -9.3 |
| `red` | 6.00 | -3.0 | -9.8 | -9.8 |
| `refuse` | 0.22 | -3.0 | -18.0 | -25.4 |
| `ribbit` x5 | 0.43 | -3.0 | -10.9 | -13.8 |
| `ring` | 2.00 | -3.0 | -16.9 | -18.0 |
| `sonic` x2 | 0.75 | -3.0 | -12.4 | -19.6 |
| `splash_l` x2 | 1.47 | -3.0 | -13.1 | -18.0 |
| `splash_m` x3 | 0.45 | -3.0 | -13.9 | -17.9 |
| `splash_s` x4 | 0.21 | -3.0 | -15.2 | -15.3 |
| `sticker` | 1.16 | -3.0 | -14.0 | -14.0 |
| `thunder_far` x3 | 4.08 | -2.9 | -15.1 | -35.8 |
| `thunder_near` x2 | 4.06 | -2.9 | -15.3 | -26.0 |
| `thunk` x5 | 0.27 | -3.0 | -15.8 | -22.5 |
| `tongue` x3 | 0.29 | -3.0 | -12.8 | -14.1 |
| `ui_click` x2 | 0.14 | -3.0 | -23.0 | -24.2 |
| `ui_close` | 0.45 | -3.0 | -21.9 | -24.4 |
| `ui_move` x3 | 0.07 | -3.0 | -19.3 | -19.4 |
| `ui_open` | 0.54 | -3.0 | -16.0 | -23.2 |
| `voice_nan` x26 | 0.10 | -4.0 | -14.0 | -16.8 |
| `voice_you` x26 | 0.09 | -4.0 | -14.2 | -17.3 |
| `wade` x5 | 0.63 | -3.0 | -14.3 | -14.9 |
| `wind_rise` | 8.00 | -3.1 | -15.3 | -16.6 |
| `zoom` x3 | 0.45 | -3.0 | -10.9 | -10.9 |

| music and beds | s | peak | LUFS | small |
|---|---|---|---|---|
| `bottom_1` | 66.61 | -7.2 | -22.0 | -15.3 |
| `bottom_2` | 66.61 | -7.3 | -22.1 | -19.5 |
| `bottom_3` | 66.61 | -5.0 | -26.5 | -23.0 |
| `bottom_4` | 66.61 | -6.6 | -19.6 | -13.5 |
| `eye_1` | 75.11 | -10.2 | -23.0 | -17.1 |
| `eye_2` | 75.11 | -8.6 | -21.7 | -20.5 |
| `eye_3` | 75.11 | -8.1 | -27.6 | -24.2 |
| `eye_4` | 75.11 | -8.2 | -19.6 | -15.4 |
| `finale` | 117.50 | -1.1 | -15.1 | -9.9 |
| `gale_1` | 70.21 | -9.9 | -24.2 | -18.2 |
| `gale_2` | 70.21 | -5.7 | -21.3 | -17.4 |
| `gale_3` | 70.21 | -3.5 | -25.7 | -22.6 |
| `gale_4` | 70.21 | -6.5 | -19.4 | -13.4 |
| `last` | 24.00 | -16.0 | -23.0 | -19.0 |
| `row_1` | 80.80 | -7.4 | -23.4 | -15.0 |
| `row_2` | 80.80 | -5.4 | -21.8 | -17.4 |
| `row_3` | 80.80 | -7.3 | -26.9 | -24.3 |
| `row_4` | 80.80 | -7.2 | -19.3 | -14.2 |
| `title` | 49.71 | -3.2 | -16.0 | -9.2 |
| `eye_air` | 21.00 | -15.7 | -27.1 | -28.5 |
| `harbour` | 21.00 | -11.7 | -26.2 | -22.2 |
| `marsh` | 21.00 | -6.2 | -28.1 | -23.5 |
| `rain_hard` | 17.00 | -7.9 | -24.2 | -21.4 |
| `rain_roof` | 19.00 | -7.1 | -27.2 | -22.5 |
| `rain_soft` | 17.00 | -6.6 | -27.3 | -22.4 |
| `wind_high` | 17.00 | -17.6 | -28.2 | -26.5 |
| `wind_low` | 21.00 | -12.9 | -25.1 | -26.3 |
