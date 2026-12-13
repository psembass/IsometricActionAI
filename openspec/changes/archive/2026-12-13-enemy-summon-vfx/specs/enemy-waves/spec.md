# Spec Delta

## MODIFIED Requirements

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
