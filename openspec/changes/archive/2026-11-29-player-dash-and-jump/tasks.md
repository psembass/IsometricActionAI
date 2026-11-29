# Tasks

Rules for every group: scene, prefab, animator-controller, import-settings and input-actions edits go through the Unity MCP tools only (never YAML), and each edit is followed by a console check. If a step is not possible that way, stop and tell the user what to change in the editor. After each code group, run the EditMode tests through the tests-run tool. Before apply starts, show the user the list of files to create or change and wait for approval (AGENTS.md).

## 1. Dash and jump rules (plain C#, `Game.Movement`)

- [x] 1.1 Add `DashKind` and `DashDirection.Classify(dashDir, facingYaw)` and `DashDirectionTests`. Verify: the tests cover Forward, Back, Left and Right, exactly 45° and 135° counting as sides, no input giving Back, and a non-zero camera yaw.
- [x] 1.2 Add `MobilityTimings` (dash distance, duration, recovery, invulnerability start and end, cooldown, crossfades, jump height, landing, and `Validate()` returning an error naming the field) and `MobilityTimingsTests`. Verify: the tests show the defaults from design D8 are valid, and that each rejection rule in the `player-dash` and `player-jump` specs names its field.
- [x] 1.3 Add `MobilityStateMachine` (phases, `TryDash`, `TryJump`, `EndForAction`, `EndForDashAttack`, `Stop`, `Tick`, outputs and `PhaseChanged`, as in design D1) and `MobilityStateMachineTests`. Verify: the tests cover every case listed in design D10 for the machine, including an exact 4 m sum over uneven ticks, the invulnerability window at 0.1 s and 0.3 s, a cooldown press at 0.2 s being refused and one at 0.5 s accepted, the phase order Rising→Falling→Landing→None, and dt 0 changing nothing.
- [x] 1.4 Add `VerticalMotion.Step(v, g, dt)` (midpoint integration) and `VerticalMotionTests`. Verify: a 1.2 m jump peaks within 0.05 m of 1.2 m at 30, 60 and 144 fps, and the grounded clamp case returns the same displacement as today's code.

## 2. Dash attack in the combo (`Game.Combat`)

- [x] 2.1 Extend `AttackStepConfig` usage: add `ComboTimings.DashAttack`, `DashAttackStep = 4`, `GetStep(4)`, and validation of step 4 without the chain-window rules. Add a serialized `dashAttack` to `ComboConfig` with the defaults from design D3. Add cases to `ComboTimingsTests`. Verify: the new tests show that a hit window ending past 0.5 s is rejected with the dash attack's hit window end named, that a 0–0 chain window is accepted, and that all existing tests still pass unchanged.
- [x] 2.2 Add `ComboStateMachine.StartDashAttack()` and the early returns for step 4 in `PressAttack` and `PressDuringRecovery`. Add `ComboStateMachineDashAttackTests`. Verify: the tests cover entry from Idle and from mid-Attack2, presses during step 4 and its recovery doing nothing, a return to Idle followed by the next press starting Attack1, a 1.5 m lunge over 0.2 s, a hit window from 0.15 s to 0.30 s on its own timeline, and `Cancel` ending it with the hit window closed.
- [x] 2.3 Add `IAttackGate` and `PlayerCombat.SetAttackGate`, and skip `PressAttack` while the gate blocks. Add `PlayerCombat.StartDashAttack()`. Extend the `PlayerHitDetector` gizmo loop to step 4. Verify: it compiles, the full EditMode suite passes, and with no gate set the attack behaviour in Play mode is unchanged (single attack, three-hit chain).

## 3. Config asset and input

- [x] 3.1 Add `MobilityConfig` (ScriptableObject, tooltips, `[Min]` where it applies, `ToTimings()`) and create `Assets/Data/Movement/PlayerMobilityConfig.asset` through the MCP tools. Verify: it compiles, and the asset shows the defaults from design D8 in the Inspector.
- [x] 3.2 Through the MCP tools, add the `Player/Dash` Button action bound to `<Keyboard>/leftShift` and `<Gamepad>/buttonEast`, and remove `<Gamepad>/buttonEast` from `Crouch`. Verify: the actions editor shows Dash with both bindings, Crouch keeps only C, Jump keeps Space and South, and the console is clean.
- [x] 3.3 Update the controls table in `docs/design-doc.md` (Dodge/Dash on Left Shift and East, Jump on Space and South). Verify: the table matches the input asset.

## 4. Adapters: mobility, movement and death

- [x] 4.1 Add `PlayerMobility` (execution order -60; cached actions, controller, movement, combat and health in `Awake`; the per-frame arbitration from design D4; invulnerability written on change and cleared in `OnDisable`; one error and disable on a missing or invalid config; registers itself as the attack gate). Verify: it compiles, and the missing-config case logs exactly one error naming the Player while move and attack still work in Play mode.
- [x] 4.2 Integrate `PlayerMovement` with mobility (dash displacement, no move or turn in recovery and landing, normal steering while airborne, launch speed on takeoff, `VerticalMotion.Step`, `VerticalVelocity` and `Gravity` properties) and add `EnterDeadMode()`. Verify: the full EditMode suite passes, and in Play mode a player without `PlayerMobility` moves, attacks and grounds as before.
- [x] 4.3 Change `PlayerDeath` to call `PlayerMobility.Stop()`, disable `PlayerMobility`, and call `movement.EnterDeadMode()` instead of disabling `PlayerMovement`. Verify: the `PlayerDeath*` tests pass, and in Play mode a ground death still locks input and holds position.
- [x] 4.4 Through the MCP tools, add `PlayerMobility` to the Player in `SampleScene` with `PlayerMobilityConfig` assigned. Verify: the console is clean on Play start. Shift dodges back from idle and travels about 4 m (checked from the transform position before and after through MCP). Space jumps, and the peak Y is about 1.2 m above the start.

## 5. Animation

- [x] 5.1 Configure the `Shield_dash.fbx` import through the MCP tools (rig matching the character, avatar copied from `Character_retargeted_textured_sword`, Loop Time off). Read its clip name and length. Verify: in an isolated preview or Play mode, the clip moves every limb with the sword in the right hand. If the rig does not match, stop and ask the user.
- [x] 5.2 Ask the user for the source, license and tool of `Shield_dash.fbx` and add its row to `docs/assets.md`. Verify: the row names the file, source, license and tool, and nothing is marked TO CONFIRM unless the user says it is unknown.
- [x] 5.3 Through the MCP tools, add to `Player.controller` the `ActionSpeed` float parameter and the states `Dash_Forward`, `Dodge_Back`, `Dodge_Left`, `Dodge_Right`, `DashAttack`, `Jump_Rising`, `Jump_Falling` and `Jump_Landing`, each with its clip, the speed multiplier bound to `ActionSpeed`, no transitions, and Write Defaults like the other states. Verify: the states are listed in the controller, and the console is clean.
- [x] 5.4 Extend `PlayerAnimation`: subscribe to `PhaseChanged`, crossfade per dash kind and jump phase, set `ActionSpeed` from serialized clip lengths (design D6), crossfade to Locomotion on `None`, and map combo step 4 to `DashAttack` with no crossfade at its recovery. Verify: the EditMode suite passes, and in Play mode each dash kind shows its clip (forward, back, left, right, and no input giving back), and a full jump shows the three phases followed by idle or run.
- [x] 5.5 Tune the clip fit. View each new state in Play mode at the default timings. Where the fitted speed looks rushed, trim the clip's import range through the MCP tools, and record the chosen frames in `docs/ai-log.md`. Check that `Sword_Dash_RM` and `Shield_dash` keep the model on the player object, and bake the root XZ into the pose if they do not. Verify: no state shows a T or bind pose, a frozen frame before its phase ends, or the model drifting from the object.

## 6. Dash attack tuning

- [x] 6.1 Tune the dash attack's hit window and hitbox in `PlayerComboConfig` against the blade in `Sword_Dash_RM`, as required for the other attacks. Verify: with the hitbox gizmo on, the box covers the swept blade during the window, and a dash attack into the training dummy removes the configured damage once per swing.

## 7. Integration checks in Play mode and docs

- [x] 7.1 Dash rules check: an orc hit early in a dash costs no HP and the HUD does not change; a hit after the window costs HP; pressing Shift again during the cooldown does nothing; dodging out of Attack2 cancels it without its recovery; holding the opposite direction during a forward dash does not shorten it; a dash into a wall stops at the wall; facing is held through the dash and its recovery.
- [x] 7.2 Dash attack check: attack during a forward dash starts `Sword_Dash_RM` with its lunge; attack during a side or back dodge does nothing; attack in any dash recovery starts Attack1; presses during the dash attack never chain.
- [x] 7.3 Jump check: steering in the air at run speed; attack and Shift in the air do nothing, then or on landing; jumping out of an attack recovery cancels it; attack during the landing starts Attack1 at once; holding Space does not bounce; Space during a dash does nothing; gamepad South and East match Space and Shift.
- [x] 7.4 Death check: kill the player with the `HealthComponent` debug menu at the top of a jump. Confirm that it falls straight down, rests on the ground and plays the death animation, and that Shift and Space do nothing afterwards. Then kill it mid-dash after the invulnerability window and confirm the dash stops. Then confirm the restart flow still works once.
- [x] 7.5 Update `docs/architecture.md` (the mobility machine and its adapter, the attack gate, the frame order with `PlayerMobility` at -60, the dash attack as step 4, midpoint vertical integration, the death gravity fix replacing the known limit, and the single invulnerability writer) and append the task entry to `docs/ai-log.md`. Verify: both files describe the shipped behaviour, including the clip trims from 5.5.

## Workflow follow-up

- Run the full EditMode suite once more, then sync the delta specs and archive the change with the `openspec-archive-change` skill after review.
