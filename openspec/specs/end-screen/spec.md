# end-screen Specification

## Purpose
Defines the screen that ends a run, after a death or after the last wave is cleared: its look, its title per outcome and its Play again action.

## Requirements

### Requirement: The end screen uses the gothic display font
The end screen's title and its Play again label SHALL be set in the project's gothic display font (Grenze Gotisch). No other end-screen text MUST be shown.

#### Scenario: Font on death
- **WHEN** the end screen is shown after the player dies
- **THEN** both the title and the Play again label use the gothic font

### Requirement: The title names the outcome
The end screen SHALL show the title "Game Over" after the player died, and "Thank you for playing" after all waves were cleared.

#### Scenario: Death title
- **WHEN** the end screen appears after the player died
- **THEN** the title reads "Game Over"

#### Scenario: Victory title
- **WHEN** the end screen appears after the last wave was cleared
- **THEN** the title reads "Thank you for playing"

### Requirement: Play again is a text label that reddens on hover
The restart action SHALL be shown as the text "Play again" with no button box or background. While the mouse pointer is over it, the text SHALL turn red; otherwise it SHALL keep its normal light colour.

#### Scenario: Hover
- **WHEN** the end screen is visible and the mouse moves over "Play again"
- **THEN** the text turns red, and it returns to its normal colour when the mouse moves away

#### Scenario: No box
- **WHEN** the end screen is visible
- **THEN** no button rectangle is drawn behind "Play again"

### Requirement: Only one end screen per run
Once an end screen has been shown, a later outcome in the same run MUST NOT change its title or show it again.

#### Scenario: Last enemy and player die together
- **WHEN** the player and the last enemy of the last wave die in the same frame
- **THEN** a single end screen is shown, and its title does not change afterwards
