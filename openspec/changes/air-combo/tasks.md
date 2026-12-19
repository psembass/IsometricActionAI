# Tasks

## 1. Combo (plain C#)
- [x] 1.1 `ComboTimings`: steps `AirAttack1Step = 11` and `AirAttack2Step = 12`, optional in `CreateTree`; successors as in D1; names; `HasAirCombo`.
- [x] 1.2 `ComboStateMachine`: `StartAirAttack()`, `PlungeRequested` raised before going idle (D2), and no restart from an air move.
- [x] 1.3 `ComboTreeConfig`: `airAttack1` and `airAttack2` fields with the D6 defaults. `PlayerCombat`: `StartAirAttack()`, `HasAirCombo`, `PlungeRequested`.
- [x] 1.4 EditMode tests for the player-combat scenarios.

## 2. Mobility (plain C#)
- [x] 2.1 `MobilityTimings` and `MobilityConfig`: `airAttackFallSpeed` (default 0), validated not negative.
- [x] 2.2 `MobilityStateMachine`: the `AirAttack` phase, `TryAirAttack()` once per jump, `EndAirAttack()`, `TryPlunge()` from AirAttack, landing during AirAttack, and `HeldVerticalVelocity`.
- [x] 2.3 EditMode tests for the player-jump scenarios, plunge included.

## 3. Adapters
- [x] 3.1 `PlayerMobility`: press routing (D4), the consumed-press gate, ending AirAttack when the combo goes idle, `PlungeRequested` → plunge, landing → `ForceEnd`.
- [x] 3.2 `PlayerMovement`: use `HeldVerticalVelocity` (plunge or air attack).
- [x] 3.3 `PlayerAnimation`: no locomotion blend when the combo goes idle in an air phase.

## 4. Content (through MCP)
- [x] 4.1 Sub-clips `AirAttack_A` (0–52) and `AirAttack_B` (12–68) in the two importers, not looping.
- [x] 4.2 Animator states `Combo_Air1` and `Combo_Air2`.
- [x] 4.3 `PlayerComboTreeConfig.asset`: air moves with segments and markers (D6). Validate it.

## 5. Verification
- [x] 5.1 EditMode tests all pass.
- [x] 5.2 Play mode (scripted input in SampleScene; how it looks is for the owner's playtest): N N N in the air, S in the air, a single air attack then falling, a second press in the same jump plunging.
- [x] 5.3 `docs/assets.md` and `docs/ai-log.md`.
