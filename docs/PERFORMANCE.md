# Frame rate: what was slow, what fixed it

Measured in a real built player (`CityX/Builds/Bench`, see below), RTX 3070 Laptop + Ryzen 7 5800H, 2560x1600
windowed, the city at its normal 24-chunk view distance, a player sprinting down the streets.

| | sprinting fps |
|---|---|
| Start (D3D11) | 25 |
| Start (D3D12, the default API) | 18 |
| + empty submeshes not drawn | 50 (D3D11) |
| + far version of distant chunks | 58-67 (D3D11) |
| same build, D3D12 | **85-95** |

## What the numbers said

- **Not resolution, MSAA, render scale or shadow distance.** 1080p and 1600p were the same; MSAA off, 60% render
  scale and a 100 m shadow distance changed nothing.
- **It followed how much city was loaded.** Radius 6 / 10 / 16 / 24 chunks = 207 / 102 / 47 / 26 fps.
- **A census of the scene** (`PlayerFrameBenchmark.Census`): ~6,000 mesh renderers, 10M triangles loaded, ~5,600
  draws (1,750 transparent) and 3.6M triangles inside the camera frustum.
- **Draws, not triangles.** The far version cut loaded triangles 10.5M -> 1.8M and GPU time did not move; the
  cost was per draw call (~8 us each on D3D11).

## The three fixes

1. **Empty submeshes are real draw calls.** Every chunk mesh had five submeshes (ground, pavement, walls, dark
   glass, lit glass) and a street chunk fills two of them. `CityStreamer.AssembleChunk` now gives a mesh only the
   submeshes that have something in them. This alone took 26 -> 50 fps.
2. **Far version of distant chunks** (`CityMeshBuilder.BuildChunk(far: true)`, `BuildBuildingShell`). Beyond
   `CityStreamer.FullDetailRadiusChunks` (8 chunks) a building is its outside only: one panel per wall, the roof,
   glass laid over the wall as strips that merge across neighbouring windows. No rooms, stairs, window openings,
   back faces, markings, doors, benches. About half of a downtown chunk's triangles were rooms. Far chunks keep a
   collider (the shell), so nobody flies through a building whose full version has not streamed in. Swapping is
   both ways with hysteresis (`DetailHysteresisChunks`).
3. **Chunk generation on worker threads** (`GeneratorThreads`, `AssembleTimeBudgetMs`). The main thread only
   makes the objects. Standing p99 65 -> 44 ms, main-thread CPU 22.8 -> 18.9 ms before the other two fixes.

## D3D12 is now the faster API

With thousands fewer draws D3D12 (Unity's default here) beats D3D11 (85-95 vs 58-67 fps). Its earlier problem
was draw-call volume. Nothing was changed in the project's graphics API settings.

## Measuring

```
Unity.exe -batchmode -quit -projectPath CityX -executeMethod CityX.ViewEditor.PerfBuild.BuildBenchmarkPlayer
CityX/Builds/Bench/CityX.exe -cityxbench -screen-width 2560 -screen-height 1600 -screen-fullscreen 0
```

Flags: `-force-d3d11`, `-bench-msaa N`, `-bench-shadow M`, `-bench-shadowres P`, `-bench-cascades N`,
`-bench-scale S`, `-bench-radius CHUNKS`, `-bench-fullradius CHUNKS` (0 = no far version), `-bench-threads N`,
`-bench-standing S`, `-bench-running S`, `-bench-flying S`, `-bench-flyspeed M/S` (default 22, a boosted jetpack),
`-bench-exact S` (0 = off), `-bench-gcslice MS`, `-bench-settle S` (how long the city streams in before anything is timed: the whole
view takes about 25 s, the default is 6), `-bench-vsync N`, `-bench-fps N`, `-bench-physics HZ` (what-ifs for the pacing, below),
`-bench-smaa 0` (the cameras' own smoothing pass off), `-bench-effects S` (instead of the phases: each graphics effect's cost by day, by night and at night in heavy rain,
S seconds on and S off each; docs/GRAPHICS_SETTINGS.md), `-bench-fights "0,10,20,30,40,50,60"` (instead of the phases: that many hobos
fighting in the street, "Fights of 10 to 60" below). The benchmark runs with its window behind others (it sets
`Application.runInBackground`; the game itself pauses there). Results go to `bench-result.txt`; the census (renderers, draws,
triangles, in-frustum) is in it. Three phases: standing, sprinting, and flying 40 m over the ground (the body carried along a
straight line). Each reports its garbage collections, the managed heap, how much was allocated, the chunk mesh arrays made new and
held (`ChunkArrayPool`), and how long the game stood still: a watchdog thread does nothing but read the clock, and a collection
suspends every thread, so a gap in its readings is a stop (matched against the frames a collection finished in). After each phase
the same motion goes on for `-bench-exact` seconds with the collector switched off, which gives what was allocated exactly. The
city scene runs alone in this build, with no network manager: the animator sync and the room-light switches' relay are switched off.

## Still on the table

- Merge far chunks into blocks (4x4 chunks per mesh). Measured again on 2026-11-10 (below): about 1,000 draws in view now, the main
  thread 4 ms and the render thread 3.5 ms of an 8 ms frame the graphics card sets. It would not be felt; left alone.
- Far glass is still the transparent material; an opaque far material would leave the transparent pass empty.

## Update: how even the frames are (2026-11-10)

Owner, 2026-11-09: "improve upon ... graphics and smoothness". Measured first, in the built player with everything since October in it
(the sewers, the street furniture, the roof stairs): standing 119 fps, sprinting 113, flying at 22 m/s 93-111; no frame over 35 ms in any
run, 0.1-1.6% of frames under 60 fps. Fast enough; the question left was how EVEN the frames are, which is what reads as smooth.

The benchmark now says: each phase has a **Pacing** line (how much a frame's length differs from the one before, and what a physics step
adds to the frames that run one), and every timed frame goes to `bench-frames.csv` beside the result (its length, its physics steps, the
streamer's share, whether a collection finished in it, and the engine's split of main thread, present wait, render thread and graphics card).

What it showed, standing still with the whole view loaded and nothing streaming or collecting:
- Most of the time the frames are as even as they can be: 7.4-8.4 ms each, the main thread busy 3 ms and waiting 4.5 ms for the graphics
  card. A physics step costs nothing measurable (8.4 ms with one, 8.4 without).
- **Every 3.0 seconds, for about a second, frames swung between 7 and 14 ms**, main thread, render thread and graphics card all slower
  together. It looked like the game: the sky's reflections are re-captured every 3 seconds (`DayNightCycle.EnvironmentUpdateSeconds`).
  Switched off for a run, the swings were still there, on the same beat. They were **another program**: a Firefox process on the same
  machine busy for 1.1 s of every 3 (sampled with every process's CPU time four times a second while the benchmark stood still). Not the
  game's to fix; with background programs closed the game's own pacing is the even 7.4-8.4 ms.
- **V-Sync makes it worse on this screen.** At 165 Hz a refresh is 6.06 ms and a frame takes about 8, so with V-Sync every frame is shown
  for one refresh or two, turn about (609 frames of 6 ms, 1,120 of 12, 139 of 18 in a 20 s sprint): a frame differed from the one before
  by 4.8-5.9 ms on average, against 0.8-1.0 ms without. Every second refresh (82.5 fps) is steadier (mostly 12.1 ms) but any frame the
  background delays costs a whole extra refresh (18.2 ms, a fifth of the time here). A 90 fps cap paces like no cap at all (0.7-0.9 ms).
  So the game stays as it is: no V-Sync, the player's own cap or none.

Lesson: before blaming a periodic hitch on the game, sample what else is running; and test the suspect by switching it off before
replacing it.

## Update: shooting windows no longer rebuilds the chunk (2026-10-09)

Reported: frame drops spamming pistol shots at a window. Every bullet hole fired `GlassDamage.Changed`, and `CityStreamer.OnPaneChanged` destroyed
and rebuilt the whole chunk -- its big mesh, tangents and MeshCollider cook -- synchronously, once per shot. Now another hole in an already cracked
pane swaps only the chunk's `CrackedGlass` and `CrackDecals` children (`ReplaceGlass`); and with worker threads every refresh is generated in the
background while the old chunk stays on screen, a burst of hits on one chunk coalescing into one rebuild (`_refreshing`). Test:
`WindowHitRefreshPlayTests`.

## Update: spraying an AK-47 at windows (2026-10-14)

Reported: "serious frame drops when rapid firing the ak at windows". Measured (`WindowSprayFramePlayTests`: the real AK, real windows, background
streaming, 29 shots across a row of panes): a bullet itself costs ~0.3 ms, but every few frames a whole rebuilt chunk was swapped in on the main
thread for **15-20 ms** (95th-percentile frame 17.5 ms): ~5 ms `Mesh.RecalculateTangents`, ~9-10 ms cooking the chunk's MeshCollider. Three causes:

- **A bookkeeping bug**: a hit landing while a refresh was on its way was folded into THAT refresh's kind and the follow-up reused it, so once a
  pane cracked (a whole-chunk refresh), every further hole -- glass only -- became a whole-chunk refresh too, for as long as the shooting went
  on. Now the changes that arrive during a refresh decide the next one's kind on their own (`_pendingRefresh`). Test:
  `MoreHolesInACrackedWindowReplaceOnlyItsGlassNotTheWholeBlock` (fails with the old logic: the block swapped twice for one crack).
- **Tangents** are worked out on the worker with the rest of the chunk (`MeshTangents`, the classic per-triangle method; within 1 degree of
  Unity's own on flat faces, same handedness: `MeshTangentsTests`). This takes ~5 ms off EVERY chunk that streams in, not only rebuilt ones.
- **A window hit while its chunk was still streaming in** (a block being upgraded from its distant version) made the chunk be generated
  AGAIN on the main thread when it landed (20-30 ms; seen when the spray started before the city had settled). Now that version goes in
  as it is and the change follows as a background refresh.
- **The collider of a rebuilt chunk is cooked on a worker** (`Physics.BakeMesh` in a job, `BeginSwap`/`CompleteSwaps`): the new chunk waits
  switched off, the old one stays drawn and solid, and the swap happens when the cooking is done (a frame or two later), costing ~1 ms.

Also preloaded at start: the glass sounds and the shard burst's twelve convex colliders (the first window to shatter cost ~10 ms once), and the
gun's tracer material and effects when it is drawn. After: 95th-percentile frame **2.4 ms**, worst **~4-5 ms** across the spray.

A chunk that STREAMED IN still cooked its collider on the main thread; since the same day it does not either (next section).

## Update: chunks streaming in no longer cook their collider on the main thread (2026-10-14)

Reported: hitches walking, sprinting and flying the jetpack. Measured first (`CityStreamerFramePlayTests`, PlayMode: a real streamer with its
worker threads, in the game's own districts -- the tests otherwise pin the classic city, whose small buildings cook in a few ms and hid the
problem -- the far version out to 8 chunks and the full one within 4, flown through at 22 m/s for six seconds with the main thread held to
60 fps). Every chunk had its collider cooked on the main thread in the frame it landed: ~10 ms for an ordinary chunk, **77-107 ms** for a
block of towers (250-300k vertices), on top of 36-53 ms building its mesh. Worst streaming frame **150 ms**, 99th percentile 91 ms, 11-13
frames over 8 ms, 755-857 ms of main-thread time in the six seconds.

Now everything the background streaming makes (new chunks, far/full detail swaps, window rebuilds) is built switched off, its collider
cooked on a worker (`CityStreamer.BeginSwap`, `Physics.BakeMesh`, which is thread-safe and runs on the calling thread), and switched on
when that is done (`CompleteSwaps`; a MeshCollider given the mesh with the same cooking options takes the cooked data as it is). The
version on screen, if any, stays drawn and solid meanwhile: nothing falls through, nothing blinks. A chunk waiting for its cook stays
"in flight" (nothing else starts for it; window hits on it follow once it is on screen); one the viewer has left behind meanwhile, or
whose version on screen has been dropped, is thrown away. `Rebuild()` and switching the streamer off wait for a cook under way (a mesh
must never be destroyed under one) and cancel the rest. The synchronous path (spawn pre-stream, captures, tests) still cooks at once.

**On the streamer's own threads, not Unity's job system** (where window rebuilds cooked at first): a job is never interrupted, so a
100 ms cook holds one of the engine's own workers all that time, and a main thread waiting on some other job may run a waiting cook
itself. Up to half as many cooking threads as generator threads, taken from the thread pool only while there is something to cook. A
probe (`MeshCookContentionProbe`, Explicit) shows a cook on another thread does not hold up the main thread's own collider work: during
a 131 ms cook, switching colliders on and off, a raycast and a small cook all stayed under 0.3 ms.

After, same bench (three runs): worst streaming frame **25-35 ms**, 99th percentile 11-16 ms, 5-7 frames over 8 ms, **145-155 ms** of
main-thread time in the six seconds; switching cooked chunks on costs at most ~1.4 ms in a frame. Tests (`CityStreamerFramePlayTests`): chunks do wait
for their collider, and switching them on stays under 5 ms a frame (frames with a garbage collection are reported, not judged); after the
flight the ring is whole, one object per chunk, every one switched on and solid; a chunk that leaves range while it cooks, and a rebuild
or a switch-off while chunks cook, leave nothing behind and leak no mesh (the last two fail with the old code).

Still on the main thread (measured, not done):
- **Building a big chunk's mesh** (`AssembleChunk`): DONE the same day, 20-46 ms -> 2-3 ms for a block of towers (next section).
- **Room lights**: a powered block's lit rooms cost 0.5-0.8 ms each to build (10-16 ms for 20-30 rooms). Done the same day: 0.06-0.2 ms a
  block now (below).
- **The first powered block of a session**: its entrance lamp (`AddEntranceLamps`, `EntranceLamp.Build`) 3.0 ms and its room lights
  4.4 ms, code running for the first time (12 ms for the lamp once). The next powered block costs under 1 ms in all, and every other
  chunk's small parts under 0.3 ms. A one-time cost; not looked into.
- **Garbage collection**: a big chunk's buffers are tens of MB of garbage; collections of 30-270 ms were seen in the editor bench runs.
  Measured in the player and done the same day: 343-348 collections in a 30 s flight -> 56 (below).

## Update: a streamed chunk's mesh is copied in, not built, on the main thread (2026-10-14)

Next after the colliders: making a chunk's main mesh in the frame it lands. Measured first (`CityStreamerFramePlayTests`, the same flight,
temporary timers inside `AssembleChunk`, two runs): a block of towers (250-300k vertices) took **20-46 ms** of one frame with the classic
Mesh API -- `SetVertices`/`SetNormals`/`SetUVs`/`SetColors` 10-25 ms and `SetTangents` + `RecalculateBounds` 9-19 ms (each attribute
added repacks the whole vertex buffer; the bounds read every vertex again), `SetTriangles` 1-3 ms. Those were the worst streaming frames:
37-47 ms, 99th percentile 21-24 ms, 203-214 ms of main-thread time in the six seconds.

Now the worker lays the mesh out the way a Mesh keeps it (`ChunkMeshData`): positions, normals and tangents in a stream each, colour and
UV sharing the fourth (a mesh has at most four), every submesh's indices in one array (16-bit up to 65,000 vertices, 32-bit above, as
before), and the submeshes' vertex ranges and the bounds worked out. The main thread gives the layout once (`SetVertexBufferParams`),
copies each stream in one block (`SetVertexBufferData`) and the indices in one (`SetIndexBufferData`), and sets the submeshes and the
bounds as they are, with nothing checked or recalculated (`MeshUpdateFlags`). It is the same mesh: `ChunkMeshDataTests` builds real
chunks both ways (a block of towers, its far version, a street) and compares every vertex, index, submesh and bound; `ChunkMeshPlayTests`
checks each submesh's material and that every chunk is solid, made at once and streamed in.

After (same bench, five runs, the last three with the same day's room-lights rework in): the same blocks of towers take **2.0-2.8 ms**
(copying the vertex streams 1.7-2.2 ms, everything else under 0.5 ms); on their own (`ChunkMeshDataTests`) 2.0 ms against 14-19 ms the
classic way for 243k vertices. Worst streaming frame **8.3-8.8 ms** (one run also had a 15.6 ms frame, a garbage collection), 99th
percentile 2.9-3.3 ms, one or two frames over 4 ms, **56-72 ms** of main-thread time in the six seconds. The worst frame left is the first
powered block of the run landing (20 lit rooms): its entrance lamp 3.0 ms and its room lights 4.4 ms, both code running for the first
time (the next powered block, 30 rooms, costs under 1 ms in all), its mesh 0.5 ms. Not in these numbers: the mesh's upload to the
graphics card when it is first drawn, which only the real player does (the bench runs without graphics). The look is unchanged: the
fourteen views of `CityFeaturesCapture` and the eight of `LightingCapture` (morning to night) render the same as before, pixel for pixel
but for a few on the player standing in two of them.

## Update: streaming no longer throws its buffers away, garbage collections 6x rarer (2026-10-14)

The last item of the list above. Measured first in the real built player, not the editor (whose heap is many times the game's, so its
30-270 ms collections said nothing about the game), with the benchmark's new flying phase (Measuring, above): 30 s at a boosted jetpack's
22 m/s, 40 m over the ground, ~3,200 chunks put on screen.

Before (two runs; another session's Unity editor was running alongside, so the frame times are noisy, the collections are not):
incremental collection is on (3 ms slices) and the managed heap is small -- 50-160 MB used, ~300 MB reserved -- so there were no long
pauses; but the collector never stopped. **343-348 collections in the 30 s flight**, one every 0.09 s, ~**60 MB of garbage a second**;
each stopped every thread -- the main one, the generator workers, the collider cooks -- for 2-3 ms, mostly twice, up to 5-12 ms. The game
stood still **1.7-2.0 s of the 30** (6%). Sprinting: 44-45 collections, 8-10 MB/s. Why so often with so small a heap: the collector
(Boehm, under Mono) starts a cycle every time a few percent of its heap has been allocated -- about every 5 MB here -- and chunk
streaming threw away ~170 bytes a vertex: every chunk was generated into fresh buffers whose lists grew from empty (each growth throws the
last list away), then copied into fresh arrays, tangents worked out in more: tens of MB for a block of towers (250-380k vertices).

Now that storage is used again, chunk after chunk:
- **The five buffers a chunk's main mesh is built in** (`CityStreamer.ChunkScratch`: ground, pavement, walls, dark and lit glass): one set
  per chunk generated at once (a worker each), emptied (`MeshBuffer.Reset`: exactly what a new buffer is, but with the room its lists grew
  to) and handed to the next chunk.
- **The main mesh's arrays** (`ChunkMeshData`) come from `ChunkArrayPool` and go back (`Release`) once the main thread has copied them into
  the Mesh. Lengths come in half-octave steps (at most 41% longer than needed; the counts say how much is used). At most 192 MB is held:
  when more is given back, the sizes rented least lately go first (`ChunkArrayPool.Hold`), so what the chunks streaming now need stays.
  The tangents (`MeshTangents`) sum each corner's U direction in the tangent array itself and read the UVs from the colour-and-UV stream:
  one working array left of three.
- **The payload** that carries a chunk to the main thread, with its small buffers (markings, guard rail, cracked glass), is given back
  (`Recycle`) on every path -- made, thrown away (out of range, a rebuilt world, already there), a window refresh, a failure -- and
  `PayloadsOut` counts what is out.
A chunk is still a pure function of its coordinates: everything is emptied or overwritten before it is used. `ChunkStorageReuseTests`
builds a block of towers, a street and others in storage that has held dozens of chunks and compares them bit for bit with fresh
storage, and checks that streaming the block in again leaves little garbage; `ChunkStorageReusePlayTests` streams, shoots a window
(whole and glass-only rebuilds, some while one is on its way), moves on and rebuilds the world, then checks every payload came back (it
fails if one path forgets); the flight test checks it too; `ChunkArrayPoolTests` the pool (limit, least-lately-used first, threads).

After (same player benchmark, quiet runs, which also have the same day's mesh and room-light changes): **56 collections in the 30 s
flight** (one every 0.5 s), the game standing still **0.33 s in all**, longest stop 5.9 ms; worst frame **18.5 ms**, 99th percentile
13.9 ms, no frame over 33 ms (18-37 before). Sprinting: 9 collections in 30 s, 5 MB/s. Only 12 MB of new mesh arrays were made in the
flight. A block of towers (311k vertices) streamed in again leaves **0.03 MB** of garbage (its mesh's arrays alone are 17 MB, and its
buffers grew through tens of MB more, every time, before); a chunk on average ~0.24 MB in the editor (`ChunkGarbageBench`), of which
generating it is ~57 KB and making its objects on the main thread 0.2 KB.

The price is memory: the managed heap holds ~190 MB of pooled arrays and ~120 MB of build buffers (six sets, each grown to the biggest
chunk its worker made), ~360-400 MB used and 460 MB reserved against ~300 MB reserved before. A tighter pool costs collections:
without a tight limit it held 350 MB and gave 44-48 collections; with fewer arrays held the heap is smaller and the collector, which
starts a cycle every few percent of the heap, runs a little more often.

Still allocating (measured, not done): with the collector switched off for 3 s of flight, **~36 MB/s, ~0.38 MB a chunk**. Not the mesh
storage (12 MB of new arrays in the whole flight), and little of it a chunk's own generation where the city round it has been worked
out already (57 KB). Ground seen for the first time costs more: in the editor a chunk's first build leaves ~0.16 MB more than its second
(the city plan worked out for it, `World/Plan`: garbage and caches). The rest is not broken down yet; the next place to look, with a
profile of where the flight allocates. Standing still with the city loaded allocates nothing (1 MB in 3 s).

## Update: render distance (2026-10-09)

The streamer reached 24 chunks (576 m) but the clear-weather fog ended at 380 m, hiding a third of it. Now `CityMassingSceneBuilder.ViewRadiusChunks`
= 30 (720 m) with the fog at 460-690 m: you see about 690 m instead of 380. More far-detail chunks are loaded (61x61 instead of 49x49); watch the
frame time on big views. **2026-10-15:** a third tier past the ring, the skyline (`SkylineStreamer`: boxes to 2.2 km, about 2,500 vertices a
384 m group, no colliders), and the fog out to 2200 m: `docs/RENDER_DISTANCE.md`.

## Update: buildings popping in up close (2026-10-12)

Reported: "I keep witnessing buildings loading in in real time up close." Measured first (`StreamingPopInBench`, PlayMode, Explicit: the real
scene, the game's own varied city, a viewer moved at the player's real speeds with the main thread held to 60 fps; writes
`Logs/streaming-bench.txt`): holes within ~100 m of the viewer in every frame even standing still, and in every frame of a boosted jetpack
flight, as close as 1 m. `ChunkCostBench` (EditMode, Explicit) found why: the median chunk built in 0.8 ms, but five round the spawn took
**23-55 seconds** -- each holding a big building whose **stairs** took 11-27 s to plan (`BuildingStairs.PlanFor`), asked for four or five
times per build (the builder, the room lights, the roof hatch, the interior volume). The walking check (`BuildingStairs.WalkPath`) laid a grid
over the whole floor with at most 40,000 cells, so a 120 x 39 m storey got 34 cm cells -- wider than the 30 cm a doorway leaves a 0.45 m-radius
body -- every door read as shut, nearly every stair placement "failed", and the planner tried them all.

Fixed: `WalkPath` keeps a fixed 25 cm grid but only over the box round the two ends and the solids (2 m out, clipped to the floor), and stamps
the solids onto it instead of testing every cell against every solid; `PlanFor` remembers its plans (a pure function of its inputs; bounded
cache). Chunk build: mean 400 ms -> 3.3 ms full, 199 -> 0.4 ms far; worst 55 s -> 0.12 s. Streaming bench after: no holes within 100 m while
sprinting, jetpacking or flying at 45 m/s; standing after a world rebuild, filled in 0.37 s. The streamer now uses as many worker threads as
the machine can spare (`GeneratorThreads` -1 = half the logical cores less one, 3 to 6; at least two chunks in flight per thread) for the
detailed versions round a very fast flyer. Guarded by `StreamingCostTests` (a doorway is passable on a big floor; a 120 x 39 x 171 m building
plans its stairs in well under a second; no chunk round the spawn takes a second in the game's own city).

## Update: a powered block's room lights cost nothing until a switch is flipped (2026-10-14)

The room lights were the next main-thread cost of a chunk streaming in. Measured with a temporary timer in `CityStreamer.AddRoomLights` (the
streamer flown through the game's own districts, as in `CityStreamerFramePlayTests`): a block of 20 powered rooms took **24.4 ms** of one frame
(294 spot lights and 40 meshes made, all switched off), one of 30 rooms **14.1 ms**. A spot light alone costs 25-40 us to make. Nearly all of it
was for nothing: a room lights only when somebody flips its switch.

Now a powered room is a plain object on its chunk (`RoomLightGroup`, one `ChunkRoomLights` component per chunk), its glow and windows are drawn
only once it is lit (one mesh per light colour per chunk), and its real lights are lent by `RoomLightDirector` from a pool (at most 220, made at
most 32 a frame) while it is lit and in reach. Same blocks after: **0.16 ms** and **0.06 ms** (the first powered block of a session 4.5-6 ms
once in the editor: its code running for the first time); twenty rooms of a block switched on at once cost 1.25 ms. The look is the same to the
pixel (old and new code rendered). Details and tests: ROOM_LIGHTS.md, "nothing is made for a dark room".

## Update: the long sounds stream from disk instead of decoding at load (2026-10-31)

Measured while hunting a hitch: the first body spawned in an empty scene (the swordsman) cost 922 ms, the second 2 ms. A recorded profile
(`Profiler.logFile` round the spawn, read with `ProfileReport`) put 86% of it in `PlayerAudio.Awake -> SoundManager.LoadFMODSound`: the
player's city ambience, `city_ambience.mp3`, is 12 MB of MP3 (over ten minutes) imported as Decompress On Load, so the first body to wake
decoded the whole loop on the main thread, about 130 MB of samples kept in memory. In the real scene the scene's own player pays it at load
(an enemy spawned later cost 14 ms), so it was load time, not a hitch, and every test that loads the real scene paid it too.

The five long tracks (the ambience, the title's `stars`, the intro's `ruins1`, and the radio's two songs) are now imported as **Streaming**
(`loadType: 2` in their .meta): decoded a little at a time as they play, as Unity's own guidance has music and ambience. Short effects stay
Decompress On Load, and so does the 1 MB `rain_noises`: `OutdoorRainSoundTests` reads its samples to compare loudness, which a streaming clip
cannot give. After: the first body spawns in 128 ms (JIT and asset reads), the rest of the load keeps about 130 MB free, and the sounds play
as before (the radio, rain, thunder, title and intro tests). Nothing in the game's code reads a clip's raw samples.

## Update: measured again after the house and the new seed (2026-10-31)

`bench-20261031-172048.txt` against `bench-20261029-172358.txt`, the same laptop at 2560x1600 in the editor: standing still is the same
(84 fps, 11.9 ms average, p99 18 ms), so the day's additions (the house and its fuse box, the item prompt and card, the poured stream)
cost nothing per frame. Sprinting fell from 89 to 80 fps (11.2 -> 12.5 ms) with 1.8x the triangles in view (3.8M -> 6.7M): the world seed
changed to 81565117 for the house's lot, and its spawn streets are denser. Still over the 60 fps budget; 2.5% of sprinting frames land
under it, the worst 41 ms at the start and a few 30 ms frames while chunks stream in.

## Update: an idle enemy no longer scans the scene for a player every frame (2026-10-31)

The sprint profile (`profile-running.raw`, `ProfileReport`) showed `SwordsmanBrain.Update` at 0.40 ms a frame for one swordsman with nobody
near him. Timing its parts: all of it was `FindTarget`, whose once-a-second limit only held while he had a target; with none,
`PlayerBodies.NearestAlive` (a `FindObjectsByType` scan of the scene) ran every frame. The Shoota and the Giant did the same. A pack of ten
idle enemies would have cost 3-4 ms a frame. Now every enemy searches once a second, target or none, and a target that has died is replaced
at once (`PlayerBodies.Searches` counts, `EnemyTargetSearchPlayTests` holds each kind to one to three searches in 90 frames). After:
0.06 ms a frame for the same swordsman in the same run.

## Update: the skyline streamer made three quarters of the garbage (2026-10-31)

The report's new garbage table (`ProfileReport`, "Top by GARBAGE made") put 25 of the main thread's 32 KB a frame under
`SkylineStreamer.Update`, 750 allocations a frame: `Distance` measured every nearby group with `Mathf.Max(a, b, c)`, and the three-argument
form is the `params float[]` overload, an array per call (`NearViewer` had the same with ints). Nested two-argument calls now; `SkylineTests`
holds a thousand distance measurements to zero bytes allocated. After, in the same sprint: 7 KB and 160 allocations a frame, the streamer gone
from the table, so the collections that stopped a frame for 17 ms come several times less often. Lesson for every hot path: `Mathf.Max` and
`Mathf.Min` with more than two arguments allocate.
What is left (7 KB a frame) is mostly 32 bytes a frame for each of the 133 `BuildingDoor`s streamed in; probes round every part of its
`Update` found none of it inside, so it is likely the editor's own cost of invoking a script's Update, which a build does not pay. Not chased.

## Update: a chunk is dressed over the frames its collider cooks (2026-10-31)

The worst-frames table showed the worst sprinting frames (25-30 ms, three in a row as a new row of chunks came in) were one chunk each: 48
`Mesh.SetVertexBufferData` calls (a dozen meshes, four streams each, 5 ms), 167 `AddComponent`s and 79 awakenings (its glass, decals,
markings, rail, doors, lamps, interiors and room lights) in the frame it landed. `AssembleTimeBudgetMs` is checked between chunks, so one big
chunk blew it alone. A chunk already waits, switched off, for its collider to cook on a worker (10-100 ms); now only its main mesh is made in
the landing frame and the rest is queued as dressing steps (`AssembleChunk`'s `dressing`, `PendingSwap.Dressing`) run a step at a time within
`DressTimeBudgetMs` (2 ms) a frame while it waits (`DressPending`), the chunk going on screen when both the collider and the dressing are
done; its payload, which the steps read, is given back after the last step (`GiveBack`), or when the chunk is thrown away. The synchronous
path (the spawn pre-stream, captures, tests) still makes it all at once. `ChunkDressingPlayTests`: the chunks round the spawn streamed on the
budget are, part for part, the chunks made at once, and every payload comes back. After, in the same sprint: the worst profiled frames 22, 20,
18, 17 ms with none of the chunk's markers among their top costs; 82 fps, p95 14.2 ms, 1.5% of frames under 60 fps.

**Run-to-run noise (2026-10-31):** on this laptop, consecutive editor benchmarks of the same code gave 73 to 82 fps sprinting as it warmed
through an afternoon of runs. Compare the worst-frames breakdown and the garbage table between runs, and per-marker costs (0.40 -> 0.06 ms),
not the average frame rate, unless the runs are minutes apart on a cool machine.

## Update: the swordsman is warmed at load (2026-10-31)

With the report's warm-up skip lowered to two frames, the benchmark's worst sprinting frame showed itself: 49 ms in the sprint's first second,
three `Instantiate`s with 11 ms of `Awake`, 9 ms of asset reads, 6 ms of JIT, 4 ms of a skinned mesh's first batching and a new graphics
pipeline: the house's swordsman, his sword and his helmet, put down as the benchmark's player ran through the house. In the game that is the
frame the player gets into the house. `OldGuysHouseSite.WarmTheSwordsman` now makes him once and throws him away while the house is built at
load (`OldGuysHousePlayTests.TheSwordsmanIsWarmedWhenTheHouseIsBuiltAndNoneIsLeftBehind`: a warm spawn under 100 ms, measured at 3). The same
trick fits any enemy that first appears mid-play; the first body of each kind costs its code's first run and its assets' reads.

## Update: a streamed chunk leaves 60% less for the collector (2026-11-13)

Owner: "can you do a general pass through the existing code to simplify it, optimize the game, and aim for it to run smoother and perform
better". Measured first (the benchmark above, at the new seed): at rest the game makes no garbage and the graphics card sets the frame
(7.8 ms against 4.6 ms on the main thread), so there was nothing to win in the scripts. What was not smooth was the city streaming in:
a collection every 0.7 s flying, each stopping every thread for 3 to 6 ms.

- **Where a chunk's garbage came from** (`ChunkGarbageBench.WhichStageOfAChunkMakesGarbage`, probed step by step): all of it from
  generating the chunk, and three quarters of that from the ground, not the buildings: the paving of each block (39 KB of about 105 KB
  for a chunk built in full and again as its far version), the terrain (21 KB) and the pavement ring (15 KB). All three cut the ground
  into small polygons, and every polygon went through helpers that made new lists at each step and threw them away.
- **What changed** (`CitySurfaceBuilder`): `Clip` works in two lists kept by each generator thread and makes one list a call (five
  before); `Subtract` makes a new list only for a cut that reaches the piece in hand (one for every cut of the chunk before, for every
  piece); `Fan` lays its points in an array the thread keeps; a block's triangle and a pavement piece get their lists only once their
  bounds are known to reach the chunk.
- **Garbage a chunk** (same bench, full + far): about 105 KB before, **43 KB** after.
- **The city is the same, bit for bit**: `ChunkFingerprintBench` hashes every vertex, normal, texture coordinate, colour and triangle of
  338 chunk builds round the spawn; the fingerprints before and after are identical (full `4A6EABDB22375DD4`, far `9E00B37C75E283CA`).
  Run it before and after any change that must not move a vertex.

The benchmark, the same build flags, RTX 3070 Laptop at 2560x1600 (before: one run; after: two):

| | before | after |
|---|---|---|
| Standing while the view loads | 110 fps, stopped 310 ms in 10 s | 112-114 fps, stopped 251-259 ms |
| Sprinting | 103 fps, 99th percentile 15.6 ms, stopped 205 ms in 30 s | 112-114 fps, 99th percentile 10.1 ms, stopped 33 ms |
| Flying at 22 m/s | 80 fps, main thread 7.4 ms, stopped 874 ms in 30 s | 100-103 fps, main thread 4.5 ms, stopped 184-203 ms |
| Flying: allocated, collections | 29-36 MB/s, 46 | 19-20 MB/s, 31 |

The garbage and the collections are the sure part. The frame rates before are from a single run, so the size of that gain is less
certain; the same change also has one long frame followed by five physics steps at most instead of sixteen (below), which is part of
the flying figure.

**The numbers of 2026-11-10 and earlier are of another place**: the seed was rerolled on 2026-11-11 (48398181), and the benchmark stands
and flies where the player starts. There are four times the triangles in view at the new start (1.8 million), so today's "before" is
the one to compare with.

Also 2026-11-13, for weaker machines (docs/PERFORMANCE_WEAK_PC.md): the first launch picks its preset for the graphics card, a
four-thread processor gets two generator threads, `Maximum Allowed Timestep` is 0.1 s. New benchmark flag: `-bench-smaa 0` (the
cameras' own smoothing off). Left for later: the terrain's cells over a cut (14 KB a chunk) and the buildings (13 KB).

## Update: what the world's enemies cost, and the every-frame waste found with them (2026-11-14)

Owner: "do a general overview of all existing code and refine it, simplify it, make everything run better". The frame benchmark was
recorded first (the editor, 2560x1600, the start of the game): 72 fps standing and 71 sprinting, the main thread 13.7 ms a frame of which
the picture is 8 ms and every script together 1.65 ms. As on 2026-11-13, the picture sets the frame there, not the code.

That benchmark stands where the game starts, and nothing spawns within 120 m of Old Guy's house, so it never sees the enemies that have
filled the rest of the world since 2026-11-14. `MobCostBench` (new) stands in a street 280 m away until both budgets are full (4 out of
doors, 6 indoors), then times a frame with them alive, with all ten lying dead and with none in the world, and records a profile of
each for `ProfileReport`. It runs in the test runner's small window, so it is the processor's side of them: scripts, posing, physics.

| ten enemies | a frame over the empty world | each |
|---|---|---|
| before | 2.95 ms | 0.30 ms |
| after | **1.34 ms** | 0.13 ms |
| ten lying dead (before and after) | about 0.1 ms | 0.01 ms |

What the profile showed, and what was done:

- **One idle Crimson Claw cost 0.78 ms a frame, more than five swordsmen (0.36).** With nobody to fight it looked for a target every
  frame, and each look scans the scene three times (`FindFirstObjectByType` twice, `PlayerBodies.NearestAlive`). The same mistake the
  swordsman, the Shoota and the Giant were cured of on 2026-10-31; the Claw was not among them. It now looks once a second, target or
  none, and a target that has died is replaced at once. It can take up to a second longer to notice someone who comes within its 16 m.
  `EnemyTargetSearchPlayTests` holds it to that with the others. After: under 0.03 ms.
- **Every body without a sword looked for its sword combat two or three times a frame** (`PlayerLocomotion.TorsoFollowsClip` and the
  arm-snap guard, each with its own "not found yet, look again" field): the player with empty hands, every Shoota. The component is
  added when a sword is first taken in hand; it now tells the body so itself (`SoulsSwordCombat.Bind` sets
  `PlayerLocomotion.SwordCombat`), and nothing looks. In the editor each failed look also allocated half a kilobyte.
- **A limp body's ragdoll made about fifteen new arrays and a few hundred component lookups at every physics step** (one
  `Physics.OverlapBox` and `GetComponent<Collider>` a limb, and for everything a limb touched, a `GetComponent` on every limb again).
  The colliders are looked up once and the overlaps read into one buffer (`Ragdoll.OverlapsOf`, `ColliderOf`). This is garbage saved
  while bodies fall and lie knocked down, not frame time: bodies at rest cost almost nothing either way.
- **`FlashlightSync` searched the whole body, every bone and every thing worn, for a torch every frame.** The flashlight already tells
  the body's locomotion when it is taken in hand; the sync asks that.
- **The camera's wall check made a new array every frame** (`SphereCastAll`); it reads into a buffer, and asks the cheap question
  (is this hit nearer?) before the dear ones.
- Three-argument `Mathf.Min`/`Max` (an array a call, rule 8 of docs/CODE_STYLE.md) in the body-motion reader (every snapshot of
  every other player's body), the snow's cover map and the HUD portrait.

**What is left in an enemy** (the profile after, seven bodies posed): the body's own posing, 0.08 ms a body (`PlayerLocomotion.LateUpdate`:
foot placing, hands, torso), and its brain and movement, 0.07 ms a swordsman. Most of the world's enemies are indoors, behind walls;
posing only the ones a camera can see would be the next saving, and is a design decision (docs/CODE_STYLE.md, the 2026-11-14 review).
What ten more bodies cost the graphics card is not in these numbers: `docs/CROWD_TEST.md` put the drawing at 0.27 ms a body.

## Update: the city plans in about 40% less time (2026-11-26)

Owner: "see what you can do to lower loading screen times". The title screen waits for the city plan (`PlanPrewarm` starts it at launch),
so the plan's time is the first loading screen. Measured in the game's own runtime, Unity's Mono with the Boehm collector, by
`tools/plan_time_mono.ps1` (new: it compiles the plan files with Unity's compiler and runs them in Unity's Mono; `tools/cityplan worldtime`
does the same in .NET's CoreCLR):

| the game's city (seed 48398181) | Mono (the game) | CoreCLR |
|---|---|---|
| before | 11.6 s | 1.4 s |
| after | **6.8 s** | |

Mono ran the plan eight times slower than CoreCLR, and most of the gap was one thing: **Vec2's operators**. Mono does not reduce
`(p - q).Length` to plain sums as CoreCLR does; every operator is a call that copies its structs. `PlanMath.DistanceToSegment` (asked
tens of millions of times by the expressway planner alone) took 212 ns a call with them and 31 ns written out. The expressway planner
went from 6.7 s to 2.6 s on that and on `ViaductPath.FootprintContains`, which tests a point against a deck segment without building its
four corners into an array three million times.

Written out, they do **the same sums in the same order**, so the city is the same to the last bit: a hash of everything a finished
`PlanWorld` holds (every field of every object, doubles by their bits, 4 to 8 million numbers) was identical before and after on six
seeds of both scales, and `PlanMathFastPathTests` holds the written-out forms to the Vec2 ones. Every player still plans the same city,
old build or new.

Where the 6.8 s goes now: the expressway planner 2.8 s (no single hot spot left), placing the buildings 2.0 s (mostly sampling the ground
under every lot, already spread over all the cores), cutting lots 0.8 s, the rest 0.9 s. The ground height is about 10 noise samples and
0.8 us a call in Mono, and the plan asks it 2.8 million times, nearly all at different points (a cache would save 13%). Saving the
finished plan to disk would skip all of it after the first launch; that is the next step if the title still waits too long.

## Shader variants trimmed (2026-12-01)

Owner: "see if you can eliminate some amount of the thousands of shaders without affecting how good the ingame graphics look". The game build
compiled 2,770 shader programs after URP's own stripping, 846 of them CityX/Lit and 577 the post-processing UberPost; now 1,849 (CityX/Lit 423,
UberPost 145). Nothing the game draws changed: only variants nothing switches on are gone.

- `PC_RPAsset` LOD Cross Fade off: it doubled every lit shader for a fade between levels of detail, and the city has no LOD groups.
- `View/Editor/UnusedShaderVariants` (a build-time stripper) drops UberPost's `_DITHERING` (no camera dithers) and `_DISTORTION` (only URP's
  default profile carries Lens Distortion, at intensity 0).
- `UnusedShaderVariantsTests` fails if a camera dithers, a profile distorts the lens or a LOD group appears, so the build never loses one it needs.
- Left alone on purpose: the cel shading's off variants (`CITYX_TOON`; `/celshade off` uses them), fog off (the title screen has no fog), the
  flashlight's light cookies, soft and hard shadows, the two cascade modes and the bloom qualities (each in use somewhere).
- To count again: build (`ShareBuild.BuildGameToShare`) and sum the "Local cache hits" and "compiled N variants" per pass in the build log.

## The character select: forty figures idling out of sight (2026-12-02)

Owner: "improve framerate on character select screen as well as ingame". Measured in a built player with the owner's characters on the belt
(`UI/Title/SelectFrameBenchmark`, built by `PerfBuild.BuildSelectBenchPlayer`, run with `-cityxbench-select` and `CITYX_DATA_FOLDER` pointed at a COPY
of the owner's save folder: a game started from Claude's shell sees a redirected LocalLow, so it found no characters and measured an empty belt at
440 fps). `PerfBuild.BuildSelectBenchPlayerProfiled` is the same as a development build recording `select-bench-*.raw` for `ProfileReport`.

- The belt makes a figure for EVERY character (one a frame), and all of them idled, skinned and kept their coats off their legs (`SkirtCloth`, through
  `GarmentHelperBones`: 7.7 ms a frame for 23 coats) though five are on the screen: the main thread 15.4 ms, 67 fps, RTX 3070 laptop at 2560x1600.
- Now a figure more than one place past the screen's edge sleeps (`BeltLineup.KeptGoing`), and settles into its idle again as the belt brings it near
  (`LineupFigure.OnEnable`): main thread 3.4 ms, about 240 fps (GPU 2 ms). `BeltLineupPlayTests.FiguresFarOutOfSightSleepAndWakeAsTheyComeNear`.
- Left: the figures are still made one a frame after the screen opens, each a 50-110 ms frame for the first few seconds (instantiating a whole player
  body and its clothes); the title's own load, a frame of several seconds once the plan is ready (the city's nearest chunks and the standing hero).
- A benchmark on battery is worthless here: the laptop's battery saving holds every game at 30 fps and slows the graphics card to fill the frame.

## In the city: the ambient occlusion nobody saw, and the wet streets' cost (2026-12-02)

The frame benchmark (RTX 3070 laptop, 2560x1600, plugged in) has the city GPU-bound: standing 119 fps, the graphics card 8.3 ms, the main thread
3.5 ms. What each effect costs (`-bench-effects`): ambient occlusion 1.1-1.4 ms, MSAA 0.9-1.1, post-processing 0.8, outlines 0.5, light shafts
0.6 by day, the sun's 4096x4 shadows 0.4-0.7; at night in heavy rain the wet-street reflections 1.85 ms (the drops, splashes and ripples nothing).

- **The screen's ambient occlusion is worked out only when something shows it.** The cel look lights every surface without it (`CityXOcclusion`
  takes only the material's own), and its pass is not set to darken the picture after the opaques, so under the cel look it cost 1.1-1.4 ms for
  nothing. `GraphicsQuality.ShowAmbientOcclusion` keeps the feature off while `CelShading.Enabled` (the option decides again with /celshade off);
  only while playing (the editor turns the look on as it opens, and a feature off there is left out of a build: the first try made builds drop the
  occlusion for /celshade off; `GraphicsSettingsTests.TheCelLookInTheEditorLeavesTheAmbientOcclusionInTheProject`).
  `AmbientOcclusionUnderCelPlayTests` renders a box on a floor with it on and off: not one pixel changes under the cel look, the corners darken
  without it. Standing 119 -> 131 fps, sprinting 113 -> 121 (GPU 8.3 -> 7.3 ms).
- The wet mirror's steps (`CityXWetMirror.hlsl`) project the line's start and direction once and add along it instead of a matrix product a
  step: the same picture (`WetMirrorPlayTests`), about 0.3 ms less, within the benchmark's noise.
- The benchmark's "wet street reflections off" now clears the mirror as the settings do (a feature switched off cannot tell the ground it is
  gone: it measured nothing before), and in rain it times the rain's own pieces too.

## Loading freezes (2026-12-02)

Owner: "see what you can do about loading freezes and ingame performance". `SelectFrameBenchmark` now goes on into the world and lists every frame of
60 ms or more with when and where it was (built player, the owner's 36 characters, RTX 3070 laptop, 8 cores, plugged in):

| | before | after |
|---|---|---|
| launch to the menu answering | 31 s, with frames of 3.5 s and 11.5 s in it | 22 s, the longest after the engine's own start 0.4 s |
| the character select opening | 0.9 s, then about thirty frames of 60-450 ms | 0.3 s, then about eighteen of 60-370 ms |
| play pressed to standing in the world | 4.2 s | 1.9 s |

- **The skyline was the 11.5 s frame**: every group out to 2.2 km generated in one frame on one thread (`SkylineStreamer.BuildAllAtStart`). Generated on all
  the cores now (`StreamAround`), and the title does not do it in a frame at all: the streamers fill the city in under the black with most of each frame
  (`TitleStage.HurryTheCity`), the loading word pulsing, and the black lifts once the 49 chunks round the camera and the skyline are there.
- **Many chunks at once** (`CityStreamer.AtOnce`: the 49 round the player as the world loads, captures, teleports): generated and their colliders cooked on
  all the cores, made on the main thread. The same chunks to the last vertex (`ChunksBuiltAtOnceAreTheSameAsOneAtATime`).
- **With the plan, on its worker**: the sewers' plan and the title's roof, 0.3 s each of a main thread frame before.
- **Paint**: the old layout's table (0.9 s, once) is made on a worker from the title's first frame (`PaintLayoutUpgrade.Prepare`); saved paint is unpacked on
  workers (`BodyPaint.Unpack`, 30-80 ms a character; 27 of the 36 are still in the old layout) and the belt makes a figure once its skin is ready; the
  creator's brush map (0.5 s) is made on a worker (`BodyPaint.PrepareBrush`), and painting waits for it if it is first.
- **"NetworkManager not found", 12 times every frame** playing alone: FishNet's `InstanceFinder` logs each time it is asked. `RunningSession.Manager` asks
  quietly, and `RunningSessionTests` keeps everything on it. In the profiled build it was 1.2 ms and 24 of the 31 KB of garbage a frame; in the ordinary
  one the frame rate did not measurably change (119-122 fps standing as the world streams in), the garbage did.
- **Left**: the city's plan itself, about 13 s of the 22 under the black (saving the finished plan to disk would skip it after the first launch); the engine's
  own second at launch and at the world scene's load; a figure's body and clothes, 60-90 ms each, for the first two seconds of the character select.

## Fights of 10 to 60, and what a fighting hobo costs (2026-12-03)

Owner: "i want you to do tests with 10 people fighting then 20 people fighting then 30 people fighting, and so on and so on and test the lag and see
what you can do to improve upon it. have the people fighting have full outfits you can use the hobos"; and of cheaper far-away enemies: "lets do that
why not make this game run as smoothly as possible".

### The benchmark

The frame benchmark's build (`PerfBuild.BuildBenchmarkPlayer`, above), started with `-bench-fights`; the whole run is about seven minutes:

```
CityX/Builds/Bench/CityX.exe -cityxbench -bench-fights "0,10,20,30,40,50,60" -screen-width 2560 -screen-height 1600 -screen-fullscreen 0
```

- `View/Tools/PlayerFrameBenchmark.Fights`: hobos of every look with every weapon, something on in every slot, in pairs set on each other on open street
  near the spawn (`PlayerFrameBenchmark.FightGround` finds it by rays). One fixed camera has all of them in view, by day; the player stands under it.
  They are one pack, so in this build alone their blows land on each other (`EnemyPack.FightsItself`); a pair each, so nobody waits for a turn.
  Their health is put back every frame and their stamina has no end, so the number stays and they never rest. The same seeds every run.
- Each number is timed twice from the same start: every enemy in full, then those far off worked out less (`NpcDetail.On`, docs/CROWD_TEST.md).
  `-bench-npcdetail 0` or `1` does one alone. `-bench-fight-seconds` (12) is each timing's length, `-bench-fight-calm` has the same hobos stand about
  with nobody to fight, and `-bench-exact`, `-bench-settle` (25 here), `-bench-vsync` and `-bench-fps` (both off here unless given) work as above.
- `fights-result.txt`, beside `bench-result.txt`: for each number the frame rate and its 1% low, the mean, median and worst frame, the main thread, the
  render thread and the graphics card, garbage a second and collections, what each cost to spawn and dress, draws, shadow casters, skinned meshes,
  triangles, memory, how often they swung, struck, guarded and dashed, how many stood at each level of detail, and **what one of them costs a frame
  against the street with none**. The screen of the biggest fight is saved as `fights-*.bmp`.
- `PerfBuild.BuildBenchmarkPlayerProfiled` is the same as a development build, which records two seconds of each fight (`fights-*.raw`, `ProfileReport`).

### Measured (2026-12-03)

The laptop's RTX 3070 and Ryzen 7 5800H, 2560x1600, no V-Sync, by day; 12 s a number. **Before** is the game as it was (6d940e29), built with
the same benchmark; **after** is this change, everyone in full (`-bench-npcdetail 0`) and then as the game plays it (far ones worked out less).
Frames a second, the slowest hundredth's in brackets:

| fighters | before | after, all in full | after, as played |
|---:|---:|---:|---:|
| 0 | 133 (90) | 131 (95) | 125 (73) |
| 10 | 101 (68) | 99 (68) | 96 (66) |
| 20 | 78 (38) | 73 (52) | 76 (57) |
| 30 | 54 (40) | 52 (34) | **67 (50)** |
| 40 | 41 (32) | 42 (33) | **56 (31)** |
| 50 | 32 (21) | 34 (25) | **49 (30)** |
| 60 | 24 (15) | 26 (21) | **41 (31)** |

- Two runs of the same build differ by about 5% (no fighters: 131 and 125), so up to 20 fighters nothing changed that can be told apart. From 30 on the
  far ones' lighter work is the gain: 60 fighters went from 41.8 ms a frame to 24.4 (the worst frame 67 ms to 33).
- **The main thread is what a fight costs**: with 60 it is the whole frame (24.4 ms; the graphics card 12.2, the render thread 5.5). One fighter costs
  0.34 ms of it as played, 0.57 in full (0.64 before). Draws hardly change (about 37 a fighter): it is not the drawing.
- **Spawning a dressed hobo**: 42-54 ms each before, 12 now (the clothes shared, `GarmentSets`, and dressed once, `OutfitChange`). The first pair of the
  session still takes about 200 ms in full: the code and the fitting are done for the first time.
- **Memory** with 60: 4,114 MB before, 3,524 after (about 10 MB less a hobo). **Garbage**: 0.5-1.0 MB a second before, 0.16-0.25 after; one collection
  in all thirteen timings, of 3.4 ms.
- How they fought, after as before: some 0.3 swings and 0.2 blows a second a fighter, a guard every 8 s; nobody dashes (hobos never do). Everyone they
  struck has its health put back, so all of them stood to the end.
- Looked at (`fights-60-full.bmp`, `fights-60-less.bmp`): 58 of the 60 were light in the second, and nothing tells them from the first's.

To make every fighter step in to cut, the benchmark sets `DuelistMind.EveryoneStepsIn` (the swordsman's style waits for the other to come in: two of
them circle for good) and takes the pack's push apart off (`EnemyPack.Separation`: each one's opponent is a packmate here). Both only in this build.

The table below says what a hobo costs and what was done about it; figures with "reckoned" were read from the code.

### What a hobo costs a frame, the dearest first, and what was done

| what | done |
|---|---|
| **Drawing and bending**: nine or ten pieces a body, each for the picture, the depth and every shadow cascade it is in; a second bending of every skinned mesh for motion vectors nothing draws with (3.9 ms for 50 bodies); bodies behind the camera bent too (`updateWhenOffscreen`) | the level of detail takes shadows off far ones and the bending off unseen ones; the clothes keep no motion vectors for anybody (the skin: `FusedBodyBuilder`, with the next body rebuild) |
| **A coat's skirt kept off the legs** (`SkirtCloth`): about 0.3 ms a coat | past 20 m from the camera, left as the bones have it |
| **Posing**: the foot placement two thirds of it; 0.08 ms a body in all | past 20 m the feet and fingers as the clip has them; unseen and calm, nothing. The arrays and closures it threw away every frame went |
| **Thirteen questions about walls a body a frame** (the arms, head and hands: five overlaps and eight rays) | one box first (`PlayerLocomotion.NearWalls`, round the arms, the head and a held blade): in the open street, nothing is there and the rest are not asked |
| **Looking for a player**: the whole scene searched for each enemy about once a second (0.33 ms each), on the same frame for those spawned together | `PlayerBodies` keeps the players in a list they join as they wake |
| **The way round things** (`WalkRound`): up to 23 ways, each one to three capsule casts, ten times a second, a crowd all on the same frame | each looks on frames of his own after the first |
| **Being dressed**: with every garment put on, the 46,000 point skin was cut again and all the clothes combined again, each result kept for good: some 5 MB a hobo (reckoned) | `OutfitChange`: once, when the last is on. `GarmentSets`: hobos in the same clothes draw the same mesh, and what nobody wears goes after 40 spares |
| **The pack** (`EnemyPack`): each asks about every other, three times a frame: some 1 ms for 60, next to nothing for 10 (reckoned) | whether a friend stands in the way is asked only when it decides something, and each loop asks the engine once for its own place |
| **His weapon written out as text every frame** to see whether his list has to change | its state is compared first (`ItemInstanceData.IsSameAs`) |

Left, each for a reason:

- A kinematic hit shape on eleven bones follows the body (about 0.04 ms a body): blows and shots land on them, so they stay for far ones too.
- The Animator at a lower rate for far ones: it shows in a walk at 30 m, and its share is small (0.02 ms).
- About 25 idle `Update`s a body (every power and item sync looks once a frame): small each, and other players' bodies share them.
- The pieces of a body merged into one draw: the biggest thing left, and a change to how hair, hats and shoes are put on (docs/CROWD_TEST.md, "Next").
- A calm hobo's look for other walkers (`NpcWander.SenseWalker`) is a cast and a ray every frame; unseen ones do it in one frame of three.

Tests: `NpcDetailRulesTests`, `GarmentSetsTests`, `OutfitChangeTests`, `ItemInstanceDataTests`, `WalkRoundTests`; `NpcDetailPlayTests`, `NearWallsPlayTests`,
`PlayerBodiesPlayTests`, `SharedClothesPlayTests`.

### The first hobo dressed while the city loads (2026-12-03)

The first hobo of a session cost 200-285 ms the moment he came near: his code run for the first time and his clothes and gloves fitted for the first
time (the fight benchmark's first pair, 196 ms; the sprint's worst frame). `MobSpawner` now makes one as the city loads, dresses him in the most of
his clothes any of 32 seeds gives and throws him away before a frame shows him (`WarmAHobo`, as `OldGuysHouseSite` warms its intruder). One run
each, the same build but for it: the sprint's worst frame 177 ms -> 42 ms (no frame over 100 ms); the fight benchmark's first pair 196 -> 77 ms (the
other looks' clothes are still fitted the first time they are worn). The loading screen takes the 0.2 s instead. Test: `WarmHoboPlayTests`.

`NearWalls` also takes in a held blade (with nothing round it: a tip held low is near the ground, which is no wall), and leaves out what other bodies
hold or wear, as the wall checks themselves do (`IsWall`): with the blade in it, a fighter's box could take in his opponent's weapon and ask
all thirteen for nothing. Without the blade in it, a swordsman pressed at a wall crept on until his sword was through it (`SwordsmenAtAWallPlayTests`).

### Where a 60-fighter fight's frame goes (a profile, 2026-12-03)

The profiled build (`PerfBuild.BuildBenchmarkPlayerProfiled`, `-bench-fights "60" -bench-npcdetail 1`, then `ProfileReport` on
`fights-60-less.raw`): the main thread 31.3 ms a frame (a development build's), the render thread waiting on it most of that. The dearest, by
their own time:

| what | ms a frame | each |
|---|---|---|
| `SwordsmanBrain.Update`: the fighters' minds, 60 | 4.31 | 0.07 |
| `PlayerLocomotion.LateUpdate`: posing, 60 | 2.56 | 0.04 |
| `ChainWeapon.LateUpdate`: 12 chains | 2.46 | 0.21 |
| physics: its step, the trigger events (1.1), the hit shapes' poses (1.4) | about 3.9 | |
| skinning and its matrices | 1.4 | |
| rays, overlaps and casts: 440 a frame | 1.5 | |
| `GarmentHelperBones.LateUpdate`, 60 | 0.55 | 0.009 |

Its worst frames (45 to 67 ms) are the minds' (up to 11 ms in one) with the sphere casts round things (`WalkRound`: 2.1 ms for 43 in one
frame) and the trigger events (4.4 ms in one).

Done about it:
- **The pack's places are read once a frame** (`EnemyPack.Places`): every member asked where every other stood twice a frame (`Separation`,
  `CrowdSide`), 7,200 reads off the engine a frame for 60. Now 60, shared; a destroyed member is let go there. `AllyInTheWay` still reads
  them live: it is asked only when one decides to swing, and a test moves a packmate within a frame.
- **A far chain is pulled to its length in fewer passes** (`ChainLash.Coarse`, told by `ChainWeapon.ShowAt` with the rest of a body's
  parts): 8 instead of 12, for a body below full detail. It still hangs, goes out and trails as a near one does
  (`ChainTests.ACoarseChainFarOffHangsGoesOutAndTrailsAsANearOneDoes`). Steps of 1/60 s with 6 passes were tried first: a hanging chain
  stretches with the square of the step and the inverse of the passes, and it hung 3.67 m for its 2.90 (the full chain 3.01).
- **A worn garment's pickup sphere is off** (`SkinnedGarment.PutOn`, as `GroundWearable.MarkEquipped` does for a hat): a shirt, trousers
  or a coat kept its 2.5 m trigger sphere on round its wearer, so 60 hobos in full outfits carried well over a hundred of them, and every
  body part that went in or out of one was looked up (`InteractionReach.LocalPlayerBody`): the trigger events above.

Measured, the three together (the release bench build, `-bench-fights "0,20,40,60" -bench-npcdetail 1`, 2560x1600, one run each; a first
"after" run, taken while code compiled on the same machine, was thrown away):

| fighters | fps | 1% low fps | main thread ms | worst frame ms |
|---|---|---|---|---|
| 0 | 133 -> 121 (drawing-bound: the GPU's 7.0 -> 8.2 ms is the laptop's own wobble) | 90 -> 105 | 3.6 -> 3.2 | 13.4 -> 11.9 |
| 20 | 84 -> 83 | 48 -> 66 | 9.4 -> 8.4 | 32.7 -> 16.1 |
| 40 | 58 -> 59 | 30 -> 48 | 16.1 -> 14.0 | 34.3 -> 21.6 |
| 60 | 43 -> 44 | 24 -> 30 | 23.1 -> 22.7 | 44.4 -> 34.3 |

The average frame rate is the same within a run's wobble; the main thread does less (2-13%) and the slowest frames are fewer and
shorter. Left over: the minds (`SwordsmanBrain`, with `WalkRound`'s casts).

The profile again with the three (`fights-60-less-b.txt` beside the first, `-a`): the main thread 31.3 -> 27.4 ms a frame; the trigger events
1.07 -> 0.23 ms, the chains 2.46 -> 1.89, the minds 4.31 -> 3.83. Its worst frames (31 to 33 ms, the first's 45 to 67) showed one more:
the talk, trade, loot, item card and item prompt windows, closed, together 7 ms in one frame. Each asks for this machine's body twice a
second (`LocalPlayerBody.Find`), which looked for it in the whole scene (`FindObjectsByType`), 1 to 2.5 ms each among 60 fighters; the
host and a solo player have no claimed body, so it was every game, not only the benchmark. It now looks among the bodies that have woken
(`PlayerBodies`), as the enemies already did. Test: `PlayerBodiesPlayTests.ThisMachinesOwnBodyIsFoundAmongTheWokenBodies`.

## Flying: what stopped the frame was not the city streaming in (2026-12-07)

Owner: "try to improve framerate when flying around the city". Measured first (the benchmark's flight, 30 s at 22 m/s 40 m up, RTX 3070 laptop,
2560x1600): standing 133 fps, flying 107, the main thread 6.4 ms against 3.9, 43 frames under 60 fps, worst 96 ms. The streamer's own time was
0.46 ms a frame. A profile of the flight (`-bench-profile-fly SECONDS` in the profiled build, then `ProfileReport`) named the stops:

| What | A stop of | What was done |
|---|---|---|
| A hobo spawned on the street below and dressed (`NpcPersona.Start` -> `RandomOutfit.Dress`) | 10-85 ms | No enemy is spawned for a viewer passing fast (over 10.5 m/s, `PassingPace`) more than 15 m over the ground (`MobSpawnRules.PassingOverhead`). On the ground, however fast, nothing changes |
| A room's furniture built in a building flown past (`HomeFurnitureView`) | 27 ms | Nothing is furnished while the viewer is passing fast; the first look after slowing down does it |
| A storey's inside walls (`StoreyDetailStreamer`): a big office floor's boxes, tangents and collider | 20-27 ms + 5 ms cooking, storey after storey | Worked out and cooked on a worker thread, one at a time (`Advance`); the walls are still made for a flyer, since they are what stops a body |

After (two runs): flying **117-119 fps**, the main thread **4.8 ms**, 15-17 frames under 60 fps, a frame differing from the one before by over
2 ms 11% of the time (25% before). One run still had a single 89 ms frame nothing in the profile explains (the main thread 5 ms in it).
Tests: `PassingPaceTests`, `StoreyDetailPlayTests` (waits on `Busy`).

## Measured after the Plastivores, the old works and the gritty textures' night (2026-12-09)

The benchmark (`PerfBuild.BuildBenchmarkPlayer`, the default three phases, RTX 3070 laptop on mains, 2560x1600, one run, built at 6e8d561f:
after the Plastivores and the sewers' old works, before the gritty textures): **standing 125 fps** (GPU 6.7 ms, main thread 5.0, worst
frame 17.5 ms), **sprinting 132 fps** (main thread 4.3 ms; two frames over 33 ms, the worst 75), **flying 112 fps** (GPU 7.7 ms, main
thread 4.7; one frame over 33 ms). 5.75 M triangles and 5,764 draws in the standing view. The graphics card still sets the frame. The
result is kept in `Builds/Bench/before-textures-6e8d561f/`.

One waste found by reading, not by the benchmark, and stopped: **the sewers' lamps were lit under the street for a player walking on
it**. Their light is kept off everything over the ground, but up to eight point lights still stood within 52 m of the eye in every quarter
with power, each sorted and looked at for the surfaces near it. `SewerLampDirector` now lights none unless the eye is in the sewers
(`SewerPlan.DarknessAt` over 0); the glows are still drawn, since one shows down an open manhole. Not measured (a build of the benchmark
is a quarter of an hour): `SewerLampLevelPlayTests` holds it.

Not done this night, still the likeliest places to look: what the tunnels' fittings (ribs, pipes, railings in every tunnel since
2026-12-09) added to every chunk's mesh, which is drawn whether or not the eye is under the ground; and the three kinds of stop the
flight profile of 2026-12-07 named.

## CREATE NEW: the row was still being made behind the new body (2026-12-11)

Owner: "when i do create new in the character creator the frames often drops as its rolling the blank playermodel into frame."
Measured in the built select benchmark, which now presses CREATE NEW twice and times every frame of the ride
(`SelectFrameBenchmark.CreateNew`: once 0.6 s after the row comes up, once with the row settled; `select-bench-createnew-*.raw` in
the profiled build). RTX 3070 laptop, 2560x1600, plugged in, the owner's 21 characters.

| | Before | After |
|---|---|---|
| Pressed as the row comes up: frames of 20 ms or more in the 6 s after | 12: 76, 69, 21, 84, 25, 64, 147, 53, 74, 35, 25 ms in the first 0.7 s, 37 ms at 2.2 s | 35 and 78 ms in the first 0.11 s; 30 ms at 1.15 s (not the creator's: the title's city standing a monorail train) |
| Pressed with the row settled | one of 35 ms at 2.1 s | none; worst 15 ms |

- **The row went on being made.** A figure is a whole player body, dressed: 50 to 150 ms in `BeltLineup.LateUpdate`, one a frame
  after the row comes up, nearest first. Pressed in that first second or two, CREATE NEW rolled its body in while the rest of the
  row, about to ride off the screen, was still being made. Now from the press until the row is stood again only a figure that comes
  into sight is made (`BeltLineup.OnlyInSight`, set by `CharacterSelect.CreateNew`).
- **The row went all at once.** When the body is set down the row is cleared: 21 figures destroyed in one frame, and each pair of
  shoes gave its wearer's feet back on the way (`Shoes.OnDestroy` -> `WornBodyCover.Show`, a cut of the body's mesh: 22 ms of the
  35). A figure is now put to sleep before it is destroyed (`BeltLineup.Remove`), and a body that is asleep is not cut for a
  garment that comes off it: it is cut when it wakes (`WornBodyCover.Draw`, `OnEnable`).
- **The first press of a run** had two slow frames more, right at the press (37 and 43 ms; 35 and 78 the day before), and the second
  press none: something made once. Recorded from twenty frames before the press (2026-12-12; a recording starts a frame or two
  after it is asked for), it was the creator's panel being shown for the first time: 301 methods compiled as its scripts first
  ran, their waking, the panel's first layout and its lettering looked up in the font, 142 pieces of it. The panel is now woken
  once as the title comes up, a frame after its first (when the canvas has its size on the screen: lettering looked up before
  that was looked up again at the press), behind the black the title opens on, and put away at once
  (`TitleScreen.WakeTheCreatorOnce`). First press now: one frame of 20 ms (the second press's worst is 14).
- **Left.** The row's own making as the select opens is as it was: those in sight in one frame (382 ms with five), the rest 70 to
  150 ms each.

Tests: `BeltLineupPlayTests.WhileANewBodyIsBroughtInOnlyAFigureThatComesIntoSightIsMade`, `BeltSelectPlayTests` (the row held back
from the press, and let go when it is stood again), `WornBodyCoverPlayTests`,
`TitleBootPlayTests.TheCreatorIsWokenOnceBehindTheBlackAndPutAwayAgain`.

## A blow on a wall, after the bridges had been thrown out (2026-12-12)

`WindowSprayFramePlayTests` failed in four full runs of five with one shot of the spray taking 30 to 35 ms (the sixth or seventh,
never alone, never in a small group): "what makes it dear there is not known" had stood in the test since November. Found by timing
the shot's parts inside a full run (a profile of the spray with named samples, then a stopwatch on each step of the bullet's way on
past the glass): not the glass, not the bullet's ray, not the garbage collector.

- **What it was.** Every blow on the city that is not on a building's own pane asks whether it is on a sky bridge's glass
  (`BridgeGlass.TryPaneAt`), and that asked for the bridges of every building in nine chunks by nine round the blow
  (`Footbridges.For`). The bridges are kept once worked out, up to 4,096 buildings, and at the
  limit **all of them were thrown out at once**: those of the buildings standing round the player with the rest. The next blow on a
  wall then worked every one of them out again on the game's own thread. In a full run the limit is crossed in that test; in the
  game, by my count of the buildings a walk brings in, every kilometre or two of travel (not measured there), and the hitch waited for the next bullet, punch or cut on a wall after it.
  Wiped by hand just before the spray, run alone: 46 ms.
- **Kept while in use** (`CityX.Core.KeptInUse`, two ages: when the young age is full the old one goes and the young becomes the old,
  and anything asked for while old is young again). The bridges a building decides and the bridges it ends up with are both kept so
  (`Footbridges.Cache`, `Decided`). A thing goes only after a whole age in which nobody asked for it.
- **Fewer asked.** A building is asked for its bridges only if one could reach the blow from it: its doorways are on its own walls
  and a bridge reaches 34 m on a 40 degree slant at most (`BridgeGlass.OutOfReach`). With nothing kept at all the blow now costs
  14 ms (46), and that no longer happens in play.
- **The same way of keeping** in `RoofStairs`, `StairPosts`, `BalconyDoors`, `BuildingStairs`, `MonorailFronts` and six more was
  changed the day after (below).

Tests: `KeptInUseTests` (the store; and the real bridges of forty buildings asked for now and then while 8,700 others are worked
out: before, gone by the 4,500th), `BridgeGlassTests` (every bay of every enclosed bridge still found by a blow on it).

## The furniture seen from the street: what it costs a frame (2026-12-12)

Built 2026-12-11 with its cost known only by the storey (docs/HOMES.md, "Seen from the street"); now by the frame. The city
benchmark (`FrameBenchmarkPlayTests`, RTX 3070 laptop, 2560x1600, in the editor) twice each way, `CITYX_BENCH_NO_FAR_FURNITURE=1`
switching `StoreyFurnitureView` off:

| | with it | without it |
|---|---|---|
| standing still | 91 and 89 fps (11.0 and 11.2 ms) | 86 and 86 fps (11.6 and 11.6 ms) |
| sprinting down the streets | 82 and 83 fps (median 11.5 and 11.4 ms) | 79 fps (median 12.1 ms); the other run's average is spoilt by one 4 s frame at its end, its median 11.4 ms |
| triangles drawn, sprinting | 5.99 and 5.97 million | 5.50 and 5.46 million |

Half a million triangles more while running through the streets (9%), and no frame time to show for it: the runs with it were, if
anything, the quicker by less than the runs differ among themselves. Standing at the spawn nothing of it is in sight (the same
4.76 million triangles either way). The 4 s frame came once in four runs, at the end of a sprint without the furniture; not seen
again, not explained.

## A profile of a city run, and what the review found beside it (2026-12-12, by day)

Owner: "work on bug fixes, performance, and look at the code". The city benchmark with `CITYX_BENCH_PROFILE=1`, both phases read
with `ProfileReport` (worst frames, most time, most garbage), then each thing it named timed on its own.

- **The city filling in: the streamer listed the whole ring again for every chunk that landed.** The benchmark's "standing still"
  phase is not still: the far city is landing all through it (385 chunks on screen at its start, 2,960 at its end), and
  `CityStreamer.Update` was the dearest script in it and made most of its garbage. A chunk landing marked the list of wanted
  chunks stale, and working that out looks through the ring and its landmarks and sorts every request: with a chunk or more
  landing each frame that was 110 frames in 120, with 3,362 requests to sort at first, 0.7 to 0.8 ms a frame (stopwatches inside
  the streamer). A chunk that goes on screen as wanted changes nothing that is wanted: the list is now worked out when the viewer
  changes chunk, when a chunk is thrown away, or when one lands at a detail no longer wanted. The same holds after any fast
  travel that leaves thousands of chunks to come (a flight, the monorail). `CityStreamerDetailPlayTests`.
- **The trains made a closure a line a frame** (0.3 KB): `MonorailTimetable.For` handed its store a maker that names the
  network, and such a method pays for the maker at every call. Looked up first now; `RoomEntrances.For` the same.
- **Eleven stores cleared whole at their limit** are `KeptInUse` (as the footbridges, above): a building's balcony doors,
  stairs, floor plan, roof stair, stair posts, monorail fronts and station join, a storey's doors and lights, a home, a lift.
  None was measured as a hitch of its own; several limits were small enough (96 storeys' lights, 128 storeys' doors) to be
  crossed every few buildings, each time working out again what stood round the player.
- **A figure of the character row was dressed garment by garment**, each one making the clothes one mesh again and cutting the
  skin under them again (`SkinnedGarmentCombiner`, `WornBodyCover`); the hobos have been dressed as one change since 2026-12-03
  (`OutfitChange`), the row never was. One figure in a shirt, jeans and a coat nobody in the row wore before: 180 ms to make
  before, 92 ms now (in the editor, `BeltLineup.Show` timed). In the built select benchmark with the owner's 21 characters, one
  run each, the frames of 60 ms or more from the list opening to the second CREATE NEW went from eleven to six (279, 74, 69, 73,
  137, 188, 74, 63, 74, 71 and 167 ms before; 273, 68, 148, 194, 61 and 141 ms after: the 70 ms frames, a figure each, are gone;
  the three largest left stand where a recording of the profile begins or ends, and are not explained). The player's own body as its character loads (`CharacterIdentity.PutOnClothes`) and another
  player's copy as they join dressed (`NetworkedEquipmentSync.Show`) are one change now as well.
  `BeltLineupPlayTests.AFigureDressedInSeveralThingsHasThemCombinedOnce`.
- **Left, each seen in the profile:**
  - A figure of the row still costs 20 to 36 ms to make in the built game: the body instantiated whole and stripped (7 ms),
    its paint compressed on the game's thread (`Texture2D.Compress`, 6 to 8 ms), a collection for the 5 MB its paint was
    unpacked into (3 to 5 ms). Those in sight when the list opens are still made in one frame (273 ms with five).
  - A hobo spawned in clothes not worn before by any: 12.6 ms in his `NpcPersona.Start` (the fitting, docs above, 2026-12-03).
  - The first swordsman and the first storey fitted out each compile their code as they first run (15 and 11 ms, in the
    editor; the swordsman is warmed at load in the game).
  - `GunReticleView` asking for a `GunFeel` every frame: only on the benchmark's body, which has none.

The city benchmark in the editor after all of it, twice (`FrameBenchmarkPlayTests`, RTX 3070 laptop, 2560x1600), against the two
runs of the night before: standing 95 and 90 fps for 91 and 89 (medians 10.3 and 10.9 ms for 10.8 and 10.9), sprinting 83 and 80
for 82 and 83. No more than the runs differ by among themselves: what the streamer saves is in the fill, and was timed there.
A sprint in the editor still has a frame or two of 100 to 200 ms (104 and 141 ms in these runs, 196 and 132 the night before,
at the same places on the way); the built benchmark's worst sprinting frame was 75 ms on 2026-12-09. Not looked into here.

### The built game, and the first hobo (2026-12-12)

The built benchmark (`PerfBuild.BuildBenchmarkPlayerProfiled`, a development build, RTX 3070 laptop, 2560x1600, the default three
phases): **standing 124 fps** (worst frame 14.9 ms), **sprinting 120 fps**, **flying 106 fps** (worst 32.6 ms). On 2026-12-09
a release build gave 125, 132 and 112. No frame over 100 ms in any phase.

The sprint had two frames over 33 ms, 76.5 and 54.0 ms, one after the other 0.7 s in, and a profile of its first six seconds
(`-bench-profile 6`; `ProfileReport` reads the last 2,000 frames of a recording, so a whole sprint's first seconds are not in
it) named both: **the first hobo to come near**. `NpcPersona.Start` 62.7 ms, the dressing; and in his first living frame
`SwordsmanBrain.Update` 18.6 ms, 135 methods compiled as they first ran. One hobo is dressed and thrown away as the city
loads (`MobSpawner.WarmAHobo`, 2026-12-03), and it was not enough. Timed one after another in the editor after that one: the
next hobo 93 ms to dress (the first in a coat) and 77 ms for his first frame; the one after 57 ms (the first in a hoodie);
every one from the third on 10 to 14 ms and 2 to 3 ms.

So more are warmed (`MobSpawner.WarmTheHobos`): as many as it takes for them to wear, between them, everything a hobo can
(`WarmSeeds`: the seed that dresses one the most, then whichever adds the most not yet worn; eight at most), each of another
look and weapon, and each thinks once by hand before he goes (`IWarmedAtLoad.ThinkOnce`, the hobos' `SwordsmanBrain`), so the
code a mind runs every frame is compiled there too. The same benchmark after, twice: **no frame over 33 ms in the sprint** (worst 27.5 and 20.2 ms; 115 and 116 fps). What it adds to the load was not measured in the built game; by
the editor's timing of each hobo, some 0.3 s behind the loading screen.
`WarmHoboPlayTests` (the warmed ones wear everything between them; none lives a frame).

**None of them may live a frame.** The first version left the last one alive for two frames, far under the ground, to run a
hobo's first frames whole, and the built sprint had no frame over 33 ms with it (worst 25.4 and 32.0 ms). But a hobo wears a
player's body, parts and all, and for those two frames whatever looked for "the player" as the scene started could find him
instead: `BatKeyAimRealInputPlayTests`, the first test of a full run to load the real scene, took its `PlayerVitals` from him
and fell over when he went. In the game that would have been a screen or a sound latched onto a body that is gone two frames
later, once a session. A warmed body is made, used and destroyed inside one call.

## The title comes up in 6 seconds, not 26 (2026-12-17)

Owner: "try to reduce loading screen times", and "turn off any made with unity screens or logos during launch". The built game, from the double
click to the menu (the second launch of each copy, RTX 3070 laptop, 2560x1600, photographed five times a second):

| | before | after |
|---|---|---|
| the window opens | 1.7 s, on "Made with Unity" | 1.4 s, on plain black |
| LOADING is there | 5.5 s | 3.3 s |
| the menu | **25.8 s** | **6.3 s** |

`SelectFrameBenchmark` has the same: the city in 20.0 s after the title opened before, 4 s after; 4.9 s after the engine's own start. The very first
launch of a new copy takes some 6 s more before its window opens, while Windows reads and checks the files.

### The plan: 3.3 seconds for 20.8

Nearly all of the wait was the city's plan, on a thread of its own (the table above it, 2026-11-26, is of a smaller city). It is **the same city
to the last bit**: `PlanFingerprint` (new: one number for everything a finished plan holds) came out the same before and after on ten seeds at
both scales, and so did the ground's height at 400,000 places and more in each. (The heading's two numbers are the plan worked out again in the
built game, with the world standing.) Timed on the 64-bit Mono a built game runs, by itself:

| ms | roads | expressways | grading | monorail | lots | buildings | the rest | all |
|---|---|---|---|---|---|---|---|---|
| tables mended, the rest as it was | | | | | | | | 9,300 |
| after | 46 | 1,100 | 185 | 119 | 600 | 385 | 310 | **2,750** |

- **Tables that hashed badly, the most of it.** A grid's cell is kept under its column and row packed into one long, and .NET hashes a long as its
  two halves exclusive-ored: cells (40, 41), (41, 40) and (0, 1) all fall together, hundreds to a bucket, and looking one up walked them. Every such
  table in the plan takes `PackedKeys.Same` now. `PlanMathFastPathTests` fails on one that does not.
- **The ground under the roads** (`RoadGrading.Height`, asked millions of times): roads and junctions are filed only under the cells they reach
  into, not every cell of the box round them, in two plain arrays; a plate is passed over by its box first; its sums are written out.
- **Small operations put in place** (`AggressiveInlining` on `Vec2`'s operators and the noise's): Mono does it by itself only under 20 bytes of code.
- **Walking a line for its nearest point** (`ViaductPath.Nearest`): a line comes nearer to a point by no more than it is long, so from a far piece
  the next ones are walked past unmeasured.
- **On all the cores**: the buildings, the blocks' cutting into lots, the roads' profiles, the terraces, where a stairway could cross. Each works
  out only its own; what depends on the one before it (car parks' spacing, a lot's number and the dice thrown from it) is done after, in order.
- **Started sooner**: `PlanPrewarm` runs as soon as the game's code is loaded, not when the first scene is.

`tools/plan_time_mono.ps1` runs the editor's `mono-bdwgc.exe`, which turns out to be a **32-bit** program: it takes about 1.6 times as long as the game.
Its stages are marked by the plan itself now (`PlanClock`, compiled out of the game), and `-BuildOnly` only compiles.

### Native code (IL2CPP) was no help

Built and timed the same evening, before the rest of this: the title's city in 23.7 s against Mono's 20.0, the frame rate the same, the way into the
world 1.3 s against 2.0, and the same city. The game stays on Mono.

### The opening screen

Unity's logo is off (`LaunchScreenTests`), and the opening screen is kept, plain black: with it off altogether, a game in a window was a white
square for a second and a half. It costs no time; the scene loads under it.

### What is left

Of the 6.3 s: the engine's own start 1.4, the title's scene 1.9 (a frame of 1.1 s in it), the plan's last 2.0, the 49 chunks and the skyline 1.0.
Into the world is 1.9 s (one frame of 1.6, the scene's own loading), and the character select still makes its figures at 60 to 340 ms each
for its first two seconds.

## The character select's first frames (2026-12-17)

A profiled build on the owner's own characters (`PerfBuild.BuildSelectBenchPlayerProfiled`, then `ProfileReport` on `select-bench-menu.raw`):

| | before | after |
|---|---|---|
| the two longest frames as it opens | 318 and 335 ms | 213 and 244 ms |

What it was: each printed shirt was printed on the main thread (224 to 345 ms for the eight in sight: `ShirtPrintLayout` prints side by side now), and
every figure's body was cut for its clothes anew (`BodyCover`: figures in the same clothes share one skin). Found on the way: a figure with a gun
on the title screen looked through the whole scene for the game's camera every frame, 0.7 ms of each (`GunFeel`: four times a second now).

Left: the five figures in sight are still made in one frame. One a frame would be smooth, but they would come up one by one: a question of looks,
the owner's to answer. The rest of it is code being compiled the first time it runs (40 ms in each of the two) and pictures compressed (30 ms).
