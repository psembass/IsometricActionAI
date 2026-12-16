## MODIFIED Requirements

### Requirement: Swing tuning is validated
A negative frame count, damage or stun on the player MUST be reported as an error naming the field and enemy, and that field SHALL be used as 0. A too-short wind-up, an active phase of 0 frames or a damage below 1 MUST be reported naming the field, which SHALL be raised to the minimum telegraph, 1 frame or 1 damage. Windows keep their phase points. A window breaking the move-timing rules, or a hitbox not greater than zero on every axis, MUST be reported naming the field, and the enemy SHALL not swing.

A missing configuration MUST be reported as an error naming the enemy, which SHALL then never swing.

The minimum telegraph is 15 frames.

#### Scenario: Wind-up too short to read
- **WHEN** an orc's wind-up is set to 6 frames, and its Hit window covers its whole active phase
- **THEN** an error naming the wind-up field is logged, the wind-up is 15 frames, and the Hit window still opens on the first active frame

#### Scenario: Negative stun on the player
- **WHEN** an orc's stun on the player is set to -30 frames
- **THEN** an error naming the stun field and the orc is logged, and its hits do not stun the player

#### Scenario: Hit window outside the active phase
- **WHEN** an orc's Hit window is set to end inside its recovery
- **THEN** an error naming the Hit window end and the orc is logged, and the orc never swings

#### Scenario: Missing configuration
- **WHEN** an orc has no attack configuration and Play mode starts
- **THEN** one error naming the orc is logged, the orc still chases and faces the player, and it never deals damage
