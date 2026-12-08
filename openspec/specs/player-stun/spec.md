# player-stun Specification

## Purpose

Defines how an enemy hit stuns the player: when a stun starts and how long it lasts, what the player cannot do while stunned (attack, jump, dash and move), and the rules that keep the player from being stun-locked: stuns are capped, a hit never extends a stun, and immunity follows every stun. It also covers the stun's animation and configuration.

Scenarios below use these example values. Stun on the player per enemy swing: Orc Assassin 0.3 s, Orc Destroyer 0.5 s. Player stun configuration: maximum stun 0.6 s, stun immunity 1.0 s. Dash values are those of player-dash (invulnerability from 0 s to 0.25 s, cooldown 0.4 s). Other orc values are those of enemy-attack.

## Requirements

### Requirement: A non-lethal enemy hit that removes HP stuns the player
When an enemy hit removes HP from the player and leaves it alive, the player SHALL become stunned in that frame for that swing's stun time, unless the player is already stunned or stun-immune, or one of the player's current move's Armor windows is open (see move-timing). A swing with a stun time of 0 SHALL not stun. A hit that removes no HP, for example during a dash's invulnerability window, MUST NOT stun. A lethal hit MUST NOT stun: the player dies as defined in player-death.

#### Scenario: Assassin hit stuns
- **WHEN** an Orc Assassin's swing hits the player at 100 HP
- **THEN** the player takes 8 damage and is stunned for 0.3 s from that frame

#### Scenario: Hit during the dash's invulnerability
- **WHEN** an orc's swing reaches the player 0.1 s into a dash
- **THEN** the player loses no HP and is not stunned

#### Scenario: Lethal hit
- **WHEN** an orc's hit brings the player to 0 HP
- **THEN** the player dies and is not stunned

#### Scenario: Hit during an Armor window
- **WHEN** a designer gives Attack3 an Armor window over its active phase and an orc's swing hits the player during it
- **THEN** the player takes the damage, is not stunned, and Attack3 continues

### Requirement: A stun never lasts longer than the configured maximum
Every stun on the player SHALL last no longer than the maximum stun time from the player's stun configuration. A swing whose stun time is longer SHALL stun for the maximum.

#### Scenario: Retuned stun above the cap
- **WHEN** a designer sets the Destroyer's stun on the player to 2.0 s and it hits the player
- **THEN** the player is stunned for 0.6 s

### Requirement: A hit during a stun does not extend it
A hit that lands while the player is stunned SHALL deal its damage as usual, but MUST NOT extend, restart or replace the running stun.

#### Scenario: Second orc hits during a stun
- **WHEN** the Assassin stuns the player and the Destroyer hits the player 0.1 s later
- **THEN** the player takes the Destroyer's 25 damage, and the stun still ends 0.3 s after the Assassin's hit

### Requirement: The player is immune to stuns for a while after each stun
When a stun ends, the player SHALL be stun-immune for the configured immunity time. While stun-immune, enemy hits SHALL deal their damage as usual but MUST NOT stun. When the immunity ends, the next hit stuns again by the normal rules.

#### Scenario: Hit right after a stun
- **WHEN** a stun ends and an orc hits the player 0.5 s later
- **THEN** the player takes the damage and is not stunned

#### Scenario: Hit after the immunity
- **WHEN** a stun ends and an orc hits the player 1.2 s later
- **THEN** the player takes the damage and is stunned again

#### Scenario: Two orcs cannot chain stuns
- **WHEN** both orcs keep swinging at a player who does nothing for 10 s
- **THEN** after each stun ends, the player is free to act for at least 1.0 s before it can be stunned again

### Requirement: Attacks, jumps, dashes and movement are blocked during a stun
When a stun starts, the player's running combo SHALL end in that frame with any open hit window closed and any remembered press dropped, and a dash recovery or a landing SHALL end. While stunned, attack, Jump and Dash presses SHALL be ignored and not remembered, and move input MUST NOT move or turn the player. Gravity SHALL still apply. A stun cannot be ended early; it ends only when its time runs out or the player dies.

#### Scenario: Dash press while stunned
- **WHEN** the player is stunned by the Destroyer on the ground with the dash off cooldown and presses Dash 0.1 s later
- **THEN** no dash starts, the stun carries on, and no dash starts after the stun ends from that press

#### Scenario: Dash before the hit
- **WHEN** the player presses Dash 0.1 s before an orc's swing reaches it, and the dash's invulnerability window covers the hit
- **THEN** the player loses no HP and is not stunned

#### Scenario: Dash right after the stun
- **WHEN** a stun ends and the player presses Dash in the same update
- **THEN** a dash starts in that update by the normal dash rules

#### Scenario: Stunned mid-combo
- **WHEN** the player is stunned 0.1 s into Attack2
- **THEN** Attack2 ends in that frame, its hit window closes, and Attack2's recovery does not play

#### Scenario: Pressing attack while stunned
- **WHEN** the player presses attack three times during a stun and not afterwards
- **THEN** no attack starts, during the stun or after it

#### Scenario: Holding a direction while stunned
- **WHEN** the player holds W through a stun
- **THEN** it does not move or turn during the stun, and moves at max speed from the update after the stun ends

#### Scenario: Stunned in the air
- **WHEN** the player is stunned at the top of a jump while holding a direction
- **THEN** it falls straight down, with no horizontal movement, and lands normally

### Requirement: A hit during a dash's movement does not stun
A hit that removes HP during a dash's movement, after its invulnerability window, SHALL deal its damage but MUST NOT stun. The dash continues to its end.

#### Scenario: Hit at the end of a dash
- **WHEN** an orc's swing hits the player 0.28 s into a dash
- **THEN** the player takes the damage, the dash covers its full distance, and the player is not stunned

### Requirement: The player plays its hit animation while stunned
When a stun starts, the player SHALL play its Hit animation from the start, fitted to the stun's length. When the stun ends, the player SHALL return to its idle or run animation.

#### Scenario: Animation fits the stun
- **WHEN** the Destroyer stuns the player for 0.5 s
- **THEN** the Hit animation starts in that frame and ends as the stun ends, then the player blends to idle

### Requirement: Death ends a stun
When the player dies while stunned, the stun SHALL end in that frame and the death rules of player-death SHALL apply. No stun immunity matters after death.

#### Scenario: Killed while stunned
- **WHEN** the player is stunned and a second hit kills it
- **THEN** the player plays its death animation, not the Hit animation

### Requirement: Stun tuning comes from a validated configuration
The maximum stun time, the stun immunity time and the Hit animation crossfade SHALL come from a designer-editable player stun configuration, and each enemy swing's stun on the player SHALL come from that enemy's attack configuration. A negative or non-number value MUST be reported as an error naming the field, and SHALL be used as 0. A missing player stun configuration MUST be reported as an error naming the player object, and the player is then never stunned.

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no stun configuration assigned
- **THEN** an error naming the player object is logged, and enemy hits deal damage but never stun the player

#### Scenario: Negative immunity
- **WHEN** the stun immunity is set to -1
- **THEN** an error naming the stun immunity is logged, and it is used as 0

### Requirement: Each orc's stun on the player is shorter than the gap between its hits
Each orc's stun on the player SHALL be shorter than the time from one of its hits to its next possible hit (recovery, cooldown and wind-up), so a single orc can never land a hit while its own stun is still running. An EditMode test SHALL check this for each orc's configuration.

#### Scenario: Retuning is caught by a test
- **WHEN** a designer sets the Assassin's stun on the player to 1.5 s, which is longer than its 0.28 + 0.60 + 0.48 s gap, and runs the EditMode tests
- **THEN** a test fails naming the Orc Assassin

### Requirement: The stun follows game time
The stun and the stun immunity SHALL advance only with scaled game time.

#### Scenario: Paused while stunned
- **WHEN** game time is paused halfway through a 0.5 s stun for 2 s and then resumed
- **THEN** the player stays stunned for 0.25 s of game time after resuming
