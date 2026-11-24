# Proposal

## Why

Milestone M6 (Grunt, Ranged) and M7 (Elite) need enemy bodies to build AI, telegraphs and stagger against. The only target today is the capsule `TrainingDummy`. Two free Asset Store orcs, "Orc Assassin" and "Orc Destroyer 2", are already in the user's Asset Store library (product ids 117169 and 126970, listed as "orc assasin" and "Orc Destroyer 2", neither downloaded yet). Bringing them in now as placeholders lets the later enemy changes start from ready prefabs and animator controllers, and shows early whether they fit the WebGL budget.

## What Changes

- The user imports both packs through the Package Manager (My Assets), following written steps. The vendor content then sits under its own third-party folder, apart from the project's own art.
- After import, each pack is inspected and the results are written to an inspection report: rig type, the animation clips that exist (idle, walk/run, attack, hit, death), vertex and triangle counts, texture sizes, and shaders/render pipeline with a URP compatibility verdict.
- **Stop point:** the report goes to the user with the open questions (how to handle missing clips, one or both orcs in the scene, target heights, and keeping vendor files out of a public repository). Nothing past the report is built until the user answers.
- One Animator controller per orc, owned by the project, with the states later enemy work needs (Idle, Move, Attack, Hit, Death). The pack's real clip names are mapped onto those states. A state with no matching clip is left empty and reported. No replacement clips are made up.
- If a pack's materials are not URP-compatible, URP Lit materials owned by the project are made from the pack's textures. Vendor files are not edited.
- One prefab per orc in `Prefabs/Enemies/`: metre scale consistent with the player, pivot at the feet, facing +Z, one capsule collider. No gameplay components.
- A WebGL budget check per orc (vertices, triangles, skinned meshes, bones, texture memory at WebGL import settings), with a note if either orc is over budget.
- A `docs/assets.md` entry per pack: source, publisher, license, tool used.

Out of scope: health, hurtboxes, AI, attacks, damage, NavMesh, and any enemy scripts. Placing orcs in `SampleScene` happens only if the user asks for it after the inspection.

## Capabilities

### New Capabilities
- `enemy-visual`: how enemy characters are represented: where third-party enemy art lives, their prefab scale, pivot, facing and collider, their animator states and clip mapping, URP-compatible materials, and the WebGL budget they must fit. It is the enemy counterpart of `player-visual`.

### Modified Capabilities
- None. `player-visual` and `hit-detection` are unchanged. The new collider has no hurtbox, so `hit-detection` ignores it.

## Impact

- **New vendor content:** `game/Assets/Art/Thirdparty/AssetStore/<pack>/`, imported as-is.
- **New project assets:** `game/Assets/Art/Animators/Enemies/*.controller`, `game/Assets/Art/Materials/Enemies/*.mat` (only if conversion is needed), `game/Assets/Prefabs/Enemies/*.prefab`.
- **Docs:** `docs/assets.md`, `docs/ai-log.md`, and an inspection report in this change folder.
- **Code:** none. The only editor scripting is read-only inspection run through MCP, not committed.
- **Packages:** none added. URP 17.2 is already installed.
- **Repository / licensing:** files from the Asset Store must not be redistributed. If the repository goes public, the third-party folder probably needs to be git-ignored. This is an open question for the user.
- **Scene:** `SampleScene` changes only if the user asks for orcs in the scene, and only through MCP.
