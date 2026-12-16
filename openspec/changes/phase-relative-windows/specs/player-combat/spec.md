## MODIFIED Requirements

### Requirement: Invalid configuration is rejected
A configuration SHALL be rejected when any move, including the dash attack and the plunge, breaks the move-timing validation rules, or when any of these hold:
- a move that can chain (N1, N2, N3, or Attack1 and Attack2 in the fallback) has no Chain window or more than one;
- a lunge end is not a valid point in the move's startup or active phase, or at the recovery's start;
- the buffer, a lunge distance, a stun length, a hitstop length, a knockback or a crossfade is negative;
- an end-of-move turn start is not a valid point;
- a move's number of Hit windows differs from its number of configured hits;
- a configured hit of a Hit window has a damage below 1 or a hitbox size that is not greater than zero on every axis;
- a damage is negative.

A rejected configuration MUST be reported as an error naming the move and the invalid field, and attacks are disabled. Chain windows on enders are not checked.

#### Scenario: Window outside its attack and recovery
- **WHEN** N2's Chain window end is configured at recovery position 1.1
- **THEN** an error naming N2's Chain window end is logged, and attack presses do nothing

#### Scenario: Window reaching into the recovery is valid
- **WHEN** N2's Chain window is configured to end at recovery position 0.75
- **THEN** the configuration is accepted

#### Scenario: Hit window past the attack's end
- **WHEN** N1's Hit window is configured to end at recovery position 0.1
- **THEN** an error naming N1's Hit window end is logged, and attack presses do nothing

#### Scenario: Active hit with no damage
- **WHEN** N2 has a Hit window and its damage is 0
- **THEN** an error naming N2's damage is logged, and attack presses do nothing

#### Scenario: Empty hit window disables the hit
- **WHEN** N1 has no Hit window, no configured hits and damage 0
- **THEN** the configuration is accepted and N1 never hits anything

#### Scenario: Negative stun time
- **WHEN** NNS's stun is configured as -12 frames
- **THEN** an error naming NNS's stun is logged, and attack presses do nothing

#### Scenario: Zero stun time is valid
- **WHEN** N1's stun is configured as 0 frames
- **THEN** the configuration is accepted and N1 damages enemies without stunning them

#### Scenario: Chain move without a Chain window
- **WHEN** N3 has no Chain window
- **THEN** an error naming N3's Chain window is logged, and attack presses do nothing

#### Scenario: Ender's Chain window is not checked
- **WHEN** NNS has no Chain window
- **THEN** the configuration is accepted

## ADDED Requirements

### Requirement: The lunge and the end turn are placed with phase points
A combo move's lunge SHALL spread from the move's start to its lunge end, a phase point as defined in move-timing. A move's end-of-move turn SHALL apply from its turn start, also a phase point. Both resolve to frames from the current phase lengths, so changing a phase length moves them with the phases.

#### Scenario: Lunge follows a faster startup
- **WHEN** N1's lunge ends at startup position 0.5, and its startup is changed from 12 to 8 frames
- **THEN** the lunge spreads over 4 frames instead of 6, and the configuration is still valid

#### Scenario: NS turn start follows its active phase
- **WHEN** NS's turn starts at recovery position 0, and its active phase is shortened by 5 frames
- **THEN** a dash during NS's recovery still turns the facing 180°, and a dash during its active phase does not
