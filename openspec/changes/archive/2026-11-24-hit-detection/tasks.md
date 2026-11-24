# Tasks

## 1. Hit config and validation

- [x] 1.1 Add `AttackHitConfig` (hit window start/end, damage, hitbox center, hitbox size) as field `hit` on `AttackStepConfig`, keep the six-argument constructor (hit = default) and add an overload; verify all existing EditMode tests compile and pass unchanged
- [x] 1.2 Extend `ComboTimings.Validate()` with the hit rules from the `player-combat` delta (window start < 0, start > end, end > duration, damage < 1 or size ≤ 0 on a non-empty window, negative damage), naming fields like `attack1.hit.hitWindowEnd`; verify with new `ComboTimingsTests` cases, one per rule, plus "empty window with damage 0 is valid"
- [x] 1.3 Set the design D3 defaults as `ComboConfig` field initializers with tooltips, and check that `ToTimings()` copies `hit`; verify with a `ComboConfigTests` case

## 2. Hit window in the state machine

- [x] 2.1 Add the hit window boundaries to `ComboStateMachine` (`HitStepThisTick`, `IsHitWindowOpen`, `SwingId`, `HitWindowOpened`/`HitWindowClosed`) per design D2; verify with EditMode tests for: opens/closes on time, window inside one long tick, start-0 window opened by `PressAttack`, empty window never opens, pause keeps it open, cancel closes it, chain cuts it and the next attack opens its own, `SwingId` increments on every attack start including a restarted Attack1
- [x] 2.2 Re-expose `HitStepThisTick`, `IsHitWindowOpen` and `SwingId` on `PlayerCombat`; verify it compiles and the console stays clean on entering Play mode
- [x] 2.3 Set the hit defaults in `PlayerComboConfig.asset` through the Inspector or MCP (not YAML); verify the asset validates (no console error on Play) and the values match design D3

## 3. Plain C# hit rules

- [x] 3.1 Add `TeamRules.CanHit`; verify with EditMode tests for every attacker/target team pair (Player→Enemy, Player→Neutral yes; Player→Player, Enemy→Enemy no; Neutral→anything yes)
- [x] 3.2 Add `SwingHitTracker` (keyed by `Health`, cleared when the swing id changes); verify with tests: same target twice in one swing marks once, new swing id marks again, same id passed again does not clear
- [x] 3.3 Add `HitCandidate`, `AttackerInfo` and `HitResolver.Resolve`; verify with tests: self excluded, ally excluded, two colliders of one `Health` give one result, two targets give two results, null health skipped, a dead target is still returned and `TakeDamage` on it changes nothing
- [x] 3.4 Run the full EditMode suite through MCP `tests-run`; verify everything passes and record the count

## 4. Hurtbox and hit detector components

- [x] 4.1 Add `HurtboxRegistry` (static `Dictionary<Collider, Hurtbox>`, cleared on `SubsystemRegistration`) and `Hurtbox` (team, health cached with `GetComponentInParent`, colliders cached in `Awake`, register in `OnEnable`/`OnDisable`, error and disable when there is no health); verify it compiles and a health-less hurtbox logs the error named in the spec
- [x] 4.2 Add `PlayerHitDetector` (design D5): cached references and buffers in `Awake`, `LateUpdate` overlap query only when `HitStepThisTick > 0`, resolve and apply `DamageInfo(damage, gameObject, team)`, one-time warning on a full buffer, error and disable with no `PlayerCombat`; verify it compiles with no `GetComponent` or allocation in `LateUpdate` (code review), and a missing combat logs the error
- [x] 4.3 Add the editor-only Gizmos (design D8); verify that selecting the Player outside Play mode shows three wire boxes in front of it

## 5. Training dummy

- [x] 5.1 Add `TrainingDummy` (logs each `Damaged` with amount, source, team, HP, and one line on `Died`); verify it compiles
- [x] 5.2 Create `Assets/Data/Combat/DummyHealthConfig.asset` (500 max HP) and `Assets/Prefabs/TrainingDummy.prefab` (capsule, `CapsuleCollider`, `HealthComponent`, `Hurtbox` team Enemy, `TrainingDummy`) through MCP, then check the console; verify the prefab has the four components and no console errors
- [x] 5.3 Add `PlayerHitDetector` to the Player and one dummy instance about 2.5 m in front of the Player spawn in `SampleScene` through MCP, then check the console and save the scene; verify both appear in the hierarchy query and the console is clean

## 6. Play mode verification (you, in the editor)

- [x] 6.1 Three-hit combo: open `SampleScene`, turn Gizmos on in the Game view, press Play, walk up to the dummy, face it and press attack three times inside the chain windows; verify the console shows exactly three dummy lines, 10, 10 and 25 damage from the Player, with HP 490/500, 480/500 and 455/500, and the red box flashes once per attack
- [x] 6.2 Once per swing and outside the window: with the dummy inside the box, do a full combo and watch Attack3, whose 0.20 s window spans many frames; then turn so the dummy is behind you and attack once; verify Attack3 logs exactly one 25-damage line and the facing-away attack logs none
- [x] 6.3 Team filter: in Play mode set the dummy's `Hurtbox` team to Player and attack it; verify no line is logged, then set it to Neutral and verify hits log again
- [x] 6.4 Optional self-hit check: add a `HealthComponent` (any config) and a `Hurtbox` (team Player) to the Player, then attack; verify the Player logs no damage and the dummy still does. Remove them afterwards unless you want to keep them
- [x] 6.5 Append the task entry to `docs/ai-log.md` (what was done, what you corrected, what is unsure) and update `docs/architecture.md` with the hit detection module; verify both files contain the new section

## Workflow follow-up

- After the Play mode checks pass, sync the deltas and archive the change (`openspec-archive-change`).
