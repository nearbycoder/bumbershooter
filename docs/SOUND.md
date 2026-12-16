# Sound contract

All original, synthesised with numpy scripts in `audio/`. No samples. Mono WAV 44.1 kHz for effects (peak about -3 dBFS, no clicks at the ends),
stereo OGG (ffmpeg libvorbis) for music and beds. Character: wet, rubbery, woody, brassy, toy-like. Never gunshots.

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
| `ring` | wireless buzzing for attention (loopable 1.2 s) |
| `radio_on`,`radio_off` | click + static |
| `radio_hiss` (loop) | faint carrier under Nan's voice |
| `voice_you_a..z`, `voice_nan_a..z` | 60–90 ms formant syllables, you: young and light, Nan: warm, low, a bit of radio. `Sfx.Mumble` picks by letter |
| `float_open`,`float_close` | your own brolly pops open / shuts |
| `wind_rise` (loop) | in an updraught or floating |
| `wade` x5 | footsteps in shallow water |
| `thunder_far` x3, `thunder_near` x2 | |
| `red` | the Red One passes: a small, lonely two-note music-box figure (its leitmotif, also in the music) |
| `last_hit` | the final boot: one perfect, slow, warm *thwap*, then a held glass note |
| `heart` | soft pop when petting |
| `rain_soft`,`rain_hard`,`rain_roof`,`wind_low`,`wind_high`,`marsh`,`harbour`,`eye_air` (loops, 12–20 s, seamless) | weather beds |

Music (`Resources/Audio/Music/`), all built on the same small tune (the *red* figure), British-seaside-in-the-rain warmth: kalimba, upright piano, pizzicato,
accordion/harmonium pad, double bass, brushed kit, glockenspiel, whistling. Each place has 4 stems of identical length (≈ 60–80 s loops) that can fade in and out by intensity:
`bottom_1..4` (92 bpm, gentle), `row_1..4` (100 bpm, dusk swing), `gale_1..4` (116 bpm, jaunty shanty in 6/8, stormy), `eye_1..4` (108 bpm, soaring, glowing). Stem 1 = pad + lead fragments,
2 = bass + chords, 3 = percussion, 4 = full melody + counter line. Plus `title` (the tune on music box and piano, 45 s loop), `last` (one held, breathing note, 20 s loop),
`finale` (90–110 s, through-composed: single music box, then every instrument joins, huge and tender, ends softly).
