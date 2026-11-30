# arena-scene Specification

## Purpose

Defines the fortress arena scene used for combat: its size, its boundary, its navigation and what it is built from.

## Requirements

### Requirement: The arena is a walled courtyard of at least 24 x 24 m
The scene `FortArena` SHALL contain a flat walkable courtyard of at least 24 m by 24 m, enclosed on all sides by walls, towers or gates, with the Player starting inside it. Characters MUST NOT be able to leave the courtyard by walking.

#### Scenario: Size
- **WHEN** the scene is opened
- **THEN** the walkable floor inside the wall ring is at least 24 m in both horizontal directions

#### Scenario: Boundary
- **WHEN** the Player walks into any wall, tower or gate
- **THEN** the Player is stopped and stays inside the courtyard

### Requirement: Enemies can navigate the courtyard
The courtyard floor SHALL be baked into a NavMesh so that a `NavMeshAgent` placed anywhere on it can reach the Player, and the room SHALL fit 10 to 15 enemies at once.

#### Scenario: Pathing
- **WHEN** an orc enemy is placed on the courtyard floor and the Player stands elsewhere on it
- **THEN** the orc finds a path to the Player

### Requirement: The arena is built from the Kenney Retro Fantasy Kit
All visible arena geometry SHALL come from `Assets/Art/Thirdparty/kenney-retro-fantasy-kit`, placed at a uniform scale of 3, with no primitives or custom materials, and the kit SHALL be listed in `docs/assets.md`.

#### Scenario: Assets listed
- **WHEN** `docs/assets.md` is read
- **THEN** it names the kit with its source, license (CC0) and the tool used
