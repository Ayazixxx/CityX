# Sitting down (2026-12-10)

Owner: "make it so you can press E to sit on chairs/couches/seats."

## In the game
- Look at a seat within reach: the prompt names it ("Bench", "Sofa", "Chair"...) with **[E] Sit**. E sits the body on it, turned the way
  the seat faces; a seat with no back (a block, a cube) is sat on from whichever of its sides is looked at.
- **E again, a step or a jump** stands it up where it stood before. Knocked down or killed, it is off the seat.
- While seated the body takes no other keys (no attacks, no items), as in a car. The camera still looks round. It rests: health, mana, stamina
  and the spells' cooldowns come back as on foot, and a flight it sat down out of is over.
- A seat somebody sits on is taken; a sofa seats two, a bench two, a long tree bed's seat one every 1.1 m.
- **What is a seat.** Indoors (furniture, found or in a home; hold E still takes it): sofa, armchair, chair, toilet. Out of doors: park
  and street benches, cafe chairs (those round an umbrella table too), seat blocks, cube seats, picnic tables' benches, round benches,
  the seats of the long tree beds, block tables' benches, lounge chairs, curved benches, a roof terrace's sofas and chairs, a mall's
  benches. In the tutorial house: its sofa, armchairs, chairs and toilet. A chair lying on its side is no seat.
- **Not seats yet:** beds (E claims the room), the monorail's benches (a moving seat: the rider would have to go with the car).

## How it is made
| Part | Where |
|---|---|
| The seated body: goes to the seat, stands up again, tells the others | `Character/Interaction/PlayerSitting` (`IReplicatedAbility`, "sit") |
| The pose: hips on the seat, thighs forward, shins hanging, hands on the thighs | `PlayerLocomotion.Seated.cs` (`Sit`, `ApplySittingPose`) |
| A seat of the city as a thing E works on | `Character/Interaction/SeatTarget` (a `HoverTarget`) |
| The places on furniture, in the piece's frame | `World/Homes/FurnitureSeats`; `HomeThing` sits one down on the nearest free place |
| Where the seats out of doors are | `View/Interactables/SeatSites`, `SeatTargets` |

**Out of doors nothing is an object.** Benches and chairs are drawn into the chunk's mesh by `CityProps`; each function that draws a
seat notes its places as it draws them (`CityProps.Seat` -> `SeatSites.Note`, in the buffer's frame, grown with the piece by
`SeatSites.Grow`), the chunk reports them when it is built (`CityMeshBuilder.BuildChunk`; the distant version reports none), and
`SeatTargets` (one, on the city's streamer) keeps a dozen `SeatTarget`s on the seats within 6 m of the player. So a seat that can be
sat on is always one that is drawn, and a new piece of street furniture becomes a seat by one line where it is drawn.

**A place to sit is the seat's front edge** (the middle of it, on the seat's top, and the way a sitter faces), not where the weight
goes: the body rests `PlayerSitting.BackFromEdge` (0.15 m) behind it, which puts its knees just past the edge. Its thighs are 0.38 m
long, far shorter than a sofa is deep; sat in the middle of a seat its shins hung inside the seat's front (owner, of a body on a block:
"he is clipping into it quite a bit"). So on a deep sofa it sits forward, off the back. A block has a place on each long side and a cube
on all four; the two sides of one place are the same seat to `IsTaken`.

**The pose moves the hips, not the body.** The body's root stands on the floor at the seat (its controller off); the hips bone is put
on the seat each frame after the Animator, and the thighs slope down to bring the soles to the floor, up to 24 degrees: the body has a
1.8 m person's legs under its 2.6 m, so on a seat much over half a metre its feet hang a little. **The hands lie on the kneecaps**, the
knees 12 degrees apart and the elbows behind the hands so the forearms lie along the thighs: further up the thighs, or with the elbows
out, the hands turned in and met in the lap (owner: "it looks like the hands are holding the crotch find another position for them").

**Other players** see it by the ability's events: Sat (the seat, the way faced, the floor's height), said again every 2 s for whoever
comes near, and Stood. A copy that stops hearing Sat for 6 s gets up. The body's place goes with its motion as always.

Tests: `SeatTests` (EditMode: every place on the furniture and every seat a chunk notes is on top of something drawn there; the distant
chunk notes none), `SittingPlayTests` (real keys: sit, stand by E and by a step, a taken seat, a copy sitting and standing with its
owner, two on a sofa). `SittingCapture` (Explicit, `-Graphics`) for the pictures.
