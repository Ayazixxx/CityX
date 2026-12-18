# Looking at its hands (2026-11-27)

Owner, with a recording of himself (`IMG_9525.mov`, 5.4 s, filmed from the front): "make an animation based on the guy's movements in this video. this is meant to play after you finish drawing your character so lets just have it play when you select hair for now. its just a man looking at both sides of his hands. try to match the full bodys movements exactly. we tried to match the default idle position but it can be hard to match exactly so just assume he is in the default idle position in the beginning and returns to it at the end".

## What the recording shows (30 frames a second)

| Frames | What he does |
| --- | --- |
| 1 to 24 | Stands with his arms hanging, eyes closing. |
| 25 to 45 | Bows his head as the hands come a little out from the thighs and turn their backs up. |
| 49 to 61 | Forearms level in front of the belly, elbows out past the shoulders, hands inside them, backs up, fingers spread. He looks at the backs. |
| 65 to 77 | Turns the hands over, the left a frame or two ahead of the right, through thumbs up (69) to palms up, a little higher and wider, tipped toward the face. |
| 81 to 101 | Looks at the palms, head bowed its furthest. |
| 105 to 117 | Hands turn thumbs up again and sink; the head comes up. |
| 121 to 133 | Arms back down by the sides, elbows a little out. Head level. |
| 137 to 161 | Chin lifts, chest rises. The recording ends there. |

And through the looking **his head turns from one hand to the other** (owner, the same day: "did you take notice to the guys slight head turn looking from one hand to the other in the video? follow his nose for a guide for how far his head should turn, its very subtle but when he looks down he turns his head and looks at each hand and i want that to be visible in the animation"). By his nose, frame by frame:

| Frames | Where his nose points |
| --- | --- |
| 41 to 45 | To his right hand, about 12 degrees, as the hands come up. |
| 51 to 63 | Across to his left hand, about 8 to 10 degrees, over the backs. |
| 65 to 71 | Back through the middle as the hands turn over. |
| 79 to 103 | To his right palm, further than before: about 19 degrees at frame 89. |
| 105 to 113 | Straight again as the head comes up. |

## What the game does

- **The clip** (`Character/Resources/Creator/LookAtHandsMotion.json`, 5.3 s at 30 frames a second, the whole body) follows those frames one for one, with two changes: the first half second of standing still is cut, so it answers a click, and 0.45 s is added after the recording's end to bring the lifted chin back down into the idle.
- **Its two ends are the game's idle**, measured on the creator's own body: the hands hang a little ahead of the thighs, and the face is lifted about 16 degrees and turned 6 to its right. The idle gives way to the clip over the first 0.3 s and takes the body back over the last 0.3 s (`LookAtHands.Weight`), while the clip stands still.
- **The head turns as his does**, by the angles above, about the upright, the neck taking 0.4 of each turn (`look_pose.NECK_SHARE`, the keys' `turn`). The recording has him look at his right palm only; so does the clip.
- **The head bows half as far as his** (owner, the same day: "he looks too far down it looks like his head is coming off his body make it a more casual looking down position"): at most about 22 degrees against his 44, the head's turn from hand to hand kept as it was. This body's big round head on its short neck looked to tip off it at his angle.
- **A hand turned over is turned by the forearm**, not at the wrist alone: half of the turn about the arm's length is the forearm's, half the wrist's (`look_pose.FOREARM_SHARE`), so neither the elbow nor the wrist pinches.
- **For now it plays when the HAIR tab is pressed** (owner, later the same day: "make it so it plays that animation when you press the hair tab not the hairstyles"; `CreatorTabs.Press`, `CreatorLife.LookAtItsHands`). Picking a hairstyle does not play it. Its real place is after the drawing is finished; nothing is built for that yet.
- **In the T-pose** (holding still to be painted) the HAIR tab does not play it (owner, 2026-12-18: "make it so if you press hair when in t pose then it doesnt do the looking at hands animation"). Asked for there by anything else, the body lets its arms down for the look and lifts them again after it. The HAIR tab pressed again while it is looking does not start it again. The T-pose button ends it. A stroke drawn on the body stops it where it is, as it stops the idle.
- **The feet stay on their spots** (`PlantedFeet`, as in the idle).

## How it is made

`CityX/SourceArt/LookAtHands/`: `look_pose.py` (the keys, each named by the recording's frame, and the bake) and `look_build.py`:

```
blender --background --factory-startup --python CityX/SourceArt/LookAtHands/look_build.py -- --sheets <folder> --export CityX/Assets/CityX/Character/Resources/Creator/LookAtHandsMotion.json
```

The sheets show the clip at the recording's own frames (every fourth) from the front, the side and over the shoulder, to lay beside the recording. In the game: `CreatorViewCapture.RenderTheLookAtItsHands` (Explicit, -Graphics) writes `Logs/CityShots/creator-look-NNN.png`, NNN the recording's frame, with two eyes and a nose dabbed on the head to follow its turn by.

The game plays it with `BakedBones` (a baked pose put on a body's bones by name; the ragdoll's get-up uses the same), from `CreatorLife.LateUpdate`, after the Animator and before the feet are held.

## Differences from the recording

- No eyes close: the face is the player's drawing.
- The fingers are the idle's. The recording's fingers spread over the backs and cup under the palms; the clip has no finger bones.
- This body's forearms are short for its upper arms and its torso is narrow, so the hands sit closer to the belly and nearer its edges than his do.

## Tests

`LookAtHandsTests` (the clip is there, the whole body, ends as it began, nothing jumps), `LookAtHandsPlayTests` (the HAIR tab pressed by its own button, a hairstyle picked first not starting it: the head to its right hand as the hands come up, backs up at the belly with the head bowed and turned to its left hand, then palms up tipped toward the face with the head to its right, the chin lifted at the end, the feet never moving, standing as it stood after; the clip's ends against the idle; the HAIR tab in the T-pose leaving it so; from the T-pose and back; asked twice; ended by holding still).
