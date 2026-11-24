# Inspection report: Orc Assassin and Orc Destroyer 2

Measured with read-only editor queries through MCP on 2026-11-24. Nothing was changed in Unity. Figures marked **estimate** are calculated, not read from a built player.

## Packs

| | Orc Assassin | Orc Destroyer 2 |
|---|---|---|
| Asset Store name / product | "orc assasin" / 117169 | "Orc Destroyer 2" / 126970 |
| Publisher | Andryuha1981 | Andryuha1981 |
| Pack version | not exposed through MCP (**TO CONFIRM** in Package Manager) | same |
| Download size | 220.2 MB | 254.6 MB |
| Folder | `Art/Thirdparty/AssetStore/Orkassasin/` | `Art/Thirdparty/AssetStore/OrkDestroyer2/` |
| Base mesh | `Base mesh/Base mesh.fbx` | `Base mesh/base mesh main.fbx` |
| Vendor prefab | `prefab/OrkAssasin.prefab` | `Prefab/OrkDestroyer2.prefab` |
| Vendor controller | `New Animator Controller.controller` | `OrkDestroyer2 Animator Controller.controller` |

Both folders contain: no `.cs` scripts, no `.dll`, no packages. Both have a demo scene (`orkAssasin.unity`, `Ork Destroyer 2.unity`), a vendor prefab, a `Stand.obj` display plinth (2,354 vertices) and one `Standard_Two_Sided .shader` (Built-in). Orc Assassin also has `orkAssasinSettings.lighting`.

## Rig

| | Orc Assassin | Orc Destroyer 2 |
|---|---|---|
| Animation type | Generic | Generic |
| Avatar | created from each model (valid) | created from each model (valid) |
| Bones | 55 | 58 |
| Model files | 89 FBX/OBJ: base mesh + one FBX per clip | same layout |

Every clip FBX embeds a full copy of the mesh and its own avatar. Clips from these files should work on the base-mesh rig because the bone hierarchy matches (Generic), but this is checked in task 6.4, not yet confirmed visually.

## Clips and state mapping

All clips are one per FBX, and every clip currently has **loop off** (importer `loopTime = false`). Idle and Move need loop turned on in task 4.1.

The mapping below comes from the clip names and the vendor controller's own state names and lengths. **Not yet confirmed by previewing each clip** (task 2.2 stays open): the vendor controllers use the same names for the same states, but clip content has not been looked at.

### Orc Assassin

| State | Proposed clip | Length | Spares |
|---|---|---|---|
| Idle | `idle1` | 3.29 s | idle2–idle5 |
| Move | `run` | 0.83 s | `run2`, `run3` (0.54 s), `walk` (1.25 s), `walk3`, `sneakwalk`, `strafeleft/right`, `walkshield`, `backwalkshield` |
| Attack | `atack1` (4.96 s, long) | | 25 more: shortest are `atack16` 0.83 s, `atack17` 1.10 s, `atack18` 1.04 s, `atack13` 1.21 s. **Needs your pick** |
| Hit | `gethit` | 0.71 s | none |
| Death | `death1` | 1.63 s | `death2` 3.50 s, `death3` 3.92 s, `death4` 2.92 s |

Also in the pack: `dodge` 0.71 s, `jump` 2.37 s. In the vendor controller, states `atack9` and `death1` have **no clip assigned** (broken reference), but the clip files themselves exist and import.

### Orc Destroyer 2

| State | Proposed clip | Length | Spares |
|---|---|---|---|
| Idle | `idle1` (7.04 s, long) | | `idle4` 4.96 s, idle2/3/5 |
| Move | `run1` | 0.58 s | `run2` 0.54 s, `run3` 0.83 s, `walk1` 1.38 s, `walk2` 0.67 s, `walk3`, `sneakwalk`, `strafeleft/right` |
| Attack | `atack2` (1.21 s, shortest) | | 11 more: `atack4` 1.38 s, `atack11` 1.42 s, `atack5` 1.75 s, `atack1` 2.38 s. **Needs your pick** |
| Hit | `gethit` | 1.79 s | none |
| Death | `death1` | 1.63 s | `death2` 2.88 s, `death3` 3.71 s, `death4` 3.00 s |

Also: `rage` 3.29 s, `rage2` 5.29 s (candidates for the Elite's telegraph), `dodge` 0.71 s, `jump` 2.08 s.

**No state is missing for either orc.**

## Meshes

| | Orc Assassin | Orc Destroyer 2 |
|---|---|---|
| Vertices | 13,651 | 17,253 |
| Triangles | 21,115 | 26,296 |
| Skinned mesh renderers | 19 | 20 |
| Materials (submeshes) | 19 | 20 |
| Bones | 55 | 58 |
| Native height (bounds, bind pose) | 1.87 m, feet at y = 0.00 | 2.05 m, feet at y = -0.01 |
| Native unit | metres (Scale Factor 1, unit looks right) | metres |
| Cameras / lights / colliders / scripts in the base-mesh FBX | none | **1 camera `persp1` (with URP camera data)**, no lights, colliders or scripts |

The Destroyer camera would be added by every prefab instance of that FBX and breaks the spec's "no stray cameras" rule. Fix options (needs your pick, see questions): build the prefab from one of the Destroyer's clip FBXs instead (same mesh, no camera), or deactivate the `persp1` child in the prefab.

## Textures

| | Orc Assassin | Orc Destroyer 2 |
|---|---|---|
| Textures | 41 (4 at 4096², 37 at 2048²) | 41 (3 at 4096², 38 at 2048²) |
| Types | albedo, normal, metallic, occlusion per part; head also emission | albedo, normal, metallic, occlusion per part |
| WebGL override | none (importer default, `AutomaticCompressed`, max = source size) | same |
| Estimated memory at WebGL defaults | about 295 MB (**estimate**: 1 byte per pixel, DXT5/BC3, × 1.33 for mips) | about 279 MB (**estimate**) |

Both are far over the 8 MB limit. Counting only albedo + normal (the two the spec requires) is still about 150 MB each.

## Shaders and URP

The project renders in URP. Vendor materials come in three groups:

| Group | Orc Assassin | Orc Destroyer 2 | URP verdict |
|---|---|---|---|
| Vendor prefab materials (`Material/`, `Materials/`) | 12 `.mat`: 6 `Standard`, 6 `Standard Double Sided` | 11 `.mat`: 3 `Standard`, 8 `Standard Double Sided` | **Built-in, needs a D5 URP Lit copy** (the `Standard_Two_Sided` shader is Built-in too; double-sided parts need Cull Off) |
| Base-mesh FBX materials | 10 `.mat` on `Universal Render Pipeline/Lit` | 10 embedded on `Universal Render Pipeline/Lit` | shader is URP, but **no albedo or normal texture assigned** (Destroyer: only Helm and Weapon have albedo), so they render flat and need textures |
| Animation-folder `.mat` (Assassin) | 10 on `Universal Render Pipeline/Lit` | n/a | not used by the vendor prefab |

Net: the vendor prefabs show textures only in the Built-in pipeline, so both orcs need project-owned URP Lit materials with the pack's textures (task 4.2). 200 material objects are visible in the folders in total (most are embedded in the 87 clip FBXs and unused by the orc rigs). The per-material list for the two base meshes is in the groups above; the full dump can be re-run on request.

## WebGL budget (design D7)

| Figure | Limit | Orc Assassin | Orc Destroyer 2 |
|---|---|---|---|
| Vertices | 15,000 | 13,651 within | **17,253 over** |
| Triangles | 10,000 | **21,115 over** | **26,296 over** |
| Skinned meshes | 2 | **19 over** | **20 over** |
| Bones | 75 | 55 within | 58 within |
| Texture memory (**estimate**) | 8 MB | **about 295 MB over** | **about 279 MB over** |
| Verdict | | **over budget** | **over budget** |

Suggested fixes:
- **Textures:** import-setting change (allowed by the spec). WebGL Max Size 512 on albedo and normal, and leave metallic and occlusion unused, gives about 7 MB per orc (estimate).
- **Skinned meshes (19 and 20):** merge into one or two meshes (a separate decision, not an import setting). Without it each orc costs about 20 draw calls and 20 skinned meshes per frame, which is the most serious problem for 6 to 8 enemies in WebGL.
- **Triangles and vertices:** decimate to 10,000 triangles (a separate decision, outside this change).
- Budget numbers are planning assumptions (D7), not measured limits.

## Target heights (design D8)

| | Native | Proposed target | Needed scale |
|---|---|---|---|
| Orc Assassin | 1.87 m | 1.9 m | 1.00 (native is within 2 percent) |
| Orc Destroyer 2 | 2.05 m | 2.4 m (D8 default) | 1.17 on the `Model` child |

Heights are measured from bind-pose renderer bounds and may differ by a few percent in the animated pose. Facing (+Z or not) is not measured yet; it is checked in task 6.2.

## Other findings

- The console already shows 5 errors that are **not from this change**: two `PlayerCombat` combo config errors (the Attack1/Attack2 chain window is longer than the attack duration), a compile error in `Assets/Scripts/Combat/PlayerHitDetector.cs(68,33)` (`OverlapBox` called with 6 arguments, CS1501), and two test-fixture messages (`NoHealthHurtbox`, `NoCombatDetector`). The CS1501 error means the scripts assembly may not be compiling right now. This needs a look before section 8's test run.
- Vendor demo scenes stay in the folder. They have no scripts.

## Decisions

Answers from the user after the report:

1. **Attack clips:** use shorter clips for now, and keep attacks configurable (a different clip, and later combo-like attacks). Chosen: Assassin `atack17` (1.10 s), Destroyer `atack2` (1.21 s). The Attack state's clip is a plain Motion, and the other attack clips stay in the packs as the pool for later (design D4).
2. **Destroyer camera:** the camera in the Destroyer FBX is a modelling-tool leftover, not a game camera. The player only sees the scene through the isometric camera. The prefab sets `persp1` inactive, so there is no extra camera.
3. **Scene:** both orcs go into `SampleScene` in place of the `TrainingDummy`.
4. **Heights:** Assassin 1.7 m, Destroyer 1.9 m (scale about 0.91 and 0.93 on the `Model` child). To be revisited after comparing them to the player.
5. **Repository:** public. The vendor folder `Art/Thirdparty/` is git-ignored and the README tells cloners to import the packs (design D9, option b).
6. **Over budget:** accepted for now. No texture max size change. The models may be replaced later.

Note on the console errors listed under "Other findings": the log of the earlier hit-detection change says `OverlapBox` was already replaced with `OverlapBoxNonAlloc` and the suite passed 132 of 132, so the CS1501 message is probably a stale console entry. It is confirmed or not in task 8.1.

### Import-setting changes

Changed on vendor `.meta` files (a re-import of the pack overwrites them, so this is the re-apply list). Loop was turned on for the clip's `loopTime`; all other clips keep loop off:

| File | Change |
|---|---|
| `Orkassasin/Animation/orkassasin@idle1.fbx` | clip `idle1`: loop on |
| `Orkassasin/Animation/orkassasin@run.fbx` | clip `run`: loop on |
| `OrkDestroyer2/Animation/Ork_destroyer2@idle1.fbx` | clip `idle1`: loop on |
| `OrkDestroyer2/Animation/Ork_destroyer2@run1.fbx` | clip `run1`: loop on |

No Scale Factor change (both models are in metres) and no texture Max Size change (budget accepted).

## What was built

- **Materials:** 21 URP Lit materials in `Art/Materials/Enemies/` (11 `OrcAssassin_*` and 10 `OrcDestroyer_*`), copied from the vendor prefab's material setup: albedo, normal, metallic and occlusion maps, double-sided parts with Cull Off. Vendor `.mat` files are untouched.
- **Controllers:** `Art/Animators/Enemies/OrcAssassin.controller` and `OrcDestroyer.controller`. Five states, Idle default, no transitions, no parameters. Clips: Assassin Idle `idle1`, Move `run`, Attack `atack17`, Hit `gethit`, Death `death1`. Destroyer Idle `idle1`, Move `run1`, Attack `atack2`, Hit `gethit`, Death `death1`.
- **Prefabs:** `Prefabs/Enemies/OrcAssassin.prefab` and `OrcDestroyer.prefab`. Root at scale 1 with one `CapsuleCollider`, and a `Model` child (the base-mesh FBX with its Animator, root motion off, URP materials). Model scale 0.912 (Assassin, height 1.70 m) and 0.928 (Destroyer, height 1.90 m), feet at y = 0 (measured bind-pose bounds).
- **Facing:** the left toe bone sits +0.15 m ahead of the left foot bone in root space for both orcs, so both face +Z.
- **Collider:** Assassin capsule radius 0.40, height 1.70. Destroyer radius 0.50, height 1.75. Measured idle pose: Assassin body about x -0.37 to 0.56, up to 1.73 m tall. Destroyer about x -0.34 to 0.46, **1.62 m tall in idle** (it stoops, so its idle height is 15 percent under the 1.90 m bind-pose height, and the capsule is 1.75 m tall to match the idle rather than the T-pose). Both include the weapon reaching forward in idle, which the capsule does not cover.
- **Scene:** `SampleScene` now has `OrcAssassin` at (0, 0, 2.5) and `OrcDestroyer` at (2, 0, 2.5), both rotated 180 degrees to face the player. The `TrainingDummy` was removed at your request, so **there is no damageable target in the scene** now.
- **Destroyer camera:** the prefab keeps `persp1` but it is inactive (its URP camera-data component is the only script component in the prefab, and it cannot be removed from an FBX instance). `Camera.allCamerasCount` in Play mode is 1.
- **Unity warning (vendor):** "Identifier uniqueness violation: Weapons_3_1 (Mesh)" is logged when the Destroyer FBX files import (duplicate mesh names inside the vendor files). It is harmless and not fixable without editing the vendor files.

## After the editor check

You tried other sizes in `SampleScene` and said everything looked in place. The scene instances now have `Model` scale 1.05 (Assassin, about 1.96 m in the bind pose) and 1.2 (Destroyer, about 2.46 m), as overrides on the instances. The prefabs still hold the approved 0.912 and 0.928 (1.7 m and 1.9 m), so the sizes in the scene and the prefabs differ. The heights are to be settled by comparing them next to the player, as agreed in D8.

Task 6.1: you accepted the inactive `persp1` camera and its URP camera-data component on the Destroyer prefab, so "no scripts and no cameras" is met in effect (nothing active) but not literally.
