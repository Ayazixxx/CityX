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

(The enemy that was the Wraith is also called a Phantom now: `WRAITH.md`. This note is the player's species.)

## What it is

Our own body down to the waist, so everything worn above it fits as on a human; no face until the player gives it one. Its legs are gone and the
trunk runs on into a tail that sweeps back and curls, 21 wisps leaving it on the way down. Pale all over before anybody paints it, the tail a
little bluer to its tip. It can do nothing of its own yet (abilities are paused): no floating, no phasing, and it moves as a human does.

| Piece | Where | What |
|---|---|---|
| The body file | `SourceArt/PhantomPerson` (`sh build.sh <work folder>`, a few seconds) into `Character/Resources/Species/PhantomBody.bytes`, `PhantomPaint.bytes` | `tail.py` makes the tail and says which of our triangles go; `game_data.py` writes it as the game reads a species |
| The legs gone | the same file | every triangle of a leg, and of the hips under the tail's top, has its three corners at one point: nothing is drawn, and it keeps its place in the list, so what clothes hide of our body they hide of this one. (Moving the legs' points onto their joints left slivers that showed as dotted lines to the knees.) |
| The tail | `SpeciesBody` grows it as any species' parts, on eight bones of its own under the hips; `TailSway` swings it as a lizard's | Its top lies in the trunk's own skin and is held by the hips and the spine exactly as that skin is (by the hips alone, a breath brought the skin out through it: the dotted line). The trunk's line is carried straight on down before it thins, and nothing of it or its wisps is wider than the trunk |
| How it is drawn | `View/Shaders/CityXWisp.hlsl`, in the body's own shader (`_CITYX_WISP`) | below |
| Trousers and shoes | `Wearables/Fitting/LegWear`, `SpeciesTraits.HasLegs` | worn and not drawn while there are no legs for them, whichever came first, the clothes or the species |

## How the tail is drawn

Two renderers draw the one mesh, both in the body's paint (`BodySurface` counts both, so whatever paints the body paints them):

1. **The solid one** (`SpeciesParts`) draws what is still whole, among the solid things, lit and black-lined as the body is. It marks its depth and
   normals further down than it draws, to where little of the tail is left, and writes beside the normals how much lighter the lines are to be
   there: `CityXOutline` reads that, so the lines run on down the tail from the trunk's and thin away with it. (Everything else writes 0 there, and
   draws its lines as before.)
2. **The thinning one** (`SpeciesPartsThinning`) draws the rest with the see-through things, after the lines: more and more see-through down the
   tail's length and each wisp's own, streaks of noise that run down it worn out of it first, so it frays into strands, and its outline let go
   where the surface turns from the eye, as mist has no edge.

The wisps are waved on the graphics card, each at its own place in the beat; the tail itself swings on its bones. Where a point is on the tail is
where its paint is (the rows of the paint no skin uses), and how far along its wisp a point is rides in the mesh's second coordinates.
`PhantomWisp.mat` and `PhantomWispThinning.mat` keep those two versions of the shader in the built game.

## What other games do (looked up 2026-12-17, on the owner's "research how games make ghost vfx")

- **A ghost is three things together**: it is see-through, its edges are treated differently from its middle (a rim: Fresnel), and it is not
  faded evenly but eroded by noise that moves (a smoothstep of scrolling noise against a threshold), so it frays.
- **Depth first.** A see-through body drawn plainly shows its far side and its limbs through its near side; every write-up fixes that by
  marking the depth before the colour (`ZWrite On`, `ColorMask 0`, then the blended pass). Ours: the solid part of the tail is solid, so it has its
  depth; only the thinning end is layered, as smoke is.
- **Cel shading and see-through do not mix by themselves**: the lines are made before anything see-through is drawn. Hence the two renderers, and
  the lines being told how light to be.
- **Stylized smoke is shaped, not simulated**: noise scrolled the way the smoke goes, erosion driven by how far along it is, hand-shaped strands.

Sources: [Surface shaders for the recently deceased](https://gamedeveloper.com/programming/surface-shaders-for-the-recently-deceased),
[URP toon shader, transparency sorting fix](https://github.com/Delt06/urp-toon-shader/wiki/Transparency-Sorting-Fix),
[Making Zelda-like VFX with Unity](https://80.lv/articles/making-zelda-like-vfx-with-unity),
[The great disappearing act: dissolve VFX](https://gamedeveloper.com/programming/the-great-disappearing-act-creating-dissolve-vfx-with-unity-surface-shaders),
[Vaho ghost distortion shader](https://godotshaders.com/shader/vaho-ghost-distortion-shader/).

## Tests and pictures

- `PhantomTests` (EditMode): the body ours and unmoved, its legs gone and nothing else; the tail's top in the trunk's skin, held as it is, never
  wider than the trunk, off the ground, sweeping back; its paint in its own rows and only its wisps waved; pale; the two materials that keep
  the shader in the build.
- `PhantomPlayTests`: the tail on the body, solid part lined and thinning part see-through, both painted with the body, gone on going back to
  human; trousers and shoes not drawn while it has no legs, whichever came first; the tail hangs and stays off the floor.
- `NetworkedPlayerStateSyncPlayTests.APhantomsTailOfWispsShowsOnAnotherPlayersCopy`.
- `PhantomCapture` (Explicit, `-Graphics`): `Logs/CityShots/phantom-*`, with two seconds standing and two running, twelve pictures a second.

## Not done

- It moves as a human does: it bobs as it walks, its arms pump as it runs, and it makes footsteps. Floating is the owner's plan for it.
- Phasing, and whether the whole body is a little see-through all the time or glows (the owner has not settled either).
- A long coat's skirt still hangs as over legs, and a tail swung far back can come through it.
- A leg cut off it leaves nothing: there is no leg.
- Where the thinning tail is drawn, the ground behind it takes a little of the game's soft shade, as under anything solid.
