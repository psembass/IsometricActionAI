## ADDED Requirements

### Requirement: Move input is ignored while stunned
While the player is stunned, move input SHALL NOT translate or turn the player, and the player SHALL keep the facing it had when the stun started. Gravity and grounding still apply, so a player stunned in the air falls straight down. When the stun ends, held move input moves the player again from the next update, with no need to release and press again.

#### Scenario: Holding a direction through a stun
- **WHEN** the player holds screen-right through a stun
- **THEN** it does not move or turn during the stun, and moves toward screen-right at max speed from the update after the stun ends

#### Scenario: Stick input while stunned
- **WHEN** the player is stunned and the gamepad left stick is rotated in a full circle
- **THEN** the player's facing does not change until the stun ends
