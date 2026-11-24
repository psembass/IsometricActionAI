# Proposal

## Why

The player can move but cannot fight. A responsive 3-hit sword combo is the core verb of the vertical slice, and later damage, hitbox and enemy changes all build on its timeline. This change delivers the combo's feel (input, chaining, recovery, animation, movement and facing) with no damage, so it can be tuned on its own.

## What Changes

- New plain C# `ComboStateMachine` (namespace `Game.Combat`) with the states Idle, Attack1, Attack2, Attack3 and Recovery. It owns the whole attack timeline:
  - Chain windows: a press inside an attack's window starts the next attack right away, so the recovery is skipped. The window is measured on the attack's own timeline and may extend into its recovery. A press there cuts the recovery, for a Devil May Cry style cancel.
  - A press at any time during Attack3's recovery cuts it and starts a new combo from Attack1.
  - Input buffer: a press slightly before a window opens, or near the end of a recovery, is remembered and used.
  - Recovery plays only after the last attack performed. The combo resets to Attack1 when the chain window is missed.
  - A `Cancel()` entry point for dodge and jump, which will use it later.
- New `ComboConfig` ScriptableObject that holds every timing, window, buffer, lunge and crossfade value. The player's instance is `PlayerComboConfig.asset`.
- New thin `PlayerCombat` MonoBehaviour. It reads the existing `Player/Attack` input action (left mouse button and gamepad West, which are already bound) and steps the state machine.
- `PlayerMovement` changes:
  - Move input is ignored while an attack or recovery is active.
  - Each attack applies a short code-driven forward lunge.
  - Each attack snaps facing to the held move direction when it starts, then holds that facing.
- `PlayerAnimation` stays the only script that writes to the Animator. It crossfades to the attack and recovery states when the combo changes state, and back to Locomotion at the end.
- `Player.controller` gets attack and recovery states for `Sword_Regular_A`, `Sword_Regular_A_Rec`, `Sword_Regular_B`, `Sword_Regular_B_Rec` and `Sword_Regular_C`.
- No root motion. The attack clips are in place, so movement during attacks is code-driven.

Asset facts that differ from the request:
- The model has **no `Sword_Regular_C_Rec` clip**. `Sword_Regular_C` (1.667 s) contains its own recovery, so Attack3's recovery is the tail of that clip.
- There is also an unused `Sword_Regular_Combo` clip (2.958 s), which is the A, B and C attacks baked into one clip.
- The `Attack` action already exists in the project's input actions with keyboard/mouse and gamepad bindings, so the bindings need no change.

## Capabilities

### New Capabilities
- `player-combat`: how the player's attack input becomes a timed 3-hit combo. Covers chain windows, buffering, recovery, reset, cancel and the configuration that tunes them. Later damage and hitbox changes extend this capability.

### Modified Capabilities
- `player-movement`: move input is locked during attacks, a configured lunge is applied, and facing snaps once at the start of each attack and is otherwise held. The "facing follows the movement direction" requirement gets an exception for attacks.
- `player-visual`: the character plays the attack and recovery animations of the combo and returns to idle/run afterwards.

## Impact

- **New code:**
  - `Assets/Scripts/Combat/ComboStateMachine.cs`, `ComboConfig.cs` and `PlayerCombat.cs`, plus supporting types.
  - EditMode tests in `Assets/Tests/EditMode/Combat/`.
- **Changed code:**
  - `PlayerMovement.cs` (combat lock, lunge and facing snap).
  - `PlayerAnimation.cs` (crossfades driven by the combo).
  - `MovementSolver.cs` (a way to set its facing directly).
- **Assets:**
  - `Assets/Art/Animators/Player.controller` gets new states, edited through MCP.
  - New `Assets/Data/Combat/PlayerComboConfig.asset`.
  - The scene's `Player` gets a `PlayerCombat` component, added through MCP.
- **Input:** none. `Player/Attack` is reused as is.
- **Dependencies:** none.
- **Out of scope:**
  - Damage, hitboxes, enemies, VFX and SFX.
  - Implementing dodge or jump. Only the cancel hook they will call is added.
