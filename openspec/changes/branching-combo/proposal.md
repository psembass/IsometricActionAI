# Proposal

## Why

The mocap attacks are recorded and edited: four normal attacks (`Attack_1`–`Attack_4`) and four strong attacks (`Attack_1_STR`–`Attack_4_STR`). The current combo is a fixed chain of three attacks on one button, and the test set (`test-combo-set`) only let one mocap clip at a time be tried on middle click. The game's combat should now get a real combo tree with two buttons: a chain of normal attacks that the player can end at any point with a strong finisher, and each ending looks and plays differently.

## What Changes

- **Two attack inputs.**
  - Normal attack (N): left click and gamepad West, as today.
  - Strong attack (S): middle click. The test set's `Player/TestAttack` action is renamed `Player/StrongAttack`.
- **A combo tree replaces the fixed three-step chain:**

  | Input | Moves | Clip |
  |---|---|---|
  | N N N N | N1 → N2 → N3 → N4 | `Attack_1`–`Attack_4` |
  | N N N S | N1 → N2 → N3 → NNNS | `Attack_4_STR`, one press with two hits |
  | N N S | N1 → N2 → NNS | `Attack_3_STR`, a heavy finisher |
  | N S | N1 → NS | `Attack_2_STR`, hits in front then behind, and the player ends facing backward |
  | S | S | `Attack_1_STR`, slower and stronger |

- **N1, N2 and N3 each have one Chain window,** in which either button picks the next move.
- **Enders.** N4 and every strong attack end the combo. Their recovery always plays out. Only a press buffered near its end starts the next combo.
- **A move may have several Hit windows,** each with its own damage and hitbox. A target can be hit once per Hit window, so NNNS and NS can hit the same enemy twice.
- **A move may turn the player's facing when it ends.** NS turns it 180°.
- **New configuration asset.** The tree is authored in `PlayerComboTreeConfig.asset`, read from each clip's Blender markers. Damage, hitbox, lunge, stun and Chain-window values start as placeholders, to be tuned in Play mode.
- **The old three-step combo stays as a fallback.**
  - `PlayerComboConfig.asset` and its type are kept.
  - Assigned on the player instead of the tree, it plays N1 → N2 → N3 on left click as before, with no strong attacks.
- **The test combo set is removed.** This covers the second set in the state machine, the `testConfig` field and its validation. `TestComboConfig.asset` is left on disk until the owner agrees to delete it.
- **Out of scope:**
  - a gamepad binding for the strong attack (North and East are taken);
  - S as a follow-up to N4;
  - new dash-attack or plunge behaviour beyond letting S cut their recoveries.

## Capabilities

### Modified Capabilities
- `player-combat`: the combo tree, two inputs, enders, multi-hit moves, the end-of-move turn, the fallback configuration, and the removal of the test set.
- `hit-detection`: one hit per target per Hit window instead of per swing, and a hitbox per Hit window.

## Impact

- Code:
  - `ComboStateMachine`: a tree of moves instead of step + 1, a press carries its button, and the combo sets are removed.
  - `ComboTimings`, `AttackStepConfig` (extra hits, end turn) and a new `ComboTreeConfig`.
  - Adapters: `PlayerCombat`, `PlayerHitDetector`, `PlayerAnimation`, `PlayerMobility`, and the debug views that read step numbers.
- Data:
  - new `PlayerComboTreeConfig.asset`, assigned on the player in every scene that has one;
  - new animator states for the eight moves in `Player.controller`;
  - the `Player/StrongAttack` action;
  - `Attack_4_STR.fbx` imported.
- Tests: the existing combo EditMode tests keep running on a linear tree built from the old configuration. New tests cover branching, enders, multi-hit and the turn.
