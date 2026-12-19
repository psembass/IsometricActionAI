# Tasks

## 0. Prerequisites
- [x] 0.1 With the owner's OK, archive `test-combo-set` so its requirements are in `player-combat` before this delta removes them.
- [x] 0.2 Ask the owner whether `Attack_3` and `Attack_4` are different animations: they are. `Attack_4_STR` is `Attack LR Sweep` renamed.

## 1. Data model (plain C#)
- [x] 1.1 `AttackStepConfig`: add `extraHits`, `endTurnDegrees` and `endTurnFromFrame` (D6, D7).
- [x] 1.2 `ComboTimings`: move ids 6–10, a successor table, the openers for N and S, `enderRecoveryCuts` (D1–D3). Remove `StepCount`.
- [x] 1.3 Validation, shared by both assets (D5):
  - chain moves need exactly one Chain window;
  - the Hit window count must equal 1 + the extra hits;
  - the turn frame must lie inside the move;
  - no negative knockback.
- [x] 1.4 `ComboConfigBase`. `ComboConfig` derives from it and builds the linear tree. New `ComboTreeConfig`.
- [x] 1.5 EditMode tests: the validation scenarios in the player-combat delta, and the old configuration building 1 → 2 → 3.

## 2. State machine
- [x] 2.1 `ComboStateMachine`:
  - `AttackButton` presses, with `PressAttack()` pressing Normal;
  - successor lookup;
  - a buffered press that keeps its button;
  - ender rules and `enderRecoveryCuts`;
  - remove the combo sets.
  Update the existing tests that used sets. `ComboTestSetTests.cs` is renamed `ComboTreeStateMachineTests.cs` and rewritten for the tree.
- [x] 2.2 Multi-hit:
  - every Hit window as a boundary;
  - a new `SwingId` per window;
  - `HitIndexThisTick`.
- [x] 2.3 End turn: `MoveEndTurn(degrees)` on recovery end, and on a cancel or forced end at or after the turn frame.
- [x] 2.4 EditMode tests: one per scenario of the tree, ender, buffer, multi-hit and turn requirements.

## 3. Adapters
- [x] 3.1 `InputSystem_Actions.inputactions`: rename `Player/TestAttack` to `Player/StrongAttack` (middle button only).
- [x] 3.2 `PlayerCombat`:
  - `config` typed `ComboConfigBase`;
  - read both actions;
  - remove `testConfig`;
  - validation errors name the move.
- [x] 3.3 `PlayerHitDetector`: take the hit values of `HitIndexThisTick`.
- [x] 3.4 `PlayerAnimation`: moves 6–10 play through their move animation data (animator state names come from the asset, so no code constants). Crossfade 0 to idle/run, or into a restart, after an end turn.
- [x] 3.5 `PlayerMovement`: apply `MoveEndTurn` as an immediate facing change.
- [x] 3.6 `PlayerMobility`:
  - a Strong press cuts a dash recovery or a landing into S;
  - a Strong press during a dash's movement is ignored;
  - either button cuts a dash-attack or plunge recovery.
- [x] 3.7 Check the other step readers (`PlayerGuard`, `GuardStateMachine`, `MovementSolver`, `PlungeImpactFeedback`, debug views) for `StepCount` or `step + 1` assumptions.

## 4. Content
- [x] 4.1 Let Unity import `Attack_4_STR.fbx` (Generic, no cameras or lights). Confirm its length is 102 frames. Cameras and lights are also turned off on the other three STR clips.
- [x] 4.2 Through MCP: add the animator states `Combo_N1` … `Combo_NNNS` to `Player.controller` (no transitions). Check the console.
- [x] 4.3 Create `Assets/Data/Combat/PlayerComboTreeConfig.asset` with the frame data and placeholder hit values of design D9.
- [x] 4.4 Through MCP: assign it on the player in every scene with a player (FortArena, Dungeon, SampleScene). Check the console.

## 5. Verify and document
- [x] 5.1 EditMode tests green.
- [ ] 5.2 Play mode, against the training dummy:
  - every combo in the tree;
  - enders cannot be cut;
  - NNNS hits twice;
  - NS hits front then back and leaves the player facing backward with no visual pop;
  - reassigning `PlayerComboConfig` restores the old combo.
- [x] 5.3 `docs/assets.md` (the new clips) and `docs/ai-log.md`.

## 6. Playtest feedback
- [x] 6.1 Chains never cut the active phase: the next move starts no earlier than the running attack's active end; a press in the Chain window during the active phase is remembered and fires then. EditMode tests for the new scenarios.
- [ ] 6.2 Owner Play mode check: fast clicking no longer speeds up the combo.
