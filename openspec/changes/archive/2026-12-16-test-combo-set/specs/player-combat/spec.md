# Spec Delta

## ADDED Requirements

### Requirement: An optional test combo set runs on its own input
The player MAY have a second combo configuration, the test set (`TestComboConfig`), next to `PlayerComboConfig`. It SHALL be validated by the same rules as the main configuration, and SHALL run through the same combo rules, hit windows, hitstop, lunge and animation as the main set, with its own attacks, frame data, windows, hit values and animation segments. It is started by the test attack input, bound to the middle mouse button only. When no test configuration is assigned, test attack presses do nothing. An invalid test configuration MUST be reported as an error naming the attack and field, and disables attacks like an invalid main configuration.

#### Scenario: Middle click starts the test set
- **WHEN** a test configuration is assigned, the player is idle and presses the middle mouse button
- **THEN** the test set's Attack1 starts in that update, with the test set's frame data and animation

#### Scenario: Left click is unchanged
- **WHEN** a test configuration is assigned and the player performs a three-hit combo with the left mouse button
- **THEN** the main set's Attack1, Attack2 and Attack3 play with exactly the timings and animations they have without a test configuration

#### Scenario: No test configuration
- **WHEN** no test configuration is assigned and the player presses the middle mouse button
- **THEN** no attack starts and no error is logged

#### Scenario: Invalid test configuration
- **WHEN** the test configuration's Attack1 has no Chain window
- **THEN** an error naming the test configuration and Attack1's Chain window is logged, and attack presses do nothing

### Requirement: The button that starts a combo picks its set
A combo SHALL use the set of the input that started it: from idle, by cutting Attack3's recovery, by cutting the dash attack's or the plunge's recovery, or by a restart press remembered near the end of a recovery. Within a combo, only presses of the same input chain or are remembered for a chain. A press of the other input MUST be ignored unless it starts a new combo as above, in which case the new combo uses that input's set.

#### Scenario: Chain with the same button
- **WHEN** the player starts a combo with the middle mouse button and presses it again inside Attack1's Chain window
- **THEN** the test set's Attack2 starts

#### Scenario: Other button does not chain
- **WHEN** the player starts a combo with the middle mouse button and presses the left mouse button inside the test Attack1's Chain window
- **THEN** no attack starts, and the test Attack1's recovery plays

#### Scenario: Other button restarts after Attack3
- **WHEN** the player is in the main set's Attack3 recovery and presses the middle mouse button
- **THEN** the recovery stops and the test set's Attack1 starts in that update

#### Scenario: Remembered restart keeps its set
- **WHEN** the main Attack1's Chain window has closed and the player presses the middle mouse button within the buffer before the recovery ends
- **THEN** the test set's Attack1 starts when the recovery ends

### Requirement: The dash attack and plunge always use the main set
The dash attack and the plunge SHALL be started only by the main attack input and SHALL use the main set's configuration. The test attack input during a dash or in the air MUST be ignored. A test attack press during a dash recovery or a landing SHALL cut it, like a main attack press, and start the test set's Attack1.

#### Scenario: Middle click during a forward dash
- **WHEN** the player presses the middle mouse button during a forward dash
- **THEN** no dash attack starts and the dash continues

#### Scenario: Middle click after a dash
- **WHEN** the player presses the middle mouse button during a dash's recovery
- **THEN** the recovery ends and the test set's Attack1 starts
