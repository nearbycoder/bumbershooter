# Art contract

Look: **a rainy storybook in gouache**. Chunky, rounded, slightly wonky shapes; soft bevels; big readable silhouettes; warm
light on wet things. Not flat-shaded low-poly facets (that is the reference game's look, we do not want it): smooth
shading with deliberate creases, painted vertex colours with gentle gradients (darker and cooler at the base, warmer and
lighter on top), small hand-made details (patches, stitches, rivets, chipped paint as vertex colour or little geometry).

Blender 4.5, scripted (`blender -b -P art/<file>.py`), deterministic. Output FBX to `game/Assets/Resources/Models/<name>.fbx`.
Conventions: DESIGN.md (vertex colours, key colours, AO in alpha, axes: front is **-Y**, up +Z, metres, origin at ground contact).
Bake AO into vertex alpha (Blender's AO bake or ray-cast in Python). Apply all transforms and modifiers.
Names below are exact. `a/b/c` after a colon are separate child objects whose origins sit at the joint they turn on.

## Cast (art/cast_*.py)

| File | What | Budget (tris) |
|---|---|---|
| `frog` | A round, smug, very huggable frog ~0.55 m tall sitting, wide mouth, big high-set eyes. Key A = skin, Key B = belly, Key C = spots/back pattern. Objects: `body`, `eyeL`,`eyeR` (white+pupil, pupils may look around by rotating), `lidL`,`lidR` (key A, rotate to blink), `thighL`,`thighR`,`shinL`,`shinR`,`footL`,`footR` (chain parented for the hop), `armL`,`armR`, `jaw` (opens for the tongue), `back` (empty at the middle of the back where brollies stack), `head` (empty at the top of the head for hats) | 3500 |
| `frog_far` | Same frog in one sitting-leap pose, one mesh | 350 |
| `hat_0`..`hat_11` | One per frog, origin at the point that sits on `head`: 0 none (tiny leaf), 1 yellow sou'wester, 2 snail shell worn as a beret, 3 bobble hat, 4 teacup, 5 tiny top hat, 6 daisy crown, 7 aviator goggles, 8 upturned wellington boot, 9 newspaper boat hat, 10 crumpet with butter, 11 little brass crown | 600 each |
| `mate_0`..`mate_4` | Friends in rainwear, ~1.1–1.6 m, very different silhouettes, dot eyes, rosy cheeks. 0 **Dot**, small girl drowned in a yellow mac and huge sou'wester. 1 **Barnaby**, tall thin postman, navy cape, satchel of letters. 2 **Mrs Plum**, round baker, plum coat, rolling pin in her belt, headscarf. 3 **Ozzie**, young chimney sweep, patched coat, top hat, brush on his back. 4 **The Captain**, broad old sailor, cream sou'wester, huge white moustache, oilskin. Objects: `body`, `head`, `arms` (both arms in a two-handed launcher hold, turns at the shoulders to aim), `launcher` child of `arms`. Skin tones vary | 3500 |
| `perch_0`..`perch_4` | What each stands on in the shallows, top at 0.55 m: barrel, stack of crates, upturned tin bath, step ladder + chimney pot, ship's bollard with rope | 700 |
| `wellington` | Your launcher, first-person hero model ~0.75 m long, pointing to -Y: polished wooden stock, brass flared blunderbuss bell big enough for a boot, hand crank with a wooden knob, copper spring coils, a little pressure dial, stitched leather strap, boot-shaped maker's plate. Objects: `body`, `crank`, `bell`, `bootL`,`bootR` (the two loaded boots peeking out), `dialhand`, `grip` (empty for the rear hand), `fore` (empty, front hand) | 9000 |
| `hand` | Right forearm and mitten-gloved hand in a mustard raincoat sleeve, gripping pose. Mirrored in code for the left | 1200 |
| `boot` | Wellington boot, ~0.34 m, origin at its centre of mass, toe to -Y. Key A = rubber, Key B = sole/trim | 450 |
| `boot_far` | | 60 |
| `stand` | The Stand: an ornate, oversized umbrella stand 1.15 m tall, ~1 m wide: verdigris brass and enamel, clawed frog feet, embossed raindrops, a drip tray, arched post at the back carrying the flap counter and a shiny brass bell. Objects: `body`, `bell` (swings), `clapper`, `board` (dark enamel counter plate 1.5 x 0.42 m at 2.05 m high facing -Y, frame with two lamps; code puts digits on it), `mouth` (empty, centre of the opening) | 6000 |
| `wireless` | Nan's wind-up wireless for the calls, ~0.3 m: rounded walnut and cream bakelite, big dial, cloth speaker grille, wind-up key, bent aerial. Objects: `body`, `dial`, `key`, `aerial` | 2500 |
| `button_0`..`button_3` | Coat buttons (the money), 0.09 m: two-hole, four-hole, toggle, anchor. Key A = colour | 120 |
| `vane` | A weathervane, one per kind of brolly you have attracted: crooked pole ~3.2 m with a little N/E/S/W cross, and a turning top with a fat arrow, a tail fin and a small umbrella finial. Objects: `body`, `arrow` (spins round Z, origin on the pole). Key A = the kind's colour (finial, fin) | 500 |
| `lilypad` | Pad a frog sits on, 1.1 m wide, with a notch and a small flower. | 300 |
| `nan` | Nan, for the ending: small, upright, cardigan, slippers, white bun, glasses on a chain. `body`,`head`,`armR` | 3500 |
| `you`, `nanarm` | the ending again, both from `art/cast_you.py`: you, small and mustard, odd wellies, right arm straight up for the umbrella, `body`,`head`,`armR`,`armL`,`legR`,`legL`; and an arm for Nan that does reach her brow, `armS` | 2500 |

## Places (art/place_*.py)

Every prop stands in ~0.35 m of water, so model ~0.5 m below z=0. Night/dusk places need window panes as a separate
object named `glow*` (code makes those emissive). Anything that swings or turns is a separate object: `sails`, `vane`,
`lamp`, `sock`, `cloth*`.

**Soggy Bottom**: `windmill` (with `sails`, ~14 m), `bridge` (low stone, 3 arches, 16 m), `willow_0..1`, `oak_drowned`, `alder_0..2`
(small round trees), `punt`, `gate` (five-bar, half under), `signpost` (crooked, arms), `haystack`, `cottage_far`, `stile`,
`scarecrow` (wearing a wet coat), `cow_island` (a tiny grass mound with one unimpressed cow), `rushes_0..2`, `reeds_0..2`, `cattail`, `lily_patch`, `stone_0..2`, `hill_far_0..1`.

**Chimney Row**: `roof_0..4` (terrace roofs and upper storeys rising out of the flood, different pitches, dormers, `glow*` windows),
`chimney_0..3` (stacks with pots, some smoking), `townhall` (clock tower, `clockhand*`, ~16 m), `lamppost` (with `glow`),
`washing_0..1` (line between poles with `cloth*`), `bunting` (6 m swag, `cloth*`), `phonebox_top` (just the top, our own design, teal), `bus_top`
(double-decker roof breaking the water, mustard), `postbox_top`, `boat_row`, `bathtub`, `weathercock` (`vane`), `pigeon`, `sign_0..2` (shop signs: boot, teapot, fish), `roofs_far` (a 60 m skyline strip).

**Gale Point**: `pier` (crooked, 40 m, with a little tea-room at the end, `glow*`), `hut_0..3` (striped beach huts on stilts), `windsock` (`sock`, 5 m), `windbreak`
(striped `cloth`), `ferry` (stranded, tilted, ~22 m, `glow*` portholes), `buoy` (with `lamp`), `groyne`, `rock_0..2`, `cliff_0..1` (far, 40 m), `deckchair` (`cloth`), `icecream_kiosk`,
`anchor`, `rope_posts`, `seagull` (hunched, furious), `mast`.

**The Eye**: `cloud_0..4` (plump sculpted cloud lumps 3–14 m, smooth, vertex colours white on top to lilac beneath), `door` (a free-standing front door,
ajar), `stairs` (a flight to nowhere), `lamppost` again, `bath_floating`, `clock_floating` (grandfather clock), `piano`, `bed` (brass bed with quilt `cloth`), `bicycle`, `island_0..1` (torn-up chunk of lawn with fence and letterbox), `teatable`.

**Ending**: `mizzle` (the town as one diorama ~40 m across for the final shot: crooked terraces, church, shops, Nan's house at the front with a red door and steps, gardens, trees,
on a torn-off saucer of earth with roots and dangling pipes; `glow*` windows, `nansdoor` hinged) ≤ 45 000 tris; `mizzle_anchor_*` empties (40+) on roofs and chimneys where strings attach.

Budgets: hero props 1500–5000, clutter 100–800, repeated plants ≤ 120 (they are instanced by the hundred, single mesh each).
