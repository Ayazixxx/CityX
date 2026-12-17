# What a modern PC game is expected to have (2026-12-17)

Scope: the things players, reviewers and Steam expect of any released game. Servers, accounts, economy and live operation are another note. Nothing here is game content.
"We have it" is proved by a file; "No" means several greps (code and docs) found nothing. Effort: S = days, M = 1-3 weeks, L = a month or more.
Sources: Steamworks documentation (partner.steamgames.com), Game Accessibility Guidelines basic tier (gameaccessibilityguidelines.com/basic), Xbox Accessibility Guidelines (learn.microsoft.com/gaming/accessibility/guidelines), FCC (fcc.gov/consumers/guides/accessibility-communications-video-games), Ofcom gaming guidance (ofcom.org.uk, Online Safety Act and gaming), Valve AI disclosure (Jan 2026, via PC Gamer / GamingOnLinux; check the live survey text).

## Settings

| Item | Most games? (source) | Do we have it? | Effort | When |
|---|---|---|---|---|
| Key / button rebinding | Yes; GAG basic "allow control remapping"; Xbox guideline 107 | No. `GameControls` reads fixed keys; no rebind code or save field (`Core/GameSettings.cs`) | M | before a public demo |
| Mouse / stick sensitivity, invert Y | Yes; GAG basic "control sensitivity" | No setting (only the fixed aim multiplier in `Character/Player/ThirdPersonCamera.cs`) | S | now |
| Field of view slider | Yes for 3D third/first person; GAG basic "suitable default FOV" | No slider; FOV 50 fixed by the scene builder (`ThirdPersonCamera.cs`, docs/CAMERA.md) | S | before a public demo |
| Separate volumes (music, effects, voice) | Yes; GAG basic hearing | Partly: Master + Music only (`SettingsPage.cs`, `GameSettings.cs`). No effects, no voice-chat volume | S | now |
| Display mode, resolution, frame cap, vsync | Yes | Yes: `UI/Menus/DisplaySettings.cs`, `SettingsPage.cs` (fullscreen, resolution, MaxFps) | - | done |
| Graphics presets / quality, render scale | Yes | Yes: `Core/GraphicsOptions.cs`, `HardwareDefaults.cs` (first-launch preset by card), `UI/Menus/GraphicsSettingsPanel.cs` | - | done |
| Camera shake / head bob / motion blur toggles | Yes (shake, blur) | Shake exists (`ThirdPersonCamera.AddShake`) but cannot be turned down. No motion blur in the project (so nothing to disable) | S | before a public demo |
| Brightness / gamma | Common | No | S | before release |
| Hold vs toggle (sprint, crouch, aim) | Common; Xbox guideline | No (grep found no toggle option) | S | before a public demo |
| Settings saved and remembered | Yes; GAG basic | Yes: `Core/GameSettings.cs` (settings.json) | - | done |
| UI / text scale | Yes; Steam Deck wants configurable size | No scale setting (`UiKit` fixed font sizes) | M | before release |
| Gore level / violence toggle | Common in violent games | No. Gore is always on (`Character/Combat/Gore.cs`, `Dismemberer.cs`) | S | before release |

## Accessibility

| Item | Most games? (source) | Have it? | Effort | When |
|---|---|---|---|---|
| Colour never the only signal | GAG basic | Unchecked; no colourblind option (grep "colorblind" empty). Needs an audit of HUD, rarity, damage, map | M | before release |
| Subtitles | GAG basic | Not needed for speech (NPC lines are text: `Character/Story/TutorialScript.cs`, `UI/Story`). Voice chat has no captions | - | n/a |
| Readable default text, high contrast | GAG basic; Steam Deck: 9 px min at 1280x800, 12 px advised | Unmeasured; no test of smallest text | S | before Deck / release |
| Photosensitivity: avoid flicker, offer reduce-flash | GAG basic "avoid flickering" | No setting. Title neon flicker audio/visual (`UI/Audio/TitleNeonFlicker*`), lightning, fire, muzzle flashes | S | before a public demo |
| Game speed / simpler controls / difficulty | GAG basic | Not applicable to an online action game; enemy levels exist (docs/ENEMY_LEVELS.md) | - | n/a |
| Tell players about accessibility features | GAG basic | Nothing to tell yet | S | with the features |
| Chat accessibility (US CVAA): text chat findable by blind users, voice chat to text or text to speech | FCC guide (reviewed Apr 2025); a Nov 2026 FCC proposal may change it | Text chat `UI/Hud/PlayerChat.cs` and voice `Character/Player/PlayerVoiceCapture.cs` exist; no speech to text, no text to speech | M-L | before release if sold in the US; opinion: small studios rarely have it, but it is the law as written |

## Playing and learning

| Item | Most games? | Have it? | Effort | When |
|---|---|---|---|---|
| First-time teaching | Yes; GAG "interactive tutorials" | Yes: story tutorial (docs/TUTORIAL.md, `Character/Story/TutorialScript.cs`) | - | done |
| Pause menu | Yes | Yes: `UI/Menus/PauseMenuView.cs` | - | done |
| Controller support | Yes | First pass: `Character/Player/GameControls.cs`, `UI/Menus/PadMenuSelection.cs`, docs/CONTROLLER.md | - | done |
| Controller button pictures that match the device (Xbox / PlayStation / Deck) | Steam Deck rule; common | No (docs/CONTROLLER.md "not yet") | M | before Deck / release |
| Controller text entry (chat, names) | Deck rule: on-screen keyboard API or built-in | No | M | before Deck |
| Steam Deck Verified: 30 fps at 800p, default layout covers all, launcher fully pad-navigable, no "unsupported" warnings | Valve (steamdeck/compat) | Unknown; never tried | M | before release |
| Photo mode / hide HUD | Common, streamers love it | No (grep) | S-M | later |
| Streamer needs: copyright-safe music option, hide player names | Common in multiplayer | No | S | before release |

## Safety, law, store

| Item | Most games? (source) | Have it? | Effort | When |
|---|---|---|---|---|
| Mute / block / report a player (text + voice) | Yes; Ofcom guidance (law-firm summaries list report, block, mute); Valve says UK-available games with chat must comply | No. Planned only (docs/VOICE.md line 24, GAME_DESIGN "Social") | M | before any public demo with strangers |
| Text chat filter (profanity) with toggle | Common | No | S-M | before strangers |
| Steam content survey (violence, mature, AI) | Mandatory before review (Steamworks contentsurvey) | Not yet done; AI answer drafted in docs/GAME_DESIGN.md line 673 | S | with the store page |
| Generative AI disclosure | Mandatory yes/no (Jan 2026 narrowed to content players see) | Draft wording exists (GAME_DESIGN 673); models from an image to 3D tool count | S | with the store page |
| Age rating | Steam uses the survey; some regions (Germany, Indonesia) rate via Valve | Nothing needed until the survey | S | with the store page |
| Steam integration (App ID, Steamworks SDK) | Yes | No (grep Steamworks empty) | M | before release |
| Achievements | Expected on Steam; not required | No | S-M | before release |
| Steam Cloud saves | Common; Auto-Cloud needs only file paths (Steamworks cloud) | No. Saves are local JSON: `Core/CharacterFile.cs`, `GameSettings.cs`, `DataFolder.cs` | S | before release |
| Rich presence, invites, join friend | Expected for friend play | No. Join is by address (`Net/HostAddresses.cs`, docs/PLAYING_ONLINE.md) | M | before release |
| Steam Playtest / demo / Next Fest | Typical route for a small game | Planned (GAME_DESIGN roadmap lines 688-700) | S each | per roadmap |
| Installer / app identity: product name, company, version | Yes | ProjectSettings still say company "Unity Technologies" and product "com.unity.template.urp-blank" (`CityX/ProjectSettings/ProjectSettings.asset`); icon is the owner's. Memory notes say window title is still Unity's | S | now |
| Credits and third-party licences (FishNet, Mixamo, Meshy, fonts, sounds) | Required by most licences | No credits screen or licence file found (grep) | S | before a public demo |
| EULA / privacy policy link | Needed if data or voice is processed; Steam page asks for a privacy policy URL when online features exist | No | S | before release |

## Quality, data, process

| Item | Most games? | Have it? | Effort | When |
|---|---|---|---|---|
| Crash reports / error log players can send | Yes (Unity Cloud Diagnostics, Sentry, Backtrace; Unity docs: consent flow is the developer's job) | No crash reporter. Unity writes Player.log by default; no in-game "open log folder" / bug report button | S-M | before a public demo |
| Player feedback button | Common | No | S | before a public demo |
| Analytics with consent | Common; GDPR needs opt-in | None, and none needed yet. If added: opt-in, off by default | S-M | optional |
| Save safety: atomic write and backup | Yes | Yes: `Core/CharacterFile.cs` (temp file + File.Replace with a "before" copy), `DesignStore.cs` | - | done |
| Settings: autosave on quit | Yes | Yes: `Character/Player/CharacterIdentity.cs` (OnApplicationQuit) | - | done |
| Localisation readiness | Common: all strings in tables | No; strings are inline in code (grep: no string tables) | L (retrofit grows with every screen) | decide before release; opinion: English-only is fine for a first release |
| Automated builds | Common | Partly: tests via `tools/unity_tests.ps1`; build scripts `View/Editor/ShareBuild.cs`, `PerfBuild.cs`; no CI | M | later |
| Backups of the project | Basic hygiene | Git; Builds folder zips | - | done |
| Frame-rate and weak-PC work | Expected | Yes: docs/PERFORMANCE.md, PERFORMANCE_WEAK_PC.md, `HardwareDefaults.cs` | - | done (another helper) |
| Dev console / debugging tools | Common | Yes: `UI/DevConsole/` | - | done |

## What most solo games lack that this one has
Atomic saves with a fallback copy, a hardware-based first-launch quality preset, a tested controller layer, an interactive tutorial, a dev console, voice chat with push-to-talk and device choice, headless tests, a bot for playtests.
