# enemy-visual Specification

## Purpose

Defines how enemy characters are represented in the project: where third-party enemy art lives, how each enemy prefab is sized, grounded, oriented and collided, which animator states it has and which clips fill them, how its materials render in URP, and the WebGL budget it must fit.

## Requirements

### Requirement: Third-party enemy art is kept apart and unmodified
Asset Store content SHALL live under `Assets/Art/Thirdparty/AssetStore/<PackName>/`. Its models, clips, textures and materials MUST NOT be edited. Import settings MAY change only where this spec needs it (scale, loop, WebGL texture size), and each change MUST be listed in the inspection report. Project-made controllers, materials and prefabs SHALL live in the project's own `Art/` and `Prefabs/` folders.

#### Scenario: Vendor folder holds only the pack
- **WHEN** `Assets/Art/Thirdparty/AssetStore/` is inspected after this change
- **THEN** it contains one folder per orc pack and nothing created by the project

#### Scenario: Vendor files are unchanged
- **WHEN** the vendor folders are compared with a fresh import of the same pack versions
- **THEN** no model, clip, texture or material differs, and every import setting that differs is listed in the inspection report

#### Scenario: Project assets reference the vendor, not the reverse
- **WHEN** the project's orc prefabs and controllers are inspected
- **THEN** they live in `Prefabs/Enemies/` and `Art/Animators/Enemies/` and use the vendor's models and clips by reference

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

### Requirement: The orcs use the same metre scale as the player
Each prefab root SHALL have a scale of (1, 1, 1). The model SHALL be scaled through its import settings or a child transform, so that one unit is one metre, as for the player, and the orc's rendered height matches the target height approved for it in the inspection report.

#### Scenario: Height matches the approved target
- **WHEN** an orc prefab is placed next to the player and measured
- **THEN** its rendered height equals its approved target height within 5 percent

#### Scenario: Root is not scaled
- **WHEN** the prefab root's transform is inspected
- **THEN** its scale is (1, 1, 1)

### Requirement: The pivot is at the feet
Each prefab's origin SHALL sit on the ground point between the orc's feet. When the prefab is placed at y = 0 on the ground plane, its lowest point MUST be on the plane, with no visible gap or sinking.

#### Scenario: Standing on the plane
- **WHEN** an orc prefab is placed at height 0 on the ground plane in its idle pose
- **THEN** its feet touch the plane and it neither floats nor sinks

#### Scenario: Pivot centred under the body
- **WHEN** the prefab is selected with the pivot handle shown
- **THEN** the handle is at ground level, horizontally under the orc's body

### Requirement: The orcs face the prefab's forward axis
Each orc model SHALL face the prefab root's +Z (forward) axis, the same convention the player uses, so later movement code can turn the root to face a direction.

#### Scenario: Facing forward
- **WHEN** an orc prefab is placed with no rotation and seen from above
- **THEN** its face and chest point along world +Z

### Requirement: Each orc has one capsule collider fitted to its body
Each prefab SHALL have exactly one collider, a capsule on the root, sized to enclose the orc's body in the idle pose and ending at the feet. It MUST NOT include a rigidbody, and the model MUST NOT add colliders of its own.

#### Scenario: One collider
- **WHEN** the prefab's components and children are inspected
- **THEN** there is one capsule collider, on the root, and no rigidbody

#### Scenario: Collider fits the body
- **WHEN** the collider is viewed over the idle orc from the front and the side
- **THEN** the capsule covers the torso and head, its bottom is at the feet, and it is not more than about 0.25 m wider than the body on each side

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

### Requirement: Attack clips are replaceable and not tied to code
An orc's Attack state SHALL hold a plain animator Motion that can be swapped in the Animator window without changing any script or prefab. The orc's swing configuration SHALL reference the same clip and hold its phase markers, as defined in move-animation. Swapping the clip SHALL then need only those markers updated, and MUST NOT change the swing's timing. The orc's unused attack clips MUST stay available in its pack and be listed in the inspection report. Nothing SHALL refer to a clip by name from code.

#### Scenario: Swap the attack
- **WHEN** a different clip is dropped into an orc's Attack state, and the same clip and its markers are set in the orc's swing configuration
- **THEN** the orc plays that clip with its contact pose on the swing's first active frame, and its hit lands on the same frame as before

#### Scenario: Clip swapped without its markers
- **WHEN** a different clip is dropped into an orc's Attack state but its swing configuration still references the old clip
- **THEN** the swing's timing is unchanged and the new clip plays at the speeds fitted for the old one

### Requirement: States use only the pack's own clips
Each state SHALL use a clip that comes with that orc's pack, matched to the state by what the clip shows. A state with no matching clip MUST be left without a clip and listed as missing in the inspection report. No clip may be made, borrowed from another pack or retargeted unless the user approves it.

#### Scenario: Mapping is documented
- **WHEN** the inspection report is read
- **THEN** it lists, for each orc and each state, the clip name used or "missing"

#### Scenario: Missing clip is not filled in silently
- **WHEN** a pack has no hit-reaction clip
- **THEN** that orc's Hit state has no clip, and the report says so

### Requirement: Looping matches the state
The clips in Idle and Move SHALL loop. The clips in Attack, Hit and Death MUST NOT loop.

#### Scenario: Idle keeps playing
- **WHEN** an orc idles for longer than its idle clip
- **THEN** the idle repeats instead of freezing on its last frame

#### Scenario: Death plays once
- **WHEN** an orc's Death state is previewed for longer than its clip
- **THEN** the clip stops on its last frame rather than restarting

### Requirement: The orcs render textured in URP
Each orc SHALL render with its albedo texture, and its normal map where the pack has one, under the project's Universal Render Pipeline. No orc material MUST render magenta, untextured grey or black. Where a pack's materials are not URP-compatible, the orc SHALL use URP materials owned by the project and made from the pack's textures.

#### Scenario: Textured in the Game view
- **WHEN** an orc prefab is viewed through the gameplay camera
- **THEN** it shows its textures and no part is magenta or flat grey

#### Scenario: No stray cameras or lights
- **WHEN** an orc prefab is in the scene in Play mode
- **THEN** it adds no cameras or lights, and the game view renders through the scene's own camera

### Requirement: Each orc fits the WebGL budget or is flagged
Each orc SHALL be measured against the per-enemy WebGL budget: at most 15,000 vertices, 10,000 triangles, 2 skinned meshes, 75 bones, and 8 MB of texture memory at the WebGL import settings. An orc over any limit MUST be flagged in the inspection report, with the measured figure and a suggested fix.

#### Scenario: Within budget
- **WHEN** an orc's measured figures are all within the limits
- **THEN** the inspection report marks it as within the WebGL budget

#### Scenario: Over budget
- **WHEN** an orc exceeds a limit, for example 22,000 vertices
- **THEN** the report marks it "over budget", gives the measured figure and the limit, and suggests a fix such as a lower texture size or a decimated mesh

### Requirement: Each pack is recorded in the asset list
`docs/assets.md` SHALL have an entry per orc pack giving the pack name and version, the publisher, the Asset Store link, the license, where it lives in the project, and the tool used.

#### Scenario: Entries present
- **WHEN** `docs/assets.md` is read after this change
- **THEN** it lists "Orc Assassin" and "Orc Destroyer 2", each with publisher, link, license, path and tool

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
