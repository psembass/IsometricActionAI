## RENAMED Requirements

- FROM: `### Requirement: A "You died" prompt appears after a delay`
- TO: `### Requirement: A Game Over end screen appears after a delay`

## MODIFIED Requirements

### Requirement: A Game Over end screen appears after a delay
A configurable delay after the player dies (by default about as long as the death animation), the game SHALL show the end screen with the title "Game Over" and the "Play again" label, as defined in end-screen. Before the delay ends, no end screen MUST be visible. The delay SHALL follow game time.

#### Scenario: Prompt timing
- **WHEN** the prompt delay is 2 s and the player dies
- **THEN** the end screen is hidden 1.9 s after death and visible from 2 s after death

#### Scenario: Zero delay
- **WHEN** the prompt delay is 0 s and the player dies
- **THEN** the end screen is visible in the next frame at the latest

#### Scenario: Prompt hidden while alive
- **WHEN** Play mode starts
- **THEN** no end screen is visible

### Requirement: Restart reloads the run at full health
While the end screen is visible, choosing Play again SHALL reload the current scene. The player then starts at full HP, enemies at their start state, and nothing from the previous run carries over. Play again SHALL be possible by clicking the label, by Submit (Enter, gamepad South) while it is selected, and by the Restart binding (R, gamepad Start).

#### Scenario: Click restart
- **WHEN** the end screen is visible and "Play again" is clicked
- **THEN** the scene reloads, the player has 100 of 100 HP, the health bar is full and no end screen is visible

#### Scenario: Keyboard and gamepad restart
- **WHEN** the end screen is visible and R, Enter, gamepad Start or gamepad South is pressed
- **THEN** the scene reloads as with a click

#### Scenario: Restart key before the prompt
- **WHEN** the player is Dead, the end screen is not visible yet, and R is pressed
- **THEN** nothing happens
