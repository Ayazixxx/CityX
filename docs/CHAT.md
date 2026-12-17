# Text chat

Owner, 2026-11-01: text chat is proximity too, maybe a `/g` for global chat "we will figure it out later"; chat and names are uncensored, no forced filter.

Enter opens the line (`PlayerChat`); what is typed stands over the player's head for six seconds (`SpeechBubble`, broken into lines of 32), on their own
screen and, since 2026-12-17, on the screen of every player within the voice's reach (`NetworkedChat`; it goes from the server only to the players that
near). The `/` commands it knows (dances, push-ups, hood, sleep, claim) are done, not said.

The server passes on at most 120 letters in one line, with control characters taken out, and five messages at once then one every two seconds from one
player. It is shown as typed, never as markup.

Not here yet: a list of what was said, `/g`, and what strangers on a public server need first (mute, block, report: docs/GAME_DESIGN.md, "Social").
