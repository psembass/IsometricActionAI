## MODIFIED Requirements

### Requirement: Each orc has a placeholder prefab
The project SHALL provide one prefab per orc, `OrcAssassin` and `OrcDestroyer`, in `Assets/Prefabs/Enemies/`, each showing that pack's character model. The prefabs MAY contain health, a hurtbox, the death behaviour defined by `enemy-death`, the hit feedback defined by `enemy-hit-feedback`, the AI defined by `enemy-ai` with one navigation agent that moves the orc, and the swing defined by `enemy-attack` with its configuration. They MUST NOT contain any other gameplay component, or any other navigation component. The swing's hitbox is evaluated from the root and MUST NOT be a collider or rigidbody on the prefab.

#### Scenario: Prefab shows the orc
- **WHEN** either prefab is opened in prefab mode
- **THEN** the matching orc model is visible, and the root holds only health, hurtbox, death behaviour, hit feedback, AI and attack scripts and one navigation agent, with no other gameplay or navigation component

#### Scenario: Not a hit target yet
- **WHEN** an orc prefab instance whose hurtbox is turned off, as it is while the orc is dying, stands inside the player's active hitbox
- **THEN** nothing happens and no error is logged

#### Scenario: A hit target now
- **WHEN** an orc prefab instance stands inside the player's active hitbox
- **THEN** the orc takes the attack's damage and no error is logged

#### Scenario: Still one collider
- **WHEN** either prefab's colliders are inspected after this change
- **THEN** there is still exactly one capsule collider on the root and no trigger collider for the swing

## ADDED Requirements

### Requirement: Each orc's animator can start and stop its Attack state on request
Each orc's animator controller SHALL have an attacking flag. Setting it SHALL move the animator from Idle, Move or Hit into Attack and play the clip from its first frame. Clearing it while Attack plays SHALL blend the animator back to Idle within a short blend, so a cancelled swing does not play out its clip. Attack SHALL also return to Idle when its clip ends. The flag MUST NOT lead into or out of Death, and a death trigger set while Attack plays SHALL still move the animator into Death. Whether a hit trigger is set during a swing is decided by enemy-hit-feedback.

#### Scenario: Attacking flag from Idle
- **WHEN** an orc's attacking flag is set in Play mode while it idles
- **THEN** the animator enters Attack, plays its clip once from the start and returns to Idle when the clip ends or the flag is cleared

#### Scenario: Attacking flag from Move
- **WHEN** the attacking flag is set while the orc's moving flag is set
- **THEN** the animator enters Attack and returns to Idle, and goes on to Move if the moving flag is still set

#### Scenario: Flag cleared mid-clip
- **WHEN** the attacking flag is cleared halfway through the Attack clip
- **THEN** the animator blends back to Idle without finishing the clip

#### Scenario: Death during Attack
- **WHEN** the death trigger is set while Attack plays
- **THEN** the animator enters Death and stays there
