## MODIFIED Requirements

### Requirement: Every combo timing comes from one configuration asset
All combo timings SHALL be read from a designer-editable combo configuration: the `ComboConfig` ScriptableObject, with the player's instance named `PlayerComboConfig`. Each attack's configuration, including the dash attack's, covers its duration, chain window start and end, recovery duration, lunge distance and lunge duration, and its hit values: hit window start and end, damage, stun time, and hitbox center offset and size. The dash attack's chain window is not used. The configuration also holds the input buffer duration and the animation crossfade times. These values MUST NOT be hard-coded.

#### Scenario: Changing a duration changes the timeline
- **WHEN** a designer changes Attack1's recovery duration from 0.917 s to 0.5 s and the player performs a single attack
- **THEN** the player returns to idle 0.5 s after Attack1 ends

#### Scenario: Changing damage changes the hit
- **WHEN** a designer changes Attack3's damage from 25 to 40 and Attack3 hits the training dummy
- **THEN** the dummy takes 40 damage

#### Scenario: Changing the dash attack's damage
- **WHEN** a designer changes the dash attack's damage from 20 to 35 and the dash attack hits the training dummy
- **THEN** the dummy takes 35 damage

#### Scenario: Changing the stun time
- **WHEN** a designer changes Attack1's stun time from 0.5 s to 0.7 s and Attack1 hits an Orc Assassin
- **THEN** the Assassin is stunned for 0.7 s

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no combo configuration assigned
- **THEN** an error naming the player object is logged to the console, and attack presses do nothing

### Requirement: Invalid configuration is rejected
A configuration SHALL be rejected when any of these hold:
- a duration is not greater than zero;
- a chain window starts before 0 or after its end;
- a chain window ends after its attack's duration plus its recovery duration;
- a lunge lasts longer than its attack;
- the buffer or a lunge distance is negative;
- a hit window starts before 0, after its end, or ends after its attack's duration;
- an attack with a non-empty hit window has a damage below 1 or a hitbox size that is not greater than zero on every axis;
- a damage is negative;
- a stun time is negative.

A rejected configuration MUST be reported as an error naming the invalid field, and attacks are disabled.

#### Scenario: Window outside its attack and recovery
- **WHEN** Attack2's chain window is configured to end at 1.6 s while Attack2 lasts 0.542 s and its recovery 0.958 s (1.5 s in total)
- **THEN** an error naming Attack2's chain window end is logged, and attack presses do nothing

#### Scenario: Window reaching into the recovery is valid
- **WHEN** Attack2's chain window is configured to end at 1.2 s
- **THEN** the configuration is accepted

#### Scenario: Hit window past the attack's end
- **WHEN** Attack1 lasts 0.417 s and its hit window is configured to end at 0.5 s
- **THEN** an error naming Attack1's hit window end is logged, and attack presses do nothing

#### Scenario: Active hit with no damage
- **WHEN** Attack2's hit window runs from 0.12 s to 0.25 s and its damage is 0
- **THEN** an error naming Attack2's damage is logged, and attack presses do nothing

#### Scenario: Empty hit window disables the hit
- **WHEN** Attack1's hit window starts and ends at 0.10 s and its damage is 0
- **THEN** the configuration is accepted and Attack1 never hits anything

#### Scenario: Negative stun time
- **WHEN** Attack3's stun time is configured as -0.2 s
- **THEN** an error naming Attack3's stun time is logged, and attack presses do nothing

#### Scenario: Zero stun time is valid
- **WHEN** Attack1's stun time is configured as 0
- **THEN** the configuration is accepted and Attack1 damages enemies without stunning them

## ADDED Requirements

### Requirement: A stun ends the combo and blocks attacks
When the player is stunned, its running combo SHALL end in that frame, from any phase, with any open hit window closed and any remembered press dropped. While the player is stunned, attack presses MUST be ignored and not remembered. These rules come from player-stun and do not change the combo rules for a player that is not stunned.

#### Scenario: Stunned during a hit window
- **WHEN** the player is stunned while Attack1's hit window is open
- **THEN** the hit window closes in that frame, and no later frame deals damage from that swing

#### Scenario: Attack after the stun
- **WHEN** a stun ends and the player then presses attack
- **THEN** Attack1 starts in that update
