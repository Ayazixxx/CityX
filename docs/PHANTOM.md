# The Phantom (the species)

Owner, 2026-12-17: "lets build the phantom, its essentially the same concept as the wraith, humanoid upper body, lower half animated
'whisping' away ... default mode of the phantom should not be transparent and it only turns transparent when it does its phasing through
stuff ability but im not 100% sure ... I also dont think it should have a glow like the wraith does. or maybe it should idk. just make a better
version wraithlike model with no facial features and we'll go from there ... have the arms and head apart of the model unlike the wraith where
they are separate."

Then, on the pictures, in order:
- a tail of solid, hard-edged wisps: "idk man i think the wraith looked more ghost like than that. shouldnt it like fade away into transparency?"
- wisps standing off the hips: "i dont want the lower half to be wider than waist, it kinda reads as a skirt"
- a tail drawn all see-through: "make it connected to the body ... it looks like a separate object, also it looks like there is no celshade
  outline on the bottom half", and a dotted line at the waist, circled.
- 2026-12-18, the tail with 21 wisps laid on it, solid then see-through: "the phantom's bottom half needs work ... the wraith's bottom looks better
  than what the phantom's looks like now. theres a visible line when it goes from solid to partly transparent. you get what we are going for just
  research vfx and video game ghosts and try to make the same concept but better"; then "also get rid of the running animation and footsteps make
  it float", and "make the whisp strands hanging off are kind of animated waving like slowly moving ... like a ghost trail".

(The enemy that was the Wraith is also called a Phantom now: `WRAITH.md`. This note is the player's species.)

## What it is

Our own body down to the waist, so everything worn above it fits as on a human; no face until the player gives it one. Its legs are gone and the
trunk runs on into a tail that sweeps back and curls and comes apart into seven tongues, which wave slowly and thin away to mist. Pale all over
before anybody paints it, the tail a little bluer to its tip. It floats: no walk or run, no footsteps. Nothing else of its own yet (abilities are
paused): no phasing.

| Piece | Where | What |
|---|---|---|
| The body file | `SourceArt/PhantomPerson` (`sh build.sh <work folder>`, a few seconds) into `Character/Resources/Species/PhantomBody.bytes`, `PhantomPaint.bytes` | `tail.py` makes the tail and says which of our triangles go; `game_data.py` writes it as the game reads a species |
| The legs gone | the same file | every triangle of a leg, and of the hips under the tail's top, has its three corners at one point: nothing is drawn, and it keeps its place in the list, so what clothes hide of our body they hide of this one. (Moving the legs' points onto their joints left slivers that showed as dotted lines to the knees.) |
| The tail | `SpeciesBody` grows it as any species' parts, on eight bones of its own under the hips; `TailSway` swings it as a lizard's | Its top lies in the trunk's own skin and is held by the hips and the spine exactly as that skin is (by the hips alone, a breath brought the skin out through it: the dotted line). The trunk's line is carried straight on down before it thins, and nothing of it is wider than the trunk. One strip of skin for each tongue, cut along the lines between them: above where they part the strips' edges lie on each other, so it is one skin, and nothing of it lies over anything else of it |
| Mist | `TailMist`, on the tail's sixth bone | soft puffs in the tail's end's colour, left where they came off (a trail as it goes), as the enemy Phantom's; none for a body far off in a crowd |
| Floating | `Hover`, `PlayerLocomotion.Hover.cs` | below |
| How it is drawn | `View/Shaders/CityXWisp.hlsl`, in the body's own shader (`_CITYX_WISP`) | below |
| Trousers and shoes | `Wearables/Fitting/LegWear`, `SpeciesTraits.HasLegs` | worn and not drawn while there are no legs for them, whichever came first, the clothes or the species |

## How the tail is drawn

Two renderers draw the one mesh, both in the body's paint (`BodySurface` counts both, so whatever paints the body paints them), and where the one
hands over to the other nothing changes:

1. **The solid one** (`SpeciesParts`) draws what is still whole, among the solid things, lit and black-lined as the body is. It marks its depth and
   normals further down than it draws, and writes beside the normals how much lighter the lines are to be there: `CityXOutline` reads that
   (`CityXOutlineInk.hlsl`), so the lines run on down the tail from the trunk's and thin away with it, and are gone a little way down the tongues
   (round the gap between two they were black dashes). Everything else writes 0 there, and draws its lines as before.
2. **The thinning one** (`SpeciesPartsThinning`) draws the rest with the see-through things, after the lines, so it draws them over itself again as
   they were, or it would cover its own. `CityXWispDepth` (its second material) marks its depth first wherever much of it is there, so only the
   nearest of it is drawn: drawn in the order its triangles came, a tongue behind another was drawn over the one in front, and that was the hard
   line the owner saw.

What the shader does to it (`CityXWisp.hlsl`), by the mesh's second coordinates (which tongue a point is on, where across it, how far down it) and
its paint's (how far down the tail):
- **It parts.** Above a point 40% of the way down it is whole; below, the gap between each two tongues opens from nothing and widens until each is a
  point, its edges worn ragged by noise that runs down the tongue and off its tip.
- **It thins.** Evenly more see-through down its length, and each tongue to nothing at its tip, its edges ever softer: by its end a tongue is a
  streak of mist. Where it is thin it is lit as mist (no dark side), and its outline lets go where the surface turns from the eye.
- **It waves, slowly** (a wave every four seconds): each tongue snakes, a wave running down it, every tongue at its own place in the beat, and the
  whole tail drifts from side to side below its top. Its bones swing it besides, as it goes (`TailSway`).

`PhantomWisp.mat`, `PhantomWispThinning.mat` and `PhantomWispDepth.mat` keep its shaders in the built game; `PhantomMist.mat` is the mist's.

## Floating

Owner, 2026-12-18: "get rid of the running animation and footsteps make it float". `Hover` (pure) and `PlayerLocomotion.Hover.cs`; every number is
mine:
- **No walk or run.** A body with no legs (`SpeciesTraits.HasLegs`) has its legs' blend held at the idle however it goes, which also takes away the
  arms' pumping and the hips' bob. Its own pace is still known (the Animator's Speed), so a sword attack fits round it as before.
- **No footsteps**: no foot comes down (`FootLanded`), so none is heard; no prints or crunch in the snow, no splashes or rings in water. Its feet
  are not placed (the foot IK), and no stair clip plays; it still glides over steps.
- **It hangs** 12 cm over where its feet would stand and rises and sinks 4.5 cm about that every 3.2 s, each body at its own place in it.
- **It leans** on into its speed, up to 9 degrees more than a body with legs at a sprint (on top of the lean every body has into its starts and
  turns), so it swoops, and its tail trails.
- **Its arms** trail back as it goes, up to 14 degrees at a sprint, and drift out of step while it hangs still. A held weapon's pose has the arm as
  it would anyway.
- Every machine works it out from the species and the body's measured motion, so another player's copy floats the same with nothing sent; a copy
  has no controller of its own, so the hover is not tied to one.

## What other games do (looked up 2026-12-17 and 2026-12-18, on the owner's "research how games make ghost vfx")

- **A ghost is three things together**: it is see-through, its edges are treated differently from its middle (a rim: Fresnel), and it is not
  faded evenly but eroded by noise that moves (a smoothstep of scrolling noise against a threshold), so it frays.
- **Depth first.** A see-through body drawn plainly shows its far side and its limbs through its near side; every write-up fixes that by
  marking the depth before the colour (`ZWrite On`, `ColorMask 0`, then the blended pass). Ours: the solid part of the tail is solid, so it has its
  depth; only the thinning end is layered, as smoke is.
- **Cel shading and see-through do not mix by themselves**: the lines are made before anything see-through is drawn. Hence the two renderers, and
  the lines being told how light to be.
- **Stylized smoke is shaped, not simulated**: noise scrolled the way the smoke goes, erosion driven by how far along it is, hand-shaped strands.
- **Erosion is a threshold, softened**: the noise against a cut-off that rises along the shape (smoothstep over a widened range, or the shape is
  never wholly gone), the noise panned and stretched the way the flame or smoke runs; a fire tail is waved by noise read down its length.
- **What made the enemy's tail read as gas**: no edge anywhere (feathered streaks) and soft puffs left behind it. Ours keeps a solid, lined body
  and turns to that by its end.

Sources: [Surface shaders for the recently deceased](https://gamedeveloper.com/programming/surface-shaders-for-the-recently-deceased),
[URP toon shader, transparency sorting fix](https://github.com/Delt06/urp-toon-shader/wiki/Transparency-Sorting-Fix),
[Making Zelda-like VFX with Unity](https://80.lv/articles/making-zelda-like-vfx-with-unity),
[The great disappearing act: dissolve VFX](https://gamedeveloper.com/programming/the-great-disappearing-act-creating-dissolve-vfx-with-unity-surface-shaders),
[Vaho ghost distortion shader](https://godotshaders.com/shader/vaho-ghost-distortion-shader/),
[Alpha erosion](https://vfxdoc.readthedocs.io/en/latest/shaders/alpha-erosion/),
[Stylized BOTW fire](https://godotshaders.com/shader/stylized-botw-fire/).

## Tests and pictures

- `PhantomTests` (EditMode): the body ours and unmoved, its legs gone and nothing else; the tail's top in the trunk's skin, held as it is, never
  wider than the trunk, off the ground, sweeping back; its paint in its own rows; every point plainly on one of seven tongues, each with a tip;
  one skin till they part; pale; the two materials that keep the shader in the build.
- `HoverTests` (EditMode): it hangs off the ground and bobs slowly; leans further the faster, no further than at a sprint; arms trail and drift.
- `PhantomPlayTests`: the tail on the body, solid part lined and thinning part see-through with its depth marked first, both painted with the
  body, the mist on it, gone on going back to human; trousers and shoes not drawn while it has no legs, whichever came first; the tail hangs and
  stays off the floor; it floats with no walk and no footsteps, leaning further than a human, and as a human again walks and is heard.
- `NetworkedPlayerStateSyncPlayTests.APhantomsTailOfWispsShowsOnAnotherPlayersCopy`, `.APhantomFloatsOnAnotherPlayersCopy`.
- `PhantomCapture` (Explicit, `-Graphics`): `Logs/CityShots/phantom-*`: two seconds hanging and two going along, twelve pictures a second; on the
  dark; four seconds of the tail waving (`phantom-wave-*`).

## Not done

- Jumping, landing, dancing and climbing still play their clips as for a body with legs.
- Phasing, and whether the whole body is a little see-through all the time or glows (the owner has not settled either).
- A long coat's skirt still hangs as over legs, and a tail swung far back can come through it.
- A leg cut off it leaves nothing: there is no leg.
- Where the thinning tail is drawn, the ground behind it takes a little of the game's soft shade, as under anything solid.
