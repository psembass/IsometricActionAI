# Proposal

## Why

The arena loop in `docs/design-doc.md` ends at 0 HP, enemies and elites differ by HP, and the HUD shows player and enemy health, yet nothing in the project tracks health or damage. Combat, enemies, dodge and the HUD all need the same model. Building it once, before any of them, keeps the damage rules in a single unit-tested place instead of growing a copy inside each feature.

## What Changes

- Add a plain C# `Health` model with no `MonoBehaviour` dependency: integer max and current HP, `TakeDamage`, `Heal`, `IsDead`, and `Damaged` and `Died` events.
- Add a `DamageInfo` value type carrying the amount, the source, and the attacker's team. It is shaped so later fields (knockback, stagger, hit direction) can be added without breaking callers. None of those fields are added here.
- Add a `Team` enum (`Neutral`, `Player`, `Enemy`) so damage can say who dealt it. `Health` does not filter by team. Friendly-fire rules belong to hit detection.
- Add an `IsInvulnerable` flag on `Health` that blocks damage. Nothing sets it in this change. The dodge change will own the timing of the invulnerability window.
- Add a `HealthConfig` ScriptableObject that holds max HP.
- Add a thin `HealthComponent` MonoBehaviour that builds a `Health` from a `HealthConfig` and exposes `Damaged` and `Died` to other scripts and to the Inspector.
- Define the edge cases as spec scenarios: damage clamps at 0, healing clamps at max, `Died` fires exactly once, no damage or healing after death, and zero or negative amounts are ignored.
- Add EditMode tests for `Health` covering every scenario.

Decisions taken with the user before this proposal:

- HP and damage are integers.
- Invulnerability is a flag now. Timed invulnerability comes later, with the dodge.

## Capabilities

### New Capabilities
- `health`: How an entity's hit points change when it takes damage or is healed, when it dies, and which notifications it raises. It is shared by the player, enemies and training dummies.

### Modified Capabilities
None. `player-movement` and `player-visual` do not change.

## Impact

- New code in `game/Assets/Scripts/Combat/` under namespace `Game.Combat`, inside the existing `Game.Runtime` assembly. It is not `Game.Health`, because that would clash with the `Health` class name (see design D1).
- New tests in `game/Assets/Tests/EditMode/Combat/`, inside the existing `Game.Tests.EditMode` assembly.
- No new packages or assembly references.
- No scene, prefab or committed asset changes. Attaching `HealthComponent` to the player or enemies, and choosing their HP values, belongs to the combat and enemy changes.

**Out of scope:** hit detection, combat, attack damage values, friendly-fire rules, death animation, UI and HUD, respawn and restart, timed invulnerability, knockback and stagger.
