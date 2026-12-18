# CityX: project context for Claude

Unity port of a Godot game: a procedurally generated multiplayer megacity with third-person combat, parkour, spells and a jetpack.
**The owner is not a programmer.** Explain results in plain language: what changed, how it looks or feels, what to try in the game. Decide technical details yourself.

## Stack
- Unity **6000.3.21f1**, URP **17.3.0**, Input System **1.20.0** (new handler only; never use `UnityEngine.Input`), uGUI 2.0.0, Test Framework 1.6.0.
- Networking: **FishNet** (git package), owner-authoritative player bodies, server relays.
- Target: **Windows PC** (D3D12 player, 60 fps budget). Consoles later: don't hard-depend on mouse and keyboard.

## Layout
- Repo root = the **original Godot project** (`project.godot`, `main.gd`, `player/`, `city/`...). **Read-only reference** for porting: read the `.gd`, reuse its assets. Never edit it.
- `CityX/` = the Unity project. Code is in `CityX/Assets/CityX/<Area>/`, one assembly each: `Core`, `Items`, `World` (pure city/plan logic), `Character`, `Weapons`, `Wearables`, `Vehicles`, `View` (mesh building, chunk streaming), `UI`, `Net`. `Spike/` is a networking sandbox: ignore it.
- Editor-only builders live in `*/Editor/`. Tests: `Assets/CityX/Tests/EditMode` and `PlayMode`.
- `Character`'s runtime scripts sit in topic folders: `Player`, `Movement`, `Posing`, `Combat`, `Abilities`, `Stats`, `Body`, `NPC`, `Network`, `Interaction`, `Story`. `View`, `UI`, `Weapons`, `World` and `Wearables` likewise (`View/Glass`, `UI/Hud`, `Weapons/Spells`, `World/Buildings`, `Wearables/Garments`, ...; the table is in `docs/CODE_STYLE.md`). `tools/cityplan` and `tools/floorplan` list `World`'s files by path: after moving or adding one there, `dotnet build -c Release` both. Big classes are split into partial files by topic (`PlayerLocomotion.Climbing.cs`). Namespaces stay one per assembly.
- `CityX/SourceArt/<Move>/` = moves animated in Blender (driven through the Blender MCP, `.mcp.json`). Its scripts rebuild the rig, bake the poses and export JSON to `Resources`, which `BakedMotion` plays bone by bone after the Animator. The `.blend` is not committed. Example: `docs/OCTASLASH.md`.
- `docs/*.md` hold the design notes per feature (CLIMBING, FIST_COMBAT, MULTIPLAYER_STATE, ...). Read the relevant one before changing a feature; update it after.
- `docs/GAME_DESIGN.md` is the whole-game plan (progression, world layers, death, karma, factions, roadmap, open decisions). Read it before starting any new system; build in its roadmap order.
- `tools/unity_tests.ps1` runs tests headless.
- `tools/model_qa.py` checks every model that comes in (Meshy zip, owner's fit, bake) before it goes into the game; show the owner its labelled picture and record the findings they say are meant with `--keep` (`docs/MODEL_QA.md`).
- `tools/codehealth/*.pl` (Git Bash, seconds each) list repeated code, names nothing uses, listeners left on, what per-frame code makes, and oversized files: lists to read before a clean-up, not verdicts (`docs/CODE_STYLE.md`, the 2026-12-12 review).

## Commands (PowerShell; the Unity editor must be closed)
- `powershell -ExecutionPolicy Bypass -File tools/unity_tests.ps1 -Platform EditMode|PlayMode [-Graphics] [-Filter CityX.Tests.SomeTests]`
- `perl tools/compile_check.pl [--define CITYX_BENCH] [Assembly ...]` (Git Bash): errors and warnings in under a minute WITHOUT opening Unity
- Rebuild the generated scene and prefabs: `"C:/Program Files/Unity/Hub/Editor/6000.3.21f1/Editor/Unity.exe" -batchmode -quit -projectPath CityX -executeMethod CityX.ViewEditor.CityMassingSceneBuilder.Build -logFile Logs/x.log`
- A body mesh change (`FusedBodyBuilder`) also needs `CityX.CharacterEditor.CharacterRebuild.RebuildAll` (civilians) and `CityX.UIEditor.TitleScreenBuilder.Build` (the character creator): each saves its own bone list, and a stale one scatters the body's parts (`SharedBodyBindingTests` guards it). The species' bodies (`SourceArt/LizardPerson`, `RobotPerson`, `CyclopsPerson`, `PlastivorePerson`, `CactarianPerson`, `PhantomPerson`, `BeastPerson`: `build.sh`) are made from it too, and a human's skin lines (`SourceArt/HumanSkin`).
- `CityMassing.unity`, `Player.prefab` and `NetworkedPlayer.prefab` are **generated** by the builders (`CityMassingSceneBuilder`, `PlayerRigBuilder`, `NetworkedPlayerBuilder`). Change the builder, rebuild, never hand-edit the output. New serialized fields or components need a rebuild.

## Architecture conventions
- **Pure logic in plain classes, thin MonoBehaviours around it** (e.g. `LedgeProbe`, `FistStrikes`, `ClimbLimbStepper`): the maths is unit-tested without a scene, the component only wires it in.
- The city is a **pure function of the world seed and coordinates** (`new CityWorld(seed)`): a chunk is built from its own coordinates alone, so server and clients agree without sending geometry.
- Procedural poses (IK, torso twist, climb limbs) run in `PlayerLocomotion.LateUpdate` **after** the Animator, with `TwoBoneIK`. The animation driver is told states **by name**; no parallel animator-parameter state machines.
- Tuning data goes in ScriptableObjects or serialized fields, with named constants, not scattered numbers.
- The grapple swing is the ragdoll itself on a rope joint (docs/GRAPPLE_RAGDOLL.md). Never drag a ragdoll, or one arm, along a swing the controller computes (failed six times), and pull a hanging body by a push on all its bodies alike, not on its torso alone.
- **Code style: `docs/CODE_STYLE.md`** (read it before writing code). Reuse the shared helpers it lists (`TransformSearch`, `UiKit`, `CreatorKit`, `StillPose`...) and never paste a helper into a second file. Keep one topic per file. Commit no diagnostics or dead code. Keep comments to the why, and put the history in commits and docs. Keep the build at zero compiler warnings. A "no garbage" test counts with `Tests/EditMode/GarbageMeasure` (`GC.GetAllocatedBytesForCurrentThread` reads nothing in Unity).

## Hard rules
- **Multiplayer-first**: anything a player does or has (ability, held item, movement) must be visible to other players in the same commit: `IReplicatedAbility` or `ICosmeticMountable`, wired in `PlayerAbilityWiring` / `NetworkedPlayerWiring`, with a test. Guard tests enforce it. Spec: `docs/MULTIPLAYER_STATE.md`.
- Every change gets tests. Run EditMode and PlayMode before committing. **A full run is green** (since 2026-10-31: the corpse-fling test used to depend on test order, and the straight-street-stair test reported Inconclusive on seeds without one; now it tries earlier worlds' seeds too). A FAIL is yours.
- **Verify visuals by rendering** (the Explicit `*Capture` tests with `-Graphics`) and looking at the images. Green tests do not mean it looks right.
- Keep assets small: no embedded textures, bake and trim meshes.
- **City-generation change = reroll the world seed, or raise `CitySeed.PlanRevision`** (to keep a world worth keeping: saved homes are tied to both, so those of the old layout are set aside either way). The seed is one constant, `CitySeed.Default` (`World/CitySeed.cs`, currently `33294469`, revision 2): the code, the editor tools and the tests all read it. The scenes hold a copy, so rebuild them after changing it.
- If an open Unity editor blocks a headless run, **kill `Unity.exe` yourself without asking**. Never edit `.cs` files while a test run is in progress (it causes false failures).
- **Commit each finished task** after its tests pass, with the `Co-Authored-By` line. **Never push** unless asked.

## Non-obvious facts
- The player is **2.6 m tall** (`BodyRig.StandingHeight`): real-world sizes are about 1.3x (a door is a whole 3.2 m window row).
- FishNet: `IsOwner`/`IsSpawned` throw on a body that never joined a session (singleplayer, the baked player). Guard with `NetworkObject != null` first (see `IsLiveOwner`). `NetworkObject` goes only on the baked scene player and `NetworkedPlayer.prefab`, never on `Player.prefab`.
- In batch captures frames are about 0.4 ms: set `Time.captureFramerate = 60` before rendering anything timed (IK steps, animators). A cube seen edge-on along its face is invisible.
- `InputTestFixture`: one key event per frame, and a Mouse device is required. Runtime instance IDs are not ordered.
- `StreamAround` never re-details a chunk loaded far; captures must `Rebuild()`.
- **What a PlayMode test class leaves standing is destroyed when the class ends** (`Tests/PlayMode/LeftoverSweep`; `CityX/Logs/TestLeftovers.txt` names who left what after a run). Within one class a test still meets what the tests before it left.
- **Every test runs on the classic city** (`ClassicCityScaleFixture`), but the game plays the varied one (`CityScale.Default`): other roads, other node ids, wider streets. `tools/cityplan` measures the game's city; a capture that should show what is played sets `CityScale.Active = CityScale.Default` first (`TrafficCapture`).
- **The body must look like Godot's** (`docs/CHARACTER_LOOK.md`): shaped and bound arms-down (`BodyRig.ShapePositionOf`/`RestBindMatrix`); walk/run/idle clips are **baked from the Godot clips** (`GodotMotionBaker`); the humanoid avatar's twist distribution stays **0**; ragdoll rigidbodies must have **interpolation off while kinematic**. Each of these, undone, tears or distorts limbs in sprints (`LimbFlipPlayTests` guards it).
- **The ground is graded to the roads** (`World/Plan/RoadGrading`, docs/SUBVERSION_CITY.md): `PlanFields.Height` / `plan.GroundHeight` is the ground AS BUILT (roads level across, a junction one plane, banks beside them); `RawHeight` is the land alone. Anything laid out before the roads are final (the roads, the expressways) saw the land; `ExpresswayFooting` sets ramps and piers down afterwards.
- **The inside of a block** (`docs/OPEN_SPACE.md` section 11): lots are cut as a ring round a court in big blocks, cuts can be alleys (`PlanBlock.Alleys`, `Courts`, `PlanLot.Edges`), and `World/Ground/BlockGrounds` gives every piece of open ground a use, its fences and its things. `tools/cityplan -- openground` measures it.
- **The sewers** (`docs/SEWERS.md`) are a pure function of the plan, like the city (`SewerPlan.For(plan)`): nothing of them is stored or sent. Everything under the ground faces INTO its tunnel (physics and the facade shader both ignore back faces), so a camera standing in the rock sees through to the sky: under the ground it comes in close instead. The body has a 1.8 m person's legs under its 2.6 m, so a ladder's rungs are a real 30 cm apart.
- **The light** (`docs/LIGHTING.md`, 2026-12-11): the sun's path leans (64 degrees up at noon) and it casts shadows whenever it is up; the day's shade is a bright cool fill, the night is near black on the owner's word; a room's ceiling lamps are kept to their room's box by six named rendering layers (`CityLightLayers.MarkRoom`). Before and after any change to the light, render `LightingAuditCapture` (`-Graphics`, `CITYX_SHOT_TAG` names the set) and lay the two sets side by side. Run scene-loading captures one at a time: three in one Unity run stall.
- A GIF pasted into chat reaches you as ONE still frame. To study a reference move, split the GIF file on disk into every frame (System.Drawing from PowerShell, `Image.SelectActiveFrame`) and read the frames.
- Shell quirks (Windows, Git Bash): heredocs containing apostrophes fail, and multi-line `sed -i 'a\'` collapses onto one line; use the Write/Edit tools for multi-line code.
- Persistent memory notes live outside the repo (the Claude memory folder), not here.
