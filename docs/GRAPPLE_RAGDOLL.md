# The grapple swing as a ragdoll (attempt 7)

Owner, 2026-10-28: "improve upon the grapple hook mechanics. try making it so the body goes ragdoll while swinging but the rope is connected to
the hand. i think that will look pretty cool and unique" and, told of the six failures, "we tried the grapple swing a bunch of times and it
always glitched but now ive set you to fable 5.1 please try again".

## Why the six before tore the body apart, and what is different

Every earlier attempt (three historical, 2026-09-02, two on 2026-09-18) kept the swing the controller computes (`GrappleSwing`'s pendulum on
the CharacterController) and tried to make a ragdoll -- one arm, or the whole body jointed to the rope's anchor -- follow it. A kinematic
anchor dragged through a real arc yanks whatever hangs from it, and the limbs flew off at 75-158 m/s.

Now **physics is the swing**. The hook lands and the body goes limp exactly as a knockdown does (`Ragdoll.Activate`: the Animator, the
PlayerLocomotion and the CharacterController off, every body dynamic with the swing's velocity), and the rope is a `ConfigurableJoint` on the
torso's rigidbody at the right shoulder, tied to the hook point in the world: its linear limit is the rope's length, soft (spring 15000,
damper 600) so a slack rope goes taut without a snap, and projected back past 15 cm (`RopeProjectionMetres`: the solver alone let the heavy,
fast body drift metres past a soft limit). The load goes into the torso and not the arm because, hung from the forearm's own body (the
ragdoll's arm is two bodies; the hand bone only ends the forearm), the body's whole weight came down the arm's two joints and the solver let
them part by 30-45 cm. The arm holds the rope line instead: the forearm is pulled toward the hook every tick (`ArmReachAccel`), so the hand
reaches up the rope the hook draws. PhysX swings the hanging body under its own gravity and the rope's pull. Nothing kinematic is ever moved
and the root is never moved while the body is limp (a dynamic body's parent moving teleports it). `GrappleSwing.Rope.cs`. So the root says
nothing of where a limp body is: whoever draws, follows or aims at a body (the map, the gunmen, the lock-on, a train) asks `Ragdoll.PlaceOf` or
`Ragdoll.TryLimpTorso`. And what had the body when it went limp (a wall, a ledge, a vault, a ladder) lets go on `Ragdoll.WentLimp`.

## A hook that works (2026-12-11)

Owner: "can you make the grappling hook functional. the ragdoll part works but i always just fall on the ground immediately and if i
can get some airtime it doesnt let me deploy a second hook after the first one. just use your own discretion switch up the mechanics
... i do like the ragdoll aspect of it"; then "it should let you swing and get mobility like that but it should also let you shorten
the rope so you go to the spot on the wall where you are hooked".

**What was wrong.**
- Hooked from the street, nothing lifted the body: the rope was as long as the hook was far, and after 0.35 s of standing it was cut.
  Run off the ground with it, the hand-off to the limp swing asked the ragdoll to go limp while the swing was active, and the ragdoll
  lets go of an active swing instead (`Ragdoll.GoLimp`): the rope dropped the moment it should have taken the weight.
- Hooked in the air, the rope was still as long as the hook was far: the swing's lowest point was metres under the street.
- Let go, the body flew limp, landed, lay and got up: nothing could be fired until then.
- The camera's ray to the hook's spot stopped on the body it follows (a limp one hangs right in front of it).
- The forces on the hanging body were asked for once a frame and taken once a physics step: at 200 frames a second the keys' push
  was four times what it was at 50.

**What it does now** (`GrappleSwing.cs`, `GrappleSwing.Rope.cs`):

| | |
|---|---|
| Fire | left-click with the hook equipped (right-click aims), at world geometry within 45 m. On its feet, in the air, hanging from a rope already out (the body is on the new spot at once, without letting go), or flipping after a release |
| The rope takes up its slack | by itself, until the swing under the hook clears the ground (`SwingLength`: the hook's height over the ground under it, less 3.6 m for a limp body). That lifts a body hooked from the street off its feet and into the swing. A hook too low to swing from takes nothing up |
| Hanging | off the ground with the rope taut the body goes limp and physics swings it, the rope on its right shoulder and its arm up the rope (`ArmHold*`, the shoulder's limit widened while it hangs). WASD pushes every body of it (`RopedPush`) |
| Reel (Shift, held) | winches the body all the way to the hook's spot: the rope's shortest is the arm's length, so its hand is on the hook |
| Pay out (Ctrl, held) | lets it down; lying on the ground with the rope slack, it lets go and gets up |
| Let go (Space in the air) | with a hop, and the body flips back onto its feet in the air (`Ragdoll.Recover`) and flies on with what it had: the walker's again in about half a second, to land running, grab a wall or fire the next hook (which can be fired during the flip) |
| Over a ledge | let go of with the rope short (within 1.5 m of its shortest), the hop carries the feet 1.6 m over the hook's spot and, once they are over it, the body in over the top of the wall (`Hop`, `TickOverTheTop`). Hook just under a roof's edge, reel in, Space |
| Fire at nothing | lets go without the hop |
| On its feet with the rope | it walks at its pace and Space jumps, the rope stays (it no longer makes the street ice) for three seconds of standing unpulled (`OnFootSeconds`: time to walk to an edge and step off, not a leash). Landing after a swing ends it. Knocked down, it lets go and goes down like anybody (it was let off the knockdown: a rule from the upright swing, kept behind `/grapple classic`) |
| Dying on the rope | drops it |

**How the rope comes in.** Not by shrinking the joint's limit under the hanging body (that moves the torso alone, a step at a time,
and the limbs follow by their joints). A winch: every body of the ragdoll is pushed toward the hook alike (`WinchAccel`, toward
`ReelSpeed`, easing in), as gravity pulls them alike, and the limit follows the body in. The same for a rope that goes taut on a body
flying away from it (`Catch*`) and for coming to the wall the hook is in (`WallCushion*`: no faster than 2.5 m/s at the wall). The
rope's joint (stiffer now: 60000, 4500, for a body of 103 kg that keeps its speed) carries what is left, the steady load.

**Speed.** On the rope the bodies' own drag is 0.05, not the ragdoll's 0.6, which took nearly half a swing's speed every second. Their
speed across the rope is held under 18 m/s and under what pulls at them by 40 m/s² (on a short rope a kept speed whipped the body
round the hook); along the rope it is the winch's.

**Measured** (`RopeSwingPlayTests`, a 103 kg body): from the street limp after 0.07 s, no part under 1.9 m once lifted, the rope
stopped at its swing length, joints at most 17-20 cm apart; three seconds of pushed swing: fastest body 15 m/s, joints 18-20 cm, the
rope 15 cm past its length (it was 49), the hand 0.67 m up the rope from the shoulder; reeled in: the hand 0.3-0.4 m from the hook;
the hop from under a 10 m roof's edge lands 3 m in on the roof.

**Not done.** No on-screen hint of the keys. The swing still ends on the wall the hook is in (a hook is always in a wall): gently
now, but there is nothing overhead to swing from in a street, so crossing one means hooking the far side and letting go on the way.
Fall damage after letting go is the walker's own (the fall is counted from where the rope is let go of). Not played by hand.

## How it played before 2026-12-11

| | |
|---|---|
| Fire | as before: left-click with the hook equipped, right-click to aim |
| When it hangs | only off the ground with the rope taut (`TautWithin` 0.3 m of its length): hooked from the street the body runs with the rope on its feet, the classic way, and goes limp the moment it swings off the ground, with the speed it had (`RopeDue`). Hooked in the air (off a roof, a jump) it hangs at once |
| On the rope | WASD pushes the torso (`SwingAccel`), Shift reels in and Ctrl pays out (the joint's limit follows the rope's length, 2.5-60 m), no body of the ragdoll goes over `RopedMaxSpeed` (18 m/s) |
| Let go | left-click, or Space for a boosted release (`ReleaseBoost` of height on every body): the rope goes and the body flies on limp; on the ground it lies `LandSettleSeconds` and stands up by itself (the ragdoll's own stand-up). Fall damage as a knocked-down body's |
| Dying on the rope | drops it |
| The rope | drawn by the hook in the hand (GrapplingHookItem), which rides the hand bone on the ragdoll's forearm: from the hook's muzzle to the hook point while the wearer is limp (`RopeOrigin`; upright it comes from the chest as before) |
| The camera | follows the limp body as it does a knocked-down one |
| The switch | `/grapple classic` puts the old controller swing back (`GrappleSwing.RagdollMode`); `/grapple ragdoll` the new. A body with no ragdoll (a test rig) swings the classic way |

**Other players** (2026-10-29; owner: "fix the grapple gap"): the swing is on every body now (it was only on the host's, so a joining player
could not swing at all). The hook catching and the rope going are ability events (`GrappleSwing.Remote.cs`); a copy draws the rope from the
hook in its own hand to the same point. The body hanging limp, flying after the release and getting up is every limp body's sync
(`NetworkedRagdollSync`, `RagdollMirror`, docs/MULTIPLAYER_STATE.md): the copy is posed as its owner's body is.

Not yet: a limp swing through a car or water.

## Tests

`RopeSwingPlayTests` (lifted off the street into a swing that clears it; hanging and swinging with nothing torn off; reeled in to the
hook's spot; fired again on the rope, and at nothing; let go, the flip, and the next hook during it; the hop over a ledge; walking and
jumping with the rope; dying drops it; the classic swing behind the switch). `NetworkedPlayerStateSyncPlayTests` (another player's copy
hangs with its rope, and the rope goes to a new spot hooked). Measured on
2026-10-28: fastest body 16 m/s, worst joint stretch 20 cm, the rope 49 cm past its length at the bottom of the swing at most. The older
`GrappleSwing*PlayTests` run the classic swing (they set the switch). Pictures: `RopeSwingCapture` (Logs/CityShots/rope-swing-*.png).
