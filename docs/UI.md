# Interface

Feel: things a wet, organised person would carry. Cream paper, navy ink, brass, stitched canvas, rubber stamps, luggage labels. Nothing glossy,
no gradients-on-glass, no default rounded rectangles floating in space. Edges are slightly uneven, shadows are short and soft, everything has a
tiny overshoot when it moves (90 to 220 ms) and nothing moves without a reason. **Pictures first, words last**: no sentence longer than five words
anywhere except Nan's calls, the pause menu and the credits.

Type: **Londrina Solid** (headings, numbers) and **Grandstander** (everything else), both OFL from github.com/google/fonts; keep the licences beside them.
Colours come from `Place.Theme` so each place tints the kit. Icons: own SVG set in `art/ui/svg/*.svg`, one family: navy 6 px rounded line with one or two flat fills,
rasterised to `game/Assets/Resources/Ui/` (rsvg-convert, magick). No emoji, no icon fonts, no stock icons.

Reference resolution 1920x1080, scale with the shorter side, respect `Screen.safeArea`, legible on a 6-inch phone in landscape (min 30 px body text at reference, 110 px touch targets).
Everything works with mouse, keyboard only, pad, and touch. Focus is always visible.

## Screens

* **Title.** The real place behind, camera drifting low over the water. The logo BUMBERSHOOTER is drawn art: hand-cut Londrina-like letters, the two O's of
  SHOOTER are open umbrella canopies seen from above (marigold, coral), a boot flies through, rain drips off the letters. One big action: **Play** (or **Carry on** with place name and count).
  Small icons: new game (asks first), settings, sound. Version in the other bottom corner.
  Crumpet sits in front under her marigold (`Poster`), opposite the Stand whichever side `Layout` puts it on (`Player.TitleSide`): she watches the pointer or the chosen button, croaks when poked, dives when you press Play while her umbrella blows away.
* **HUD.** Top left: purse (button icon, number in Londrina, counts up, bounces). Top centre: the count, big, with a thin progress thread of stitches towards 1,000,000 (log scale),
  a small `+12/s` when it moves. Reticle: a raindrop outline; the crank fills it; one tiny boot per loaded barrel; flares when something is in reach. Bottom centre: one prompt (key cap/pad
  button/finger + at most three words). Bottom right: what waits in the Stand, as a fan of small folded brollies with the value, pulsing when it buys something you lack. Nothing else.
* **Kit roll (shop).** A canvas tool roll unrolls from the left over about 60 % of the screen while the world keeps running, visible, on the right (full width on phones): you buy and *watch it happen*.
  Five tabs as stitched pockets with icons: Brollies (weathervane per kind), Frogs, Crew (you first, then friends), Ledger (every kind met with its count, stickers), Onward (four postcards
  of the places, the next one is for sale). Each thing for sale is a pocket with a picture, name, current to next value shown as a picture where possible (pips, two bars, `2 > 3` boots),
  and a price tag. Affordable tags are lit and bob a little; too dear shows how far you are as a fill on the tag. Hold to keep buying. Bought: press-stud snap, stamp, the pocket jumps, the
  thing in the world reacts. A frog's pocket has its portrait in its hat and an editable name. Unknown kinds are a silhouette. `Cash in` is always at the bottom with the amount, and a small "buy everything I can afford on this tab" button appears after place 2.
* **Ceremony.** First of a kind: time slows, the brolly blooms in your hands (3D, by Player), a luggage label swings in with the name and its value in buttons.
* **Wireless.** Nan's wind-up set hops up at the bottom left, buzzing. Take it (Interact) or not (Decline). Lines appear in a paper bubble, letter by letter. Your lines come from the right. Never blocks play.
* **Place card.** Arriving: the place's name painted across the sky for 3 s, like a postcard.
* **Stickers.** Slap onto the corner of the screen, then fly into the ledger. One at a time with four seconds between; several at once come as one fan, "and 2 more". They wait for
  ceremonies, place names, the naming card and (on phones) the shop.
* **Pause.** Carry on, sound, music, look speed, invert, quality (3 pictures: puddle, pond, ocean), reduce motion, full screen, leave to title. 
* **Touch.** Left thumb stick appears where you press; right side drags the view; big boot button bottom right (hold to keep firing), umbrella button above it, kit roll and bell buttons
  top right, context button appears when there is something to take. Hidden when a pad or mouse is used.

## Hints (UI/Hints.cs)

One glyph at a time, only until done once: Look up (until the view moved), Boot one down, (watch the frog), Take, Ring the bell, Open the kit (once a vane is affordable), buy. Later: Hold to float (once, near an updraught).

## Stickers (Core/Stickers.cs)

About 24 round stickers, each a little drawing: one for every kind met (12), 100 / 1,000 / 10,000 / 100,000 / 1,000,000, first pet, every frog home, whole crew,
five with one shot, fold one while floating, name a frog, the Red One seen, let Nan ring out. `Stickers.All[i]` has Id, Name and a test; they listen to Events.

## One key, one meaning

While the wireless rings, `Radio.Ringing` is true: it owns Interact, so the HUD's prompt, the hints and the touch context button step aside until it is answered or let go. The fan's bell key hides
while the hint under the sight shows the same key.

## What to buy next

`Advice` picks, among what you can afford, whatever loosens the tightest spot (empty sky, full sky, full mud) for the fewest buttons, and changes its mind only for something clearly better. A firefly sits on it: on the pocket if it is on this page, on the tab if it is on another, at the
edge of the list if it is further down. No words. It cheers when its advice is taken.

## In the hand

`Ui` works in millimetres: `Mm` is one millimetre in pixels (from the screen's dpi), `Grip` is 1 on a phone and down to .5 on a tablet, where thumbs reach the corners but not further. Touch layouts are
8 % larger than desktop ones and capped on tablets. Buttons live in two corner boxes inside `Screen.safeArea`. The kit roll has a layout of its own: tabs down the left edge, close, bell and buy all under the right thumb,
pockets at least 12 mm tall, `Roller` lists with momentum and a sideways flick for the next tab. Renaming opens `Namer` at the top of the screen, above the system keyboard, with a hat that pulls out names.

Try it without a phone: `res=2532x1170;do=Dev.HandDev.Iphone` (also `Android` at 2340x1080, `Small` at 1280x720, `Ipad` at 2048x1536) sets dpi, notch and device, then film beside a scene of simulated
fingers sent through the Input System: `do=Dev.HandDev.Thumbs`, `ShopVisit`, `Rename`, `Pinch`; `Keys` and `Pad` do a whole shop visit without a mouse. `do=Dev.UiDev.Rebuilds` and `Cost` log what the canvas work costs.

## Calm

*Keep it calm* sets `Prefs.Calm` and `Player.Calm`: no shake, no kicks, no overshoot, no bobbing tags, no rumble, and lightning becomes one slow glow (largest change between two frames: 0.8 of 255 instead of 50).

## App icon

`art/ui/icon/build.sh` draws Crumpet under a marigold once (`icon.py`) and cuts it for every shelf: `Assets/Settings/Icons` (default, a bolder one for 48 px and below, Mac, iOS, Android's three layers, TV banner, launch picture)
and `site/img` (512, 192, apple-touch-icon, favicon svg and ico). `Editor/Icons.cs` puts them in place from `Setup.Apply`, with launch screens in house navy. `build.sh picture.png` also hangs the logo over a new 2:1 capture as the link card
`site/img/card.png` (`card.py` says how to take it).
