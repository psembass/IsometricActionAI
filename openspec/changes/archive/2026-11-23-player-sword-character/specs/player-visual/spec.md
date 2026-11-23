## MODIFIED Requirements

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

## ADDED Requirements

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
