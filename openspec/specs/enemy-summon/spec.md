# enemy-summon Specification

## Purpose
Defines how wave enemies are summoned: the circle that appears on the floor where each enemy will stand, how it draws in, flashes and fades, that it does not affect gameplay, how it follows game time, its designer-editable configuration, and what happens when that configuration is missing or invalid.

Scenarios in this spec use these example values: summon time 0.8 s, fade time 0.4 s, circle radius 1.0 m, and the `enemy-waves` example run.

## Requirements
### Requirement: Each wave enemy is announced by a summon circle
When a wave starts, a summon circle SHALL appear on the floor, in that frame, at the standing spot of each enemy of the wave. The circle SHALL lie flat on the floor, be centred on that spot and have the configured radius. An enemy that the wave cannot place SHALL get no circle.

#### Scenario: Circles for wave 1
- **WHEN** wave 1 starts
- **THEN** in that frame three summon circles appear on the floor, one at each spot where wave 1's Orc Assassins will stand, each 1.0 m in radius

#### Scenario: Unplaceable enemy has no circle
- **WHEN** a wave starts and one of its enemies has no NavMesh spot near its spawn point
- **THEN** no circle appears for that enemy, and the other circles appear as usual

### Requirement: The summon circle is a fire ring with a sigil
A summon circle SHALL read as a glowing orange-red fire ring with a rune sigil inside it and embers rising from it. Over the summon time, the ring SHALL draw itself in around its circumference and the sigil SHALL brighten, so that the circle is complete when the summon time ends.

#### Scenario: Halfway through the summon
- **WHEN** 0.4 s of the summon have passed
- **THEN** about half of each circle's ring is drawn, the sigil is dimmer than at the end, and embers are rising

#### Scenario: End of the summon
- **WHEN** 0.8 s of the summon have passed
- **THEN** each circle's ring is complete and the sigil is at full brightness

### Requirement: The circle flashes and fades when its enemy appears
In the frame its enemy appears, a circle SHALL flash bright and stop emitting embers. It SHALL then fade out over the fade time and be removed from the scene. A circle of a summon time of 0 SHALL appear complete and flash in the frame its enemy appears.

#### Scenario: Flash and fade
- **WHEN** wave 1's Orc Assassins appear
- **THEN** each circle flashes in that frame, is fully faded 0.4 s later, and is then no longer in the scene

#### Scenario: Zero summon time
- **WHEN** the summon time is 0 and wave 1 starts
- **THEN** the Orc Assassins and their complete circles appear in the same frame, and the circles flash and fade

### Requirement: A summon circle does not affect gameplay
A summon circle SHALL NOT deal damage, block movement, be a hit target or be an obstacle for the NavMesh. The player and enemies SHALL be able to walk over it.

#### Scenario: Player crosses a circle
- **WHEN** the player dashes across a summon circle during the summon
- **THEN** the player is not stopped, takes no damage, and the player's attacks do not report hitting the circle

### Requirement: The summon follows game time
The summon and the circle's fade SHALL advance only while the game is not paused.

#### Scenario: Paused during the summon
- **WHEN** the game is paused 0.3 s into the summon and resumed later
- **THEN** the circles stay as they were during the pause, and the enemies appear 0.5 s of unpaused time after the resume

### Requirement: Summon values are designer-editable and validated
The summon time, fade time, circle radius and circle prefab SHALL come from a designer-editable summon configuration, and changing it MUST change the summon without a code change. A negative summon or fade time MUST be reported as an error naming the field and SHALL be treated as 0.

#### Scenario: Retune in the asset
- **WHEN** the summon time is changed from 0.8 s to 1.5 s and Play mode starts
- **THEN** wave 1's enemies appear 1.5 s after its circles

#### Scenario: Negative fade time
- **WHEN** the fade time is set to -1 s
- **THEN** an error naming the fade time is logged, and circles disappear in the frame their enemies appear

### Requirement: A missing or invalid summon setup falls back to plain spawning
If the wave spawner has no summon configuration, or the configuration has no circle prefab or a radius of 0 or less, an error naming the spawner and the problem MUST be logged once. The spawner SHALL then show no circles, and each wave's enemies SHALL appear in the frame the wave starts. The waves SHALL otherwise run normally.

#### Scenario: No summon configuration
- **WHEN** Play mode starts with the spawner's summon configuration field empty
- **THEN** one error naming the spawner is logged, and wave 1's enemies appear at T + 2 s with no circles

#### Scenario: Missing circle prefab
- **WHEN** the summon configuration has no circle prefab
- **THEN** one error naming the spawner and the missing circle prefab is logged, and enemies appear without circles in the frame their wave starts

### Requirement: Removing the spawner removes pending summons
If the wave spawner is removed from the scene during a summon, its circles SHALL be removed with it and the summoned enemies SHALL NOT appear. No error SHALL be logged.

#### Scenario: Scene unloaded mid-summon
- **WHEN** Play mode is stopped 0.4 s into a summon
- **THEN** no enemy is created and no error or warning is logged

### Requirement: The arena summons its waves
The `FortArena` wave spawner SHALL use the example summon configuration.

#### Scenario: Summoned run in the arena
- **WHEN** Play mode starts in `FortArena` and the player kills every enemy
- **THEN** every wave's enemies are announced by circles 0.8 s before they appear, waves 1 to 4 play in order, and no error or warning is logged
