# Tasks

Each group is one reviewable change. Per AGENTS.md: list the files you will touch and get approval before each group, run the EditMode tests after it, give the Unity verification steps, and append to `docs/ai-log.md`.

## 1. Move model (plain C#, no behaviour change)

- [x] 1.1 Add `FrameTime` (Fps = 60, `ToSeconds`, `FromSeconds` with nearest/ties-up rounding) and verify with EditMode tests: 18 → 0.3 s, 0.375 s → 23, 0.48 s → 29.
- [x] 1.2 Add `MoveWindowType` (explicit values Hit=0 … Armor=4), `MoveWindow`, `MovePhase` and `MoveData` in `Game.Combat.Moves`. Verify they compile and serialize in a throwaway Inspector test SO, which is not committed.
- [x] 1.3 Add the `MoveTimeline` queries (phase at time, phase boundaries, window open at time, first window of a type). Verify with EditMode tests for the move-timing "Phase sequence", "Long frame crosses a phase" and "Window bounds" scenarios.
- [x] 1.4 Add `MoveValidator` covering every move-timing rejection rule plus negative hitstop. Verify with one EditMode test per rule, checking that the error names the move and field, plus the "Zero-length active without a hit" acceptance.

## 2. Player combo on move data (migration)

- [x] 2.1 Rework `AttackStepConfig`/`AttackHitConfig`/`ComboConfig`/`ComboTimings` to hold `MoveData` plus lunge/stun frames, damage and hitbox, with buffer and crossfades in frames. Rename the old serialized fields and remove the clip-length tooltips. Validation combines `MoveValidator` with the combo rules from the player-combat delta. Verify by porting `ComboTimingsTests`/`ComboConfigTests` to frames, all green.
- [x] 2.2 Point `ComboStateMachine` at move-derived boundaries (D3). Split `Cancel` into `TryCancel` (needs an open Cancel window) and `ForceEnd` (death and stun). Update the call sites in `PlayerMobility`, `PlayerDeath` and `PlayerStun`. Verify by porting `ComboStateMachineTests`, `ComboStateMachineHitTests` and `ComboStateMachineDashAttackTests` to the D-table values, plus new tests for "Cancel refused outside the Cancel window" and the Attack3 frame-50 restart.
- [x] 2.3 Migrate `PlayerComboConfig.asset` to the design D-table: every move gets a Cancel window 0–total and hitstop 0. Verify that `PlayerComboConfigTests` (ported) pass and that the Inspector shows the table values. In Play mode, check that a single Attack1, the 3-hit chain, a dash attack and a dash-cancel feel unchanged against the previous build.

## 3. Enemy swing on move data (migration)

- [x] 3.1 Rework `EnemyAttackConfig`/`EnemyAttackSettings` to a `MoveData` swing plus cooldown and player-stun frames. Replace `MinWindUp` with `MinStartupFrames = 15` and `MinActive` with 1 frame. A window error disables the swing (as an invalid hitbox does). Verify by porting `EnemyAttackSettingsTests`/`EnemyAttackConfigTests`, plus a test for "Hit window outside the active phase".
- [x] 3.2 Make `EnemyAttackTimeline` take its phase lengths from the move and its cooldown from frames. Verify by porting `EnemyAttackTimelineTests` and `EnemyAttackTimelineRaiseCooldownTests` to the frame values (Assassin 29/5/17/36, Destroyer 48/11/84/72).
- [x] 3.3 Migrate `OrcAssassinAttackConfig.asset` and `OrcDestroyerAttackConfig.asset` to the D-table. Verify that the EditMode tests pass, including the existing hitbox-reaches-range test. In Play mode, check that an orc's swing hits at the same moment as before.

## 4. Move animation (markers and per-phase speed)

- [x] 4.1 Add `MoveClipSegment`, the markers and `MoveAnimationData` to `MoveData`, and a plain-C# `MoveAnimationMap` (built from clip lengths and frame rates) with marker validation. Verify with EditMode tests for the move-animation scenarios: contact at 0.3 s with speed ≈ 0.67, retiming, speed 1 when matched, two-segment recovery, out-of-order markers and missing clip.
- [x] 4.2 Drive `PlayerAnimation` from the map for Attack1–3 and the dash attack: crossfade on segment change, set `animator.speed` every frame, reset it to 1 on exit, and keep `ActionSpeed` at 1 for the dash attack. Verify in Play mode with Animator window open: `_Rec` is shown only when not chained, and Attack3/the dash attack don't restart.
- [x] 4.3 Drive the orc Attack animation from the map in `EnemyAttack`. Measure both orc Attack clip lengths and frame rates, and note them in `docs/ai-log.md`. Verify in Play mode that the swing looks as before and the contact pose matches the hit.
- [x] 4.4 Set the clip references and markers in the three config assets per design D4. Do it through MCP if `ai-game-developer` is connected, otherwise give the user exact Inspector steps. Verify that the console has no marker errors on Play, and that a stepped (paused, frame-advance) Attack1 shows blade contact on frame 14.

## 5. Hitstop

- [x] 5.1 Add `HitstopClock` (`Begin` keeps the max, `Filter(dt)` consumes hitstop first). Verify with EditMode tests: no stacking, leftover pass-through, a paused tick (dt = 0) doesn't count down, and 0 frames is a no-op.
- [x] 5.2 Add `HitstopFrames` to `DamageInfo`. Add a `HitstopComponent` on the player and the orc prefabs (via MCP or inspector steps). Feed `PlayerCombat`/`EnemyAttack` ticks through `Filter`, and start both clocks in the hit path when HP is removed, with the attacker once per tick. Verify with EditMode tests on the hit-path helper: both sides begin, nothing begins for an invulnerable target, and three targets start one attacker hitstop.
- [x] 5.3 Zero `animator.speed` while in hitstop, in both presenters. Verify in Play mode by temporarily setting Attack3 hitstop to 6 frames (not committed): both sides freeze, a second orc keeps moving, and the buffered press survives.

## 6. Invulnerability and Armor windows

- [x] 6.1 Make `Health` invulnerability source-counted, and keep the dash path working through the existing setter. Verify that `HealthTests` and the dash invulnerability tests still pass, plus a new two-source overlap test.
- [x] 6.2 Apply Invulnerability windows from `PlayerCombat`, and add `IMoveStateSource` (`CurrentPhase`, `IsArmored`, `InHitstop`) on `PlayerCombat`/`EnemyAttack`. Make `EnemyStun`/`PlayerStun` skip the stun while armored. Verify with EditMode tests on the plain-C# stun decisions for the enemy-stun and player-stun "Hit during an Armor window" scenarios, and on window closure when a move is cut short.

## 7. Phase debug view

- [x] 7.1 Add a `Debug` action map with `TogglePhaseView` (F3) to `InputSystem_Actions.inputactions` (regenerating the wrapper if one is used), and a `PhaseDebugColors` SO asset. Verify that the asset opens in the Input Actions editor without errors.
- [x] 7.2 Add `PhaseDebugToggle` and `MovePhaseDebugView`, both behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. Switch `EnemyHitFeedback` to get-modify-set on its property block. Add the view to the player and orc prefabs through MCP or inspector steps. Verify in Play mode: F3 tints by phase (white during a temporary hitstop), and turning it off mid-flash leaves the flash intact. Then confirm a non-development WebGL build compiles without the types.

## 8. Timing rules

- [x] 8.1 Add the `CombatTimingRules` SO and `Assets/Data/Combat/CombatTimingRules.asset` (18/4). Verify that the asset exists with those values.
- [x] 8.2 Add rules EditMode tests over the real assets: enemy startup ≥ reaction + dodge startup + margin (dodge startup read from `MobilityConfig`, rounded up), min telegraph 15, every move asset passes `MoveValidator`, and rule values are not negative. Each failure message names the asset, the move and the numbers. Verify that the tests pass, and that temporarily setting the Assassin startup to 20 fails with "requires 22" (reverted).

## 9. Integration and docs

- [x] 9.1 Run the full EditMode suite and confirm everything passes. Then do one Play-mode run of a full wave (combo, dash attack, dash-cancel, orc swings, stuns, death) and compare its feel against the previous commit.
- [x] 9.2 Check the asset values against the design D-table once, and record the result in `docs/ai-log.md`, along with any rounding notes and the orc clip lengths.
- [x] 9.3 Update `docs/design-doc.md` §4.1 only if the implementation differs from it, and verify that the doc still matches the specs.

## Workflow follow-up

- Sync the delta specs and archive the change after review (`openspec-archive-change`).
