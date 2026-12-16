"""One Red Dot: the tune Nan hums, and everything built on it. Pure data, no sound in here.

The first two notes are the `red` figure, a child's "coo-ee": a fifth up, landing on the ninth, which never quite gets home.
Every place sings it that way. Only at the very end of the finale does the second note climb one step further, to the third.

Notation. Lines: note:beats, r = rest, | = bar line. Chords: name or name:beats, a bar is shared evenly when no beats are given."""

# ---------------------------------------------------------------- the tune, in C, as it is hummed over the washing up

A = "G4:1 D5:2 C5:1 | A4:3 G4:1 | A4:1 E5:2 D5:1 | B4:3 G4:1 | C5:1 G5:2 F5:1 | E5:2 D5:1 C5:1 | A4:1 D5:1 C5:1 B4:1 | C5:3 r:1"
B = "E5:1.5 F5:.5 E5:1 C5:1 | G4:3 C5:1 | D5:1.5 E5:.5 D5:1 A4:1 | C5:3 E5:1 | A5:2 G5:1 F5:1 | D5:1.5 C5:.5 Ab4:2 | G4:1 C5:1 E5:2 | D5:3 r:1"
A_CHORDS = "Cadd9 | Fmaj9 | Am7 | Em7 | Fmaj9 | Em7 Am7 | Dm9 G9sus:1 G7:1 | "
OPEN, HOME = "Abmaj7 G9sus", "Fm6/C Cadd9"           # the two tender surprises: a door to somewhere else, and a sigh on the step
B_CHORDS = "Fmaj7 | C/E | Dm9 | Am7/C | Fmaj9 | Fm6 | C/G | G9sus:3 G7:1"

# ---------------------------------------------------------------- 1. Soggy Bottom: 92, four in a bar, A B A

BOTTOM = dict(
    bpm=92, beats=4, bars=24, tonic='C',
    chords=f"{A_CHORDS}{OPEN} | {B_CHORDS} | {A_CHORDS}{HOME}",
    tune=f"{A} | {B} | {A}",
    kalimba="""G4:1 D5:3 | r:2 C5:.5 D5:.5 G4:1 | A4:1 E5:3 | r:2 G4:.5 A4:.5 D5:1 | C5:1 G5:3 | r:4 | r:4 | r:1 G4:.5 C5:.5 D5:.5 E5:.5 G5:1 |
               r:4 | E5:.5 D5:.5 C5:1 G4:2 | r:4 | r:2 C5:.5 D5:.5 E5:1 | r:4 | r:2 D5:1 C5:1 | r:4 | r:1 G4:.5 A4:.5 B4:.5 D5:.5 G5:1 |
               G4:1 D5:3 | r:2 C5:.5 D5:.5 G4:1 | A4:1 E5:3 | r:2 G4:.5 A4:.5 B4:1 | C5:1 G5:3 | r:2 E5:.5 D5:.5 C5:1 | r:4 | r:2 G4:.5 D5:1.5""",
    bass="""C2:2.5 G2:1.5 | F2:3 C3:1 | A1:2.5 E2:1 G2:.5 | E2:3 D2:1 | F2:2.5 C3:1.5 | E2:2 A2:2 | D2:2 G2:2 | Ab2:2 G2:2 |
            F2:3 F2:1 | E2:3 C2:1 | D2:3 A2:1 | C2:2 E2:1 G2:1 | F2:3 C3:1 | F2:2 Ab2:2 | G2:3 E2:1 | G2:2 D2:1 G2:1 |
            C2:2.5 G2:1.5 | F2:3 C3:1 | A1:2.5 E2:1 G2:.5 | E2:3 D2:1 | F2:2.5 C3:1.5 | E2:2 A2:2 | D2:2 G2:2 | C2:3 G2:1""",
    counter="""r:2 E4:1 G4:1 | r:1 C4:1 A4:1 C5:1 | C4:1 E4:1 G4:1 E4:1 | r:1 G4:1 B4:1 D5:1 | A3:1 C4:1 G4:1 A4:1 | G4:1 E4:1 C4:1 E4:1 | F4:1 A4:1 G4:1 F4:1 | Eb4:1 Ab4:1 G4:1 D4:1 |
               A4:4 | G4:4 | F4:2 A4:2 | E4:4 | F4:2 C5:2 | F4:2 D4:2 | E4:2 G4:2 | C4:2 B3:2 |
               r:2 E4:1 G4:1 | r:1 C4:1 A4:1 C5:1 | C4:1 E4:1 G4:1 E4:1 | r:1 G4:1 B4:1 D5:1 | A3:1 C4:1 G4:1 A4:1 | G4:1 E4:1 C4:1 E4:1 | F4:1 A4:1 G4:1 F4:1 | Ab4:2 G4:2""",
    descant="r:1 E5:1 G5:2 | r:1 C6:.5 A5:.5 G5:2 | r:1 C6:2 A5:1 | r:1 G5:1 B5:1 D6:1 | r:1 C6:2 A5:1 | G5:2 E5:2 | F5:2 F5:1 D5:1 | Ab5:1 F5:1 G5:2",
    glock="r:2 G6:1 E6:1 | r:4 | r:4 | r:2 B5:1 D6:1 | r:4 | r:4 | r:4 | r:2 D6:.5 G6:1.5")

# ---------------------------------------------------------------- 2. Chimney Row: 100, swung, thirty-two bars, A A B A, trombone on a roof

_ra = "C4:1 G4:2 F4:1 | D4:2.5 E4:.5 D4:.5 C4:.5 | D4:1 A4:2 G4:1 | E4:3 C4:1 | F4:1 C5:2 Bb4:1 | A4:1.5 G4:.5 F4:2 | D4:1 G4:1 F4:1 E4:1 | F4:3 r:1"
_rb = "A4:1.5 Bb4:.5 A4:1 F4:1 | C4:3 F4:1 | G4:1.5 A4:.5 G4:1 D4:1 | F4:3 A4:1 | D5:2 C5:1 Bb4:1 | G4:1.5 F4:.5 Db4:2 | C4:1 F4:1 A4:2 | G4:3 r:1"
_rc = "F69 | Bbmaj9 | Dm9 | Am7 | Gm9 | Am7 Dm9 | Gm9 C13 | "
ROW = dict(
    bpm=100, beats=4, bars=32, tonic='F', swing=.62,
    chords=f"{_rc}F69:2 Dbmaj7:1 C9sus:1 | {_rc}F69 F7 | Bbmaj7 | F/A | Gm9 | Dm7 | Bbmaj7 | Bbm6 | F/C | C9sus C7b9 | {_rc}F69:2 Dbmaj7:1 C9sus:1",
    first=_ra, bridge=_rb, again=_ra,
    figure="r:4 | r:2 C5:.5 D5:.5 F5:1 | r:4 | r:1 C5:1 G5:2 | r:4 | r:4 | r:4 | r:1 C5:.5 F5:.5 G5:2",
    answer="r:3 C5:.5 D5:.5 | F5:2 D5:.5 C5:1.5 | r:3 D5:.5 E5:.5 | G5:1.5 E5:.5 C5:2 | r:2 D5:.5 F5:1.5 | E5:1 D5:1 A4:2 | Bb4:2 D5:1 Bb4:1 | A4:1 C5:.5 D5:.5 F5:2",
    under="F3:2 D3:2 | C3:4 | Bb2:2 D3:2 | A2:2 C3:2 | F3:2 D3:2 | Db3:4 | C3:2 F3:2 | Bb3:4",
    glock="F6:.5 C6:.5 D6:1 r:2 | r:4 | r:4 | r:2 C6:.5 G6:1.5 | r:4 | r:4 | r:4 | r:1 A5:.5 C6:.5 G6:2")

# ---------------------------------------------------------------- 3. Gale Point: six eighths in a bar, 116 to the dotted crotchet, D minor

_ga = "A4:1 E5:2 D5:3 | C5:2 D5:1 C5:2 G4:1 | Bb4:1 F5:2 D5:3 | C5:2 A4:1 C5:3 | D5:1 A5:2 G5:3 | F5:2 E5:1 D5:2 C5:1 | A4:2 D5:1 E5:2 C#5:1 | D5:5 r:1"
_gb = "C5:3 F5:3 | D5:2 F5:1 G5:3 | A5:3 G5:2 F5:1 | G5:5 E5:1 | F5:3 A5:3 | G5:2 F5:1 D5:3 | Bb4:1 D5:1 G5:1 F5:2 E5:1 | D5:5 r:1"
_gc = "A5:3 r:3 | r:1 A5:1 G5:1 F5:3 | D5:3 r:3 | r:1 D5:1 E5:1 F5:3 | G5:3 r:3 | r:1 Bb5:1 A5:1 G5:3 | E5:3 D5:3 | C#5:5 r:1"
_gac = "Dm | C | Bb | F/A | Gm | Dm/F | A7sus A7 | Dm"; _gbc = "F | Bb | F/A | C | Dm | Bb | Gm A7 | Dm"; _gcc = "Dm | Dm | Bbmaj7/D | Bbmaj7/D | Gm6/D | Gm6/D | A7sus | A7"
GALE = dict(
    bpm=348, beats=6, bars=64, tonic='Dm', air=6.5, order="AABACABA",            # bpm counts eighths
    chords=" | ".join({'A': _gac, 'B': _gbc, 'C': _gcc}[x] for x in "AABACABA"), tune=dict(A=_ga, B=_gb, C=_gc),
    descant=dict(A="r:6 | E5:2 F5:1 E5:3 | r:6 | F5:1 G5:1 A5:1 C6:3 | r:6 | A5:2 G5:1 F5:2 A5:1 | E5:2 F5:1 G5:2 E5:1 | F5:1 E5:1 D5:1 A5:3",
                 B="A5:3 C6:3 | Bb5:2 A5:1 D6:3 | C6:3 C6:2 A5:1 | E6:5 C6:1 | D6:3 F6:3 | D6:2 C6:1 Bb5:3 | G5:1 Bb5:1 D6:1 C#6:3 | D6:5 r:1"),
    figure="A4:1 E5:5 | r:6 | r:6 | r:6 | D5:1 A5:5 | r:6 | r:6 | r:3 A4:1 E5:2",
    horn="F3:3 A3:3 | Bb3:6 | C4:3 A3:3 | G3:6 | A3:3 D4:3 | D4:3 Bb3:3 | G3:3 A3:3 | D3:5 r:1")

# ---------------------------------------------------------------- 4. The Eye: 108, G major, long light, A B A A

_ea = "D5:1 A5:2 G5:1 | E5:3 D5:1 | E5:1 B5:2 A5:1 | F#5:3 D5:1 | G5:1 D6:2 C6:1 | B5:2 A5:1 G5:1 | E5:1 A5:1 G5:1 F#5:1 | G5:3 r:1"
_eb = "B5:1.5 C6:.5 B5:1 G5:1 | D5:3 G5:1 | A5:1.5 B5:.5 A5:1 E5:1 | G5:3 B5:1 | E6:2 D6:1 C6:1 | A5:1.5 G5:.5 Eb5:2 | D5:1 G5:1 B5:2 | A5:3 r:1"
_ec = "Gadd9 | Cmaj9 | Em9 | Bm7 | Cmaj9 | Bm7 Em9 | Am9 D9sus:1 D7:1 | "
EYE = dict(
    bpm=108, beats=4, bars=32, tonic='G', air=5,
    chords=f"{_ec}Ebmaj7 D9sus | Cmaj7 | G/B | Am9 | Em7 | Cmaj9 | Cm6 | G/D | D9sus:3 D7:1 | Gadd9/D | Cmaj9/D | Em9/D | Bm7/D | Cmaj9/D | Bm7/D Em9/D | Am9/D D9sus:1 D7:1 | Ebmaj7 D9sus | {_ec}Cm6/G Gadd9",
    tune=dict(A=_ea, B=_eb),
    box="D6:1 A6:3 | r:4 | E6:1 B6:3 | r:4 | G6:1 D7:3 | r:4 | r:4 | r:2 D6:.5 A6:1.5",
    counter="B4:2 D5:2 | G4:2 B4:2 | G4:2 B4:1 C5:1 | A4:2 F#4:2 | E4:2 G4:2 | F#4:2 G4:1 B4:1 | C5:2 C5:1 A4:1 | Bb4:2 A4:2",
    home="Eb5:2 D5:2",
    bcounter="E4:2 G4:2 | G4:2 B4:2 | C5:2 A4:2 | B4:2 G4:2 | G4:2 E5:2 | Eb5:2 C5:2 | B4:2 D5:2 | C5:2 C5:1 A4:1")

# ---------------------------------------------------------------- title, last note

TITLE = dict(bpm=84, beats=4, bars=16, tonic='C', air=5, chords=f"{A_CHORDS}{OPEN} | {B_CHORDS}", tune=f"{A} | {B}",
             bass="C3:4 | F2:4 | A2:4 | E2:4 | F2:4 | E2:2 A2:2 | D2:2 G2:2 | Ab2:2 G2:2 | F2:4 | E2:4 | D2:4 | C2:4 | F2:4 | F2:4 | G2:4 | G2:4")
LAST = dict(seconds=20, notes=(55, 67, 79))           # G: the note the tune starts on, waiting

# ---------------------------------------------------------------- finale. Each section: name, bpm, bars, how much the last bar slows down, chords. Keys: C, then E flat when the sun comes out

FINALE = [
    ('alone', 76, 4, 1.12, "Cadd9 | Fmaj9 | Am7 | Em7"),                                        # the Red One opens, one music box
    ('breath', 76, .75, 1, "C"),                                                              # nothing at all
    ('erupt', 98, 14, 1, f"{A_CHORDS}Abmaj7 G9sus | Fmaj7 | C/E | Dm9 | Am7/C | Fmaj9 | Fm6"),   # everyone, all at once
    ('cloud', 94, 4, 1.22, "C/G | Cm7/G | Abmaj7/Bb | Bb9sus Bb7"),                             # grey, grey, white
    ('sun', 90, 8, 1.18, "Ebadd9 | Abmaj9 | Cm9 | Gm7 | Abmaj9 | Gm7 Cm9 | Fm9 Bb9sus:1 Bb7:1 | Cbmaj7 Bb9sus"),
    ('door', 80, 4, 1.25, "Abmaj9 | Abm6 | Eb/Bb | Bb9sus"),                                    # a red front door
    ('there', 72, 4, 1.35, "Ebadd9 | Abmaj9/Eb | Ebadd9 | Ebadd9"),                             # Oh. There you are.
]
SUN = "Bb4:1 F5:2 Eb5:1 | C5:3 Bb4:1 | C5:1 G5:2 F5:1 | D5:3 Bb4:1 | Eb5:1 Bb5:2 Ab5:1 | G5:2 F5:1 Eb5:1 | C5:1 F5:1 Eb5:1 D5:1 | Eb5:4"
SUN_BONE = "G3:2 Bb3:1 C4:1 | Ab3:1 C4:1 Eb4:2 | Eb4:1 D4:1 C4:1 G3:1 | Bb3:1 D4:1 F4:2 | Eb4:2 C4:1 Eb4:1 | D4:1 Bb3:1 G3:1 C4:1 | Ab3:1 C4:1 Bb3:2 | Cb4:2 Bb3:2"
SUN_HIGH = "r:1 Bb5:1 Eb6:2 | r:1 G5:.5 Ab5:.5 Eb6:2 | r:1 G5:1 Eb6:1 D6:1 | r:1 F5:.5 G5:.5 D6:2 | r:1 C6:1 Eb6:2 | D6:1 Bb5:1 C6:1 G5:1 | Ab5:2 Ab5:2 | Gb5:2 F5:2"
CLOUD = "G4:1 C5:1 E5:2 | Eb5:3 F5:1 | G5:2 F5:1 Eb5:1 | F5:4"
DOOR = "C5:1.5 Bb4:.5 Ab4:2 | Ab4:1 Cb5:1 Eb5:2 | Bb4:1 Eb5:1 G5:2 | F5:3 r:1"
THERE = "r:1 Bb5:1 F6:2 | r:4 | Bb5:1 G6:3 | r:4"

# ---------------------------------------------------------------- things that keep time. One string per bar, cycled: X loud, x normal, o soft

DRUMS = dict(
    bottom=dict(kick=["x.........o.....", "x.....o...x....."], brush=["....x.......x...", "....x.......x..o"] * 3 + ["....x.......x...", "....x.....o.x.xo"], swish=["x.......x......."], shaker=["o.x.X.x.o.x.X.x."],
                drip=["................", "..........x.....", "................", "......o.......x."]),
    row=dict(kick=["x..o..x..o..", "x..o..x..o.o"], ride=["x..X.xx..X.x"], hat=["...x.....x.."], swish=["x.....x....."], brush=["...........o", ".........x..", "...........o", "......o..x.o"]),
    gale=dict(stomp=["X..x..", "X..x..", "X..x..", "X..x.x"], bodhran=["x.oxo.", "x.oxox"], spoons=["o.xX.x", "o.xXox"] * 3 + ["o.xX.x", "oxxXxx"], tamb=["...x..", "...x..", "...x..", "...x.o"]),
    still=dict(bodhran=["x.....", "......", "x.....", "...o.."]),
    eye=dict(kick=["x.....x...x.....", "x.....x...x..o.."], brush=["....x.......x...", "....x.......x..o"] * 3 + ["....x.......x...", "....x..o..x.xoxx"], shaker=["xoxoXoxoxoxoXoxo"], tamb=["............x..."]),
    finale=dict(kick=["X.....x.X.......", "X.....x.X...x..."], brush=["....X.......X...", "....X.......X.xx"], stomp=["X.......X......."], shaker=["xoxoXoxoxoxoXoxo"], tamb=["....X.......X..."]))
UNDER = "E3:2 G3:2 | A3:3 C4:1 | C4:2 A3:2 | B3:2 G3:2 | A3:1 C4:2 A3:1 | G3:2 A3:1 E3:1 | F3:2 F3:2 | Eb3:2 F3:2 | A3:4 | G3:4 | F3:2 A3:2 | E3:4 | F3:2 C4:2 | D4:2 Ab3:2"          # horns under the first chorus
