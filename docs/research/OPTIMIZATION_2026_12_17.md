# Optimization research: file size and weak PCs (2026-12-17)

Read-only research. Nothing in the game was changed. Tags: [M] measured (build report, benchmark docs), [C] read from code/settings,
[E] estimate (not tried), [W] from the web (dated, linked at the end).

Build today: 267.7 MB unpacked, 104 MB zipped [M]. By file type in the build report [M]: png 215 files 77 MB, .asset (meshes, atlases)
238 files 34 MB, mp3 36 files 17 MB, jpg 22 files 13 MB, fbx 4, json 3.6, shaders 3.6, glb 3.5, wav 3.1. Engine side (the Play build)
[M]: CityX_Data 218 MB, UnityPlayer.dll 36 MB, Managed 40 MB, MonoBleedingEdge 9, D3D12 5.

## 1. File size

### 1a. Nobody could tell (ranked by MB)

| # | What | Saves | Where | Risk |
|---|---|---|---|---|
| 1 | Title music `UI/Audio/TitleRooftopNight.wav` is raw PCM (compressionFormat 0): 2.9 MB. As Vorbis q0.6, about 0.3 MB [E] | ~2.6 | its `.meta`: compressionFormat 1, quality 0.6 | none; a loop heard once on the title |
| 2 | Menu button pictures `UI/Textures/Menu/Menu*.png` are 1024x299 (not a multiple of 4), so Unity cannot block-compress them: 1.2 MB each, uncompressed RGBA [C+M]. Make the canvas 1024x300 (or 1024x304), or import at 1024x256 | ~4.5 (4 big ones) + ~0.4 (Settings pair) [E] | the PNGs (pad by 1 px of transparent) | none if padded by transparent pixels; check the menu layout uses the sprite's size, not the pixel size |
| 3 | `BulletHoleCrack.png` 1024x1024 is stored uncompressed on Standalone (textureCompression 0): 4.0 MB; BC7 would be 1.4 MB [C+E] | ~2.6 | its `.meta`, Standalone override compression 2 | low; a bullet hole seen small; a before/after of one wall is cheap insurance (it was cleaned up once for a "visible square") |
| 4 | Radio and long music at Vorbis quality 1.0: `city_ambience` 8.1 MB, `stars`, `agriculture`, `ooga_booga`, `ruins1` (all quality 1, streaming). Quality 0.5 sounds the same to nearly everybody at game volume and is about 40% smaller [E] | ~5-6 | each `.meta` `quality: 0.5` | very low; the owner could A/B the radio tracks |
| 5 | `city_ambience.mp3` stereo -> mono (`forceToMono`) if it is a diffuse hiss, not a panned scene [E] | ~2-4 on top | its `.meta` | low; listen once |
| 6 | Sounds heard from one point (hits, gunshots, claw noises, glass) all stereo (`forceToMono: 0`): about 2-3 MB of short clips [C+E] | ~1 | each `.meta` | none for 3D sounds (they are mixed to mono by the 3D panner anyway) |
| 7 | Build folder housekeeping for the playtest zip: leave out `*_BurstDebugInformation_DoNotShip` (1 MB), `UnityCrashHandler64.exe`; Tests/Spike Resources (0.25 MB, `Tests/Resources/CityX.Golden/city_golden.json` is in the build report) [M] | ~1.3 | zip script; move golden file out of a Resources folder | none |
| 8 | Zip with 7-zip/LZMA2 instead of Windows zip: 104 MB -> perhaps 85-90 MB [E]. On Steam, delivery is compressed by Steam itself, so this matters only for the friends' zip | ~15 download | the zip step | none |

Subtotal about 17-20 MB unpacked; I found no unused file in the Resources folders over 60 KB (each of 25 checked is named in code or prefabs) [C].

### 1b. Would need a picture before and after

| # | What | Saves | Where | Risk |
|---|---|---|---|---|
| 9 | Four 2048 character textures stored at 5.3 MB each: `Species/LizardScales` (RGB, "High quality" = BC7), `Species/CyclopsFlesh`, `Species/PlastivoreBones`, `Wearables/MeshShirt`. A 2.6 m body fills a few hundred pixels on a 1080p screen. At 1024: 1.3 MB each [M+E] | ~16 | `.meta` maxTextureSize 1024 (Standalone override) | medium: close-ups in the character creator and printed shirts; look at the creator and a close inventory picture |
| 10 | `LizardScales` RGB at "Normal quality" = DXT1 2.7 MB instead of BC7 5.3 (stacks with 9 only if kept at 2048) [C+E] | ~2.6 | `.meta` textureCompression 1 | low-medium: a fine scale pattern may band |
| 11 | Printed shirts and other 2048 clothes: `Prints/*PrintShirt.png` (2.7 MB each), `RedStripedTShirt`, `CrimsonBoombox` (2.7 MB): to 1024 saves about 2 MB each; about 6 files [M+E] | ~10-12 | `.meta` | medium: the print is the player's design; judge by the heat-press screen |
| 12 | 22 clothes JPGs 1024x1024 at 683 KB each (13 MB total): at 512, 170 KB each [M+E] | ~11 | `.meta` maxTextureSize 512 | medium: coats seen close in the creator; maybe only the jeans/sneakers |
| 13 | City facade pair `View/Textures/FacadeAlbedo` + `FacadeNormal` 2048, 5.3 MB each (10.6 MB): to 1024 saves 8 MB, also less memory and bandwidth on a weak card [M+E] | ~8 | `.meta` | high for the look of the city (it is everywhere); only with a side-by-side render |
| 14 | `PhizzTaste.png` 1280x720 costs 3.5 MB in the build where DXT5 would be about 1.2 MB: it is probably imported uncompressed or at a larger size; also the Phizz can and bottle labels at 1024 (1.3 MB each) [M+E] | ~2-3 | `.meta` | low-medium: an advert on a building, seen from far |
| 15 | URP ships 10 film-grain textures (2.5 MB) + SMAA lookup (0.3): kept because the post effects reference them. Dropping film grain removes the textures [M+E] | ~2.5 | camera post profile | a look decision; ask the owner |
| 16 | Mesh `.asset` files, 34 MB in total (WraithBody 3.4, FusedBody 3.3, DannyMesh 1.7, 16 skin atlases of 672 KB each, many clothes meshes 0.3-0.8 MB). Check that vertex compression and "Optimize Mesh Data" are on in Player settings, and that the 86k-triangle body is the same on all species [C: docs] | ~3-6 [E] | Player settings: Vertex Compression, Optimize Mesh Data | medium: precision on the body; never touched without the body capture tests |

### 1c. Engine and libraries (about 95 MB of the build)

- Managed stripping: `managedStrippingLevel` is not set, so the default (Minimal) applies [C]. Medium would cut `mscorlib` 4.6 MB,
  `System.Xml` 3.2, `System` 2.6, `System.Data` 2.1, `System.Drawing` 0.5, UI Toolkit 2.4, Visual Scripting (4 dlls, ~1.5), Timeline,
  `FishNet.Demos.dll` [M]: maybe 8-15 MB of Managed's 40 [E]. Risk: HIGH for an unattended change: FishNet and Newtonsoft use
  reflection; each needs a `link.xml`. Only with a full online test with two players after.
- Packages that ship code the game does not use [C: manifest]: `com.unity.visualscripting` (4 dlls), `com.unity.timeline`,
  `com.unity.ai.navigation` (only if nothing uses NavMesh; grep first), `collab-proxy`, the two IDE packages (editor only, no cost).
  Removing visualscripting and timeline: about 2-3 MB [E], low risk, but the package manager rebuilds the project once.
- `FishNet.Demos.dll` is in the build [M]: it is in the git package; it is tiny (under 0.5 MB, [E]). Not worth embedding the package.
- IL2CPP would drop `mscorlib`/`System*` but was timed and rejected on 2026-12-17 (title load slower) [M].
- Unity's own `UnityPlayer.dll` 36 MB, `D3D12` 5 MB (D3D12Core), Mono 9 MB are fixed. Disabling built-in modules
  (Physics2D, Terrain, Video, Vehicles, ...) in the package manager would take a few MB of managed dlls [E], low-medium risk, not worth
  the day it takes.
- Build compression: for a Windows standalone, Unity does not compress the data files itself (LZ4/LZ4HC options belong to bundles,
  Android, WebGL); the player data is stored plain and the zip does the compression [E, check the build profile]. So the real lever
  is the zip/Steam depot, point 8.

Honest total: "nobody could tell" about 17-20 MB (7%), "picture first" another 50-60 MB, engine side 10-18 MB. A realistic reachable build is about 200 MB unpacked / 70-80 MB zipped without touching the look of the city.

## 2. Weak PCs

### What the common PC is (Steam survey, November 2026, published 2 December 2026) [W]
- Top cards: RTX 5070 3.9%, RTX 3060 3.7%, RTX 4060 laptop 3.6%, RTX 4060 3.4%, RTX 3050 3.3%, RTX 5060 3.2%. Radeon "Graphics" (a
  chip's built-in) alone 1.7%. No total share of built-in graphics was published in the pages I could read.
- RAM: 16 GB 41.4%, 32 GB 37.4%. CPU: 8 cores most common (29%). Screen: 1080p 49.9%, 1440p 22.3%.
- VRAM: 8 GB 35%, 12 GB 20.8%, 16 GB 17.1%, but the press calls the VRAM table unreliable this month (a reported bug). Cannot be used.
- Steam Deck Verified (Steamworks docs): 30 fps at 1280x800 in the game's default settings; Steam Machine: 30 fps at 1080p; the smallest
  text at least 9 px tall at 1280x800; full controller operation of all content. Valve calls 30 fps "the floor of what we consider
  playable".
- Unity's URP guidance (6000.3 manual) for low end: fewer shadow cascades, shorter shadow distance, soft shadows off, render scale
  below 1 (with an upscaler), fewer additional lights, LDR colour grading, SRP Batcher on. Nothing specific for built-in graphics.
- Comparable minimums (for scale only): Outward 2 asks for a GTX 960, Ryzen 3 1300X, 8 GB RAM; a recent Nixxes port lists GTX 960 4 GB at
  720p "Very Low" 30 fps. A 4-core, 8 GB, GTX 960/1050 class machine is the right "weak" target.

### What our lowest setting really turns off [C], and what stays on
Presets (`Core/GraphicsOptions.cs`, `View/Lighting/GraphicsQuality.cs`): LOW = sun shadows 1024 x 2 cascades, anti-aliasing off, ambient
occlusion off (already off under the cel look), light shafts off, wet reflections off, resolution scale 100/85/70/50 with AMD FSR when
below 100. First launch (`Core/HardwareDefaults.cs`): built-in card or under 3 GB -> LOW at 70% (50% above 1080p); 4 GB -> MEDIUM; 6 GB
-> HIGH at 1080p, MEDIUM above; 7 GB and up -> HIGH. Frame cap exists in the settings (default uncapped). Vsync forced off in code.

Not turned down by any setting [C: `PC_RPAsset`, `PC_Renderer`, `docs/PERFORMANCE_WEAK_PC.md`]:
- Shadow distance 260 m with soft shadows, a 2048 atlas for lamp shadows, HDR on, opaque-texture copy on, Forward+, light layers on,
  SRP Batcher on.
- SMAA High on the camera (tested: no gain on the 3070, but on a built-in chip a full-screen pass is dearer [E]).
- Outlines ask for depth AND normals every frame (`CityXOutline`): a second pass over every opaque thing (0.47 ms on the 3070 [M]).
- Bloom, vignette, chromatic aberration, film grain, haze (0.85 + 0.42 ms [M]); rain at night costs about 3 ms and has no switch [M].
- View distance: 30 chunks (720 m, 3,721 chunks) + skyline to 2.2 km; no setting. The 3070 draws everything on in 8.4 ms and everything off
  in 2.3 ms at 2560x1600 [M]. A card a tenth as fast (built-in) at 1080p/70% (about 1.4 Mpixel against 4 Mpixel) would be about 8.4 x 10 x 0.35 =
  3x too slow for 60 fps even on LOW [E]. Not tested on a real built-in chip.
- No texture quality option (`globalTextureMipmapLimit` 0 in both quality levels, no code sets it) [C]. 103 MB of compressed textures
  stay resident (about 150 MB with mips) [E]; it matters for 2-4 GB cards.
- Memory: 3.5 GB in a crowd (docs, as the brief says) [M]; 8 GB machines with a browser open can hit paging [E].
- API: no Standalone graphics-API list is set in `ProjectSettings.asset`, so Unity's automatic list applies: D3D12 first, D3D11 as
  fallback for cards or drivers without it [C+E]. `-force-d3d11` was used in the benchmark. D3D12 was faster here (85-95 vs 58-67 fps, 2026-10). Not tested on a card without D3D12; Windows 10 with old drivers is the risk.
- CPU: generator threads scale down (4 threads -> 2, 2 -> 1). Timestep 0.1 s. The main thread is 3.5-4.9 ms and the render thread 3.6 ms on a
  fast laptop CPU [M]; a 4-core desktop CPU at a lower clock and the city plan (3.3 s on 8+ threads, 2.75 s total) might be 2-3x as long on first load [E].

### Ranked safe changes (nothing changes for a good PC)
1. A LOWEST preset ("Potato"): shadow distance 80 m and no soft shadows, 1 cascade at 1024, outlines depth-only (`requirements 1`), SMAA off, bloom/grain/chromatic off, view
   distance 14 chunks, additional-light budget 1-2, rain lighter. Selected only by the first launch on built-in/under 3 GB, or by hand. Effort: 2-3 days;
   needs pictures for outlines and view distance [E]. Biggest gain on weak machines.
2. A view-distance setting (30 / 20 / 14 chunks, fog pulled in with it): 3,721 / 1,681 / 841 chunks [M: docs]. Effort 1 day (`CityStreamer.RadiusChunks`, benchmark `-bench-radius`).
3. A texture quality option (full / half) through `QualitySettings.globalTextureMipmapLimit`, applied before the first scene; halves texture memory and
   bandwidth. Effort: hours. Risk: UI textures must opt out of the limit (use the `textureMipmapLimitGroups`).
4. Shadow distance by preset (it was measured as no gain on the 3070, but that card is shadow-rich; on a built-in chip the long shadow cascades
   are drawn into more pixels). Effort: hours. [E]
5. Dynamic resolution or the resolution scale choice at the first launch is done; add STP/FSR 2 as "Quality" choices? FSR (1) is in; effort: low, small win.
6. Offer a frame cap of 30/45/60 in the first launch for built-in graphics (laptops throttle when uncapped). The cap UI exists. Effort: hours; the owner decides (earlier decision: uncapped default).
7. Shader pre-warm at load (no warm-up exists; a first install compiles each effect as seen [C: docs item 13]). Effort 1-2 days; fixes hitches on any PC, most visible on weak CPUs.
8. A "benchmark my PC" button / hidden `-cityxbench` result shown in the settings. Effort: 1 day.
9. A D3D11 test on a card that has only D3D11 (an old laptop). Effort: finding the hardware.

### Proposed specs (a GUESS until tested on such machines)
- Minimum: Windows 10/11 64-bit, 4 cores / 4 threads at ~3 GHz, 8 GB RAM, GTX 1050 Ti 4 GB / RX 570, 1080p, LOW preset at 70% scale, 30 fps.
  Steam Deck is the same class: 30 fps at 1280x800 is attainable only with the lowest preset and a shorter view [E].
- Recommended: 6 cores, 16 GB RAM, RTX 2060 / RX 6600 class (6-8 GB VRAM), 1080p HIGH 60 fps; 1440p with MEDIUM or 85% scale. The owner's RTX 3070 laptop does HIGH at 2560x1600 at about 120 fps [M].
- Built-in graphics (Intel Iris Xe, Radeon 780M): probably 20-35 fps on LOW at 50-70% [E]; do not promise.

## Sources
- Steam Hardware Survey Nov 2026, GPU/VRAM/RAM/cores: https://www.thefpsreview.com/2026/12/02/november-steam-survey-the-rtx-5070-breaks-the-tie-and-this-time-simplified-chinese-cant-take-the-credit/
- Same survey, RAM: https://www.guru3d.com/story/steam-hardware-survey-shows-rtx-5070-as-its-most-common-gpu/
- Steam Deck Verified requirements (Valve): https://partner.steamgames.com/doc/steamdeck/compat
- Valve on the 30 fps floor: https://www.pcgamer.com/valve-steam-deck-30-fps-target
- Steam Machine Verified (30 fps at 1080p): https://www.techspot.com/news/111656-valve-outlines-steam-machine-steam-frame-verification-requirements.html
- Unity URP performance settings (6000.3): https://docs.unity3d.com/Manual/urp/optimize-for-better-performance.html
- Comparable minimums: https://www.dlcompare.com/gaming-news/outward-2-boasts-incredibly-low-system-requirements-on-pc and https://support.nixxes.com/hc/en-us/articles/49221383591187
- Project: docs/PERFORMANCE.md, docs/PERFORMANCE_WEAK_PC.md, build_report.txt (2026-12-17 build).
