# Reports (2026-12-17)

Owner, 2026-12-17: a report for **cheating** and for **pictures** only (no mute, no block, no other reports): "there should be report for
illegal t shirts/graffitis and stuff where you can upload an image off your computer"; reasons "illegal pornography ... deserves harsher
punishment", "Real gore is fine", "Doxxing", "no 5", "illegal pornography at the bottom"; "include a part where you can explain"; and no typed
names or home-made screenshots: "what if they dont know the username? ... i think most games do it another way".

## How it plays

Pause menu (in a shared world; greyed alone) > **REPORT**:

1. **WHAT**: A PLAYER CHEATING, or A PICTURE: A SHIRT OR GRAFFITI.
2. **WHO** / **WHICH PICTURE**: the players met in the last 20 minutes (`ThingsMet`, kept once a second by `ReportWitness` on the pause
   menu: other players within sight, the printed shirts they wear, graffiti within 40 m), whoever was in the middle of the screen first
   (IN FRONT OF YOU), then those here now, nearest first, then the most lately seen; at most 8. Pictures are listed as the pictures
   themselves, BLURRED (owner, 2026-12-17: "if what they are reporting truly is traumatizing then why should we have them stare at it":
   shrunk to 6 pixels and smoothed, its colours only), captioned "shirt worn by ..." / "graffiti"; on WHY an eye shows it clearly and the
   eye struck through blurs it again ("eye and eye with strike through it").
3. **WHY**: cheating: moving too fast or flying, hitting from too far or too hard, things from nowhere, something else. Pictures, in the
   owner's order: PORNOGRAPHY, REAL GORE, DOXXING, ILLEGAL PORNOGRAPHY. An optional explanation (500 letters), and the game camera's picture
   taken as REPORT opened, shown small ("sent with it"). SEND.
4. The server's answer: sent, already reported in the last ten minutes, no longer there, or no answer (10 s).
   Once sent (or already reported), a reported picture is hidden on the reporter's screen for the session (`Core.HiddenPictures`: the
   shirt shows plain, the graffiti is not drawn) and not listed again; everybody else still sees it until it is taken down.

Escape steps back a page; in the text box it only puts the box away.

## What the server keeps

`ReportNetwork` (on the city streamer, beside `DesignNetwork`): a client sends what was picked (`ReportMessage`: the body's object id, the
design id or graffiti number, the reason, the words, the screenshot as a JPEG of at most 12 KB, one message). The server names everyone
itself (the character each connection plays, else the body's name and connection), takes the picture from its own store (a design's front
and back, a graffiti piece decoded to PNG), names who put it up (the first to upload the design, the last to paint the piece, as it saw
them: `ReportNetwork.PutUp`), and writes a folder under `<data>/server/reports/` (`Core.ReportBook`): `report.txt`, `screenshot.jpg`,
the picture's PNGs. Illegal pornography's folders start `!URGENT` so they are listed first. One report of the same player or picture per
reporter per ten minutes.

## Not built yet

- Illegal pornography hidden from everyone as soon as it is reported, until an admin has looked (planned: docs/SERVER_SAVING.md, step 4).
- An admin screen for the reports and TAKE DOWN (delete the picture on the server and on every machine, refuse it again).
- The server's own warnings about the reported player (refused hits, things taken out of the bag) copied into the report.
- Kick and ban.

Tests: `ReportTests` (EditMode: the owner's reasons and order, the gravest, the words, the ten minutes, the folders, what was met and in
which order), `NetworkedPlayerStateSyncPlayTests` (two real players: a cheating report through the pages to the server's folder, and again
too soon; a graffiti reported as illegal pornography kept first with its picture). Pictures: `ReportPanelCapture` (-Graphics).
