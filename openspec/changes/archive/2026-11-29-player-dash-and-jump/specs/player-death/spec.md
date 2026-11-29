# Spec Delta

## MODIFIED Requirements

### Requirement: A dead player cannot act
While Dead, the player SHALL ignore move, attack, Dash and Jump input from keyboard, mouse and gamepad. It MUST NOT move along the ground, turn, lunge, dash or jump, or start, buffer or chain an attack, and no attack hit window of the player MUST open. A dash or jump that is running when the player dies SHALL end in that frame, and its invulnerability window, if open, closes.

#### Scenario: Attack pressed after death
- **WHEN** the player is Dead and the attack button is pressed
- **THEN** no attack starts and no damage is dealt

#### Scenario: Movement held through death
- **WHEN** the player holds a move direction through the frame it dies and after
- **THEN** the player stops in that frame and does not move or turn again

#### Scenario: Buffered press at death
- **WHEN** an attack press is buffered at the moment the player dies
- **THEN** the buffered attack never starts

#### Scenario: Dash or jump pressed after death
- **WHEN** the player is Dead and Dash and Jump are each pressed
- **THEN** the player neither dashes nor leaves the ground

#### Scenario: Killed after a dash's invulnerability window
- **WHEN** the player takes a lethal hit 0.28 s into a 0.3 s dash, after its invulnerability window has closed
- **THEN** in that frame the dash stops, the player is Dead and plays its death animation, and it does not cover the rest of the dash distance
