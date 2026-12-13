# run-victory Specification

## Purpose
Defines how a run ends in victory: after all waves are cleared, the player is frozen and offered the "Thank you for playing" end screen with a single Play again.

## Requirements

### Requirement: The victory screen appears after a delay
A designer-editable delay after "all waves cleared" is reported, the game SHALL show the end screen with the victory title. Before the delay ends, no end screen MUST be visible. The delay SHALL follow game time.

#### Scenario: Victory timing
- **WHEN** the victory delay is 2 s and the last wave is cleared
- **THEN** no end screen is visible 1.9 s later, and the victory end screen is visible from 2 s later

#### Scenario: Not cleared yet
- **WHEN** wave 4 still has an enemy alive
- **THEN** no victory end screen is visible

### Requirement: The player is frozen when the victory screen appears
When the victory end screen appears, the player SHALL stop and MUST ignore move, attack, Dash and Jump input until the run restarts. The player MUST NOT play the death animation.

#### Scenario: Running when the screen appears
- **WHEN** the player is holding a move direction as the victory end screen appears
- **THEN** the player stops and does not move, turn, attack, dash or jump again

### Requirement: Play again after victory reloads the run once
While the victory end screen is visible, Play again SHALL reload the current scene, by the same inputs as after death: clicking the label, Submit (Enter, gamepad South), or the Restart binding (R, gamepad Start). A victory SHALL lead to at most one reload.

#### Scenario: Click
- **WHEN** the victory end screen is visible and "Play again" is clicked
- **THEN** the scene reloads with the player at full HP and wave 1 not yet started

#### Scenario: Double press
- **WHEN** the victory end screen is visible and Enter and R are pressed in the same frame
- **THEN** the scene is reloaded exactly once

#### Scenario: Restart key before the screen
- **WHEN** the last wave is cleared, the victory delay is running, and R is pressed
- **THEN** nothing happens

### Requirement: The dead player gets no victory
If the player is dead when "all waves cleared" is reported, or dies during the victory delay, the victory end screen MUST NOT be shown; the death end screen is shown as usual.

#### Scenario: Dead when the last enemy dies
- **WHEN** the player's death and the last wave's clear happen in the same frame
- **THEN** the end screen shows "Game Over" and never "Thank you for playing"

### Requirement: Victory tuning is designer-editable and validated
The victory delay SHALL come from a designer-editable configuration and MUST NOT be negative. A missing or invalid configuration MUST be reported as one error naming the object, and the victory end screen SHALL then appear with no delay. A missing wave spawner MUST be reported as one error, and victory then never triggers.

#### Scenario: Missing configuration
- **WHEN** the victory component has no configuration and the last wave is cleared
- **THEN** one error naming the object is logged and the victory end screen appears in the next frame at the latest
