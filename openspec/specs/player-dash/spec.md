# player-dash Specification

## Purpose

Defines the player's dash (dodge): how a press turns into a short, fast, directional move with an invulnerability window, how its direction picks one of four dash animations, when a dash may start, and which configuration tunes it.

Scenario values below use these example settings: dash distance 4 m, dash duration 0.3 s, dash recovery 0.15 s, invulnerability from 0 s to 0.25 s, cooldown 0.4 s. All times are measured from the start of the dash unless stated otherwise.

## Requirements

### Requirement: A dash press starts a dash in the same update
When the player is alive, grounded, not stunned, not dashing and not on cooldown, a Dash press SHALL start a dash in the same update. A Dash press while the player is stunned, as defined in player-stun, SHALL be ignored and not remembered. Each press counts once, and holding the button MUST NOT start further dashes.

#### Scenario: Dash from idle
- **WHEN** the player stands idle and presses Dash
- **THEN** a dash starts in that update

#### Scenario: Holding does not repeat
- **WHEN** the player presses Dash and holds it for 3 s
- **THEN** exactly one dash plays

#### Scenario: Dash during a stun
- **WHEN** the player is stunned on the ground, the dash is off cooldown, and the player presses Dash
- **THEN** no dash starts, and none starts when the stun ends

### Requirement: The dash follows the held move direction
A dash SHALL move the player along the camera-relative direction of the move input held when the dash starts. With no move input held, the dash SHALL go straight backwards, opposite to the player's facing. The direction MUST NOT change during the dash.

#### Scenario: Dash with input
- **WHEN** the player faces screen-up, holds screen-right and presses Dash
- **THEN** the player dashes toward screen-right

#### Scenario: Dash without input
- **WHEN** the player faces screen-up with no move input and presses Dash
- **THEN** the player dashes toward screen-down

#### Scenario: Input changes mid-dash
- **WHEN** the player starts a dash toward screen-right and then holds screen-up during the dash
- **THEN** the dash keeps going toward screen-right

### Requirement: The dash covers its configured distance over its configured duration
A dash SHALL move the player its configured distance along the dash direction, spread evenly over its configured duration, at full distance for any non-zero stick deflection. The dash MUST respect collisions, so a wall stops it. Gravity still applies.

#### Scenario: Distance on open ground
- **WHEN** the player dashes on open ground
- **THEN** the player is 4 m from its start position along the dash direction 0.3 s after the dash started, and it moved 2 m by 0.15 s

#### Scenario: Partial stick deflection
- **WHEN** the gamepad left stick is held at half deflection and Dash is pressed
- **THEN** the dash still covers 4 m

#### Scenario: Dash into a wall
- **WHEN** the player dashes toward a wall 1 m away
- **THEN** the player stops at the wall and does not pass through it

### Requirement: The dash is followed by a recovery that later actions can cut
After the dash's movement ends, a dash recovery of the configured duration SHALL follow, during which the player does not move. An attack press during the recovery SHALL end it and start Attack1 in that update. A jump press, or a dash press that the cooldown allows, SHALL end it and start that action. When the recovery ends, normal movement resumes.

#### Scenario: Recovery plays out
- **WHEN** the player dashes and presses nothing else
- **THEN** the player stands still from 0.3 s to 0.45 s, then moves again with the held move input

#### Scenario: Attack out of a dodge
- **WHEN** the player presses attack 0.35 s into a back dodge
- **THEN** the recovery ends and Attack1 starts in that update

### Requirement: The player keeps its facing during a dash
From the start of a dash to the end of its recovery, the player's facing SHALL stay fixed at the facing it had when the dash started. After the recovery, facing follows movement again at the normal turn rate.

#### Scenario: Side dodge keeps facing
- **WHEN** the player faces screen-up and dodges toward screen-left
- **THEN** the player still faces screen-up during the whole dash and its recovery

### Requirement: The dash direction relative to facing picks the dash kind
The angle between the dash direction and the player's facing SHALL pick the dash kind: under 45 degrees is Forward, over 135 degrees is Back, and from 45 to 135 degrees, inclusive, is Left or Right by the side the direction lies on.

#### Scenario: Forward dash
- **WHEN** the player faces screen-up and dashes toward screen-up
- **THEN** the dash kind is Forward

#### Scenario: Right dodge
- **WHEN** the player faces screen-up and dashes toward screen-right
- **THEN** the dash kind is Right

#### Scenario: Back dodge without input
- **WHEN** the player dashes with no move input held
- **THEN** the dash kind is Back

#### Scenario: Boundary angle
- **WHEN** the dash direction is exactly 45 degrees to the right of the facing
- **THEN** the dash kind is Right

### Requirement: The player is invulnerable during the dash's invulnerability window
During the configured invulnerability window of a dash, measured from the dash start, the player's health SHALL ignore damage as the health rules define for invulnerability. Outside the window, damage applies normally. When a dash ends early, its window MUST close at that moment.

#### Scenario: Hit inside the window
- **WHEN** an enemy swing hits the player 0.1 s into a dash
- **THEN** the player loses no HP and no damage notification is raised

#### Scenario: Hit after the window
- **WHEN** an enemy swing hits the player 0.3 s into a dash
- **THEN** the player takes the swing's damage

#### Scenario: Window closes when a dash attack starts
- **WHEN** a forward dash is turned into a dash attack at 0.1 s and an enemy hits the player 0.05 s later
- **THEN** the player takes the hit's damage

### Requirement: A dash cannot start again until its cooldown has passed
After a dash's movement ends, a new dash SHALL NOT start until the configured cooldown has passed. A Dash press during the cooldown MUST be ignored and is not remembered.

#### Scenario: Press during cooldown
- **WHEN** a dash's movement ends and the player presses Dash 0.2 s later
- **THEN** no dash starts, then or later

#### Scenario: Press after cooldown
- **WHEN** a dash's movement ends and the player presses Dash 0.5 s later
- **THEN** a new dash starts in that update

### Requirement: A dash cancels a running combo
A Dash press that the other rules allow, made during any attack or recovery, including the dash attack, SHALL cancel the combo and start the dash in the same update.

#### Scenario: Dodge out of an attack
- **WHEN** the player presses Dash 0.1 s into Attack2
- **THEN** the combo ends and the dash starts in that update, and Attack2's recovery does not play

### Requirement: Dash presses are ignored while airborne
A Dash press while the player is airborne SHALL be ignored and is not remembered.

#### Scenario: Dash in the air
- **WHEN** the player presses Dash at the top of a jump
- **THEN** no dash starts, and none starts on landing

### Requirement: Dash is bound on keyboard and gamepad
The Dash input SHALL be triggered by Left Shift and by the gamepad's East face button. Both MUST produce identical dash behavior.

#### Scenario: Gamepad matches keyboard
- **WHEN** the player dashes once with Left Shift and once with gamepad East, holding the same direction
- **THEN** both dashes cover the same distance in the same direction and time

### Requirement: Dash tuning comes from a designer-editable configuration
Dash distance, duration, recovery, invulnerability window, cooldown and animation crossfade SHALL come from a designer-editable configuration and MUST NOT be hard-coded. A missing configuration MUST log an error naming the player object, and Dash presses then do nothing.

#### Scenario: Changing the distance
- **WHEN** a designer changes the dash distance from 4 m to 6 m and the player dashes on open ground
- **THEN** the dash covers 6 m

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no dash configuration assigned
- **THEN** an error naming the player object is logged, Dash presses do nothing, and moving and attacking still work

### Requirement: Invalid dash tuning is rejected
The dash configuration SHALL be rejected when the duration is not greater than zero, the distance, recovery, cooldown or crossfade is negative, or the invulnerability window starts before 0, after its end, or ends after the dash duration. A rejected configuration MUST log an error naming the invalid field, and Dash presses then do nothing.

#### Scenario: Window past the dash
- **WHEN** the invulnerability window is configured to end at 0.4 s with a dash duration of 0.3 s
- **THEN** an error naming the invulnerability window end is logged, and Dash presses do nothing

#### Scenario: Zero duration
- **WHEN** the dash duration is configured as 0
- **THEN** an error naming the dash duration is logged, and Dash presses do nothing

### Requirement: The dash timeline advances with game time
The dash, its recovery, its invulnerability window and its cooldown SHALL advance only with scaled game time.

#### Scenario: Paused mid-dash
- **WHEN** game time is paused 0.1 s into a dash for 2 s and then resumed
- **THEN** the dash continues from 0.1 s, and the player is still invulnerable for 0.15 s of game time
