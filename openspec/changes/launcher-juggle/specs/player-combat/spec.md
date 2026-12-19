## ADDED Requirements

### Requirement: Attacks can launch, hold or slam enemies
Each combo attack SHALL carry a launch height, a hold time and a slam flag, passed with its hits as defined in enemy-airborne. In the combo tree, S SHALL launch 2.0 m, AirAttack1 and AirAttack2 SHALL hold for 24 frames, and the plunge SHALL slam. The plunge's hitbox reaches high enough to hit an enemy at jump height. A negative launch height or hold MUST be rejected as invalid configuration, with an error naming the move and the field.

#### Scenario: Uppercut then air combo
- **WHEN** the player presses S, then Jump after S's hit, then N three times in the air
- **THEN** the enemy is launched, AirAttack1 and AirAttack2 hit it and keep it up, and the plunge's slam drives it to the ground

#### Scenario: Negative hold
- **WHEN** AirAttack1's hold is configured to -5 frames
- **THEN** an error naming AirAttack1's hold is logged, and attack presses do nothing
