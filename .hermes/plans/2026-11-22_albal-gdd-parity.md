# Albal — GDD Parity Plan (supersedes the HTML-port plan)

**Spec source of truth: `README.md` (GDD, 2026-11-22).** The old single-file `game.html` reference and `2026-11-14_113000-defend-the-statue-unity-port.md` are superseded. Where GDD and code disagree, the GDD wins. Where the GDD disagrees with itself, see §6 — those need a user decision.

**Goal:** bring the existing Agate-MVC Unity port to GDD parity: 10-minute survive + boss "The Destroyer", 10-level statue, 4 skills per weapon, 3 monster types, 3 guard types, 4 tree types, teleport pods, adaptive difficulty.

**Architecture (unchanged):** one module folder per domain under `Assets/@Game/Scripts/Module/Scene/Gameplay/<Domain>/` (`Controller`/`Model`/`View`/`Connector`), one readonly-struct message per intent under `Module/Message/`, all tunables in `SOGameConstants` (`Assets/Resources/GameConstants.asset`), cross-module effects by message only. Rules live in plain-C# Models with EditMode tests; views only move/play/detect.

**Tech:** Unity 6 (URP 2D), `com.agate.mvc` 1.0.0, Input System 1.20, Test Framework 1.8 (EditMode), DOTween.

**Decisions locked (user, 2026-11-14):** D1 core scope played; D2 Unity colliders (no ported push-out loops; `PointToSegmentDistance` only for build validation); D3 placeholder primitives with one sprite slot per view; D4 keep `ProjectTA.*` namespace; D5 no persistence (restart = reload scene); D6 dev-only console, not a UI clone of the GDD admin panel.

---

## 0. AS-BUILT (re-checked against disk, 2026-11-22)

The old plan's Phases 0–5 are done: modules, messages, wiring, 136 EditMode tests, dev console, camera rig, balance log all exist. What exists is the **shell**; the **GDD numbers and mechanics** mostly do not.

| Module | Disk state | GDD delta |
|---|---|---|
| `PlayerCharacter/` | hp/stamina/gold, dash, block, charge; mana regen 0.05/frame idle | hp 50 / stamina 20 / speed 2 / size 30; mana starts 0 and cap grows +1 per kill; death → −30 statue HP + 3 s invincible respawn |
| `PlayerWeapon/` | model-only, damage/speed multipliers | keep; add damage table (sword 1/2/4, bow 1/2/4) |
| `PlayerSkill/` | `SlotCount = 3`, `SkillSlot` Skill1–3, unlocks 3/5/7, **paid upgrade panel** | 4 slots + `Skill4`, unlocks 3/5/7/9, mana 5/20/20/50; new effects Mind Control (sword 4), Guard Empower (bow 4); skill 3 sword = dmg 4, speed ×4, free stamina |
| `Statue/` | `MaxLevel = 7`, base HP 200, cost `500 × level`, 7-row effect table | 10 levels, HP 50→140 (+10/level), costs 20/25/40/50/60/70/90/110/140, gates on walls / recruited guards / kill counts, lv 8 teleport, lv 10 perimeter guards |
| `Territory/` | 3 rings, walls, gaps | keep geometry; wall HP 100, 8 segments/ring |
| `Tower/` | damage/range/rate, message-based hitscan | add HP 40, cost 20 essence, 4 per ring |
| `Trap/` | damage/durability/cooldown/radius/slow in constants | damage 1, cost 5, durability 10, cooldown 45 f, radius 35, slow 120 f |
| `Tree/` | single type, 20/ring, respawn 30 s, heal fraction | 4 types (Red/Purple/Magic/Arcana) hp 5/5/9/12, HP drop 1/0/2/3, mana drop 0/3/2/3, respawn 30/60/120 s, distribution 15/15/4/2 per ring; purple never eaten by monsters |
| `Guard/` | 2 tiers (lv3 inner, lv5 outer), no HP/speed in constants | 3 types: Inner (hp 100, 20e), Outer (hp 150, 25e), Perimeter (hp 200, 30e, lv 10); PATROL→RETREATING→HEALING→RETURNING→PURGING; Empower ×4 for 6 s |
| `Monster/` | one type, heal-radius stat variant only | 3 types: Stacker (hp 3, spd 1.0) / Waltroy (hp 10, spd 0.5) / Deasor (hp 2, spd 2.0); per-target damage matrix; eat-tree heal by tree type; retreat 1.5× under 30 % hp; mind-control ally |
| `Boss/` | hp 2000, projectile fan, enrage, 2/0/3 summons | hp 20, no projectile, no enrage, melee 10, phases >60 % / 30–60 % / <30 % summon 2 Stacker / 1 Stacker+1 Waltroy / 1 Waltroy+1 Deasor, phase-3 attack rate ×2, 8-minion escort (4/2/2), never retreats |
| `GameFlow/` | clock, boss trigger at 600 s, win/lose | keep; add player-death statue penalty route + GDD §17 stats |
| `Hud/` | hp/stam/mana/statue sliders, gold/arrows, 3+3 skill boxes | 8 skill boxes, circular stamina/HP/mana gauges, essence count, timer red at 9:00+, boss bar |
| `GameStateUi/` | pause, game over, results | add per-type kills, deaths, essence, max mana, statue level |
| `DevConsole/` | 8 flags + 8 actions | extend to GDD §16 list |
| `CameraRig/`, `BalanceLog/` | done | camera 0.45× preset for teleport select mode; `threat` column |
| — | **missing** | `Teleport/` (pods 20/10, unlock lv 8), `AdaptiveAi/` (Turtle/Guard/Neglect, safety net −50 %, buff cap 1.5×), visual state indicators (§21) |

**Divergences to keep:** `Build/` replaces `StatueMenu` (walk-to-statue placement, no timeScale panel); `TerritoryView.AddWall` owns wall instantiation (no `Wall/` module); tower damage stays message-based and the enemy projectile pool stays cancelled (GDD boss has no projectile).

---

## 1. Rebase rules (apply before feature work)

1. **Currency rename:** `Gold` → `Essence` in `PlayerCharacterModel`, `PlayerConstants.StartingGold`, `SpendGold`/`AddGold`, HUD text, `GameStateUiModel`, `BalanceLog` CSV column, tests. Mechanical commit, no logic change.
2. **Constants first, models second.** Every GDD number lands in `SOGameConstants` + `GameConstants.asset` before the model that reads it. No duplicate tunable in a prefab.
3. **Tests stay green.** 136 `[Test]` across 12 files must pass through the rebase; changed rules get their assertion updated in the same commit.
4. **One rule inside an existing model beats a new module** (monster retreat lives in `MonsterState`, not `Retreat/`).

---

## 1b. Progress log

**M0 — done on disk 2026-11-22, NOT yet compiled/tested (no Unity CLI on this host).**
- `Gold` → `Essence` everywhere: `PlayerCharacterModel.Essence`/`TrySpendEssence`/`AddEssence`, `StartingEssence`, `BaseEssenceValue`/`HealRadiusEssenceValue` (property + asset key), `RequestSpendEssenceMessage`, `DevAddEssenceMessage`, `DevConsoleAction.AddEssence`, `EssenceSpent`, `EssenceValue`, `RunStats.Essence`, HUD text `Essence {n}`, `GameConstants.asset` keys, `Gameplay.unity` (`_startingEssence`, `_essenceText`, `EssenceText (TMP)`), tests.
- Player: 50 HP, 20 stamina, block drain 0.5/s, arrow cooldown 4 s, starting essence 0. Swing 1 stamina, arrow 1 stamina, charged shot 2 stamina / 2 damage.
- Damage: sword 1, arrow 1; berserker ×4 speed/damage (was ×3).
- Structures: tower 40 HP (new `TowerConstants.Health`), tower damage 1, rate 50 f, size 32, range 300; wall HP 100 (new `TerritoryConstants.WallHealth`); trap cost 5.
- Costs: tower 20, wall 20, trap 5, guard lv3 20, lv5 25, new `GuardCostLevel10 = 30`.
- Tests updated: `PlayerCharacterModelTests` (hp/stamina/essence/block-drain/heal/arrow cadence/stamina depletion/damage), `TowerModelTests` (damage 1), `TrapModelTests` (cost 5), `PlayerSkillModelTests` (berserker ×4).

**M1 — done on disk 2026-11-22, not compiled/tested.**
- `PlayerCharacterModel`: `_manaCapacity` (cap earned, `+1`/kill via `RegisterKill()` which also adds the point), `Mana` starts 0, mana regen deleted (`PlayerConstants.ManaRegenPerSecond` + asset key gone, `_maxMana` = `StartingManaCapacity` = 0), `IsInvulnerable`/`Respawn()` (full HP + 3 s), `ApplyDamage` ignores hits while invulnerable, `DeathStatuePenalty = 30`.
- Death is no longer a game over: `GameFlowController.OnPlayerStatsChanged` deleted with its subscription; player death = teleport to statue + `RequestStatueDamageMessage(30)` + respawn (`PlayerCharacterController.OnRequestPlayerDamage`, new `RequestPlayerDamageMessage`).
- `PlayerCharacterView.Teleport(Vector2)` snaps the body and zeroes velocity.
- Heal-zone taint: `MonsterPoolController` publishes `HealZoneTaintMessage` on change (any live monster within 120 of origin); the player controller suppresses heal while tainted.
- Tests: mana suite rewritten (`GrantKills` helper, cap-per-kill, no-regen, spend clamp) + `Respawn_RestoresHealthAndGrantsThreeSecondsOfInvulnerability`.
- Still open in M1: nothing damages the **player** yet — monsters only bite the statue today. `RequestPlayerDamageMessage` exists but its publisher lands with M3 (monster damage matrix).

**Follow-ups discovered during M0** (fold into the listed milestone, do not forget):
- Sword skill 1 dash has **no contact damage** path today (GDD: 2). → M2.
- Bow triple shot / clone damage still come from multipliers over base 1 (GDD: triple 4/arrow, clone 2, lock-on ×2). → M2.
- Stamina passive regen is 9/s (GDD silent) — left untouched; revisit at M10.

## 2. Milestones (each ends in a commit)

**M0 — Rebase numbers (§4, §9, §12).** Currency rename; player 50/20/2/30; arrow cooldown 4 s; tower 40 HP + cost 20; wall 100 HP; trap retune; sword/bow damage table in constants.
Verify: EditMode green; play-mode glance (player, tower, trap still work).

**M1 — Mana + death cycle (§4).** Mana starts 0, `MaxMana` +1 per kill, **no regen** (idle regen deleted), tree chop is the only other mana source (lands with M5); death = −30 statue HP, 3 s invincible respawn near statue; heal zone 0.3 HP/frame, suppressed while an enemy is inside (tainted flag → HUD).
Files: `PlayerCharacterModel/Controller`, `StatueModel.ApplyDamage`, `Hud`.
TDD: mana cap grows on kill only; cast fails above mana; death applies exactly −30; regen stops when tainted.
Verify: EditMode (~6 asserts).

**M2 — Statue 10 levels + 4 skill slots (§5, §13).**
`StatueModel`: 10-row effect table (territory 2 @2, GuardInner @3, territory 3 @4, GuardOuter @5, Skill3 @7, teleport @8, Skill4 @9, GuardPerimeter @10) and the gate table (walls W1, 3 inner guards, walls W2, 6 outer guards, 100 kills, boss-or-150, boss-or-200, boss-and-250). `BuildRules.CanUpgradeToLevel` returns a reason enum, not a bool. lv 10 stays post-victory by design.
`PlayerSkillModel`: `SlotCount = 4`, `Skill4`, mana 5/20/20/50, unlocks 3/5/7/9; `SkillUpgradePanel`/`RequestToggleSkillUpgradePanelMessage` and its essence cost deleted outright (not just disabled).
TDD: 10 upgrade transitions with one blocked case per gate; unlock boundary at 3/5/7/9; skill 4 casts only above 50 mana.
Verify: EditMode; play mode — buy to lv 3, cast skill 1.

**M2a — done on disk 2026-11-22, not compiled/tested.**
- `EnumManager.SkillSlot.Skill4 = 4`; `PlayerSkillConstants` + asset gain skill-4 block (level 9, 50 mana, 20 s cooldown, 6 s, mind-control radius 180 / ally ×1.5, guard-empower radius 180 / ×4 damage / ×2 attack speed) — cooldown 20 s is the one number the GDD never states.
- `PlayerSkillModel`/`Controller`: `SlotCount = 4`, statu-level clamp 1…10, skill-4 arms in every switch, skill 4 refuses a recast while running (`HasRunningEffectGate`), duration 6 s. `PlayerSkillView` binds digit 4.
- `StatueModel`: 10 rows, `MaxLevel = 10`, HP 50 + 10/level, GDD price list `20/25/40/50/60/70/90/110/140`, new `UnlocksTeleport` on level 8, guard foundations at 3/5/10, skills at 3/5/7/9.
- `BuildRules.CanUpgradeToLevel` gains `bossDefeated` and levels 8/9/10 (boss-or-150, boss-or-200, boss-and-250); `StatueController` tracks `BossDefeatedMessage` and passes it.
- Dash implemented: `PlayerCharacterView.StartDash(AimDirection)` (Constants `DashSpeed`/`DashDurationSeconds`), controller pulses `RequestAreaDamageMessage(radius 25, 2 dmg, oncePerMonster)` while dashing and resets dash-hit flags on cast.
- Tests rewritten/added: `StatueModelTests` (10-row ladder, price list, HP curve), `BuildRulesTests` (levels 8–10 gates), `PlayerSkillModelTests` (unlock at 3/5/7/9, skill-4 mana + duration + recast), `PlayerCharacterModelTests` (clamp 10).
- Deliberately **not** in M2a: bow skill effects (triple shot 4/arrow, lock-on ×2, clone arrows at 2), mind control, guard empower, and the dead `SkillUpgradePanel` (it sells nothing — unlocks are statue-level; only a UI toggle). Those belong to M2b.

**M2b — done on disk 2026-11-22, not compiled/tested.**
- Bow skill 1 triple shot: `BulletPoolController.FireTripleShot()` — 3 arrows, ±15°, 4 damage each, 1 stamina + 1 arrow for the burst (GDD silent on ammo cost).
- Bow skill 2 lock-on: `RequestLockOnTargetMessage` → `MonsterPoolController` answers `LockOnTargetMessage` (nearest live monster, 600 range); next arrow is aimed at it via `Quaternion.FromToRotation(Vector3.up, -dir)` and does ×2.
- Bow skill 3 clone: main arrow at 2 damage + two clones at ±10°, 2 damage, ammo free (flag from `SkillEffectToggledMessage`).
- Sword skill 4 mind control: `MindControlMessage` → `MonsterModel.ApplyMindControl(center, radius, 6 s, ×1.5)`. Controlled monsters stop biting the statue and `CollectAllyAttacks` reports their swings against the nearest hostile monster; the pool applies them through the normal damage path so kills still pay essence. `MonsterState` gained `IsMindControlled` / `MindControlRemaining` / `AllyDamageMultiplier` + `StartAttackCooldown()`.
- Bow skill 4 guard empower: `GuardEmpowerMessage` → `GuardModel.ApplyEmpower` sets per-guard `DamageMultiplier` / `AttackSpeedMultiplier` / `EmpowerRemaining`; `TryFire` divides the interval by attack speed, `GetDamage` scales the hit, timers reset on expiry.
- Guard base damage default 2 → 1 (GDD §6) in `GuardConstants`.
- Tests: `GuardModelTests` (+3 empower: radius filter, interval halving, expiry, unrecruited guard), `MonsterModelTests` (+3 mind control: no statue bites, ally swing reporting, lapse).
- Not done on purpose: bow triple shot still fires alongside held-LMB fire (no burst cooldown of its own — GDD gives none); lock-on "homing" is one-shot aim, not steering.

**M3 — done on disk 2026-11-22, not compiled/tested.**
- `EnumManager.MonsterKind` (Stacker/Waltroy/Deasor); `MonsterKindStats` block per role (hp 3/10/2, speed ×1/×0.5/×2, essence 1/2/2, damage columns statue/structure/player/guard) in `MonsterConstants._kinds` + `GameConstants.asset`. Heal-radius stat variant deleted (base/healRadius hp, damage, essence fields gone) — kinds replace it.
- `MonsterState` carries `Kind`, the four damage columns, `SpeedMultiplier`, `IsRetreating`; `GetVelocity` multiplies base speed by the role multiplier.
- `CollectPlayerDamage(deltaSeconds, playerPosition, statuePosition)` — whoever is closer bites the pawn; `MonsterPoolController` publishes `RequestPlayerDamageMessage`, so the M1 death/respawn path is now live. Player transform arrives via `SetPlayerTransform` (wired in `GameplayLauncher`).
- Retreat: hurt (<30 %) + player within 120 → flee at ×1.5, no biting, steering away from the player.
- Spawn mix: `BuildRules.PickMonsterKind(seconds, roll)` — Stackers first 4 min, Waltroys join for 4–8 min, all three after 8 min; `RequestSpawnMonsterMessage` carries the kind.
- Tests: `MonsterModelTests` moved off 20 HP monsters onto real kind stats (Stacker, Waltroy-as-tank, Deasor-as-assassin, area/dash/heal cases rebased), `BuildRulesTests` +spawn mix.
- Still open in M3: structure damage (Waltroy ×4 vs walls/towers) and guard damage (Deasor ×4) have constants but no consumers — walls have no health model and guards die in M4. Eat-tree heal already skips nothing yet: Purple exclusion lands with the M5 tree kinds.

**M4 — done on disk 2026-11-22, not compiled/tested.**
- `GuardConstants`: HP by role (100/150/200), speed ×2 over the beast base speed, retreat ×1.5, retreat <30 % / return >70 %, heal 10 %/s.
- `GuardState`: `HomePosition`, `MaxHealth`/`Health`, `GuardStateKind` (Patrol/Retreating/Healing/Returning/Purging), bite clock. `GuardModel.Tick(dt, baseSpeed, zoneTainted, statueRadius)` walks the machine; `ApplyDamage` kills the guard and unarms the slot; `TryTakeBite` gates incoming bites.
- Zones: lv3 → territory 1, lv5 → band between territories 1 and 2, lv10 → outside territory 2; PURGING ignores its zone entirely.
- Foundations: 3 inner / **6 outer** (the level-6 gate needs six — the old 5 made the gate unreachable) / 4 perimeter. `GuardLayout.GetFoundationCount`, `BuildController` slot table (13 slots), `BuildRules.GuardCostLevel10`.
- Monster → guard damage: `GuardController` mirrors monster kinds from `MonsterSpawnedMessage`, bites any guard within 40 for that kind's `GuardDamage`, publishes `GuardDamagedMessage`.
- `GuardView.SetPosition`/`SetState` (green recovering, red purging) and `GuardConnector` subscribes `HealZoneTaintMessage`.
- `StatueController` gate counters now match exact tiers so perimeter guards cannot satisfy the six-outer gate.
- Tests: `GuardModelTests` (foundation counts, role HP, guard death, perimeter zone, full state-machine walk, purging).
- Not done: guard kill count (Guard Score for M7), guard count laid out per ring edge rather than exactly on territory 2's border.

**M5 — done on disk 2026-11-22, not compiled/tested.**
- `EnumManager.TreeKind` (Red/Purple/Magic/Arcana); `TreeKindStats` (health, hpDrop, manaDrop, respawn, count) with the GDD §10 table as both class defaults and asset values: 5/5/9/12 HP, hpDrop 1/0/2/3, mana 0/3/2/3, respawn 30/30/60/120, count 15/15/4/2 **per ring** (108 trees over three rings).
- `TreeState` carries `Kind` + `Stats` + `MaxHealth`; respawn/tick restore the kind's own numbers; `IsEdibleByMonsters` is false for Purple.
- `TreeController.SpawnTerritory` spawns the four kinds per ring; growth still adds Reds; chopping pays `RequestManaGainMessage` for the kinds with mana (area chop and single-tree hit, never a monster bite — `RequestTreeDamageMessage.FromMonster`).
- `TreeView.SpawnTree(..., kind)` tints by kind (red/purple/blue/gold).
- `MonsterPoolController` mirrors tree kinds, skips Purple in `FindNearestTree`, heals the monster by that kind's `HpDrop`, and flags its tree damage as `FromMonster`.
- `PlayerCharacterController.OnRequestManaGain` feeds the new second mana source (clamped to the earned cap).
- Tests: `TreeModelTests` (kind table, purple immunity, respawn per kind) and existing cases rebased off the old 100-HP tree.
- Not done: tree drops never despawn by themselves anymore (they were never itemised) — GDD only asks for the mana/HP drop, which is applied directly.

**M6 — done on disk 2026-11-22, not compiled/tested.**
- New `Teleport/` module (`TeleportModel`, `TeleportController`, `TeleportView`, `TeleportConnector`) + `TeleportMessages.cs`: 3 pods (one per ring, parked on the ring's top edge), unlock at statue level 8, `BuildCost = 20`, `TeleportCost = 10`.
- Flow: E on an unbuilt pod → spend 20, build, `TeleportPodBuiltMessage`; E on a built pod → select mode (`TeleportSelectModeMessage(true)`); E on a second built pod → spend 10, `TeleportPerformedMessage(destination)`; E again on the source or ESC cancels.
- `PlayerCharacterController.OnTeleportPerformed` → `PlayerCharacterView.Teleport`, so the pawn snaps without collision checks.
- `CameraRigModel.SetSelectMode` pulls the lens to `1/0.45` while select mode is on, restored on run end.
- Registered in both launcher lists, `GameplayView.TeleportView` slot added.
- Tests: `TeleportModelTests` (level gate, build once, two-pod rule, select/cancel, reset).
- **Editor step still required:** create a `Teleport` GameObject with `TeleportView` in `Gameplay.unity`, assign it to `GameplayView.TeleportView`, and optionally a pod prefab sprite. Without the view the logic still runs but no pods are visible or clickable.
- Not done on purpose: GDD's WASD camera pan in select mode (the same keys drive the pawn; zoom alone ships), and no confirm dialog — the second pod press is the confirmation.

**M7 — done on disk 2026-11-22, not compiled/tested.**
- New view-less `AdaptiveAi/` (`AdaptiveAiModel`, `AdaptiveAiController`, `AdaptiveAiConnector`) ticking on `RunClockMessage` (1/s).
- Scores: Turtle = smoothed (20 s) "camping the statue with nothing on it"; Guard = guard shots ÷ (guard shots + player kills) — a proxy, because kills are not tagged by killer; Neglect = 0.7·(1 − statue hp) + 0.3 if monsters stand within 120.
- `Threat = 0.4·turtle + 0.3·guard + 0.3·neglect`, halved when the statue or the player is under 25 %.
- `MonsterBuff = 1 + 0.5·threat` (cap 1.5). Published as `ThreatLevelMessage`; `MonsterPoolController` holds it and stamps every spawn; `MonsterModel.Add(..., statMultiplier)` scales hp, all four damage columns and speed.
- Tests: `AdaptiveAiModelTests` (turtle up/down, guard share, neglect, safety net, buff cap) and `MonsterModelTests.AdaptiveBuff_ScalesHealthDamageAndSpeed`.
- Not done: `BalanceLog` still writes the 5-column CSV — the `threat` column lands with the M10 balance session, where it is actually read. Monster spawn *rate* is untouched (threat only buffs quality, per GDD §14).

**M8 — done on disk 2026-11-22, not compiled/tested.**
- `BossConstants` rebuilt from GDD §8: 20 HP, 10 melee, 1 s base attack interval (×0.5 in phase 3), speed 2.5 (half the Stacker's base), spawn distance 60, summon radius 20. Per-phase kind bundles (`_phase1Summons` 2 Stacker, `_phase2Summons` Stacker+Waltroy, `_phase3Summons` Waltroy+Deasor) and the 8-minion `_escort` (4/2/2). Projectile fields and the speed/damage multipliers are gone.
- `BossModel`: `_pendingSummons` is a kind list, `TakeSummons()` returns it, `AttackIntervalSeconds` reads the phase, `IsEnraged`/`SpeedMultiplier`/`DamageMultiplier` deleted.
- `BossController`: no projectile fan, damage is the flat 10 (god mode still gates it), escort spawned on arrival in a ring around the boss, summons use each bundle's kinds.
- Tests: `BossModelTests` rewritten (20 HP, bundle per phase, escort composition, attack-rate doubling, drain-once, reset).
- Leftovers on purpose: `BossView.SpawnProjectileFan` is now unused API (delete with the M9 view pass); boss size 80 is not applied (prefab scale is an Editor edit).

**M9 — partially done on disk 2026-11-22, not compiled/tested.**
- Done: skill grid text (8 lines, sword + bow, unlock level + mana cost) built at runtime; statue bar turns red on `HealZoneTaintMessage`; timer starts red at 9:00 (was 9:30); results screen gains per-kind kills, deaths and max mana (`RunStats` + `Format`, fed by `MonsterKilledMessage.Kind` and the new `PlayerDiedMessage`); `CheatType.InfiniteEssence` flag wired through `PlayerCharacterModel.TrySpendEssence` and the console panel.
- Still open (all need Editor work, not code): circular gauges, per-skill cooldown countdown (needs a skill-state message), monster state icons (eating/retreat/mind-controlled) — art-dependent, guard state circles are already colour-coded in `GuardView`.
- Console now covers all 16 GDD §16 entries: `UnlockAll` sets `PlayerSkillModel.UnlockAll` (overrides the statue-level gate, cleared by `Reset`), `BuildAll` publishes the normal tower/wall/trap build messages for every unlocked ring at no cost.

**M10 — Balance (§14, §17).** One 10-minute debug session → `balance_<stamp>.csv`; tune `GameConstants.asset` only. Acceptance: statue alive at 10:00 in a competent session, boss beatable, run length 600 ± 60 s.

**M9b — play-test gaps closed 2026-11-22, not compiled/tested.**
Reported after the first Editor run (teleport view wired OK):
1. **HUD essence never updated.** `HudView._essenceText` was serialized as `{fileID: 0}` in `Gameplay.unity` — the field was never bound. Bound to `EssenceText (TMP)` (`fileID 1640509889`); the orphan `GoldText (TMP)` object left over from the rename is deactivated.
2. **Skill upgrade overlay had no content and no buttons.** It shipped as an empty panel with a close button. Now:
   - `GameStateUiView.ShowUpgradePanel(skills, statueLevel, essence)` builds, at runtime, the eight GDD §13 rows (`PlayerSkillConstants.BuildSkillLines`, now prefixed `Sword`/`Bow` + level) and a `UPGRADE STATUE` button that prints the next price.
   - `GameStateUiController` gains `SetSkillConstants` (launcher hands over `_gameConstants.Model`), refreshes the overlay on `PlayerStatsChangedMessage` / `StatueUpgradedMessage`, and publishes `RequestUpgradeStatueMessage` on the button.
   - The close button now publishes `RequestToggleSkillUpgradePanelMessage` instead of only hiding the panel — hiding it directly left `Time.timeScale` at the slow-motion value.
   - `StatueModel.GetUpgradeCost(level)` added so the UI can read the ladder without an instance.
3. **No way to see or buy a tower/wall.** Building existed only as an invisible E-on-cursor rule. Added a runtime buy menu in `BuildView` (Tower 20 / Wall 20 / Guard 20 / Trap 5), shown only while `GameState.Playing`, greying out what the purse cannot afford. New `BuildKind` enum + `BuildRules.CostOf`; `BuildController.Build(cursor, kind)` now builds the requested kind (the E key still means "nearest legal").
4. Tests added: `BuildRulesTests.CostOf_MatchesTheGddPriceList`, `StatueModelTests.GetUpgradeCost_ReadsTheLadderWithoutAnInstance`.

**M10a — balance log read 2026-11-22 (8 runs, 2026-11-21 14:45 → 2026-11-22 12:56).**
Logs live at `%LOCALAPPDATA%Low/FeelableSoftware/DefendTheStatue/balance_*.csv`; columns `seconds,statue_hp,monsters,kills,boss`; the last row is a `summary` row.
- 5 of 8 runs end in statue death at **120 s or less** (summary rows: 120 s / 50 kills, 60 s / 16, 60 s / 20, 30 s / 6, 0 s / 2). The other 3 files hold only the 0 s row — the session was quit before the run ended. No run reached 10:00, so the M10 acceptance criteria are not measurable yet.
- Latest run (`balance_20261122_125430.csv`): 0 s 0 kills → 30 s 8 → 60 s 18 → 90 s 28 → 120 s 39 kills, statue 0.620, summary `120,-1,50,5` (statue destroyed). Kills land ≈0.3/s while the statue loses ≈0.4 HP/s.
- Reading: the two UI gaps above made the run unplayable as designed (no essence counter, no visible build purchase, no skill overlay), so this log measures a blind player, not the tuned game. Re-run after M9b before touching any constant.

**M11 — asset audit 2026-11-22 (GUID reference scan over `Assets/@Game/Resources`, 141 art/prefab/animation assets).**
Method: every asset's `.meta` GUID searched across all `.cs/.unity/.prefab/.asset/.mat/.anim/.controller`. An asset with zero GUID hits is unused. **102 of 141 (72 %) are unused.** Nothing is loaded by string name (`Resources.Load` only appears for `SOGameConstants` and the two test fixtures), so the GUID scan is complete.

| Group | Assets | Unused | Effect in game |
|---|---|---|---|
| `Prefabs/` | 8 | 0 | all instantiated |
| `Modules/` | 4 | 0 | all instantiated |
| `Animations/` | 9 | 0 | via `Deasor.controller` + `Pawn.controller` |
| `Sprites/Monster` | 18 | 12 | **all three kinds draw as Deasor** — `MonsterView.prefab` has one SpriteRenderer + the Deasor animator, so Stacker/Waltroy art is dead. GDD §7 roles are invisible. |
| `Sprites/Tree` | 6 | 5 | only Brown tree used — Purple/Magic/Arcana art dead, so the Purple tree (the one monsters refuse to eat) looks identical to a Red tree. |
| `Sprites/Guard` | 4 | 3 | `Guard Buffed Idle/Attack` dead → no visual for GDD §21 "⚡x4 under Guard Empower". |
| `Sprites/Tower` | 2 | 2 | `Tower.prefab` draws a built-in white square; idle + get-hit art dead. |
| `Sprites/Spike` | 2 | 2 | `Trap.prefab` sprite GUID `dad419de…` resolves to nothing (missing asset) — trap art dead *and* the prefab reference is broken. |
| `Sprites/Pawn` | 18 | 14 | all 8 skill sprites dead, bow idle dead, block dead → skills have no animation. |
| `Sprites/UI (Health, Mana, Stamina)` | 7 | 7 | HUD bars are plain Sliders; the art bars are dead. |
| `Sprites/UI (God Statue)` | 4 | 4 | statue bar art dead. |
| `Sprites/UI (Pohon, Guard, Monster, Tower)` | 8 | 8 | no per-entity health bars exist at all. |
| `Sprites/UI Skill Icon` | 26 | 26 | the 8 skill boxes, lock/unlock frames and weapon icons are dead; skill UI is a text list. |
| `Sprites/UI Keyboard` / `UI Mouse` | 14 | 14 | control hints dead. |
| `Sprites/Awal Mulai Permainan` | 7 | 5 | Exit/Setting/Start/Support buttons dead (text buttons instead). |
| `Sprites/God Statue`, `Teleportaion`, `green-checkered-background` | 4 | 0 | used |

Consequences worth acting on, in order:
1. **Monster roles are indistinguishable** (highest gameplay cost — GDD §7 + §21). Needs a per-kind sprite swap in `MonsterView`/`MonsterPoolController`, keyed off `MonsterKind`.
2. **Tree kinds are indistinguishable** (GDD §10). Needs per-kind sprite in `TreeView`.
3. **Trap prefab sprite reference is broken** (`guid: dad419de…` resolves to no asset) — placeholder or dead link; verify in the Editor.
4. **Tower/Spike use white-square placeholders** — one-line sprite swap each in the prefab.
5. **Skill/UI art is entirely unused** — GDD §15 asks for 8 skill boxes with cooldown indicators and circular gauges. Wiring the 26 skill icons + the gauge art is a UI milestone, not a constant tweak.
6. Cosmetic-but-cheap: Guard Empower buff sprite, Pawn skill animations, keyboard/mouse hints.

Not a defect: the `Assets/NaughtyAttributes/Samples`, `Assets/Plugins/Demigiant/DOTween`, `Assets/TextMesh Pro`, `Assets/Welcome`, `Assets/Settings` assets are third-party/template payload and are out of scope.

**M11a — monster + tree art wired 2026-11-22, not compiled.**
1. `MonsterView` gains `MonsterKindSprites` (Kind/Idle/Attack/Hit) and `SetKind(MonsterKind)`. Only `_animatedKind` (Deasor) still drives art from the Animator; every other kind gets its sprite swapped and its Animator disabled. Sprite-only kinds hold the attack/hit pose for `_minOneShotSeconds` then fall back to idle — the same floor the Animator path uses. `MonsterPoolController.OnSpawnMonster` calls `SetKind` before `SetActive(true)`, so a recycled pooled object never shows the previous tenant's body.
2. `MonsterView.prefab` `_kindSprites` filled with the real sub-sprites: Stacker idle/attack/get-hit, Waltroy idle/attack/get-hit, Deasor idle/attack/get-hit — 12 refs, each verified against the PNG's `internalIDToNameTable`.
3. `TreeView` gains `_redSprite`/`_purpleSprite`/`_magicSprite`/`_arcanaSprite`; `SpawnTree` applies the kind's sprite and keeps the colour tint as fallback. Scene wired: Red = Brown Tree, Magic = Magic Tree, Arcana = Arcana Tree. **Purple has no art in the project** — left null on purpose, stays colour-only. Needs art.
4. `Trap.prefab` sprite GUID was a typo (`…ab3b2ada…` vs the real `…ab53b2ada…`) — repaired; the spike art now resolves.
5. `Tower.prefab` swapped its built-in white square for `Tower (Idle).png` and dropped the yellow tint to white.

Still unused and known: 8 Pawn skill sprites, Guard buffed idle/attack, 19 UI bar/keyboard/mouse sprites, 4 menu button sprites, `Spike animation.png`, `Tower (Get Hit).png`, monster `Skill4` (mind-control) sprites, `Pawn Bow Idle`.

**M11b — skill boxes wired 2026-11-22 (GDD §15).**
1. New `SkillStateMessage` + `SkillBoxState` (`Module/Message/SkillStateMessages.cs`): slot, weapon, unlocked, required level, cooldown remaining/duration, active + active remaining. Eight boxes, sword 1-4 then bow 1-4.
2. `PlayerSkillController` publishes it every 0.1 s from its tick (`SkillStateInterval`), reusing one array so the publish allocates nothing. Gate: `SkillConstants != null`.
3. `HudConnector` subscribes/unsubscribes; `HudController.OnSkillState` forwards to the view.
4. `HudView.SetSkillState` builds eight 56 px boxes at runtime, bottom-right, 4 columns × 2 rows. Icons load from `Resources.LoadAll<Sprite>("Sprites/UI Skill Icon/UI ICON/…")` — no scene wiring, because the art already lives under a Resources root. Box shows: icon, lock sprite when locked, `Lv N` when locked, cooldown seconds when cooling, active-remaining seconds while running. Frame colours: idle dark, cooling red, active green. Current weapon's boxes are bright, the other weapon's dimmed.
5. `SetSkillGrid` now only prints the text fallback when the icon art fails to load; the eight-line text grid no longer overlaps the boxes.

Gauge art (health/mana/stamina/statue fills) is **not** wired: the fill sprites exist but the sliders' geometry in the scene is unknown, so dropping a possibly-circular sprite into a horizontal fill needs one look in the Editor first. The stamina bar has no art at all.

**M11c — circular gauges wired 2026-11-22 (GDD §15 "gauge melingkar").**
Art check first: every UI PNG is a 1920×1080 texture, but each `.meta` already carries a **cropped sprite rect** (health fill 160×161, skill box fill 93×93, statue fill 1912×96, icons 189–546 wide). So `Resources.LoadAll<Sprite>` returns a tight sprite — no re-slicing needed, and the earlier "full-canvas mockup" worry was wrong. The health/mana/stamina fills are genuinely **round**, which is why they cannot be dropped into the scene's horizontal sliders.
1. `HudView.EnsureGauges` builds three 88 px radial gauges (`Image.Type.Filled`, `FillMethod.Radial360`, origin Top, clockwise) with the authored frame on top and an HP/ST/MP label, fed from `SetStats`.
2. Placement is `x = 316 + i*(88+10), y = 16` because the scene's three sliders all sit at the bottom-left corner as 300×80 rects at `(0,0)` — the round gauges start to their right instead of landing on top of them. That overlapping slider layout is itself a scene bug worth fixing in the Editor.
3. Sliders still update as before; the gauges are additive, so nothing regresses if the art looks wrong.

**M11d — skill-box chrome wired 2026-11-22.** Each box now draws `UI Skill Unlocked atau On/fill` under the icon and `…/frame` above it (93×93, pre-cropped), tinted by state: idle dark, cooling red, active green. Both are null-guarded — a missing art file leaves the flat tint instead of a white square. `CreateOverlay` gained a sprite overload; the gauge frame call site still uses the path overload.

Still unwired: `UI (Pohon, Guard, Monster, Tower)` per-entity health bars, the keyboard/mouse hint art, the menu button art, and the `UI Weapon Used` frame.

**M11e — GDD §21 state visuals wired 2026-11-22, not compiled.**
1. **😇 Mind control** — `MonsterKindSprites.MindControlled` (+3 prefab refs from each kind's `Skill 4 Sword/Idle` PNG); `MonsterView.SetMindControlled` parks the Animator (it would repaint its own frame every tick), shows the ally body, and suppresses attack/hit/idle repaints while the effect holds; `SetKind` resets the flag so a recycled body never comes back possessed. `MonsterController.SetMindControlled` forwards it; the pool's tick calls it once per monster per frame beside the position read-back. One frame of lag against `CollectAllyAttacks`, which ticks the timer later in the same frame — irrelevant at 6 s.
2. **⚡ Guard empower** — `GuardView.SetState` gained a 4-arg overload taking `empowered`; `GuardController.SyncViews` passes `guard.EmpowerRemaining > 0f`. The buffed body is `Resources.Load`ed from `Sprites/Guard/Buffed (Effect Bow Skill 4)/Guard Buffed Idle` (the PNG is `spriteMode: 1`, so a hand-written scene GUID would have been a guess); each spawn captures its default sprite so the guard reverts correctly, and a missing buffed sprite leaves the normal body up.

Not done from §21: the 🌳 eating / 💨 fleeing icons on monsters, the yellow/red blink on the statue's heal zone (the HUD bar already turns red), and the ⚡x4 / state text labels.

**M11f — heal-zone blink wired 2026-11-22, not compiled.** `StatueView` holds the `GodStatueZone` SpriteRenderer (wired in the scene as `_zoneRenderer: {fileID: 913928279}`) and flips between yellow and red every 0.45 s while `HealZoneTaintMessage.Tainted` holds — a two-state blink, not a fade, because that is what the GDD asks for. Route: `MonsterPoolController` already publishes the taint, `StatueConnector` now subscribes it to `StatueController.OnHealZoneTaint`. Worst case both the HUD bar and the ring go red, which is what a tainted zone should look like.

Found while wiring, not fixed: `StatueView.SetRadius` scales its own `transform`, but the `Statue` object it sits on has **no renderer** — the visible ring is the separate root `GodStatueZone` at scale 2. So the "radius reads at a glance" growth has never been visible. Fix is one line (scale the ring instead) but it changes the ring's authored size, so it is a deliberate Editor look, not a blind patch.

**M12 — GDD gap closure 2026-11-30, compiled + EditMode 206 pass / 0 fail.**
1. Structures are destructible: `TowerState.Health` (40) and `TerritoryState.WallHealth` (100) take monster `StructureDamage` (Stacker 1 / Waltroy 4 / Deasor 1) from `MonsterPoolController.AttackStructures`; `TowerDestroyedMessage` / `WallDestroyedMessage` free the build slot, tear down the body/collider, and E can rebuild it at full health.
2. Spike traps auto-build in all four wall gaps when a ring's fourth tower lands (`BuildController.TryAutoBuildTraps`).
3. Berserker stamina is free: `SkillMultipliersMessage` carries a stamina-cost multiplier, so the sword spends nothing while skill 3 runs.
4. Adaptive §14 now affects spawns, not just stats: `ThreatLevelMessage` carries Turtle/Guard scores; turtle shrinks the spawn interval by up to 40 % and weights Waltroy, guard kills weight Deasor. Kills carry `DamageSource` so GuardScore is the real guard-kill share (shot proxy only before the first guard kill).
5. Statue panel closes per §15: WASD hold 4 s with progress bar and 2 s/3 s warnings, click/scroll closes, ESC closes instead of pausing.
6. Teleport §11: select mode pans the camera with WASD (Cinemachine parked, pawn frozen), and pods accept clicks as well as E.
7. Monster status marks: tree art while a hurt monster seeks food, arrow art while it flees (mind control owns the body).
8. Scene slow motion is 0.15 (was 0.25); infinite-stamina cheat also fills mana.

**M13 — remaining parity fixes 2026-11-30, compiled + EditMode 216 pass / 0 fail.**
1. Perimeter guard foundations moved to territory ring 2 (`GuardLayout.GetRingIndex(10)`), so they actually stand outside territory 2 where their target filter looks.
2. Turtle/statue-camp profile now spawns Waltroys, per GDD §14 (was Stacker, the opposite of the siege effect).
3. Boss body size 80 is applied from `BossConstants.Size`; `BossView` derives local scale from the idle sprite's native bounds and keeps the phase scale multipliers.
4. The statue heal-zone ring now scales with the statue radius (it is a sibling renderer, so scaling the Statue object alone never moved it).
5. A new run clears the adaptive `Profile` and `SpawnRateMultiplier`, so the first minute cannot inherit the previous run's difficulty verdict.
6. Monster eating/fleeing marks now use dedicated generated `UI Status/Eat` and `UI Status/Flee` sprites instead of borrowing tree/arrow art.

---

## 3. Test policy

| Layer | How |
|---|---|
| Rules (Models) | Test Runner → EditMode → Run All (real gate) |
| Physics, HUD, feel | Editor Play mode (manual; no Unity CLI on this host) |
| Full loop | M10 balance session + CSV |

Every model keeps ≥3 EditMode assertions; each GDD table (monster damage matrix, tree types, statue ladder, guard transitions, boss phases) gets one assertion per row/cell. Shell-written code is unverified until the Editor runs it.

---

## 4. Hot spots

- `GameplayLauncher.cs` — 2 new controllers (`Teleport`, `AdaptiveAi`) must land in *both* `GetSceneDependencies()` and `GetSceneConnectors()`.
- `GameplayView.cs` + `Gameplay.unity` — one serialized field per new view; scene edits in the Editor only.
- `SOGameConstants.cs` + `GameConstants.asset` — all GDD numbers, one asset.
- `EnumManager.cs` — append `SkillSlot.Skill4` (serialized order: append, never renumber), new `MonsterKind`, `GuardKind`, `TreeKind`.
- `StatueModel.Effects` 7→10 rows; `BuildRules.CanUpgradeToLevel` gold-only → full gate set.
- `PlayerCharacterModel.Gold` → `Essence` (ripples into HUD, results, balance CSV, tests).

---

## 5. Order rationale

M0–M2 change shared numbers and enums (everything reads them), so they go first and alone. M3–M5 are independent gameplay domains and can be taken in any order after M2. M6–M7 depend on statue levels and monster spawns. M8 depends on M3 (summons spawn monsters by kind). M9 depends on all of the above. M10 is the acceptance run.

---

## 6. Resolved readings (user 2026-11-22: "the GDD is the main instruction, follow the GDD")

GDD wins over both the HTML reference and existing code. Where the GDD is silent, the reading below is the assumption to implement — change only on an explicit GDD edit.

| # | Question | GDD-literal decision |
|---|---|---|
| 1 | Mana regen | **None.** Mana starts 0, `MaxMana` +1 per kill, skills spend it. Only other source is chopping magic-bearing trees (Purple 3 / Magic 2 / Arcana 3 — §10 "mana drop"). `PlayerCharacterModel` idle regen is deleted, not tuned. |
| 2 | Tree count | **Per ring**, as written. 3 rings → 45 Red / 45 Purple / 12 Magic / 6 Arcana = 108 trees. |
| 3 | Statue ladder | As written, including lv 10 gate "Boss kalah **DAN** 250 kill" — so lv 10 (perimeter guards) is only reachable after the boss dies; lv 8/9 use the kill path pre-boss (150 / 200). |
| 4 | Skill unlock | Unlock by statue level 3/5/7/9, mana cost only. The paid upgrade panel and its cost are deleted. |
| 5 | Boss HP | **20**. 20 sword hits, 10 charged-bow shots, 5 berserker hits. Not a typo. |
| 6 | Essence sources | **Monster kills only** (1/2/2). Trees and guards yield no essence. |

Consequences to absorb, not to "fix": skill 4 needs 50 mana = 50 kills minimum; lv 10 is effectively post-victory; 108 trees on a 3-ring map is dense (M5 placement spacing may need a GDD edit rather than a code workaround — raise it then, don't silently cap).
