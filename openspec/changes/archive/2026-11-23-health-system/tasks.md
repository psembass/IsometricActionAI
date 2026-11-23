# Tasks

## 1. Value types

- [x] 1.1 Add `game/Assets/Scripts/Combat/Team.cs` (`Neutral = 0`, `Player`, `Enemy`), `DamageInfo.cs` (readonly struct with `Amount`, `Source`, `SourceTeam`, set only through its constructor) and `DamageResult.cs` (readonly struct with `Info`, `HpRemoved`, `CurrentHp`), all in `Game.Combat`. Verify: the project compiles with no console errors, and `default(DamageInfo).SourceTeam` is `Team.Neutral` (covered by a test in 2.1).

## 2. Health model

- [x] 2.1 Implement `Health` construction (`MaxHp`, `CurrentHp`, `IsDead`, `IsInvulnerable`, `ArgumentOutOfRangeException` below 1) and add `game/Assets/Tests/EditMode/Combat/HealthTests.cs`. Verify: tests `NewHealthStartsAtMax`, `InvalidMaxHpThrows` (0 and -5) and `DefaultDamageInfoIsNeutral` pass in the EditMode Test Runner.
- [x] 2.2 Implement `TakeDamage` with clamping and the `Damaged` event raised after state is updated (design D4, D5). Verify: `NormalHitReducesHp`, `OverkillClampsAtZero`, `TeamDoesNotChangeDamage`, `DamageWithoutSourceIsReported`, `DamagedRaisedOnceAfterUpdate` and `OverkillReportsHpRemoved` pass.
- [x] 2.3 Implement `Heal` with clamping at max. Verify: `NormalHeal`, `OverhealClampsAtMax` and `HealAtFullHpStaysAtMax` pass.
- [x] 2.4 Ignore amounts of 0 or less for both damage and healing. Verify: `ZeroDamageIgnored`, `NegativeDamageDoesNotHeal` and `NegativeHealDoesNotDamage` pass, and each asserts that no event was raised.
- [x] 2.5 Implement death: set `IsDead` before any event runs, raise `Died` once after the lethal `Damaged`, and ignore damage and healing afterwards. Verify: `LethalHitRaisesDamagedThenDied` (asserts the order), `DiedFiresExactlyOnce`, `ReentrantDamageDuringLethalHitDiesOnce` (a `Damaged` listener calls `TakeDamage` again), `DamageAfterDeathIgnored` and `HealAfterDeathIgnored` pass.
- [x] 2.6 Implement the `IsInvulnerable` flag. Verify: `InvulnerableIgnoresDamage`, `InvulnerableSurvivesLethalHit`, `InvulnerableCanBeHealed` and `DamageAppliesAfterInvulnerabilityEnds` pass.
- [x] 2.7 Run the whole `HealthTests` fixture together with the existing `MovementSolverTests`. Verify: every test is green in one run, and `DiedFiresExactlyOnce` fails if the early return on `IsDead` is removed (check once by hand, then restore).

## 3. Unity adapters

- [x] 3.1 Add `HealthConfig` ScriptableObject (`[CreateAssetMenu(menuName = "Game/Health Config")]`, `[Min(1)] maxHp = 100`). Verify: Assets > Create > Game > Health Config creates an asset, and the Inspector does not accept values below 1.
- [x] 3.2 Add `HealthComponent` (design D8): build `Health` in `Awake`, forward the C# events and `UnityEvent`s, forward `TakeDamage`/`Heal`/state, log an error and disable itself when the config is missing, unsubscribe in `OnDestroy`, and add editor-only "Debug: Take Damage" / "Debug: Heal" context menu items using `debugAmount`. Verify: the project compiles with no console errors or warnings from `Game.*` code.
- [x] 3.3 Manual Play mode check, without saving the scene. Create a temporary `HealthConfig` asset with max HP 30 and a temporary cube in `SampleScene` with `HealthComponent` using it, and wire `onDied` to `GameObject.SetActive(false)` on the cube. In Play mode, use the component's context menu "Debug: Take Damage" (amount 10) three times. Verify: the Inspector debug view shows `CurrentHp` 20 then 10, and the cube disappears on the third use. Then clear the config field and enter Play mode again. Verify: one console error names the cube. Afterwards delete the temporary cube and asset, and confirm `git status` shows no scene or asset change.
- [x] 3.4 Append the session entry to `docs/ai-log.md` covering what was built, which tests ran, the manual steps performed, and anything left open. Verify: the entry names the test fixtures and says who ran the Play mode check.

## Workflow follow-up

- Review the proposal, spec, design and tasks with the developer before implementation starts.
- After implementation is verified, archive with `openspec archive health-system` so the `health` capability lands in `openspec/specs/`.
- Later changes own the wiring: combat attaches `HealthComponent` to the player and picks HP values, enemies and dummies get their own `HealthConfig` assets, and dodge drives `IsInvulnerable`.
