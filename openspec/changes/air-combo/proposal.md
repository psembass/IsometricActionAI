## Why

In the air, every attack press starts the plunge today. The owner made two air sword clips (`Sword_Regular_A_Jump_air_Remix`, `Sword_Regular_B_Jump_air_Remix`) and wants a short air combo before it: two air attacks and then the plunge on the third normal press. A strong press in the air goes straight to the plunge. The plunge was built without a spec, so this change also writes down its rules.

## What Changes

- Two new combo moves, **AirAttack1** and **AirAttack2**, only in the combo tree configuration. They have their own frame data, hits and clip segments, like every other move.
- **In the air (Rising or Falling):**
  - The first normal press of a jump starts AirAttack1. AirAttack1 chains to AirAttack2 on a normal press, and AirAttack2 chains to the plunge.
  - A strong press, in the air or in either air attack's chain window, starts the plunge.
  - The player hangs, with no vertical motion, while an air attack runs. When it ends without a chain, the player falls.
  - The air combo can be used once per jump. Later normal presses in that jump start the plunge, as today.
- A new mobility phase **AirAttack** holds the vertical motion. Touching the ground during an air attack ends it and the jump lands.
- The linear fallback config has no air moves, so it keeps today's behavior: a normal press in the air plunges, and a strong press does nothing.
- Content: the two clips are trimmed to one sub-clip each, with two new animator states, and the air moves are added to `PlayerComboTreeConfig`.

## Capabilities

### New Capabilities
None.

### Modified Capabilities
- `player-combat`: the air combo moves, their chain into the plunge, and their place in the combo configuration.
- `player-jump`: attack presses in the air start the air combo or the plunge instead of being ignored. The plunge itself is specified here.

## Impact

- Code:
  - `ComboTimings`, `ComboStateMachine`, `ComboTreeConfig`, `PlayerCombat`;
  - `MobilityStateMachine`, `MobilityTimings`, `MobilityConfig`, `PlayerMobility`;
  - `PlayerMovement` (held vertical velocity) and `PlayerAnimation` (no idle blend while airborne).
- Assets:
  - the import settings of the two air clips;
  - `Player.controller`;
  - `PlayerComboTreeConfig.asset`.
- Tests: new EditMode tests for the combo and mobility machines.
