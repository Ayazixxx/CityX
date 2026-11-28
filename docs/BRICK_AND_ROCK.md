# Brick and rock (2026-11-27)

Owner: "make a weapon thats just a brick you can click to bash into someone or hold right click to aim and click throw it. make a weapon that
just a large rock around the same size maybe a bit bigger that works the same way". Then, of the brick: their own Meshy model, "you can use this
for the brick model", "lower the face count to a reasonable amount", "try to get it as low as possible while maintaining the brick shape".

## The items (`Items/ThrowingStoneKinds`, `Weapons/StoneShape`)

| Item | Console | Look |
|---|---|---|
| `brick` "Brick" | `brick` | the owner's Meshy brick, trimmed from 638,798 triangles (`SourceArt/Brick/brick_trim.py`, kept in `Weapons/Stones/Source/brick.obj`), fired-clay red |
| `rock` "Rock" | `rock`, `stone` | made in code (`StoneShape.Lumpy`): a lumpy, slightly flat ball, grey, a little bigger than the brick |

`/equip` or `/spawn` either. Common, one to a slot. 2.4 times a real one, as the hands are (a brick 52 x 26 x 16 cm in the game).

## How it plays (`ThrowingStone`)

| | |
|---|---|
| Carried | raised in the right fist as a bottle is (the bottle's carry, `IRaisedCarry`); the brick by its end, its broad face on the palm; the rock on the palm |
| Left-click | swung: the one-handed sword's own swings and heavy (`SoulsSwordCombat`), blunt. It never breaks |
| Right-click held | the aim, the bottle's (`BottleThrower`, `BottlePoseDriver`); a click from it throws at the crosshair |
| Thrown | leaves the hand at the throw's release, tumbling, and hits the first thing it meets (a window it hits is taken out). Then it lies there as an item anyone can pick up with E (`ThrownBottle.LandsAsItem` -> `DroppedItems`) |

**Damage** (base, before Strength; my numbers, a little over a bottle's since it does not break, thrown a little more than swung as the owner
ruled for the bottle):

| | swung | thrown | thrown at |
|---|---|---|---|
| brick | 10 | 12 | 16 m/s |
| rock | 12 | 14 | 13 m/s |

## Other players

A swing travels by its name as every sword swing does; the aim and the throw are the bottle's events (`BottleThrower`: the brick and the rock
are last in `Throwables`, so the bottles and drinks keep their numbers). Their copy of the throw flies and hurts no one; only the thrower's
machine lays the item down, shared through the server like any dropped item, so it shows on every screen and only one player can take it.

## Tests

`ThrowingStoneTests` (items, rarity, throw order; the models closed, facing out, their sizes, the rock a little bigger; held on the palm's side;
the owner's model turned into the hand without mirroring; the brick in the game trimmed low), `ThrowingStonePlayTests` (swung three times, it
lands and stays in the hand; thrown, it hurts the body it hits, then lies there and can be picked up; another player's copy leaves nothing).

## Not done

- No sounds of their own: a thrown one lands silently.
- The fingers are set amounts, not wrapped to the surface as the bat's are (`HandleGrip.Around`): look at them close up.
- No rock model from the owner: made in code.
