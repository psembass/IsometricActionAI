# Proposal

## Why

Wave enemies pop into the arena with no warning and no effect. The arrival looks unfinished, and the player can't see where the next enemies will be. A short summon gives the arrival a readable telegraph and some drama: a fire ring with a sigil burns onto the floor, then the enemy appears in it.

## What Changes

- When a wave starts, a **summon circle** appears on the floor under the spot of each of the wave's enemies: a glowing fire ring with a rune sigil inside, plus a few rising embers.
- During a designer-editable **summon time** (example 0.8 s), the circle draws itself in and brightens.
- When the summon time ends, all of the wave's enemies appear in the same frame, each on its circle. The circle flashes, then fades out over a designer-editable **fade time** (example 0.4 s) and is removed.
- "Wave started" is reported when the circles appear, not when the enemies do.
- A circle is only a warning. It does no damage, blocks nothing and can't be hit.
- The summon follows game time: it pauses with the game.
- A missing or invalid summon configuration is reported. The spawner then falls back to today's behaviour, with enemies appearing at once and no circles.
- `FortArena`'s wave spawner uses the summon.

Out of scope (later changes):
- The enemy rising out of the floor. That needs the AI and hurtbox held off during the rise.
- Per-enemy-type circle size or colour.
- Sound.
- Damaging or pushing back a player who stands on a circle.
- Spawn VFX for enemies placed in the scene by hand.

## Capabilities

### New Capabilities
- `enemy-summon`: what the summon circle looks like, its phases and timing, its configuration, how invalid configuration is handled, and that it does not affect gameplay.

### Modified Capabilities
- `enemy-waves`: enemies of a wave appear when the summon time has passed after the wave starts, not in the frame the wave starts. A wave can't be cleared while its summon is running.

## Impact

- New code:
  - `Game.Enemies.Waves`: plain C# `SummonQueue` and the `SummonConfig` ScriptableObject.
  - `Game.Visuals`: thin `SummonCircle` MonoBehaviour.
  - `WaveSpawner` changes: it places circles and queues spawns.
- New shader `Art/Shaders/SummonCircle.shader`, procedural with no texture.
- New assets: material `Art/Materials/VFX/SummonCircle.mat`, prefab `Art/VFX/SummonCircle.prefab` (a quad plus an ember particle system using `SoftAdditive`) and `Data/Waves/SummonConfig.asset`.
- New EditMode tests in `Tests/EditMode/Enemies/Waves/`.
- Scene `FortArena`: the wave spawner gets the summon config, assigned through MCP tools.
- `docs/architecture.md` gets one paragraph in the waves section; `docs/ai-log.md` gets an entry.
- No new packages. No third-party assets, so no `docs/assets.md` change.
