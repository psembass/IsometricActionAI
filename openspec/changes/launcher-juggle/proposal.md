# Proposal

## Why

The strong attack S now uses an uppercut animation. The owner wants it to launch the enemy, so the player can jump after it and keep hitting the enemy in the air with the air combo. That gives the moveset a juggle, in the style of Devil May Cry's launcher.

## What Changes

- **S launches.** A hit from S lifts a living enemy to about the player's jump height (2.0 m), holds it at the top for a moment, then lets it fall.
- **Air attacks hold.** AirAttack1 and AirAttack2 pause an airborne enemy's fall for a short hold, so it hangs while the player keeps hitting it. This matches how the player hangs during the air combo.
- **The plunge slams.** The plunge's hit drives an airborne enemy straight down. Its hitbox grows upward so it reaches an enemy hanging at jump height.
- **Airborne enemies are helpless.** An airborne enemy is stunned until it lands, and then for a short landing stun. It neither moves nor attacks. A lethal hit drops the body to the ground before it sinks.
- **Airborne enemies lie flat.** A launched enemy plays its death clip into a lying-flat pose and holds it. After landing, it plays the clip backwards to get up. Hits in the air flash and shake it, but don't play the standing hit reaction.
- **Per-type tuning.** Each enemy type has a launch scale (0 = cannot be launched), a rise time, a hang at the top, its fall gravity, a slam speed and a landing stun. An open Armor window blocks a launch, as it blocks knockback.
- **Tuning changes.** S's knockback drops from 1.5 m to 0.5 m, so a launched enemy stays within jumping reach.
- The player's jump is unchanged. S's Cancel window already covers the whole move, so Jump can cut S's recovery.

## Capabilities

### New Capabilities
- `enemy-airborne`: how an enemy is launched, held, slammed and lands, how it looks and what it can do while airborne.

### Modified Capabilities
- `player-combat`: combo attacks can carry a launch, a hold or a slam, and these are validated.
- `enemy-hit-feedback`: an enemy that is airborne or getting up doesn't play the Hit animation.

## Impact

- Code:
  - `DamageInfo` and `HitScanner` carry the air effect of a hit.
  - `AttackStepConfig` and `ComboTimings` add the effect fields and their validation.
  - New plain C# `AirborneMotion` and a thin `EnemyAirborne` adapter.
  - `EnemyStunConfig` and `EnemyStunSettings` get the airborne tuning.
  - `EnemyStun` holds the stun until landing, and `EnemyDeath` drops the body first.
- Data:
  - `PlayerComboTreeConfig`: S launches, the air moves hold, and the plunge slams with a taller hitbox.
  - The two orc stun configs get airborne tuning.
- Prefabs: the two orc prefabs get `EnemyAirborne`, added through MCP.
- Animators: two new states per orc controller, `Launched` and `GetUp`, both reusing the orc's own death clip. No new clips and no new packages.
