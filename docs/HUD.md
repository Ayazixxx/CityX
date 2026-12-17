# The player HUD's unit frame

## 2026-10-14: World of Warcraft style, a close portrait, and mana

Owner, with two of World of Warcraft's unit frames to go by: "zoom in the player hud portrait in the top left so that it is just the head and a
small glimpse of the shoulders visible ... make it look like the world of warcraft version ours looks like crap. also figure out a way to include
a mana bar in the mix without it being too bunched up. make it so the mana bar doesnt appear until you unlock a spell. but i guess for now just
have it on screen from the beginning."

**The frame** (built by `PlayerHudBuilder.BuildStatusFrame`, art by `HudArt`, driven by `PlayerHud`):

- A round portrait, 104 design pixels (the canvas is 1152 x 648), in a gold ring shaded like a metal tube lit from the top left, with a dark line
  along both rims and a soft shadow inside it so the face sits in a hollow. The level is on a small dark badge in its own ring at the lower left.
- To its right a dark plate with a gold edge, its left end tucked under the ring, holding a column: the character's name in WoW's yellow, the
  health bar with its percentage, the mana bar with its percentage, and a thin stamina bar without text. The column sizes itself to its rows, so
  with no mana the plate closes up instead of leaving a gap.
- Bars are glossy (a grey gradient with a band of shine, tinted by each bar's colour) in a dark well. Health is green, a warm yellow from 75%
  and red from 25% (`PlayerHud.ColourForHealth`); mana is blue; stamina is white with a tinge of blue.
- Percentages read as WoW's do: 100 only when full and 0 only when empty (`PlayerHud.PercentFor`).
- The art is drawn in code when the HUD first appears and shared, never stored: a 256-pixel texture saved as an asset is half a megabyte.

**The portrait** (`PlayerHud.Frame`): from the top of the hair down to 1.3 head-radii under the head's centre (the chin and the tops of the
shoulders; it was 2.3, the chest), with a little margin for the circle, from 24 degrees round to the character's right so the face turns toward
the bars, lit from up and to the left of the camera. Near-black behind it (`PortraitBackgroundColour`).

**Its pose** is the plain one, always. The first portrait is taken as the world loads and its pose kept: every later portrait (a helmet put on,
a redraw) is taken in it, from the same spot. Weapons taken out never retake it. The owner kept seeing the fists up in it (2026-10-24: "there
should be no fists up pose in the portrait or any poses besides the plain one"): a punch thrown as the world loaded raised the guard for
three seconds, the first portrait caught it, and every later one copied it. Now the first pose is kept only when the body stands plain
(`PlayerLocomotion.ShowsPlainPose`: the walk/idle cycle, all but still, nothing posed over it, nothing in the hands). Any other shot only
stands in. Once the body is plain, the idle is started again (so it is at the moment a load catches it) and the portrait taken again and
kept. An ordinary load is plain from the start and is shot exactly as before (`PlayerHudPortraitCityPlayTests`).

**Mana** (`PlayerVitals`): `Mana`, `MaxMana` (100), `ManaRegenPerSecond` (4, not while dead), `TrySpendMana`, refilled on respawn.
`ManaUnlocked` shows or hides the bar; it is true for everyone for now, and is meant to turn on with the first spell unlocked (GAME_DESIGN.md:
Mana appears with your first spell). Arcane Orb and the staffs spend it (2026-10-27, docs/ARCANE_ORB.md, docs/STAFFS.md: my numbers); the older spells do not yet: what each spell costs is to be decided by how strong it is (owner).

**Tests**: `PlayerHudTests` (every piece wired, the percentages, the art painted on every piece), `PlayerHudPlayTests` (the mana bar follows mana
and hides without it, the health percentage, the character's name), `PlayerHudPortraitPlayTests` (with -Graphics: a portrait taken with the fists up is taken again once they are down; the head fills the middle of
the portrait, the shoulders only the bottom), `PlayerVitalsProgressionTests` (mana spent, refused, regained, not while dead, refilled on
respawn). `PlayerHudLookCapture` (Explicit, -Graphics) renders `Logs/CityShots/hud-frame-*.png`, each with a close-up.

## 2026-10-14: the bar of skills, bottom left

Ten round slots on the keys 1 to 9 and 0 in the bottom-left corner (owner: round icons like DC Universe Online, "just have the hotbar at the
bottom left for now"): `HotbarView`, added by `PlayerHud.Awake` and built in code. See docs/SKILLS.md.

**Not done**: a portrait of a target (WoW's target frame), buff and debuff icons under the frame, a rested or combat glow, numbers alongside the
percentages on hover, cooldown sweeps on the bar's slots.

## Update 2026-10-15: the HUD steps aside for the C menu

Owner: "make the hotbar and portrait in the top left fade away when you open the c menu". While the C menu or any page it opens is up (the
Player fly-out's Loadout, Stats, Skills and Items, Quests and Social, the map), the portrait frame (`StatusFrame`, top left) and the hotbar
(bottom left) fade out over 0.2 s and come back the same way when it shuts (`UI/Hud/MenuHudFade.cs`, added by `PlayerHud.Awake` like the hotbar,
so no scene rebuild: the frame is found by name and given a CanvasGroup; the hotbar reads the same visibility into its own, which already hid
it for the chat). Real time, so a slowed game cannot slow the fade. Test: `MenuHudFadePlayTests` (half-faded mid-way, gone, back).

ReDraw counts too (owner, 2026-10-17: "the portrait in the top left as well as the hotbar skills should go away on this redraw menu"): it is
reached from the C menu after that has closed, so `MenuHudFade.AnyMenuOpen` also asks `PlayerRedrawStarter.Active`, and while ReDraw is up
the crosshair fades too (`CrosshairVisibility`, a CanvasGroup on `PlayerHud.Crosshair`). Test: `RedrawRealInputPlayTests`.

## The crosshair is a dot (2026-10-22)

Owner: "change the crosshair to a white transparent dot". The white plus (two 16 x 2 bars) is one round dot, 5 design pixels across (about 8
on a 1080p screen), white at 55% (`GunReticleView.NormalColour`, which colours it every frame; 20% while reloading, red when the barrel is
blocked, the hit marker's ticks round it as before). Its picture is a 32-pixel circle with mipmaps (`CircleSprite.Dot`,
`UI/CrosshairDotTexture.asset`): the portrait's 256-pixel circle has none to shrink that far with. Built by `PlayerHudBuilder` with the
scene. Test: `PlayerHudTests.TheCrosshairIsASmallWhiteDotYouCanSeeThrough`.

## Menus hold the keys (2026-11-05)

Every menu that takes the keys (chat, the console, the C menu and its pages, the inventory, the map, the redraw, an item's card, the loot
window, the graffiti menu) holds the body's reader while it is open (`PlayerInputReader.Hold` / `Release`, PlayerInputReader.Holds.cs)
instead of switching it off. Switched off, the reader stopped ticking the body too, so a menu opened in mid-air hung the body there;
two menus did not know of each other, and closing one gave the keys back under the other; and a body whose reader was off counted as
nobody's, so enemies stopped coming for a player reading a menu. Held, the body goes on falling and landing with no keys read; on a wall
or a rope it stays as it is. Under the inventory the camera goes on following the body too, only its mouse and stick look held still
(`MenuFocus(cameraFollows: true)`, `ThirdPersonCamera.HoldLook`; owner, 2026-12-07: "make it so the camera follow the player still when inventory
is opened"); under the map likewise; the C menu's own shot in front of the player (`PlayerMenuCamera`) is carried along with them through its spin and after it (owner, same day: "make the map and c menu follow too"). The other menus still rest it where it is. What asked whether a menu has the keys asks `TakesKeys`. Tests: `MenusHoldTheKeysPlayTests`,
`PlayerChatTests.ClosingOneMenuLeavesTheKeysWithTheOtherStillOpen`.

**No click shoots and no E is heard in the world under a screen** (owner, 2026-12-17: "make it so the gun doesnt shoot when paused or in console when you click.
also make it so E doesnt open doors or interact with objects when typing in console or chat or paused"). Alone, the pause menu stopped the clock but left
the body its keys; now it holds them there too, as in a session. What reads E on the press itself (a car, a radio, a book, the Old Guy) asks
`InteractKey.Pressed`, which is never true while typing, under a page, on the press that closed one or in a talk. Nothing is lifted or thrown either, and
a car is not steered by what is typed.

The Escape that closes a page is not also a pause (2026-11-05): the pause menu leaves Escape alone while a menu holds the keys
(`PlayerInputReader.AnyHeld`) and in the frame one gives them back (`KeysGivenBackOnFrame`), whichever of the two read the press first.
A menu destroyed while open lets go of the keys by itself. Test: `EscapeClosesOnlyTheMenuPlayTests`.

## The C menu goes round to the front (2026-11-05)

Owner: "improve upon the spin of the "C" menu just make it spin around clockwise forward smoothly. improve upon those icons on the "C" menu
as well but keep the same idea".

- **The spin**: the camera used to slide in a straight line from behind the player to the menu's shot in front (through the body) and turn
  whichever way was shorter. Now it goes round the player on a circle, always clockwise seen from above (`PlayerMenuCameraMath.Spin`), its
  distance and height easing from the third-person camera's to the shot's (4 m in front, 1.6 m up), facing the player all the way; the
  third-person camera's aim past the shoulder fades out as it goes. It sets off and stops softly (smootherstep, `Smooth`), and the further
  round it goes the longer it takes, at an even pace: 0.25 s plus 1 s for a whole turn, so from straight behind (half a turn) 0.75 s, at most
  1.25 s (`SpinSeconds`, `PlayerMenuCamera.EaseSeconds`).
- **No needless spin** (owner, 2026-11-26: "make it so the c menu doesnt spin around if you are already looking at the front of your
  character ... no unnecessary spins"): clockwise as a rule, but with the camera already in front of the player and past the shot (within
  90 degrees the other way, `ShortWayBackDegrees`), it slides the short way back to it instead of going most of a turn round; on the shot
  already it does not turn (`PlayerMenuCameraMath.TurnDegrees`; `PlayerMenuSpinTests.AlreadyInFront...`).
- **The icons**: the same eight pictures, drawn finer (128 pixels at 16 samples each, was 64 at 9): the exclamation, a person (a round head
  with a gap above the shoulders), two people, a map pin (a teardrop with a hole), the vest, the chart, the star, the bag. They are drawn when
  the menu wakes (`MenuIconImage`, all at once in `PlayerMenuView.Awake`, the fly-out's hidden ones too, so the first press of C does not
  wait for them), so no texture is saved in the scene. ReDraw's brush is still ToolIcons' own.
- Tests: `PlayerMenuSpinTests` (from behind at four facings: clockwise all the way, never nearer than 4 m, facing the player in the second
  half, exactly on the shot at the end; no jolt at either end, longer the further round; every icon drawn with clear corners, the pin's hole,
  the person's neck). Pictures: `PlayerMenuCapture` (Explicit, -Graphics) renders `Logs/CityShots/cmenu-spin-*.png` every 0.15 s of the
  spin, then `cmenu.png` and `cmenu-player.png` (the Player fly-out open).

## The portrait's zoom is one (2026-12-10)

Owner: "i feel like the character portrait in the top left zooms out depending on either what you are wearing, hairstyle, or weapon
equipped. make it stay the same zoom i like the default zoom when you are unarmed with no outfit on keep that". Measured, the camera's
distance from the head changed with three things, and none of them now:

- **The hairstyle**: the frame reached up to the top of the hair, so each style had its own zoom (a bald head 1.65 m, dreads 1.84, the
  anime hair 1.95: 18% further off), and a hat that hides the hair zoomed in.
- **A weapon in the hands**: the head's bounds in the world are a box drawn round its own box, which sits askew on its bone, so they
  grew and shrank as the head turned; a body standing side-on with a sword out measured 8% smaller and its portrait stood that much
  closer.
- **Loading in armed**: a first portrait is only kept once the body stands plain with empty hands, so a body that loaded with a weapon
  out was framed afresh, by both of the above, every time its clothes changed.

The frame is measured off the head alone now, as a ball that is the same whichever way the head is turned (`PlayerHud.HeadBounds`,
`PortraitHeadBall` 1.197 times the head: what the old measure came to on a plain body at load, so the zoom is the one it has always had
there). Tall hair reaches the top edge of the picture and its very tips can be cut by it. The pose, the angle and what is shown are
untouched. `TheZoomIsTheBareHeadsWhateverTheHairOrWhatIsWornOrHeld`. The conversation pictures of NPCs (`SpeakerPortrait`) are a
different frame and were left alone.
