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
While moving, the player SHALL turn about the Y axis toward the current movement direction along the shortest rotation, fast enough that a 180 degree reversal completes within 0.1 seconds. The turn rate is configurable and defaults to 1800 degrees per second. While an attack or recovery is active, facing is instead governed by the attack facing rules and MUST NOT follow move input. While a dash or its recovery is active, or the player is landing from a jump, facing MUST NOT follow move input either.

#### Scenario: Reversal completes within 0.1 seconds
- **WHEN** the movement direction changes by 180 degrees
- **THEN** the character's facing matches the new direction after at most 0.1 seconds of simulated time

#### Scenario: Smaller turns finish sooner
- **WHEN** the movement direction changes by 90 degrees
- **THEN** the character's facing matches the new direction after at most 0.05 seconds of simulated time

#### Scenario: Facing is held while idle
- **WHEN** move input is zero
- **THEN** the character keeps its last facing instead of snapping to a default orientation

#### Scenario: Move input does not turn the player during an attack
- **WHEN** the player rotates the move input in a full circle during Attack2
- **THEN** the character's facing does not change until the combo ends

#### Scenario: Move input does not turn the player during a dash
- **WHEN** the player rotates the move input in a full circle during a dash and its recovery
- **THEN** the character's facing does not change until the recovery ends

### Requirement: Keyboard and gamepad produce the same movement
The player SHALL accept movement from the keyboard (WASD and arrow keys) and from a gamepad left stick, mapping both onto the same directional movement so that identical directions produce identical motion regardless of the device used.

#### Scenario: Gamepad forward matches keyboard forward
- **WHEN** the player either holds W or pushes the left stick fully forward
- **THEN** the resulting movement direction and speed are the same in both cases

### Requirement: Move input is ignored during attacks and recovery
While an attack or recovery is active, move input SHALL NOT translate the player. Gravity and grounding still apply. When the combo returns to idle, held move input moves the player again from the next update, with no need to release and press again.

#### Scenario: Holding forward during an attack
- **WHEN** the player holds forward while Attack1 and its recovery play
- **THEN** move input adds no horizontal displacement during that time

#### Scenario: Movement resumes after the combo
- **WHEN** the player keeps holding forward as the recovery ends
- **THEN** the player moves forward at max speed from the next update

#### Scenario: Movement resumes after a cancel
- **WHEN** the combo is cancelled while the player holds a move direction
- **THEN** the player moves in that direction from the next update

### Requirement: Each attack applies a configured forward lunge
Each attack SHALL move the player along its facing by that attack's configured lunge distance, spread evenly over its configured lunge duration from the start of the attack. A lunge distance of 0 means no movement. Lunges MUST respect collisions, so a wall stops the player. Recoveries do not move the player.

#### Scenario: Lunge distance
- **WHEN** Attack1 is configured with a 0.3 m lunge over 0.1 s and plays on open ground
- **THEN** the player ends up 0.3 m further along its facing after 0.1 s and moves no further during the rest of Attack1

#### Scenario: Lunge into a wall
- **WHEN** an attack starts with the player touching a wall in front of it
- **THEN** the player does not pass through the wall

#### Scenario: Zero lunge
- **WHEN** an attack has a lunge distance of 0
- **THEN** the player does not move horizontally during that attack

### Requirement: Facing snaps once at the start of each attack
When an attack starts, the player SHALL turn instantly to face the camera-relative direction of the held move input. With no move input held, it keeps its current facing. For the rest of that attack and its recovery, facing MUST stay fixed.

#### Scenario: Aiming the next attack
- **WHEN** the player faces screen-up, holds screen-right, and presses attack inside Attack1's chain window
- **THEN** Attack2 starts already facing screen-right, with no visible turning

#### Scenario: No input keeps facing
- **WHEN** the player attacks from idle with no move input held
- **THEN** the attack starts in the player's current facing

#### Scenario: Facing after the combo
- **WHEN** the combo ends in idle and the player then holds a new direction
- **THEN** the player turns from the facing of the last attack toward the new direction at the normal turn rate

### Requirement: Move input is ignored while dead
From the frame the player dies, move input SHALL be ignored. The player MUST NOT move along the ground or turn, and it SHALL keep the facing it had at death. A player that dies on the ground SHALL stay where it died. A player that dies airborne SHALL fall straight down under gravity and stop on the ground. The player MUST NOT fall through the ground.

#### Scenario: Holding a direction at death
- **WHEN** the player holds W through the frame it dies and for 3 s after
- **THEN** its position along the ground and its facing do not change after the death frame

#### Scenario: Stick input after death
- **WHEN** the player is dead and the gamepad left stick is pushed
- **THEN** the player does not move or turn

#### Scenario: Death in the air
- **WHEN** the player takes a lethal hit at the top of a jump while holding a move direction
- **THEN** it falls straight down, with no horizontal movement, and comes to rest on the ground

### Requirement: Move input is ignored during a dash and while landing
While a dash or its recovery is active, or while the player is landing from a jump, move input SHALL NOT translate the player. During a dash, only the dash moves the player. Gravity and grounding still apply. When the dash recovery or the landing ends, held move input moves the player again from the next update, with no need to release and press again.

#### Scenario: Holding back during a forward dash
- **WHEN** the player dashes forward while holding the opposite direction
- **THEN** the player covers the full dash distance forward, and move input adds no displacement

#### Scenario: Movement resumes after a dash
- **WHEN** the player keeps holding a direction as a dash's recovery ends
- **THEN** the player moves in that direction at max speed from the next update

### Requirement: Move input is ignored while stunned
While the player is stunned, move input SHALL NOT translate or turn the player, and the player SHALL keep the facing it had when the stun started. Gravity and grounding still apply, so a player stunned in the air falls straight down. When the stun ends, held move input moves the player again from the next update, with no need to release and press again.

#### Scenario: Holding a direction through a stun
- **WHEN** the player holds screen-right through a stun
- **THEN** it does not move or turn during the stun, and moves toward screen-right at max speed from the update after the stun ends

#### Scenario: Stick input while stunned
- **WHEN** the player is stunned and the gamepad left stick is rotated in a full circle
- **THEN** the player's facing does not change until the stun ends
