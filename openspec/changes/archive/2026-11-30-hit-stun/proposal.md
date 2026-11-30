# Proposal

## Why

Hits don't change what the target does yet. The player's attacks only take HP off an orc, and the orc finishes its swing anyway. An orc's hit only takes HP off the player, who keeps attacking. A short stun on a landed hit gives hits weight and rewards landing the first blow, and the design doc already plans it ("can be staggered"). Stuns on the player need hard rules, so that several orcs, or one fast orc, can never keep the player stunned until it dies.

## What Changes

- A non-lethal player hit that removes HP **stuns the orc**. The running swing is cancelled with no damage, and the orc stops moving and turning while it plays its hit animation. Each attack has its own stun time (Attack3 and the dash attack stun longest), and each enemy type scales the stun it takes (the Destroyer takes a shorter stun than the Assassin; a scale of 0 means it is never stunned).
- After a stun ends, the orc **waits a post-stun delay** before it can swing again (the Assassin 0.5 s, the Destroyer 0.3 s). Its AI runs as normal meanwhile, so it can turn and chase. This gives the player time to finish a combo.
- A non-lethal orc hit that removes HP **stuns the player** for that orc's configured stun time (the Assassin's is shorter than the Destroyer's). The stun cancels the combo, and while it lasts, move, attack and jump input is ignored. The player plays the new hit-chest animation.
- **No stun lock on the player**, from two rules together:
  - a hit during a stun deals damage but does not extend or restart the stun;
  - after a stun ends, the player cannot be stunned again for a configured immunity time (hits still deal damage).
- A stunned player **cannot dash** either: Dash presses are dropped like attack and Jump presses. The player escapes a hit by dashing before it lands, or acts again after the stun.
- **Stuns stay short**: every stun the player takes is capped at a configured maximum. An EditMode test checks that each orc's stun on the player is shorter than the gap between that orc's hits.
- **BREAKING (spec)**: enemy-attack's rule that the player's hits can never interrupt an orc's swing is replaced. Now a stun cancels any running swing. A per-attack way to resist a stun, for the Destroyer's planned heavy attack, is left to a later change.
- A hit carries its stun time on the damage it applies, next to its amount, source and team.

## Capabilities

### New Capabilities
- `enemy-stun`: when a player hit stuns an enemy, how long the stun lasts (the attack's stun time × the enemy's scale), what the enemy does while stunned, how later hits extend it, how it ends, and the post-stun delay before the next swing.
- `player-stun`: when an enemy hit stuns the player, what is blocked during the stun, the cap, the immunity after a stun, the hit animation, and the stun's configuration.

### Modified Capabilities
- `enemy-ai`: adds the Stunned state to the states an enemy can be in.
- `enemy-attack`: a stun now cancels a running swing; each swing's configuration adds its stun on the player.
- `enemy-hit-feedback`: the hit animation now also plays for a hit that stuns an enemy during its swing.
- `health`: damage also describes a stun time, which does not change how much HP is removed.
- `hit-detection`: a hit carries its attack's stun time.
- `player-combat`: each attack's configuration adds a stun time, which is validated; a stun ends the combo and blocks attack presses.
- `player-dash`: Dash presses are ignored while the player is stunned.
- `player-jump`: Jump presses are ignored while the player is stunned.
- `player-movement`: move input is ignored while the player is stunned.

## Impact

- **Code (plain C#)**:
  - `DamageInfo` gains an optional stun field.
  - New `PlayerStunState` (stun, immunity, cap) and `EnemyStunState` (stun timer, extension).
  - `EnemyAiStateMachine` gets a Stunned state.
  - `AttackStepConfig`/`ComboTimings` get stun times and their validation.
  - `EnemyAttackSettings` gets the player stun time.
  - `EnemyStunSettings` gets the stun scale and the post-stun delay; `EnemyAttackTimeline` can raise its cooldown.
- **Code (adapters)**:
  - new `PlayerStun` and `EnemyStun` MonoBehaviours.
  - `PlayerHitDetector`/`HitScanner` pass the stun time through.
  - `EnemyAi`, `EnemyAttack`, `EnemyHitFeedback`, `PlayerCombat`, `PlayerMobility`, `PlayerMovement` and `PlayerAnimation` respect the stun.
- **Assets**:
  - new `PlayerStunConfig` and per-orc `EnemyStunConfig` ScriptableObjects;
  - new fields on `PlayerComboConfig` and both orcs' attack configs;
  - a `Hit` state in `Player.controller` that uses `Art/Animations/hit-chest.fbx`, which also goes into `docs/assets.md`.
- **Scene/prefabs**: add the stun components to the player and the orc prefabs, through MCP tools only.
- **Dependencies**: no new packages.
