# Spec Delta

## ADDED Requirements

### Requirement: The migrated orc swings keep their current timing
The shipped orc attack configurations SHALL be migrated from their second-based values. Every phase boundary, the cooldown and the stun on the player SHALL be the nearest whole frame to its previous time, so no boundary moves by more than half a frame (1/120 s). Every migrated swing has one Hit window covering its whole active phase, no Cancel or Armor window, and 0 hitstop frames.

#### Scenario: Orc Assassin migrated
- **WHEN** the Assassin's previous values were wind-up 0.48 s, hit window 0.09 s, recovery 0.28 s, cooldown 0.6 s and stun on the player 0.3 s
- **THEN** its swing has 29 startup, 5 active and 17 recovery frames, a 36-frame cooldown and an 18-frame stun on the player

#### Scenario: Orc Destroyer migrated
- **WHEN** the Destroyer's previous values were wind-up 0.8 s, hit window 0.18 s, recovery 1.4 s, cooldown 1.2 s and stun on the player 0.5 s
- **THEN** its swing has 48 startup, 11 active and 84 recovery frames, a 72-frame cooldown and a 30-frame stun on the player

## MODIFIED Requirements

### Requirement: An enemy in Attack swings in four timed phases
An enemy whose AI state is Attack SHALL run a swing that is a move as defined in move-timing. In order, the swing has a wind-up (the move's startup), an active hit window (its active phase, with its Hit window), a recovery, and then a cooldown in frames held outside the move. Only during the Hit window may the swing damage anything. After the cooldown, the enemy MAY start the next swing if it is still in Attack and its target is alive. Every phase SHALL follow game time and the enemy's hitstop, so nothing advances while the time scale is 0 or the enemy is in hitstop.

#### Scenario: Full timeline of an Assassin swing
- **WHEN** an Orc Assassin enters Attack facing the player and nothing interrupts it
- **THEN** the wind-up lasts 29 frames, the hit window then lasts 5 frames, the recovery then lasts 17 frames, and the next swing can start no earlier than 36 frames after the recovery ends

#### Scenario: First swing starts at once
- **WHEN** an enemy that has not swung yet enters Attack with the player in range and in front of it
- **THEN** its wind-up starts in that frame, without waiting for a cooldown

#### Scenario: Repeats while the player stays
- **WHEN** the player stands still next to an Orc Destroyer for 10 s
- **THEN** the Destroyer swings repeatedly, and consecutive swings start at least 48 + 11 + 84 + 72 frames apart

#### Scenario: Paused
- **WHEN** the time scale is 0 during a wind-up
- **THEN** the wind-up does not advance and no damage is dealt until time runs again

#### Scenario: One long frame
- **WHEN** a single frame is longer than a whole hit window and spans its start and end
- **THEN** the swing still passes through the hit window and damages a target that is inside the hitbox, once

### Requirement: Each orc's swing is tuned by its own configuration
Each enemy type SHALL take its swing move from its own designer-editable configuration: wind-up, active and recovery frames, windows, hitstop frames, and animation markers as defined in move-animation. The same configuration holds its damage, cooldown frames, hitbox centre and size, start-facing tolerance, and stun on the player in frames. Orc Assassin's wind-up, recovery and cooldown MUST be shorter than Orc Destroyer's. Its damage and stun on the player MUST be lower than Orc Destroyer's. Changing the configuration SHALL need no code change.

#### Scenario: Assassin is quicker and lighter
- **WHEN** both orcs swing at the same player from their own attack range
- **THEN** the Assassin's hit lands sooner, removes less HP and stuns the player for less time than the Destroyer's

#### Scenario: Retune in the asset
- **WHEN** a designer sets the Destroyer's damage to 40
- **THEN** the Destroyer's next hit removes 40 HP, and the Assassin is unchanged

#### Scenario: Retune the stun
- **WHEN** a designer sets the Assassin's stun on the player to 0
- **THEN** the Assassin's hits deal damage and never stun the player, and the Destroyer is unchanged

### Requirement: Swing tuning is validated
A negative frame count, damage or stun on the player MUST be reported as an error naming the field and enemy, and that field SHALL be used as 0. A wind-up shorter than the minimum telegraph MUST be reported as an error naming the field, and so must an active phase of 0 frames or a damage below 1. The field SHALL be raised to the minimum telegraph, to 1 active frame, or to 1 damage. A window that breaks the move-timing rules, or a hitbox size that is not greater than zero on every axis, MUST be reported as an error naming the field, and the enemy SHALL not swing. A missing configuration MUST be reported as an error naming the enemy, which SHALL then never swing.

The minimum telegraph is 15 frames.

#### Scenario: Wind-up too short to read
- **WHEN** an orc's wind-up is set to 6 frames
- **THEN** an error naming the wind-up field is logged and the wind-up is 15 frames

#### Scenario: Negative stun on the player
- **WHEN** an orc's stun on the player is set to -30 frames
- **THEN** an error naming the stun field and the orc is logged, and its hits do not stun the player

#### Scenario: Hit window outside the active phase
- **WHEN** an orc's Hit window is set to end after its active phase
- **THEN** an error naming the Hit window end and the orc is logged, and the orc never swings

#### Scenario: Missing configuration
- **WHEN** an orc has no attack configuration and Play mode starts
- **THEN** one error naming the orc is logged, the orc still chases and faces the player, and it never deals damage

### Requirement: The wind-up is telegraphed by the Attack animation
When a swing starts, the enemy SHALL play its Attack animation from the start, in the same frame. Each phase is fitted to its frames by the swing's markers, as defined in move-animation. The animation is the only telegraph: no extra effect, colour change or sound is added. The wind-up SHALL last at least the minimum telegraph, so the player always has that long between the animation's start and the first possible damage. When the swing ends or is cancelled, the enemy SHALL return to its Idle animation.

#### Scenario: Animation starts with the wind-up
- **WHEN** an Orc Destroyer starts a swing
- **THEN** its Attack animation starts in that frame and the first damage can come no sooner than 48 frames later

#### Scenario: Back to idle
- **WHEN** a swing ends and the enemy stays in Attack
- **THEN** it blends back to its idle clip during the cooldown

#### Scenario: Retuned total length
- **WHEN** a designer changes a wind-up from 29 to 35 frames
- **THEN** the damage comes 6 frames later, and the Attack clip's contact pose is shown on the new first active frame without editing the clip

### Requirement: A swing cannot be interrupted by the player's hits
Damage taken by the enemy MUST NOT cancel, delay or shorten its swing, except through a stun as defined in enemy-stun, or through hitstop, which pauses it. A non-lethal hit that does not stun SHALL leave all four phases running on their own timeline. This covers an enemy whose stun scale is 0, and a hit during one of the swing's Armor windows. Only a stun or the enemy's death cancels a swing.

#### Scenario: Hit during the wind-up
- **WHEN** a designer sets the Destroyer's stun scale to 0 and the player hits it with a non-lethal attack during its wind-up
- **THEN** the Destroyer finishes its wind-up on time and its hit window opens at the same time as without the hit

#### Scenario: Three-hit combo on a swinging enemy
- **WHEN** a designer sets the Destroyer's stun scale to 0 and the player lands a full three-attack combo on it during one swing, without killing it
- **THEN** the swing is not cut short and the Destroyer's hit window still opens and closes on schedule

#### Scenario: A stunning hit cancels the swing
- **WHEN** the player hits an Orc Assassin with Attack1 during its wind-up
- **THEN** the swing is cancelled and the Assassin is stunned, as defined in enemy-stun

#### Scenario: Armor keeps the swing
- **WHEN** a designer gives the Destroyer's swing an Armor window over its wind-up and the player hits it with Attack1 during the wind-up
- **THEN** the Destroyer takes damage, is not stunned, and its hit window opens on schedule
