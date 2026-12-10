# Plastic cutlery (2026-12-09)

Owner, with a picture of a white plastic spoon, fork and knife: "can you make basic plastic cutlery as usable weapons that snap and break
after 3 hits are are rendered unusable. it still stays in your inventory though as "broken plastic fork/spoon/knife" these will be mostly
bargaining tools when trading with plastivores, and maybe plastivores use them as weapons. make them very low damage like the butter knife
but slightly less." And, while it was being built: "make them also break after 1 block".

## What it is

- **Plastic Fork, Plastic Spoon, Plastic Knife** (`plastic_fork`, `plastic_spoon`, `plastic_knife`): Common, one-handed, fought as the
  butter knife is (a dull knife: the knife's quick moves, no edge, nothing cut off). A blow is **3** (`KnifeRules.PlasticDamage`; the
  butter knife's is 4).
- **It snaps** on the **third blow it lands** (`KnifeRules.PlasticBlows`), or the **first blow its guard stops** (a held guard, a parry
  or a lucky block; a blow a raised shield took does not count). Its end flies off spinning, there is a crack, and the hand is empty.
- **What is left** goes into the bag as **Broken Plastic Fork / Spoon / Knife** (`broken_plastic_*`): junk, which nothing can hold or
  wear. If the bag is full it drops at the feet.
- **The blows are remembered**: one put away after two blows snaps on the next one it lands. A fresh one never used stacks with the
  others (10 to a bag slot); a used one keeps a slot to itself; snapped ones stack 20 to a slot.
- In the console: `fork`, `spoon`, `plasticknife`, and `brokenfork`, `brokenspoon`, `brokenknife`.

## How it is built

- `SwordWeapon.Brittle.cs`: any `SwordWeapon` can be brittle (`BlowsToSnap`, `BrokenItemId`, `SnapsOff`: the part of its model that
  flies off) and plastic (`Plastic`: its damage). It counts `RegisterLandedMeleeHit`, listens to its holder's `PlayerVitals.GuardStruck`
  and `Deflected`, and keeps its count as its `ItemInstanceData.Durability`. The snap waits for the end of the frame: it is asked for in
  the middle of a swing's sweep. Then `OnUnequip`, the slot cleared, and `Inventory.AddOrSetDown` of the broken thing.
- `ItemRegistry.JunkCategory`, with an empty equip slot: a thing only carried. `Inventory.EquipItemId` refuses a thing with no slot (it
  has a prefab, to lie on the ground when dropped).
- `PlasticCutleryBuilder` (editor) draws all six in code: flat white mouldings (a handle all three share, a head each: four tines, a
  dished bowl, a blade with a row of teeth) and, snapped, the handle with a jagged stub. 1.5 times a real one's size for this body, to be
  made out in the hand. `SnapSound` is the crack, made in code.
- Other players: it is a held weapon like any other (`ICosmeticMountable`, `NetworkedPlayerWiring`), so its copy leaves the hand when
  it snaps. The piece flying off and the crack are the holder's own machine's only.

## Not yet

- **Trading with Plastivores** (what the owner made them for): there are no Plastivores in the game yet. What a whole one and a snapped
  one are worth to them is the owner's to say.
- **Plastivores (or anybody else) fighting with them**: they are left out of `MeleeRanking`, so an NPC handed one only carries it. An
  NPC's gear does not yet know how to lose a weapon that snaps.
- The broken-off piece is the whole head, though the snapped model keeps a stub of it.

## Tests

`PlasticCutleryTests` (EditMode: the registry, the prefabs, the cards, another player's copy), `PlasticCutleryPlayTests` (PlayMode, on
the game's own body: the third blow snaps each of the three and the blows are remembered in the bag; one blow stopped snaps it; fresh
ones stack and a used one does not; a snapped one cannot be held). Pictures: `SwordStrikeCapture.RenderThePlasticCutleryInTheHand`
(`grip-plastic-*.png`); the bag's icons from `ItemIconBake`.
