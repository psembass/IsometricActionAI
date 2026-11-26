# Proposal

## Why

The two orcs can be hit and killed, but they stand still, so there is nothing to fight yet. The scope (M6) needs enemies with AI state machines. The first step is the smallest useful behaviour: notice the player, chase them, and stop in attack range. Enemy damage, telegraphs and stagger come later and can build on this state machine.

## What Changes

- A plain C# enemy state machine with the states **Idle, Chase, Attack, Dead**. Transitions are decided by the horizontal distance to the player against three radii: an aggro radius, a lose-aggro radius (larger, so the enemy does not flicker at the edge) and an attack range. Dead is final.
- **Attack is a placeholder.** The enemy stands still and turns to face the player. It deals no damage and does not play the attack clip.
- Movement toward the player on a baked NavMesh, so enemies walk around baked obstacles and steer around each other. Each orc gets a navigation agent that moves it. The AI's own code decides the state and turns the orc at a limited rate. Both approaches the user was offered (direct steering and NavMesh) are compared in `design.md`. **The user chose NavMesh.**
- A way for enemies to find the player without `Find*` calls: the player gets a small target marker that registers itself.
- Per-enemy tunables (move speed, acceleration, turn speed, aggro radius, lose-aggro radius, attack range) in a new `ScriptableObject`, with one asset for the Orc Assassin and one for the Orc Destroyer. The Assassin is faster and more agile; the Destroyer is slower and has a longer reach.
- Animator: each orc controller gets a `Moving` bool with Idle ↔ Move transitions, so the orc plays its run clip while chasing and its idle clip otherwise.
- The AI enters Dead when the orc's health dies, in the same frame, and stops moving and turning, so it never fights the death sink in `EnemyDeath`.
- EditMode tests for every state machine transition and for the facing, re-path and config rules.

Out of scope: dealing damage, enemy attack animation and telegraphs, stagger from hits, group behaviour beyond the agents' built-in avoidance (surrounding, flanking), patrols, line of sight, moving obstacles and rebaking the NavMesh at runtime.

Decisions made with the user:
1. Movement uses the NavMesh, not direct steering.
2. An enemy loses interest when the player gets beyond its lose-aggro radius.

## Capabilities

### New Capabilities
- `enemy-ai`: how an enemy decides what to do about the player (Idle, Chase, Attack, Dead), how it moves and turns toward them, how it finds its target, its per-type tuning, and which animation it shows for each state.

### Modified Capabilities
- `enemy-visual`: the orc prefabs may now hold the AI and one navigation agent (both were forbidden), and each orc controller gains a `Moving` parameter with Idle ↔ Move transitions.

## Impact

- **New code** in `Game.Enemies` (`game/Assets/Scripts/Enemies/`): the state machine, a facing solver, a re-path rule, settings and their validation, the AI config `ScriptableObject`, the AI adapter, and the target marker and its registry.
- **New assets** in `game/Assets/Data/Combat/`: `OrcAssassinAiConfig.asset` and `OrcDestroyerAiConfig.asset`. A baked NavMesh data asset for `SampleScene`.
- **Prefabs** `OrcAssassin` and `OrcDestroyer`: the AI adapter and a `NavMeshAgent` added on the root. **Scene** `SampleScene`: the target marker added to the Player, and a `NavMeshSurface` on the `Plane`, baked. **Controllers** `OrcAssassin.controller` and `OrcDestroyer.controller`: a `Moving` bool and two transitions each. All edits go through MCP with a console check.
- **Tests** in `game/Assets/Tests/EditMode/Enemies/`.
- **Docs**: `docs/architecture.md` (enemy AI section) and `docs/ai-log.md`.
- **Dependencies:** none new. It uses `com.unity.ai.navigation` 2.0.9, which is already in `Packages/manifest.json`, for the `NavMeshSurface` and the bake. The agent itself is in Unity's built-in AI module, so the `Game.Runtime` assembly needs no new reference.
- No change to `Health`, `HealthComponent`, `Hurtbox`, hit detection, `EnemyDeath`, `EnemyHitFeedback` or the player's movement and combat code.
