# Proposal

## Why

Both orcs chase the player and stop at their attack range, but their Attack state is a placeholder: it does nothing, so the player can never lose and the combat loop is one-sided. Enemies must now swing at the player and deal damage so the vertical slice has a fight. The player's hit path (hitbox, team filter, `DamageInfo`, once-per-swing tracking) already exists and is tested, so enemies must use it instead of getting a second damage system.

## What Changes

- Enemies in the AI state Attack run a timed swing: **wind-up** (telegraph), **active hit window**, **recovery**, then a **cooldown** before the next swing. The timeline is plain C#, driven by game time.
- Each orc gets its own `EnemyAttackConfig` ScriptableObject: damage, wind-up, active time, recovery, cooldown, hitbox centre and size, and start-facing tolerance. Orc Assassin is fast and light, Orc Destroyer slow and heavy.
- The swing's hitbox is evaluated through the **existing hit path**: the same overlap, `HitResolver`, `SwingHitTracker`, `TeamRules`, `Hurtbox` and `DamageInfo` as the player. The shared overlap-and-apply code is extracted from `PlayerHitDetector` so both attackers call it. `HitResolver` gains one optional parameter so an enemy attack can be limited to the Player team. Enemies never damage each other or themselves.
- The player gets a `HealthComponent` (new `PlayerHealthConfig`) and a `Hurtbox` on the Player team, so it can be hit. Damage taken is logged to the console.
- Telegraphing is the Attack animation only: it starts with the wind-up, and the wind-up has a minimum readable length. No extra VFX, colour or sound.
- Edge cases are defined and tested: the enemy dies mid-swing (the hit window cancels at once and no damage lands, even in the same frame), the player dies mid-swing (the swing cancels and the enemy goes idle), the player leaves range during the wind-up (the swing is committed and can miss).
- AI: the enemy stays planted while a swing runs, so the Attack to Chase transition waits for the swing to end. A dead player counts as no target.
- `enemy-visual`: the orc prefab may now hold the attack components, and each animator gets an `Attacking` flag that starts and stops the Attack state.
- `enemy-hit-feedback`: the Hit animation is not played during a swing (the swing cannot be interrupted); the flash and shake still play.
- EditMode tests for the attack timeline, the cancel rules, the settings validation, the team filtering and the shipped orc configs.

Out of scope: ranged attacks, special moves, hit reactions, knockback, player death handling (game over, respawn), player health bar or UI, attack sounds and VFX, combo attacks for enemies.

## Decisions confirmed by the user

1. **Can the player's hits interrupt an enemy swing?** For now **no**: the simple solution. The swing runs to its end; the flash and shake still show, the Hit animation does not. Only death cancels a swing. Planned for later, not built here: depending on the attack, the player will be able to block or parry at the right time, and to cancel a long-anticipation attack by hitting faster. The design keeps the cancel path open for this (see design D1).
2. **Can the player dodge during the wind-up?** **Yes, by position, not by cancelling.** For now the player dodges by running out of the hitbox or attack range. Dodge, block and jump are planned later and are separate changes. The swing is committed: the enemy does not turn or follow, and the hitbox is tested only during the hit window.

Both answers are isolated in the requirements "A swing cannot be interrupted by the player's hits" and "A swing is committed once it starts" in `specs/enemy-attack/spec.md`.

## Capabilities

### New Capabilities
- `enemy-attack`: the enemy swing timeline (wind-up, hit window, recovery, cooldown), per-orc tuning and validation, the Player-only hit rules, the animation telegraph, the cancel and commitment rules, and the player being hittable.

### Modified Capabilities
- `enemy-ai`: the Attack state stops being a placeholder and swings; leaving Attack waits for a running swing; a dead player counts as no target.
- `enemy-visual`: the orc prefab may hold attack components; the animator gets an attacking flag.
- `enemy-hit-feedback`: the Hit animation is skipped while the orc swings.
- `hit-detection`: enemy attackers use the same hit path, with an optional target-team filter.

## Impact

- Code (`Game.Combat`, `Game.Enemies`): new `EnemyAttackTimeline`, `EnemyAttackSettings`, `EnemyAttackConfig`, `EnemyAttack` (adapter); a shared hit scanner extracted from `PlayerHitDetector` (behaviour unchanged, existing tests stay green); `AttackerInfo`/`HitResolver` gain an optional team filter; `EnemyAi` reads swing state and target health; `EnemyHitFeedback` skips the Hit trigger during a swing; `AiTarget` exposes the player's health.
- Assets: `OrcAssassinAttackConfig`, `OrcDestroyerAttackConfig`, `PlayerHealthConfig` in `Assets/Data/Combat/`; an `Attacking` bool and its transitions in both animator controllers; both orc prefabs; the Player in `SampleScene` (health, hurtbox). Scene and prefab edits go through MCP tools only.
- Docs: `docs/architecture.md`, `docs/ai-log.md`. No new packages, no new third-party assets.
- Existing tests must stay unchanged and green.
