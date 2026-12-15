# Bow and crossbow

Owner, 2026-10-28: "research video game bow and arrow mechanics and put a bow and arrow and crossbow into the game. im thinking the bow you hold
right click to aim then hold click to fire and it shoots farther depending on how long how long you hold it. i think that on full charge it
should travel a large distance instantly like the bullets travel instantly but the arrow will eventually start to fall after traveling a long
distance. and the crossbow will also be right click to aim in but no hold click to fire charged shots. just reload and click to fire, reload
time should be kind of long because crossbow does big damage. the crossbow bolt also travels a long distance instantly then begins to fall ...
research video games with bow and arrow and crossbow mechanics and decide what would work best in our game. and make basic models for both of
them i will make better ones later when needed".

## What other games do (researched 2026-10-28)

| Game | Draw / load | Damage by draw | Flight | Notes |
|---|---|---|---|---|
| Skyrim ([UESP](https://en.uesp.net/wiki/Skyrim:Archery)) | full draw 0.4 s + 1.66 s / bow speed, about 1.6 s | not full until fully drawn; a fuller draw flies faster and farther | a real projectile with drop; a slower bow shoots higher with less drop | hold to draw, release to loose |
| Breath of the Wild ([Zelda Wiki](https://www.zeldawiki.wiki/wiki/Ancient_Bow), [guide](https://gamertagmythras.com/blog/zelda-breath-of-the-wild/botw-best-bows-guide)) | per-bow draw speed (Great Eagle 1.8x a Royal Bow) | none | per-arrow gravity, default -9.8; the Ancient Bow's flies straight a long way before it drops | bullet time in the air |
| Horizon Zero Dawn ([wiki](https://horizon.fandom.com/wiki/Sharpshot_Bow)) | hold to draw; a cross appears at full | a half draw is far less precise | drop over range | Handling = draw speed |
| Minecraft ([feedback post](https://feedback.minecraft.net/hc/en-us/community/posts/9754428706189-Bow-and-Crossbow-differences)) | bow full draw ~1 s; crossbow load 1.25 s | bow 1..6 (crit at full); crossbow 7-11 fixed | both fall | crossbow: load, then click; always full power |
| Apex Legends, Bocek ([Prima](https://primagames.com/featured/apex-legends-bocek-guide)) | full draw ~0.5-0.8 s | 25 undrawn, 60 full | speed and trajectory scale with the draw | hip-fire accurate |
| Valheim ([guide](https://gamever.io/knowledge-base/every-bow-in-valheim-six-weapons-and-the-skill-is-the-real-upgrade)) | 2.5 s at skill 0 to 0.5 s at 100 | max at full draw | 35 m/s arcs, 60 m/s flat | |
| Rust ([Facepunch wiki](https://wiki.facepunch.com/rust/item/arrow.hv)) | compound bow drawn 1 s, fully only standing still | crossbow 48, bows 40, headshot x1.5 | arrows drop | the crossbow reload is slow |
| Hunt: Showdown ([wiki](https://huntshowdown.wiki.gg/wiki/Weapons/Crossbow)) | crossbow reload 5.3 s | 246: a one-shot | 150 m/s, drop from 20 m | the sniper of bows |

Common to all: **hold to draw, release to shoot; damage, speed and flatness grow with the draw, full in about a second**; a crossbow is **loaded
then clicked, always full power, slower to reload, harder hitting**; arrows are real things that fall, faster ones flatter.

## What was built (2026-10-28)

| | |
|---|---|
| The items | `bow` (`/equip bow`) and `crossbow` (`/equip crossbow`), primary-slot weapons with stand-in models drawn in code (`ArcheryBuilder`: a recurve bow with a string, an arrow with a steel head and three vanes, a crossbow with a stock, a rail, a bow across the front and the bolt on the rail while loaded) |
| The bow | `BowWeapon`, held in the **left** hand. Right-click aims (the gun's aim camera; `PlayerInputReader` treats it as a gun, through `IDrawnWeapon`). Left-click held draws, aimed or from the hip; let go, it looses. A tap is the least draw (15%). Arrows are not counted (yet). **Reworked 2026-12-06**: the section below |
| The arrow | `ArrowProjectile`. Damage 18 at a tap to **55** at full draw (an AK round is 50 since 2026-11-19). Stuck arrows stay 20 s in the world, 8 s in someone. Its flight was a hitscan with the arrow shown catching up until 2026-12-06; now it is a real arrow: the section below |
| The crossbow | a gun (`PistolWeapon`, `FirearmProfile.Crossbow`): aimed and held as a rifle, one bolt, fired at once at full power -- **90 damage over an 80 m flat range**, falling past it at 65 m/s -- and then it **spans itself for 2.5 s** (`ReloadsAfterEveryShot`); no casing, no flash. Its shot is an arrow (`ArrowFallSpeed` on the profile makes the gun's hitscan show an arrow instead of a tracer). The bolt is seen leaving the crossbow's tip (`FirearmProfile.MuzzleLocal`: it has no muzzle flash to start from, and its bolt and trail first came from the camera; owner, 2026-10-29), on other players' copies too |
| The draw animation | (owner: "make the drawback animations with the string on the bow, maybe research red dead as a guide") posed in `PlayerLocomotion.Bow.cs` with two-bone IK after the Animator, the string and the arrow following the string hand (`BowWeapon.LateUpdate`); on the loose the string springs back and shivers for a fifth of a second. Lowered, the bow hung upright at the side (since 2026-12-06 it rides the back: below). The same on other players' copies (the draw is told ten times a second). **Redone 2026-12-06**: the section below (no quiver object on the back yet) |
| The spanning animation | (owner: "make a reload animation for the crossbow, maybe look at chivalry") Chivalry's, keyed over the crossbow's 2.5 s reload timer in `CrossbowSpan`: the crossbow comes off the shoulder to the low carry (`PlayerLocomotion.RifleSpanning`), dips and tips nose-down in the hand; the left hand leaves the fore-stock for the string at the bow (0-18%), hauls it back along the rail to the latch with the string's middle following the hand (18-55%), reaches over the shoulder for a bolt and lays it on the rail (55-82%; the bolt appears when the span ends), and goes back to the fore-stock as the crossbow comes up (82-100%); the ratchet of clicks and the latch's snap play with it. Chivalry plants the crossbow with a foot; ours stays in the hands (no foot pose). The crossbow otherwise uses the rifle pose |
| Sounds | made in code (`ArcherySounds`): the bow's loose (the string's slap and thump with the arrow's hiss going away; it was a plucked twang, which rang like a toy), the knock of a bow come to full draw, the crossbow's twang with the latch's clack, the creak of a draw, a thud in a body or a knock in the world, the crossbow spanned |
| Other players | `Archery` on the body (`IReplicatedAbility`): the draw (the aim and how far, ten times a second), the loose (their copy looses a cosmetic arrow from the same nock the same way at the same speed, which falls the same; the archer's machine decides the hit; the copy's hand flicks off the string and fetches the next arrow, as `LooseBow` has it) and the bow lowered. The crossbow's shots reach copies as every gun's do, its bolt shown the same way |

A draw is let down with no shot when the archer is staggered, thrown down or killed (`IDrawnWeapon.LetDown`, from
`PlayerInputReader.LetGoOfTheTrigger`, which also stops a staff's charge and a flamethrower's flame): nothing that reads the click runs
while the body is out of its owner's hands, so a bow stayed drawn and loosed by itself the moment control came back (2026-11-05).

The slingshot (2026-10-30) is a bow too: `BowWeapon` with its own profile (`DrawnProfile`), docs/SLINGSHOT.md.

## The bow reworked (2026-12-06)

Owner: "work on the bow and arrow it feels really crappy right now not sure if its the mechanics or the animations or what but it needs work.
make it feel like hanzo from overwatch or like red dead bows". What was wrong, found by reading it and rendering it:

- **The draw started with a reach to the quiver**: the first 30% of every draw was fetching the arrow, so nothing pulled for a third of a second.
- **The hit came before the arrow**: the damage landed at the click, and the arrow was shown catching up a third of a second later.
- **The arrow was drawn into the face**: from a square-on chest the string hand came across to the cheek, and this body's head is a ball as
  wide as its shoulders. From the camera over the right shoulder the head hid the bow, the hand and the whole pull.
- **Drawn with the click alone, the archer did not turn to the shot**: the arms went where the camera looked while the body faced wherever it was walking.
- **Nothing answered the draw or the loose**: no word on the crosshair of how far drawn, no thump, a hit confirmed by a tick for a hit that had not been seen yet.

What it is now:

| | |
|---|---|
| The draw (Hanzo's) | the arrow is **on the string before the click**; the draw is **all pull, full in 0.75 s** (`ArcheryRules.FullDrawSeconds`), the string quick off the rest and settling into the anchor (`PlayerLocomotion.BowPullEase`). After a loose the archer **fetches the next arrow by himself in 0.5 s** (`RenockSeconds`, Hanzo's half second); a click held through it starts the next draw the moment the arrow is there. So a full shot every 1.25 s (it was 1 s), and the first one a quarter of a second sooner. The damage is unchanged |
| The arrow (Hanzo's, Red Dead's) | **a real thing from the string on** (`ArrowProjectile.Fly`, `DrawnProfile.TrueFlight`): **32 m/s at a tap to 140 at full draw** (Hanzo's 25 and 110 at the game's 1.3x), falling all the way, swept each frame, hurting what it lands in **when it lands**. A full arrow is across 20 m in a seventh of a second: near enough at once, and a runner has to be led. It is loosed from the bow, beside the head, **at what the crosshair is on** (`ArrowFlight`): tilted up by exactly what it falls on the way, so within the draw's flat range (12 m at a tap to **60 m at full**) the crosshair is where it lands, as before. Past that it is loosed as for the end of the range and **falls short**: a long shot is aimed above its mark (a full arrow is about a metre low at 100 m). What is between the camera and the archer is not aimed at (`ArrowProjectile.SeenAlong`) |
| The hit confirmed | when the arrow lands (`ArrowProjectile.Landed` to `GunShot.Arrived`): the hit marker and its tick, a kill's its own, with no second thump. The loose itself kicks the camera a little (0.45 degrees at full draw: the string's thump, not a recoil) |
| From the hip | left-click alone draws and looses, the camera left out wide. The archer turns to the shot as when aiming and stays turned until the next arrow is on the string (`IDrawnWeapon.Raised`); the bow stays up through that (`BowWeapon.AfterLooseSeconds`) |
| Letting the string down (Red Dead's) | right-click let go with the click still held for a quarter of a second (`LetDownSeconds`): no shot, the arrow stays on the string, and the next draw waits for the click to be let go. Both buttons let go together is a shot |
| The crosshair (Hanzo's) | two brackets either side of the dot close in on it as the string comes back and turn gold at full draw (`GunReticleView.ApplyDraw`) |
| The camera | the view closes in by 4 degrees over the draw, on top of the aim's zoom or from the hip, and springs back out as the arrow goes (`ThirdPersonCamera.DrawShare`) |
| The stance | **the arrow's line runs beside the head**: from an anchor outside the right jaw (`BowAnchor`, in head radii) along the aim. The torso turns **side-on**, the left shoulder leading (35 degrees aimed, 52 at full draw) and the head turned back along the aim; the bow arm reaches across to the line, all but straight at full draw, the bow **canted 15 degrees** in the fist with the arrow lying on top of the fist; the string hand's first three fingers are **hooked on the string** (`BowHook`, the nock in the fingers' first joints), its forearm behind the arrow. Aimed, the bow is held in close; **the draw pushes the bow out as the string comes back** and opens the shoulders. The arrow was lengthened to 0.95 m (0.78) to reach a straight bow arm; the crossbow keeps its 0.78 m bolt (`Bolt.prefab`) |
| The loose and the next arrow | the fingers open and the hand flicks straight back along the line, carries on over the shoulder to the quiver, and brings the next arrow forward to the string (`BowRenockSeconds`, the arrow in the hand from the quiver on and turning onto the bow as it comes); the bow arm and the shoulders ease back in meanwhile |

My choices, not the owner's words: every number above; keeping the damage and the flat ranges; the crosshair landing exactly within the flat
range (the owner's 2026-10-28 shape, and the slingshot's 2026-11-16 ask) rather than Hanzo's drop from the first metre; no slowdown while drawn
(Hanzo walks at 70%; the owner wants none, 2026-11-13) and no stamina or sway for holding a draw (Red Dead's); headshots since 2026-12-15, docs/FIREARMS.md (it had none then
for any weapon). The slingshot keeps its instant hit and its own hold; it shares the let-down.

It is still posed by code (two arms by IK round a fixed line), not a Blender clip: the hands have to stay on the grip and the string at any
aim, which IK does exactly. The legs are the gun's aim stance and walk. If it still reads as stiff in play, the next step is a clip for the
trunk and legs under these arms (docs/SWORD_FULL_BODY.md's way).

Not yet: a quiver on the back (and ammo for the bow), a foot on the crossbow's stirrup, the owner's models.

## On the back, and a plain longbow (2026-12-06)

Owner: "can you make it so the bow is on his back and he grabs it when you hold right click or hold click, or just press click i guess. and
make him hold it properly", and, with a picture of a plain wooden longbow: "make the basic bow look like this instead of having that divot in
the middle".

| | |
|---|---|
| On the back | not wanted, the bow **rides the back** (`BowWeapon.OnTheBack`, a `BackCarry` on the spine bone as the Giant Boomerang's): flat against it, slanted 30 degrees, the top limb over the left shoulder and the bottom by the right hip, the belly of its curve toward the left hip so **its grip lies behind the left of the waist**. Both hands are empty and open. It is down whenever it is not aimed, drawn or just loosed (`AfterLooseSeconds`, 0.55 s): there is no carrying it in the hand any more |
| Taking it | right-click, a held click or a tap **takes it in 0.3 s** (`PlayerLocomotion.BowTakeSeconds`): the left hand reaches behind the waist to the grip (the first 40%, `BowReachBy`), closes on it, and swings the bow round the left side up to the aim, turning it as it comes, while the right hand goes by the quiver and has **an arrow on the string a moment before the bow is up**. Putting it back is the same backwards. On other players' copies too: it is all in the body's pose, driven by the same word of the draw |
| The click while it is on the back | **held**, the draw starts the moment the bow is up (so a full shot from the back is 1.05 s, from the aim 0.75 s as before). **A tap** let go before it is up is remembered and looses the least draw the moment it is (`BowWeapon._clickWaits`); no arrow ever leaves a bow on the back |
| The bow | **one even curve** from tip to tip, deepest at the grip, the tips back on the string's line: no forward-bulging limbs with the grip sunk between them. Pale orange wood, a brown leather wrap round the middle, a dark string (`ArcheryBuilder.OnTheStave`, `BowWood` / `BowLeather` / `BowStringDark`). The string now rests **0.26 m behind the grip** (`PlayerLocomotion.BowNockBehind`, it was 0.08), so aimed with the string not drawn the string hand sits a forearm behind the bow hand instead of against it |

My choices, not the owner's words: which way it slants and where the grip lies (so the left hand can reach it); 0.3 s; that it goes back on
the back as soon as it is not in use rather than being carried in the hand for a while; the bow's colours read off the picture, its depth
(0.26 m over 1.7 m of bow) and thickness.

Not done: the hair is not tucked under it as it is under the Giant Boomerang (`BackClip`); a jetpack, a cape or a parachute pack on the back
shares the place with it and they will cross; "hold it properly" was read as the above (a real grab, a closed fist on the grip, the hands
apart) and the aimed and drawn stance was left as it was.

## Tests and pictures

`ArcheryTests` (the bow on the back lies behind the trunk with its grip in the left hand's reach and clear of the head; the draw buys range, damage and speed up to full; Hanzo's draw and the arrow fetched by itself; an arrow comes down on its mark
at every draw and height; the mark is what the crosshair is on within the flat range and the end of it past; a bolt hits harder and further and
reloads longer; the crossbow's profile), `ArcheryPlayTests` (the bow rides the back until the left hand takes it for the aim, and is put back; a click with it on the back takes it, and a tap is loosed once it is up; a full arrow takes its time and hits what the crosshair is on when it lands; a tap
is a weak lob that still comes down on the crosshair; past its flat range the arrow falls short; the hit is confirmed at the landing; the next
arrow is fetched before the next draw; letting go of the aim lets the string down; the archer stands side-on and draws beside the jaw, clear of
the head through the whole cycle; from the aiming camera the bow and the string hand show past the head; the crossbow fires at once at full
power then spans for 2.5 s; a copy takes its bow off its back, draws with the archer, looses an arrow of its own and puts the bow back), `HeldClickLetGoPlayTests` (with the real mouse: a
draw from the hip turns the archer to the shot), `GunReticleViewPlayTests` (the draw brackets, the landing's marker),
`ThirdPersonCameraPlayTests` (the view closes in with the draw), `ArcheryCapture` (`Logs/CityShots/archery-*.png`: on the back standing and running, taken off it frame by frame, aimed, drawing, drawn,
through the loose, aimed up and down, from the hip, each from the side, the front and the game's own camera).
