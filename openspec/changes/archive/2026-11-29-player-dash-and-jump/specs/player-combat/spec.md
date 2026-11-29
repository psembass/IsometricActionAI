# Spec Delta

## MODIFIED Requirements

### Requirement: Every combo timing comes from one configuration asset
All combo timings SHALL be read from a designer-editable combo configuration: the `ComboConfig` ScriptableObject, with the player's instance named `PlayerComboConfig`. Each attack's configuration, including the dash attack's, covers its duration, chain window start and end, recovery duration, lunge distance and lunge duration, and its hit values: hit window start and end, damage, and hitbox center offset and size. The dash attack's chain window is not used. The configuration also holds the input buffer duration and the animation crossfade times. These values MUST NOT be hard-coded.

#### Scenario: Changing a duration changes the timeline
- **WHEN** a designer changes Attack1's recovery duration from 0.917 s to 0.5 s and the player performs a single attack
- **THEN** the player returns to idle 0.5 s after Attack1 ends

#### Scenario: Changing damage changes the hit
- **WHEN** a designer changes Attack3's damage from 25 to 40 and Attack3 hits the training dummy
- **THEN** the dummy takes 40 damage

#### Scenario: Changing the dash attack's damage
- **WHEN** a designer changes the dash attack's damage from 20 to 35 and the dash attack hits the training dummy
- **THEN** the dummy takes 35 damage

#### Scenario: Missing configuration
- **WHEN** the player enters Play mode with no combo configuration assigned
- **THEN** an error naming the player object is logged to the console, and attack presses do nothing

## ADDED Requirements

### Requirement: The dash attack is validated like the other attacks
The dash attack's configuration SHALL be rejected by the same rules as the other attacks, except the chain window rules, which do not apply to it. A rejected dash attack MUST be reported as an error naming the invalid field, and attacks are disabled.

#### Scenario: Dash attack hit window past its end
- **WHEN** the dash attack lasts 0.5 s and its hit window is configured to end at 0.6 s
- **THEN** an error naming the dash attack's hit window end is logged, and attack presses do nothing

#### Scenario: Unused chain window is not checked
- **WHEN** the dash attack's chain window is left at 0 s to 0 s
- **THEN** the configuration is accepted

### Requirement: An attack press during a forward dash starts the dash attack
An attack press made during the movement of a Forward dash SHALL end the dash in that update and start the dash attack. A press during the movement of a Back, Left or Right dash MUST be ignored and is not remembered. A press during any dash's recovery starts Attack1, not the dash attack.

#### Scenario: Dash attack from a forward dash
- **WHEN** the player presses attack 0.1 s into a Forward dash
- **THEN** the dash ends and the dash attack starts in that update

#### Scenario: Attack during a side dodge
- **WHEN** the player presses attack 0.1 s into a Left dodge
- **THEN** no attack starts, and the dodge continues to its end and recovery

#### Scenario: Attack during a forward dash's recovery
- **WHEN** a Forward dash lasts 0.3 s with a 0.15 s recovery, and the player presses attack 0.35 s after it started
- **THEN** Attack1 starts, not the dash attack

### Requirement: The dash attack does not chain, and its recovery can be cut by a new combo
The dash attack SHALL have no chain window: an attack press during it MUST NOT start Attack2 or Attack3. A press during its recovery SHALL cut the recovery and start Attack1 in that update, after which the normal combo rules apply. A press during the dash attack itself, before its recovery starts, MUST be ignored: it MUST NOT end the attack early and is not remembered. Without a press in the recovery, the recovery plays out in full and the player returns to idle.

#### Scenario: Cutting the recovery
- **WHEN** the dash attack is in its recovery and the player presses attack
- **THEN** the recovery ends and Attack1 starts in that update

#### Scenario: Pressing during the dash attack
- **WHEN** the player presses attack at any moment before the dash attack's recovery starts, even just before it ends
- **THEN** the press is ignored, the dash attack plays on into its recovery, and Attack1 does not start until a later press

#### Scenario: A combo after the dash attack
- **WHEN** the player cuts the dash attack's recovery with Attack1 and keeps pressing attack in the chain windows
- **THEN** Attack2 and Attack3 follow as in a normal combo

#### Scenario: Next press after the dash attack
- **WHEN** the dash attack's recovery has ended and the player presses attack
- **THEN** Attack1 starts

### Requirement: The dash attack lunges, faces and hits like any attack
The dash attack SHALL follow the same lunge, facing snap, hit window, hit-ending and pause rules as the other attacks, on its own timeline measured from its start. Move input is ignored during it and its recovery. Dash and jump can cancel it as they cancel any attack.

#### Scenario: Hit window on the dash attack's timeline
- **WHEN** the dash attack is configured with a hit window from 0.15 s to 0.30 s and 20 damage, and it starts with the training dummy inside its hitbox
- **THEN** the dummy takes 20 damage once, during 0.15 s to 0.30 s after the dash attack started

#### Scenario: The dash attack continues the dash
- **WHEN** a Forward dash of 4 m over 0.3 s is turned into the dash attack 0.1 s after it started, on open ground
- **THEN** the player keeps moving at the dash's speed for the dash's remaining 0.2 s, so it covers 4 m in total from the dash start, and it does not move during the rest of the dash attack

#### Scenario: Attack at the very end of a dash
- **WHEN** the dash attack starts in the update in which the dash's movement would end
- **THEN** the dash attack adds no movement

#### Scenario: The dash attack's own lunge is not used after a dash
- **WHEN** the dash attack is configured with a 1.5 m lunge over 0.2 s and starts from a dash
- **THEN** the carried dash movement applies and the configured lunge does not
