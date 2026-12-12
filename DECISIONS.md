# DECISIONS.md — Dungeon Knight

Decision log: what I asked the AI agent (Claude), what it got wrong, what I changed and why.
3–5 lines per week.

## Week 10 — Three enemy types (FSM, sight, fair attacks)

2026-11-11  Asked the agent for three enemies with different state machines: Slime = Patroller (Patrol → Chase → WindUp → Lunge → Cooldown), Goblin Archer = Shooter (Watch → Aim → Shoot → Cooldown), Bat = Charger (Patrol → WindUp → Dash → Recover). Old Slime/Bat only walked between two points.
2026-11-11  Sight check is shared in the base class Enemy: distance, then angle of the view cone, then Physics2D.Raycast to the player on the Ground layer, so walls block it. The player is found once and cached (no GameObject.Find every frame).
2026-11-11  Fairness rules: every attack has a wind-up with a red flash, a "!" icon and a sound (Slime 0.45 s, Archer 0.6 s, Bat 0.7 s), a cooldown after it, and no attack starts while the enemy is off-screen (OnScreen check).
2026-11-11  Archer aim line follows the player and freezes for the last 0.2 s, so the player can step out of the line. Bat locks its dash direction at the end of the wind-up for the same reason.
2026-11-11  Level 2 end = arena with all three types together (slime on the ground, bat in the air, archer on the ledge). One archer added near the end of Level 1 with the sign "RED LINE = ARROW!".

2026-11-11  Changed after playtest: GoblinArcher.cooldown 1.6 -> 2.0 (arrows too often), BatEnemy.windUp 0.7 -> 0.6 (bat too easy)
## Week 12 — Sound pass (mixer, music, saved volume)

2026-11-24  Before the sound pass the Midterm folder (art, audio, builder) was found inside Assets/_ToDelete by accident, so Midterm → Build Everything could not find the files. Moved it back to Assets/Midterm (in Unity, so the GUIDs stayed) before changing anything.
2026-11-24  Asked the agent for a sound layer. Kept one static entry point GameAudio.Play(clip) so old scripts did not change; inside it a pool of 8 AudioSources (made once per scene, Output = SFX) instead of a new AudioSource per shot. Random pitch 0.92–1.08 and 2–3 versions of hit / shoot / hurt / enemy death, never the same clip twice in a row.
2026-11-24  Every enemy got its own wind-up sound at the start of the wind-up (slime, bat, archer, boss fan attack), and the falling rocks now rumble 0.5 s before they drop. Boss wind-up wait 0.35 s -> 0.45 s so the sound is heard before the orbs fly.
2026-11-24  Volume: Log10(v) × 20 with slider min 0.0001 (0.5 -> −6 dB), PlayerPrefs, applied once at launch in MusicManager.Start. Test: Music set to −13 dB, Play mode stopped and started again -> still −13 dB.
2026-11-24  Unity showed "same field name is serialized multiple times: Boss player" — Boss and its base class Enemy both had a private field player. Renamed the Boss field to hero. The first Settings window wrapped "MUSIC" to two lines and "-13 dB" did not fit: label 48 -> 40 px, value 48 -> 34 px.

## Week 11 — Data and saves (done late, after week 12)

2026-11-25  Asked the agent to move all balance numbers into ScriptableObjects. It made one asset per enemy type (Slime, Bat, GoblinArcher, SlimeKing), plus Player, Items and one ProjectileStats per projectile. Scripts now only read stats.xxx; the starting values were copied from the old field defaults so the game plays the same.
2026-11-25  The builder overwrote everything on each Build Everything. Changed it so data assets are created only if missing and never overwritten, otherwise my Inspector edits would be lost on the next build.
2026-11-25  Three scenes Level1/2/3 were replaced by one scene Game + LevelLoader that builds any LevelData at runtime (map, crystals to open the portal, time limit, music). Old text maps were imported into Level_01/02/03.asset once.
2026-11-25  Save: JsonUtility to save.json in persistentDataPath (no BinaryFormatter). Unlocked levels are a List<int>, because JsonUtility skips Dictionary. Broken or missing file -> try/catch -> new SaveData() defaults; the broken file is copied to save.json.broken. Writing goes through a .tmp file so a half-written save cannot replace a good one.
2026-11-25  Volume moved from PlayerPrefs into save.json (assignment 12 asks for "last week's save system"). Saves happen after a level, when Settings closes, and in OnApplicationPause(true) on the MusicManager, which lives in every scene.

## Week 13 — Juice pass (particles, hit flash, post-processing, hit stop)

2026-11-25  Asked the agent for a juice layer with one entry point: Juice.Burst / Juice.Shake / Juice.Stop, all strengths and the 6 particle prefabs in one asset (Resources/Juice.asset), so tuning happens in the Inspector, not in code. Juice.On switches everything off at once for the before/after video.
2026-11-25  Hit stop only on enemy death (0.05 s) and player hurt (0.06 s), not on every boss hit: I shoot the boss very often, and freezing on every bullet would feel laggy. The boss gets a small shake per hit instead. Hit stop waits with WaitForSecondsRealtime and always restores timeScale (to 0 if the pause opened during the freeze).
2026-11-25  Made the HitFlash Shader Graph myself (Sprite Unlit: Lerp(texture, white, _FlashAmount)). My first version had a Vertex Color node in B instead of a white Color node — replaced it, otherwise the flash would be red during the enemy wind-up tint. HitFlash.cs uses a MaterialPropertyBlock, so no new material is created per hit.
2026-11-25  Readability: particles max 50 per burst and short (0.25–0.9 s), Bloom threshold 0.9 so only bright sparks glow, Vignette only 0.25 so the HUD corners stay readable. Playtest in Play mode: FPS counter showed 61–165 FPS with FX ON.
2026-11-25  UI changes after my playtest: the FPS label covered the crystal counter -> moved lower; the FX ON/OFF button at the bottom of the HUD was in the way and its shadow text did not update -> moved into the pause menu ("FX: ON / OFF"). Asked for a gear button next to PAUSED that opens Music / SFX volume during a level.

## Final project — Chivaiba Studio (Weeks 14–15)

Team: Kazhmukan Tamerlan (captain), Abris Dias, Seilbekov Omar, Sabina Mustafina.
Each member writes 3–5 lines in their own section: what you asked the AI, what it got wrong, what you changed and why.
Date format: YYYY-MM-DD.

### Kazhmukan Tamerlan — Enemies + AI (Skeleton Shieldbearer, boss phase transition, slime summon)

2026-12-09  Shieldbearer is an Enemy subclass with its own state machine (Patrol → Guard → Advance → WindUp → Swing → Recover), all numbers in Shieldbearer.asset (ShieldbearerStats : EnemyStats). The shield is up in Patrol / Guard / Advance and blocks a bullet when the player stands in front ((player.x − enemy.x) · facing > 0) — only the hero shoots, so the player's side is the bullet's side. Diagram: Docs/Tamerlan/Shieldbearer_states.png.
2026-12-09  If he turned to the player instantly in Guard / Advance, he could never be hit from behind and the shield would make him unkillable. So turning is delayed by turnTime 0.7 s: jump over him and you have 0.7 s for back shots. Front windows are WindUp 0.6 s (red blink + "!") and Recover 1 s with the shield down; windUp = 0 would be an unfair hit with no warning.
2026-12-10  Letter h in LevelLoader uses the same platform-edge patrol as s. The new LevelPalette field is placed after rockWarnClip, away from the lines Omar's rebuilt palette changed, so both branches merged without conflicts. The prefab is a copy of the slime: its Animator had to be removed, otherwise it kept drawing the slime over my sprite; sprite pivot moved down so the feet stand on the floor.
2026-12-10  After Omar's prefab rebuild my prefab still pointed to the old fileID of Poof, so the death cloud silently disappeared. Found it by comparing fileIDs and fixed it in a separate commit. Also fixed red "Destroy may not be called from edit mode" errors from Pool when leaving Play Mode (destroy only while Application.isPlaying) and told Omar.
2026-12-11  Boss: the phase-2 switch was invisible. Now at 50 % HP he stops the current attack (fire-rain "!" columns are removed), roars, shakes the screen, blinks and is invulnerable for 1.5 s, then stays red (phase2Tint). New phase-2 step SummonAttack: red columns at the arena edges for 0.9 s, then 2 slimes; summonMaxAlive = 3 so the arena never fills up; summoned slimes vanish with the boss and give no score. Diagram: Docs/Tamerlan/Boss_loop.png.
2026-12-11  The camera shook in all directions at the start of every level in the Editor and stopped after the first hit. Turning the look-ahead off did not help, so it was not Sabina's camera: Enter Play Mode Options has domain reload off, so CameraShake's static 'until' survived from the previous Play while Time.time restarted at 0. Added a reset with [RuntimeInitializeOnLoadMethod(SubsystemRegistration)]. Phone builds were never affected (fresh start every launch).

### Abris Dias — Levels + balance (Level_03, Level_04, balance table, playtest)

2026-12-09  Asked Claude to draw Level_03 / Level_04. Its first version put the archer ledges at y = 5, 4 tiles above the floor. Jump height is only 15² / (2 · 9.81 · 3) ≈ 3.8 tiles, so nobody could stand there. Moved every ledge to at most 3 tiles above the floor.
2026-12-09  Checked all crystals with a small reachability script (jump ≤ 3 up, ≤ 5 across). Tested it first on the old Level_01 / Level_02: it rejected a floating crystal in Level_01 that you take mid-jump, so I let items count up to 4 tiles above a standing spot (player height). After that both old levels pass.
2026-12-09  The script also found a one-tile hole between the last pillar and the floor in Level_04 — the hero could fall in by accident. Closed it (pit 53–70 → 53–67).
2026-12-09  Renamed Level_03 to Level_Boss together with its .meta file so the GUID stayed and LevelCatalog still points to the boss. New levels got new GUIDs; catalog order is now L1, L2, L3, L4, Boss.
2026-12-09  Shieldbearer `h` is not merged yet, so the 3 shieldbearer places per level are slimes `s` for now (cells listed in Docs/Balance.md).
2026-12-11  After Tamerlan's `h` was merged, replaced the 6 placeholder `s` with `h` (3 in Level_03, 3 in Level_04). Checked in Unity that LevelLoader builds 3 ShieldbearerEnemy per level with a patrol route along the platform edges, and rendered every map to Docs/levels/*.png. My first check script failed on every level, even Level_01: MusicManager.Play at the end of Build has no music object outside Play mode — the maps were fine, so I switched the level music off only for the check.
2026-12-12  Playtest: two testers (6 and 13 years old) and I played L1 to boss on three phones with screen recording. Claude read the HUD timer and the deaths frame by frame. Its first reading from frames 4 s apart put the Level_04 death on the upper walkway; closer frames showed the hero missed the platform and died on the spikes below, so the table was corrected.

### Seilbekov Omar — Sound + UI + languages (kk / ru / en, language setting, level select from catalog)

2026-12-09  Asked Claude for kk / ru / en. It suggested the Localization package; I chose a small Loc table in code (key = English text) + LocText, because MidtermBuilder regenerates the scenes and a code table cannot get out of sync with them. Language buttons in both Settings windows, saved in PlayerPrefs.
2026-12-09  PressStart2P has no Cyrillic, so the first Kazakh build showed boxes. Added a fallback font (Pixelify Sans with Ә Ғ Қ Ң Ө Ұ Ү Һ І, plus О П Ш Щ drawn in) and checked every screen in KZ.
2026-12-09  Russian/Kazakh labels were longer and wrapped to two lines; buttons are now one line with auto-size, and the fallback face is scaled 1.3 so the letters match PressStart2P in height.
2026-12-09  Claude's first object pool called SetActive(false) on the prefab asset itself, which changes the asset on disk in the Editor — caught it and switched to Instantiate + SetActive(false) on the copy. Details of ads / pooling / Android are in the Release Sprint section below.
2026-12-10  Moved the translations from a C# dictionary to Resources/strings.csv (key,en,ru,kk) so the team can edit texts in a spreadsheet without touching code; added Dias's Level 3 / 4 titles and signs.
2026-12-10  Level select: the builder made a fixed 3 buttons, the catalog now has 5 levels. Buttons are now created from LevelCatalog when the window opens. First try showed "LEVEL 1 - THE CRYPT" on every button — the copied template kept its LocText, which rewrote the label in OnEnable. Disabled LocText on the copies, because those labels are set by code.
2026-12-11  Boss bar in phase 2 (Tamerlan's request, the HUD is mine). First idea was to tint the bar with phase2Tint from SlimeKing.asset, but the bar sprite is already red, so the tint was almost invisible. Now the bar pulses between its normal colour and a darker phase2Tint, and "THE KING IS ENRAGED!" shows once (kk / ru / en). The threshold is the same phase2At from the asset, so no new balance numbers in code.

### Sabina Mustafina - Player + controls (dash, wall slide and wall jump, camera look-ahead)
2026-12-10: Added dash, wall and camera configuration fields to PlayerStats.
2026-12-10: Added the Dash action and implemented dash movement with temporary gravity cancellation.
2026-12-10: Added invincibility, sound effects and dust particles during the dash.
2026-12-11: Created an on-screen DASH button with a visual cooldown indicator. Replaced the original button sprite with a plain circular image and added a separate >> label and cooldown overlay to fix the UI appearance.
2026-12-11: Implemented wall sliding and wall jumping, including wall detection and movement restrictions after a wall jump.
2026-12-11: Improved camera look-ahead so it follows the direction the player is facing.
2026-12-11: Adjusted dash speed from 18 to 20, dash cooldown from 0.8 to 0.9 seconds and wall slide speed from 2 to 1.7 based on gameplay testing.
2026-12-11: Tested all implemented mechanics and UI controls on a mobile phone.

## Weeks 14–15 — Release Sprint (ads, Android build, store page, kk/ru/en)

2026-12-09  Asked the agent for an AdMob layer. One Ads class (Assets/Script/Release/Ads.cs) creates itself at launch (RuntimeInitializeOnLoadMethod) and lives between scenes. Only Google's test unit IDs (ca-app-pub-3940256099942544/...) are in the code; the real IDs go only into the final store build. All plugin calls are inside #if UNITY_ANDROID || UNITY_IOS, so the WebGL build on GitHub Pages compiles without ads.
2026-12-09  Rules I set: rewarded = button "+1 LIFE (AD)" on a new death screen, the player chooses it, once per attempt; the revive runs ONLY in the Show(reward) callback, closing the ad early leaves the death screen. Interstitial only in GameSession.CompleteLevel (natural break between levels) and only if 180 s passed since ANY full-screen ad. Banner only in MainMenu and Win, destroyed when the Game scene loads, so it never covers the joystick or buttons.
2026-12-09  Consent: Google UMP before any ad request (ConsentInformation.Update → LoadAndShowConsentFormIfRequired → CanRequestAds → MobileAds.Initialize). Debug builds force DebugGeography.EEA so I can see the form from Almaty. Settings got "PRIVACY POLICY" (opens the GitHub Pages page) and "PRIVACY OPTIONS" (only shown when UMP says it is required).
2026-12-09  The plugin is the official com.google.ads.mobile 11.7.0 package from Google's GitHub release, added as a local .tgz in Packages (it pulls External Dependency Manager from the Unity registry).
2026-12-09  Pooling: one static Pool with UnityEngine.Pool.ObjectPool per prefab. Bullets, arrows, boss orbs/fireballs, hit sparks and all Juice.Burst particles now come from the pool. Projectile setup moved from Start to OnEnable (an object from the pool is enabled many times), Destroy(gameObject, lifetime) became a timer + Pool.Despawn. Particles had Stop Action = Destroy; in the pool it is switched to Callback and OnParticleSystemStopped returns them.
2026-12-09  Agent mistake: its first pool version called prefab.SetActive(false) on the prefab asset itself to create objects disabled — in the Editor that changes the asset on disk. Replaced with Instantiate, then SetActive(false) on the copy. Also added a guard against double Release (activeSelf check) and against Despawn while leaving Play mode.
2026-12-09  Localization: my own Loc table (key = English text, columns ru / kk) + LocText component on every static text, instead of the Localization package, because the scenes are generated by MidtermBuilder and a code table is easier to keep in sync. Language is saved in PlayerPrefs "lang". PressStart2P has no Cyrillic, so Russian and Kazakh letters come from a fallback font (Pixelify Sans with Ә Ғ Қ Ң Ө Ұ Ү Һ І drawn in). Checked every screen in KZ: no boxes.
2026-12-09  Long Russian/Kazakh texts did not fit buttons and wrapped to two lines: button labels are now one line with auto-size (shrinks instead of wrapping). Fallback letters looked smaller than PressStart2P → fallback face scale 1.3.
2026-12-09  Web version ads: AdMob has no WebGL support, so the GitHub Pages build uses Google H5 Games Ads (Ad Placement API, adBreak) through a custom WebGL template (Assets/WebGLTemplates/DungeonKnight) and a .jslib bridge. Same rules as Android: rewarded only from the death-screen button, +1 life only after the "viewed" callback (applied when the ad closes so the level does not run under the overlay), interstitial only in CompleteLevel with the same 180 s cooldown, banner only in MainMenu/Win, audio paused during full-screen ads. H5 Games Ads needs an AdSense publisher ID, which we do not have, so until one is set in ads.js the page shows built-in ads clearly marked TEST AD with the same callback order — the web equivalent of Google's test unit IDs. A consent dialog (Consent / Do not consent) appears before the first ad; "Do not consent" means non-personalised ads; PRIVACY OPTIONS in Settings reopens it.
2026-12-09  Android: package com.menomarmyn.dungeonknight, version 1.0.0, version code 2, min API 26 (the assignment asks for 24, but Unity 6.6 refuses anything below 26 — "Minimum supported Android API level is 26"), target API 36, IL2CPP + ARM64 (menu Release → 1. Apply Android Player Settings). The keystore is created by me in Keystore Manager "In Dedicated Location" outside the project; .keystore/.jks are in .gitignore.
