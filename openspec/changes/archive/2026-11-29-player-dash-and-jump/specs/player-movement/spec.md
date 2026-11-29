# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

### Requirement: Move input is ignored during a dash and while landing
While a dash or its recovery is active, or while the player is landing from a jump, move input SHALL NOT translate the player. During a dash, only the dash moves the player. Gravity and grounding still apply. When the dash recovery or the landing ends, held move input moves the player again from the next update, with no need to release and press again.

#### Scenario: Holding back during a forward dash
- **WHEN** the player dashes forward while holding the opposite direction
- **THEN** the player covers the full dash distance forward, and move input adds no displacement

#### Scenario: Movement resumes after a dash
- **WHEN** the player keeps holding a direction as a dash's recovery ends
- **THEN** the player moves in that direction at max speed from the next update
