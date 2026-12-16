# Scope: Isometric Action Arena (Vertical Slice)

One developer plus an AI assistant. Plan by **priority, not hours**: estimates proved hard to predict, so the order below says what comes next, and the cut line is "combat feels OK", not a date. Target: finish in about two weeks from 2026-12-05, at the current pace.

Approach: build a small combat core that is fun, polish it, then widen the moveset. The core is built with cheap hooks so later features (block, parry, more reaction tiers) are additions, not rewrites.

The starting prompt for each step is in `docs/next-steps.md`.

## Done

Project setup and Input System, isometric follow camera, movement, jump, dash, dash attack, 3-hit light combo, hit detection, health, player stun and death, enemy AI with telegraphed attacks, enemy hit feedback, stun and death, player HUD, enemy waves, Fort arena scene.

## Priority order

### Core v1: fun first

1. **Combat timing foundation.** Frame-based move data (60 fps authoring frames): phases (startup, active, recovery) and typed timing windows. Animation is scaled per phase to fit the data. Hitstop. Phase debug view. Timing rules as EditMode tests. Followed by a **WebGL test build**.
2. **Hit reactions.** One hit-resolution pipeline, reaction tiers (flinch, knockback), per-character poise. The Orc Destroyer becomes the Elite through high poise.
3. **Attack tokens.** At most N enemies wind up at once, with spaced-out telegraphs.
4. **DMC-style dodge.** Committed dodge: invulnerability up front, punishable recovery, attack recovery cancels into dodge.
5. **Heavy attack** (vertical, single target, knockback), plus an **animation pipeline trial** on its clip: retimed library clip vs. hybrid Blender (key poses by the developer, in-betweens and retiming by the AI through Blender MCP).
6. **Playtest and tuning.** Tune config assets only. Decide whether combat feels OK enough to move on.

### Presentation: once combat feels OK

7. **Character art.** Better models, retopology to a WebGL budget, shared Humanoid skeleton so clips keep working.
8. **Arena look.** Stylized lighting, materials and props for `FortArena`.
9. **Release.** WebGL build on itch.io, gameplay clip.

### Dungeon: the main level

Level design is now in scope. A Diablo / Path of Exile style dungeon becomes the main level and the first scene of the build; `FortArena` stays in the build next to it. The dungeon has six rooms built for fights against several enemies at once, on two heights (ground, and balconies and galleries 3 m up reached by staircases). It is not a linear level: the rooms branch off the Great hall, and the Sanctum opens only once the Crypt and Prison are cleared. Art uses the Kenney kit until the blockout is playtested. The OpenSpec changes, in order:

1. `camera-floor-height`: the camera follows the height of the floor the player stands on.
2. `dungeon-scene`: the walkable level with its two heights, torches, gate markers and NavMesh, and no enemies.
3. `enemy-ai-levels`: enemies chase over stairs to the player's real height.
4. `room-encounters`: a pre-placed pack plus optional summoned waves per room; the gates lock until the room is cleared.
5. `dungeon-progression`: the Sanctum opens after the Crypt and Prison are cleared, and clearing it is the victory.

After the blockout playtest, up to 5 new props (Hunyuan 3D, plus some modelled in Blender) are chosen before `room-encounters`.

### Later: only if time remains, in this order

1. Block and parry (Royal Guard style), using the guard/parry slot reserved in the hit pipeline
2. Knockdown and get-up reaction tier
3. Hitstun decay (hard limit on stunlock)
4. Ranged enemy
5. Air launcher, juggling and air attacks

## Should (small extras, any time they fit)

- Gamepad bindings and a gamepad feel pass
- Extra combo branches (light-heavy variations)
- Camera shake and extra juice on hits
- Generated textures, SFX or UI icons from AI tools, with the tool comparison written up

## Won't (this slice)

- Boss
- Special abilities
- Menus, settings screen
- Save/load
- Loot, upgrades, inventory
- Co-op
- Minimap
- More than one dungeon, or a long linear level (the dungeon above is one small, branching level)

## Risk Notes

- **Combat feel tuning** is the main time sink, so presentation work waits until step 6 says combat is OK.
- **AI-generated code** needs review time; every diff is reviewed.
- **WebGL build issues** surface late if only tested at the end, so a test build follows step 1.
- **Animation quality** may stay rough. Because the data drives the animation, rough clips can be replaced later without changing balance.
- **Asset sourcing** can eat time, so new art waits for the presentation steps.

## Cut Order (if time runs short)

1. Arena look: keep the current kit with minimal lighting changes
2. Character art: keep the current models
3. Animation trial: keep the retimed library clip only
4. Attack tokens: fall back to a simple per-enemy attack cooldown
5. Never cut: combat timing foundation, hit reactions, heavy attack, dodge, wave loop, WebGL build
