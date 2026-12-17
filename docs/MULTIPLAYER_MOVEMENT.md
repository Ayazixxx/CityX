# How another player's body moves on your screen

Owner, 2026-11-13, after the first online duel with a friend on the same Wi-Fi: "it worked but it was just really kinda choppy and laggy
and the animations werent really synced up so well. at some point the characters stop being synced up and when i looked where he was on
his screen i didnt see him at the same place on my screen."

Three causes were found, each fixed here. Sections 4 to 6 are the next round (2026-12-03).

## 1. The stutter: FishNet's NetworkTransform (replaced)

A body moves once a frame, at whatever frame rate the game runs. FishNet's `NetworkTransform` looked at it on its own clock, thirty times
a second, and the other machine treated each look as exactly a thirtieth of a second after the last. They are not: a look lands on
whichever frame comes next, so one step holds two frames of movement and the next one or three, and the copy walks fast, slow, fast,
slow. Below thirty frames a second some looks see no movement at all, and the copy stops and jumps. It also sent only what had changed
since the last packet, so a lost packet could leave a copy standing beside where its owner stood until the owner next moved that way.

Measured (`NetworkedPlayerStateSyncPlayTests.Movement`, a body walked at a steady 4 m/s for a few seconds, the copy watched on another
client; a stall is a frame at under half the pace, a lurch one at over one and a half times it):

| Owner's frame rate | Before: stalls + lurches | Before: behind | Now: stalls + lurches | Now: behind |
|---|---|---|---|---|
| 60 | 16 of 299 frames | 217 ms | 0 of 240 | 117 ms |
| 45 | 79 of 225 | 193 ms | 3 of 181 | 156 ms |
| 25 to 30 | 66 of 125 | 290 ms | 1 of 120 | 242 ms |
| 90 | 444 of 450 | 150 ms | 0 of 360 | 98 ms |

Now, over a line 30 ms late that loses 5% of packets and reorders 2%: 3 of 241 frames at 60 fps, none at 45; over one that loses 30%: 1
of 240; and in every case the copy, and the server's own, ends within a millimetre of where the owner stands. (These tests go client to
server to client, two hops, all in one process, so their "behind" is longer than a host and a friend see, who have one hop. The odd stall
left is a long frame of the test process itself.)

### What replaced it

`Character/Network/NetworkedBodyMotion` (on every player's body and every networked enemy; added by the builders next to the
NetworkObject) and the plain class `BodyMotionPlayback`:

- **The owner's machine says where the body stands with the time on its own clock** (`BodyMoment`: time, place, turn, size), after the
  frame's movement, up to 60 times a second while it moves. Because each moment carries its time, it does not matter when it was sent or
  arrived.
- **Whole, and unreliably.** Every packet has the place, turn and size in full, so a lost one is made good by the next. A body standing
  still is told again 5 times a second with the very same numbers, so no copy is left where a lost packet put it (the first three times at
  the moving pace, `RestWords`: said once and lost, coming to rest looked like a line gone bad). Setting off again, the owner first says
  "it stood here until the last frame", so a copy does not start sliding from the last time it was told.
- **The server checks** (real numbers, a real rotation, a sane size, at most 150 a second) and passes it on, and plays the body back
  itself too: what it measures (who is in view of whom, who is near enough to hit) is measured from where bodies stand.
- **Every other machine shows the body a little in the past**, between the two moments either side of that time: 0.1 s at first
  (`BodyMotionPlayback.DelaySeconds`), then as little as the line allows (the next heading). The playback runs a little faster when it has
  fallen behind (2% per 10 ms) and a little slower when it is too near the newest moment (by a quarter at most), slows as it runs out of
  moments (inside the last 40 ms, or 40% of the delay if that is less) instead of hitting the newest one and stopping dead, jumps ahead
  when half a second behind (a stall), never runs past the newest moment, and puts a teleported body there instead of sliding it (two
  moments further apart than 150 m/s).
- While a body stands, the playback is taken back unseen to a full delay behind, so the first step is shown smoothly.

The session's clock ticks 60 times a second now (`NetworkBootstrap.TicksPerSecond`; FishNet's default was 30). FishNet sends and reads
only on a tick, so at 30 each hop waited up to a thirtieth of a second at both ends. Every copy of the game must use the same rate (both
players run the same build).

The walk and run blend, crouch, aim and the rest of the continuous animation state (`NetworkedAnimatorSync`, 20 a second) now also go
unreliably: sent reliably, each lost one held up every swing and hit behind it until it had been sent again. The climbing pose followed on
2026-12-03 (letting go is still sent reliably). Each carries its owner's time, so one overtaken on the way is dropped instead of putting an
older state back.

### How far in the past (2026-12-03)

A fixed 0.1 s is more than a steady line needs and less than a bad one does. Each copy now measures its own line (`PlaybackDelay`): while the
body moves, how much older the newest moment is than it usually is, usual being the average of the last half second. How long the line takes
and what the two clocks say drop out of that; how late moments come is left, and that is what the playback needs room for. The delay is one
and a half times that lateness and 35 ms more, never under 50 ms nor over 250. It grows by up to a second a second and shrinks by 10 ms a
second, and the playback follows it by running slower or faster, so a body never jumps. A body that stands teaches it nothing: it is told
of five times a second, late or not.

Worked out beforehand with a script of the same rules on made-up lines, not in the game:

| Line, a body walking on | Delay, average and longest | Stalled frames |
|---|---|---|
| steady, the owner at 60 fps | 51, 63 ms | 0 |
| steady, the owner at 30 fps | 63, 79 ms | 0 |
| Wi-Fi, 1% lost | 56, 74 ms | 0 |
| 150 ms late, 40 ms more or less at each hop, 5% lost | 88, 123 ms | 1 of 2099 |
| 30% lost | 110, 138 ms | 0 |
| held up for 150 ms every 4 s | 202, 233 ms | 0 (33 with the fixed 0.1 s) |

## 2. Escape froze the game in a session (fixed)

The pause menu stopped the clock (`Time.timeScale = 0`) whatever the mode. In a session that froze the pausing player's own game: their
body stood frozen on the other screen and every other body froze on theirs, wherever each then was, until they closed the menu. The
console already had the right rule; both now use `NetworkBootstrap.PlaysAlone`. Alone, Escape pauses as before. In a shared world the
menu only takes the keys (`PlayerInputReader.Hold`): the body stands, the world goes on, and the body can be hit.

## 3. The game stopped when its window was not in front (fixed)

`runInBackground` was off, so alt-tabbing or clicking another screen stopped the whole game, the session with it: frozen on the other
screen, then dropped after a few seconds. A session now runs on behind other windows (`NetworkBootstrap.Begin`); alone, the game still
stops when it is not in front.

## 4. In step (2026-12-03)

A swing, a guard, a shot, a spell, a jump or a weapon drawn was shown on a copy the moment it was heard of, and the body's place some 0.1 s
later: an enemy's swing began before he had got to where he swung from, by 40 cm at a walk and more at a run. Now each is told with the time
on its owner's clock, as the body's places are, and shown when the copy is shown at that time (`NetworkedBodyMotion.ShowInStep`). One queue a
body (`HeldUntilShown`) keeps them in the order they were done, whatever order they came in. The yes-or-no part of the animation state
(grounded, crouching, shield, aiming, what is held) and a gun's aim wait the same way; the walk blend follows as slowly as the body is behind.
A body standing still is told of only five times a second, so there the delay itself is the wait. **Nothing waits longer than 0.1 s**
(`MostWaitSeconds`), however far behind a bad line has put the body.

**Who hits whom is decided as before.** An attacker's machine tries its blades and bullets on the copies it has; the blow goes to the struck
body's own machine at once, whose real guard, parry, dash, armour and poise answer it, and the answer comes back at once. No blow is checked
against a copy's guard: that is only a picture. What a blow does read from a copy is where it stands, its size, whether it crouches (how tall
its capsule is), its arcane barrier's wall and whether it is dead. Its place was always the one shown; its crouch and its wall now come with
the place, so what is struck is what is seen. A death is not held up: what was waiting is shown first, then the body falls.

**What it costs.** A blow counts when it is heard of, so its blade may be seen to land up to the wait later than the health goes: some 50 ms
on a steady line, 0.1 s at most. That is the reason for the 0.1 s: a parry's instant is 0.2 s, and half of it has to be left for parrying by
eye. A spell's ball, an arrow, a grenade and an explosion wait too.

**What does not wait** (`UrgentStates`; each first brings out what was done before it): an enemy's tell (`attack_glint`: there is as much time
to answer it as before), a blow met by a guard, a parry, what a blow did to the body (whoever struck it has waited a trip there and back for
that already), `hobo_shot`, `hobo_struck`, `talk_over`, `talk_again`. An ability says it for its own events (`IUrgentAbility`): a thrown
bottle, brick or rock flies at once, since a bat on another machine has to meet it before its thrower's machine lands it, and a limb goes with
the death that took it. Untouched: the pose of a limp body (its own 0.1 s, `RagdollMirror`), voice, the Wraith's and the Crimson Claw's phases.

## Still bodies (2026-12-17)

The animation state was said twenty times a second whether anything had changed or not: two thirds of what a standing body sent, and every idle
hobo and every corpse the same. It is said at that pace while it changes, three times more when it stops (one may be lost), then five times a
second, as the place is. A standing body is some 370 bytes a second for each player who sees it, from 730; what changes is still said at once.

The same day, for a server with strangers on it: one client's questions for the whole state of the doors, the lights, the glass and so on are answered six at
once and then one every two seconds (`SessionRelay.Answers`), its questions about characters thirty at once and then five a second
(`CharacterServer`, which read the player's file for each on the game's own thread), a broken pane with numbers that are none is refused, and a save reads the
account's file once, not twice. None of it changes what is sent: builds from before and after play together.

## What a word of movement is (2026-12-17)

`BodyWord`: the moment, the place, the turn, the size. It was four parts sent whole, 48 bytes; it is 29. The size is sent only for a body that is not its
own (a spell). The turn travels in 64 bits: at most a thousandth of a degree out, and evenly so through a fast spin (`BodyWordTests`). FishNet's own
packing is 32 bits, which a spin shows as steps. A shot does not use the turn: its line is sent by itself.

## 5. Far bodies (2026-12-03)

The server passes all of a body's movement on to the players within 30 m of it, every second word to those up to 60 m off and every fourth
beyond (`RelayPace`; nobody further than 100 m is told at all), and the animation state and a gun's aim by the same rule. The turns go by the
owner's clock and not by counting, so a game at 30 frames a second, which says less, loses nothing more. What a copy must not miss goes to
everyone: where a body stands, a state that changes a flag, every one-shot. The playback fills in what is left out as it does between any two
moments; told less often, its delay settles some 10 ms longer at half the pace and 35 ms at a quarter (the same script). The server itself
hears everything.

A moving body is about 2.3 KB a second (31 bytes of movement 60 times, some 25 of animation 20 times). For 20 players who all move, 4 of the
others within 30 m of each, 6 up to 60 m and 9 beyond: each receives about 22 KB a second where it was 67 before any of this, and the server sends
about 0.45 MB a second where it was 1.3. Counted, not measured.

## 6. A bad line (2026-12-03)

Fighting, throwing, looting, trading and the rooms were read with 150 ms, 40 ms of unevenness and 5% lost in mind. Whatever is asked of the
server, and its answer, goes reliably and in order, so the line itself loses none of it. What was wrong:

- **A thing the server gave was lost when it no longer fitted.** Each ask looks whether the thing fits in the bag by itself: "take all" off a
  body asked for six with room for one, was given six, and kept one (on any line). The same with two things picked up at once, with one of a
  stack traded for something else in a full bag (alone, too), and with furniture given, or refused and coming back. What does not fit now
  lies at the player's feet (`Inventory.AddOrSetDown`), and furniture, which has no model to lie there, takes the place of something that has
  (`Inventory.PutStackMakingRoom`).
- **An NPC gone while a trade waited for its answer** kept what was offered, and the player could trade with nobody till the session ended. The
  trade falls through (`NetworkedCorpseLoot.Trade`).
- **A furniture window closed before the answer came** left the bag unsaved: a crash then had the thing nowhere (`HomeStorage.Ask`).
- **Of two grenades in the air the first one's word set off the second**, and three explosions were seen for two. They are numbered
  (docs/GRENADE.md).
- **A throw struck out of the air by a bat was not passed on** once a body's session id was over 64, as an ability's number might be no more
  (`NetworkedAbilitySync.MaxCount`).
- **The climbing pose went reliably, 20 times a second**: a lost one held up the swings and hits behind it.

Known and left:

- A drop is checked against the server's own played-back body. On a very bad line a body at jetpack speed is further behind there than the
  8 m a drop may be from it: the drop is then its owner's alone, not lost.
- The connection itself lost between the server's doing a thing and its answer: that thing may be lost or doubled.
- An ability's "started" is not told to a player who comes into view later, so its "stopped" may be all they hear of it.

`BadLine` (Tests/PlayMode) makes such a line between a test's machines: 75 ms a hop, 20 more or less, 5% lost, now and then a resend that
holds up the rest.

## Not done yet

- Two real machines have only been tried once, before these fixes; the delays and the saving above are worked out, not measured there.

## Tests

`BodyMotionPlaybackTests` (EditMode: steady however unevenly told, a lost packet, out of order, the delay, never past the newest, setting
off after standing, a teleport, numbers no body could have), `PlaybackDelayTests`, `HeldUntilShownTests`, `UrgentStatesTests` and
`RelayPaceTests` (EditMode), `NetworkedPlayerStateSyncPlayTests.Movement` (two clients and a server over
real sockets, in real time: four frame rates, a lossy line, standing in place afterwards, the server's copy too), `.InStep` (what a player
does on the move is shown where they did it, a tell at once, nothing by a corpse), `.Thinning` (a body walked in each ring), `.BadLine` (blows,
grenades, a body emptied by two players, trades), the bad-line cases of `NetworkedDroppedItemsPlayTests` and `NetworkedHomesPlayTests`,
`FullBagPlayTests` (what the server gives a bag that has filled up meanwhile),
`NetworkBootstrapPlayTests.ASharedWorldRunsOnBehindOtherWindowsAndItsPauseMenuOnlyTakesTheKeys`,
`EquipmentReplicationGuardTests.TheNetworkedBodyIsMovedByItsOwnersMomentsAlone` (NetworkTransform must not come back),
`EnemyReplicationGuardTests`.
