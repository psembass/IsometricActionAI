# player-jump Specification

## Purpose

Defines the player's jump: when a press launches the player, how high it goes, how the player steers in the air, which phases (rising, falling, landing) a jump passes through, which inputs are ignored while airborne, and which configuration tunes it.

Scenario values below use these example settings: jump height 1.2 m, the player's gravity of 25 m/s² (as already configured for grounding), and a landing duration of 0.1 s. With these, the apex is reached about 0.31 s after takeoff.

## Requirements

### Requirement: A jump press while grounded launches the player in the same update
When the player is alive, grounded and not stunned, and not in a dash's movement, a Jump press SHALL launch the player upwards in the same update. Each press counts once, and holding the button MUST NOT start further jumps. A Jump press while stunned SHALL be ignored and is not remembered.

#### Scenario: Jump from idle
- **WHEN** the player stands idle and presses Jump
- **THEN** the player leaves the ground in that update

#### Scenario: Holding does not bounce
- **WHEN** the player presses Jump and holds it through the landing
- **THEN** the player lands and stays on the ground

#### Scenario: Jump while stunned
- **WHEN** the player presses Jump during a stun and not afterwards
- **THEN** no jump starts, during the stun or after it

### Requirement: The jump reaches its configured height
A jump SHALL raise the player's feet to the configured jump height above the takeoff point, under the player's gravity, then bring it back down. The height MUST NOT depend on how long the button is held or on horizontal speed.

#### Scenario: Apex height
- **WHEN** the player jumps from flat ground with a jump height of 1.2 m
- **THEN** its highest point is 1.2 m above the takeoff point, within 0.05 m

#### Scenario: Running jump has the same height
- **WHEN** the player jumps while running at max speed
- **THEN** its highest point is the same as for a standing jump

### Requirement: The player steers freely in the air
While airborne, move input SHALL move and turn the player by the same ground movement rules: camera-relative direction, the same max speed, an immediate stop when input is zero, and the same turn rate.

#### Scenario: Changing direction in the air
- **WHEN** the player jumps while holding screen-up and switches to screen-right before the apex
- **THEN** the player moves toward screen-right at max speed and turns toward it at the normal turn rate

#### Scenario: Releasing input in the air
- **WHEN** the player releases all move input while airborne
- **THEN** the player stops moving horizontally in that update and keeps falling

### Requirement: A jump passes through rising, falling and landing phases
A jump SHALL be Rising from takeoff while the player moves up, Falling once it stops moving up, and Landing from the update it touches the ground. Landing lasts the configured duration, then the jump ends.

#### Scenario: Phase order
- **WHEN** the player jumps and presses nothing else
- **THEN** the jump is Rising, then Falling from about 0.31 s, then Landing on touchdown, and ends 0.1 s after touchdown

#### Scenario: Zero landing duration
- **WHEN** the landing duration is 0 and the player lands
- **THEN** the jump ends in the update it touches the ground

### Requirement: Move input does not move the player while landing
During Landing, move input SHALL NOT translate or turn the player. When the jump ends, held move input moves the player again from the next update.

#### Scenario: Holding forward through the landing
- **WHEN** the player holds screen-up through a landing
- **THEN** the player does not move horizontally during Landing and moves at max speed from the update after it ends

### Requirement: Later actions cut the landing
An attack, Dash or Jump press during Landing that the other rules allow SHALL end the landing and start that action in the same update.

#### Scenario: Attack on landing
- **WHEN** the player presses attack 0.05 s into Landing
- **THEN** the landing ends and Attack1 starts in that update

### Requirement: Attack and dash presses are ignored while airborne
While the jump is Rising or Falling, attack and Dash presses SHALL be ignored. They are not remembered and MUST NOT start anything on landing.

#### Scenario: Attack in the air
- **WHEN** the player presses attack during Rising
- **THEN** no attack starts, then or on landing

### Requirement: A jump cancels a running combo
A Jump press that the other rules allow, made during any attack or recovery, including the dash attack, SHALL cancel the combo and launch the player in the same update.

#### Scenario: Jump out of a recovery
- **WHEN** the player presses Jump halfway through Attack1's recovery
- **THEN** the combo ends and the player leaves the ground in that update

### Requirement: Jump presses are ignored during a dash's movement
A Jump press during a dash's movement SHALL be ignored and is not remembered.

#### Scenario: Jump mid-dash
- **WHEN** the player presses Jump 0.1 s into a dash
- **THEN** no jump starts, then or after the dash

### Requirement: Jump is bound on keyboard and gamepad
The Jump input SHALL be triggered by Space and by the gamepad's South face button. Both MUST produce identical jump behavior.

#### Scenario: Gamepad matches keyboard
- **WHEN** the player jumps once with Space and once with gamepad South
- **THEN** both jumps reach the same height and last the same time

### Requirement: Jump tuning comes from a validated configuration
Jump height, landing duration and the jump animation crossfades SHALL come from a designer-editable configuration and MUST NOT be hard-coded. It SHALL be rejected when the jump height is not greater than zero or a landing duration or crossfade is negative. A missing or rejected configuration MUST log an error naming the player or the invalid field, and Jump presses then do nothing.

#### Scenario: Changing the height
- **WHEN** a designer changes the jump height from 1.2 m to 2 m
- **THEN** the player's highest point is 2 m above the takeoff point

#### Scenario: Invalid height
- **WHEN** the jump height is configured as 0
- **THEN** an error naming the jump height is logged, and Jump presses do nothing

### Requirement: The jump advances with game time
The jump's motion and phases SHALL advance only with scaled game time.

#### Scenario: Paused at the apex
- **WHEN** game time is paused at the apex for 2 s and then resumed
- **THEN** the player stays at the apex during the pause and then falls as it would have without the pause
