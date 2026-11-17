# Tasks

## 1. Project structure

- [ ] 1.1 Add `game/Assets/Scripts/Game.Runtime.asmdef` (runtime assembly, no platform overrides) and `game/Assets/Tests/EditMode/Game.Tests.EditMode.asmdef` (Editor-only, references `Game.Runtime` and the Unity test runner, with `UNITY_INCLUDE_TESTS` as a define constraint); verify both import with no console errors and that the EditMode assembly appears in Window > General > Test Runner.
- [ ] 1.2 Create `game/Assets/Scripts/Movement/` and `game/Assets/Tests/EditMode/Movement/` in namespace `Game.Movement`, leaving the root assets folder for Unity's tutorial scripts untouched; verify the project compiles and the folders show up under the new assemblies.

## 2. Movement solver

- [ ] 2.1 Implement camera-relative direction and speed handling in `MovementSolver` (input rotated by yaw, magnitude clamped to 1, multiplied by max speed); verify `MovesAlongCameraForward`, `Yaw90RotatesMovement`, `DiagonalSpeedIsClamped` and `PartialDeflectionScalesSpeed` pass in the EditMode Test Runner.
- [ ] 2.2 Implement the immediate stop for zero and cancelling input; verify `ZeroInputStopsImmediately` asserts zero velocity on the first zero-input step, and `OppositeKeysCancel` asserts no positional change over several further steps.
- [ ] 2.3 Verify device parity at the solver boundary with `KeyboardAndStickAgree`, which feeds `(0, 1)` for both a keyboard forward press and a fully deflected stick and asserts identical velocity.
- [ ] 2.4 Drive every solver test at a fixed 1/60 s step so the assertions are in simulated time; verify the whole `MovementSolverTests` fixture is green in one run and fails if the max-speed default is changed to 1.

## 3. Facing

- [ ] 3.1 Implement shortest-arc, constant-rate turning toward the movement direction at `turnDegreesPerSecond`; verify `ReversalCompletesWithin100ms` (180 degrees in at most 6 steps) and `QuarterTurnWithin50ms` (90 degrees within 3 steps) pass.
- [ ] 3.2 Keep the previous facing while input is zero; verify `FacingHeldWhileIdle` passes and that the same test fails when the idle branch is removed.

## 4. Scene wiring

- [ ] 4.1 Implement `PlayerMovement : MonoBehaviour` that reads the existing `Player/Move` action once per update, enables and disables the action map in `OnEnable`/`OnDisable`, caches the camera `Transform` in `Awake`, and applies the solver result through `CharacterController.Move`; verify in Play mode that WASD and the gamepad left stick both move the character and that releasing input stops it in the same frame.
- [ ] 4.2 Add a player capsule with a `CharacterController` and `PlayerMovement` to `SampleScene` by hand in the editor, with `maxSpeed` 6, `turnDegreesPerSecond` 1800 and `fallbackYawDegrees` 0; verify the inspector shows those defaults and that diagonal movement in Play mode does not visibly outrun straight-line movement.
- [ ] 4.3 Append the session entry to `docs/ai-log.md` covering what was built, how it was verified, and anything left open; verify the entry names the tests that were run and the manual steps performed.

## 5. Integration checks

- [ ] 5.1 Run the full EditMode suite from the Test Runner; verify every test passes and the console shows no errors or warnings from `Game.*` code.
- [ ] 5.2 Run the Play-mode check twice, once with `fallbackYawDegrees` 0 and once with 90, and verify that forward input moves the character toward the top of the screen in both cases; record both results in `docs/ai-log.md`.

## Workflow follow-up

- Review the proposal, spec delta, design and tasks with the developer before any implementation starts.
- After implementation is verified, archive the change with `openspec archive player-movement` so the `player-movement` capability lands in `openspec/specs/`.
