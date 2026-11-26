# Proposal

## Why

The player can already swing a three-hit combo and damage a training dummy, and the two orc placeholders are in the scene, but they cannot be hit. This change closes the first end-to-end playable loop: the player hits an orc, the orc loses HP and dies, and its body is removed. It is the base that enemy AI, stagger, waves and the HUD build on. Each hit also gets a visible reaction (hit animation, flash, shake), which improves game feel and makes it easy to check by eye that the hitboxes land once per swing.

## What Changes

- Both orc prefabs (`OrcAssassin`, `OrcDestroyer`) get a health component and a hurtbox on the Enemy team, so the player's combo damages them.
- Each orc type gets its own max-HP configuration asset. Orc Destroyer is tougher than Orc Assassin: placeholders are **60 HP** (Assassin) and **120 HP** (Destroyer). A full combo deals 45 (10 + 10 + 25), so the Assassin dies during the second combo and the Destroyer during the third.
- A new death behaviour reacts to the death notification: it plays the orc's Death animator state, turns off the orc's collider and hurtbox, lets the body lie on the last frame of the death clip, optionally sinks it into the floor, and then removes the orc. The linger time, sink time and sink distance are in a designer-editable configuration.
- Hits on a dying orc do nothing: no HP loss, no notification, no restart of the death animation, and no reset of the removal timer. The player can walk through the body.
- Each orc's animator controller gets a death trigger and a transition from any state to Death. Until now it had states only.
- **Hit feedback**, added after the first review: every hit that removes HP flashes the orc white and shakes its model, with a small push away from the attacker. A non-lethal hit also restarts the pack's `gethit` clip in the Hit state, which then returns to Idle. A lethal hit plays Death only, and nothing interrupts Death. The flash and shake values are in a designer-editable configuration, and each controller gets a hit trigger.
- The project's own orc URP materials get emission turned on, with black as the default emission colour, so they can flash.
- Decided with the user: **removal is by destroying the object** for now, behind one replaceable step so the wave change can switch to pooling. **No ragdoll and no permanent corpse.** The pack's death clip plays, the body lingers briefly, then it is removed.

Out of scope: enemy AI and movement, enemy attacks, stagger or knockback that interrupts gameplay (the hit animation is visual only, since there is no AI to interrupt), hit-stop, hit VFX and SFX, camera shake, loot, score, enemy health bars, pooling, ragdolls, and changes to the training dummy.

## Capabilities

### New Capabilities
- `enemy-death`: how an enemy that runs out of HP plays its death, stops being a hit target or obstacle, ignores further hits and is removed after a tunable delay.
- `enemy-hit-feedback`: the visible reaction of an enemy to a hit that removes HP (hit animation, flash, shake), and when it must not show.

### Modified Capabilities
- `enemy-visual`: the orc prefabs may now hold health, a hurtbox, the death behaviour and the hit feedback, still with no AI, attack or NavMesh components, and they become hit targets. Each orc's animator controller gains the death trigger with the any-state transition to Death, and a hit trigger that restarts Hit from any state except Death.

## Impact

- **New code (`Game.Combat` or `Game.Enemies`):** a plain C# death sequence (timing and sink offset, EditMode-tested), its configuration asset, and a thin `MonoBehaviour` adapter on each orc root. Plain C# hit flash and shake timelines (EditMode-tested), their configuration asset and a second thin adapter for hit feedback.
- **New assets:** `OrcAssassinHealthConfig.asset` (60), `OrcDestroyerHealthConfig.asset` (120), one shared `EnemyDeathConfig.asset` and one shared `EnemyHitFeedbackConfig.asset` under `Assets/Data/Combat/`.
- **Changed assets (through MCP only):** both orc prefabs, both orc animator controllers, and the 21 project-owned orc materials in `Art/Materials/Enemies/` (emission on; vendor materials untouched). `SampleScene` already holds one instance of each orc, so it changes only if an instance needs moving into reach.
- **Unchanged:** `Health`, `HealthComponent`, `Hurtbox`, hit detection, the combo, the training dummy, and the already-built death code (`DeathSequence`, `EnemyDeath`). The existing health rules (dead entities ignore damage, death fires once) already cover most of the dying-hit behaviour.
- **Docs:** `docs/architecture.md`, `docs/ai-log.md`. No new third-party assets, so `docs/assets.md` is unchanged.
- No packages or project-setting changes.
