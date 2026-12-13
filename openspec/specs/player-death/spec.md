# player-death Specification

## Purpose

Defines what happens when the player's health reaches zero: the player enters a final Dead state, stops acting, plays its death, ignores later hits, and is offered a single restart of the run through the "Game Over" end screen (see end-screen).

## Requirements

### Requirement: The player enters a final Dead state when its health dies
When the player's health raises its death notification, the player SHALL enter Dead in that same frame, from any situation (idle, moving, attacking or recovering). Dead SHALL be final for the run. Nothing but a restart MUST bring the player back.

#### Scenario: Killed while running
- **WHEN** the player takes a lethal hit while running
- **THEN** in that frame the player is Dead, stops moving and plays its death animation

#### Scenario: Killed mid-combo
- **WHEN** the player takes a lethal hit during Attack2
- **THEN** in that frame the combo ends, the player is Dead and plays its death animation, not Attack2's recovery or idle

#### Scenario: Dead stays dead
- **WHEN** the player has been Dead for 10 s
- **THEN** it is still Dead, and no input or hit changes that

### Requirement: A dead player cannot act
While Dead, the player SHALL ignore move, attack, Dash and Jump input from keyboard, mouse and gamepad. It MUST NOT move along the ground, turn, lunge, dash or jump, or start, buffer or chain an attack, and no attack hit window of the player MUST open. A dash or jump that is running when the player dies SHALL end in that frame, and its invulnerability window, if open, closes.

#### Scenario: Attack pressed after death
- **WHEN** the player is Dead and the attack button is pressed
- **THEN** no attack starts and no damage is dealt

#### Scenario: Movement held through death
- **WHEN** the player holds a move direction through the frame it dies and after
- **THEN** the player stops in that frame and does not move or turn again

#### Scenario: Buffered press at death
- **WHEN** an attack press is buffered at the moment the player dies
- **THEN** the buffered attack never starts

#### Scenario: Dash or jump pressed after death
- **WHEN** the player is Dead and Dash and Jump are each pressed
- **THEN** the player neither dashes nor leaves the ground

#### Scenario: Killed after a dash's invulnerability window
- **WHEN** the player takes a lethal hit 0.28 s into a 0.3 s dash, after its invulnerability window has closed
- **THEN** in that frame the dash stops, the player is Dead and plays its death animation, and it does not cover the rest of the dash distance

### Requirement: Hits that arrive after the lethal hit change nothing
Once the lethal hit has landed, every later hit on the player SHALL be ignored, whether it comes in the same frame or later, and from the same enemy or another. An ignored hit MUST NOT change HP, raise a damage or death notification, or change the health bar.

#### Scenario: Two enemies hit in the same frame
- **WHEN** an Orc Destroyer's hit brings the player from 20 HP to 0 and an Orc Assassin's hit lands on the player in the same frame
- **THEN** the player has exactly one damage notification and one death notification for that frame, and HP stays at 0

#### Scenario: Hit on the body
- **WHEN** an enemy's hit window overlaps the dead player's body
- **THEN** no damage notification is raised

### Requirement: The player's own same-frame hit resolves before enemy hits
In a frame where the player's hit window is open and an enemy's lethal hit lands, the player's hit SHALL be resolved first and SHALL stand, so both can be hit in that frame. From the player's death onward, the player MUST NOT deal any damage.

#### Scenario: Trade in the same frame
- **WHEN** the player's open hit window overlaps an Orc Assassin with low HP in the same frame that an orc's hit kills the player
- **THEN** the Assassin takes the player's damage, and that is the last damage the player deals

#### Scenario: Window open after death
- **WHEN** the player dies during Attack3's wind-up, before its hit window would open
- **THEN** that hit window never opens

### Requirement: Enemies leave the dead player alone
Enemies SHALL treat the dead player as no target, as defined in enemy-ai and enemy-attack: running swings are cancelled, enemies return to Idle and do not notice the player again during that run.

#### Scenario: Orc next to the body
- **WHEN** the player has died and an orc stands next to the body
- **THEN** the orc is in Idle, plays its idle animation and does not swing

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

### Requirement: A death leads to at most one restart
Each death SHALL trigger at most one scene reload, even when several restart inputs arrive in the same or following frames.

#### Scenario: Double press
- **WHEN** the prompt is visible and Enter and R are pressed in the same frame, then R again in the next frame
- **THEN** the scene is reloaded exactly once

### Requirement: Death tuning is designer-editable and validated
The prompt delay and the crossfade into the death animation SHALL come from a designer-editable configuration and MUST NOT be negative. A missing or invalid configuration MUST be reported as one error naming the player object. In that case the player still dies and cannot act, and the prompt appears with no delay, so the run can always be restarted.

#### Scenario: Negative delay
- **WHEN** the configuration has a prompt delay of -1 s
- **THEN** validation fails with an error that names the prompt delay

#### Scenario: Missing configuration
- **WHEN** the player has no death configuration and dies
- **THEN** one error naming the player is logged, the player is Dead and cannot act, and the prompt appears in the next frame at the latest
