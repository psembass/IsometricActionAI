# hitstop Specification

## Purpose

Defines hitstop: the short freeze of both the attacker and the target when a hit lands. It covers how long the freeze lasts, what it pauses, and how overlapping freezes combine.

## Requirements

### Requirement: A hit that removes HP starts hitstop on both sides
When a hit removes HP from a target, the attacker and the target SHALL each enter hitstop for the attacking move's hitstop length in frames, starting in that frame. A hitstop length of 0 SHALL start no hitstop. A hit that removes no HP, such as one on an invulnerable target, MUST NOT start hitstop.

#### Scenario: Both sides freeze
- **WHEN** a move with 4 hitstop frames hits an Orc Assassin and removes HP
- **THEN** both the player and the Assassin are in hitstop for 4/60 s of game time from that frame

#### Scenario: Zero hitstop
- **WHEN** a move with 0 hitstop frames hits an orc
- **THEN** neither side pauses

#### Scenario: Invulnerable target
- **WHEN** an enemy swing with 4 hitstop frames hits the player during the dash's invulnerability window
- **THEN** neither the enemy nor the player enters hitstop

### Requirement: Hitstop pauses the character's move timer and animator
While a character is in hitstop, its current move timeline SHALL not advance: no phase changes, no window opens or closes, and no lunge movement is applied. Its animator SHALL also hold its current pose. When hitstop ends, both resume from where they stopped. Other characters SHALL not be paused.

#### Scenario: Attacker resumes on the same frame
- **WHEN** the player's attack enters 4 frames of hitstop on frame 15 of a 78-frame move
- **THEN** the move is still at frame 15 when hitstop ends, and it ends 4/60 s later than it would have without the hit

#### Scenario: Bystanders keep moving
- **WHEN** the player hits one orc with a hitstop move while a second orc is in its wind-up
- **THEN** the second orc's wind-up keeps advancing during the hitstop

#### Scenario: Enemy swing frozen in place
- **WHEN** an orc in its recovery is hit by a move with 5 hitstop frames, through armor
- **THEN** its swing timeline and its attack animation hold for 5/60 s, then continue

### Requirement: Hitstop follows game time and does not stack
Hitstop SHALL count down with scaled game time, so it does not run out while the game is paused. A new hitstop during a running one SHALL leave the character in hitstop for the longer of the remaining and the new length, never their sum. One move hitting several targets in the same frame SHALL start one hitstop on the attacker.

#### Scenario: Several targets at once
- **WHEN** Attack3 with 6 hitstop frames hits three orcs in the same frame
- **THEN** the player is in hitstop for 6 frames, not 18, and each orc for 6 frames

#### Scenario: Paused during hitstop
- **WHEN** game time is paused 2 frames into a 6-frame hitstop and then resumed
- **THEN** the hitstop lasts 4 more frames of game time

### Requirement: Hitstop length is part of each move's data
Each move SHALL hold its hitstop length in frames, defaulting to 0. A negative length MUST be rejected under the move validation rules, naming the move.

#### Scenario: Designer adds hitstop
- **WHEN** a designer sets Attack3's hitstop to 6 frames and Attack3 hits an orc
- **THEN** both sides pause for 6 frames, and the other attacks are unchanged

#### Scenario: Negative hitstop
- **WHEN** a move's hitstop is set to -2 frames
- **THEN** an error naming the move and its hitstop field is logged
