# Characters saved on the server

Owner, 2026-10-22: "ok do server side saving". Until now each player's own PC kept their characters (`characters.json` in the game's
data folder) and decided their progress, so a character could be edited by hand, lived on one PC only, and a player joining someone
else's game brought their own.

## The plan

1. **Characters live on the server (doing now).** The machine running the world keeps every player's characters; the character screen
   lists, makes, deletes and picks them through it; the server saves progress while playing. Singleplayer is a server on your own PC,
   so it plays as before. A friend joining your game makes a character on your server (owner agreed, 2026-10-22).
2. **The server decides, not just stores (next).** XP, level-ups, spending points and items decided on the server, so a cheater cannot
   report made-up progress (`docs/GAME_DESIGN.md`, Technical foundations 1).

## Who a player is

- `PlayerKey`: a random key made the first time the game runs, kept in `player.key` in the data folder. A stand-in until the game is
  on Steam: **the owner wants identity to be the player's Steam account** (2026-10-22), which replaces the key in one place.
- The server files characters under it (`<server data>/accounts/<key>/characters.json`, `CharacterDatabase`) and checks it against
  the admin list. A key that is not 32 lowercase hex digits reaches nothing on disk.

## Admins

Owner, 2026-10-22: "i only want me and other admins to have access to console right now anyone with access to the game would be an
admin". `<server data>/admins.json` (`CharacterDatabase.Admins`) is written the first time a server reads it, with
`EveryoneIsAdmin: true`; to lock the console down, set it to false and put the admins' keys in `Keys`. An unreadable list makes no one
an admin, never everyone.

## What a player may do (`CharacterService`)

- Only their own characters: list, play, delete, save.
- A new character keeps only its name and look (skin, paint, hair); its id, level, stats, skills, clothes and playtime are a new one's,
  whatever the creator sent. At most `MaxCharactersPerPlayer` (20).
- A save takes the progress, look, clothes and playtime, never a new id, name or creation time. (What a player on another machine says
  they earned and carry is checked first: steps 2 and 3b.)

## Moving in

The first time a server on this PC runs for this player, the characters in the old `characters.json` are copied into their folder.
The old file stays where it was, as the backup; the copy happens once (`CharacterDatabase.MoveInLocalCharacters`).

## Where things are written

`DataFolder.Path`: Unity's per-user data folder, unless the environment variable `CITYX_DATA_FOLDER` names another (a dedicated
server's own disk; the tests' scratch folder). Characters, settings, the player key and a local server's data all go under it.

**A file that cannot be read** (2026-12-17, `CharacterFile`): each save leaves the file it replaces beside it as `characters.json.before`.
One that is cut short or empty (the computer went out as it was written) is copied to `characters.json.unreadable-<when it was written>`
and the one before is read in its place. Until then the list came up empty, and the first character made wrote over all the others.

**Homes** (2026-12-02, docs/HOMES.md): `<server data>/homes.json`, one file for the server: each claimed room, whose it is (the character's id), its
furniture and what is kept in it. Written by the server's `HomeBook` at every change.

## Tests were filling the real save (found 2026-10-22)

Tests that played a character (the redraw creator, the HUD portrait) let it save into the owner's real `characters.json`: 2,566
characters, 5 MB, by 2026-10-22. Cleaned once by hand: everything named as only tests name characters ("Redraw Test", "Redraw Mouse
Test", "Flours", "Portrait", the three "FlowTest" ones) was taken out, 11 kept, the original backed up beside it as
`characters.json.before-test-cleanup-2026-10-22`. From now on `ScratchDataFixture` (one per test assembly) points every run at a scratch
folder through `CITYX_DATA_FOLDER`. Two traps met on the way: a static field set in a set-up fixture is wiped by the code reload Unity
does on entering play mode, and a set-up fixture outside the tests' namespace never ran for the play tests at all (so the existing
`ClassicCityScaleFixture`, which is outside every namespace, may not be pinning the classic city for the play tests either; not checked).
`ScratchDataPlayTests` guards it.

## How the game reaches the server

- **`ICharacterSource`** (Core): list, create, delete, play (the server's copy back, and whether you are an admin), save. Answers come
  through callbacks. `CharacterSources.Current` is the one in use.
- **This PC's own server** (`LocalCharacterSource`, `LocalServer`): singleplayer and hosting. This PC is the server, so it is asked
  directly and answers at once; singleplayer starts no network for it (the title's network only runs when hosting or joining, as before).
- **A server joined across the network** (`RemoteCharacterSource`, Net): the title puts it in when a join succeeds and takes it out on
  Back. Each question is a `CharacterRequest` broadcast carrying this copy's player key; `CharacterServer` (beside the title's
  NetworkManager, built by `TitleScreenBuilder`) answers from the host's storage. A list comes back one character per message (a painted
  character is up to about 7 KB). The host gone, every question waiting is answered no, and the title goes back to Multiplayer and says so.
- **The character screen** (`CharacterSelect`) lists, makes, deletes and plays through `CharacterSources.Current`; the character played
  is the server's copy (`PlaySession.Begin(served, isNew, isAdmin)`).
- **Saving while playing** (`CharacterIdentity.Write`, every 30 s and on quit) goes through `CharacterSources.Current.Save`.
- **Leaving a friend's game** (2026-12-17, `LastSave`): the server answers a save too, and `RemoteCharacterSource.SavesOnTheWay` counts
  those it has not answered. Quitting to the title, or closing the window, saves and waits for the answer, 1.5 s at most (the friend may
  have gone first). Before, the last save went out in the same frame as the session ended, and up to half a minute of play was lost.
- **Only the body that is played saves.** The figures of the title's character list (`BeltLineup`) and the body the redraw paints
  (`RedrawCreatorRuntime`) are copies of it: neither may wake as the character being played, and the title forgets who that was.
- **The console** opens only while `PlaySession.IsAdmin` (true when the world is opened directly in the editor, with no menu).

## Step 2: the server checks a save's progress (2026-10-22)

Enemies run on each player's own machine (not networked yet), so the server cannot see a kill happen and cannot decide XP itself. What it
can do, and does: every save's progress must add up against the last save it accepted from that character (`ProgressRules`, installed
as `CharacterService.Rules` when the game loads). Judging the change, not the whole, holds for any character however its numbers got
where they are (an old save, a console edit).

**Only a far player's saves are checked** (2026-12-17), as with the bag (3b). This machine's own player owns the file anyway: a rule there
stopped nobody, and a wrong one cost them what they had earned.

- **XP** gained fits the time played: at most 3,200 a second plus one burst of 32,000. That is 100 and 1,000 for an enemy of level 1 (a
  kill gives 20-80; a spell can take a crowd) times 32, the highest level the world gives one (`EnemyLevels.HighestInTheWorld`), since a
  kill pays its XP times the enemy's level. The XP towards the next level is less than that level needs.
- **One kill** that the server passes on to the player who made it (`EnemyNetwork.MaxKillXp`) pays at most what the dearest enemy does at
  that level: 400 (the giant, `EnemyLevels.DearestXp`) times 32. A dearer enemy raises `DearestXp` (a test says so).
- **Stat and skill points**, spent and unspent together, grow by no more than the levels gained bring (5 stat points a level, a skill
  point every second level). Resetting skills for their points back passes.
- **Every skill newly learnt** is a real one, with what it requires learnt too. A save from before the skill tree is not checked on
  its first save after (it kept its skills for free).
- **Playtime** grows no faster than real time.
- **Refused:** the server keeps the character's progress as it was and logs why; the look, clothes and hotbar are still taken.
  The time allowed counts from the last accepted save, so a player who briefly beat the speed limit is caught up as they play on.
- **Admins' console edits** (`/xp`, `/level`, `/skills`) set `PlaySession.AdminEdited`; the next save carries it, and the server
  takes it past the rules only if the player is on its admin list. So the rules apply to everyone, admins included, except a deliberate
  console edit.

Tests: `ProgressRulesTests` (playing passes, the strongest enemies' kills too; made-up XP, levels, points, free or unreachable skills and
fast playtime are refused; a console edit passes for an admin only; this machine's own player is not judged), `EnemyLevelsTests` (no enemy
pays more than the limits were set by), `CharacterServerPlayTests` (a made-up level sent over the network is refused, the new look taken;
leaving waits for the last save).

Not yet: XP from kills is still the player's copy's word, within the speed limit, until enemies run on the server (GAME_DESIGN,
Technical foundations 3); the bag was not saved at all until step 3 (below); a refused player keeps playing with their own numbers
until they next load the character (the server's copy); a dedicated server has no `CharacterServer` yet.

## Status

- Step 1 done: storage, rules, admin list, move-in, the local and network paths, the character screen, in-game saving, the console's admin check.
- Step 2 done as far as it can go before enemies run on the server (above).
- Step 3 done (2026-11-19): the whole bag saved with the character (3a), and a far player's bag checked against what the server handed them (3b): below.

## Step 3: the bag (2026-11-19)

Owner, 2026-11-19: "ok do server side saving next". Steps 1 and 2 were done; what was missing was the **bag**: a character kept only the
clothes it wore and its primary weapon (`Wearing`, `PrimaryWeapon`), so storage, the secondary weapon, a pair of pistols, the shield and every
gun's rounds were lost when the game closed.

### 3a: the whole bag is saved on the server

- `CharacterSave.Bag` (`BagEntry`, Core): every storage slot that holds something (its index, the item, how many) and every equipped slot
  (clothes, back, both weapon slots and a pair's left-hand pistols, the shield), each with its state (a gun's magazine and spare rounds, a
  bottle's cracks, a can's litres). `WeaponInHand` is the weapon slot that was in hand. `BagVersion` 1 marks a save that has a bag.
- Saving (`CharacterIdentity.Write`, every 30 s, when what is worn changes, and on quit) writes the bag (`Inventory.ToBag`), only once the
  saved bag is on the body (never an empty body's hands over what the character carries). The server keeps it (`CharacterService.Save`); a
  save from a copy of the game from before (no bag) leaves the kept one alone.
- Playing a character puts it all back (`Inventory.FromBag` through `CharacterIdentity.PutOnBag`): the body emptied, the storage slots as
  they were, the clothes on, each weapon put away in its own slot with its rounds, the one that was in hand drawn with its pair. A thing the
  game does not know is left out; one that cannot be where the bag says (a shirt in a weapon slot, a rifle beside a pistol, a storage slot
  named twice) goes into storage.
- A character from before (no bag yet, and every new character) is dressed as before from `Wearing` and `PrimaryWeapon` until its first
  save. The title's rooftop still shows only the clothes and the primary weapon (`PutOnClothes`).

Tests: `BagSaveTests` (EditMode: the round trip, a bag replaces what the body had, junk, the server's file and an older copy of the game),
`BagSavePlayTests` (a real body gets its bag back, the AK-47 in hand with its rounds, the pistols holstered as a pair, and saves what it
carries after a shot).

### 3b: the server checks a far player's bag

A player on someone else's server could report any bag at all (an AK-47 from nowhere, ninety grenades). Now the server keeps of a bag
saved from another machine only what can be carried and what that player can have got:

- **What it saw them get.** The server records every item it decides between players and hands one of them (`ItemsHanded`, through
  `LocalServer.HandTo` and `CharacterService.Hand`): a dropped item picked up (`DroppedItemsNetwork.OnTakeAtServer`) and a piece of a fallen
  enemy's gear taken (`NetworkedCorpseLoot`). It knows which character a connection plays from its play request (`CharacterServer`:
  `LocalServer.Plays`, forgotten when the connection leaves).
- **The rule** (`BagRules`, installed as `CharacterService.BagRules`): of each item, no more than the bag the server kept held plus what it
  handed since. A thing from nowhere is taken out and a stack grown from nowhere cut back; the server logs what it took out. A save that
  shows a handed item uses it up; one never shown (picked up and dropped again before a save) is forgotten after 150 s.
  Fewer things is always fine (thrown, broken, dropped, used up).
- **What is left of a thing** (2026-12-17): an empty bottle and a snapped fork are made on the player's own machine, so the server lets
  through as many of them as whole ones are gone (`ItemRegistry.WholeOf`). A new thing that leaves something behind goes in there.
- **What can be carried**: a thing the game has, a stack no bigger than the item stacks, each storage slot and equipped slot used once, a
  weapon in a weapon slot, a pistol beside a pistol, clothes where they are worn (a shirt under a coat too), and no more rounds or litres
  than any item holds.
- **Not judged:** this machine's own player's bag (singleplayer, and the host's own character: the player owns that machine and its files
  anyway), and a save marked as an admin's console edit from a player on the admin list (`/equip`, and an admin picking up something lying only
  on their own machine, such as a `/spawn`ed item, or the tutorial house's: its weapons, its drawers, Old Guy's rock, mark the next save).
- **While everyone is an admin** (`admins.json` says `EveryoneIsAdmin: true`, as it does until the owner locks it down) a console edit passes
  for anyone, so the check bites once the admin list is set.

Not yet: rounds are judged only against what any gun can hold (there is no ammo to pick up yet, so a gun's rounds cannot be counted against
where they came from); the tutorial house's drawers and weapons are this machine's own, let in by the mark above: before the admin list is set, the
server must count the house's short list as handed once to a character whose tutorial is not done; a player whose things were taken out keeps playing with them until they next load the character, as with refused progress.

Two more ways round 3b (found 2026-12-17, NOT FIXED; each needs a changed copy of the game): a **trade with a hobo**
(`NetworkedCorpseLoot.SendTradeToServer`) takes the player's word for what they give, so a thing from nowhere given to him can be traded
back and is then handed, counted as theirs; and **taking from a body** (`SendTakeToServer`) checks reach and what he holds but not that he
has fallen, so a living hobo's things can be taken. The first wants what a player gives counted against their kept bag plus what was
handed (as `BagRules` does); the second the server's own word that he is dead (a server that is no player's machine is not told his health yet).
Dropping an item and putting one in a home have the same hole as the first (`HomesNetwork`, docs/HOMES.md).

**The plan for both (step 4, not started; the report pages themselves are BUILT 2026-12-17, docs/REPORTS.md):**

- *A fallen body only.* `NetworkedEnemy.SendDeathToServer` is where the server hears an enemy die (from the machine that runs it):
  it marks the body fallen there (`FallenAtServer`; an enemy is never stood up again), and `NetworkedCorpseLoot.SendTakeToServer` refuses
  a take from one not marked. Test: a take from a living hobo over the relay is refused, one from the same hobo dead is handed.
- *Only what you have.* Beside `ItemsHanded`, an `ItemsGiven` ledger (Core, pure, same shape): what each character gave away since its last
  save. `LocalServer.MayGive(clientId, itemId)`: yes for this machine's own player and an admin's edit (as `BagRules`), otherwise only if
  the kept bag's count plus what was handed, minus what was given, is above nought (an empty bottle counts against its whole one,
  `ItemRegistry.WholeOf`). The trade's gives, a drop (`DroppedItemsNetwork.OnDropAtServer`) and a thing put in a home (`HomesNetwork`)
  ask it first and record what they took; `BagRules` then keeps of each item no more than kept + handed - given, and a save clears
  the given ledger as it does the handed one. Tests in `BagRulesTests` (the ledger, a thing given twice) and `CharacterServerPlayTests`
  (over real sockets: a far player trading away an AK-47 they never had is refused, one handed to them is let through once).
- To settle when building it: a character with no bag kept yet (new, or from before the bag) until its first save; count what it is
  dressed in (`Wearing`, `PrimaryWeapon`) as kept, or the honest player cannot drop or trade for their first 30 s.
- *How players pick and prove* (owner, 2026-12-17: "what if they dont know the username? and how will we even see what they are talking
  about do they have to take a screenshot ... i think most games do it another way"): nobody types a name or sends their own picture.
  The cheating list is the players this machine met lately, newest first, with "here now, 12 m" / "seen 4 min ago" / "hit you", the one
  in front at the top; the picture list is THUMBNAILS of the printed shirts and graffiti met lately, clicked as pictures. Opening
  REPORT takes the game's own screenshot (shown small: it goes with the report). The server keeps each report as a folder beside its
  saves (`reports/<number>/`: the screenshot, the reported picture, `report.txt`). An admin screen and TAKE DOWN come after.
- *Report a cheater* (owner, 2026-12-17: "there should be report for cheating only"; no mute, no block, no other reports). My plan, not
  the owner's: the pause menu gets REPORT A CHEATER: the players in the session by name, then what they did (moving too fast or
  flying, hitting from too far or too hard, things from nowhere, something else), sent. Works with a pad, no typing. The server
  writes it to `reports.txt` beside its saves: when, who reported whom (character and player key), where both stood, the choice,
  and the server's own warnings about that player in the last ten minutes (refused progress, things taken out of the bag, forged
  hits refused), so a report comes with evidence; an admin playing sees a line. One report per reporter per player per ten minutes.
  There is no player list, kick or ban yet: what an admin does with a report is for later.
- *Report a picture* (owner, 2026-12-17: "there should be report for illegal t shirts/graffitis and stuff where you can upload an image
  off your computer"). My plan: REPORT also offers a player's printed shirt (by the player's name: its front and back) and the graffiti
  you look at. The server keeps a copy with the report (a design is already on its disk by its id; a graffiti piece is saved as a
  PNG), so an admin sees what was reported. An admin's TAKE DOWN deletes it from the server, puts its id on a refused list (the same
  picture cannot be uploaded again: a design is named by its own content), and tells every machine to delete its own copy too (every
  machine keeps the designs it met as files, `<data>/server/designs`) and show the shirt plain, the wall bare. Important for the law,
  not only for taste: whoever runs a server holds what players upload until it is taken down.
  Reasons, in this order on screen (owner, 2026-12-17): PORNOGRAPHY, REAL GORE (photos of real hurt or dead people; the game's
  own gore is not it), DOXXING, and ILLEGAL PORNOGRAPHY at the bottom ("that factors in like beastiality and stuff too which deserves
  harsher punishment"); no catch-all (owner: "no 5"). Illegal pornography is the gravest: hidden from everyone as soon as it is
  reported until an admin has looked, listed first for admins, and a harsher punishment once there are punishments.

Tests: `BagRulesTests` (the ledger, the rules, what is left of things, the server: a far player's AK-47 from nowhere taken out and a handed one kept once, an admin's
edit, this machine's own player), `CharacterServerPlayTests` (over real sockets: an AK-47 the server never handed is taken out, one it handed is
kept).
