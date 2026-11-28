# Tasks

Rules for every group: scene, prefab and animator-controller edits go through the Unity MCP tools only (never YAML), each followed by a console check; if a step is not possible that way, stop and tell the user what to change in the editor. Run the EditMode tests through the tests-run tool after each code group. The list of files to create or change is shown to the user for approval before apply starts (AGENTS.md).

## 1. Shared hit path (player behaviour unchanged)

- [x] 1.1 Add `HitScanner` in `Game.Combat` (collider buffer, candidate and result lists, `SwingHitTracker`, overlap, hurtbox lookup, `HitResolver.Resolve`, `TakeDamage`) and switch `PlayerHitDetector` to it. Verify: the full existing EditMode suite passes unchanged, and in Play mode the three-hit combo on the training dummy still takes 10, 10 and 25 and ends at 455 HP.
- [x] 1.2 Add the optional `Team? OnlyTarget` to `AttackerInfo` and the one extra condition in `HitResolver.Resolve`. Verify with new cases in `HitRulesTests`: an Enemy attacker skips an Enemy target and itself, hits a Player target once per swing, skips Neutral when `OnlyTarget` is Player, and a null `OnlyTarget` gives the old results for every team pair.

## 2. Swing timeline and settings (plain C#)

- [x] 2.1 Add `EnemyAttackSettings` with `Sanitize` and the 0.25 s minimum wind-up, and `EnemyAttackSettingsTests`. Verify: tests cover negative and NaN values, wind-up below the minimum, empty hit window, damage below 1, bad hitbox size, and that the error names the field.
- [x] 2.2 Add `EnemyAttackTimeline` (`TryBegin`, `Tick`, `Cancel`, `IsSwinging`, `HitOpenThisTick`, `SwingId`, events) and `EnemyAttackTimelineTests`. Verify: tests cover exact phase durations at 30, 60 and 144 fps, one long frame across the whole window, cooldown start and length, `TryBegin` refused outside `Ready`, pause at `dt = 0`, cancel from each phase with the hit flag cleared and no cooldown, cancel while the window is open raising `HitWindowClosed` once, and a new `SwingId` per swing.
- [x] 2.3 Add the `swinging` overload to `EnemyAiStateMachine.Evaluate` and extend `EnemyAiStateMachineTests`. Verify: a running swing blocks Attack to Chase and Attack to Idle by distance, no target still goes to Idle, and every existing test passes unchanged.

## 3. Configs and the adapter

- [x] 3.1 Add `EnemyAttackConfig` (tooltips, `[Min]`, `ToSettings`) and create `OrcAssassinAttackConfig` and `OrcDestroyerAttackConfig` in `Assets/Data/Combat/` with the example values from the spec (fast and light, slow and heavy). Verify: `EnemyAttackConfigTests` pass: the assets load, Assassin wind-up, recovery, cooldown and damage are lower than the Destroyer's, wind-ups are at least the minimum, and each hitbox reaches its AI config's attack range and no more than 0.5 m beyond it.
- [x] 3.2 Add the `EnemyAttack` adapter (`Update` tick, `LateUpdate` scan with `OnlyTarget = Team.Player`, `Died` cancels, `TryStartSwing`, `Cancel`, `IsSwinging`, execution order 100, one error for a missing config or bad hitbox, editor-only gizmos: outline when selected, filled while the window is open). Verify: it compiles with no console errors, and the gizmo checks in 7.1 pass.

## 4. Player health and the AI target

- [x] 4.1 Add `HealthLogger` and a `PlayerHealthConfig` asset (100 HP) in `Assets/Data/Combat/`. Verify: a `HealthLogger` unit-free check is not needed; it compiles and the asset shows 100 in the Inspector.
- [x] 4.2 Extend `AiTarget` and `AiTargetRegistry` with the optional `HealthComponent` and `CurrentHealth`, extend `AiTargetRegistryTests`. Verify: the existing registry tests pass unchanged and the new cases (health follows the registered target, cleared on unregister and on Play start) pass.
- [x] 4.3 Through the MCP tools, add `HealthComponent` (PlayerHealthConfig), `Hurtbox` (team Player) and `HealthLogger` to the Player in `SampleScene`, and wire `AiTarget`'s health. Verify: no console errors on Play start, the Player's `HealthComponent` shows 100 of 100, and the player's own attacks still do not damage the player.

## 5. Animator and prefabs

- [x] 5.1 Measure each orc's Attack clip (length, and the time the weapon first reaches the area in front of the orc) with `script-execute`, set wind-up, hit window and recovery so that their sum equals the clip length and the window opens as the weapon arrives, and record the numbers in `docs/ai-log.md`. Verify: each config's sum matches its clip length within 0.02 s; if a value differs from the spec's example values, update the example values in `specs/enemy-attack/spec.md` before archive.
- [x] 5.2 Add the bool `Attacking` to both orc controllers with the transitions `Idle`, `Move` and `Hit` to `Attack` when true, and `Attack` to `Idle` when false or at the clip's end, leaving `Moving`, `Hit` and `Die` untouched. Verify: in Play mode, setting the bool in the Animator window plays Attack from the start and clearing it mid-clip blends back to Idle, and setting `Die` during Attack enters Death.
- [x] 5.3 Add `EnemyAttack` with its config to both orc prefabs and set the Animator reference. Verify: each prefab root holds exactly health, hurtbox, death, hit feedback, AI, attack, one agent and one capsule collider, and the console is clean on Play start.

## 6. AI and hit feedback integration

- [x] 6.1 Change `EnemyAi` to read the target's health (dead means no target), pass `IsSwinging` to `Evaluate`, skip turning while a swing runs, request a swing in Attack with the angle to the target, and cancel on Idle and Dead. Verify: `EnemyAiStateMachineTests` and the full suite pass, and in Play mode an orc walks up, turns, swings, and swings again after its cooldown.
- [x] 6.2 Change `EnemyHitFeedback` to skip the `Hit` trigger while `EnemyAttack.IsSwinging`. Verify: in Play mode a non-lethal hit on a swinging orc flashes and shakes it without cutting its Attack clip, and a hit during the cooldown plays the Hit animation as before; the existing hit-feedback tests pass unchanged.

## 7. Play-mode verification, docs and log

- [x] 7.1 Check by hand in Play mode, following the exact steps written into the AI log entry: (a) the Assassin's hit lands once per swing, 8 damage, console shows the attacker and HP left; (b) the Destroyer's wind-up is visibly longer and its hit removes 25; (c) the player standing behind or beside an orc takes no damage; (d) the player walking out of the box during the wind-up takes no damage and the orc still finishes and then chases; (e) the two orcs side by side never hurt each other and their hitbox gizmo overlaps the other orc harmlessly; (f) killing an orc during its wind-up and during its hit window means no damage; (g) the player dying mid-swing sends every orc to idle and no more damage is logged; (h) with the time scale at 0 nothing advances; (i) selecting an orc shows the hitbox outline, and it fills while the window is open. Verify: each item is reported as pass or fail, with the console clean of errors and warnings.
- [x] 7.2 Update `docs/architecture.md` (new components, the shared scanner, the execution order, the player's health and hurtbox, the animator flag) and append the entry to `docs/ai-log.md` (what was done, what had to be corrected, what was uncertain, including the two provisional answers). No third-party assets are added, so `docs/assets.md` stays unchanged. Verify: the docs name every new class and asset and match the final code.
- [x] 7.3 Run the whole EditMode suite. Verify: all tests pass, the count is the previous count plus the new tests, and no existing test was edited except the ones extended in 1.2, 2.3 and 4.2.

## Workflow follow-up

- Block, parry, interrupt-by-faster-attack, dodge and jump are future changes; they will modify "A swing cannot be interrupted by the player's hits" and "A swing is committed once it starts".
- Archive the change after review; the `enemy-ai` Purpose line "It does not cover dealing damage" is edited to point to `enemy-attack` when the specs are synced.
