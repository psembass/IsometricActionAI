# Proposal

## Why

The player currently uses the first Hunyuan knight (`Character.fbx`) with two Mixamo clips and no weapon. A new character, `Character_retargeted_textured_sword.fbx`, has been rigged with Mesh2Motion and carries a sword parented to the right hand. Its sword move set, including a `Sprint`, is exported separately as `retargeted_animations.fbx`. Moving the player onto this rig now gives the later attack, dodge and jump features one skeleton to build on, instead of two incompatible ones.

## What Changes

- The player's visual child shows `Character_retargeted_textured_sword.fbx` (body and sword) instead of `Character.fbx`. The old model and the Mixamo clips stay in the project, but the scene no longer references them.
- The body and the sword each get a URP Lit material with their textures:
  - Body: albedo and normal, embedded in the FBX.
  - Sword: albedo, normal, metallic and roughness, from `Assets/Art/Textures/Props/`.
- The model's importer drops the cameras, lights and duplicated animation takes that came with the FBX export.
- `retargeted_animations.fbx` (skeleton + animations, one take per move) becomes the clip source for the player and moves to `Assets/Art/Animations/`.
- `Player.controller` keeps its `Speed` blend tree, with idle as `Idle_Sword` and run as `Sprint`. Both loop.
- The sword's grip angle on the right hand is adjusted so the blade no longer passes through the head or body during idle and sprint.
- Scale, ground offset and facing are re-measured for the new model, so it still stands 1.8 m tall on the controller bottom and faces the movement direction.
- `docs/assets.md` lists the new model, its Mesh2Motion animations and the sword textures.

**Out of scope:**
- Wiring the attack, combo, block, dash, dodge, jump, death, slide, climb or wall-run clips. They need input and gameplay rules that have no spec yet, and each gets its own change.
- Mesh optimisation for the 327k-vertex body. It is recorded as a risk.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `player-visual`:
  - The displayed model changes to the Mesh2Motion sword character.
  - New requirements: a sword is visible in the right hand, and it does not clip through the character.
  - The sword joins the textured-material requirement.
  - The idle and run clips come from the new rig.

## Impact

- **Assets:**
  - Importer settings for `Character_retargeted_textured_sword.fbx`: no cameras, lights or animation; extracted textures; material remaps.
  - `retargeted_animations.fbx`: moved to `Assets/Art/Animations/`, cameras and lights off, `Idle_Sword` and `Sprint` set to loop.
  - Sword texture imports.
  - New materials under `Assets/Art/Materials/`.
  - `Player.controller` motions.
- **Scene:** `CharacterModel` under `Player` is replaced via MCP. Its transform values change, the `Animator` moves to the rig's `Null/Skinned_Mesh_0` child, and the sword socket rotation is overridden.
- **Code:** none expected. `PlayerAnimation` and `PlayerMovement` are unchanged.
- **Docs:** `docs/assets.md`, `docs/ai-log.md`.
- **Build size and WebGL:** the new body mesh has about 327k vertices (57k before), and the FBX is 49 MB. This may hurt WebGL load time and frame rate.
