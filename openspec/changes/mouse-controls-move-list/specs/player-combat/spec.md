## MODIFIED Requirements

### Requirement: Attack is bound on keyboard/mouse and gamepad
The normal attack input SHALL be triggered by the left mouse button and by the gamepad's West face button. Both MUST produce identical combo behavior. The strong attack input SHALL be triggered by the right mouse button. The strong attack has no gamepad binding yet. The guard (block/parry) input SHALL be triggered by the middle mouse button and by the gamepad's right shoulder. The right mouse button and the Q key MUST NOT trigger the guard.

#### Scenario: Gamepad matches mouse
- **WHEN** the player performs the same normal-attack press timing once with the left mouse button and once with the gamepad West button
- **THEN** the same sequence of attacks and recoveries plays in both cases

#### Scenario: Right click is the strong attack
- **WHEN** the player is idle and presses the right mouse button
- **THEN** S starts and the player does not guard

#### Scenario: Middle click guards
- **WHEN** the player is idle and holds the middle mouse button
- **THEN** the player guards, and no attack starts

#### Scenario: Q no longer guards
- **WHEN** the player is idle and holds Q
- **THEN** the player does not guard
