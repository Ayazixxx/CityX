# The baseball bat's swings (2026-11-27)

Owner, with a screen recording of Saints Row The Third's baseball bat (`Downloads/2handedmeleeweightguide.mp4`, 17 s): "i want to improve that
animations/feeling of weight with the melee weapons ... it alternates directions and has a much better feeling of weight that ours, it also moves you
forward with the legs animated properly showing movement in the lower body instead of just gliding forward. i want you to try to replicate this whole
swinging animation the best you can with our baseball bat ... this will be a animation we can use for most two handed blunt weapons and maybe some
bladed weapons as well ... lets just make it look good with the baseball bat first", and of its last part: "how it looks when click is being pressed
while moving ... try to recreate that part in our game as well". Then, with five frames of the bat hanging in one hand: "work on the grip too make
sure he is gripping it properly and know that there are parts of it where he holds it in 1 hand for a bit like here".

Only the bat has these so far. The wood plank and the sledgehammer still swing as the greatsword does.

## What the recording shows

Split into its 523 frames (30 a second) and read frame by frame. Three parts: three swings standing (frames 1-81), eight more (111-278), and three
single swings on the run (311-523).

- **Two swings, back and forth.** Right to left, then left to right, for as long as the click is pressed: no third blow, no finisher. A blow lands
  every 0.5 to 0.75 s.
- **Right to left** (frames 9-28): from standing, the body turns right round to the right and sinks deep in the knees, the bat tucked back along
  the right side, in a tenth of a second; then the barrel comes right round behind and out to the right, through the front at shoulder height, and
  on round to the left, the body rising tall through it: three quarters of a turn in 0.15 s, the blow 0.22 s after the first movement. It carries on
  down to the left hip, and then **the left hand lets go** and the right hand alone lets the bat swing back to hang low on the right, the left
  arm bent up before the chest (frames 23-33, 72-76: the owner's five).
- **Left to right** (frames 33-56): the bat is taken across low to the left hip, the body bent over it; the right foot lunges forward and the bat
  comes up and across the front at head height; it wraps on round to the right side, where it ends tucked back as the first swing started. The next
  swing goes straight from there, with no wind-up of its own.
- **The legs**: every swing is a step. The left foot is forward for the swing and the right foot lunges through for the backswing, so the two walk
  the body forward.
- **On the run**: one click is the right-to-left swing, thrown without stopping; afterwards the bat hangs in the right hand for a few strides.
- Before and after, their character carries the bat low in one hand; ours carries it in both, as before (not asked for).

## What the game does

| | |
|---|---|
| Left-click | **The swing** (right to left), then **the backswing** (left to right), back and forth for as long as the clicks come. A blow about every 0.62 s. |
| The swing | A batter's coil, 0.24 s: the chest turned right round to the right, the knees bent deep, the bat up and back over the right shoulder. The left foot strides, the hips unwind first, the shoulders after them and the barrel last and fastest, right round the right side and through the front at head height as the body rises; it lands 0.35 s after the click. The left hand lets go as it comes through, and the right arm carries the bat on round to the left hip, the barrel up behind. If no click follows, the bat swings back down across the front to hang low on the right in the right hand alone, the left arm bent up before the chest, and then both hands take it up again. |
| The backswing | The bat taken round behind on the left, the body sunk over it; the right foot lunges through and the barrel comes up through the front and on round to the right, into the swing's own coil, which is held: the next swing goes from there. |
| The step | 0.50 m for the swing, 0.65 m for the backswing, on feet that stride and stay planted (the body is not slid). |
| On the move | **Swing mode, stepping in** (owner, 2026-11-28: "the clicking swing while moving feels bad and the animation looks bad", then "im fine from drifting away from saints row, do what you think would be best"). A swing takes the whole body, legs and all, until its blow is over (0.43 s in); the keys do not move it then. Standing, it takes its own short step. Thrown on the move it **steps in and plants**: whatever pace the body came in at, the swing takes it at a walk's pace (4 m/s; from 5.5 m/s, a sprint's 7.5) and brakes it to a stand by the end of the blow (`SwordStrikes.SteppedInShare`: the pace times 1 - (t / 0.43)^2), so it covers the same ground every time, 1.1 m out of a walk and 2.1 m out of a sprint, nearly all of it by the blow: the blow lands the same way ahead of where it was clicked and can be placed. With the blow over the keys have the body again (`KeysBackAt`; it was 0.62 s), unless the next swing is already clicked for: then the swing keeps the body until that one chains, at 0.62 s as before (handed to the keys for the fifth of a second between, the walk's legs took over and gave straight back, and the feet skated). Held on someone (the swing's lock, docs/MOVEMENT.md) the step closes on them only to 1.6 m, eased to it (`MeleeLock.ClosingRate`), the pace the body came in at braked with it. A swing chained on is the standing one, unless the body has been walked on since the last blow (then the walk's step-in); never the sprint's. At a sprint the bat does not have the greatsword's running attack: it opens with its swing. **History**: 2026-11-27 the swing carried the pace it came in at on through, a quarter faster by the blow (out of a sprint 3 m to the blow, 5 m before the keys came back, on strides drawn out or in to fit), made after the owner said of a first version that stood the body still at the blow "the momentum just stops when moving and clicking swing thats not what i want. if you swing while moving it should get a little boost". If the plant reads as that again, the brake in `SteppedInShare` is the place. **On the move the legs stride**: see "The feet" below. |
| Held click, right-click, dash | As before: the two-handed heavy slam, the guard, the dash. |
| Damage, stamina, stun | Each swing costs and does what the two-handed chain's first two cuts did (22 stamina, 1.23 and 1.29 times the bat's blow), stuns 0.66 s (longer than the next takes to arrive, as the swords' lights do). The chain of three's finisher is gone with the third blow; with a blow every 0.62 s the bat does a second about what it did. My numbers (`SoulsSwordCombat.BatLight1`, `BatLight2`). |

## No trail, and the walk

- **No trail** behind a bat's swing (owner: "get rid of the bat swing trail i want to see how it looks with no trail"): `SwordPoseDriver.ShowTheCut`.
  The other weapons keep theirs.
- **Walking with any two-handed weapon** (owner: "it doesnt feel timed properly and it looks like he is stepping angled to the left. make it so he
  walks straight"): the two-handed set walked on Mixamo's `2hsw_walk`, whose feet swung 24 degrees to the left of the way the body went, whose left
  foot landed 6 cm wide, and whose stride took 1.14 s where the plain walk, re-timed to the ground it covers, takes 0.77. It now plays the plain
  walk's, run's and backward walk's very clips, the carry posing the arms over them (`PlayerRigBuilder.AddSwordLocomotion`), so the legs are the
  plain walk's exactly (`TwoHandedWalkStraightPlayTests`). The one-handed sword's own walk is baked from the older, slower walk (1.03 s): not
  touched here.
- **Carrying a weapon costs no pace** (owner: "thats not a fun game mechanic, having carrying a weapon be a punishment on your speed. only for
  super heavy weaponry like giant minigun or something, and even that you can upgrade your movement speed to counteract"): nothing slowed a body for
  what it carries (only a held guard and a gun's aim do); the same test now measures it, 3.97 m/s with the bat and without.

## The feet (2026-11-27)

Owner: "the feet kind of glide across the floor in some of those bat swing animations especially moving to swing hits. try to match the foot/leg
movements of those saints row vids i sent those were good", "look at the walking to step specifically, the third clip in that video", "just study how
it moves with the player it registers as if their legs are making them move instead of gliding across the floor".

**What the recording's swing on the run does** (frames 343-370 and 476-511, every frame, and the ground's speed under him measured from the road's
texture): the stride he is in goes straight into the swing. A foot comes down ahead as the body turns and sinks deep over it, the other leg trailing
long behind; that leg kicks up behind and comes through as the body rises into the blow; he lands low and wide with the bat round at his left hip.
The ground goes by at his run's pace through the coil, half as fast again as the blow lands, and at about half that pace after. (Their planted foot
does slide in the follow-through: ours does not.)

**What was wrong, measured** (`BatSwingPlayTests.WhileASwingHasTheBodyAFootThatIsDownStaysOnItsSpot`: how far a foot that is down on the ground is
dragged over it). A swing thrown on the move played the standing swing's legs, one half-metre step, on a body carried five metres: the feet slid
3 m out of a walk and 7 m out of a sprint, every swing, and stood still under a body going at a sprint for the swing's last 0.4 s. Standing they
slid 0.6 m a swing: at the start and the end, and in every swing chained on another, whose clip ran a frame ahead of the step that moves the body.

**What it does now.**

- **A swing thrown on the move is its own attack**, the same swing over legs that stride: `bat_swing_walk`, `bat_swing_run`, `bat_backswing_walk`
  (`SwordStrikes.IsBatOnTheMove`, picked by the pace the body came in at, `BatAtPace`: standing under 2 m/s, the walk's legs from there, the
  sprint's from 5.5 m/s; the backswing is only ever chained, at a walk at most). **A batter's stride at the end of a walk or a run** (2026-11-28,
  with the step-in): the foot in the air comes down under the coiling body (0.12 s); the front foot (the left for the swing, the right for the
  backswing, as standing) strides through and is planted ahead before the blow (0.29 s; 0.31 out of a sprint, from a short bound), the body
  braking onto it as the bat comes round; then the back foot is brought up. The feet stand a hand wider than standing (27 cm out). (Before:
  2026-11-27 two long strides a swing at the pace carried on, a bound through the blow; before that three quick steps with the feet 18 cm out,
  owner: "the moving swings came out bad", "the legs moved a bit rapidly".)
- **The clips' feet stand on the ground the game takes the body over.** The step-in's pace is one formula (`SwordStrikes.SteppedInShare`, and
  `SteppedInSecondsWorth` for the ground covered), and `bat_pose.py` plants the feet by the same one (`seconds_worth`: keep the two in step;
  `BatSwingOnTheMoveTests` checks the clips against it). The stride is the clip's own: the body always steps in at the pace the clip is made
  for (2026-11-27 it went at the pace it came in at, and the stride was drawn out or in to fit, 0.4 to 1.4 of the clip's). It is drawn in only
  for a body stopped short of where the step takes it: a wall, somebody held on (`SwordPoseDriver.StrideNow`).
- **A foot that is down stays where it came down** (`PlantedFoot`, `ClipFootfalls`): each clip names the moments its feet lift and land
  (`ev_lift_l`, `ev_plant_r`... markers, exported as events), and while a foot is down the leg reaches to the spot it landed on, whatever the body
  does over it. That takes up the frame between the two clocks, the blend from the stance before, and a pace a little off the clip's; a spot the
  body has left more than 0.35 m behind is drawn along. The standing swings name their footfalls too.
- **The step-in is the body's own movement** (`PlayerLocomotion.CarryAt`), not a push on top of a body told to stand: the Animator's walk goes
  on under the swing's legs as the body does.
- **The legs are the swing's until the keys have the body again** (`SwordStrikes.KeysBackAt`, 0.43 s: as the blow is over), then the walk's or
  the run's if it is moving. Left standing, the clip's own legs bring the back foot up beside the front one.
- A clip that has ended holds its own last frame (it held the first frame of the clip baked after it: with five clips in the file, a foot in the
  air).

Measured now: 0 to 5 mm of slide while a swing has the body, standing, walking or sprinting, one swing or three, and on another player's copy.

Still there: for about a tenth of a second as the run's own legs take over from the swing's (and as the first swing takes over from the run's)
the legs are a blend of two strides that are not in step, so a foot can skim low for a few frames. The moving swings' legs are still built by
hand from footfalls, not from a person moving (the heavy is): recorded clips of a stepping and a running two-handed swing would replace them.

## The heavy: the owner's recorded strike (2026-11-27)

Owner, with Mixamo's "Baseball Strike" and "Baseball Idle": "use this strike animation for the heavy attach for the baseball bat. there is a few
frames as the end where he is just stumbling around after swinging cut that out. i also included this idle animation that you can use for the charge
if you think it would be good may not be necessary at all though you decide".

- **What is used**: frames 1 to 52 of the strike (30 a second): the stance, the front leg lifted and held coiled, the stride, the bat low and level
  through the front (frame 29), the finish over the left shoulder, the bat let down. From frame 67 he lets go with a hand and staggers off: cut.
- **The idle is not used**: the heavy has no charge to fill. A held click becomes the heavy as soon as it has been held `HeavyHoldSeconds`
  (`SoulsSwordCombat.HoldIntoHeavy`), as every weapon's does; the strike's own leg lift is its wind-up and its tell.
- **How it is made**: `SourceArt/Bat/bat_heavy_read.py` reads the recording once into `bat_heavy_recording.json` (his hips' and chest's turn,
  lean and tilt, where his hips stand and sink, each foot's place, the right palm and the bat's way across both fists' knuckles), turned so he
  strides at what is straight ahead (a batter hits the way he strides). `bat_pose.py` (`recorded_heavy`) makes a key of every second frame and
  our arms are solved onto our bat as for the swings. The recording's FBX is not kept in the project; re-read it to change the frames used.
- **The wind-up, a batter's load** (owner, 2026-11-28: "the right arm doesnt bend how i want it to in the heavy swing", "its bending the wrong
  way", "the elbow shouldnt be facing upward", "make the bat above the shoulder during the windup not under it", with stills of a batter's load
  to go by for the elbows only, not the whole pose): the hands just in front of the right shoulder, a little below it (`HEAVY_LOAD_FROM_SHOULDER`),
  the right elbow held hanging straight down under the hands (`HEAVY_LOAD_R_ELBOW`, said firmly: owner, "just make the right elbow bend the
  other way"), the forearm rising from it to the bat; the bat back over the right shoulder, above it, 40 degrees up
  (`HEAVY_LOAD_PITCH`). It comes up out of the carry by the front (`HEAVY_LOAD_CONTROL`) and drops into the swing by the right side
  (`HEAVY_DROP_CONTROL`). Before, our swing's coil held the hands out at arm's length: both elbows locked straight (160 degrees, the most the
  rig gives), the bat flat behind the head. Every bat swing's elbows now bend downward, at most 20 degrees up from level (`ELBOW_UP_FREE`).
- **Past the blow, clear of the body** (owner, 2026-11-28: "the bat clips through the body at the end after the swing"): just past contact the hands are
  held 22 cm further out before the chest (the handle went 17 cm into the belly); round into the finish, the bat pointing back past the turned chest,
  they are held 20 cm off to its left side and 10 cm up (it went 14-20 cm straight through it); let down, 12 cm further out
  (`HEAVY_PAST_*`, `HEAVY_WRAP_*`, `HEAVY_END_*`). Left: the handle touches the belly by 5 cm on the way back to the carry, as before.
- **The arm off the bat gives way to it** (owner, 2026-11-28: "the bat clips through the left arm/bicep. make it rest against it not go through"):
  wherever the bat would go into the arm that has let go of it, the arm is moved to the side of the bat away from the body until it just touches
  (`FREE_ARM_RADIUS`, `_bat_against_arm`; every bat swing). The build reports the bat's room off that arm ("free arm"); the heavy's is 0 to 1 cm.
  Its elbow folds to about 48 degrees for a moment as it gives way.
  Still open: the left arm stays nearly straight in the load (the stills have it bent across the chest).
- **Where it differs from him, and why** (our body is a cartoon one, wider, with a bigger head): through the swing his hands are held 1.3 times as far out
  from his hips, and his chest turns 25 degrees further into the finish; the left hand lets go after contact and the right finishes alone
  (frames 31 to 50), as our swing does: with both hands on, his arms folded across our wider chest went into it. Back to the carry by way of the front.
- **Timing** (`SwordStrikes.TimingOf(BatHeavy)` = bat_pose's `_heavy`): 0.45 s into the leg lift, held 0.35 s there (the heavy's pause at the top),
  0.13 s to contact (0.93 s in), the finish 0.56 s, held 0.20 s, 0.35 s back. A two-handed heavy's damage, poise and stamina (`SoulsSwordCombat.BatHeavy`).
- **The body**: it does not take the body as the lights' swing mode does (keys stay the player's); its legs are the clip's only standing, the
  walk's or the run's when moving.
- **Other players**: told by its name, `bat_heavy`, as every swing is (`BatSwingPlayTests.AnotherPlayersCopyThrowsTheStrikeWhenToldItsName`).
- **OPEN**: coming back to the carry, as the left hand takes hold again, the left arm brushes up to 11 cm into the chest, and in the finish the
  handle passes 2 cm from the body (the swings keep 6). `SwordArmsClearPlayTests` holds this one move to no worse than that.

## Hitting thrown things back (2026-11-27)

Owner: "make it so baseball bat deflects projectiles like bricks and rocks, not glass bottles those just shatter if. but make it so it deflects when
swung and making contact with a thrown rock or brick. blocking just blocks it maybe bounces it back a little but swinging actually deflects it back like a
baseball hit".

- **Swung** (`BatDeflector`, on the body holding a bat, on the machine that plays it): while a swing's blow is live (light or heavy) the bat is traced
  from last frame's line to this one's; anything thrown whose middle it passes within 35 cm of is struck. A **brick or a rock** flies back the way
  the batter faces, 8 degrees up, at the speed it came times 1.25 and never under 18 m/s, as the batter's own throw: it hurts whoever it reaches,
  its first thrower too, and lands to be picked up. **Glass and drinks** burst on the bat.
- **Guarded** (the guard held up, not swung): a thrown brick is stopped as any blow is (a guard lets a fifth through: 2.5 of the brick's 12) and
  drops by the batter with a little bounce back (`ThrownBottle.KeptOffAHit`).
- **Other players**: the brick sent back is a throw like any (`BottleThrower.Thrown`: their copies fly it and hurt no one); and every machine is told
  the old throw was struck (`BottleThrower.StruckOutOfTheAir`: its thrower's session id and where), and takes its own of it out of the air there
  (bursts it, for glass), so its thrower's machine does not land it as well. A throw that reaches the batter on its thrower's screen before the word
  arrives can still land there (a few hundredths of a second).
- Tests: `BatSwingPlayTests.Deflect.cs`.

## Aimed by the keys (2026-11-28)

Owner, with a clip of Saints Row's bat (a swing, then D held, and he turns during it): "make it so, like saints row, the bat swing will change
directions if you are holding wasd keys ... if you are holding any of the wasd keys and click, it will swing in that direction. same if you press
any of those keys and click at the same time. you can also do aw or wd and other combinations for a diagonal aimed attack. also make it so if you
click swing but then hold a directional key after, then it will turn in that direction if you arent already that way". (Searched: nothing written
on how Saints Row's melee reads the stick; the clip and the owner's words are the spec. In the clip the turn is about a quarter turn in a third
of a second, through the follow-through.)

- **The click** (`PlayerInputReader.TickSoulsSword`): with movement keys (or a stick) held, the swing, and the heavy a held click turns it into,
  goes the way they walk the body from the camera (`SwingAim.FromKeys`: W ahead, D right, A left, S back toward the camera, two keys between);
  with none, where the camera looks, as before. The body turns into it through the wind-up as into any swing (`SwingTurnDegreesPerSecond`).
- **Keys held while it plays** steer it (`SoulsSwordCombat.SteerSwing`, `SoulsSwordCombat.KeyAim.cs`): still winding up, the swing turns to the
  new way; cutting or recovering, the body comes round at 300 degrees a second (`RedirectDegreesPerSecond`), its carry going on the new way and
  its planted feet staying put (a pivot). Until the swing is over the body faces where it goes: the walk under it is not turned back to the
  camera (`SwingAim.Reframe`).
- Locked on (Tab), the target has the swing. Only the bat: swords still swing where the camera looks.
- **Other players** see the body turn as they see any turn of it.
- Tests: `SwingAimTests`, `BatKeyAimRealInputPlayTests` (real keys and clicks), `NetworkedPlayerStateSyncPlayTests.ABatSwingTurnedByTheKeysTurns
  OnAnotherPlayersScreen`. Pictures: `BatSwingCapture.FilmTheSwingTurnedByTheKeys` (`bat-turn-*.png`).

## Where it differs from the recording, and why

- **The coil holds the bat up over the shoulder, not flat along the side**, and **the blow lands with the hands low and the barrel rising**, not
  level at the shoulder. Our fist holds a handle square across the palm, and the body's arms are short for its trunk: with the bat flat at the side
  or level at the shoulder the forearms had to turn right round on themselves (measured: 140 to 170 degrees of twist). The poses used are the ones a
  search over every place the hands could be found easy for both arms.
- **The left hand lets go a little sooner** (as the bat comes through, not at the left hip), and **the bat ends up behind the left hip pointing
  up, not down**. Held in both hands down at the left hip, the right forearm was wrung; and our bat is 2.2 m long on a 2.6 m body, so pointing down
  from the hip it goes into the ground.
- **It is a little slower into the blow**: 0.35 s against 0.22 s. The shared rule for every light is a wind-up of at least 0.24 s, so it can be seen
  coming by another player (`SwordStrikesTests`).
- **Each swing is its own clip, starting and ending as the bat is carried**; a chained swing is crossfaded into over 0.12 s from wherever the last
  one is. The backswing's end is the swing's coil, so that join does not move; the swing's end (the right hand at the left hip) is near the
  backswing's wind-up.

## How it is made

`CityX/SourceArt/Bat/`, on the game's own skeleton in Blender, headless:

`"C:/Program Files/Blender Foundation/Blender 4.2/blender.exe" --background --factory-startup --python CityX/SourceArt/Bat/bat_build.py -- --sheets <folder> --export CityX/Assets/CityX/Character/Resources/Bat/BatMotion.json`

- `bat_hold.py`: the bat in the hands as the game holds it (the two-handed hold: the handle across the palm, the right fist 20 cm above the left), at
  the owner's size (`WeaponGrips.asset`, 1.4).
- `bat_pose.py`: each swing's keys, and the three swings on the move (`on_the_move`: the standing swing's keys over strides written as where each foot comes down by the body). Each swing's keys: A key is one moment: where the handle is under the right fist, which way the bat points (a heading that keeps
  counting as the bat goes round, and a pitch), the hips' and the shoulders' turn, the lean, how far the hips sink, whether the left hand is on the
  bat, and the feet as steps on the ground (`SourceArt/planted_feet.py`). **Both arms are solved onto the bat**: each fist may sit anywhere round the
  handle and each elbow anywhere round its arm's line, and the way through the whole swing is taken that bends the wrists and turns the forearms
  least and changes least from frame to frame. The build prints, for each swing, the worst wrist bend and forearm turn, the tightest elbow, and how
  near the bat comes to the head, the trunk, the legs and the ground.
- The clips are the whole body (18 bones, arms included): `Resources/Bat/BatMotion.json`, one segment a swing, named as the attack is, with each
  foot's lifts and landings as events. `--views side --cell 400 --every 2` writes a close strip of one view.

In the game (`SwordStrikes.Bat.cs`, `SwordPoseDriver`, `SoulsSwordCombat`):

- `SwordStrikeKind.BatSwing`, `BatBackswing` ("bat_swing", "bat_backswing"), their timing and step in `SwordStrikes`; the keys there say what the
  game and the clips must agree on (the timing, the step, the body's turn), and nothing poses an arm from them.
- A weapon swings them when it is marked a bat (`SwordWeapon.Bat`, set by `BaseballBatBuilder`; `ISwordBlade.IsBat`). To give them to another
  two-handed weapon, mark it in its builder and rebuild it: the clips were posed for the two-handed hold every such weapon shares, but check its
  length against the ground and the head first (the plank is 2.0 m, the sledgehammer's head is heavy at the end).
- Under the clip the arms are the carry's (`SwordStrikes.ArmsCarried`): the clip fades in over the bat as it is carried and back out to it. (A
  one-handed sword's clip fades over the Animator's own arm instead, which is its carry.)
- The left hand's reach onto the handle (`PlayerLocomotion.ApplySupportHand`) stands aside while a clip has the arms, so the clip's left hand is on
  the handle by its own pose, and off it where the swing lets go.

## The grip

Owner, of close pictures of the fist on the handle: "looks like its not gripping the bat properly, make the thumb wrap aroundthe other side like an
actual grip, its just in a gripping position with the thumb clipping through", then "they shouldnt be sticking up like this make them wrap around it
cleanly. research hand + finger ik this should be basic for us now".

**What was wrong.** Every handle was held with one fixed fold of the fingers (`FingerAmounts.Wrap`: 55 and 50 degrees a finger), whatever the
handle's thickness: on the bat's (3.3 cm in radius under the right fist, measured) the fingertips stood off the wood. The thumb, modelled lying
out along the handle, folded across the palm and into it. And the left hand, reached onto the handle by the support hand's IK, had the handle's
line put through the middle of its palm (measured as carried: 7 mm off the wrist's own line), not under it, so nothing could close on it.

**What games do** (research, 2026-11-27): three ways. A hand pose made by hand for each kind of grip, the commonest for weapons
([Unreal forum, hand IK with different grips](https://forums.unrealengine.com/t/hand-ik-with-different-grips/1318018)); a limit set by hand on
each finger's curl for each thing held (VRTK); or each finger joint folded until it meets the thing, worked out from collision
([Meta's Interaction SDK, procedural grab](https://developers.meta.com/horizon/documentation/unity/unity-isdk-touch-hand-grab-interaction/),
[Reality SDK's procedural grips](https://beyond-sandbox.gitbook.io/realitysdk/documentation/interactable/adding-grips); the idea is Rijpkema and
Girard's [grasping paper of 1991](https://www.ece.uvic.ca/~bctill/papers/mocap/Rijpkema_Girard_1991.pdf)). The toolkits say the third suits plain
props and that hand-made poses are still best for triggers and special holds.

**What the bat does now.** A handle is a round bar, so the third way can be worked out exactly from the hand's own shape, with no collision:

- `HandleGrip.Around(place, line, radius)`: each finger's root bone folds until the finger meets the bar, then its tip bone folds until that meets
  it (sunk 5 mm into the wood, so it reads as held); each finger its own length, so the ring and the little finger fold by their own amounts
  (`FingerAmounts.RingRootExtraDegrees`...). The thumb goes round the handle's near side, opposite the fingers: of sixteen ways of swinging its two
  bones round (`FingerAmounts.ThumbForward`, `ThumbTipForward`), the one whose bones, folded until they meet the bar, end furthest round under it.
- `BatGrip` (on the bat's prefab) measures the handle's real thickness under each fist off the bat's own model, at the size it is now, and gives
  each hand its folds: the owner's size slider keeps the hands on it.
- `PlayerLocomotion.FistTheSupportHand`: the left hand holds the handle as the right one does, mirrored: its wrist is put where the handle lies
  under the palm with the thumb up it, by going round the arm's reach and the hand's turn three times.
- In the swings' clips the left fist is placed the same way in Blender, so the fingers close the same on it there.

Only the bat has this so far. Every other handle (the swords, the staff, the sledgehammer, the machete, the bottles) still has the plain wrap, and
every other two-handed weapon's left hand still has the handle through its palm: `HandleGrip` takes any round handle, so they can follow.

## Other players

Nothing new is sent: an attack travels by its name, as every swing does, and a copy plays the same clip on its own body
(`BatSwingPlayTests.AnotherPlayersCopySwingsItWhenToldTheSwingsName`). A swing on the move has its own name, so the copy strides too; it takes
the stride's length from how fast its own body is going, and keeps its feet where they come down as the owner's does
(`AnotherPlayersCopyStridesThroughASwingThrownOnTheMove`). The owner's Animator is told the pace the swing carries it at, so the copy's is.

## Tests

- `BatSwingTests` (EditMode): two swings, each a clip of the whole body as long as its timing, no bone flipping between frames; the chain of two, the
  heavy still the slam, the stun outlasting the gap, a blow every 0.6 s; the coil turned away and deep, the rise through the blow; the barrel laid
  back behind the body in the coil, more than half a turn swept into the blow, pointing ahead as it lands; both fists on the handle through every
  blow, the left one off it after the swing and on again by the end, the bat hanging low on the right between; the bat out of the head, the trunk
  and the ground on every frame; a foot stridden ahead at each blow; each clip ending as it began; on handles of three thicknesses every finger closed onto the wood (not in it, its end not standing
  off it) and the thumb on the near side, bent round under (and a plain wrap's thumb in the wood still).
- `BatSwingPlayTests` (PlayMode, the real body): mashing the click throws swing, backswing, swing, each 0.62 s after the last and each stepping the
  body forward, the barrel's end 2.7 m ahead and 2 m up at each blow, both hands on the handle from the coil through the blow; after one swing the
  bat hangs in the right hand alone and both hands carry it again; swung at a sprint the swing takes the body, legs and all, carries it on a
  little faster (over 1.1 and under 1.4 times the sprint), never under half the sprint's pace, and with the keys still held the run goes on after;
  another player's copy swings both. **The feet**: standing, at a walk and at a sprint, one swing and three mashed, a foot that is down slides
  under 5 cm a swing while the swing has the body (it is 0 to 5 mm), and on the move a foot comes down at least three times a swing; another
  player's copy, moved as its owner's body is, strides through the walking swing with its feet as still.
- `BatSwingOnTheMoveTests` (EditMode): which swing each pace throws, each one's name travelling, its timing the standing swing's; the ground a
  carried swing covers is its pace summed; in each clip every foot comes down ahead of the body, stands on one spot of the ground the game
  carries the body over (within 8 cm, heel rolling), and is behind it when it lifts; when a clip's feet are down (`ClipFootfalls`); a foot kept
  on its spot, drawn along when too far, eased back when lifted (`PlantedFoot`).
- `SwordStrikesTests`, `SwordMotionTests`: the shared rules for every attack (timing, the whip, the step, the keys' paths) cover the bat's two.
- `SwordArmsClearPlayTests`: on every frame of the bat's chain, standing, at a walk and at a sprint, no arm in the torso or the head and the bat
  6 cm off the skin. It caught the left arm going 18 cm through the chest as it let go (it now leaves from where it last held the bat, carried with
  the chest) and the bat 4 cm off the back in the backswing's coil.
- Pictures (Explicit, `-Graphics`): `BatSwingCapture` films the swings standing and at a sprint from behind the shoulder and from the right
  (`Logs/CityShots/bat-film-*.png`), the hands on the handle through each swing (`bat-hands-*.png`) and each fist very close from four sides
  (`bat-grip-close.png`); `SwordStrikeCapture.RenderTheBatSwings`
  (`strike-bat-*.png`).

## Not done

- **The other two-handed blunt weapons** (the plank, the sledgehammer): the owner wants the bat right first.
- **The carry**: the recording's character carries the bat low in one hand and stands ready with it up at the shoulder after a fight; ours carries
  it in both hands, as before.
- **A wrist is bent hard for two or three frames as the barrel comes through** (up to about 100 degrees, measured by the build): the fastest part
  of the swing, where the barrel turns 75 degrees a frame. Not seen at speed; a grip that let the handle lie slanted across the palm would ease it.
- **A standing swing on another player's screen**: a copy's body is shown a tenth of a second behind its owner's (`BodyMotionPlayback`) and its
  swings are not, so the step arrives after the clip's stride and that foot is drawn along (every lunging attack's copy has this, fists and
  swords too). Swings on the move do not: the body was already going.
- **Swings mashed out of a sprint** drop to a walk's pace at the second swing, as before.
- **Slopes and stairs**: the clips stand on flat ground, and the bat hanging low in one hand is 0.4 m off it.
- **Enemies** with a bat (the hobos carry poles, bottles, chains and machetes) are untouched.
