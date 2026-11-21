# player-movement Specification

## Purpose

Defines how the player-controlled character translates and turns on the ground plane: a camera-relative direction, a capped speed, an immediate stop, and a facing that follows movement.

## Requirements

### Requirement: Camera-relative ground movement
The player SHALL translate on the XZ ground plane in the direction of the move input rotated by the isometric camera's yaw, so that forward input always moves the character toward the top of the screen.

#### Scenario: Forward input follows the camera
- **WHEN** the player holds forward with the camera yaw at 0 degrees
- **THEN** the character moves along the camera's forward axis projected onto the XZ plane, toward the top of the screen, and its Y position is unchanged

#### Scenario: Camera yaw rotates the input
- **WHEN** the camera yaw is 90 degrees and the player holds forward
- **THEN** the character moves along the camera's new forward direction, not the direction it would have moved at a yaw of 0 degrees

#### Scenario: Strafe input
- **WHEN** the player holds right with the camera yaw at 0 degrees
- **THEN** the character moves along the camera's right axis, toward the right of the screen

### Requirement: Speed is capped by the max speed
The player's horizontal speed SHALL equal the configured max speed scaled by input magnitude, and MUST NOT exceed that max speed for any input direction. The max speed defaults to 6 units per second.

#### Scenario: Diagonal input does not exceed max speed
- **WHEN** the player holds forward and right together with a max speed of 6
- **THEN** the character's horizontal speed is 6 units per second, not the 8.49 that unclamped diagonal input would produce

#### Scenario: Single-axis input reaches max speed
- **WHEN** the player holds forward only with a max speed of 6
- **THEN** the character's horizontal speed is 6 units per second

#### Scenario: Partial deflection scales speed
- **WHEN** a gamepad stick is held at half deflection with a max speed of 6
- **THEN** the character's horizontal speed is 3 units per second

### Requirement: Movement stops immediately when input is zero
The player's horizontal velocity SHALL become zero in the same update in which move input reaches zero, with no deceleration ramp, inertia, or residual drift.

#### Scenario: Input released
- **WHEN** the player releases all movement input
- **THEN** the character's horizontal velocity is zero in that update and its position does not change on later updates

#### Scenario: Opposite keys cancel
- **WHEN** the player holds forward and back at the same time
- **THEN** the move input is zero and the character does not move

### Requirement: Facing follows the movement direction
While moving, the player SHALL turn about the Y axis toward the current movement direction along the shortest rotation, fast enough that a 180 degree reversal completes within 0.1 seconds. The turn rate is configurable and defaults to 1800 degrees per second.

#### Scenario: Reversal completes within 0.1 seconds
- **WHEN** the movement direction changes by 180 degrees
- **THEN** the character's facing matches the new direction after at most 0.1 seconds of simulated time

#### Scenario: Smaller turns finish sooner
- **WHEN** the movement direction changes by 90 degrees
- **THEN** the character's facing matches the new direction after at most 0.05 seconds of simulated time

#### Scenario: Facing is held while idle
- **WHEN** move input is zero
- **THEN** the character keeps its last facing instead of snapping to a default orientation

### Requirement: Keyboard and gamepad produce the same movement
The player SHALL accept movement from the keyboard (WASD and arrow keys) and from a gamepad left stick, mapping both onto the same directional movement so that identical directions produce identical motion regardless of the device used.

#### Scenario: Gamepad forward matches keyboard forward
- **WHEN** the player either holds W or pushes the left stick fully forward
- **THEN** the resulting movement direction and speed are the same in both cases
