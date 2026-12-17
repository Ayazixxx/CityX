# The PHIZZ can

Owner, 2026-11-23: "make a phizz can model put the phizz logo on this can and make the can golden and the tops silver like soda cans
usually are" (a Sketchfab soda can and a picture of yellow cans with silver lids as reference; "how hard is it to just replicate it its a
pretty simple design": made here, nothing downloaded). "the can version is not meant to be used as a weapon heals only. i will have fable
build the heals and drinking element ... you will do the models".

**An item you drink** (owner, later the same day: "make a drinking animation for the can", "make it heal how we described 80 hp over 10 seconds"). Not a weapon. Full
ones are meant to come from vending machines, fridges and bars (docs/GLASS_BOTTLE.md, PHIZZ); for now `/spawn phizz` (or `phizz_can`, `soda_can`).
The bottle's drink, with liquid sloshing inside, is Fable's (owner).

## What it is

- A real 12 oz can (66 mm across, 122 mm tall), at the bottles' size (2.4 times life, `BottleShape.LifeScale`), standing on its base at
  the prefab's origin: `Weapons/Cans/phizz_can.prefab`, with a capsule round it and no body.
- A **golden** body (a yellow gold, lighter and less metal than the bottle caps: owner, "make the can a tad yellow its a bit too dark"), the foot, neck, rim and lid bare **silver**; a pull tab of a duller metal (the same silver flat on the lid could not be
  told from it) riveted to the lid's middle, its finger end toward the rim; on the other side of the rivet the opening's outline stands a
  hair off the lid, as a can's mouth is pressed into its lid.
- The PHIZZ label printed front and back, its own copy (`Weapons/Cans/PhizzCanLabel.png`): the owner's two pictures
  (`SourceArt/Phizz`) laid out by `phizz_label.ps1` as for the bottle, the splash about 1.2 times the bottle's and BANANA SODA the size it is there
  (owner: "make the phizz part a bit bigger", "leave the banana soda the same size and make the phizz logo 1.1x bigger", "make the logo
  1.1x bigger"). Each copy goes exactly half way round, the splash's drips meeting at the sides (any further and the two would overlap), so
  the can's label has no margin (`-Margin 0`) and its wording is drawn smaller inside it (`-WordingScale 0.834`); its clear top and bottom
  run onto the neck and foot and print nothing there.
- About 3,200 triangles: turned outlines (24 sides), the tab and the opening as flat rings, the print as two curved grids.

## How it is made

- `CanMesh` (`Weapons/Drinks`, pure): the outline in three parts (`Foot`, `Body`, `Top`), the `Rivet`, and the `Tab` and `Opening` as flat
  rings between two rounded outlines.
- `PhizzCanBuilder` (`Weapons/Editor`, menu CityX/Rebuild PHIZZ Can): turns, colours, prints and saves them. Rebuild:

      Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.WeaponsEditor.PhizzCanBuilder.BuildFromMenu -logFile Logs/can.log

  The label first, if the owner's pictures or the sizes change:

      powershell -ExecutionPolicy Bypass -File CityX/SourceArt/Phizz/phizz_label.ps1 -WordingScale 0.834 -Margin 0 -Out ../../Assets/CityX/Weapons/Cans/PhizzCanLabel.png

## Tests

`PhizzCanTests` (its parts, its size, the triangle budget, the label printed; the tab and the opening on the lid inside the rim, either side
of the rivet). `PhizzCanCapture` (Explicit, `-Graphics`): front, back, side, above, the lid close, one lying down from below:
`Logs/CityShots/can-*.png`.

## Drinking it (`PhizzCan`, `Drinker`)

Owner: "he holds it in his right hand, and when you initiate the drinking. he reaches over with his left hand and does an opening the tab animation
and a black hole appears where the drinking hole is. then it plays the drinking animation attached drops the can", "from click to completion last 3.5
seconds", "thumb wrapped around for grip no not clipping into the can, maybe a very slight amount of the finger tips can clip through".

| | |
|---|---|
| Carried | upright in the right fist, raised as the bottle is (the same carry pose, `IRaisedCarry`), its hole toward the body |
| The grip | the palm on the can, the fingers bent at the knuckles and hardly at the tips (curled evenly, their tips hit a can this wide a third of the way to a fist), the thumb turned 30 degrees away and closed onto the can's near side: thumb 3 mm off it, fingertips 8 mm in (`CanGripPlayTests`) |
| Left-click | drinks. 0 to 0.6 s: the can comes in before the chest, the left fingertip gets under the tab and flicks it up (0.32 to 0.44 s), the left hand turned knuckles up over the lid, the index finger and the thumb pinching the tab (owner, with a photo of a can being opened; the fingers are the slingshot's pinch, `Drinker.TabHand` through `PlayerLocomotion.SetLeftFingers`; the clip turns the hand after the solver and puts the index fingertip a fingertip's thickness above the tab, following it as it swings up; nothing more than a millimetre into the can, the fingertip within 5 mm of the tab: `CanDrinkPlayTests`), the hole shows black. Then it is raised from the right, the head tips back and it is poured into the open mouth (1.36 to 2.47 s: **the heal begins** with the first of it, 80 health over 10 s; "Poured into the mouth" below). 3.22 s: the hand lets the empty can drop. 3.5 s: done, the hand empty |
| The heal | 80 health on a body with the 100 everyone starts with, the same share of a stronger one's (2026-12-16, as stats became endless), by `PlayerVitals.AddHealShareOverTime`: even over the 10 s, a blow does not pause it (the body's own regeneration waits after a blow; a drink does not), two drinks heal side by side, lost on death (`HealOverTime`) |
| The sound | your soda-can-open sound (`Weapons/Audio/soda_can_open.mp3`) plays from the can the moment the tab cracks the lid and the hole shows, about 0.38 s in, on every machine |
| The empty can | falls from the hand, rolls, lies for 30 s and shrinks away (`DroppedCan`); litter, on each machine its own |
| Moving | the drink is from the waist up and the legs walk on, as the bottle's moves |

**The clip** (`CityX/SourceArt/Drink/can_drink.py`, built by `can_drink_build.py`): key poses on the punches' solver. The drink's rim is held a
hand's breadth over the mouth and ahead of it (`POUR_UP`, `POUR_AHEAD`), the hand fitted to the drink from the head (`wrist_turn.fit_hand` with
`bone="head"`). Keep `Drinker`'s moments and `PhizzCan.HoldPosition`/`HoldRotation` in step with it. Rebuild:

    blender --background --factory-startup --python CityX/SourceArt/Drink/can_drink_build.py -- --render <folder> --export CityX/Assets/CityX/Character/Resources/Drink/DrinkMotion.json

**Other players** (`Drinker`, an `IReplicatedAbility` "drink", on every body: `PlayerAbilityWiring`): told when a drink begins, their copy of
the body drinks its copy of the can the same way (the tab, the hole, the drop) and heals no one. The can in the hand is an `ICosmeticMountable`
(`NetworkedPlayerWiring`).

Tests: `PhizzCanTests` (the heal's numbers and stacking, the clip's 3.5 s and its moments in order), `CanGripPlayTests`, `CanDrinkPlayTests` (a
click to the end: the tab and hole, the heal at the sip, the drop, the hand empty, the copy). `PhizzCanCapture.RenderTheDrink` (Explicit,
`-Graphics`): `can-drink-front-*.png`, `can-drink-game-*.png`.

### Poured into the mouth (2026-12-16)

Owner: "revamp the drinking animation so that he puts the drink up to wherever the mouth is on the face", "and make the mouth open up and have the liquid
pour into it", "assuming the mouth isnt open already like the lizard mouth stays open". Until then the rim went to one spot on every face (the owner's
Mixamo "Drinking", mirrored) and nothing was seen to come out.

- **The clip** is made for one mouth, 22 degrees down the front of the head, and for the small drinks. The bottles come in from the side, 60 degrees round to
  the right: long as they are, the arm cannot hold one up straight ahead. Drunk, they go out ahead before they come down, or the neck went through the face.
- **This face's mouth** (`PlayerLocomotion.BringToMouth`, asked for by `DrinkPour`): the head tips further back for a low mouth and less for a high one (half the
  difference), and the arm goes by as much as this mouth is elsewhere than the clip's, and this drink's lip elsewhere in the hand than the small one's
  (`HeldDrink.Lip`, `ClipLip`; so the wide bottles are poured from their own mouths now, not from beside them). It allows for the head set back by
  `BodyPosture`, which the clip knows nothing of.
- **Where the mouth is** (`FaceMouth.OpeningOn`): the middle between the lips of a premade mouth, wherever it is slid to and whatever its size; where a painted
  one is usually put on a head with none; just under the iris of a cyclops, whose head is all eye.
- **It opens** for the pour and shuts after (`MouthMotion.Drinks`); one that is open already stays as it is, and nothing shuts it on the drink.
- **What falls in** is the jerry can's stream (`PourTube`, `PourStream`) in the drink's own colour, from its lip to behind the lips of the face: the first of it
  on its way down, then the whole fall, then the last of it.
- **Other players** see all of it: their copy knows the face and the drink, so nothing more is sent.

Tests: `DrinkAtTheMouthPlayTests` (every drink, and every kind of mouth at the ends of where it can be: the lip over the mouth, the stream's foot in it, the
drink clear of the head all the way, the mouth open and then as it was, on the copy too; taken away in the middle of it). Pictures:
`DrinkAtTheMouthCapture` (`pour-*.png`).

## The full PHIZZ bottle (`FullBottle`, `phizz_bottle`)

Owner, 2026-11-23: "make the glass bottle full of piss yellow liquid and when you drink its, it visually lowers until empty"; it is the PHIZZ soda bottle;
"100 health over 10 seconds"; drunk empty it stays in the hand as the weapon; drinks "stack infinitely".

- **The model** (`FullBottleBuilder`): the soda bottle's own glass, label and gold cap (`BottleShape`, `BottleMesh`), standing on its base as a drink is held.
- **The drink in it** (`View/Shaders/CityXLiquid.hlsl`, the `_CITYX_LIQUID` keyword on CityX/Lit): the glass is opaque (see-through glass gets no black line),
  so the drink is the glass coloured yellow below a level, a little lighter just under it (its surface). The level is a height in the world, set per
  bottle each frame (`FullBottle.Level`: up from the lowest point inside it toward the fill line, as much as is left), so it stays level as the bottle tips
  and goes down from the first of the pour to the last (`Drinker.DrunkBySeconds`).
- **Held** like the can, round the straight of its body below the shoulder (higher, the thumb went over the shoulder into the glass), its thumb turned
  round its side (`FullBottle.ThumbTurn`; `CanGripPlayTests` measures both drinks). Carried lower than the can (`can_drink.py`'s `LOW_CARRY`): it is as
  long as an arm, and held at the chest its neck stood before the face. Every carried thing names the clip it is carried in (`IRaisedCarry.CarryClip`).
- **Drunk** (`bottle_drink`, the same 3.5 s): the left hand pinches the cap and pulls it off (it falls, with your bottle-opening sound,
  `Weapons/Audio/soda_bottle_open.ogg`, its silence before and after cut off: owner, 2026-11-23), the bottle to the mouth, the drink goes down,
  100 health over 10 s from the first of it. The clip ends in the bottle weapon's carry and the hand then holds the empty **soda bottle**, the weapon.
- **Stacks** (`DrinkStack`, both drinks, `ItemRegistry.EndlessStack`): one in the hand, the rest in a bag slot; when the one in the hand is gone the next
  comes out of the bag (as grenades do). The empty bottle goes in the bag while there are more to drink, stays in the hand after the last (set down at
  the feet if the bag is full). `/spawn` and `/equip` hand out 6.

## The plastic PHIZZ bottle (`PhizzPlasticBottle`, `phizz_plastic_bottle`; 2026-12-09)

Owner, with a picture of a half-litre plastic drinks bottle: "make a plastic bottle version of phizz complete with drinking animation
and moving liquid on the inside. reuse the same opening sound from the glass bottle for now". And while it was being built: "the
plastic bottle isnt a weapon its a bargaining tool you can collect for trading with plastivores".

- **A drink, never a weapon.** Held, drunk and stacked as the glass bottle is (the same clip, `bottle_drink`: the left hand pulls its cap
  off with the glass bottle's opening sound, the drink goes down, it heals), and it goes on the hotbar. It is not thrown
  (`HeldDrink.Throwable`), has no thrown copy, and is in no list of weapons. It heals the glass bottle's 100 over 10 s (mine, until the
  owner says). Uncommon. Console: `plasticphizz`.
- **Emptied it is a Plastic Bottle** (`plastic_bottle`, `ItemRegistry.JunkCategory`): into the bag (20 to a slot), or down at the feet if
  the bag is full; nothing can hold it. The hand is left empty after the last one. It is for trading with the Plastivores; what it is
  worth is the owner's to say. Console: `plasticbottle`.
- **The model** (`PlasticBottleShape`, `PhizzPlasticBottleBuilder`): a moulded foot, four ribs round the lower half where the fist goes, a
  waist, a smooth panel with PHIZZ's label front and back, shoulders, a neck with its ring, a yellow screw cap. The glass soda bottle's
  height and size exactly, and no thicker where it is held, so the same hold and the same clip fit it. 2,248 triangles. The picture
  sent was another company's bottle: only what any such bottle has was taken from it, nothing of its label or its moulded mark.
- **Its wall is opaque** like the glass bottle's (a see-through thing gets no black line): pale where no drink is behind it, the drink's
  yellow below the level.
- **The drink moves** (`LiquidSlosh`, `BottledDrink`, `_CityXLiquidTilt` in `CityXLiquid.hlsl`): the surface leans as the bottle is
  moved. A push piles the drink up on the side the bottle is leaving; it swings back past level about 1.2 times a second and settles
  in a few swings; never steeper than 1 in 2. Worked out from the bottle's own place frame by frame, on each machine for itself. **The
  glass PHIZZ bottle has it too**: both are a `BottledDrink` now (the cap, the level and the lean are shared; `FullBottle` keeps what
  is the glass one's: it is thrown, it shatters, and emptied it is the soda bottle, a weapon).
- Struck or shot where it lies it splashes and is gone (plastic does not shatter; nothing is left).

Tests: `LiquidSloshTests`, `PhizzPlasticBottleTests` (EditMode); `PhizzPlasticBottlePlayTests` (a click to the end, twice: the cap, the
drink moving and going down, the heal, an empty in the bag each time, the hand empty, never thrown). Pictures:
`PhizzCanCapture.RenderThePlasticBottle` (`plastic-bottle-*.png`: empty, half, full, the glass one beside them) and
`RenderThePlasticBottleDrink` (`plastic-bottle-drink-*.png`).

Not yet: bubbles in the drink; a crushed or crumpled empty; a label of the plastic bottle's own (it wears the glass bottle's, small);
the empty left lying where a full one is shot.

## Thrown, splashed, shot (2026-11-23)

Owner: "in inventory primary or secondary and you hold it in hand, click to drink hold right click to aim and click to throw when aiming", "make a yellow
liquid splash effect when the bottle is broken (when shot or thrown)".

- **Thrown**: right-click held raises a drink with the bottle's own aim move, a click from there throws it with the bottle's throw (`BottleThrower`: other
  players see the moves and a copy fly; it is listed after the bottles in `BottleThrower.Throwables`), at the crosshair, full; the next of a stack comes
  out of the bag. The input is the bottle's (`PlayerInputReader.TickAimedThrow`, shared). A whole bottle's damage (`BottleWeapon.IntactThrowDamage`).
- **Where it lands** (`ThrownBottle`): the full bottle bursts into the soda bottle's own pieces (`ShatterAt` turns its standing frame into the held one
  the pieces are made in) and splashes yellow; the can splashes and is left lying there empty (`LeftBehind`). The splash is the blood burst in the
  drink's colour (`BloodBurst.Splash`: heavy drops that arc and a fine spray).
- **The stain** (owner: "make a stain like this appear on the floor when you throw a full phizz bottle and have it fade within a minute", with a photo of
  a wet stain on concrete): a thrown full bottle leaves the floor under where it burst stained (`DrinkStains`, `ThrownBottle.Stains`, set on the full
  bottle's thrown prefab only): a ragged dark patch, 1.1 m across, its fainter run-off trailing the way the bottle flew, a few darker specks. It
  darkens the floor it lies on (a multiply, toward a yellow brown), so it is never lighter than the ground, by night as by day. Dark for 15 s, then
  drying away, gone at 60 s (`DrinkStains.AlphaAt`); 16 at most. Every machine runs the bottle's flight, so every player sees it. A can leaves none
  (the owner named the bottle), nor does a bottle shot where it lies. Pictures: `PhizzCanCapture.RenderTheStain` (`drink-stain-*.png`).
- **Shot or struck where it lies** (`HeldDrink` is an `IBreakableSurface`, as a window is): it bursts and splashes, and a bullet goes on through.
  Only a drink lying as itself in the world: one dropped from a bag is an inert copy (`DroppedItem`) and is not broken yet; a drink in a hand is never
  hit (the shot skips the holder's colliders).

Tests: `DrinkThrowPlayTests`. `PhizzCanCapture.RenderTheSplash` (Explicit, `-Graphics`): `drink-splash-*.png`.

## On the hotbar (2026-11-23)

Owner: "make it so drinks can be equipped in the hotbar ant it appears and does the drinking animation immediately".

- **A drink goes on the bar** (`Hotbar.IsBarItem`: an item whose category is `ItemRegistry.DrinkCategory`; `Hotbar.GoesOnBar` takes skills and drinks,
  so a save keeps them): with the inventory open (I), the mouse over a drink in the bag and a number key 1 to 0 puts it on that slot
  (`InventoryPanelView.PutDrinkOnBar`), as a number key puts a skill there in the skill menu.
- **Its key** (`PlayerInputReader.HotbarItemPressed`, answered by `QuickDrink` on the player): what is in the hand goes in the bag, one drink comes out
  into the hand and is drunk at once; drunk, the hand has back the very weapon it held (a pair of pistols both, `Inventory.LendSlot` and
  `GiveBackSlot`) and what is left of a bottle goes in the bag. Left off half way (the wheel turned), the drink goes in the bag and the weapon back
  in its slot. Nothing happens while a drink is
  going or with none in the bag; with the same drink already in the hand its key just drinks it.
- **Its slot** shows the last word of the drink's name until the owner draws icons (both begin PHIZZ: S for the soda can, B for the bottle), greyed
  with none in the bag or the hand (`PlayerSkills.CanUseNow`).

Tests: `DrinkHotbarTests`, `QuickDrinkPlayTests`.

## The "TASTE THE PHIZZ" advert (2026-12-04)

Owner, with a reference picture (two gold cans in a splash on yellow, a pale banana behind white brush lettering): "recreate this in
our games style graphics, you can use the phizz can model, and make it one of the adverts on the monorail cars and billboards too."

- **The picture**: `CityX/Assets/CityX/View/Resources/Adverts/PhizzTaste.png` (1280 x 720, kept at its own size: `nPOTScale: 0`).
  Made in two steps, both kept: `PhizzAdvertCapture` renders the game's own two cans, cel shaded with their black lines, on a key
  colour (Logs/CityShots/phizz-advert-cans.png); `CityX/SourceArt/Phizz/phizz_taste_advert.ps1` cuts them out and draws the rest
  flat with black lines: the yellow ground, the splash and its drops, the banana, and the owner's words in Permanent Marker
  (Apache licence; it has to be installed to run the script again).
- **In the game** (`View/Buildings/AdvertArt.cs`): the picture, its two materials (CityX/Lit, matte; and glowing a little) and a
  flat panel to hang it on.
  - **Roof billboards**: three boards in ten that are wide enough carry it (`RoofBillboard.Poster`, `RoofBillboards.Phizz`): the
    board is painted the picture's plain ground colour in the chunk's mesh, with no painted ad, and `BillboardPosters` hangs the
    picture on the boards within 12 chunks of the viewer. By night it glows on a floodlit board of a building with power.
  - **Monorail cars**: one advertisement panel in three, a different third in each car (`MonorailCarKit.AdvertPanels`,
    `MonorailTrains.PictureEvery`); the rest are plain colours until there are more pictures.
- Tests: `AdvertPicturePlayTests`, `RoofBillboardTests.SomeBoardsCarryAPicture...`, `MonorailTrainPlayTests`. Pictures:
  `AdvertPictureCapture` (advert-*.png), `MonorailCapture` 11 and 12.
- A second advert is a new picture, a new number beside `RoofBillboards.Phizz` and its own ground colour in `AdvertArt`.

## The two-litre PHIZZ (2026-12-10)

Owner, with a picture of a two-litre soda bottle: "make a phizz 2 liter plastic bottle version, make it drinkable with moving liquid
and turn into an empty plastic bottle after". `phizz_two_litre` ("PHIZZ 2 Liter", a drink, Uncommon) and `two_litre_bottle`
("2 Liter Plastic Bottle", a thing only carried, Common; plastic to a Plastivore, as the full one is). `/give phizz2l` (or `2liter`,
`twoliter`), `/give bottle2l`.

- **The shape** (`TwoLitreBottleShape`, drawn in code): a real two-litre's size against the small plastic bottle (a third taller,
  three quarters wider), a footed base, a wide lower body, long shoulders to the same neck and screw cap. **Its waist is pinched in
  to the small bottle's width**: the fist that holds a drink is closed round that width and would stand open off a straight
  two-litre's side. The waist stands as much higher than the small bottle's grip as the whole bottle is taller, and the bottle hangs
  that much lower in the hand (`PhizzTwoLitre.Hold`), so its mouth comes to the face and its cap to the other hand exactly where
  the small bottle's do: **the one drinking animation serves both**, untouched.
- **The drink in it** is `BottledDrink`'s, as in the other bottles: seen through the wall, level as the bottle tips, moving as it is
  moved, going down as it is drunk.
- A violet band round its upper body with PHIZZ's label printed on it front and back (the picture's own label is another company's
  and is not copied: only the kind of bottle is), a white cap. 3,040 triangles.
- **Mine, for the owner to change:** it is drunk in one go, as every drink is, and heals twice the small bottle's over twice the
  time (`PhizzTwoLitre.Heal`, `Seconds`); the band's colour; the cap's; its empty is an item of its own (a big bottle, not the small
  one's empty); it opens with the bottles' sound.

Tests: `PhizzTwoLitreTests`, `PhizzTwoLitrePlayTests` (its mouth is where the small bottle's is from the hand; drunk, the cap comes
off, the drink moves and goes down, it heals, its empty goes in the bag and nothing is left in the hand). Pictures:
`PhizzCanCapture.RenderTheTwoLitre` and `RenderTheTwoLitreDrink` (`two-litre-*.png`).

### Its size against the 20 oz (2026-12-10)

Owner: "figure out how much larger the 2 liter bottle should be in comparison to the 20oz and make it look right". Two litres is 3.38
times 20 oz (591 ml), and real bottles of the two sizes are nearly one shape (a 20 oz about 22 cm tall and 7.3 across, a two-litre
about 32 and 10.8), so one is the other made **1.5 times bigger every way** (1.5 cubed is 3.375); both take the same cap. The first
build was 1.33 times the small bottle's height and 1.73 times its width, and stood squat beside it. It is now the small plastic
bottle's height and width times 1.5 exactly (`TwoLitreBottleShape.TimesTheSmall`), with the small bottle's own neck, ring and cap.
The waist for the hand and the hold are worked out from that, so the drinking animation still fits untouched.

### No waist: the picture's shape (2026-12-10)

Owner, of the one with a waist for the hand: "the 2 liter bottle shouldnt have that skinny part in the middle use the inca kola
image i sent as a guide for shape". It is the picture's now: a footed base, **straight sides** all the way up the body, the label's
band round the middle of it, a long round shoulder like a bullet's nose up to the neck.

- **Its size, worked out again from real bottles**, since "1.5 times the small one every way" made a tall slim bottle (the small
  plastic bottle here is slimmer than a real 20 oz): a real two-litre stands 316 mm against a 20 oz's 222, so it is **1.42 times
  the small bottle's height** (`TimesAsTall`), and it is **2.9 times as tall as it is wide**, as the picture's and a real one are
  (`TallToWide`). That makes it nearly twice the small bottle's width. Same neck and cap.
- **The hand** cannot close round that, and no longer has a waist to: the bottle stands further off the palm by how much wider it is
  (`PhizzTwoLitre.Wider`, 8 cm), and the fingers and thumb bend less by as much, opened to lie round its side
  (`HeldDrink.FingerKnuckle`, `FingerTip`, the thumb's folds). Measured on the skin by `CanGripPlayTests`, which the two-litre is in
  now: the palm and thumb on the bottle, the fingertips 6 mm in. Its mouth is that 8 cm to the side of where the small bottle's is,
  which the arm makes up for since 2026-12-16 ("Poured into the mouth").

### Closer to the picture (2026-12-10, the picture sent again)

Measured off the picture: it is **2.65 times as tall as it is wide** (it was 2.9), its **label covers nearly half of it**, from a
fifth of the way up to two thirds (it covered a third, higher up), with the print filling most of the band's height, and it
**stands on five moulded feet**, the base drawn up between them (`TwoLitreBottleShape.CleftAt`: the wall is turned round its
middle and its foot pressed into feet after, in the builder). 4,168 triangles. The hand's hold follows from the width and still
measures on the skin (`CanGripPlayTests`).

## The water bottle (2026-12-16)

Owner, with a picture of a litre bottle of water: "make a drinkable water bottle have the liquid move around inside the bottle like the other liquid bottles we
have made"; "dont worry about the label ... i will do the label later". `water_bottle` ("Water Bottle", a drink, Common) and `empty_water_bottle` (a thing only
carried; both plastic to a Plastivore). `/give waterbottle`, `/give emptywater` (`/give water` is the water staff).

- **The shape** (`WaterBottleShape`, drawn in code from the picture's measures): a litre bottle beside PHIZZ's, 274 mm to the 20 oz's 222; four grooves round the
  lower body, a waist for the hand, the label's panel over it, a round shoulder, the neck and cap every plastic bottle has.
- **The water** is `BottledDrink`'s, as in the others: seen through the wall, level as it tips, moving as it is moved, going down as it is drunk. Pale blue, or
  it would not be told from the clear plastic.
- **The label is a placeholder** saying WATER (`Weapons/Cans/WaterLabel.png`, drawn by `SourceArt/WaterBottle/water_label.ps1`): the picture's is another
  company's. The owner's own goes in its place: about 2.5 times as wide as it is tall, round half of the bottle and repeated behind.
- **Mine, for the owner to change:** it heals one and a half times a PHIZZ bottle, over as much longer (150 over 15 s), and opens with the bottles' sound.

Every plastic bottle is now built by `PlasticBottleParts` (the wall, what is round it, the cap on and off, the empty) and is a `PlasticDrink` (the hold of the small
bottle, moved by how much taller and wider this one is; never thrown; what is left of it). A new one is its shape, a builder of a few lines and its item.

Tests: `WaterBottleTests`, `WaterBottlePlayTests`, `CanGripPlayTests`. Pictures: `PhizzCanCapture.RenderTheWaterBottle` (`water-*.png`).
