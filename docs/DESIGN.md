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
| Supply | Brollies on the wind, one weathervane per kind | `rate` per kind, ×1.6 a level |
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

Code of record: `game/Assets/Scripts/Core/Economy.cs`. Targets for a normal player: place 1 in ~14 min (≈1,500
brollies), place 2 in ~10 (≈8 k), place 3 in ~12 (≈70 k), place 4 in ~18 (1 M). A purchase is affordable at
least every ~40 s early and never less than every ~60–90 s later. Something *visibly* changes with each purchase.

**Bundles.** The sky can only draw so many. Above `BrollyField.VisualCapPerSecond` each drawn brolly stands for `mult`
brollies, and hits, stacks and the counter all count `mult`.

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
| `Core/Profile.cs` | save data + all buying/banking rules, raises `Events` |
| `Core/Events.cs` | static events between systems |
| `Core/GameInput.cs` | one facade over mouse+keyboard, pad, touch |
| `Core/Clock.cs` | `Clock.Dt/Unscaled/Time`, safe under frame-locked capture. Never use UnityEngine.Time elsewhere |
| `World/BrollyField.cs` | all umbrellas, flying and landed: spawn, drift, hit query, fold, fall, stick, pick up, draw |
| `World/Boots.cs` | all flying boots, pooled + instanced |
| `World/Frogs.cs` | frogs: fetch logic with a distance budget, procedural hop animation, petting, naming |
| `World/Crew.cs` | helpers: aim, fire, idle animation |
| `World/Stand.cs` | umbrella stand, bell, flap counter, fill props |
| `World/Place.cs` + `PlaceBuilder*.cs` | palette, sky, water, weather, props per place |
| `World/Water.cs`, `World/Weather.cs` | mirror camera + ripples; rain, wind, lightning |
| `World/Fx.cs` | splashes, rings, snaps, puffs, button fountains, streaks, shake |
| `Player/Player.cs`, `Player/Launcher.cs` | wade, look, float, interact; the Wellington view model |
| `Audio/Sfx.cs`, `Audio/Music.cs` | pooled one-shots by id, layered music and weather beds |
| `UI/*` | HUD, kit roll (shop), wireless calls, title, pause/settings, ceremony, stickers, touch |
| `Story/Calls.cs`, `Story/Finale.cs` | the calls script, the Red One, the ending |
| `Dev/Pilot.cs`, `Dev/Capture.cs` | autoplay bot, scripted shots, offscreen capture |

### Rules that keep it fast (WebGL phones are a target)

* Anything with more than ~20 copies is drawn with `Graphics.RenderMeshInstanced`, never GameObjects.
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
* A frog without the knack sits by the Stand holding its haul up until you take it. With the knack it throws them in by itself and turns round at once.
* A kind you have never met always comes to your hand first (`Player.Holding`, `Ui.Ceremony.Open`, `P.met`, `Events.FirstOfKind`).
* World systems keep running behind the kit roll.

More contracts: [ART.md](ART.md), [SOUND.md](SOUND.md), [UI.md](UI.md), [STORY.md](STORY.md).
