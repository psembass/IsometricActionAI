# Tasks

## 1. Stun on the damage path

- [x] 1.1 Add the optional `stunSeconds` parameter and the `StunSeconds` field to `DamageInfo` (D1). Verify: a new `HealthTests` case shows that 10 damage removes 10 HP with a stun of 0 or 0.5 s, and that the notification reports the stun. All existing EditMode tests still pass unchanged.
- [x] 1.2 Add a stun time to `AttackStepConfig`/`ComboTimings` for Attack1–3 and the dash attack, and reject a negative stun naming the field. Verify: `ComboTimingsTests` cover a negative stun (rejected) and a zero stun (accepted).
- [ ] 1.3 Pass the stun time through `HitScanner.Scan` and `PlayerHitDetector` (the current attack's stun). Verify: in Play mode the training dummy's damage log or notification shows Attack3's stun time. Also update the HitScanner/PlayerHitDetector rows in `docs/architecture.md`.

## 2. Enemy swing tuning

- [x] 2.1 Add `PlayerStunSeconds` (sanitized to ≥ 0, with an error) and `Unstoppable` to `EnemyAttackConfig`/`EnemyAttackSettings`. Expose `EnemyAttack.IsUnstoppableSwing`, and pass the stun to the scan. Verify: `EnemyAttackSettingsTests`/`EnemyAttackConfigTests` cover a negative stun (error, used as 0) and the default `Unstoppable = false`.
- [x] 2.2 Add the EditMode test from D6: for each orc's attack config, the sanitized player stun is less than recovery + cooldown + wind-up, and a failure names the orc. Verify: the test passes with the defaults and fails when the Assassin's stun is temporarily set to 1.5 s.

## 3. Enemy stun

- [x] 3.1 Implement the plain C# `EnemyStunTimer` (apply as max(remaining, new), tick, pause at dt ≤ 0, `Ended`, `Stop`). Verify: new `EnemyStunTimerTests` cover a single stun, extension by a longer hit, no shortening by a shorter one, pause, a long frame that ends the stun, and `Stop`.
- [x] 3.2 Add Stunned to `EnemyAiState`, plus `Stun()`/`EndStun()` on `EnemyAiStateMachine` (Dead is never left, Stunned holds until `EndStun`, and `EndStun` re-evaluates from distance). Verify: `EnemyAiStateMachineTests` cover stun from Idle, Chase and Attack, `Evaluate` holding while stunned, ending into Attack, Chase or Idle by distance, a lost target, and `Kill()` from Stunned.
- [x] 3.3 Add the `EnemyStunConfig` ScriptableObject (stun scale, sanitized ≥ 0 with an error naming field and enemy) and its settings type. Verify: settings tests cover a negative and a NaN scale.
- [x] 3.4 Add the `EnemyStun` adapter (D2). It listens to `Damaged`, skips lethal and unstoppable-swing hits, cancels the swing, applies the scaled stun, ticks the timer and ends the stun. Hook `EnemyAi.EnterStun`/`ExitStun` in to stop the agent and block turning and swings. A missing config logs one error and the enemy never stuns. Verify: EditMode tests pass, and the scripts compile with no console errors.
- [x] 3.5 Change `EnemyHitFeedback` to skip the Hit trigger only during `IsUnstoppableSwing` (D3). Verify: the code compiles, and the behaviour is checked in 3.7.
- [x] 3.6 Through MCP: create `OrcAssassinStunConfig` (1.0) and `OrcDestroyerStunConfig` (0.5), add `EnemyStun` to both orc prefabs and wire it, and set each orc attack config's player stun (0.3 s / 0.5 s). Check the orc controllers for an Attack→Hit path with the `Hit` trigger. Run a console check after each change, and if a controller edit is not possible through MCP, tell the user what to change.
- [x] 3.7 Play-mode check of enemy stuns (re-run after 6.4). Verify:
  - Attack1 during an Assassin's wind-up cancels the swing with no player damage, and the orc plays its hit clip and stands still for about 0.5 s.
  - The Destroyer is stunned for about half as long.
  - After the stun the Assassin turns but starts no swing for about 0.5 s, and the Destroyer for about 0.3 s.
  - A full Attack1, Attack2, Attack3 combo on an Assassin lands without it swinging in between.
  - Write these steps into the verify notes for the user.
- [x] 3.8 Update `docs/architecture.md` (the enemy section: Stunned state, `EnemyStun`, the same-frame cancel order). Verify: the doc names the new classes and the frame order.

## 4. Player stun

- [x] 4.1 Implement the plain C# `PlayerStunState` (cap, no extension while stunned, immunity after every end except `Stop`, `Break`, pause) and the `PlayerStunConfig` ScriptableObject with its sanitized settings (negative or NaN → 0 with an error naming the field). Verify: new `PlayerStunStateTests` cover:
  - a stun and its cap;
  - a hit during a stun;
  - a hit during immunity, and after it;
  - `Break` starting immunity;
  - `Stop` with no immunity;
  - zero seconds;
  - pause and a long frame;
  - two orcs swinging for 10 s, which never stun again within 1.0 s of a stun's end.
- [x] 4.2 Add the `PlayerStun` adapter (D4, order -70). It listens to `Damaged`, skips lethal hits and hits during a dash's movement, and on start cancels the combo, ends a dash recovery or landing, and plays Hit. A missing config logs one error and the player is never stunned. Verify: it compiles, with no console errors in Play mode.
- [x] 4.3 Make `PlayerMobility` respect the stun: drop Jump presses while stunned, let an allowed Dash press `Break()` the stun and then dash, and block attack presses through `BlocksAttackPress`. Make `PlayerMovement` ignore move input and turning while stunned, keeping vertical motion. Make `PlayerDeath` call `stun.Stop()` first. Verify: EditMode tests pass, and the Play-mode check is in 4.6.
- [x] 4.4 Through MCP: import `Art/Animations/hit-chest.fbx` as Humanoid with the player's avatar setup, add a `Hit` state (speed from `ActionSpeed`, no transitions) to `Player.controller`, add `PlayHit(duration)` to `PlayerAnimation` (and ignore combo and mobility crossfades while stunned, except a dash start), and serialize the clip reference. Run a console check after each change.
- [x] 4.5 Through MCP: create `PlayerStunConfig` (0.6 s / 1.0 s / 0.05 s), set the stun times in `PlayerComboConfig` (0.5 / 0.5 / 0.8 / 0.7 s), add `PlayerStun` to the player and wire it into `PlayerMobility`, `PlayerMovement`, `PlayerDeath` and `PlayerAnimation`. Verify: a console check after each change, with no errors on entering Play mode.
- [x] 4.6 Play-mode check of player stuns. Verify:
  - An Assassin hit stops the player for about 0.3 s with the hit-chest animation, and attack and jump presses do nothing during it.
  - A Dash press during the stun does nothing (see 7.2).
  - Standing between both orcs never stuns the player twice within 1 s.
  - A hit inside the dash's invulnerability neither damages nor stuns.
  - Write these steps into the verify notes for the user.
- [x] 4.7 Ask the user for the source, licence and tool of `hit-chest.fbx`, and add it to `docs/assets.md`. Update `docs/architecture.md` (the player section: `PlayerStun`, its consumers, the Hit state, and the invulnerability writer note). Verify: both docs list the new items.

## 5. Integration

- [x] 5.1 Run all EditMode tests through MCP and report the result. Run one combined Play-mode pass: fight both orcs with combos and dashes for a minute, with no console errors, no stun lock, and orcs resuming chase or attack after stuns.
- [x] 5.2 Run `openspec validate hit-stun --strict` and append the task entry to `docs/ai-log.md` (what was done, what was corrected, what was uncertain).

## 6. Rework after the first Play-mode check

The first check of 3.7 showed that stuns were too short and that an orc swung right after a stun. The plan now drops the unstoppable flag (D3) and adds a post-stun delay (D7). Tasks 2.1, 3.4, 3.5 and 3.6 were done under the earlier plan and stay ticked; the tasks below carry the difference.

- [x] 6.1 Remove the unstoppable flag: from `EnemyAttackSettings`/`EnemyAttackConfig` and `EnemyAttack.IsUnstoppableSwing`, from the `EnemyStun` check, and from the `EnemyHitFeedback` skip (it always sets the Hit trigger on a non-lethal hit). Update the tests that mention it. Verify: EditMode tests pass, and no code or doc names `Unstoppable`.
- [x] 6.2 Add the post-stun delay (D7): `PostStunDelaySeconds` on `EnemyStunSettings`/`EnemyStunConfig` (sanitized ≥ 0 with an error naming field and enemy), `EnemyAttackTimeline.RaiseCooldown`, `EnemyAttack.RaiseCooldown`, and the call from `EnemyStun` when a stun ends (not on death). Verify: new tests cover a ready timeline, a longer cooldown kept, a shorter one raised, no effect during a swing, a negative and NaN delay, and a zero delay.
- [x] 6.3 Through MCP: set the post-stun delay on `OrcAssassinStunConfig` (0.5 s) and `OrcDestroyerStunConfig` (0.3 s), and the Attack1/2/3 and dash attack stun times in `PlayerComboConfig` (0.5 / 0.5 / 0.8 / 0.7 s). Run a console check after each change.
- [x] 6.4 Update `docs/architecture.md` (the enemy stun section: no unstoppable flag, the post-stun delay and `RaiseCooldown`), then redo the Play-mode check 3.7.

## 7. Rework after the player-stun playtest

A stunned player can no longer dash (it can dash before the hit or after the stun). Tasks 4.1 to 4.3 and 4.6 were written for the dash break; the tasks below carry the difference. The `hit-chest.fbx` import (4.4) stayed Generic, which D5 now records.

- [x] 7.1 Remove the dash break: delete `Break()` from `PlayerStunState` and `PlayerStun`, drop Dash presses while stunned in `PlayerMobility` (not remembered), and fix the comments in `PlayerAnimation`. Remove the `Break` tests from `PlayerStunStateTests`. Verify: EditMode tests pass, and no code or doc names a stun `Break`.
- [x] 7.2 Update `docs/architecture.md` (the player stun section: no dash break). Then redo the Play-mode check 4.6 with this rule: a Dash press during a stun does nothing, a dash before the hit still dodges it, and a press as the stun ends dashes.

## Workflow follow-up

- Archive the change with the archive workflow once the user has reviewed it in the editor.
