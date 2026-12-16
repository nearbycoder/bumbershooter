# BUMBERSHOOTER: design and contracts

> It has rained on the town of Mizzle for eleven years. Last night the Great Gust took every umbrella in the world.
> You have a blunderbuss that fires wellington boots, and a frog. Go and get them back. All one million.

*(Bumbershoot: an old, silly word for an umbrella. A bumbershooter is you.)*

A first-person incremental. You stand in a flooded place and look up. Umbrellas blow across the sky. You fire boots at
them. A hit brolly snaps shut (**fwip**), drops point-first and sticks upright in the shallows (**thunk**). A frog hops
out, tongues it onto its back and brings it home. Brollies go in the Stand, the Stand pays out in **buttons**, buttons
buy a better everything. Within an hour a frog is moving faster than sound and you cannot see the sky.

## What we keep from the genre, and what is ours

The *feel of the progression* follows the short first-person hunting incrementals (the reference is *One Billion Ducks*
by Kukatoo, credited in the README): supply → shoot → fetch with a moving bottleneck, four places, upgrades that reset
and come back faster in each place, helpers who carry over, calls from someone who loves you, a number that gets silly.

Everything else is original: the world, the fiction, umbrellas, boots, frogs, the crew, the wind/vane idea, floating on
your own brolly, updraughts, the Red One, the ending, all art, code, words, sound and music. No guns, no hunting, nothing
gets hurt. Never use ducks, dogs, shotguns, coolers, decoys, phones or trucks.

## Tone and UI rules

* Cosy, dry, very British, slightly absurd. Warm light against wet weather. Saturated umbrellas against soft skies.
* **Visual first.** Icons, pips, meters, motion and sound at the event. Almost no sentences during play. Story only in
  the wireless calls (short bubbles). No tutorial walls: one small glyph prompt at a time.
* Every action answers within a frame: sound + motion + particles. Escalation must be *seen* and *heard*.

## The loop

| Step | Player sees | System |
|---|---|---|
| Supply | Brollies on the wind, one weathervane per kind | `rate` per kind, ×1.5 a level, up to ×2 from your second wind |
| Shoot | Boots arc out, smack, *fwip*, *thunk* | `burst` radius, `boots` per shot, `crank` reload |
| Fetch | Frogs hop, tongue, stack, hop home | `hop` m/s, `stack` capacity, `knack` banks by itself |
| Bank | Stand fills, flap-counter clacks up | count per kind |
| Cash | Ring the bell: buttons pour out | Σ count × value |
| Spend | The kit roll (shop) | see Economy.cs |

First of each kind is a **ceremony**: it arrives in your hand, blooms open, name card, value. Then you drop it in.

## Places

All four are shallow flood water (y = 0, mirror-like), player at the origin facing +Z.

1. **Soggy Bottom.** Drowned meadow. Reeds, leaning willows, a windmill, a stone bridge, a punt. Soft drizzle. Teal-grey
   sky, butter-yellow horizon, mustard reeds, coral accents. Kinds: Common Marigold, Pinstripe Gent, Seaside Stripe.
2. **Chimney Row.** A flooded street at dusk: rooftops and chimneys out of the water, lit windows, washing lines,
   bunting, street lamps. Violet-blue with amber light. Kinds: Cocktail Sprig, Polka Dotty, Toadstool.
3. **Gale Point.** Sea flats in a storm: crooked pier, beach huts on stilts, striped windbreaks, giant windsocks,
   a stranded ferry. Bruise purple and sea green, rim of hot pink, lightning. Kinds: Frilly Parasol, Stormcap, Jellybell.
4. **The Eye.** You stand on mirror-flat cloud water inside the storm's eye. A circular wall of cloud turns around you,
   gold and rose light falls down the middle, and the missing umbrellas of the world go round and round overhead.
   Floating bits of town: a door, a lamp post, a bathtub, a rowing boat, stairs. Kinds: Stained Glass, Peacock,
   Night Sky. And **the Red One**.

## The Red One

Grandad's patched red umbrella. It drifts through each place now and then, always just out of reach: boots curve
round it, it dips and bows and goes. At 999,999 the sky empties, the rain stops, and it comes down. It is the millionth.

## Ending

A million umbrellas, opened at once, lift the whole town of Mizzle up through the cloud into the sun. Nan opens her
front door. Credits. Free play after.

## Numbers

Code of record: `game/Assets/Scripts/Core/Economy.cs` (no Unity in it). What the Pilot makes of it, skill .4 to .95 alike, on the restaged world:

| Place | Minutes | Umbrellas on leaving | Moving on costs | You arrive with | What holds you up |
|---|---|---|---|---|---|
| Soggy Bottom | 12 to 13 | 3,200 to 4,100 | | nothing | the frog for two minutes, then the wind, then your aim |
| Chimney Row | 9 to 10 | 11 to 13 k | 6,000 | 5,000 | frogs and reload at once, then more wind |
| Gale Point | 10 to 12 | 42 to 60 k | 18,000 | 18,000 | shots: too much sky for six of you, then the wind |
| The Eye | 17 | 999,999 | 110,000 | 160,000 | the wind, which is why you can stir it |

Whole game 48 to 52 minutes, and six or seven more for the ending. First purchase after 14 s, second frog about 2:00, second kind 3:10, first friend 5:30, third kind 7:30. The longest anybody
waits between two purchases is 35 to 60 s, and that is for moving on. Minute by minute the counter never goes slower than the minute before for long: the
last full minute brings about 170 k, as much as the first forty together.

* **Kinds are dear in proportion.** A vane of a brolly worth ten times as much costs ten times as much (`VanePrice(kind, level)`), so no kind is ever the wrong one.
* **Places are dear in proportion.** `PlaceDef.Dear` multiplies what frogs, boots and friends ask for their upgrades (1, 1.6, 1.5, 5). The climb starts again, faster, and still lasts.
* **Moving on is never a trap.** What is in the Stand is cashed in on the way out, the new place hands you enough for the first fifty purchases. With empty pockets
  and nothing bought, the first upgrade is 20 to 35 s away in every place.
* **Shopping badly costs some time, never the game.** Whoever is still in a place when most people have moved on (`PlaceDef.Stay`, 15, 12, 14 and 19 minutes) gets a fifth more wind every
  minute (`Economy.Patience`), until the ending. Buying whatever is cheapest, or just anything, ends in 70 to 80 minutes; putting frogs before everything else, the worst there is, in 95. Nobody is ever stuck.
* **Stirring the storm** (the Eye): 15 times ×1.17, from 400 k up by ×1.23. It is what keeps the last quarter hour speeding up.

**Second wind** (`Player/SecondWind.cs`). Why your own boots matter however many friends you have: every shot of yours that folds something opens a rib of the
canopy round the sight, a shot that folds several opens one and a half. The further it is open, the harder it blows: eight ribs call twice as many umbrellas. Stop
shooting and it folds up again (a third is left after 13 s; shopping and ceremonies do not count). It shows itself when twenty umbrellas are home, not before. Somebody who never shoots needs half as long again: 26 minutes for the Eye, even with the wind losing patience.

**Bundles.** The sky can only draw so many. Above `BrollyField.VisualCapPerSecond` each drawn brolly stands for several, and hits, stacks and the counter count
them all. `Plenty` makes up for the difference between machines: where fewer, fatter bundles fly, boots and frogs are that much less busy, so the minutes are the same at every quality.

### Measuring it

* `tools/pilot.sh OUT ".4 .6 .95"`: whole games at sixty times the speed, a few minutes each, with a line in the log for every minute of it: what got
  away, what lies about, what held things up. Speeds 1, 8 and 60 agree as well as two runs at the same speed. `-bs-from place`, `-bs-lazy place` (stops shooting there), `-bs-quality 0..2`.
* `tools/econsim.sh table`: the same economy and the same shopper (`Dev/Shopper.cs`) without a game, all kinds of players in seconds, within about a minute a place of the Pilot.
  Change a number, look here first, then let the Pilot play it. `tools/econsim.sh odd` sends in the people who do not shop sensibly.
* `tools/soak.sh OUT`: tries to break the player (`Dev/SoakDev.cs`): spoilt saves, quitting and pausing at every bad moment, 10 to 240 frames a second, a cat on the keyboard, eight hours without a break.

### Time

`Clock` cuts every frame into world steps of at most 34 ms, so a phone at ten frames a second and the Pilot at sixty times the speed play the same game. `Game.World` runs once a
step, the interface and the drawing once a frame. `Clock.First` is the first step of a frame, `Clock.Beat` the step without slow motion.

## Project layout

```
game/    Unity 7000.0.0b1 project (URP 17.7, Input System 7, uGUI 7)
art/     Blender 4.5 scripts (.py) -> game/Assets/Resources/Models/*.fbx   (run headless: blender -b -P art/x.py)
audio/   numpy synth scripts -> game/Assets/Resources/Audio/*.wav|ogg
site/    marketing page for GitHub Pages, playable build goes in site/play at deploy
tools/   unity.sh, capture and packaging scripts
docs/    this file, media
```

## Runtime architecture

One empty scene (`Assets/Scenes/Main.unity`) holds a `Boot` object. `Game` builds everything in code.
Namespace `Bumbershooter`. No singletons besides `Game.I` and the static services below.

| File (Assets/Scripts/…) | Owns |
|---|---|
| `Core/Game.cs` | boot order, states, place changes, ticking every system in a fixed order |
| `Core/Economy.cs` | every price, rate and cap. Pure functions, no Unity objects |
| `Core/Profile.cs`, `Core/Save.cs` | save data + all buying/banking rules, raises `Events`; `Mend` puts old and spoilt saves right |
| `Core/Events.cs` | static events between systems |
| `Core/GameInput.cs` | one facade over mouse+keyboard, pad, touch |
| `Core/Clock.cs` | `Clock.Dt/Beat/Raw/Now`, world steps inside a frame, safe under frame-locked capture. Never use UnityEngine.Time elsewhere |
| `World/BrollyField.cs` | all umbrellas, flying and landed: spawn, drift, hit query, fold, fall, stick, pick up, draw |
| `World/Boots.cs` | all flying boots, pooled + instanced |
| `World/Frogs.cs` | frogs: fetch logic with a distance budget, procedural hop animation, petting, naming |
| `World/Crew.cs` | helpers: aim, fire, idle animation |
| `World/Stand.cs` | umbrella stand, bell, flap counter, fill props |
| `World/Place.cs` + `PlaceBuilder*.cs` | palette, sky, water, weather, props per place |
| `World/Water.cs`, `World/Weather.cs` | mirror camera + ripples; rain, wind, lightning |
| `World/Fx.cs` | splashes, rings, snaps, puffs, button fountains, streaks, shake |
| `Player/Player.cs`, `Player/Launcher.cs` | wade, look, float, interact; the Wellington view model |
| `Player/SecondWind.cs`, `UI/Ribs.cs` | your good shooting whips up the weather; the ribs round the sight that show it |
| `Audio/Sfx.cs`, `Audio/Music.cs` | pooled one-shots by id, layered music and weather beds |
| `UI/*` | HUD, kit roll (shop), wireless calls, title, pause/settings, ceremony, stickers, touch |
| `Story/Calls.cs`, `Story/Travel.cs` | the calls script, the ride from place to place |
| `Story/Finale.cs` | the running order of the Red One and the ending; its parts are `RedOne`, `Farewell`, `Errand`, `Held`, `Eruption`, `Shots`, `Mizzle`, `CloudSea`, `Meeting` |
| `Dev/Pilot.cs`, `Dev/Capture.cs` | autoplay bot, scripted shots, offscreen capture |

### Rules that keep it fast (WebGL phones are a target)

* Anything with more than ~20 copies is drawn with `Graphics.RenderMeshInstanced`, never GameObjects.
* Cast and scenery go through `Herd` (many of a kind) or `Troupe` (one of each), effects through `Quads`. Why, and how to measure: docs/PERFORMANCE.md.
* No per-frame allocations, no LINQ in ticks, no `GameObject.Find`, no physics engine (all motion is analytic).
* One shared vertex-colour toon material for models (`Bumber/Toon`). No textures on models.
* Shaders must compile for GLES3/WebGL2, Vulkan, Metal, D3D11: no geometry/tessellation/compute, no structured buffers.

### Vertex colour convention (all Blender models)

RGB = final albedo (sRGB values, written as byte colour), A = ambient occlusion (1 = open). Recolourable parts use pure
key colours that `Bumber/Toon` swaps for per-renderer properties: **(1,0,1) → _KeyA, (0,1,0) → _KeyB, (0,0,1) → _KeyC**,
multiplied by AO. Shade smooth, with creases split where a hard edge helps the silhouette.

### Axes

Blender: model faces **−Y**, up **+Z**, 1 unit = 1 m, origin on the ground/water contact point. FBX export with default
axes; importer sets `bakeAxisConversion`. In Unity the model then faces **−Z**; holders turn it. Never change the imported
root's rotation, parent it under a holder instead. Moving parts are separate objects with their own origins at the joint.

### Who calls what

* `Interact` (E / pad X / tap): Calls takes it first while the wireless rings, then an open ceremony, then `Frogs.Interact`, then `Stand.Interact`. `Player.Tick` runs that chain and shows
  the prompt from `Frogs.Offer` / `Stand.Offer`. `Cash` (R / pad Y) rings the bell from anywhere. `Shop` (Tab / pad B) and `Pause` (Esc / Start) belong to `Ui`.
* Trigger pull → `Launcher` → `Boots.Fire(...)` → `BrollyField.Aim` picks targets → boots fly → `BrollyField.Hit` → the brolly folds, falls, sticks → `Frogs` claim, take, carry → `Stand.Throw` → `Profile.Bank`.
* A frog without the knack sits on its pad by the Stand holding its haul up. One press within 12 m takes from every waiting frog, one brolly after another. With the knack it throws them in by itself and turns round at once.
* Only a frog with a kind you have never met comes right up to you (`Frogs.MayPresent/PresentSpot`), one at a time.
* A kind you have never met always comes to your hand first (`Player.Holding`, `Ui.Ceremony.Open`, `P.met`, `Events.FirstOfKind`).
* World systems keep running behind the kit roll. `Player.Aside` turns the view to the uncovered strip: the Stand, or whatever you just bought.

### Staging

`Core/Layout.cs` is the one place that says where things stand. Looking straight ahead from the arrival spot: the Stand, its board and the frogs' pads in the left third,
the open landing field in the middle, vanes and the Wellington on the right, crew on both flanks. The Wellington keeps to the lower right quarter.

* **Near sky.** In Soggy Bottom the first handful of brollies cross 12 to 25 m away and low (`BrollyWind` near lanes); the more the vanes call, the deeper and higher the sky.
* **The wind hurries.** Fewer than six in the sky and the next ones come four times as fast, on credit, paid back once the sky is full again (`BrollyField.Tick`). The rate over a few minutes stays the Economy's.
* **The far million.** `World/Murmur.cs` draws flocks on the horizon. Scenery: they cannot be hit and are not counted.
* **Open water only.** `BrollyPlots` keeps landings out of houses and boats, `BrollyPlots.Route` takes frogs round them.

More contracts: [ART.md](ART.md), [SOUND.md](SOUND.md), [UI.md](UI.md), [STORY.md](STORY.md).
