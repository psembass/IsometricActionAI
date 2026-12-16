# Tasks

## 1. Combo sets in the state machine
- [x] 1.1 `ComboStateMachine`: several timing sets, `Timings`/`ActiveSet`, `PressAttack(set)`, set picked at combo start and kept by a buffered restart, main set for the dash attack and plunge. Verify with EditMode tests for every scenario in the delta that the machine covers.

## 2. Adapters
- [x] 2.1 `PlayerCombat`: optional `testConfig`, `Player/TestAttack` action, validation error names the test config; `Timings` returns the active set.
- [x] 2.2 `PlayerAnimation`: cache animation maps per `MoveData`.
- [x] 2.3 `PlayerMobility`: a test press cuts a dash recovery or a landing.
- [x] 2.4 `InputSystem_Actions.inputactions`: `Player/TestAttack` on `<Mouse>/middleButton`.

## 3. First mocap attack
- [x] 3.1 Export `art-source/mocap/Attack 1.blend` with `tools/blender/export_mocap_edit.py` to `Assets/Art/Animations/Mocap/Attack_1.fbx`; import as Generic, no cameras/lights.
- [x] 3.2 Add the `Attack1_Mocap` state to `Player.controller` (no transitions).
- [x] 3.3 Create `TestComboConfig.asset` from `PlayerComboConfig` with step 1 per design D5.
- [x] 3.4 Assign it on `Player` in `FortArena`; remove `MocapPreviewKey` and the `MocapPreview` state; delete `MocapPreviewKey.cs`. Check the console.

## 4. Verify and document
- [x] 4.1 EditMode tests green; Play mode: middle click hits on frame 14, chains into Attack2; left click unchanged.
- [x] 4.2 `docs/assets.md` and `docs/ai-log.md`.
