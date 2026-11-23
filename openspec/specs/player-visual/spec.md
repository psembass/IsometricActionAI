# player-visual Specification

## Purpose

Defines how the player character is represented in the scene: which model and material are shown, how it is sized and grounded, which way it faces relative to movement, and how its idle and run animation respond to movement.

## Requirements

### Requirement: The player is shown as the character model
The player object SHALL display the rigged knight model from `Assets/Art/Models/Characters/Character.fbx` and MUST NOT display a built-in capsule mesh.

#### Scenario: Capsule is gone
- **WHEN** the scene is opened and the player is selected
- **THEN** the player has no capsule mesh renderer, and a child object shows the character model instead

#### Scenario: Model is visible in play mode
- **WHEN** Play mode starts and the player moves
- **THEN** the character model moves with the player object and stays visible above the ground

### Requirement: The model uses its PBR textures
The character's material SHALL show the albedo texture embedded in the model, and MUST NOT render as an untextured grey surface.

#### Scenario: Textured in the scene
- **WHEN** the player is viewed in the Scene or Game view
- **THEN** the character's surface shows the albedo texture with its normal map detail, not a flat grey material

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
The character SHALL play a looping idle animation while horizontal speed is zero and SHALL switch to a looping run animation while moving, driven by the player's actual horizontal speed rather than raw input.

#### Scenario: Idle while standing
- **WHEN** no movement input is held and the player is at rest
- **THEN** the character plays the idle animation in a loop

#### Scenario: Run while moving
- **WHEN** movement input moves the player
- **THEN** the character plays the run animation, and the run animation speeds up or slows with the player's horizontal speed

#### Scenario: Back to idle on release
- **WHEN** movement input is released and the player stops
- **THEN** the character returns to the idle animation within one animator update

### Requirement: The animation clips loop without visible pops
Both the idle and run clips SHALL be marked as looping, so the character keeps animating while the state is held.

#### Scenario: Long idle does not freeze
- **WHEN** the player stands still for longer than the idle clip length
- **THEN** the idle animation repeats instead of freezing at its last frame

#### Scenario: Long run does not freeze
- **WHEN** the player keeps moving for longer than the run clip length
- **THEN** the run animation repeats instead of freezing at its last frame
