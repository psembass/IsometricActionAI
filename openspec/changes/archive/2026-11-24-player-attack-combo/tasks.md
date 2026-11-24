# Tasks

## 1. Combo timings and configuration

- [x] 1.1 Add `game/Assets/Scripts/Combat/AttackStepConfig.cs` (serializable struct), `ComboTimings.cs` (immutable, built from three steps plus a buffer and crossfades) and `ComboTimings.Validate()`, which returns null or an error naming the field. All are in `Game.Combat`, with no `MonoBehaviour`. Implement every validation rule in the `player-combat` "Invalid configuration is rejected" requirement. Verify: `ComboTimingsTests` passes in the EditMode Test Runner, covering a valid default, a window ending after its attack (error names Attack2's chain window end), window start > end, a zero duration, a negative buffer, and a lunge longer than its attack.
- [x] 1.2 Add the `ComboConfig` ScriptableObject (`[CreateAssetMenu(menuName = "Game/Combo Config")]`) with the default values from design.md, tooltips (including "unused" on Attack3's window, and the warning that durations should match clip lengths), and `ToTimings()`. Verify: the project compiles with no console errors, and a test asserts that `ScriptableObject.CreateInstance<ComboConfig>().ToTimings().Validate()` returns null.

## 2. Combo state machine

- [x] 2.1 Implement `ComboStateMachine` with `ComboPhase`, `ComboState`, `Tick`, `PressAttack`, `IsBusy`, `StateChanged` and `AttackStarted`. Cover idle → Attack1, the attack end → recovery → idle path, and carrying the overshoot across boundaries. Verify in `ComboStateMachineTests`: `PressFromIdleStartsAttack1`, `SingleAttackPlaysRecoveryThenIdle`, `RecoveryDurationFromConfig` (0.5 s case), `LargeTickCrossesSeveralBoundaries`, and `ZeroDeltaDoesNotAdvance` (pause scenario) pass.
- [x] 2.2 Add chain windows and the buffer. Verify:
  - `PressInWindowChainsImmediately` and `ChainSkipsRecovery` pass, asserting that `(Recovery, 1)` is never entered.
  - `FullChainOnlyPlaysAttack3Recovery` passes.
  - `EarlyPressInBufferChainsAtWindowStart` passes, asserting that Attack2 starts at exactly 0.20 s.
  - `SeveralEarlyPressesChainOnce` passes.
  - `PressBeforeBufferIsIgnored` (buffer 0.1 s, press at 0.05 s) passes.
  - `Attack3IgnoresPresses` passes.
  - `NextComboStartsFromAttack1` passes.
- [x] 2.3 Add the recovery buffer and `Cancel()`. Verify: `PressNearRecoveryEndRestartsCombo`, `EarlyPressInRecoveryIgnored`, `CancelDuringAttackGoesIdleAndResets`, `CancelDuringRecoveryGoesIdle`, `CancelClearsBufferedPress` and `CancelWhileIdleDoesNothing` pass.
- [x] 2.4 Add `LungeDistanceThisTick`. Verify: `LungeTotalsConfiguredDistance` passes at 60 fps, at 30 fps and with one 0.25 s tick, each summing to 0.3 m ± 1e-5. `ZeroLungeMovesNothing` and `RecoveryHasNoLunge` also pass.

## 3. Movement integration

- [x] 3.1 Add `MovementSolver.SnapFacing(Vector2 input, float cameraYaw)`. Verify: new `MovementSolverTests` pass for these cases: input → yaw set to the camera-relative direction; zero input → yaw unchanged; and the next `Step` after a snap turns from the snapped yaw. The existing movement tests are still green.
- [x] 3.2 Add `PlayerCombat` (`[DefaultExecutionOrder(-50)]`). It resolves `Player/Attack` once, validates its config in `Awake` (logs an error and disables itself on failure), ticks and then presses in `Update`, enables the `Player` map in `OnEnable`, and has the `Cancel Combo` context menu. Verify: the project compiles with no console errors, and no `Find*`/`GetComponent` calls appear in `Update`.
- [x] 3.3 Update `PlayerMovement`. Add the optional `combat` reference, cached in `Awake`, and subscribe to `AttackStarted` in `OnEnable` / `OnDisable`, using `SnapFacing` and applying the rotation. While `IsBusy`, use the lunge along forward plus gravity in the single `Move` call and skip the solver step. Verify: the project compiles, all EditMode tests stay green, and with no `PlayerCombat` on the object, movement in Play mode is unchanged.

## 4. Animator and scene wiring

- [x] 4.1 Through MCP `script-execute` (`AnimatorController` API), add the states `Attack1`, `Attack1_Recovery`, `Attack2`, `Attack2_Recovery` and `Attack3` to `Player.controller`'s base layer, with the clips from design.md, speed 1, no transitions and no new parameters. Then check the console. Verify: an MCP query lists the six states with the right motions, `Locomotion` is still the default state, and the console has no errors.
- [x] 4.2 Update `PlayerAnimation`. Add the optional `combat` reference and cached state hashes, subscribe to `StateChanged`, and call `CrossFadeInFixedTime` per the design table, with no call on `(Recovery, 3)`. Verify: the project compiles, and all EditMode tests are green.
- [x] 4.3 Through MCP, create `Assets/Data/Combat/PlayerComboConfig.asset` from `ComboConfig` and add `PlayerCombat` to the scene's `Player` with that config assigned. Save the scene and check the console. Verify: an MCP query shows `PlayerCombat` on `Player` referencing `PlayerComboConfig`, and the console has no errors.

## 5. Play mode verification and log

- [x] 5.1 Run the full EditMode suite through MCP `tests-run`. Verify: every `ComboTimingsTests`, `ComboStateMachineTests`, `MovementSolverTests` and `HealthTests` test passes, and the result is reported with the counts.
- [x] 5.2 Write the editor checks for the user to run in Play mode in `SampleScene`:
  - single click → A then A_Rec then idle;
  - three timed clicks → A, B, C with no `_Rec` shown;
  - mashing → still at most three attacks;
  - holding W while attacking → no walking, only the short lunges;
  - holding a direction while pressing for the next attack → it faces that way;
  - the `Cancel Combo` context menu mid-swing → blends to idle and moves at once;
  - repeating with a gamepad West button.

  If possible, capture an MCP screenshot of each attack pose. Verify: the steps are listed in the final message, and any screenshots taken are attached.
- [x] 5.3 Append the entry to `docs/ai-log.md`. It covers what was built, the user's decisions (locked movement plus lunge, a facing snap, state-machine timing, recovery only after the last attack, and dodge/jump cancel), the missing `Sword_Regular_C_Rec` and the 0.75 s split, the tests run, and what is still open (tuning values, Play mode feel). Verify: the entry exists and names the user corrections.

## Workflow follow-up

- Tune the chain windows, buffer, lunges and Attack3 split in Play mode, editing `PlayerComboConfig.asset` only.
- Archive with `openspec archive player-attack-combo` after review, so `player-combat` lands in `openspec/specs/` and the `player-movement` and `player-visual` deltas merge.
- Later changes: damage and hitboxes hook onto `AttackStarted` and attack timing, and dodge and jump call `PlayerCombat.Cancel()`.

## 6. Rework: chain through the recovery (Devil May Cry feel)

- [x] 6.1 `ComboTimings.Validate()` accepts a chain window that ends up to `duration + recoveryDuration` and rejects later ones, naming the field. Verify: `ComboTimingsTests` has a rejected case (Attack2 window end 1.6 s) and an accepted case (1.2 s).
- [x] 6.2 `ComboStateMachine` measures the window on the attack timeline across the recovery. A press in the window cuts a running recovery. A press before a window that opens in the recovery is buffered and chains at the window start. A press in `(Recovery, 3)` starts Attack1 at once. The end-of-recovery buffer applies only after a window has closed. Verify: new and updated `ComboStateMachineTests` pass (`PressDuringRecoveryInWindowCutsRecovery`, `PressBeforeWindowOpensInRecoveryIsBuffered`, `EarlyPressAfterWindowClosedIsIgnored`, `PressDuringAttack3RecoveryStartsAttack1`, `Attack3IgnoresPresses`).
- [x] 6.3 `ComboConfig` defaults and `PlayerComboConfig.asset` use windows 0.20 to 0.90 s (Attack1) and 0.25 to 1.00 s (Attack2). Verify: the config validates, the full EditMode suite passes, and the console has no errors.
- [x] 6.4 Update `docs/ai-log.md`. Verify: the entry names this rework and the Play-mode checks still open.
