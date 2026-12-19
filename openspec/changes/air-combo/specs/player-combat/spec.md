## ADDED Requirements

### Requirement: Two air attacks lead to the plunge
The combo tree SHALL have two air moves, AirAttack1 and AirAttack2, configured like every other move:
- The first normal press of a jump, during Rising or Falling, starts AirAttack1 in that update. That press does not also count as a press during AirAttack1.
- A normal press in AirAttack1's Chain window starts AirAttack2.
- A normal press in AirAttack2's Chain window, or a strong press in either Chain window, starts the plunge and ends the air move.
- Early presses are buffered as on the ground.

#### Scenario: Three normal presses in the air
- **WHEN** the player jumps and presses N three times, each inside the current move's Chain window
- **THEN** AirAttack1, AirAttack2 and a plunge start in order, and the plunge slam starts on landing

#### Scenario: Strong press in the air
- **WHEN** the player jumps and presses S during Rising
- **THEN** a plunge starts at once, and no air attack starts

#### Scenario: Strong press during AirAttack1
- **WHEN** the player presses S during AirAttack1's startup, within the input buffer of its Chain window
- **THEN** the plunge starts when the Chain window opens, or when AirAttack1's active phase ends if that is later

#### Scenario: Air combo ends without a plunge
- **WHEN** the player starts AirAttack1 and presses nothing more
- **THEN** AirAttack1 plays to the end of its recovery, the player falls, and nothing starts on landing


### Requirement: Air moves never restart a ground combo
A press after an air move's Chain window has closed SHALL be dropped. It MUST NOT start a ground move, either then or when the air move ends.

#### Scenario: Late press after AirAttack2
- **WHEN** the player presses N during AirAttack2's recovery after its Chain window closed
- **THEN** the press is dropped, and no attack starts, then or when AirAttack2 ends

### Requirement: The air combo is used once per jump
A jump SHALL allow one air combo. After the air combo has started in a jump, a later normal press in that jump starts a plunge, as with the linear fallback combo. The next jump allows the air combo again.

#### Scenario: Second air combo in one jump
- **WHEN** the player starts AirAttack1, lets the combo end, and presses N again while falling
- **THEN** a plunge starts, not AirAttack1

#### Scenario: Next jump
- **WHEN** the player lands after an air combo and jumps again
- **THEN** a normal press in the air starts AirAttack1

### Requirement: Only the combo tree has air moves
The combo tree configuration SHALL configure AirAttack1 and AirAttack2. Each MUST pass the same validation as a chain move, including exactly one Chain window. The linear fallback configuration has no air moves.

#### Scenario: Fallback configuration in the air
- **WHEN** the player uses `PlayerComboConfig` and presses N in the air
- **THEN** a plunge starts, as before this change

#### Scenario: Air move without a Chain window
- **WHEN** a designer removes AirAttack1's Chain window
- **THEN** the configuration is rejected with an error naming AirAttack1
