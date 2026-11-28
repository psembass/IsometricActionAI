# Spec Delta

## ADDED Requirements

### Requirement: Move input is ignored while dead
From the frame the player dies, move input SHALL be ignored. The player MUST NOT move along the ground or turn, and it SHALL keep the facing it had at death. The player SHALL stay where it died and MUST NOT fall through the ground.

#### Scenario: Holding a direction at death
- **WHEN** the player holds W through the frame it dies and for 3 s after
- **THEN** its position along the ground and its facing do not change after the death frame

#### Scenario: Stick input after death
- **WHEN** the player is dead and the gamepad left stick is pushed
- **THEN** the player does not move or turn
