# Controls and sound settings

Owner, 2026-12-17: "sure do all that and the settings players expect" (from the list in docs/research/MODERN_GAME_STANDARDS_2026_12_17.md).

Settings > **CONTROLS & SOUND**, on the title screen and in the pause menu alike (`PlaySettingsPanel`; its rows are `PlayMenu.Rows`), works as the
graphics page does: each row steps with its arrows, takes effect at once and is saved (`GameSettingsData.Play`, a `PlayOptions`). Both pages are
`SteppedSettingsPanel`s, built by `SettingsPanelBuilder`.

| Row | Choices | What it changes |
|---|---|---|
| Mouse sensitivity | 25% to 400% | How far the view turns for a move of the mouse; aiming stays 0.6 of it |
| Stick sensitivity | 25% to 400% | The same for a controller's right stick |
| Invert look | off, on | Up and down, mouse and stick alike |
| Effects volume | off to 100% | Everything but music and voices |
| Voice volume | off to 100% | Other players talking |
| Camera shake | off to 100% | The picture's shake from hits and explosions. Recoil stays: it is where the gun points |

At 100% all of it is exactly the game as it was.

**How the sound is split.** There is no mixer: some eighty places make a sound, nearly all of them effects. So the listener's own volume is master x
effects, and the few sources of music (the opening's `MusicSource`, `LiftMusicPlayer`) and of voices (`VoicePlayback`) are told to pass it by
(`GameVolumes.Apart`) and follow `GameVolumes.Music` or `GameVolumes.Voices`. New music or speech must do the same, or the effects' row turns it down.

Not here yet: choosing one's own keys.
