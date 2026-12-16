# Foot placement, hip drop, landing, lean and slope posture

On stairs, since 2026-11-02, the hips, the feet's ground and the body's height have their own rules: docs/STAIRS.md.

Owner, 2026-10-13: "Add Unity Animation Rigging foot IK with ground detection, hip drop, and stride adjustment so the character walks/runs smoothly
on slopes and stairs without sliding feet ... right now there is a very apparent lean when moving around in third person that doesnt really look good,
please tone it down or remove it completely but make it work with the foot ground detection. please also research dynamic movement and implement more
of what you learn."

## What the research said

- Foot IK everywhere follows one pipeline (foot-placement write-ups, Opsive's character controller, a parkour developer's stairs notes): a ray down under
  each foot finds its ground; the **pelvis is lowered** so the leg that has to reach furthest down can; a **two-bone solve** puts each sole on its ground;
  the **sole is tilted** to the surface; and a foot that is **planted is locked** where it first touched and released smoothly when the clip lifts it or
  the body outruns it. The lock is what stops sliding, and it is the stride adjustment: each stride is as long as the ground the body covered.
- Lean into acceleration, small and smoothed; keep the gameplay capsule authoritative and let the presentation warp; slope posture (lean uphill) is
  one of the cheapest big wins; a landing should bend the knees.
- Unity's Animation Rigging package runs its constraints inside the animation graph, BEFORE `LateUpdate`, which is where every procedural pose in this
  project already runs (climb limbs, aim, fist strikes, the posture), and it would fight them. The same solver this project already owns
  (`TwoBoneIK`, after the Animator) does the identical job with no new dependency, so that is what is used. The result is what was asked for.

## What it does

`Character/Movement/FootPlanting.cs` (pure, tested without a scene) and `Character/Movement/PlayerLocomotion.FootIK.cs` (`ApplyFootIK`, run in `LateUpdate` right after
`ClampFeetAboveGround`, before the upper-body poses):

1. **Ground under each foot**: a ray straight down at the ankle's position (under its lock while it is held), from 0.55 m above the clip's floor,
   reaching 0.75 m below it; walkable only (normal within 60 degrees of up); not this body, not a person, not a trigger. Ground more than 0.45 m above
   the floor is a wall, not a step; more than 0.5 m below is a drop, and that foot is left to the clip (a cliff edge never drags the hips down).
2. **Hip drop**: the whole drawn body (the Animator's root, not the collider) is lowered by what the lowest foot needs to reach its ground, up to
   0.5 m, smoothed (0.06 s down, 0.12 s up). A planted leg is straight on this rig (hip 1.3 m, ankle 0.135 m, leg 1.165 m), so it can only reach lower
   if the hips come down. Ground that is higher just bends the knee.
3. **Leg solve**: `TwoBoneIK` puts each ankle on its target, keeping the clip's own knee direction; the foot keeps the clip's angle in the world
   (not turned with the shin) and is then tilted onto its ground's normal (up to 40 degrees), with the body lean taken back off it so a planted sole
   stays flat while the body tips.
4. **Locks (no sliding)**: a foot whose clip lift above the floor is under 3.5 cm is planted and held where it is; it is let go when the clip lifts it
   past 7 cm or the body outruns it by 25 cm, fading back to the clip over 0.1 s. A body turning on the spot (over 1.5 degrees a frame while moving under
   0.4 m/s) releases both, so feet held in the world cannot twist the legs. A teleport resets everything.
5. **Landing dip**: when the body touches down faster than 3 m/s the hips get a downward impulse into a critically damped spring (4 cm per m/s, at
   most 30 cm): the knees give and the body stands back up in about a quarter of a second.
6. **Slope posture**: the average ground normal under the feet goes to `BodyLean`: walking uphill leans into the hill by 0.35 of the slope's angle,
   downhill back by 0.2 of it.
7. **The lean is toned down** (`BodyLean`): 0.3 deg per m/s of speed (was 0.9), 0.5 deg per m/s² of acceleration (was 1.1), capped at 6 (was 13); a
   sprint tips the head a couple of degrees, a hard stop or turn about six.

Off in the air, on a wall, over a ledge, during a vault or mantle (the controller is off), in a seat, in a dance (the body may be on the floor) and during
a baked move; it fades in and out over 0.12 s. Everything is read from the body's own position and the ground, so **another player's copy places its
feet the same way with nothing sent** (like the lean). `PlayerLocomotion.FootIkEnabled` switches it off for a comparison.

## Tests and pictures

- `FootPlantingTests` (EditMode): the drop for a low foot and none for a high one; the cap and the cliff edge; a planted foot held while the clip slides
  it; let go and faded when lifted; let go when outrun; released on a turn; a landing dips and recovers; nothing in the air.
- `FootIkPlayTests` (PlayMode, real rig): standing across a 25 degree slope each sole sits on its own ground within 3 cm, tilted to it, and the hips drop;
  walking up 12 stairs the planted feet sit on the treads (within 4.5 cm) and never slide more than 1.5 cm in a frame; on flat ground the hips stay up and
  nothing changes; a 3 m fall bends the knees and the body stands back up.
- `FootIkCapture` (Explicit, `-Graphics`): `Logs/CityShots/footik-stairs.png` and `footik-slope.png`, the top row with the placement on, the bottom row
  with it off.

## Not done

- A proper tuck for the dive vault (the legs trail straight: see CLIMBING.md, the window vault).
- Head-stable lean (counter-rotating the head against the body lean); the lean is now small enough not to need it.
- Foot locking during attacks is on (the feet stay planted through a punch), which is right, but a sword clip that deliberately slides a foot will be
  held until it lifts the foot or outruns the lock.

## Cadence matching: why the feet slid in the first place (2026-10-13, same day)

Measured on the rig while fixing the locks: a planted foot in the walk clip moves back through the body at about 1.5 m/s and in the run at about 4,
under a body that walks at 4 m/s and sprints at 7.5. The clips are Mixamo-paced and the Godot game played them the same way (player.gd: SPEED 4,
SPRINT_SPEED 7.5, no speed scaling), so every step has always slid two to three metres a second on flat ground -- and a lock cannot hold a foot the
clip drags that fast (it reads as a swing within two frames). The research's answers are stride warping and cadence warping; on legs this short the
stride cannot stretch to 4 m a cycle, so the cadence does: `Character/Editor/ClipCadence.cs` measures each locomotion clip's ground speed on the rig
when the animator is built (the median speed of a foot while it is within 3 cm of the clip's lowest foot height, sampled 90 times round the loop)
and gives every blend child `timeScale = body speed / clip speed` (a 2-D child's position, a 1-D child's threshold, the parent's speed for a nested
diagonal mix; the idle and a held pose are left alone; clamped to 0.5 to 4). Plain, sword, gun and crouch trees all get it. `ClipCadenceTests`
checks the built animator; `FootIkPlayTests.OnFlatGround...` checks that planted feet keep up with the body within 25% walking and sprinting.
Side effect: the walk takes quick short steps at 4 m/s (its cycle is about 0.4 s rather than 1.03): the honest pace for a Mixamo walk asked to do a
jog's speed. A walk clip authored for this speed would look better than a sped-up one.

## Update, the same day: the gaits, the lean from the head, and what the owner said

Owner, after trying it: the feet still "gliding / floating slightly off the ground", and "the walk and running animations feel too rapid and like
short steps compared to the speed the character is moving", then "the speed and animations of the leg movements for walk and sprint that we had
before was decent, I just wanted to add the IK foot connection to the ground", then "do what you think is best, research other games with dynamic
movement like Last of Us". And a forwarded paragraph of movement advice (lean from the head with a delayed foot centre that cannot catch up, the
lead foot angled when strafing, the feet returned to their relaxed rotation in swing, pelvis yaw following the feet).

**What the research says** (Epic's guide to adapting Lyra's animation, Naughty Dog's Last of Us Part II motion matching, a mocap studio's
locomotion design guides): pick the clip whose own pace is nearest the speed (walk, jog and run tiers; keyboard players mostly see the jog and run);
change its play rate by at most 15-20% and its stride by at most as much again ("values beyond that result in significant visual quality drops, and
it's often better to allow foot sliding"); let foot IK take the rest; large libraries so a clip exists for every speed.

**What it does now** (`Character/Editor/ClipCadence.cs`, `GaitStrides`, `FootPlanting`, `PlayerLocomotion.FootIK.cs`):
- At every straight-ahead speed the clip that needs the least re-pacing plays: **4 m/s is a jog** (the run clip slowed 11%), the sprint is the run sped
  up 20% with 20% longer strides (`GaitStrides`: the foot placement puts the feet that much further along the travel, the hips dipping to reach) and
  the foot locks holding the last 25% (stride limited to 12%: more dipped the hips at every heel strike). The walk clip keeps a sample at its own 1.4 m/s (a slow push on a stick). The sword, gun
  and crouch trees keep their own clips (a sword sprint clip carries the sword differently) re-paced within the same limits. A strafe or backward walk may be re-paced up to 50% and still slides some: there is no faster clip for them.
- A foot is **held** only while the clip's planted feet move through the body within 0.7 to 1.4 of the body's speed (`FootPlanting.LocksViable`),
  measured as it plays; otherwise the feet are placed on the ground but not held (holding one would drag it to the stretch limit every few frames).
- A planted foot is **pressed onto the ground** (no residual lift kept); a lifted one keeps the clip's lift over the clip's own floor. The foot's lowest
  point comes from its rotation (toe, heel or sole), so a toe-first run plants its toes.
- The clip's own floor is learnt only from feet placed on the ground for 0.25 s (`FootPlanting.FloorSettleSeconds`). A jump's and a fall's legs hang
  a quarter of a metre below the body, and so they still do through the 0.15 s blend out of them as it lands: learnt from them, the floor held the
  feet of the run that followed up to 25 cm off the ground, sinking at 15 cm a second (2026-12-03, found by the footstep tests).
- The grace over the controller's "not grounded" flicker holds only while ground is within 12 cm under a foot, up to half a second.
- The **lean turns about the head** (`BodyLean`, second version): the feet's centre chases the body's velocity times 45 ms through an under-damped
  spring, so a steady sprint holds the feet 34 cm behind the head (8.7 degrees), setting off overshoots, a hard stop swings the feet out in front, a
  tight turn leans into itself, and the head does not move (the drawn root is turned, then shifted to keep the head put). Capped at 10 degrees.
- Strafing, the **leading foot turns** toward the travel (60% of the way, up to 35 degrees).
- `/footik` in the console shows it all live (on/off, placing or not, hip drop, each foot held/on the floor/lifted, the clip's pace against the body's,
  the stride); `/footik off` switches it off to compare.
- Not done from the advice: pelvis yaw following the feet and pelvic tilt (this torso is one tube on the hips; turning the hips turns the chest), the
  feet relaxed in swing (the clips already turn them).

Sources: Epic, "Adapt the animations in the Lyra sample project into your game" (unrealengine.com tech blog); Naughty Dog, "Motion Matching in The
Last of Us Part II" (GDC 2021); MoCap Online, locomotion system design and walk/run/sprint blend guides.

## Update: the walk is the walk again, and the head looks ahead (2026-10-13)

Owner, after trying the jog: "the walking animation is the same as the running animation now just slower. he shouldn't be pumping his arms like that
when he is just walking", and "I don't like how the head looks side to side when running, it should just look forward".

- The gait swap is OFF (`ClipCadence.GaitSwapTree` is empty; set it to "Locomotion" to bring the jog back): 4 m/s plays the walk clip again, sped up
  20% with 12% longer strides (the research limits). Its feet are pressed onto the ground but not held (the walk clip's feet still move at about half
  the body's speed, too far apart to hold them without dragging). The sprint is unchanged. Removing the last of the walk's glide needs a walk clip
  with longer strides, or a slower walking speed.
- THE HEAD LOOKS STRAIGHT AHEAD in the walk/run/sword/gun/crouch blends (`PlayerLocomotion.ApplyHeadForward`, after the foot placement): the clip's
  side-to-side swing and the lean's roll in turns are taken out against the body's facing and the world's up; the up-down angle (clip, lean, posture)
  is kept, and the posture's own turn and tilt go back on. An aim still turns the head to the sights. Test: `HeadForwardPlayTests` (within 3 degrees of
  the body's facing, level within 3 degrees, walking and sprinting).

## Update: standing, the soles lie flat (2026-10-15)

Owner: "make the feet lay flat on the ground i always see the heels hovering". The idle clip stands on tiptoe; foot placement put the lowest
point of each foot (the toe) on the ground, so the heels floated up to 8.8 cm. Below `FlatFootBelowSpeed` (1 m/s, fully when still) each
foot is now measured as a flat sole (`SampleFoot`: its sole is `BodyRig.FootY` under the ankle, not the tiptoe's depth) so the ankle is set
down until the whole sole is on the ground, and turned so the sole's up is the ground's normal (`SolveLeg`, the foot's heading kept). Walking
and running are untouched. `FlatFeetPlayTests.StandingInTheIdleBothHeelsAndToesAreOnTheGround`: heel and toe now within 0.4 cm.

## Update: a sword fight's feet step (2026-10-16)

Owner: "make sure his feet dont lock up during combat animations while moving". Swinging on the move left the legs to the walk clip slowed to
40%, which shuffled the feet along the ground. While a sword attack is in progress (and in the ready stance or the guard below a guarded walk)
the ankles are now placed by `SwordFootwork` instead of the clip: a stance from the sword's frame, planted feet that never move, a 0.17 s
step when one is left too far from its place, within the leg's reach of its hip (`FootReach`, from the hips' height after the planting's and
the sword crouch's drop). In `ApplyFootIK` the stepper's ankles replace the clip's before the samples are taken, the planting's locks stand
aside while it has the feet, the soles lie flat, the toes and the knees point the stepper's way, and each sample's hip is taken where the
crouch will put it (`PoseHipDrop`) -- judged from standing height, a planted foot out in the stance looked out of reach and was pulled in
under the hip: dragged. A sword cut's hips are turned before all this (`ApplySwordHips`) so the legs are solved under them. See
docs/SOULSLIKE_COMBAT.md ("The feet step under the sword").

## Update: the walks re-paced, no more sliding (2026-10-19)

Owner: "is there a way we can improve our movement to eliminate foot sliding without buying the Learned Motion Matching for Unity", then "make
those improvements and we can try kimodo for the animations if they look off" and "the style doesnt really need to be preserved just make it
look good". The walk, the strafes and the backward walk moved their planted feet at 1.4, 1.4 and 0.7 m/s under a body going 4, too far from the
body's pace for the locks to hold them, so they glided.

`Character/Editor/PacedGait.cs` builds each of them from the Godot clip, as `godot_*_paced.anim`, when the player rig is built.

| Walk | Thigh swing forward / back | Out to the side | Knee bend | Cycle quicker | Feet's own pace |
|---|---|---|---|---|---|
| walk | 1.5x / 1.15x | | 1.4x | 1.35x | 1.4 to 2.2 m/s |
| backward | 1.6x / 1.6x | | 1.3x | 1.6x | 0.7 to 1.9 m/s |
| strafe | | 1.2x | 1.2x | 1.45x | 1.4 to 2.3 m/s |

The thigh swing is widened round its own middle, the knee bends more in the swing to clear the longer step, and the keys move closer together.
The walk reaches further forward than back: widening both alike kicked the trailing leg out level behind. The strafe gets little extra spread:
1.5x was the splits. ClipCadence then paces them within its usual limits. Planted feet now move at 3.7 m/s through the body at 4 (walk), and
the locks hold every walk. `FootIkPlayTests.WalkingStrafingBackingUpAndSprintingAPlantedFootStaysPut` measures a planted foot's speed over the
ground at 0.00 m/s walking, strafing and backing up, and 0.01 m/s sprinting. `WalkGaitCapture` renders each walk at twelve moments of a stride.

If these look off in play, the next try is Kimodo-generated walks at these speeds. The sword's one-handed carry walks
(`SwordCarryBaker`) are still the plain clips.

## Update: a footstep is heard as its foot comes down (2026-12-03)

Owner: "try to make the footstep sound effects better timed with when the foot hits the ground, do this with both running and walking".

**What was wrong.** The footsteps were two recordings of somebody's walk and run, looped at their own tempo and switched on and off by "moving, on the
ground, sprinting". Nothing tied them to the feet:

| | walk_sound | run_sound |
|---|---|---|
| a step in the recording every | 0.68 s | 0.28 s |
| a foot comes down every (walking, sprinting) | 0.32 s | 0.22 s |
| the first step after the recording starts | 0.40 s | 0.30 s |
| silence where the loop comes round | 1.27 s | 1.35 s |

A sound was anywhere up to 160 ms (walking) or 110 ms (sprinting) from the nearest footfall, 80 and 55 ms on average. Setting off, the first came late;
walking, there were fewer than half as many sounds as steps.

**When a foot comes down** is now read off the feet as they are posed, never off a clock or the keys. `Character/Movement/FootLandings.cs` (pure) is
shown both feet once a frame: a foot has landed when its sole is back within 3.5 cm of the clip's own floor (from where the placement plants it) AND it
has stopped going forward through the body, after going at least 12 cm that way. By height alone, the walks that skim the floor in mid-swing (backward,
the sword guard's, the plain walk's right foot) stepped twice a stride. Worked out from the clips, the feet land at these shares of the cycle:

| | walk | run | backward | strafe left | strafe right | one-handed sword walk |
|---|---|---|---|---|---|---|
| left foot | 0.49 | 0.39 | 0.29 | 0.50 | 0.48 | 0.47 |
| right foot | 0.99 | 0.88 | 0.80 | 0.01 | 0.97 | 0.98 |

`PlayerLocomotion.FootLandings.cs` shows it the feet at the end of the pose and raises `FootLanded` (0 left, 1 right):

- It reads the clip's feet as the placement takes them; the drawn ones where a baked move has the legs or the crowd's light tier leaves the placement
  out; and on a stair the stepper's.
- It reads them in the legs' own frame: the orientation warp's turn and the body's lean are taken off. Braking, the lean swings both feet out in front of
  the body, and that read as two steps at once.
- Under 1 m/s the clip's floor is followed at once. The soles are laid flat there and the idle's then read 6 cm over the walk's floor; waiting for the
  remembered one to rise that far, a stop's last step was said a tenth of a second after the body stood.
- Nothing in the air, limp, seated, climbing, dancing or frozen. The feet a jump lands on are its landing, not a step. Its floor is kept through the
  jump and learnt again only as the placement's is, 0.25 s after the landing: the jump's hanging legs taken for it, the run out of a landing went unheard.
- A body nobody listens to works nothing out.

**The sounds** are the same two recordings at the same loudness, each cut into its steps once (`Character/Player/FootstepCuts.cs`: 11 of the walk, 23 of
the run, each beginning on its hit) and played one a landing, in the order they were walked. Walk or run is still `PlayerAudio.StepFor`'s choice; the last
feet of a stop still sound, and two set down within 0.1 s are one footstep. The recordings have to stay imported **Decompress On Load**, the only kind
whose samples can be read. One footstep a footfall is more than there were: about 3.1 a second walking (1.5 before) and 4.5 sprinting (3.6).

Only this machine's own player is heard, as before. `FootLanded` says an enemy's steps and another player's copy's too (not off the screen, where nothing
is posed): whatever is to hear or mark them asks that.

Tests: `FootLandingsTests` (made-up gaits at 30 to 240 frames a second, every way, skimming, shuffling, standing, setting off, stopping, out of a
landing), `FootstepCutsTests` (the cuts, and the game's two recordings), `PlayerAudioTests`, and `FootLandingsPlayTests` on the real body: each fall of
a drawn foot has one footstep within 50 ms, walking and sprinting; none standing, in the air or on landing; a stop; every way once a cycle; a copy.

Not done: a jump's landing too soft to hurt is silent, as before. With a stick half pushed the legs hardly step (the idle's long clip is in that blend),
so few steps are heard.

## Faster than the clips (2026-12-16)

The blend trees end at the walk (4 m/s) and the sprint (7.5 m/s). Movement Speed and Bloodrage go past them, and the legs kept the old pace: at 40 points
(10.5 m/s) a planted foot skated at 4.5 m/s, and with the stat no longer ending at +40% (docs/STATS.md) it would have been 8.4 at 200. `QuickSteps` plays the
cycles as many times quicker as the body is past them, through the animator's own `StrideRate` (Grow and Shrink's), from the `MoveX`/`MoveZ` every copy of a
player is already sent, so nothing new goes over the network; a dash (24 m/s) is not stepped. `GaitStrides` is asked for the pace the clip plays, not the body's: past
3 m/s from its last sample it answered "no longer stride at all".

Now (`FootIkPlayTests.WalkingStrafing...`): 0.08 m/s at 40 points, none strafing at 200, and 2.7 m/s sprinting at 200 (13.8 m/s), where a foot is down for two or
three frames and one of them is its being set down.
