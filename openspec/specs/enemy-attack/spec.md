# enemy-attack Specification

## Purpose

Defines how an enemy in the Attack state swings at the player: the timed phases (wind-up, hit window, recovery, cooldown), per-enemy tuning and its validation, the start-facing rule, the hitbox and the team rules it uses through the shared hit path, commit and cancel rules, the player's health and hit logging, and the editor-only hitbox drawing. Scenarios use these example values. Orc Assassin: wind-up 0.43 s, hit window 0.09 s, recovery 0.33 s, cooldown 0.60 s, damage 8, attack range 1.6 m. Orc Destroyer: wind-up 0.80 s, hit window 0.18 s, recovery 1.40 s, cooldown 1.20 s, damage 25, attack range 2.0 m. The player has 100 HP. The attack animation is the only telegraph.

## Requirements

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

### Requirement: A swing starts only when the enemy faces its target
A swing SHALL start only when the angle between the enemy's facing and the direction to the target is at or below the configured start-facing tolerance. Until then the enemy SHALL keep turning toward the target at its turn speed, as in Attack today, and SHALL not start a wind-up.

#### Scenario: Arrives facing away
- **WHEN** an Orc Destroyer enters Attack while facing 180 degrees away from the player
- **THEN** it turns first and starts its wind-up only once the angle is within the tolerance

### Requirement: The swing's hitbox is tested through the player's hit path
During its hit window, the enemy's swing SHALL find its targets, filter them by team, limit them to one hit per swing and apply damage through the same hit rules that the player's attacks use (hit-detection). The hitbox SHALL be a box whose centre offset and size come from the enemy's configuration and which follows the enemy's position and facing. The hit SHALL carry the swing's damage, the enemy as source and the Enemy team.

#### Scenario: Player in front is hit
- **WHEN** the player stands 1.2 m in front of an Orc Assassin when its hit window opens
- **THEN** the player takes 8 damage once, and the damage notification reports the Assassin as source and the Enemy team

#### Scenario: Hit once per swing
- **WHEN** the player stays inside the Destroyer's hitbox for the whole hit window
- **THEN** the player takes 25 damage exactly once during that swing

#### Scenario: Next swing hits again
- **WHEN** the player stays in range through two swings
- **THEN** the player takes damage once in each swing

#### Scenario: Outside the window
- **WHEN** the player is inside the hitbox during the wind-up or the recovery but not during the hit window
- **THEN** the player takes no damage

#### Scenario: Box follows facing
- **WHEN** the player stands behind an enemy that is swinging at the front
- **THEN** the player takes no damage

### Requirement: An enemy swing damages only the Player team
An enemy swing SHALL damage only targets on the Player team. It MUST NOT damage another enemy, a training dummy, a Neutral target or the swinging enemy itself, whatever their position.

#### Scenario: Orcs next to each other
- **WHEN** an Orc Assassin and an Orc Destroyer stand side by side and the Assassin's hitbox overlaps the Destroyer
- **THEN** the Destroyer takes no damage and shows no hit feedback

#### Scenario: Player and orc in the box
- **WHEN** the player and another orc are both inside an Orc Destroyer's hitbox during its hit window
- **THEN** only the player takes damage

#### Scenario: Neutral target
- **WHEN** a target on the Neutral team is inside an enemy's active hitbox
- **THEN** it takes no damage

### Requirement: A swing reaches at least the enemy's attack range
Each orc's hitbox SHALL reach at least its own attack range in front of the enemy, so a player standing at that distance is hit by a swing that was aimed at them. It MUST NOT reach more than 0.5 m beyond the attack range.

#### Scenario: Player at the edge of the range
- **WHEN** the player stands exactly 1.6 m from an Orc Assassin that has just started a swing, and stays there
- **THEN** the player takes 8 damage when the hit window opens

#### Scenario: Far outside the range
- **WHEN** the player stands 3.0 m in front of an Orc Destroyer during its hit window
- **THEN** the player takes no damage

#### Scenario: Retuning is caught by a test
- **WHEN** a designer shortens a hitbox so it no longer reaches its orc's attack range and runs the EditMode tests
- **THEN** a test fails naming that orc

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

### Requirement: A swing is committed once it starts
Once the wind-up has started, the enemy SHALL keep its facing and position until the swing ends, and the swing MUST NOT be cancelled because the player moved or left the attack range. The hitbox keeps the facing the enemy had when the swing started, so a player who has left the hitbox by the time the hit window opens takes no damage. The AI SHALL not switch from Attack to Chase while a swing runs; it SHALL apply its normal rules again as soon as the swing ends. Only a stun, as defined in enemy-stun, or the enemy's death cancels a running swing.

#### Scenario: Player steps out during the wind-up
- **WHEN** the player is in an Orc Destroyer's attack range when its wind-up starts and walks to 3 m before the hit window opens
- **THEN** the Destroyer finishes the whole swing without moving, the player takes no damage, and the Destroyer then switches to Chase

#### Scenario: Player steps aside
- **WHEN** the player moves 1.5 m sideways during an Assassin's wind-up and stays out of the box
- **THEN** the player takes no damage, and the Assassin does not turn toward the player until the swing ends

#### Scenario: Player stays
- **WHEN** the player stays where the swing was aimed
- **THEN** the player takes damage when the hit window opens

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

### Requirement: The enemy dying cancels its swing at once
When an enemy dies, its swing SHALL be cancelled in that same moment, from any phase. The hit window MUST close, no damage MUST be dealt by that swing afterwards, and no further swing MUST start. This holds even when the enemy dies in the same frame in which its hit window was open.

#### Scenario: Killed during the wind-up
- **WHEN** the player kills an Orc Assassin during its wind-up
- **THEN** the swing is cancelled, its hit window never opens and the player takes no damage

#### Scenario: Killed during the hit window
- **WHEN** the player kills an Orc Destroyer while its hit window is open
- **THEN** the hit window closes in that frame and the player takes no damage from that swing in that frame or later

#### Scenario: Killed in the frame the window opens
- **WHEN** the player's lethal hit and the enemy's hit window opening fall in the same frame, whichever script runs first
- **THEN** the enemy deals no damage

#### Scenario: Dead enemies stay harmless
- **WHEN** a dead orc's body is inside the player's space
- **THEN** it deals no damage and shows no attack animation

### Requirement: The player dying cancels the enemy swing
When the player's health dies, every enemy's running swing SHALL be cancelled in the next frame at the latest, and every enemy SHALL treat the player as no target: it stops swinging, returns to Idle and shows its idle animation. A hit that lands on the player in the same frame as its death MUST NOT cause any further damage notification. What happens to the player itself after death is outside this capability.

#### Scenario: Player dies mid-swing
- **WHEN** a Destroyer's hit kills the player while a second orc is in its wind-up
- **THEN** the second orc's swing is cancelled, its hit window never opens and it goes to Idle

#### Scenario: Player already dead
- **WHEN** the player is dead and an orc stands next to it
- **THEN** the orc does not start a swing and plays no attack animation

### Requirement: The player can be hit and shows its damage
The player SHALL have health from a designer-editable configuration (100 max HP by default) and SHALL be hittable by enemy swings as a target on the Player team. Each hit the player takes SHALL be logged to the console with the damage, the attacker and the HP left. A missing player health configuration MUST be reported as an error naming the player object, and then enemy swings pass through the player.

#### Scenario: Hit is logged
- **WHEN** the player at 100 of 100 HP takes an Orc Assassin's 8-damage hit
- **THEN** one console line reports 8 damage from the Assassin and 92 of 100 HP left

#### Scenario: Player's own attacks
- **WHEN** the player attacks with the player's hurtbox on
- **THEN** the player takes no damage from its own swing

### Requirement: Enemy swing hitboxes can be drawn for debugging in the editor
In the editor, selecting an enemy SHALL draw the outline of its hitbox. In Play mode, the hitbox SHALL be drawn filled while its hit window is open, whether or not the enemy is selected. This drawing MUST NOT exist in builds.

#### Scenario: Outline when selected
- **WHEN** an orc prefab instance is selected in the editor
- **THEN** the outline of its swing hitbox is drawn in front of it

#### Scenario: Filled while active
- **WHEN** an orc's hit window is open in Play mode with Gizmos enabled
- **THEN** its hitbox is drawn filled for that time and not afterwards

### Requirement: The migrated orc swings keep their current timing
The shipped orc attack configurations SHALL be migrated from their second-based values. Every phase boundary, the cooldown and the stun on the player SHALL be the nearest whole frame to its previous time, so no boundary moves by more than half a frame (1/120 s). Every migrated swing has one Hit window covering its whole active phase, no Cancel or Armor window, and 0 hitstop frames.

#### Scenario: Orc Assassin migrated
- **WHEN** the Assassin's previous values were wind-up 0.48 s, hit window 0.09 s, recovery 0.28 s, cooldown 0.6 s and stun on the player 0.3 s
- **THEN** its swing has 29 startup, 5 active and 17 recovery frames, a 36-frame cooldown and an 18-frame stun on the player

#### Scenario: Orc Destroyer migrated
- **WHEN** the Destroyer's previous values were wind-up 0.8 s, hit window 0.18 s, recovery 1.4 s, cooldown 1.2 s and stun on the player 0.5 s
- **THEN** its swing has 48 startup, 11 active and 84 recovery frames, a 72-frame cooldown and a 30-frame stun on the player
