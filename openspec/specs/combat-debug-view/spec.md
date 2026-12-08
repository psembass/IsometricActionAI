# combat-debug-view Specification

## Purpose

Defines a development-only view that colours the player and every enemy by the phase of the move they are performing. Timing can then be checked by eye in Play mode and in development builds.

## Requirements

### Requirement: A key toggles the phase debug view
In the editor and in development builds, pressing the debug phase-view key (F3 on the keyboard) SHALL toggle the phase debug view on and off. It SHALL start off. The view and its key MUST NOT exist in release builds.

#### Scenario: Toggle on and off
- **WHEN** the player presses F3 twice in Play mode
- **THEN** the view turns on after the first press and off after the second

#### Scenario: Release build
- **WHEN** a non-development WebGL build is running and F3 is pressed
- **THEN** nothing changes on screen

### Requirement: Characters are tinted by their current move phase
While the view is on, each character performing a move SHALL be tinted by its current phase: startup yellow, active red, recovery blue. A character in hitstop SHALL be tinted white instead. A character not performing a move SHALL show its normal colours. The tint SHALL update every rendered frame.

#### Scenario: Player attack
- **WHEN** the view is on and the player performs Attack1 alone
- **THEN** the player shows yellow, then red during the active frames, then blue until the recovery ends, then its normal colours

#### Scenario: Orc swing
- **WHEN** the view is on and an orc swings
- **THEN** the orc shows yellow during its wind-up, red during its hit window, and blue during its recovery, with its normal colours during the cooldown

#### Scenario: Hitstop
- **WHEN** the view is on and a hit with hitstop lands
- **THEN** both the attacker and the target show white for the hitstop's length

### Requirement: The debug view leaves gameplay and other feedback unchanged
Turning the view on or off MUST NOT change any timing, damage or AI behaviour. When the view is turned off, every character SHALL return to exactly the colours it would show without the view, including any hit flash in progress.

#### Scenario: Flash after turning off
- **WHEN** the view is turned off while an orc's hit flash is running
- **THEN** the orc shows the rest of its hit flash as normal
