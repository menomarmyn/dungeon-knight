# Dungeon Knight: Rise of the Slime King

A mobile 2D action platformer made in **Unity 6.6 (6000.6.4f1)**. A tiny knight with a blaster runs and jumps through a pixel dungeon, shoots slimes and bats, collects energy crystals to open portals, and defeats the Slime King.

Game Development Fundamentals · weeks 9–13 project (grown from the midterm), finished as the final team project of **Chivaiba Studio**.

## Team (final project)
| Who | Part | Owns |
|---|---|---|
| Kazhmukan Tamerlan (captain) | Enemies + AI | `ShieldbearerEnemy.cs`, `ShieldbearerStats.cs`, `Boss.cs`, `BossStats.cs`, `SlimeKing.asset`, `Assets/Team/Tamerlan/` |
| Abris Dias | Levels + balance | `LevelLoader.cs`, `LevelPalette.cs`, `LevelData.cs`, `Level_*.asset`, `LevelCatalog.asset`, `Items.asset`, `Docs/Balance.md` |
| Seilbekov Omar | Sound + UI + languages | `Loc.cs`, `LocText.cs`, `strings.csv`, `HUD.cs`, `MenuButtons.cs`, `PauseMenu.cs`, `ExitPortal.cs`, `VolumeSlider.cs`, `SaveData.cs`, scenes MainMenu / Game / Win, HUD prefab, `MidtermBuilder.cs`, README |
| Sabina Mustafina | Player + controls | `Player2D.cs`, `PlayerStats.cs`, `Player.asset`, `CameraFollow2D.cs`, `GameControls.inputactions`, `Health.cs`, `Shooter.cs`, Player prefab, `Assets/Team/Sabina/` |

Weeks 8–13 (3 levels, Slime / Bat / Goblin Archer, Slime King, saves, mixer, Juice) were done before the final and are not anyone's final part.

## Platform
- iOS / Android, **landscape**
- UI tested in Device Simulator: 16:9 phone, 19.5:9 notch phone, 4:3 tablet

## Controls
| On screen | Keyboard (debug) | Action |
|---|---|---|
| Joystick (bottom-left) | A / D, arrows | Run |
| Green button (bottom-right) | Space / W | Jump (hold = higher); against a wall — wall jump |
| `>>` button (bottom-right) | Shift | Dash (cooldown shown on the button) |
| Red button (bottom-right) | X / J | Fire (hold = auto-fire) |
| II (top-right) | Esc / P | Pause: Resume · Restart · FX: ON/OFF · Menu · ⚙ (Music / SFX volume) |

## Screens
Main Menu (level select · Settings: language, music, SFX, privacy) → Level 1 → Level 2 → Level 3 → Level 4 → Boss → Win, plus the Pause menu and the death screen (`+1 LIFE (AD)` / `RETRY`).
All canvases: Canvas Scaler *Scale With Screen Size*, 1920 × 1080, Match = 1; HUD and buttons inside a `SafeArea` panel.

## How to open
1. Open the folder in Unity Hub with Unity 6000.6.4f1.
2. Open `Assets/Scenes/Midterm/MainMenu.unity` and press Play.

> Final project rule: **do not run Midterm → Build Everything.** It regenerates every prefab and scene and would wipe the team's manual changes (Shieldbearer, DASH button, translations). New assets go to `Assets/Team/<Name>/`.

## Project layout
- `Assets/Script` — game logic (player, enemies, boss, HUD, pause, score)
- `Assets/Midterm/Art`, `Audio`, `Fonts` — original pixel art, chiptune sounds, Press Start 2P font (OFL)
- `Assets/Midterm/Levels` — level layouts as text maps
- `Assets/Midterm/Editor/MidtermBuilder.cs` — editor tool that builds the scenes
- `GDD/Dungeon_Knight_GDD.pdf` — game design document

## Data and saves (week 11)
- **Balance in data assets** (`Assets/Midterm/Data`): `Player.asset`, `Slime.asset`, `Bat.asset`, `GoblinArcher.asset`, `SlimeKing.asset`, `Items.asset`, `Bullet/Arrow/Orb/Fireball.asset`. Scripts contain no balance numbers — change a value in the Inspector and the game changes.
- **Levels from data:** `Level_01/02/03.asset` (`LevelData`: title, map, crystals to open the portal, time limit, music, signs). One scene `Game` + `LevelLoader` builds any of them. Order: `Assets/Midterm/Resources/LevelCatalog.asset`.
- **Save:** `save.json` in `Application.persistentDataPath` (JsonUtility): unlocked and completed levels, best score, music and SFX volume. Missing or broken file → defaults, no crash. Saved after a level, when Settings closes and in `OnApplicationPause(true)`.
- **Menu:** level select with locked levels, best score, Settings → RESET PROGRESS with a confirm window.
- Windows: `save.json` is in `%USERPROFILE%\AppData\LocalLow\Student\Dungeon Knight\`.

## Sound (week 12)
- **AudioMixer** `Assets/Midterm/Resources/GameMix.mixer`: Master → Music (exposed `MusicVol`) → Tracks; Master → SFX (exposed `SFXVol`); Master → UI. Snapshots **Normal** and **Paused** (Tracks −6 dB + Lowpass Simple 800 Hz).
- **Music:** menu, level and boss tracks. One `MusicManager` (DontDestroyOnLoad) crossfades between them in 1 s; the same track keeps playing after Restart or Level 1 → Level 2.
- **Settings** in the main menu: Music and SFX sliders in dB (`Log10(v) × 20`), saved with PlayerPrefs, applied at launch.
- **Variation:** random pitch 0.92–1.08 on every repeated effect; hit, shoot, hurt and enemy death have 2–3 versions.

### Sound events
| Event | Clip | Group |
|---|---|---|
| Jump | `sfx_jump` | SFX |
| Shoot | `sfx_shoot`, `_2`, `_3` | SFX |
| Hit an enemy | `sfx_hit`, `_2`, `_3` | SFX |
| Pickup (crystal / heart) | `sfx_pickup`, `sfx_heal` | SFX |
| Player hurt | `sfx_hurt`, `_2` | SFX |
| Enemy wind-up: slime / bat / archer / boss | `sfx_windup_slime`, `sfx_windup_bat`, `sfx_windup_archer`, `sfx_windup_boss` | SFX |
| Falling rock warning (0.5 s before) | `sfx_rumble` | SFX |
| Boss fire rain warning | `sfx_warning` | SFX |
| Enemy death | `sfx_enemy_die`, `_2` | SFX |
| Lose (player dies) | `sfx_lose` | SFX |
| Win | `sfx_win` | SFX |
| Portal open / locked | `sfx_portal`, `sfx_locked` | SFX |
| Button click | `sfx_click` | UI |
| Menu / level / boss music | `music_menu`, `music_level`, `music_boss` | Music → Tracks |

### Sound sources and licenses
| Files | Source | License |
|---|---|---|
| All `sfx_*.wav` (27 files) in `Assets/Midterm/Audio` | Original, generated by a Python script (numpy/scipy chiptune synthesis) made for this project with AI help (Claude). Week 12 added the wind-ups, rumble, lose and the `_2`/`_3` versions. | Own work, no third-party material |
| `music_menu.wav`, `music_level.wav`, `music_boss.wav` | Original chiptune loops, generated by the same kind of script for this project | Own work, no third-party material |

No sounds from Freesound, Kenney or other websites are used.

## Juice pass (week 13)
- **One entry point** `Juice` (static, `Assets/Script/Juice`): `Juice.Burst(prefab, pos)`, `Juice.Shake(duration, strength)`, `Juice.Stop(seconds)`. All numbers and particle prefabs are in `Assets/Midterm/Resources/Juice.asset` (created once by the builder, then edited in the Inspector).
- **Particles on 6 events** (one burst each, max 50 particles, Stop Action = Destroy):

| Event | Prefab | Extra |
|---|---|---|
| Bullet hits an enemy | `FX_HitSparks` (additive) | white hit flash (Shader Graph) |
| Enemy dies | `FX_EnemyDeath` | screen shake + hit stop 0.05 s |
| Player hurt | `FX_PlayerHurt` (red) | screen shake + hit stop 0.06 s |
| Crystal / heart picked up | `FX_Pickup` (additive) | — |
| Landing after a fast fall | `FX_LandDust` | — |
| Portal opens / player enters it | `FX_PortalOpen` (additive) | — |
| Boss hit / roar / death | `FX_EnemyDeath` on death | shake on every hit, roar and death |

- **Shader Graph:** `Assets/Midterm/Shaders/HitFlash.shadergraph` (Sprite Unlit): `Lerp(sprite colour, white, _FlashAmount)`. Material `HitFlash.mat` on slimes, bats, archers and the boss. `HitFlash.cs` sets `_FlashAmount` 1 → 0 with a `MaterialPropertyBlock` (no new material per hit).
- **Hit stop:** `Time.timeScale = 0`, wait with `WaitForSecondsRealtime`, then time is always restored (also when the scene unloads). If the game is paused during the freeze it stays paused.
- **Post-processing (URP Volume):** one Global Volume per scene with `Assets/Midterm/Data/PostFX.asset`: Bloom (threshold 0.9, intensity 0.6), Color Adjustments (contrast +15, saturation +10, warm filter), Vignette (0.25). Camera: Post Processing on.
- **Before / after:** Pause → **FX: ON / OFF** turns off particles, flash, shake, hit stop and the Volume at once — for the comparison video.
- **Performance:** FPS counter in the HUD (top left), `Application.targetFrameRate = 60`.

Other assets and licenses: see `README.txt`. AI use: see `AI_LOG.txt`.

## Languages: kk / ru / en (final project — Seilbekov Omar)
- **All texts in one file:** `Assets/Midterm/Resources/strings.csv` with columns `key,en,ru,kk`. The key is the English text, so level titles and signs from `LevelData` work without extra keys. Opened in Excel / Google Sheets → edit → save as CSV (UTF-8).
- **`Loc`** (`Assets/Script/Release/Loc.cs`): reads the CSV once (`Resources.Load<TextAsset>`), `Loc.T(key)` / `Loc.Get(key)` returns the text in the current language, `Loc.F(key, args)` for texts with numbers (`SCORE {0}`). Missing key or empty cell → the key itself is shown, so the game never breaks and a gap is visible at once.
- **`LocText`** on every static TextMeshPro label: sets the text in `OnEnable` and again on `Loc.Changed`, so the whole screen switches instantly without reloading the scene. Texts built in code (score, timer, level buttons, portal messages, signs) are translated by their scripts and also listen to `Loc.Changed`.
- **Language choice:** EN / RU / KZ buttons in Settings (main menu and pause). Saved in PlayerPrefs (`lang`), survives a restart. First launch: system language (Kazakh is detected from the culture `kk-*`, because Unity's `SystemLanguage` has no Kazakh).
- **Level select from the catalog:** `MenuButtons` creates one button per `LevelCatalog.levels` entry when the window opens (template button + `Instantiate` into a `VerticalLayoutGroup`), with a lock for closed levels. A new level in the catalog appears in the menu by itself.
- **Font:** Press Start 2P has no Cyrillic, so `PixelifyKZ SDF` is its fallback font: Pixelify Sans with Ә Ғ Қ Ң Ө Ұ Ү Һ І (and О П Ш Щ) drawn to match. Long ru/kk labels: one line + TMP Auto Size.

### Font licenses
| Font | Source | License |
|---|---|---|
| Press Start 2P (`Assets/Midterm/Fonts/PressStart2P.ttf`) | The Press Start 2P Project Authors (CodeMan38), Google Fonts | SIL Open Font License 1.1 (`PressStart2P_OFL.txt`) |
| PixelifyKZ (`Assets/Midterm/Fonts/PixelifyKZ.ttf`) | The Pixelify Sans Project Authors (github.com/eifetx/Pixelify-Sans) — modified for this project (Kazakh letters added), renamed PixelifyKZ | SIL Open Font License 1.1 (`PixelifySans_OFL.txt`) |

### Translations
Russian and Kazakh texts: first draft with AI help, then checked by Omar Seilbekov (ru) and _(native kk speaker — name)_ (kk).

## Enemies + AI (final project — Kazhmukan Tamerlan)
- **Skeleton Shieldbearer** (`Assets/Script/ShieldbearerEnemy.cs`, map letter `h`): Patrol → Guard → Advance → WindUp → Swing → Recover. Bullets into the raised shield from the front only clang; hit him from behind (he turns after 0.7 s) or during the wind-up / recover window. All numbers: `Assets/Team/Tamerlan/Shieldbearer.asset`. State diagram: `Docs/Tamerlan/Shieldbearer_states.png`.
- **Boss** (`Assets/Script/Boss.cs`): visible phase-2 transition at 50 % HP (roar, shake, 1.5 s blink and invulnerability, red tint) and a new phase-2 attack — summon slimes after a 0.9 s warning, max 3 alive. New numbers in `SlimeKing.asset`. Loop diagram: `Docs/Tamerlan/Boss_loop.png`.

### Shieldbearer assets
| Files | Source | License |
|---|---|---|
| `Assets/Team/Tamerlan/Shieldbearer.png` (4 frames, 22×22) | Original pixel art drawn for this project with AI help (Claude), game palette | Own work, no third-party material |
| `Assets/Team/Tamerlan/shield_clang.wav`, `swing.wav` | Original, synthesized by a Python script (numpy) made for this project with AI help (Claude) | Own work, no third-party material |

## Script map
How the game is put together — who calls whom. Arrows mean "calls / reads".

```
MainMenu scene                      Game scene (one scene for every level)                 Win scene
 MenuButtons ──► LevelCatalog        LevelLoader ──► GameSession.Current (LevelData)         MenuButtons (score, best)
   │  level buttons from catalog       │  builds the map: letter → prefab (LevelPalette)
   └─► GameSession.StartLevel(i)       ├─► Player2D ──► Shooter ──► Pool ──► Bullet
                                       │     │  Health ──► DeathScreen ──► Ads (rewarded)
                                       ├─► Enemy (base) ◄── SlimeEnemy · BatEnemy · GoblinArcher
                                       │                     ShieldbearerEnemy · Boss
                                       ├─► Crystal / HeartPickup (Pickup) ──► GameScore, HUD
                                       └─► ExitPortal ──► GameSession.CompleteLevel()
                                                            ├─► SaveSystem (save.json)
                                                            └─► Ads.BetweenLevels ──► SceneFader ──► next level / Win
Everywhere: Loc + LocText (texts), GameAudio / MusicManager (sound), Juice (particles, shake, hit stop), Pool (bullets, FX)
```

| Area | Scripts | What they do |
|---|---|---|
| Flow | `GameSession`, `SceneFader`, `LevelLoader`, `LevelCatalog`, `LevelData`, `LevelPalette` | Which level is playing, what comes next; one Game scene builds any level from its text map |
| Player | `Player2D`, `PlayerStats`, `Health`, `Shooter`, `CameraFollow2D`, `DashButtonCooldown` | Run, jump, coyote time, dash, wall slide / jump, shooting, HP and invincibility, look-ahead camera |
| Enemies | `Enemy` (base: HP, sight, wind-up), `SlimeEnemy`, `BatEnemy`, `GoblinArcher`, `ShieldbearerEnemy`, `Boss`, `*Stats` | Each enemy is an FSM; all numbers in ScriptableObject assets |
| Projectiles | `Projectile` (base), `Bullet`, `EnemyProjectile`, `Pool` | Bullets, arrows, boss orbs and fireballs, taken from and returned to an object pool |
| Level objects | `Pickup`, `Crystal`, `HeartPickup`, `ExitPortal`, `Hazard`, `Rock`, `Spikes`, `Spawner`, `MovingPlatform` | Things on the map |
| UI | `HUD`, `MenuButtons`, `PauseMenu`, `DeathScreen`, `VolumeSlider`, `LanguageButtons`, `PrivacyButtons`, `SafeArea`, `PressFeedback` | Hearts, crystals, timer, boss bar (pulses in phase 2), menus, Settings |
| Languages | `Loc`, `LocText`, `strings.csv` | kk / ru / en for every text |
| Saves | `SaveSystem`, `SaveData`, `GameScore` | save.json: unlocked levels, best score, volumes |
| Sound | `GameAudio`, `MusicManager`, `AudioPrefs` | SFX with random pitch, crossfading music, mixer volumes |
| Juice | `Juice`, `JuiceSettings`, `HitFlash`, `HitStop`, `JuiceSwitch`, `JuiceVolume`, `FpsCounter` | Particles, screen shake, hit stop, post-processing, FPS counter |
| Release | `Ads`, `PrivacyButtons`, `Pool`, `ReleaseTools` (editor) | AdMob / web test ads with consent, privacy policy, Android and WebGL builds |

