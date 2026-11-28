# Design

## Context

See `proposal.md` (Why) for the motivation and `specs/` for the required behaviour. Current state that shapes the approach:

- **The player's hit path.** `PlayerCombat` ticks `ComboStateMachine`, which exposes `HitStepThisTick` and `HitSwingIdThisTick`. `PlayerHitDetector.LateUpdate` then overlaps the box with `Physics.OverlapBoxNonAlloc`, maps colliders to `Hurtbox` through `HurtboxRegistry`, runs `HitResolver.Resolve` (null health, self, `TeamRules.CanHit`, `SwingHitTracker`) and calls `Health.TakeDamage(new DamageInfo(damage, gameObject, team))`. The overlap-and-apply part is about 40 lines inside the MonoBehaviour.
- **Team rules.** `TeamRules.CanHit(attacker, target)`: a Neutral attacker hits everyone, any other attacker hits every team but its own. An Enemy attacker therefore also hits Neutral targets, which `enemy-attack` forbids.
- **The enemy AI.** `EnemyAiStateMachine.Evaluate(hasTarget, distance)` has no timers. `EnemyAi.Update` evaluates the state, turns the root with `FacingSolver.Step` in Chase and Attack, and stops the agent in Attack. Attack is a placeholder. `EnemyAi` disables itself on death.
- **The prefabs.** One capsule on the root, `HealthComponent`, `Hurtbox` (Enemy), `EnemyDeath`, `EnemyHitFeedback`, `EnemyAi`, one `NavMeshAgent`. The controllers already have an `Attack` state (clip chosen in `enemy-placeholder-assets`) but no parameter that enters it. They have the triggers `Die` and `Hit` and the bool `Moving`. `EnemyHitFeedback` sets `Hit` on every non-lethal `Damaged`, and `Hit` is entered from Any State, so it would cut an Attack clip.
- **The player.** The scene's Player has `PlayerHitDetector` and `AiTarget` but **no `HealthComponent` and no `Hurtbox`**, and `Assets/Data/Combat/` has no player health asset. The player cannot be damaged today. Nothing handles the player's death yet.
- Code lives in `Game.Runtime` (`Assets/Scripts/<Area>/`), follows the logic / adapter / config split, and EditMode tests are in `Game.Tests.EditMode`.

## Example values used by the spec scenarios

Orc Assassin (fast, light): wind-up 0.43 s, hit window 0.09 s, recovery 0.33 s, cooldown 0.60 s, damage 8, attack range 1.6 m. Orc Destroyer (slow, heavy): wind-up 0.80 s, hit window 0.18 s, recovery 1.40 s, cooldown 1.20 s, damage 25, attack range 2.0 m. Measured in task 5.1: the Destroyer's basic attack uses the clip `atack1` (chosen by the user over `atack2`, which has root motion): 2.375 s at speed 1, its weapon reaches the front area at about 0.80 s and sweeps away by about 0.98 s. The Assassin's clip is 1.10 s and its weapon arrives at about 0.58 s, which would make it slower, so its Attack state runs at speed 1.3 (clip 0.846 s, weapon arrives at about 0.43 s). The player has 100 max HP and is on the Player team. All times are game time from the start of the swing unless said otherwise; the swing's total length is wind-up plus hit window plus recovery. These are starting values, replaced by measured ones in task 5.1. When the specs are synced, this paragraph moves into the `enemy-attack` Purpose.

## Goals / Non-Goals

**Goals:**
- One damage path. The enemy swing differs from the player's attack only in where its timing comes from and which team it may hit.
- The swing timeline, cancel rules and settings validation are plain C# and covered by EditMode tests, driven by an explicit delta time.
- Existing behaviour and the existing tests stay unchanged. The player's attacks hit exactly as before.
- No allocation per frame, no `Find*` or `GetComponent` in `Update`.

**Non-Goals:**
- Player death behaviour (game over, respawn, input lock), a health bar, damage numbers.
- Attack sounds and VFX, and any telegraph beyond the animation.
- Enemy combos, ranged attacks, knockback, stagger. PlayMode tests: the physics and animator wiring are checked by hand in Play mode, as for the other adapters.
- Tuning the final numbers. The values in the specs are starting points and are tuned in Play mode against the clips (D9).

## Decisions

### D1: A separate plain C# `EnemyAttackTimeline`, not a reuse of `ComboStateMachine`

`Game.Enemies.EnemyAttackTimeline` holds the phase (`Ready`, `WindUp`, `Active`, `Recovery`, `Cooldown`), built from `EnemyAttackSettings` (D2).
- `TryBegin()` starts a swing from `Ready` only: increments `SwingId`, enters `WindUp`, raises `SwingStarted`. Returns false in any other phase.
- `Tick(float dt)` advances with an explicit delta, crossing every boundary inside one tick with the same loop and epsilon approach as `ComboStateMachine`, so a long frame cannot skip the hit window. Non-positive `dt` does nothing (pause). `HitOpenThisTick` is true when the window was open at any moment of the tick, including one that opened and closed inside it.
- `Cancel()` goes to `Ready` at once, closes an open window (raises `HitWindowClosed`), clears `HitOpenThisTick`, raises `SwingCancelled`, and starts **no** cooldown. It does nothing when already `Ready` or in `Cooldown`.
- `IsSwinging` is true in `WindUp`, `Active` and `Recovery`.
- Cooldown starts when `Recovery` ends. A swing that ends normally raises `SwingEnded`.

Future interrupts (player block, parry, or a fast hit that cancels a long wind-up) are not built here. They would call the same `Cancel()` from a new rule that decides, per attack, whether it can be interrupted and when; nothing in the timeline assumes that only death cancels. When that change arrives, a per-attack "interruptible during wind-up" tunable belongs in `EnemyAttackConfig`.

Alternative: reuse `ComboStateMachine` with one step. Rejected: it carries chain windows, input buffer and lunge, none of which an enemy has, and bending it would touch tested player code. The cost of the new class is about 120 lines, and it follows the same shape, so it is easy to review.

### D2: Settings are plain data, validation follows `EnemyAiSettings`

`EnemyAttackSettings` (immutable): `Damage`, `WindUp`, `Active`, `Recovery`, `Cooldown`, `HitboxCenter`, `HitboxSize`, `StartFacingToleranceDegrees`. `Sanitize(out string error)` applies the rules of the "Swing tuning is validated" requirement and names the first offending field, like `EnemyAiSettings.Sanitize`. `MinWindUp = 0.25 s` is a named constant on the settings type (a validation floor, not a gameplay tunable). A bad hitbox size cannot be repaired, so `Sanitize` reports it and the adapter refuses to swing (D5).

`EnemyAttackConfig` is the ScriptableObject (`Assets/Data/Combat/OrcAssassinAttackConfig.asset`, `OrcDestroyerAttackConfig.asset`) with `[Min]` fields and tooltips, including the "keep wind-up + hit window + recovery equal to the Attack clip's length" tooltip, and `ToSettings()`.

Alternative: store the hit values as the existing `AttackHitConfig`. Rejected: its times are "from the attack's start" with `hitWindowStart`/`End`, which would hide the wind-up and active durations the designer actually tunes. A designer thinks in "wind-up 0.9 s, active 0.15 s", so the config stores those and the timeline derives the window.

### D3: One shared hit scanner, extracted from `PlayerHitDetector`

Extract the overlap, hurtbox lookup, `HitResolver.Resolve` and `TakeDamage` code into `Game.Combat.HitScanner`, a plain class (it calls `Physics`, so it is tested only through the pure parts) that owns the collider buffer, the candidate and result lists and the `SwingHitTracker`:

`Scan(Vector3 center, Vector3 halfExtents, Quaternion rotation, LayerMask mask, in AttackerInfo attacker, int swingId, int damage, GameObject source)`.

`PlayerHitDetector` is reduced to computing the box from `PlayerCombat` and calling `Scan`; `EnemyAttack` does the same from `EnemyAttackTimeline`. The buffer-full warning moves into the scanner. This is a behaviour-preserving refactor of the player's detector, guarded by the existing `HitRulesTests` and the other 185+ tests, and it is what makes "the same hit path" literally true: a rule fixed in one place is fixed for both.

Alternative: a second detector that copies the code. Rejected by the brief ("do not build a parallel system"), and it would let the two paths drift.

### D4: Team filter as one optional field on `AttackerInfo`

`AttackerInfo` gains `Team? OnlyTarget` (default null). `HitResolver.Resolve` adds one condition: when `OnlyTarget` has a value, skip candidates on any other team. The rest of the rules (self, own team through `TeamRules`, once per swing) stay as they are. The player's detector leaves it null, so its behaviour does not change. Enemy swings set it to `Team.Player`.

Alternatives: (a) change `TeamRules` so an Enemy attacker never hits Neutral. Rejected: it changes the player-side rule for a future Neutral attacker and the spec for existing behaviour. (b) A physics layer mask for the Player. Rejected: `TagManager` has no custom layers, and adding them touches project settings for something a resolver check does in one line.

The spec says "chosen teams"; one team is all the slice needs and the field can become a set later without changing the spec.

### D5: `EnemyAttack` adapter (thin) and order of execution

`EnemyAttack` (MonoBehaviour on the orc root) owns an `EnemyAttackTimeline`, a `HitScanner` and the animator flag. It exposes `IsSwinging`, `TryStartSwing(float angleToTargetDegrees)` and `Cancel()`.

- `Update`: `timeline.Tick(Time.deltaTime)` and sets the `Attacking` bool true on swing start, false when the swing ends or is cancelled.
- `LateUpdate`: if `HitOpenThisTick`, call `HitScanner.Scan` with the box from `HitboxCenter` and `HitboxSize` transformed by the root, attacker team `Enemy`, `Self` = the orc's own `Health`, `OnlyTarget = Team.Player`, the swing id, the damage and `gameObject` as source.
- It subscribes to `HealthComponent.Died` and calls `timeline.Cancel()`, and stops itself.
- `[DefaultExecutionOrder(100)]` on `EnemyAttack`, so its `LateUpdate` runs **after** `PlayerHitDetector.LateUpdate` (order 0). A lethal player hit on the orc in a frame is therefore resolved first, the `Died` event cancels the swing and clears the hit flag, and the enemy's own check does nothing. This is what makes "killed in the frame the window opens: no damage" deterministic whichever scripts the scene contains. A defensive `IsDead` check in `LateUpdate` covers a death raised by another source.
- Missing configuration, an invalid hitbox or a missing `Health` logs one error naming the orc and leaves the adapter unable to swing; the orc still chases and faces the player.

### D6: AI integration without making the AI know timings

`EnemyAiStateMachine.Evaluate` gains a third argument `bool swinging`. When `swinging` is true and the state is Attack and a target exists, the state stays Attack: the lose-aggro and exit-margin checks are skipped (the swing is committed). With no target the state still goes to Idle, so cancelling is never blocked. Two overloads keep the existing call sites and tests valid.

`EnemyAi.Update`:
1. Reads the target and its health (D7). A dead target is treated as `hasTarget = false`.
2. Calls `Evaluate(hasTarget, distance, attack.IsSwinging)`.
3. Skips the `FacingSolver.Step` call while a swing runs (the facing is locked).
4. In Attack, not swinging, with a target: asks `attack.TryStartSwing(angle)`, where the angle is between the root's forward and the flat direction to the target. The attack ignores the request while on cooldown or outside the tolerance.
5. On a state change to Idle or Dead: `attack.Cancel()`.

`EnemyAi` keeps an optional serialized reference to `EnemyAttack`, found once in `Awake`; with none, the AI behaves as today (the Attack state does nothing).

Alternative: `EnemyAttack` reads the AI state itself and starts swings. Rejected: two components then both decide when Attack happens and in which order they run, which is the source of same-frame bugs. One decision point (the AI), one executor (the attack).

### D7: The player is hittable and "dead" is visible to the AI

- Add `HealthComponent` with a new `PlayerHealthConfig` (100 HP) and a `Hurtbox` (team Player) to the Player in `SampleScene`. The `Hurtbox` collects the colliders on its object, and `CharacterController` is a `Collider`, so the controller is the hurtbox and `OverlapBox` finds it. `PlayerHitDetector` already finds the `HealthComponent` as `self`, so the player's own swing still skips the player.
- A small `HealthLogger` adapter logs each `Damaged` as "name took N from source, hp/max" on the player (the dummy already logs its own). It exists so the damage is visible during manual verification, since there is no health bar.
- `AiTarget` gets an optional `HealthComponent` reference (found on its object when empty). `AiTargetRegistry.Register` takes it as an optional second argument and exposes `CurrentHealth`; existing registry tests stay valid. `EnemyAi` treats `CurrentHealth != null && CurrentHealth.IsDead` as no target. No scene search, no per-frame lookup.
- Nothing else reacts to the player's death in this change; `PlayerCombat` and `PlayerMovement` keep running on a dead player. That is noted for the player-death change.

### D8: Hit animation suppressed during a swing

`EnemyHitFeedback` gets an optional reference to `EnemyAttack` (found once in `Awake`) and does not set the `Hit` trigger while `IsSwinging`. Flash and shake are unchanged. The check is on the damage event, so a hit one frame after the swing ends plays the Hit animation as usual. The `Hit` state is never entered during a swing, so the controller's `Any State → Hit` transition needs no condition.

Alternative: put a condition on the controller (a "not attacking" guard on `Any State → Hit`). Rejected: the guard lives in an asset, is easy to lose when the controller is edited, and the trigger would stay set and fire right after the swing ("trigger memory"), which is a worse bug than skipping it.

### D9: Animator wiring and tuning from measured clips

Add a bool `Attacking` to each orc controller. `Idle → Attack`, `Move → Attack` and `Hit → Attack` when it is true, with a short blend; `Attack → Idle` when it is false (short blend) or at the end of the clip (exit time). The existing `Moving`, `Hit` and `Die` wiring is unchanged and `Death` stays terminal. The controller edit is done with the Unity MCP tools or by hand in the Animator window, never as raw YAML.

A bool is used rather than a trigger because a cancelled swing must be able to leave Attack early, and a trigger cannot be cleared by the controller.

The numbers in the specs are starting values. Task 4.1 measures each Attack clip (length and the frame where the weapon reaches the area in front of the orc, as `attack-hit-timing` did for the player) and sets wind-up, hit window and recovery so that their sum equals the clip length and the hit window opens as the weapon arrives. The result is written to the AI log and, where it differs from the example values in the specs, the specs' example values are updated before archive.

### D10: Tests

EditMode, plain C#:
- `EnemyAttackTimelineTests`: phase order and boundaries; exact durations at several frame rates; one long frame crossing the whole window; cooldown start and length; `TryBegin` refused outside `Ready`; pause with `dt = 0`; cancel from each phase, hit flag cleared, no cooldown after cancel; cancel while the window is open raises `HitWindowClosed` once; cancel in the same tick the window opened clears the hit flag; swing ids increment so a second swing is a new swing.
- `EnemyAttackSettingsTests`: negative and NaN values, wind-up below the minimum, empty hit window, damage below 1, bad hitbox size; the first error names the field.
- `HitRulesTests` (extended): an Enemy attacker does not hit an Enemy or itself, hits the Player, skips Neutral with `OnlyTarget = Player`, hits once per swing, and the player's old rules are unchanged with `OnlyTarget` null.
- `EnemyAiStateMachineTests` (extended): a running swing blocks Attack → Chase and Attack → Idle by distance, no target still goes to Idle, the old two-argument behaviour is unchanged.
- `EnemyAttackConfigTests`: the shipped assets load, Assassin is quicker and lighter than the Destroyer, every wind-up is at least the minimum, each hitbox reaches its AI config's attack range and no more than 0.5 m beyond.
- `AiTargetRegistryTests` (extended): `CurrentHealth` follows the registered target.

What EditMode cannot cover (physics overlap, animator, execution order, the death-frame ordering) is checked by hand in Play mode with the steps in `tasks.md`.

## Risks / Trade-offs

- [The refactor of `PlayerHitDetector` could change player hits] → It moves code without changing it, and `HitRulesTests` plus the existing suite run before and after. The first task commits nothing new in behaviour, and the player's three-hit combo is re-checked on the dummy in Play mode.
- [The player's `CharacterController` as hurtbox is a capsule, not the swing's idea of a body] → The hitbox reach is validated against the attack range with a margin test, and a Play mode check puts the player at exactly the attack range.
- [Clip length and timeline drift apart when a designer retunes] → Tooltip on the config and the sum-equals-clip step in D9; a mismatch only shifts when damage lands relative to the animation. Not enforced by a test because the clip lives in an asset and the player's combo has the same gap.
- [Facing locked for the whole swing makes the Destroyer (0.9 s wind-up) easy to dodge] → That is the intended answer to open question 2, and the numbers are tuning. If it is too easy, the fix is a short tracking period at the start of the wind-up, a new tunable, not a spec change to the commitment rule.
- [No player death handling] → A dead player keeps responding to input, and enemies go idle. Acceptable for this slice; a player-death change owns it.
- [Skipping the Hit animation during a swing makes hits on a swinging orc look weaker] → Flash and shake still show. Accepted for the confirmed answer to question 1 until interrupts exist; reverting is removing the check in D8 and the one requirement.
- [`EnemyAttack` at execution order 100 is a hidden dependency] → Documented on the class and in `docs/architecture.md`, and checked by the same-frame scenario in the manual steps.

## Migration Plan

Additive, in an order that keeps the project working after each step: shared scanner and team filter (player unchanged), timeline and settings with tests, configs and adapter, player health and hurtbox, animator and prefabs, AI integration, hit feedback. Rollback is reverting the change; the player's old detector behaviour is the refactor's baseline, and no data format changes. Scene, prefab and controller edits use the Unity MCP tools only, each followed by a console check; if a step is not possible through them, the task says what to change in the editor.

## Open Questions

- The two questions in the proposal are answered and confirmed by the user (no interrupt for now, dodge by running out of range). Everything else can be tuned later without changing the specs.
