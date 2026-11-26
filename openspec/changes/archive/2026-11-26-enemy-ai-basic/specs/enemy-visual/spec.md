## MODIFIED Requirements

### Requirement: Each orc has a placeholder prefab
The project SHALL provide one prefab per orc, `OrcAssassin` and `OrcDestroyer`, in `Assets/Prefabs/Enemies/`, each showing that pack's character model. The prefabs MAY contain health, a hurtbox, the death behaviour defined by `enemy-death`, the hit feedback defined by `enemy-hit-feedback`, and the AI defined by `enemy-ai` with one navigation agent that moves the orc. They MUST NOT contain attack, damage-dealing or other gameplay components, or any other navigation component.

#### Scenario: Prefab shows the orc
- **WHEN** either prefab is opened in prefab mode
- **THEN** the matching orc model is visible, and the root holds only health, hurtbox, death behaviour, hit feedback and AI scripts and one navigation agent, with no attack, damage-dealing or other navigation component

#### Scenario: Not a hit target yet
- **WHEN** an orc prefab instance whose hurtbox is turned off, as it is while the orc is dying, stands inside the player's active hitbox
- **THEN** nothing happens and no error is logged

#### Scenario: A hit target now
- **WHEN** an orc prefab instance stands inside the player's active hitbox
- **THEN** the orc takes the attack's damage and no error is logged

### Requirement: Each orc has an animator controller with the enemy states
Each orc SHALL have its own animator controller with the states Idle, Move, Attack, Hit and Death, with Idle as the default state. Each prefab's animator SHALL use its own controller with root motion off. Each controller SHALL have a death trigger that moves the animator from any state into Death, and MUST NOT let Death transition into itself or out to another state. Each controller SHALL also have a hit trigger that moves the animator from any state except Death into Hit, restarting Hit when it is already playing, and Hit SHALL return to Idle when its clip ends. Each controller SHALL have a moving flag that moves the animator from Idle to Move when set and from Move to Idle when cleared, with a short blend, and that never leads into or out of Death.

#### Scenario: States exist
- **WHEN** an orc's animator controller is opened
- **THEN** it has the states Idle, Move, Attack, Hit and Death, and Idle is the default

#### Scenario: Idles in Play mode
- **WHEN** an orc prefab instance is in the scene in Play mode
- **THEN** it plays its idle clip in place, with the whole rig animated and no T-pose

#### Scenario: Death trigger
- **WHEN** an orc's death trigger is set in Play mode, once or several times
- **THEN** the animator enters Death once, plays it, and stays in Death

#### Scenario: Hit trigger
- **WHEN** an orc's hit trigger is set in Play mode while it idles, and set again while Hit plays
- **THEN** the animator enters Hit, restarts it on the second trigger, and returns to Idle when the clip ends

#### Scenario: Hit trigger during Death
- **WHEN** an orc's hit trigger is set while the animator is in Death
- **THEN** the animator stays in Death

#### Scenario: Moving flag
- **WHEN** an orc's moving flag is set in Play mode and later cleared
- **THEN** the animator blends from Idle into Move, loops the run clip, and blends back to Idle when the flag is cleared

#### Scenario: Moving flag after Hit
- **WHEN** an orc's Hit clip ends while its moving flag is set
- **THEN** the animator returns through Idle into Move without staying in Idle

#### Scenario: Moving flag during Death
- **WHEN** an orc's moving flag is set or cleared while the animator is in Death
- **THEN** the animator stays in Death
