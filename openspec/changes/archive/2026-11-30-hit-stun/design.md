# Design

## Context

See proposal.md (Why) and the delta specs for the rules. Here is the current state that shapes the approach:

- **Damage path.** Every hit goes through `HitScanner.Scan(...)`, which calls `Health.TakeDamage(new DamageInfo(damage, source, team))`. Listeners react to `HealthComponent.Damaged(DamageResult)`. `DamageInfo` was built to take extra optional constructor fields without breaking callers.
- **Frame order** (docs/architecture.md):
  1. `PlayerMobility.Update` (-60)
  2. `PlayerCombat.Update` (-50)
  3. `PlayerMovement` and `EnemyAi.Update` (0)
  4. `EnemyAttack.Update` (100)
  5. `PlayerHitDetector.LateUpdate` (0), where player damage lands
  6. `EnemyAttack.LateUpdate` (100), where enemy damage lands

  So a player hit reaches an orc before that orc's hit scan in the same frame. The death cancel already relies on this.
- **Enemy side.**
  - `EnemyAttackTimeline.Cancel()` already stops a swing with no damage and no cooldown.
  - `EnemyAiStateMachine` has Idle, Chase, Attack and Dead.
  - `EnemyHitFeedback` skips the Hit trigger while `EnemyAttack.IsSwinging`.
- **Player side.**
  - `PlayerMobility` arbitrates Dash, Jump and Attack presses, and it is the `IAttackGate`.
  - It is also the only code that writes `HealthComponent.IsInvulnerable`.
  - `PlayerDeath` shows how to shut the player's systems down in one frame.
- **Player hit clip.** `Art/Animations/hit-chest.fbx` has been added (untracked, no `.meta` yet). It is not in `docs/assets.md`.

## Goals / Non-Goals

**Goals:**
- Stun timing and rules live in plain C# classes that EditMode tests can drive with explicit delta times, like the other timelines.
- One damage path: a stun rides on `DamageInfo`. There is no second "on hit" channel.
- The existing adapters each get one small hook. The new stun adapters own the stun rules.

**Non-Goals:**
- Knockback, hit-stop, camera shake or a player hit flash.
- The Destroyer's heavy attack, and any per-attack way to resist a stun. Both are for a later change.
- Poise or stagger meters, and diminishing returns on how often an enemy can be stunned.
- A stun indicator on the HUD.

## Decisions

### D1: A stun rides on `DamageInfo`
`DamageInfo` gets an optional `stunSeconds = 0f` constructor parameter and a `StunSeconds` field.
- `HitScanner.Scan` gets a `stunSeconds` argument.
- `PlayerHitDetector` passes the current attack's stun time.
- `EnemyAttack` passes its swing's stun on the player.
- `Health` ignores the field.

Stuns then start only from hits that remove HP: no `Damaged` event means no stun, which covers invulnerable, dead and zero-damage hits for free.

*Alternative:* a separate `IStunnable.Stun()` call from the scanner. Rejected because it would need its own team, once-per-swing and invulnerability filtering, which duplicates `HitResolver` and `Health`.

### D2: Enemy stun uses a plain `EnemyStunTimer` and a thin `EnemyStun` adapter
**`EnemyStunTimer`** (plain C#):
- `Apply(seconds)` sets the remaining time to `max(remaining, seconds)`.
- `Tick(dt)` counts down; a non-positive `dt` pauses it.
- `IsStunned`, `Ended`, and `Stop()` for death.

**`EnemyStun`** (MonoBehaviour on each orc):
- It is configured by a new `EnemyStunConfig` ScriptableObject: the stun scale and the post-stun delay (D7), each sanitized to ≥ 0 with an error.
- It listens to `HealthComponent.Damaged`. A stun starts when `CurrentHp > 0` and `StunSeconds × scale > 0`. It then calls `EnemyAttack.Cancel()`, `timer.Apply(...)` and `EnemyAi.EnterStun()`.
- It ticks the timer in `Update`. On `Ended` it calls `EnemyAi.ExitStun()` and then starts the post-stun delay (D7).

**AI and attack hooks:**
- `EnemyAiStateMachine` gets `Stun()` and `EndStun()`. `Stun()` is allowed from any state except Dead. In Stunned, `Evaluate` returns Stunned unchanged. `EndStun()` moves to Idle and re-evaluates at once with the current distance, so the enemy-stun "resumes its AI" rule is one call.
- `EnemyAi` in Stunned stops the agent (`isStopped`, zero velocity, path cleared), does not turn, clears `Moving` and never calls `TryStartSwing`.
- `EnemyAttackSettings` gets `PlayerStunSeconds` (sanitized to ≥ 0).

**Same-frame safety:** the stun arrives in `PlayerHitDetector.LateUpdate`, before `EnemyAttack.LateUpdate`, and `Cancel()` clears `HitOpenThisTick`. So a stun in the frame the window opens deals no damage. This is the same mechanism as the death cancel.

*Alternative:* put the stun scale into `EnemyAiConfig`. Rejected: each enemy feature already has its own config (`EnemyHitFeedbackConfig`, `EnemyDeathConfig`), and stun tuning will grow (a heavy attack, resistances).

### D3: A non-lethal hit always plays the Hit animation
`EnemyHitFeedback.OnDamaged` no longer skips the Hit trigger during a swing, so the subscriber order between `EnemyStun` and `EnemyHitFeedback` does not matter: the Hit trigger fires, and the stun's `Cancel()` drops `Attacking`.

*Edge:* an enemy whose stun scale is 0 plays its Hit clip over a swing that carries on. No such enemy exists today, so there is no code for it; a future resistant attack decides how to handle it.

The Attack→Hit transition in each orc's controller must accept the trigger while `Attacking` was true in the same frame. This is checked through MCP in the tasks, and if a transition is missing, the controller change is described to the user.

### D7: A post-stun delay before the next swing
A stun that ends at once would let the orc start its swing in the same frame, and a 0.3 s stun is shorter than the gap between combo hits (about 0.4 s from Attack1 to Attack2 and about 0.6 s from Attack2 to Attack3). So the player could not finish a combo.
- `EnemyStunSettings` gets `PostStunDelaySeconds` (sanitized to ≥ 0, with an error).
- `EnemyAttackTimeline` gets `RaiseCooldown(seconds)`: when ready it starts a cooldown of that length; when cooling down it sets the remaining time to the longer of the two; during a swing it does nothing.
- `EnemyStun` calls `EnemyAttack.RaiseCooldown(delay)` when the stun ends normally. Death does not.
- The AI is untouched: the orc can turn, chase and be in Attack during the delay, and `TryBegin` is refused until the cooldown ends.

*Alternative:* block swings with a flag in `EnemyAi`. Rejected: the cooldown already is the "no swing yet" rule and already pauses and ticks on game time, so the delay reuses it with no new state.

### D4: Player stun uses a plain `PlayerStunState` and a thin `PlayerStun` adapter
**`PlayerStunState`** (plain C#) has two timers, the stun and the immunity, plus the cap:
- `TryStun(seconds)` returns false when already stunned, when immune, or when `seconds ≤ 0`. Otherwise it stuns for `min(seconds, cap)`.
- `Tick(dt)`: when the stun reaches 0 it raises `Ended` and the immunity starts. A stun cannot be ended early; only `Stop()` (death) ends it, with no immunity.
- `IsStunned` and `IsImmune`.

**`PlayerStun`** (MonoBehaviour, execution order -70, so it ticks before `PlayerMobility` reads presses):
- It reads a new `PlayerStunConfig`: max stun, immunity and Hit crossfade, each sanitized to ≥ 0 with an error.
- On `Damaged` with `CurrentHp > 0`, and not during a dash's movement (`PlayerMobility.Phase == Dash`), it calls `TryStun`.
- On start, in order: `PlayerCombat.Cancel()`, `PlayerMobility.EndForAction()` (cuts a dash recovery or a landing), then `PlayerAnimation.PlayHit(duration)`.

**Consumers** read `PlayerStun.IsStunned` through serialized references (no `GetComponent` in `Update`):
- `PlayerMobility`:
  - A Jump press while stunned is dropped.
  - A Dash press while stunned is dropped, like a Jump press. The player can dash before a hit or after the stun, but not out of it.
  - `BlocksAttackPress` also returns true while stunned, so `PlayerCombat` never sees the press. Nothing is buffered, because the gate drops presses rather than deferring them.
- `PlayerMovement`: while stunned, horizontal input and turning are zero, and vertical motion runs as in dead mode, so a stun in the air falls straight down.
- `PlayerDeath`: calls `stun.Stop()` first.

`PlayerMobility` stays the only writer of `IsInvulnerable`. The stun never grants invulnerability.

*Alternative:* model the stun as a `MobilityPhase`. Rejected: a stun can overlap a jump's Rising and Falling phases (the player keeps falling), and it has its own immunity timer that runs outside any phase. It would complicate the machine's exclusivity rules.

### D5: Player Hit animation
- `Player.controller` gets a `Hit` state with no transitions, using the clip from `hit-chest.fbx`, at the speed set by `ActionSpeed`, like the other action states.
- `PlayerAnimation.PlayHit(duration)` sets `ActionSpeed = clipLength / duration` and crossfades with the configured time.
- While stunned, `PlayerAnimation` ignores combo and mobility crossfades.
- When the stun ends normally, it crossfades to Locomotion.

The FBX keeps the Generic import, like `retargeted_animations.fbx` and the player's Animator (which has no avatar): the `Hit_Chest` clip's bone paths match the character rig. All asset and controller edits go through MCP.

### D6: "Stun stays short" is enforced twice
- At runtime, by the cap in `PlayerStunState`.
- At edit time, by an EditMode test that loads both orc attack configs: sanitized `PlayerStunSeconds < Recovery + Cooldown + WindUp`, and it names the failing orc. This follows the existing `PlayerComboConfigTests` and hitbox-reach tests.

### Default values
| Asset | Field | Value |
|---|---|---|
| `PlayerComboConfig` | stun time | Attack1 0.5 s, Attack2 0.5 s, Attack3 0.8 s, dash attack 0.7 s |
| `OrcAssassinStunConfig` | scale / post-stun delay | 1.0 / 0.5 s |
| `OrcDestroyerStunConfig` | scale / post-stun delay | 0.5 / 0.3 s |
| Orc Assassin attack config | player stun | 0.3 s |
| Orc Destroyer attack config | player stun | 0.5 s |
| `PlayerStunConfig` | max stun / immunity / Hit crossfade | 0.6 s / 1.0 s / 0.05 s |

## Risks / Trade-offs

- [The player can keep an Assassin stunned with back-to-back combos] → This is intended (it rewards aggression), and the Assassin is the weak enemy. A stun scale of 0 and a future per-attack resistance limit it for tougher enemies. Revisit if playtests show it trivialises fights.
- [Orc animator controllers may not leave Attack for Hit on the same frame `Attacking` drops] → A task checks the transitions through MCP and plays the case in Play mode. A missing transition is reported as an editor change to the user.
- [A Hit clip fitted to very short stuns plays too fast to read] → The defaults keep player stuns at 0.3–0.5 s (under the 0.6 s cap) and enemy stuns at 0.4–0.8 s. The clip's speed is visible in testing and can be retuned in the config.
- [A landing or a combo crossfade overrides the Hit pose during a stun] → D5: `PlayerAnimation` ignores those crossfades while stunned.
- [The `hit-chest.fbx` source and licence are unknown to me] → A task asks the user and records them in `docs/assets.md` before the change is called done.

## Migration Plan

Everything is additive. Configs without the new fields read the defaults (stun 0, scale 0), which means "no stun", until the values above are set. Rollback is reverting the change; no saved data is affected.
