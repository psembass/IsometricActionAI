# enemy-waves Specification

## Purpose
Defines how enemy waves are authored in the editor, where and when their enemies appear in the arena, when a wave counts as cleared, how the run moves from one wave to the next, what it reports, and how invalid wave data is handled.

Scenarios below use these example values: a first-wave delay of 2 s and a between-wave delay of 3 s; spawn points `North`, `South`, `East` and `West`, each with a spread radius of 1 m; and the wave set: wave 1 = 3 Orc Assassins; wave 2 = 5 Orc Assassins; wave 3 = 3 Orc Assassins and 1 Orc Destroyer from `North`; wave 4 = 4 Orc Assassins and 2 Orc Destroyers from `North` and `South`. Assassin entries list no spawn points.

## Requirements

### Requirement: Waves are authored in a designer-editable wave set
A wave set SHALL be an editor asset holding an ordered list of waves. Each wave SHALL be a list of entries, and each entry SHALL name an enemy prefab, a count and a list of spawn point IDs. The run SHALL play the waves in list order, and changing the asset MUST change the waves without a code change.

#### Scenario: Example wave set
- **WHEN** the example wave set is opened in the Inspector
- **THEN** it shows four waves whose entries match the example values

#### Scenario: Retune in the asset
- **WHEN** wave 1's Assassin count is changed from 3 to 4 and Play mode starts
- **THEN** wave 1 spawns 4 Orc Assassins

### Requirement: Spawn points are placed and named in the scene
A spawn point SHALL be a scene object with a designer-chosen ID and a spread radius of 0 or more. In the Scene view each spawn point SHALL be drawn with its spread radius and its ID, also when it is not selected, and SHALL NOT be visible in the game view.

#### Scenario: Visible while editing
- **WHEN** the `FortArena` scene is open in the editor with gizmos on
- **THEN** each spawn point shows a circle of its spread radius and its ID label

#### Scenario: Invisible in play
- **WHEN** Play mode runs
- **THEN** nothing of the spawn points is drawn in the game view

### Requirement: The first wave starts after the first-wave delay
The run SHALL start wave 1 once the first-wave delay has passed after Play mode starts. Starting a wave begins its summon (see `enemy-summon`), and its enemies appear when the summon time has passed. Time SHALL count only while the game is not paused. A first-wave delay of 0 SHALL start wave 1 in the first frame.

#### Scenario: Delayed start
- **WHEN** Play mode starts at time T with a summon time of 0.8 s
- **THEN** nothing of wave 1 exists before T + 2 s, wave 1's summon circles appear at T + 2 s, and its 3 Orc Assassins appear at T + 2.8 s

#### Scenario: Paused during the delay
- **WHEN** the game is paused 1 s after Play mode starts and resumed later
- **THEN** wave 1 starts 1 s of unpaused time after the resume

### Requirement: All enemies of a wave appear at once
When a wave starts, every enemy of every entry in it SHALL appear in the same frame, once the summon time has passed after the wave started. Each SHALL appear at full health and in its normal starting state. "Wave started" SHALL be reported when the wave starts, not when its enemies appear. With summoning off or a summon time of 0, the enemies SHALL appear in the frame the wave starts.

#### Scenario: Wave 3 appears together
- **WHEN** wave 3 starts and its summon time has passed
- **THEN** 3 Orc Assassins and 1 Orc Destroyer appear in the same frame, each at its type's max HP and in Idle

#### Scenario: Reported before the enemies appear
- **WHEN** wave 1 starts with a summon time of 0.8 s
- **THEN** "wave 1 of 4 started" is reported in that frame, and the enemies appear 0.8 s later

### Requirement: An entry's enemies use its listed spawn points in turn
An entry's enemies SHALL be placed on the entry's listed spawn points in list order, starting over at the first point when there are more enemies than points. An entry with an empty list SHALL use every spawn point in the scene, ordered by ID.

#### Scenario: Restricted entry
- **WHEN** wave 4 starts
- **THEN** one Orc Destroyer appears at `North` and the other at `South`

#### Scenario: Empty list uses every point
- **WHEN** wave 2 starts
- **THEN** its 5 Orc Assassins appear at `East`, `North`, `South`, `West` and `East`, in that order

#### Scenario: Single point
- **WHEN** wave 3 starts
- **THEN** its Orc Destroyer appears at `North`

### Requirement: Enemies sharing a spawn point are spread around it
Enemies that appear at the same spawn point in the same wave SHALL be placed evenly on a circle of that point's spread radius around it, and each SHALL stand on the navigation area. With a spread radius of 0, or with only one enemy at the point, they SHALL appear on the point itself.

#### Scenario: Two at one point
- **WHEN** wave 2 starts and two Orc Assassins appear at `East`
- **THEN** they stand on opposite sides of `East`, each 1 m from it, and both can chase the player

#### Scenario: Shared across entries
- **WHEN** wave 3 starts, placing one Orc Assassin (from the entry with no points) and the Orc Destroyer at `North`
- **THEN** the two stand on opposite sides of `North`, each 1 m from it, because they share the point in the same wave

#### Scenario: Alone at a point
- **WHEN** wave 1 starts and one Orc Assassin is the only enemy at `East`
- **THEN** it appears on `East` itself

#### Scenario: Zero radius
- **WHEN** `North`'s spread radius is 0 and two enemies appear there
- **THEN** both appear on `North` itself

### Requirement: A wave is cleared when all its enemies have died
A wave SHALL count as cleared in the frame the last enemy spawned in it dies, not when its body is removed. An enemy that is removed from the scene without dying SHALL also count as gone. A wave whose summon is still running SHALL NOT count as cleared. A wave with no enemy that could be spawned SHALL count as cleared as soon as it starts.

#### Scenario: Last kill clears
- **WHEN** the player kills the third Orc Assassin of wave 1
- **THEN** wave 1 is cleared in that frame, while the body is still lingering

#### Scenario: Not cleared early
- **WHEN** 2 of wave 1's 3 Orc Assassins are dead
- **THEN** wave 1 is not cleared and wave 2 does not start

#### Scenario: Not cleared during the summon
- **WHEN** wave 1 has started and its summon is still running, so no enemy of it exists yet
- **THEN** wave 1 is not cleared

### Requirement: The next wave starts after the between-wave delay
After a wave other than the last is cleared, the run SHALL start the next wave once the between-wave delay has passed, counting only unpaused time.

#### Scenario: Wave 2 follows wave 1
- **WHEN** wave 1 is cleared at time T with a summon time of 0.8 s
- **THEN** wave 2's summon circles appear at T + 3 s and its enemies at T + 3.8 s, and not before

### Requirement: Clearing the last wave ends the run
When the last wave is cleared, the run SHALL report that all waves are cleared, exactly once, and SHALL NOT spawn any more enemies.

#### Scenario: All cleared
- **WHEN** the last enemy of wave 4 dies
- **THEN** "all waves cleared" is reported once and no further enemy appears, however long Play mode keeps running

### Requirement: Wave progress is reported
The run SHALL report "wave started" with the wave's number (counting from 1) and the total number of waves, and "wave cleared" with the wave's number, to code listeners and to listeners wired in the Inspector, and SHALL log each report. The current wave number and the total SHALL be readable at any time, with 0 before wave 1 starts.

#### Scenario: Reports in order
- **WHEN** the whole example run is played to the end
- **THEN** the reports are "wave 1 of 4 started", "wave 1 cleared", and so on to "wave 4 cleared", followed by "all waves cleared"

#### Scenario: Before the first wave
- **WHEN** the current wave is read 1 s after Play mode starts
- **THEN** it is 0 of 4

### Requirement: Invalid wave data is reported and skipped
Invalid wave data MUST be reported as an error naming the wave, the entry and the problem, and the run SHALL continue with what is valid. An entry with a missing prefab, a prefab without health, or a count below 1 SHALL be skipped. A spawn point ID that matches no spawn point SHALL be ignored; an entry left with no usable point SHALL be skipped. A negative delay SHALL be reported and treated as 0.

#### Scenario: Unknown spawn point
- **WHEN** wave 3's Destroyer entry lists `Nort` instead of `North`
- **THEN** an error naming wave 3, that entry and `Nort` is logged, the Destroyer is not spawned, and wave 3 clears when its 3 Assassins die

#### Scenario: Count of zero
- **WHEN** wave 1's entry has a count of 0
- **THEN** an error naming wave 1 and its entry is logged, and wave 1 is cleared as soon as it starts

#### Scenario: Negative delay
- **WHEN** the between-wave delay is set to -1 s
- **THEN** an error naming the field is logged and each next wave starts in the frame after the previous one is cleared

### Requirement: A missing wave setup does not break the scene
If the spawner has no wave set, the wave set has no waves, or the scene has no spawn points, an error naming the problem MUST be logged, no enemy SHALL be spawned and no wave SHALL be reported, and the rest of the scene SHALL keep working.

#### Scenario: No wave set
- **WHEN** Play mode starts with the spawner's wave set field empty
- **THEN** one error naming the spawner is logged, no enemy appears, and the player can still move and attack

#### Scenario: Duplicate spawn point ID
- **WHEN** two spawn points in the scene share the ID `North`
- **THEN** an error naming `North` is logged and only the first of them, in scene order, is used

### Requirement: The arena runs the example waves
The `FortArena` scene SHALL contain a wave spawner using the example wave set and four spawn points `North`, `South`, `East` and `West`, each on the courtyard floor and at least 10 m from the player's start, so no enemy of wave 1 appears next to the player.

#### Scenario: Full run in the arena
- **WHEN** Play mode starts in `FortArena` and the player kills every enemy
- **THEN** waves 1 to 4 play in order with the example compositions, "all waves cleared" is reported, and no error or warning is logged
