# player-combat Specification

## Purpose

Defines how the player's attack input becomes a timed sword combo of up to three attacks: when follow-up presses are accepted or buffered, when a recovery plays, when the combo resets, how other actions cancel it, and which configuration tunes every timing.

Scenario timings below use these example configuration values:
- Attack1 lasts 0.417 s, with its chain window from 0.20 s to 0.80 s and a 0.917 s recovery. The window runs on the attack's own timeline, which continues into the recovery, so it covers the end of the attack and the first part of the recovery.
- Attack2 lasts 0.542 s, with its chain window from 0.25 s to 0.90 s and a 0.958 s recovery.
- Attack3 lasts 0.75 s and has a 0.917 s recovery.
- The input buffer is 0.25 s.

All times are measured from the start of the state they belong to.

## Requirements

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

### Requirement: An attack press from idle starts the first attack
When the player is idle and presses attack, Attack1 SHALL start in the same update. Each press counts as one attack request, and holding the button MUST NOT produce further requests.

#### Scenario: First press
- **WHEN** the player is idle and presses attack once
- **THEN** Attack1 starts immediately

#### Scenario: Holding does not repeat
- **WHEN** the player presses attack and keeps holding it for 3 seconds
- **THEN** only Attack1 plays, followed by its recovery and then idle

### Requirement: A press inside the chain window starts the next attack and cuts the recovery
An attack's chain window SHALL be measured from the start of that attack and MAY extend past the attack's end into its recovery. While Attack1 or Attack2 or its recovery is active, an attack press made inside that attack's chain window SHALL start the next attack in the same update. If the recovery has not started, it MUST NOT play. If it has started, it stops at once.

#### Scenario: Chain from Attack1 to Attack2
- **WHEN** the player presses attack 0.30 s into Attack1
- **THEN** Attack2 starts in that update, and Attack1's recovery does not play

#### Scenario: Chain during the recovery
- **WHEN** the player presses attack 0.50 s after Attack1 started, which is 0.083 s into its recovery
- **THEN** the recovery stops and Attack2 starts in that update

#### Scenario: Window opening during the recovery
- **WHEN** Attack1's chain window is configured to open at 0.60 s, and the player presses attack at 0.45 s, which is inside the recovery and before the window
- **THEN** Attack2 starts at 0.60 s after Attack1 started, cutting the recovery

#### Scenario: Full three-hit chain
- **WHEN** the player presses attack inside Attack1's window and again inside Attack2's window
- **THEN** Attack1, Attack2 and Attack3 play back to back, and only Attack3's recovery plays

### Requirement: A press just before the chain window is buffered
An attack press made before an attack's chain window opens, but no more than the buffer duration before it, SHALL be remembered. The next attack starts at the moment the window opens. A remembered press is used at most once.

#### Scenario: Early press within the buffer
- **WHEN** the player presses attack 0.05 s into Attack1, which is 0.15 s before its window opens at 0.20 s
- **THEN** Attack2 starts at 0.20 s into Attack1

#### Scenario: Several early presses chain only once
- **WHEN** the player presses attack three times between 0.05 s and 0.15 s into Attack1
- **THEN** only Attack2 starts at 0.20 s, and Attack3 still needs its own press in Attack2's window or buffer

### Requirement: A press too early is ignored
An attack press made more than the buffer duration before the chain window opens SHALL be ignored. It MUST NOT start the next attack, then or later.

#### Scenario: Press before the buffer reaches
- **WHEN** the buffer is set to 0.1 s and the player presses attack once 0.05 s into Attack1, which is 0.15 s before its window opens
- **THEN** Attack2 does not start, and Attack1's recovery plays after Attack1

#### Scenario: Too-early press with no later press
- **WHEN** an attack's window opens at 0.40 s, the buffer is 0.25 s, and the player presses once at 0.10 s into that attack and not again
- **THEN** the attack ends, its recovery plays, and the combo returns to idle without a follow-up attack

### Requirement: Missing the chain window lets the recovery finish and resets the combo
When an attack ends without having chained, its recovery SHALL play. When the chain window closes without a valid press, the recovery plays to its end. Then the player returns to idle and the next combo starts again from Attack1.

#### Scenario: Stopping after one attack
- **WHEN** the player presses attack once and does nothing else
- **THEN** Attack1 plays, then Attack1's recovery, then the player is idle

#### Scenario: Stopping after two attacks
- **WHEN** the player chains into Attack2 and then makes no further press
- **THEN** Attack2's recovery plays, and Attack1's recovery is never played

#### Scenario: Next combo starts from the beginning
- **WHEN** a combo has ended in idle after Attack2's recovery and the player presses attack
- **THEN** Attack1 starts, not Attack3

### Requirement: The combo has at most three attacks
Attack3 SHALL be the last attack of a combo. It has no chain window: presses during Attack3 MUST NOT start another attack, and Attack3 is always followed by its recovery. A press during Attack3's recovery starts a new combo, as described in the requirement below.

#### Scenario: Pressing during Attack3
- **WHEN** the player presses attack repeatedly throughout Attack3
- **THEN** Attack3's recovery still plays after Attack3, and no fourth attack starts

### Requirement: A press during Attack3's recovery starts a new combo at once
A press made at any time during Attack3's recovery SHALL stop the recovery and start Attack1 in the same update.

#### Scenario: Cutting the final recovery
- **WHEN** the player presses attack 0.30 s into Attack3's recovery
- **THEN** the recovery stops and Attack1 starts in that update

### Requirement: A press near the end of a recovery starts a new combo
After an Attack1 or Attack2 chain window has closed, an attack press made during that attack's recovery no more than the buffer duration before the recovery ends SHALL be remembered. Attack1 starts when the recovery ends. Earlier presses after the window closed are ignored, and such a press MUST NOT shorten the recovery.

#### Scenario: Buffered restart
- **WHEN** Attack1's chain window has closed and the player presses attack 0.10 s before Attack1's recovery ends
- **THEN** Attack1 starts the moment the recovery ends

#### Scenario: Early press after the window closed is ignored
- **WHEN** Attack1's chain window has closed and the player presses attack once with more than the buffer duration of Attack1's recovery left
- **THEN** the full recovery plays and the player returns to idle with no new attack

### Requirement: Dodge and jump can cancel the combo at any time
The combo SHALL offer a cancel request for other player actions, such as dodge and jump, to use. A cancel during any attack or recovery ends the combo in the same update, discards any remembered press, and resets the combo to Attack1. A cancel while idle has no effect. Move input alone MUST NOT cancel an attack or a recovery.

#### Scenario: Cancel mid-attack
- **WHEN** a cancel is requested 0.1 s into Attack2
- **THEN** the player is idle in that update, and the next attack press starts Attack1

#### Scenario: Cancel during recovery
- **WHEN** a cancel is requested halfway through Attack1's recovery
- **THEN** the player is idle in that update, and the rest of the recovery does not play

#### Scenario: Movement does not cancel
- **WHEN** the player holds a move direction throughout Attack1's recovery
- **THEN** the recovery plays to its end

### Requirement: The combo timeline advances with game time
The combo SHALL advance only with scaled game time. While game time is paused, no state changes, windows do not open or close, and remembered presses do not expire.

#### Scenario: Paused mid-attack
- **WHEN** game time is paused 0.1 s into Attack1 for 2 seconds and then resumed
- **THEN** Attack1 continues from 0.1 s, with the same chain window as before the pause

### Requirement: Attack is bound on keyboard/mouse and gamepad
The attack input SHALL be triggered by the left mouse button and by the gamepad's West face button. Both MUST produce identical combo behavior.

#### Scenario: Gamepad matches mouse
- **WHEN** the player performs the same press timing once with the left mouse button and once with the gamepad West button
- **THEN** the same sequence of attacks and recoveries plays in both cases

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

### Requirement: Death ends the combo and blocks attacks
When the player dies, its running combo SHALL end in that frame, from any phase, with any open hit window closed and any buffered press dropped. While the player is dead, attack presses MUST be ignored. These rules come from player-death and do not change the combo rules for a living player.

#### Scenario: Death during a hit window
- **WHEN** the player dies while Attack1's hit window is open, after the player's hits for that frame have resolved
- **THEN** the hit window is closed from the next frame, and no later frame deals damage from that swing

#### Scenario: Press while dead
- **WHEN** the player is dead and the attack button is pressed five times
- **THEN** no attack starts
