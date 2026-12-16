# Plastivores

The owner's species (2026-12-08): "humanoids that survived off plastic and genetically evolved to become a new species separate from
human"; "i kind of think they should have like a skinny mal nuirished look"; "i want there to be different types of Plastivores some
hostile some more civilized and you can conversate with and maybe recruit, do quests for, trade, etc.". Their plastic things
(2026-12-09): cutlery, "mostly bargaining tools when trading with plastivores, and maybe plastivores use them as weapons"; the plastic
bottle, "a bargaining tool you can collect for trading with plastivores".

Built 2026-12-09, the first two types. **Everything marked STAND-IN is mine, there so they can be met and tried; the owner's word
replaces it.**

## The two types

Both: the swordsman's make (`DuelistBuilder`, as a hobo is) on the starved body (`GauntSkin`, below), in the stand-in look (pink plastic skin,
plain white eyes: `PlastivoreLookBuilder`), no dash, a plastic knife to fight with and the fork and spoon of the set carried. Prefabs
in `Character/Plastivores/`, built by `PlastivoreBuilder` from the scene builder; each has its networked copy (`NetworkedEnemyBuilder`),
so every player in a session sees the same one.

| | Plastivore (civilized) | Feral Plastivore |
|---|---|---|
| Spawn name | `/spawn plastivore` | `/spawn feralplastivore` (or `/spawn feral`) |
| Toward players | minds his own business until hurt, walks the pavement as a hobo does | goes for anyone he sees |
| Weapon | plastic knife, put away until he is in a fight | plastic knife in his hand |
| Talks | yes (E): a name from the owner's list, the hobos' conversation screen | no |
| Trades | yes: a thing only for a plastic thing | no |
| Carries (STAND-IN) | fork, spoon, 2 PHIZZ cans, a flashlight | fork, spoon |
| XP (STAND-IN) | 25 | 40 |

## Cutlery that snaps in an NPC's hand

A plastic piece snaps on the third blow it lands or the first its guard stops (docs/PLASTIC_CUTLERY.md). For one who has a list in
place of a bag (`CarriedLoot`): the snapped piece goes on the end of his list (`SwordWeapon.Snap`), the whole one leaves it as his
hand is found empty, and the strongest he has left comes into his hand (`SwordsmanBrain.Arming`, as a hobo's bottle broken to nothing
is followed by the next). Knife, then fork, then spoon (`MeleeRanking`, the three at the very bottom), then his fists. What is left
of each is found on his body, and in the civilized one's stock to trade for.

## The trade

`PlastivoreLines.Takes`: he makes a trade that gives him **at least as many plastic things as the things asked of him**. Plastic
(`ItemRegistry.IsPlastic`): the cutlery whole and snapped, the plastic bottle full and empty, the plastic bag. A gift he always takes.
Refused, the trade window says why ("A plastic thing for each thing you take") and nothing leaves the bag (`NpcTalk.WhyNot`, checked
by the asker before anything is taken and again by whoever runs him). One for one is a STAND-IN: what each plastic thing is worth is
the owner's to say.

## What they say (STAND-IN, all of it)

`PlastivoreLines.Greetings` and `Stories`: four short greetings and one line of story, placeholders so the conversation screen has
something in it. `NpcTalk.Kind` says whose lines and rule a talker keeps (a hobo's or a Plastivore's).

## Where they are (STAND-IN)

Out of doors, in the streets: 12% of what appears there (`MobHabitats.PlastivoreShare`, taken from the ghosts' share: monsters 25%,
hobos 40%, Plastivores 12%, ghosts 23%), one in three of them feral (`PlastivoreKinds.FeralShare`). The owner has not said where they
live; the sewers have no spawning yet.

## Not built

- Quests and recruiting (no quest system, no followers).
- Their own looks, clothes and voices; more types. A player's Plastivore eats plastic (docs/SPECIES.md, "Eating"); the ones in the street do not yet.
- A Plastivore wearing the plastic bag.

## The body (2026-12-15)

Owner, with a photo of a very thin person from the side: "can we make plastivore look slightly more detailed like a anorexic human being", then "not too
detailed though try to maintain the cartoony graphics". So: few shapes and big ones. Four ribs a side with one dark line between each two, the belly drawn in under
their arch, hip bones, collarbones, shoulder blades, seven knobs of a spine, and knobs at the elbows, wrists and knees. Head, hands and feet are a human's, and it is
as tall.

It is a species' body like the others (docs/SPECIES.md): `PlastivoreBody.bytes` moves the points of the game's own body, `PlastivoreBones.png` tells the light how the
skin bends over the bones, both made by `SourceArt/PlastivorePerson` (its README has the why). **The player's Plastivore and the ones in the street wear the same one**:
`GauntSkin` on their prefabs only says which species they are. Clothes hang loose on it and nothing comes through them (looked at: shirt and jeans, cloak, jetpack).

The prefabs get their look's hair from the scene builder (`CityMassingSceneBuilder`), not from `PlastivoreBuilder`: the menu's "Rebuild Plastivores" alone leaves them
bald (`PlastivoreTests` says so).

## Tests and pictures

`PlastivoreBodyTests` (EditMode: as tall, thinner limbs, the belly in, four ribs, the joints thicker than the limbs). `GauntBodyCapture` (Explicit, `-Graphics`) writes
it beside a human, `Logs/CityShots/gaunt-*.png`.

`PlastivoreTests` (EditMode: the trade rule, both prefabs' make, the shares), `PlastivorePlayTests` (the civilized one leaves a player
alone, is named from the list and trades only for plastic; the feral one attacks; the knife snaps and the fork is in his hand).
`PlastivoreCapture` (Explicit, `-Graphics`) writes `Logs/CityShots/plastivores-*.png`.

## The owner's look and lines (2026-12-11)

- **The look** is the owner's character "Plastivore1" (pink plastic skin, a drawn face, purple hair), its save copied over the stand-in
  (`Character/NpcLooks/Plastivore.json`; owner: "make the latest character i made the plastivore skin"). Both types wear it, hair and all
  (the scene builder gives the Plastivores their look's hair now, as it does the hobos). `PlastivoreLookBuilder` only writes the
  stand-in when that file is missing.
- **What a Plastivore who is not hostile says** when spoken to is the owner's list, word for word (`PlastivoreLines.Greetings`, eight
  lines so far). Where the line is a question ("Yo you got any plastic I can have?" and the two hungry ones) the player's answers are
  **Yes** and **No**: yes opens the trade, no ends the talk (`NpcTalker.Asked`, `AnswersNow`). The other lines keep the usual answers
  ("Let's trade", "Tell me about yourself", "Bye"). His story and the trade window's "A plastic thing for each thing you take" are
  still stand-ins. Test: `PlastivorePlayTests.AskedForPlasticThePlayerAnswersYesOrNoAndYesOpensTheTrade`.
