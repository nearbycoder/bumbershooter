# Interface

Feel: things a wet, organised person would carry. Cream paper, navy ink, brass, stitched canvas, rubber stamps, luggage labels. Nothing glossy,
no gradients-on-glass, no default rounded rectangles floating in space. Edges are slightly uneven, shadows are short and soft, everything has a
tiny overshoot when it moves (90 to 220 ms) and nothing moves without a reason. **Pictures first, words last**: no sentence longer than five words
anywhere except Nan's calls, the pause menu and the credits.

Type: **Londrina Solid** (headings, numbers) and **Grandstander** (everything else), both OFL from github.com/google/fonts; keep the licences beside them.
Colours come from `Place.Theme` so each place tints the kit. Icons: own SVG set in `art/ui/*.svg`, one family: navy 6 px rounded line with one or two flat fills,
rasterised to `game/Assets/Resources/Ui/` (rsvg-convert, magick). No emoji, no icon fonts, no stock icons.

Reference resolution 1920x1080, scale with the shorter side, respect `Screen.safeArea`, legible on a 6-inch phone in landscape (min 30 px body text at reference, 110 px touch targets).
Everything works with mouse, keyboard only, pad, and touch. Focus is always visible.

## Screens

* **Title.** The real place behind, camera drifting low over the water. The logo BUMBERSHOOTER is drawn art: hand-cut Londrina-like letters, the two O's of
  SHOOTER are open umbrella canopies seen from above (marigold, coral), a boot flies through, rain drips off the letters. One big action: **Play** (or **Carry on** with place name and count).
  Small icons: new game (asks first), settings, sound. Version bottom right.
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
* **Stickers.** Slap onto the corner of the screen, then fly into the ledger.
* **Pause.** Carry on, sound, music, look speed, invert, quality (3 pictures: puddle, pond, ocean), reduce motion, full screen, leave to title. 
* **Touch.** Left thumb stick appears where you press; right side drags the view; big boot button bottom right (hold to keep firing), umbrella button above it, kit roll and bell buttons
  top right, context button appears when there is something to take. Hidden when a pad or mouse is used.

## Hints (UI/Hints.cs)

One glyph at a time, only until done once: look up, fire, (watch the frog), take, ring the bell, open the kit, buy. Later: float (once, near an updraught).

## Stickers (Core/Stickers.cs)

About 24 round stickers, each a little drawing: one for every kind met (12), 100 / 1,000 / 10,000 / 100,000 / 1,000,000, first pet, every frog home, whole crew,
five with one shot, fold one while floating, name a frog, the Red One seen, let Nan ring out. `Stickers.All[i]` has Id, Name and a test; they listen to Events.
