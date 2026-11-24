# Spec Delta

## MODIFIED Requirements

### Requirement: Every combo timing comes from one configuration asset
All combo timings SHALL be read from a designer-editable combo configuration: the `ComboConfig` ScriptableObject, with the player's instance named `PlayerComboConfig`. Each attack's configuration covers its duration, chain window start and end, recovery duration, lunge distance and lunge duration, and its hit values: hit window start and end, damage, and hitbox center offset and size. The configuration also holds the input buffer duration and the animation crossfade times. These values MUST NOT be hard-coded.

#### Scenario: Changing a duration changes the timeline
- **WHEN** a designer changes Attack1's recovery duration from 0.917 s to 0.5 s and the player performs a single attack
- **THEN** the player returns to idle 0.5 s after Attack1 ends

#### Scenario: Changing damage changes the hit
- **WHEN** a designer changes Attack3's damage from 25 to 40 and Attack3 hits the training dummy
- **THEN** the dummy takes 40 damage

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
- a damage is negative.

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

## ADDED Requirements

### Requirement: Each attack opens a hit window on its own timeline
Each attack with a non-empty hit window SHALL open it when the attack's elapsed time reaches the window start and close it at the window end, both measured from the attack's start. A recovery never has an open hit window. The window follows scaled game time, so it does not open, close or expire while paused.

#### Scenario: Window opens and closes on time
- **WHEN** Attack1's hit window is configured from 0.10 s to 0.20 s and the player performs a single Attack1
- **THEN** Attack1's hit window is open from 0.10 s to 0.20 s into Attack1, and closed before and after

#### Scenario: Window inside a long frame
- **WHEN** Attack1's hit window is configured from 0.10 s to 0.20 s and one frame advances Attack1 from 0.05 s to 0.25 s
- **THEN** Attack1's hit window counts as active during that frame, and is closed at its end

#### Scenario: Paused while open
- **WHEN** Attack1's hit window is configured from 0.10 s to 0.20 s, and game time is paused 0.15 s into Attack1 for 2 seconds and then resumed
- **THEN** the hit window stays open through the pause and closes 0.05 s of game time after resuming

### Requirement: Ending an attack early closes its hit window
When an attack ends before its hit window closes, because the next attack starts or the combo is cancelled, its hit window SHALL close at that moment. A later attack opens its own window from its own start.

#### Scenario: Cancel during the hit window
- **WHEN** a cancel is requested 0.15 s into Attack1, while its hit window (0.10 s to 0.20 s) is open
- **THEN** the hit window closes in that update and no further hit is checked for Attack1

#### Scenario: Chain cuts the hit window
- **WHEN** Attack1's hit window is configured to end at 0.30 s, Attack2's is configured to start at 0.12 s, and the player chains into Attack2 at 0.25 s
- **THEN** Attack1's hit window closes at 0.25 s and Attack2's hit window opens 0.12 s after Attack2 starts
