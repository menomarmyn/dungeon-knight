# Balance — Dungeon Knight (Chivaiba Studio)

Owner: Abris Dias (Levels + balance). All numbers are copied from the assets in
`Assets/Midterm/Data` and `Assets/Midterm/Resources`. Nothing here is a number in code.

Level order (`Resources/LevelCatalog.asset`): Level_01 → Level_02 → Level_03 → Level_04 → Level_Boss → Win screen.

## 1. Levels

| Asset | Title | Size | requiredCrystals | Crystals on map | Spare | timeLimit | s / crystal | Slime `s` | Shieldbearer `h` | Bat `b` | Archer `a` | Rocks `r` | Hearts `+` | Spike tiles `^` | Pits | Lift `L` / Platform `M` |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Level_01 | THE CRYPT | 100 × 18 | 6 | 9 | 3 | 180 s | 30.0 | 3 | 0 | 0 | 1 | 0 | 1 | 3 | 2 | 0 / 0 |
| Level_02 | DEEP HALLS | 152 × 18 | 10 | 12 | 2 | 240 s | 24.0 | 5 | 0 | 4 | 3 | 1 | 1 | 7 | 7 | 1 / 1 |
| Level_03 | BONE GATE | 136 × 18 | 10 | 13 | 3 | 220 s | 22.0 | 2 | 3 | 1 | 1 | 0 | 1 | 3 | 2 | 1 / 0 |
| Level_04 | FLOODED VAULT | 160 × 18 | 13 | 16 | 3 | 230 s | 17.7 | 2 | 3 | 3 | 3 | 3 | 2 | 20 | 3 (pillars) | 1 / 2 |
| Level_Boss | SLIME KING | 36 × 18 | 0 | 0 | — | 240 s | — | boss | — | — | — | — | 1 | 0 | 0 | 0 / 0 |

`s / crystal` = timeLimit / requiredCrystals.

Shieldbearers `h` (placed after Tamerlan's letter `h` was merged; before that these cells were slimes `s`).
Checked in Unity: LevelLoader builds 3 `ShieldbearerEnemy` in each level, patrol route = edges of the platform:

| Level | Cells (x, y), y = 0 is the bottom row | Where (patrol route in Unity) |
|---|---|---|
| Level_03 | (20, 2), (68, 9), (116, 2) | start hall (x 1.5–34.5) · top of the gate (62.5–77.5) · in front of the portal (105.5–134.5) |
| Level_04 | (25, 2), (84, 2), (110, 8) | after the first spikes (23.5–52.5) · under the archer ledge (70.5–94.5) · on the upper walkway (102.5–125.5) |

### How the maps were checked

Player numbers from `Player.asset`: `jumpForce` 15, gravity 9.81 × `gravityScale` 3 = 29.4, `moveSpeed` 7.

- jump height = 15² / (2 · 29.4) ≈ **3.8 tiles** → a ledge or step may be at most **3 tiles** above the floor you stand on;
- time in the air ≈ 2 · 15 / 29.4 ≈ 1.0 s → jump length ≈ 7 · 1.0 ≈ **7 tiles** → pits are at most **4 tiles** wide;
- lift `L` goes up 4 tiles (`Platform_Lift.anim`), so from the lift you reach 4 + 3.8 ≈ 7.8 tiles: the gate in Level_03 (top at 7 tiles) and the walkway in Level_04 (top at 6 tiles) are too high for a normal jump, the lift is the intended way up;
- after Sabina's wall jump (`wallJumpForce` y = 13) one wall jump gives 13² / (2 · 29.4) ≈ 2.9 tiles, so by calculation a skilled player can also climb these walls without the lift (a shortcut, not needed to finish);
- moving platform `M` goes 5 tiles to the right (`Platform_MoveH.anim`), so a 9–11 tile spike floor can be crossed on it.

Every crystal, the heart and the portal were checked with a small reachability script (walk / jump ≤ 3 up, ≤ 5 across).
The same script accepts the old Level_01 and Level_02, so it is not stricter than the real game.

## 2. Enemies, hero and items

| Asset | HP | Damage | Wind-up | Speed | Other |
|---|---|---|---|---|---|
| Player.asset | 3 | bullet 1 (Bullet.asset, speed 16) | — | move 7, jump 15 | invincible 1.2 s after hit, fireCooldown 0.25 s, coyote 0.1 s, jump buffer 0.12 s |
| Slime.asset | 2 | contact 1 | 0.45 s | patrol 1.6, chase 2.8, lunge 7 (0.3 s) | view 6, cooldown 1.2 s |
| Bat.asset | 1 | contact 1 | 0.6 s | patrol 2.2, dash 11 (0.45 s) | view 6.5 (360°), recover 1.4 s |
| GoblinArcher.asset | 2 | arrow 1 (Arrow.asset, speed 10) | aim 0.6 s (locked last 0.2 s) | stands | view 9, cooldown 2.0 s |
| Shieldbearer.asset | 4 | swing 1 (reach 1.6), contact 1 | 0.6 s (swing 0.25 s, recover 1.0 s) | patrol 1.2, advance 1.3 | view 7 / 140°, guard 0.5 s, attackRange 1.5; front shield, open in WindUp / Swing / Recover |
| SlimeKing.asset | 20 | contact 1, orb 1, fireball 1 | fan 0.45 s, rain warning 1.1 s | — | 5 orbs in 60°, 3 rain columns |
| Items.asset | — | spikes 1, rock 1 | rock warning 0.5 s | — | crystal 100 pts, heart heals 1, rock every 1.1 s, spread ±3.5 |

Shieldbearer numbers are from `Assets/Team/Tamerlan/Shieldbearer.asset` (Tamerlan's asset, I only copy them here).

## 3. Difficulty curve

- **L1 → L2:** 6 → 10 crystals and 30 → 24 s per crystal; first bats, three archers, falling rocks, a lift and a moving platform; 2 → 7 pits.
- **L2 → L3:** a new enemy that cannot be killed from the front (3 shieldbearers) — the player must learn to jump over or wait for the swing; the gate is too high for a normal jump, so the player learns the lift; 24 → 22 s per crystal. Fewer old enemies (2 slimes, 1 bat, 1 archer) so the new one is learned alone.
- **L3 → L4:** 10 → 13 crystals and 22 → **17.7 s per crystal** (least time of all levels); everything together: 3 shieldbearers + 3 archers + 3 bats + 2 slimes; 3 rock spawners instead of 0; 3 → 20 spike tiles (two "flooded" floors that need the moving platform) and three pillars over a pit. Two hearts, because there is much more damage.
- **L4 → Boss:** no crystals and no timer pressure (240 s), one big enemy with phases.

## 4. Playtest

Three full runs on three phones, all 5 levels. Two testers from outside the team: Tester 1 is 6 years old,
Tester 2 is 13 years old. Both played the game for the first time. The third run is mine (Abris Dias, I made Level_03 and Level_04), to compare.

The numbers are read from the screen recordings of all three runs (L1 to the boss).
Time = time limit minus the HUD timer at the portal (for the boss: when he dies). After a restart
the timer starts again, so it is the time of the winning attempt.

| Player | Phone | Level | Deaths | Where died | Time (s) | Stuck where |
|---|---|---|---|---|---|---|
| Tester 1 (6 y.o.) | POCO X3 Pro | L1 | 0 | - | 19 | - |
| Tester 1 (6 y.o.) | POCO X3 Pro | L2 | 0 | - (finished with 1 heart) | 34 | Lost 2 hearts next to the archer before the last pit |
| Tester 1 (6 y.o.) | POCO X3 Pro | L3 | 2 | 1) spikes right behind the gate; 2) Shieldbearer on top of the gate | 28 | Had 9/10 crystals, went back over the gate for the last one and died there |
| Tester 1 (6 y.o.) | POCO X3 Pro | L4 | 1 | Spikes under the moving platform after the upper walkway | 34 | End of the walkway: 1 heart left after the archer, then missed the platform |
| Tester 1 (6 y.o.) | POCO X3 Pro | Boss | 2 | 1) right corner of the arena; 2) left corner, orbs and fire rain | 15 | Phase 2: trapped in a corner both times |
| Author | Xiaomi Redmi Note 12 | L1 | 0 | - | 18 | - |
| Author | Xiaomi Redmi Note 12 | L2 | 3 | 1) and 2) bat before the first moving platform; 3) bat above the pillars | 51 | First moving platform: waits for it while the bat dives |
| Author | Xiaomi Redmi Note 12 | L3 | 0 | - | 23 | - |
| Author | Xiaomi Redmi Note 12 | L4 | 0 | - | 38 | - |
| Author | Xiaomi Redmi Note 12 | Boss | 0 | - (down to 1 heart) | 14 | - |
| Tester 2 (13 y.o.) | Samsung S24 FE | L1 | 0 | - | 33 | - |
| Tester 2 (13 y.o.) | Samsung S24 FE | L2 | 1 | Bat above the pillars | 35 | First moving platform: lost a heart to the bat while waiting |
| Tester 2 (13 y.o.) | Samsung S24 FE | L3 | 0 | - | 28 | - |
| Tester 2 (13 y.o.) | Samsung S24 FE | L4 | 1 | Bat above the last moving platform | 48 | Had 12/13 crystals, jumped on the platform for the next one under the bat |
| Tester 2 (13 y.o.) | Samsung S24 FE | Boss | 1 | Left platform, orbs | 22 | Phase 2: orbs and fire rain together |

What it shows:

- 11 deaths: 5 from bats (4 in L2, 1 in L4), 3 from the boss, 2 from spikes, 1 from a Shieldbearer.
- Deaths per player: Tester 1 - 5, Tester 2 - 3, author - 3.
- The bat above the L2 pillars killed two different players (Tester 2 and the author): it dives while you jump between the pillars.
- Nobody died in L1, so it is easy enough for a start.
- L2 was the hardest level for the author (3 deaths, 51 s), harder than L3 and L4. All three deaths there were from bats.
- The time limits never mattered: the longest winning attempt used 51 of 240 seconds.
- The portal goal is reachable: enough crystals were collected on every level in all three runs.

## 5. Changes after the playtest (was → now)

No level or enemy number was changed after these runs. If we change one, it goes here.

| Asset | Field | Was | Now | Why (from the playtest) | Changed by |
|---|---|---|---|---|---|
| - | - | - | - | - | - |
