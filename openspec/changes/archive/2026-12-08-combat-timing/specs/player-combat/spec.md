# Spec Delta

## ADDED Requirements

### Requirement: Each combo attack is a move whose phases set the attack and recovery states
Attack1–3 and the dash attack SHALL each be a move as defined in move-timing. A combo attack state SHALL cover the move's startup and active phases, and its recovery state SHALL be the move's recovery phase. Chain, buffer and restart rules are measured on the move's frames, from its start.

#### Scenario: Attack3 recovery begins after its active phase
- **WHEN** Attack3 has 39 startup, 6 active and 55 recovery frames and the player presses attack once at frame 50 of Attack3
- **THEN** the press falls in Attack3's recovery, so the recovery stops and Attack1 starts in that update

#### Scenario: Recovery length
- **WHEN** Attack1 has 14 startup, 9 active and 55 recovery frames and the player presses attack once
- **THEN** the player returns to idle 78/60 s after the press

### Requirement: The migrated combo keeps its current timing
The shipped `PlayerComboConfig` SHALL be migrated so that each previous time becomes its nearest whole frame, ties rounded up. Startup ends at the old hit window start, active at the old attack duration, and the move at the old duration plus recovery. No boundary moves by more than half a frame, boundaries keep their order, and every migrated move's hitstop is 0.

#### Scenario: Attack1 migrated
- **WHEN** Attack1's previous hit window was 0.23–0.29 s, its chain window 0.20–0.90 s and its total length 0.375 + 0.917 s
- **THEN** its Hit window is frames 14–17, its active phase frames 14–22 (ending at the previous 0.375 s attack end), its Chain window frames 12–54, and its total length 78 frames

#### Scenario: No hitstop after migration
- **WHEN** the player lands Attack1 on an orc with the migrated configuration
- **THEN** neither side pauses

## MODIFIED Requirements

### Requirement: Every combo timing comes from one configuration asset
All combo timings SHALL be read from a designer-editable combo configuration: the `ComboConfig` ScriptableObject, with the player's instance named `PlayerComboConfig`. Each attack, including the dash attack, is a move authored in 60 fps frames as defined in move-timing. Its configuration covers its startup, active and recovery frames, its windows (Hit, Chain, Cancel and any others), its hitstop frames, its lunge distance and lunge frames, its stun frames, its damage and hitbox center offset and size, and its animation markers as defined in move-animation. The configuration also holds the input buffer and the animation crossfades, in frames. These values MUST NOT be hard-coded.

#### Scenario: Changing a duration changes the timeline
- **WHEN** a designer changes Attack1's recovery from 55 to 30 frames and the player performs a single attack
- **THEN** the player returns to idle 30/60 s after Attack1's active phase ends

#### Scenario: Changing damage changes the hit
- **WHEN** a designer changes Attack3's damage from 25 to 40 and Attack3 hits the training dummy
- **THEN** the dummy takes 40 damage

#### Scenario: Changing the dash attack's damage
- **WHEN** a designer changes the dash attack's damage from 20 to 35 and the dash attack hits the training dummy
- **THEN** the dummy takes 35 damage

#### Scenario: Changing the stun time
- **WHEN** a designer changes Attack1's stun from 30 to 42 frames and Attack1 hits an Orc Assassin
- **THEN** the Assassin is stunned for 0.7 s

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no combo configuration assigned
- **THEN** an error naming the player object is logged to the console, and attack presses do nothing

### Requirement: Invalid configuration is rejected
A configuration SHALL be rejected when any attack, including the dash attack, breaks the move-timing validation rules, or when any of these hold:
- Attack1 or Attack2 has no Chain window or more than one;
- a lunge lasts longer than its attack's startup plus active frames;
- the buffer, a lunge distance, a lunge length, a stun length, a hitstop length or a crossfade is negative;
- an attack with a Hit window has a damage below 1 or a hitbox size that is not greater than zero on every axis;
- a damage is negative.

A rejected configuration MUST be reported as an error naming the attack and the invalid field, and attacks are disabled.

#### Scenario: Window outside its attack and recovery
- **WHEN** Attack2's Chain window is configured to end at frame 90 while Attack2 lasts 85 frames
- **THEN** an error naming Attack2's Chain window end is logged, and attack presses do nothing

#### Scenario: Window reaching into the recovery is valid
- **WHEN** Attack2's Chain window is configured to end at frame 72
- **THEN** the configuration is accepted

#### Scenario: Hit window past the attack's end
- **WHEN** Attack1's active phase is frames 14–22 and its Hit window is configured to end at frame 25
- **THEN** an error naming Attack1's Hit window end is logged, and attack presses do nothing

#### Scenario: Active hit with no damage
- **WHEN** Attack2 has a Hit window and its damage is 0
- **THEN** an error naming Attack2's damage is logged, and attack presses do nothing

#### Scenario: Empty hit window disables the hit
- **WHEN** Attack1 has no Hit window and its damage is 0
- **THEN** the configuration is accepted and Attack1 never hits anything

#### Scenario: Negative stun time
- **WHEN** Attack3's stun is configured as -12 frames
- **THEN** an error naming Attack3's stun is logged, and attack presses do nothing

#### Scenario: Zero stun time is valid
- **WHEN** Attack1's stun is configured as 0 frames
- **THEN** the configuration is accepted and Attack1 damages enemies without stunning them

### Requirement: Dodge and jump can cancel the combo at any time
The combo SHALL offer a cancel request for other player actions, such as dodge and jump, to use. A cancel during an attack or recovery whose move has an open Cancel window SHALL end the combo in that update, discard any remembered press and reset the combo to Attack1. Outside every Cancel window the request is refused. A cancel while idle has no effect. Move input alone MUST NOT cancel an attack or a recovery. The shipped configuration gives every attack a Cancel window over its whole move, so dodge and jump cancel at any time.

#### Scenario: Cancel mid-attack
- **WHEN** a cancel is requested 6 frames into Attack2
- **THEN** the player is idle in that update, and the next attack press starts Attack1

#### Scenario: Cancel during recovery
- **WHEN** a cancel is requested halfway through Attack1's recovery
- **THEN** the player is idle in that update, and the rest of the recovery does not play

#### Scenario: Movement does not cancel
- **WHEN** the player holds a move direction throughout Attack1's recovery
- **THEN** the recovery plays to its end

#### Scenario: Cancel refused outside the Cancel window
- **WHEN** a designer limits Attack3's Cancel window to its recovery and the player dashes during Attack3's startup
- **THEN** Attack3 continues and no dash starts

### Requirement: The combo timeline advances with game time
The combo SHALL advance only with scaled game time, and SHALL hold still while the player is in hitstop. While game time is paused or the player is in hitstop, no state changes, windows do not open or close, no lunge is applied, and remembered presses do not expire.

#### Scenario: Paused mid-attack
- **WHEN** game time is paused 6 frames into Attack1 for 2 seconds and then resumed
- **THEN** Attack1 continues from frame 6, with the same Chain window as before the pause

#### Scenario: Hitstop keeps the buffer
- **WHEN** a press is buffered 3 frames before Attack1's Chain window opens and the player then enters 6 frames of hitstop
- **THEN** the press is still remembered after the hitstop and Attack2 starts when the window opens

### Requirement: Each attack opens a hit window on its own timeline
Each attack with a Hit window SHALL open it when the attack's elapsed time reaches the window's start frame and close it at the window's end frame, both measured from the attack's start. A recovery never has an open hit window. The window follows scaled game time and hitstop, so it does not open, close or expire while paused or in hitstop.

#### Scenario: Window opens and closes on time
- **WHEN** Attack1's Hit window is frames 14–17 and the player performs a single Attack1
- **THEN** Attack1's hit window is open from 14/60 s to 17/60 s into Attack1, and closed before and after

#### Scenario: Window inside a long frame
- **WHEN** Attack1's Hit window is frames 14–17 and one update advances Attack1 from frame 12 to frame 20
- **THEN** Attack1's hit window counts as active during that update, and is closed at its end

#### Scenario: Paused while open
- **WHEN** Attack1's Hit window is frames 14–17, and game time is paused at frame 15 for 2 seconds and then resumed
- **THEN** the hit window stays open through the pause and closes 2 frames of game time after resuming

### Requirement: The dash attack is validated like the other attacks
The dash attack's configuration SHALL be rejected by the same rules as the other attacks, except the Chain window rules: the dash attack never chains, so a Chain window on it has no effect and is not checked. A rejected dash attack MUST be reported as an error naming the invalid field, and attacks are disabled.

#### Scenario: Dash attack hit window past its end
- **WHEN** the dash attack's active phase is frames 9–17 and its Hit window is configured to end at frame 24
- **THEN** an error naming the dash attack's Hit window end is logged, and attack presses do nothing

#### Scenario: Unused chain window is not checked
- **WHEN** the dash attack has no Chain window
- **THEN** the configuration is accepted
