## ADDED Requirements

### Requirement: Each enemy damaged by the player adds to the combo
Each time a player attack removes HP from an enemy, the combo count SHALL go up by 1 per enemy damaged. A hit that removes no HP MUST NOT change the count. Damage dealt by enemies MUST NOT change the count.

#### Scenario: Three hits
- **WHEN** the player's attacks damage an enemy three times, each within the timeout of the one before
- **THEN** the count is 3

#### Scenario: One swing, two enemies
- **WHEN** one hit window of the player's attack damages two enemies
- **THEN** the count goes up by 2

#### Scenario: Hit that removes no HP
- **WHEN** the player's attack overlaps a dead or invulnerable enemy
- **THEN** the count does not change

### Requirement: Taking damage breaks the combo
When the player loses HP, the count SHALL go back to 0. Guarded chip damage counts as losing HP. A hit that removes no HP from the player MUST NOT break the combo.

#### Scenario: Hit by an orc
- **WHEN** the count is 6 and an orc's attack removes HP from the player
- **THEN** the count is 0

#### Scenario: Invulnerable during a dash
- **WHEN** the count is 6 and an attack reaches the player while invulnerable
- **THEN** the count stays 6

### Requirement: The combo times out
When no player attack has damaged an enemy for the timeout, the count SHALL go back to 0. The timeout SHALL default to 3 seconds and be tunable in the Inspector. Each enemy damaged restarts the timeout.

#### Scenario: Just inside the timeout
- **WHEN** the count is 4 and the next hit lands 2.9 s after the last one, with a 3 s timeout
- **THEN** the count is 5

#### Scenario: Timeout reached
- **WHEN** the count is 4 and 3 s pass with no enemy damaged, with a 3 s timeout
- **THEN** the count is 0

#### Scenario: Shorter timeout
- **WHEN** the timeout is set to 1.5 s and 1.5 s pass after a hit
- **THEN** the count is 0

### Requirement: The HUD shows the combo in the top-right corner
While the count is at least the minimum shown (2 by default, tunable), a label in the top-right corner of the screen SHALL read "Combo" followed by the count, for example "Combo 6". Below the minimum it SHALL be hidden. It SHALL update in the frame the count changes.

#### Scenario: Six hits
- **WHEN** the count is 6
- **THEN** the top-right label reads "Combo 6"

#### Scenario: First hit
- **WHEN** the count is 1 and the minimum shown is 2
- **THEN** no combo label is visible

#### Scenario: Combo broken
- **WHEN** the count goes back to 0
- **THEN** the label is hidden

### Requirement: The combo rules are independent of the UI
The counting, break and timeout rules SHALL be testable without a scene, a canvas or a running game.

#### Scenario: Rules tested alone
- **WHEN** the rules are given two hits at 0 s and 1 s and then the time 4.0 s with a 3 s timeout
- **THEN** they report a count of 2 at 1 s and 0 at 4.0 s, with no UI object involved

### Requirement: Missing references are reported, not crashed on
If the combo label has no player hit detector, no player health or no text to write to, it SHALL log one error naming the combo label and hide itself. It MUST NOT log errors each frame.

#### Scenario: Detector not assigned
- **WHEN** Play mode starts with the combo label not linked to the player's hit detector
- **THEN** one error naming the combo label is logged and the label is hidden
