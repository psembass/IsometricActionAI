# player-hud Specification

## Purpose

Defines the on-screen player health bar: what it shows, when it updates, and how it behaves at death or when the player's health is not available.

## Requirements

### Requirement: The HUD shows the player's current and max HP
While the game runs, a health bar SHALL be visible in a fixed screen corner. Its fill SHALL be current HP divided by max HP, from 0 (empty) to 1 (full). The bar MUST NOT show HP as numbers or any other text.

#### Scenario: Full at start
- **WHEN** Play mode starts and the player has 100 of 100 HP
- **THEN** the bar is full and no HP numbers are shown

#### Scenario: Other max HP
- **WHEN** the player's health configuration gives 80 max HP and Play mode starts
- **THEN** the bar is full

### Requirement: The bar updates on each hit the player takes
The bar SHALL update in the same frame as each damage notification of the player's health, using the HP left that the notification reports. It MUST NOT poll health every frame, and a hit that raises no damage notification MUST NOT change it.

#### Scenario: One hit
- **WHEN** the player at 100 of 100 HP takes an 8-damage hit
- **THEN** in that frame the fill is 0.92

#### Scenario: Several hits
- **WHEN** the player at 100 of 100 HP takes hits of 8, 25 and 8
- **THEN** after the last hit the fill is 0.59

#### Scenario: Ignored hit
- **WHEN** a hit is ignored because the player is invulnerable or dead
- **THEN** the bar does not change

### Requirement: The bar empties exactly at death
At the lethal hit the bar SHALL show an empty fill, even on overkill, and SHALL stay that way until the run restarts.

#### Scenario: Overkill
- **WHEN** the player at 10 of 100 HP takes a 25-damage hit
- **THEN** the fill is 0, not negative

#### Scenario: Same-frame hits after death
- **WHEN** a second hit lands in the same frame after the lethal hit
- **THEN** the fill is still 0

### Requirement: The bar's display rules are independent of the UI
The rules that turn HP into a fill SHALL be testable without a scene, a canvas or a running game, and the visual view SHALL only render what those rules produce.

#### Scenario: Rules tested alone
- **WHEN** the display rules are given 100 max HP and then a damage result leaving 37 HP
- **THEN** they report a fill of 0.37 with no UI object involved

### Requirement: A missing player health is reported, not crashed on
If the health bar has no player health to show, or that health has no configuration, it SHALL log one error naming the health bar and hide itself. It MUST NOT log further errors each frame.

#### Scenario: Health not assigned
- **WHEN** Play mode starts with the health bar not linked to any player health
- **THEN** one error naming the health bar is logged and the bar is hidden

### Requirement: The bar uses the designed lifebar art
The bar SHALL be drawn with the project's lifebar art: an ornate frame around a dark slot, always fully shown, and a glowing red fill inside the slot. The red SHALL cover the slot from its left end to the fill fraction of the slot's length. The frame and the unfilled part of the slot SHALL look the same at every fill.

#### Scenario: Three quarters
- **WHEN** the player has 75 of 100 HP
- **THEN** red covers the left three quarters of the slot, and the right quarter shows the dark empty slot

#### Scenario: Empty
- **WHEN** the player's HP reaches 0
- **THEN** no red is visible and the frame and dark slot are still shown

#### Scenario: Full
- **WHEN** the player has max HP
- **THEN** red fills the whole slot, including its pointed ends, and no red is drawn outside the slot
