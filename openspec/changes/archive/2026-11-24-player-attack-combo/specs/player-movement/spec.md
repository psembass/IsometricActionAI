# Spec Delta

## MODIFIED Requirements

### Requirement: Facing follows the movement direction
While moving, the player SHALL turn about the Y axis toward the current movement direction along the shortest rotation, fast enough that a 180 degree reversal completes within 0.1 seconds. The turn rate is configurable and defaults to 1800 degrees per second. While an attack or recovery is active, facing is instead governed by the attack facing rules and MUST NOT follow move input.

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

## ADDED Requirements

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
