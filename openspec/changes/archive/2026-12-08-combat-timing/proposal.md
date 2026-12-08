# Proposal

## Why

Attack timing is currently authored in seconds and tied to clip lengths. `ComboConfig` tooltips tell designers to "keep the duration equal to the clip length", and `EnemyAttackConfig` asks for "wind-up + hit window + recovery = clip length". Because the animation dictates the balance, a clip cannot be swapped without retuning, and timing rules such as "an enemy telegraph is long enough to dodge on reaction" are only tooltips. Design doc §4.1 sets the target model: every move is frame data, the data drives the animation, hitstop freezes both sides, and the timing rules are checked by tests. The upcoming work (heavy attack, cancel rules, guard/parry later) needs this model in place first.

## What Changes

- New frame-based move model in plain C#. A move has a startup, an active and a recovery phase, authored in 60 fps frames and converted to seconds at runtime. It also has a list of typed timed windows: Hit, Chain, Cancel, Invulnerability and Armor. The window type is an open enum, so Guard and Parry can be added later without restructuring.
- Per-move animation markers: each move references its clip segment(s), with the source frame where each phase starts. The animator is played faster or slower per phase so the clip's contact frame lands on the first active frame. Swapping a clip means updating its markers, never the move's timing.
- Per-character hitstop: a hit that removes HP pauses the attacker's and the target's move timers and animators for the attacking move's hitstop frames. Hitstop is per character, not global `Time.timeScale`. Every migrated move has 0 hitstop frames, so the current feel is kept.
- Phase debug view: in the editor and development builds, a key toggle (F3) tints the player and every orc by move phase (startup, active, recovery, hitstop).
- **BREAKING (data)**: `ComboConfig` (Attack1–3 and the dash attack) and `EnemyAttackConfig` move from seconds to frames, with migrated assets. Each migrated phase or window boundary lands within half a frame (≤ 8.3 ms) of today's value, so the feel does not change. `AttackStepConfig`/`AttackHitConfig` and `EnemyAttackSettings` time fields are replaced, and the clip-length tooltips are removed.
- Dodge/jump cancelling the combo becomes data: a Cancel window. Migrated moves get a Cancel window over the whole move, which keeps today's "cancel at any time".
- Timing rules become EditMode tests over the real assets, with reaction frames (18) and margin (4) in a new `CombatTimingRules` asset. One rule: every enemy attack's startup ≥ reaction frames + player dodge startup + margin.
- Out of scope: new moves, block/parry, new reaction types, and migrating dash/jump (`MobilityConfig`) to frames. The dodge startup is read from the existing dash config and converted.

## Capabilities

### New Capabilities
- `move-timing`: the frame-based move data model. It covers phases, typed windows and their effects (hit, chain, cancel, invulnerability, armor), frame-to-time conversion, validation, and how a move timeline advances.
- `move-animation`: clip markers per move and per-phase playback scaling, so the contact frame lands on the first active frame.
- `hitstop`: pausing both the attacker's and the target's move timers and animators when a hit lands.
- `combat-debug-view`: the runtime toggle that colours characters by their current move phase.
- `combat-timing-rules`: designer-facing timing rules (reaction time, margin) checked by EditMode tests against the real move assets.

### Modified Capabilities
- `player-combat`: combo tuning is authored in frames as move data, validation follows the move rules, cancelling depends on a Cancel window, and the combo timeline pauses during hitstop.
- `enemy-attack`: swing phases and cooldown are authored in frames. The minimum telegraph becomes 15 frames. The swing animation is fitted by markers instead of a clip-length tooltip, an Armor window keeps a swing from being cancelled by a stun, and the swing pauses during hitstop.
- `enemy-stun`: a hit during an Armor window does not stun or cancel the enemy's swing.
- `player-stun`: a hit during an Armor window of the player's move does not stun the player (no current move has one).
- `player-visual`: attack and dash-attack clips are played per phase from markers instead of at a fitted constant speed, and switch between clip segments at their marker positions.
- `enemy-visual`: swapping an orc's attack clip needs its markers updated in data, but no code or timing change.
- `hit-detection`: the hit window opens at the move's first active frame, which the animation's contact marker is fitted to.

## Impact

- Code (`Game.Combat`, `Game.Enemies`, `Game.Movement`): `AttackStepConfig`, `ComboConfig`, `ComboTimings`, `ComboStateMachine`, `PlayerCombat`, `EnemyAttackConfig`, `EnemyAttackSettings`, `EnemyAttackTimeline`, `EnemyAttack`, `PlayerAnimation`, plus new move, animation-map, hitstop and debug-view types.
- Data: `PlayerComboConfig.asset` and `Orc*AttackConfig.asset` are migrated. New `CombatTimingRules.asset` and move-marker data referencing the existing clips.
- Input: one new debug action (F3) in the existing Input Actions asset.
- Animator controllers: no structural change. Per-phase speed uses `Animator.speed`.
- Tests: existing combo/enemy-attack EditMode tests are ported to frames. New tests cover move validation, animation mapping, hitstop, migration fidelity and timing rules.
- No new packages. WebGL-safe: no threads, and hitstop is per character, not global `Time.timeScale`.
