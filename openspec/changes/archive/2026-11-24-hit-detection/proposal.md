# Proposal

## Why

The player can swing a three-attack combo (`player-combat`) and entities can take damage (`health`), but nothing connects the two: a sword swing passes through everything. Hit detection is the last piece needed before enemies, because every later combat feature (enemy attacks, knockback, hit-stop, hit reactions) builds on "this swing hit that target".

## What Changes

- Each attack gets a **hit window** on its own timeline, run by the existing `ComboStateMachine` (not animation events). A cut by the next attack or a cancel closes the window at once.
- Each attack gets a **hitbox**: an oriented box placed relative to the player's position and facing, with its own size, offset and damage. Default damage is 10 / 10 / 25, so the finisher is stronger.
- All new per-attack values (hit window start and end, damage, hitbox center and size) live in the existing `ComboConfig` ScriptableObject (`PlayerComboConfig.asset`) next to each attack's timings, and are validated with them.
- Targets are found with a **physics overlap query** each frame the hit window is active (decided with the user over trigger colliders).
- A **hurtbox** component links a collider to a `HealthComponent` and a team. Colliders without one are ignored.
- **Team filter**: an attacker never hits itself or its own team. Each target is hit **at most once per swing**, however many colliders it has or frames it overlaps.
- The hit rules (team filter, once-per-swing tracking, choosing which candidates are hit) are plain C# with EditMode tests and no physics.
- A **training dummy**: a static capsule with health and a hurtbox that logs every hit it takes to the console.
- **Editor-only Gizmos** draw each attack's hitbox, and the active one is drawn filled during Play mode (decided with the user).

Out of scope: enemy attacks, knockback, hit-stop, VFX and SFX, hit reactions, and player death.

## Capabilities

### New Capabilities
- `hit-detection`: how an active attack finds targets in its hitbox, which targets it may hit (team and self rules), the once-per-swing rule, the damage it applies, the hurtbox that makes an object hittable, the training dummy and the hitbox debug drawing.

### Modified Capabilities
- `player-combat`: each attack now has a hit window on its timeline, and the combo configuration gains per-attack hit window, damage and hitbox values with validation rules.

## Impact

- **Code (`Game.Combat`)**: `AttackStepConfig`, `ComboConfig`, `ComboTimings` and `ComboStateMachine` extended. New plain C# hit rules, plus new thin `Hurtbox`, `PlayerHitDetector` and `TrainingDummy` components.
- **Assets**: `PlayerComboConfig.asset` gets hit values. New `DummyHealthConfig.asset` and a `TrainingDummy` prefab. A dummy instance is added to `SampleScene` through MCP.
- **Tests**: new EditMode tests for hit windows, validation and hit rules. Existing combo tests must keep passing unchanged.
- **Dependencies**: none. Uses built-in physics queries only and stays WebGL-safe (non-allocating query, no threads).
