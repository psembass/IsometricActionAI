# Proposal

## Why

The player can only run and attack. The design doc's crowd-control pillar needs "a dodge to reposition" with a brief invulnerability window (scope item M5, listed as never-cut), and the combo was already built with a `Cancel()` hook reserved for dodge and jump. The animation clips for both now exist: `Dodge_back`, `Dodge_left`, `Dodge_right`, `Jump_Start`, `Jump_air`, `Jump_Land` and `Sword_Dash_RM` in `retargeted_animations.fbx`, plus the new `Shield_dash.fbx`.

## What Changes

- **Dash (dodge).** A new Dash action moves the player a configured distance over a configured time along the held move direction. The player keeps its facing during the dash. The dash direction relative to the facing picks the animation: forward plays `Shield_dash`, back plays `Dodge_back`, left plays `Dodge_left` and right plays `Dodge_right`. With no move input held, the player dodges backwards. Move input does not steer a dash. A wall stops it.
- **Invulnerability window.** For a configured part of each dash, the player's health ignores damage through the existing `Health.IsInvulnerable` flag.
- **Dash cooldown.** After a dash ends, another dash cannot start until a configured cooldown has passed. Presses during the cooldown are ignored.
- **Dash attack.** An attack press during a **forward** dash ends the dash at once and starts a dash attack that plays `Sword_Dash_RM`. It has its own lunge, hit window, damage, hitbox and recovery. The dash attack stands alone: it does not chain into Attack2, and presses during it are ignored. During side and back dodges, attack presses are ignored.
- **Jump.** The Jump action launches the player to a configured height. The player steers in the air at normal move speed and turns as it does on the ground. Attack and dash presses are ignored while airborne. On landing, a short landing phase follows, then normal movement resumes. The three clips map to three phases: `Jump_Start` while rising, `Jump_air` while falling, and `Jump_Land` on landing.
- **Cancels.** Dash and jump both cancel a running combo (attack or recovery), using the existing combo cancel rule. A dash or jump cannot start during the other, nor while dead.
- **Input.** A new `Dash` action is bound to Left Shift and gamepad East. The existing `Jump` action keeps Space and gamepad South. Gamepad East is removed from the unused `Crouch` action. The design doc's controls table is updated to match.
- **Death while airborne.** A player that dies in the air falls to the ground instead of floating. This resolves the known limit in `docs/architecture.md`.
- **Tuning.** All dash, dash-attack and jump values live in designer-editable, validated configuration. None are hard-coded.
- **EditMode tests** cover the dash and jump state machine: direction and clip choice, timing, invulnerability window, cooldown, dash attack entry, jump phases and every blocked-input rule.

Out of scope: air attacks, air dash, double jump, falling off ledges (the arena has no gaps), sprint, stamina, dash charges, dash and jump VFX and SFX, camera effects, and enemy reactions to a dodge.

## Decisions confirmed by the user

1. **Dash direction.** The dash follows the input direction and the facing is kept. The clip is chosen from the direction relative to the facing. With no input, the player dodges backwards.
2. **Bindings.** Dash is on Left Shift and gamepad East. Jump is on Space and gamepad South.
3. **Dash attack.** It starts only from a forward dash, on an attack press during that dash. It does not chain into the combo.
4. **Jump.** Full air control. No air attacks and no air dash. A short landing phase follows. A jump cancels the combo.

## Capabilities

### New Capabilities
- `player-dash`: the dash or dodge. This covers its direction and clip choice, distance and timing, invulnerability window, cooldown, blocked inputs, and its tuning and validation.
- `player-jump`: the jump. This covers takeoff, height, air control, the rising, falling and landing phases, blocked inputs, and its tuning and validation.

### Modified Capabilities
- `player-combat`: adds the dash attack as a standalone entry point with its own timings and hit, and makes the existing cancel rule apply to the dash attack as well.
- `player-movement`: move input does not translate the player during a dash, dash attack or landing. The player steers while airborne. Facing is held during a dash.
- `player-visual`: the character plays the dash, dodge, dash-attack and three jump-phase animations.
- `player-death`: dash and jump presses are ignored while dead, and a player that dies airborne falls to the ground.

## Impact

- **Code (`Game.Movement`, `Game.Combat`):** a new plain C# state machine for dash and jump with its timings and validation, a ScriptableObject config for it, and a thin `PlayerMobility` adapter. `ComboStateMachine` and `ComboTimings` gain the dash attack entry and its step config. `PlayerMovement`, `PlayerAnimation`, `PlayerHitDetector` and `PlayerDeath` gain small hooks.
- **Input:** `InputSystem_Actions.inputactions` gains a `Player/Dash` action. Gamepad East is removed from `Crouch`.
- **Assets and scene (MCP only):** new animator states in `Player.controller` (Dash forward, three dodges, DashAttack, DashAttack recovery, three jump phases), clip import settings where needed, a `PlayerMobilityConfig` asset in `Assets/Data/`, updated values in `PlayerComboConfig`, and the `PlayerMobility` component on the Player in `SampleScene`.
- **Docs:** `docs/architecture.md`, `docs/design-doc.md` (controls table), `docs/ai-log.md`, and `docs/assets.md`. `Shield_dash.fbx` is a new third-party asset, so its source and license must be recorded.
- **No new packages.** Existing tests must stay green. Where an existing test conflicts with a new rule, the change is called out in the tasks.
