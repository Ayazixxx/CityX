# Bathrooms: two showers with running water, and a mirror that works (2026-12-10)

Owner: "then work on bathrooms make both walk in shower types and bathtub with curtain shower types. both with running water you can
press e to turn on. make the bathrooms also have a mirror that is functional."

## In the game
- A flat's or a hotel room's bathroom has **a bath with a shower over it and a curtain** or **a walk-in shower** (one of the two, about
  half each; the other where the first has no room), with the toilet and the basin as before. Of 605 bathrooms sampled in the test
  city: 282 baths, 239 walk-ins, the rest too small for either.
- **The bath** is one to stand in: a rim 0.62 m high round a floor (it was a solid block with a blue top), taps and a spout at its
  back, a riser to a square rose, and a curtain on a rail, drawn back over the end away from the rose. Step over the rim where the
  curtain is open.
- **The walk-in shower**: a tray, a tiled back, a screen of dark glass down each side and across the left of the front; the rest of
  the front is the way in, wider than the body.
- **Look at either and press E: "Turn on the water".** Water falls from the rose, splashes on the floor and hisses; E again turns it
  off. Hold E still takes the piece, as any furniture. It runs for everybody, and is still running when somebody else gets there.
- **The mirror** is the door of the cabinet over the basin (still a cabinet: one's own opens and keeps 4 things). Stand before it
  and it shows the room and the body, as a mirror does, from wherever the camera is; it swings with the door. Past 9 m, from behind,
  or out of view it is plain pale glass, and only one mirror at a time shows a reflection (the nearest).
- The tutorial house's bath has its shower and curtain and its basins their mirrors too.

## How it is made
| Part | Where |
|---|---|
| Where a shower's rose is, where its water lands, the sizes | `World/Homes/ShowerFittings` (FurnitureKit draws the rose there, the water falls from there) |
| The shapes | `View/Buildings/FurnitureKit` (`Kind.Bathtub`, `Kind.Shower`, `Rose`), the cabinet and `MirrorOn` in `FurnitureKit.Containers.cs` |
| Which bathroom gets which | `RoomFurnishing.Bathroom` |
| Which showers run | `World/Homes/RunningWater` (a `TapKey`: the room and the piece's number), forgotten with the world (`WorldMemory`) |
| E on a shower of the city | `HomeThing` (`HasShower`, `Tap`) |
| The water: drops, splash, hiss | `View/Interactables/ShowerSpray` (made when first run; the rain's splash material; the hiss is made in code) |
| The tutorial house's | `View/Interactables/ShowerTap` (this machine's own, as everything of that house) |
| Online | `Character/Network/RunningWaterNetwork` |
| The mirror's glass | `View/Glass/MirrorSurface`, `Shaders/CityXMirror.shader`, `Materials/Mirror.mat` |
| The reflection | `View/Glass/MirrorView` (one, on the city's streamer) |

**Sizes are the body's, not life's.** The body's controller is a metre across and 2.6 m tall: the walk-in's way in is 1.15 m, its rose
3.0 m up; the bath's inside (0.75 m) is narrower than the body's footing, so the body rests on the rims a little under their tops
with its feet hidden behind the bath's side, and the bath's rose is 3.36 m up, its rail 3.5 m. The cabinet over the basin went from
0.62 x 0.78 m at chin height to 0.84 x 1.24 m (1.5 to 2.76 m), which is the body's head and shoulders.

**The reflection is a second camera**, the player's own turned over in the glass: its place and its view reflected in the mirror's
plane (`MirrorView.Reflection`), its near plane laid on the glass (an oblique projection) so the cabinet and the wall behind the
mirror are not in the way. It draws into a picture three quarters of the screen's size before the frame that shows it, and the glass
shows that picture at each pixel's own place on the screen, which is where the mirrored camera drew what the glass shows there. A
mirrored view has its faces wound the other way, so culling is turned over while that camera draws. No shadows and no grading in the
picture: it is graded with the frame it is shown in. **It costs a second drawing of the room while a mirror is in view within 9 m,
and nothing otherwise** (the camera is off). Not measured on a weak machine yet.

**Online.** A turn of a tap goes player -> server (a room that can exist, a sane piece, 8 a second) -> every client, and a joining
player is told every shower running: broadcasts, as the light switches are. The mirror needs nothing: each machine draws its own.

## Not done
- The water does not wet the body or splash off it (it falls through), and nothing washes off (blood, paint).
- A bath cannot be filled, and the curtain does not draw.
- The basin's tap and the toilet's flush do nothing.
- Mirrors anywhere else (wardrobe doors, shops, lifts): `MirrorSurface.On` hangs one on anything.
- The screens are the facades' dark spandrel glass, not see-through.

Tests: `ShowerTests` (EditMode: each rose over room for a body, the walk-in's way in, both kinds in the city's bathrooms, the running
state and the world forgetting it, what the server takes), `ShowerPlayTests` (E runs the water where the shower is shown, the drops
between rose and floor; a shower come upon running; the tutorial house's), `NetworkedShowerPlayTests` (real sockets, a late joiner),
`MirrorPlayTests` (the glass on the door and swinging with it; which mirror the reflection is drawn for; the second camera behind the
glass, mirrored). `BathroomCapture` (Explicit, `-Graphics`) for the pictures, the mirror's included.
