# player-visual Specification

## Purpose

Defines how the player character is represented in the scene: which model and material are shown, how it is sized and grounded, which way it faces relative to movement, and how its idle and run animation respond to movement.

## Requirements

### Requirement: The player is shown as the character model
The player object SHALL display the rigged sword character from `Assets/Art/Models/Characters/Character_retargeted_textured_sword.fbx` and MUST NOT display a built-in capsule mesh or the previous `Character.fbx` model.

#### Scenario: Capsule is gone
- **WHEN** the scene is opened and the player is selected
- **THEN** the player has no capsule mesh renderer, and a child object shows the sword character model instead

#### Scenario: Old model is no longer shown
- **WHEN** the player's hierarchy is inspected
- **THEN** no object under the player renders the `Character.fbx` mesh

#### Scenario: Model is visible in play mode
- **WHEN** Play mode starts and the player moves
- **THEN** the character model moves with the player object and stays visible above the ground

#### Scenario: No stray cameras or lights from the model
- **WHEN** the scene is in Play mode
- **THEN** the model adds no cameras or lights to the scene, and the game view still renders through the scene's own camera
### Requirement: The model uses its PBR textures
The character's body material SHALL show its albedo texture with normal map detail, and the sword's material SHALL show its albedo, normal, metallic and roughness textures. Neither MUST render as an untextured grey surface.

#### Scenario: Textured in the scene
- **WHEN** the player is viewed in the Scene or Game view
- **THEN** the character's body shows its albedo texture with normal map detail, not a flat grey material

#### Scenario: Sword is textured
- **WHEN** the sword is viewed in the Scene or Game view
- **THEN** the sword shows its albedo texture with normal detail, and its metal parts look metallic rather than matte grey
### Requirement: The model is sized to the controller and stands on the ground
The displayed model SHALL be 1.8 metres tall and its feet SHALL rest on the bottom of the player's `CharacterController` (the ground), with no visible gap or sinking.

#### Scenario: Height matches the controller
- **WHEN** the player is measured in the scene
- **THEN** the model's rendered height is 1.8 metres against a 2 metre controller

#### Scenario: Feet are grounded
- **WHEN** the player stands on the plane at rest
- **THEN** the model's lowest point is at the controller's bottom and the character does not float or sink into the plane

### Requirement: The model faces the movement direction
The model's front SHALL align with the player object's forward axis, so that when `PlayerMovement` turns the player toward its movement direction the character faces where it is going.

#### Scenario: Facing follows movement
- **WHEN** the player moves forward, backward, left or right
- **THEN** the character's face points along the movement direction, not away from it or sideways

### Requirement: The controller stays the only collision shape
Replacing the capsule visual SHALL NOT add a second collider to the player; the `CharacterController` SHALL remain the only shape that participates in physics.

#### Scenario: No duplicate collider
- **WHEN** the player's components are inspected
- **THEN** the player has a `CharacterController` and no separate capsule collider

### Requirement: The character idles when standing and runs when moving
The character SHALL play a looping sword idle animation while horizontal speed is zero and SHALL switch to a looping run animation on the same skeleton while moving, driven by the player's actual horizontal speed rather than raw input. Both animations MUST move the body and the sword together, with no bones left in a bind or T pose.

#### Scenario: Idle while standing
- **WHEN** no movement input is held and the player is at rest
- **THEN** the character plays the sword idle animation in a loop

#### Scenario: Run while moving
- **WHEN** movement input moves the player
- **THEN** the character plays the run animation, and the run animation speeds up or slows with the player's horizontal speed

#### Scenario: Back to idle on release
- **WHEN** movement input is released and the player stops
- **THEN** the character returns to the idle animation within one animator update

#### Scenario: Whole rig is animated
- **WHEN** either animation plays
- **THEN** every limb follows the animation, and the character stays in place relative to the player object rather than drifting away from it
### Requirement: The animation clips loop without visible pops
Both the idle and run clips SHALL be marked as looping, so the character keeps animating while the state is held.

#### Scenario: Long idle does not freeze
- **WHEN** the player stands still for longer than the idle clip length
- **THEN** the idle animation repeats instead of freezing at its last frame

#### Scenario: Long run does not freeze
- **WHEN** the player keeps moving for longer than the run clip length
- **THEN** the run animation repeats instead of freezing at its last frame

### Requirement: The character holds a sword in the right hand
The character SHALL show a sword attached to its right hand, and the sword SHALL follow the hand through every animation the character plays.

#### Scenario: Sword is in the hand at rest
- **WHEN** the player stands idle
- **THEN** a sword is visible and its grip sits in the character's right hand

#### Scenario: Sword follows the hand while moving
- **WHEN** the player runs and turns
- **THEN** the sword stays in the right hand and does not lag behind, detach or float

### Requirement: The sword does not clip through the character
While the character idles or runs, the sword SHALL NOT visibly pass through the character's own head or torso.

#### Scenario: No clipping while running
- **WHEN** the player runs for a full run cycle and is viewed from the gameplay camera and from the side
- **THEN** no part of the blade is seen inside the head or torso at any point in the cycle

#### Scenario: No clipping while idle
- **WHEN** the player stands idle for a full idle cycle
- **THEN** no part of the blade is seen inside the head or torso at any point in the cycle

### Requirement: The character plays the combo's attack animations
Each combo state SHALL show a matching animation on the same rig:
- Attack1 plays `Sword_Regular_A`, and its recovery plays `Sword_Regular_A_Rec`.
- Attack2 plays `Sword_Regular_B`, and its recovery plays `Sword_Regular_B_Rec`.
- Attack3 and its recovery play `Sword_Regular_C` through once, without restarting, since that clip includes its own recovery.

Each animation starts when its combo state starts, blended over the configured crossfade time.

#### Scenario: Single attack
- **WHEN** the player presses attack once from idle
- **THEN** `Sword_Regular_A` plays, followed by `Sword_Regular_A_Rec`, with the sword staying in the right hand

#### Scenario: Chained attacks skip recoveries visually
- **WHEN** the player chains all three attacks
- **THEN** `Sword_Regular_A`, then `Sword_Regular_B`, then `Sword_Regular_C` play, and neither `_Rec` clip is shown

#### Scenario: Attack3 recovery does not restart the clip
- **WHEN** Attack3 ends and its recovery starts
- **THEN** `Sword_Regular_C` continues from where it was rather than starting again

#### Scenario: Attack animations stay in place
- **WHEN** any attack or recovery animation plays
- **THEN** the character stays in place relative to the player object, and all movement comes from the lunge

### Requirement: The character returns to idle or run after the combo
When the combo returns to idle, by finishing or by being cancelled, the character SHALL blend back to the idle/run animation over the configured crossfade time. The idle/run animation follows the player's speed as before.

#### Scenario: Back to idle
- **WHEN** a recovery ends with no move input held
- **THEN** the character blends into the sword idle animation

#### Scenario: Back to run
- **WHEN** a recovery ends while the player holds a move direction
- **THEN** the character blends into the run animation as the player starts moving

#### Scenario: Cancel blends out
- **WHEN** the combo is cancelled mid-attack
- **THEN** the character leaves the attack animation in that update and blends toward idle/run instead of finishing the swing

### Requirement: The character plays its death animation once
When the player dies, the character SHALL crossfade into its death animation, from any animation, using the pack's own death clip. The animation SHALL play once and hold its last pose. No other animation (locomotion, attack, recovery) MUST replace it during that run.

#### Scenario: Death from idle
- **WHEN** the standing player takes a lethal hit
- **THEN** the character plays the death animation once and stays in its final pose

#### Scenario: Death from an attack
- **WHEN** the player dies during Attack3
- **THEN** the character crossfades from Attack3 into the death animation, and does not return to idle or run

#### Scenario: Movement input after death
- **WHEN** the player is dead and a move direction is held
- **THEN** the character does not play its run animation
