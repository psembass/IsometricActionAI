# player-hud Specification

## Purpose

Defines the on-screen player health bar: what it shows, when it updates, and how it behaves at death or when the player's health is not available.

## Requirements

### Requirement: The HUD shows the player's current and max HP
While the game runs, a health bar SHALL be visible in a fixed screen corner. Its fill SHALL be current HP divided by max HP, from 0 (empty) to 1 (full), and a label SHALL read "<current> / <max>" in whole numbers.

#### Scenario: Full at start
- **WHEN** Play mode starts and the player has 100 of 100 HP
- **THEN** the bar is full and the label reads "100 / 100"

#### Scenario: Other max HP
- **WHEN** the player's health configuration gives 80 max HP and Play mode starts
- **THEN** the bar is full and the label reads "80 / 80"

### Requirement: The bar updates on each hit the player takes
The bar SHALL update in the same frame as each damage notification of the player's health, using the HP left that the notification reports. It MUST NOT poll health every frame, and a hit that raises no damage notification MUST NOT change it.

#### Scenario: One hit
- **WHEN** the player at 100 of 100 HP takes an 8-damage hit
- **THEN** in that frame the fill is 0.92 and the label reads "92 / 100"

#### Scenario: Several hits
- **WHEN** the player at 100 of 100 HP takes hits of 8, 25 and 8
- **THEN** after the last hit the fill is 0.59 and the label reads "59 / 100"

#### Scenario: Ignored hit
- **WHEN** a hit is ignored because the player is invulnerable or dead
- **THEN** the bar does not change

### Requirement: The bar empties exactly at death
At the lethal hit the bar SHALL show an empty fill and "0 / <max>", even on overkill, and SHALL stay that way until the run restarts.

#### Scenario: Overkill
- **WHEN** the player at 10 of 100 HP takes a 25-damage hit
- **THEN** the fill is 0 and the label reads "0 / 100", not a negative number

#### Scenario: Same-frame hits after death
- **WHEN** a second hit lands in the same frame after the lethal hit
- **THEN** the bar still shows "0 / 100"

### Requirement: The bar's display rules are independent of the UI
The rules that turn HP into a fill and a label SHALL be testable without a scene, a canvas or a running game, and the visual view SHALL only render what those rules produce.

#### Scenario: Rules tested alone
- **WHEN** the display rules are given 100 max HP and then a damage result leaving 37 HP
- **THEN** they report a fill of 0.37 and the label "37 / 100" with no UI object involved

### Requirement: A missing player health is reported, not crashed on
If the health bar has no player health to show, or that health has no configuration, it SHALL log one error naming the health bar and hide itself. It MUST NOT log further errors each frame.

#### Scenario: Health not assigned
- **WHEN** Play mode starts with the health bar not linked to any player health
- **THEN** one error naming the health bar is logged and the bar is hidden
