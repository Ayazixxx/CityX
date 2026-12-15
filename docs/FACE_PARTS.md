# Premade face parts

Owner, 2026-12-15: "we will make a bunch of eyes, nose, mouth, etc options ingame that looks good on the playermodel, and can be animated like the
eyes look around and the mouth opens ... but we would also have a "war paint" section of the creator where you can just draw whatever you want".
So a face is made of parts that move, and drawing stays exactly as it was, over them or instead of them: a player who picks no part has today's
blank head.

**Built: the mouths.** Eyes are next, then brows, noses and extras. An earlier plan of flat pictures laid over the paint was dropped with this
request (it is in git, this file before 2026-12-15): a picture cannot open.

## The owner's rulings

- Mouths go **inward**, hardly out of the face at all, and open by a jaw. Most will be small.
- **Slit**, the first: a horizontal line, no teeth, a slit that opens; a bold line when shut. For every species.
- **Grin**, from the lizard person's first model: rests **open and smiling**, and shuts from there to a smile line, "a slight black line" left.
  For humans and lizard people only.
- Teeth are ivory for now. "later we are going to add the ability so select the color of everything you have selected, so eye color, pupil color,
  teeth color, etc.": so every part's colours are its own on the save and on the wire from the start (`FaceLook.Teeth`). There are no pickers yet.

## What is where

| What | Where |
|---|---|
| Which mouths there are, their names, who can have which | `Core/Mouths` |
| What a character chose, as saved and sent | `Core/FaceLook` (`CharacterSave.Face`) |
| A mouth's shape, shut to open | `Character/Body/MouthShape`, read from `Character/Resources/Faces/<key>.bytes` |
| The colours inside it | `Character/Body/FaceColours` |
| How far open it is from moment to moment (plain, tested) | `Character/Body/MouthMotion` |
| The mouth a body wears | `Character/Body/FaceMouth`, on the head's object |
| Choosing it | `CharacterCreator.Face`, `UI/Creator/FacePage`, `MouthTiles`, `FaceIcons` |
| Where the shapes are made | `SourceArt/Mouths` (Blender, headless) |

## The head with a mouth

The plain head is a sphere. A head with a mouth is **the same sphere with a hole in it**: its skin goes round the hole, and behind the hole are the
dark and the teeth. It is one mesh with two materials, the head's own (so the paint, the scales and the metal are on it as before) and one for what is
inside.

- **No bones.** The shape is kept as 25 heads from shut to open, made the first time they are drawn and shared by everybody with that mouth;
  moving the mouth is giving the renderer another of them. A crowd with mouths costs no skinning and no garbage.
- **The skin stays on the sphere** while the jaw moves: each point is kept as an angle round the axis from ear to ear, so it slides round the head
  instead of cutting through it. Helmets, masks, hair and beards therefore still fit.
- **At rest the paint lies where it does on the plain head.** So the creator's brush and its click target go by the plain head
  (`FaceMouth.PlainHead`), and a drawing does not shift when a mouth is put on or taken off. As the jaw opens, paint on the chin moves with it.
- The rounded lip and everything behind it is dark (a white lip showed as a hair-thin white ring round the open slit).

## What moves it

Everything that moves a mouth is known on every machine already, so only **which** mouth it is gets sent:

- the player's **voice** in voice chat, louder is wider (`PlayerVoiceCapture` for their own body, `VoicePlayback` for a copy). An open microphone in a
  quiet room does not count as talking;
- **striking** with fists or a sword, and **being struck** (`PlayerAnimationDriver.Fought`, raised for the owner and for copies). A slit opens, a grin
  bites shut;
- **death**: the jaw hangs slack;
- being **chosen** in the creator: it opens once, or shuts once, to show that it does.

A cut-off head keeps its mouth and a burst one's teeth fly with it: both are the head's own mesh.

## Adding a mouth

1. A script beside `SourceArt/Mouths/slit.py`: the lip's line shut and open, and what is behind it. `kit.py` makes the skin round it, checks that
   none of it tears or folds, and writes the file. `grin.py` needs the lizard's teeth, which `scan.py`, `trace.py`, `teeth.py` and `split.py`
   take out of the owner's model in that order.
2. A line in `Mouths.All`, at the end.
3. `CityX.UIEditor.HairIconBaker.BakeFacesAndRebuild` (batch): its tile's picture, and the title screen with the tile in it.
4. `MouthTests` then holds it to the sphere, the paint and its picture; look at it with `MouthCapture` (-Graphics).

Tests: `MouthTests`, `MouthPlayTests`, `DismembermentPlayTests.Mouth`, `NetworkedPlayerStateSyncPlayTests.HairstyleBeardAndColourShowOnAnotherPlayersCopy`,
`CharacterServiceTests`, `RelayChecksTests`.

## Still to do

- Eyes (looking about, blinking), brows, noses, extras: the FACE tab has their chips and says they are coming.
- The colour pickers, when the owner asks.
- The DRAW tab is to be called WAR PAINT once there is a face to choose; until there are eyes most faces are still drawn there.
- A moustache sits where a small mouth is and lies across the grin's teeth.
