## MODIFIED Requirements

### Requirement: A jump press while grounded launches the player in the same update
When the player is alive, grounded and not stunned, and not in a dash's movement, a Jump press SHALL launch the player upwards in the same update. Each press counts once, and holding the button MUST NOT start further jumps. A Jump press while stunned SHALL be ignored and is not remembered.

#### Scenario: Jump from idle
- **WHEN** the player stands idle and presses Jump
- **THEN** the player leaves the ground in that update

#### Scenario: Holding does not bounce
- **WHEN** the player presses Jump and holds it through the landing
- **THEN** the player lands and stays on the ground

#### Scenario: Jump while stunned
- **WHEN** the player presses Jump during a stun and not afterwards
- **THEN** no jump starts, during the stun or after it
