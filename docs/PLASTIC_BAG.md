# Plastic Bag (2026-12-09)

Owner, with a picture of a crumpled shopping bag pulled over the game's body's head, its handles hanging at the shoulders: "I want you
to make a plastic bag wearable on head, something like this".

## What it is

- **Plastic Bag** (`plastic_bag`): Common, worn in the helmet slot. It covers the whole head, and hides the hair as the Knight Helmet
  does. In the console: `bag`.
- A shopping bag upside down: its sealed bottom a ridge across the top of the head with a corner standing at each end, its sides
  hanging crumpled to an uneven hem at the neck (higher at the throat), a handle hanging as a loop in front of each shoulder.
- No eye holes, as in the picture: it is a look, and changes nothing the wearer sees.

## How it is built

- **Drawn in code** (`Wearables/PlasticBagShape.cs`), about the head's centre, so it sits on the Head bone with no offset
  (`PlasticBag : HeadWearable`). 3,640 triangles, one skin drawn from both sides.
- **Crumpled twice, from one pattern** (`Facets`: flat-sided cells, bigger ones with smaller ones in them, as crumpled film has). In
  the shape each cell is puffed out and creased in along its edges, with folds hanging down the lower half, big enough to break the
  outline. And in its picture (`Shade`, baked by `PlasticBagBuilder` to a 512 x 256 grey map tinted the bag's pale colour): under the
  cel shading a pale thing is one flat tone however it is dented, so each small cell is drawn in one of three tones with a darker
  line down each crease. The first version, shape alone, was a smooth white helmet.
- Nowhere does a face of it come inside the head (`PlasticBagShape.Clear`, and a test of every face).
- `Mathf.SmoothStep(a, b, t)` blends a and b; it is not the shaders' smoothstep. The shape has its own (`Ramp`).

## Not yet

- The handles are part of the rigid bag: they do not swing, and a raised arm goes through one.
- Other colours (a colourway would be one tint), a printed logo, see-through plastic.
- Whether Plastivores wear or want them is the owner's to say.

## Tests

`PlasticBagTests` (EditMode: the slot; no face inside the head; the ridge, its corners, the hem and a handle on each side; the tones
of its picture; the prefab is the shape as drawn), `PlasticBagPlayTests` (PlayMode: put on through the bag it sits on the Head bone,
taken off it is back in the bag). Pictures: `PlasticBagCapture` (`plasticbag-*.png`).
