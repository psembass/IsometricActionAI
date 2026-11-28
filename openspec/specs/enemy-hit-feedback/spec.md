# enemy-hit-feedback Specification

## Purpose

Defines the visible reaction an enemy shows when a hit removes HP from it: its hit animation, a short flash and a short shake. It makes hits readable for the player and makes it easy to check by eye that each swing lands once.

Scenarios below use these example values: Orc Assassin has 60 max HP; the hit feedback configuration has a flash time of 0.1 s with a white flash colour, a shake time of 0.15 s, a shake amplitude of 0.05 m and a push distance of 0.08 m.

## Requirements

### Requirement: A non-lethal hit plays the hit animation from its start
When a hit removes HP from an orc and leaves it alive, the orc SHALL play its Hit animator state from the start, except while the orc is swinging (wind-up, hit window or recovery), when the Hit animation MUST NOT play so the swing is not interrupted. A hit that lands while the Hit state is already playing SHALL restart it. When the Hit state's clip ends, the orc SHALL return to Idle. The flash and the shake of a hit during a swing SHALL still show as for any hit.

#### Scenario: Hit from idle
- **WHEN** an idling Orc Assassin at 60 HP takes a 10-damage hit
- **THEN** it plays its hit clip once from the start and then returns to its idle clip

#### Scenario: Each combo hit restarts the reaction
- **WHEN** an Orc Assassin takes Attack1 and then Attack2 while its hit clip from Attack1 is still playing
- **THEN** the hit clip restarts from its start on Attack2

#### Scenario: Hit during a swing
- **WHEN** an Orc Destroyer takes a non-lethal hit during its wind-up
- **THEN** its Attack animation keeps playing without a restart or a cut, and it flashes and shakes once

#### Scenario: Hit during the cooldown
- **WHEN** an orc takes a non-lethal hit after its swing ended and before the next swing starts
- **THEN** it plays its Hit animation from the start as before

### Requirement: The hit animation never replaces the death animation
A lethal hit SHALL play the Death state and MUST NOT play the Hit state. Once an orc is dying, nothing SHALL move it out of the Death state.

#### Scenario: Lethal hit
- **WHEN** an Orc Assassin at 10 HP takes a 10-damage hit
- **THEN** it goes straight into its death clip and the hit clip does not play

#### Scenario: Hit and death in the same frame
- **WHEN** an orc takes a non-lethal hit and a lethal hit within one frame
- **THEN** it plays its death clip and stays in Death until it is removed

### Requirement: Every hit that removes HP flashes the orc
Each hit that removes HP from an orc, lethal or not, SHALL make the whole visible orc glow in the flash colour, fading to no glow over the flash time. A new hit during a flash SHALL restart it at full strength. When the flash ends, the orc MUST look exactly as before the hit.

#### Scenario: Single flash
- **WHEN** an orc takes a hit at time T
- **THEN** it shows a full white glow at T, about half at T + 0.05 s, and its normal look from T + 0.1 s

#### Scenario: Lethal hit flashes too
- **WHEN** an orc takes its lethal hit
- **THEN** it flashes once while its death clip starts

### Requirement: Every hit that removes HP shakes the orc's model
Each hit that removes HP from an orc SHALL shake its visible model for the shake time, with a side-to-side jitter up to the shake amplitude and a push away from the attacker up to the push distance, both fading to zero. A hit with no attacker SHALL shake without a push. The orc's collider, position and facing MUST NOT move, and the model SHALL end exactly at its rest position.

#### Scenario: Shake and settle
- **WHEN** the player hits an orc from the front at time T
- **THEN** the orc's model jitters and leans away from the player, moving at most 0.13 m from its rest position, and is back at its rest position from T + 0.15 s

#### Scenario: Collider does not move
- **WHEN** an orc shakes from a hit
- **THEN** its root position and its collider stay where they were

#### Scenario: Hit without an attacker
- **WHEN** an orc takes damage that has no source, for example from a debug call
- **THEN** it shakes in place with no push

### Requirement: Only hits that remove HP give feedback, once per hit
Hit feedback SHALL be shown once for each damage notification and for nothing else. Damage that removes no HP, such as damage to a dead or dying orc, damage while invulnerable, or damage of 0, MUST NOT show any feedback.

#### Scenario: One flash per swing
- **WHEN** an orc stays inside Attack3's hitbox for its whole hit window
- **THEN** it flashes and shakes exactly once during Attack3

#### Scenario: No feedback on a dying orc
- **WHEN** the player hits an orc that is already dying
- **THEN** it does not flash, shake or play the hit clip

#### Scenario: No feedback while invulnerable
- **WHEN** an invulnerable orc is inside an active hitbox
- **THEN** it does not flash, shake or play the hit clip

### Requirement: Hit feedback follows game time
The flash and the shake SHALL advance with game time, so they freeze while the game's time scale is 0 and continue when time runs again.

#### Scenario: Paused mid-flash
- **WHEN** the time scale is set to 0 at T + 0.05 s after a hit
- **THEN** the orc keeps its half-strength glow and its current shake offset until time runs again

### Requirement: Hit feedback is designer-editable and validated
The flash time, flash colour, shake time, shake amplitude, shake frequency and push distance SHALL come from a designer-editable configuration shared by the orcs, and the hit trigger SHALL be designer-editable per orc. A time or distance of 0 SHALL turn that effect off.

#### Scenario: Turn the shake off
- **WHEN** a designer sets the shake time to 0 and hits an orc in Play mode
- **THEN** the orc flashes and plays its hit clip but does not shake

### Requirement: Invalid or missing hit feedback configuration is reported
A negative hit feedback value MUST be reported as an error naming the field, and the orc SHALL use 0 for it. A missing configuration MUST be reported as an error naming the orc, and the orc SHALL then play the hit animation with no flash and no shake.

#### Scenario: Negative value
- **WHEN** the flash time is set to -1 and an orc enters Play mode
- **THEN** an error naming the flash time is logged, and that orc's hits do not flash

#### Scenario: Missing configuration
- **WHEN** an orc's hit feedback has no configuration and the orc is hit
- **THEN** an error naming the orc was logged, and the orc plays its hit clip with no flash and no shake
