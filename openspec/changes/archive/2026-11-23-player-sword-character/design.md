# Design

## Context

See `proposal.md` for the reasons behind this change and `specs/player-visual/spec.md` for the behaviour it must deliver.

**Current scene (measured via MCP).** `Player` sits at `(0, 1.39, 0)` and has a `CharacterController`, `PlayerMovement` and `PlayerAnimation`. Its child `CharacterModel` is an instance of `Character.fbx`:

- local position `(0, -1.0715, -0.023)`, uniform scale `3.3497`
- `Animator` with `Player.controller`, no avatar, root motion off

`PlayerAnimation` sets the `Speed` float from `CharacterController.velocity`. It finds the `Animator` anywhere in the children and knows nothing about the model.

**Model: `Character_retargeted_textured_sword.fbx`** (49 MB):

- **Import:** `Generic`, `NoAvatar`, scale 1, materials `InPrefab`.
- **Hierarchy:** the `SkinnedMeshRenderer` `Skinned_Mesh_0.001` is at the root, with 327,884 vertices, 66 bones and root bone `root`. The skeleton lives under `Null/Skinned_Mesh_0/root/pelvis/...`. `Null` has scale 100, so the export is in centimetres. The model is about 2 m tall in bind pose.
- **Sword:** a `MeshRenderer` named `Sword_opt` (4.6k vertices), rigidly parented under `.../hand_r/weapon_slot_r/`.
- **Extra objects:** 5 `Camera*` and 5 `Light*` objects.
- **Embedded animation:** every move appears three times (`Skinned_Mesh_0|X`, `Skinned_Mesh_0|Skinned_Mesh_0|X`, `...|X.001`), and each take also animates the cameras and lights.
- **Materials:** `Character_Mat.001` and `Sword_Mat.001` are URP Lit with empty texture slots.
- **Textures:** embedded `char_albedo.png`, `char_normal.png` and four `sword_*.png`. The same sword maps also sit in `Assets/Art/Textures/Props/`.

**Animations: `retargeted_animations.fbx`** (3.2 MB, currently in `Models/Characters/`):

- Skeleton only: 67 transforms and no renderers, with the top object `root`.
- 25 clips, one per move, all at 24 fps and not looping. `Sprint` is 0.79 s and `Idle_Sword` 2.04 s.
- Every clip binds 66 bone paths that start at `root/...`. Root and pelvis X/Z stay flat over each clip, so the clips are in place.
- The paths match **none** of the model's paths when the model root is the animated object, because the model's paths start at `Null/Skinned_Mesh_0/root/...`.
- Sampled on a preview-scene instance, with `Null/Skinned_Mesh_0` as the animated root, `Sprint` drives the hand correctly.

**Clipping (measured on that preview instance).** During `Sprint`, the nearest blade vertex comes within 0.06 m of the head bone's centre at the start and end of the cycle, so the blade is inside the head. Mid-cycle the gap is 0.13–0.23 m.

## Goals / Non-Goals

**Goals:**
- Swap the visual model without changing movement code, controller geometry or the `Speed` parameter contract.
- Make `retargeted_animations.fbx` the single animation source for upcoming combat features.

**Non-Goals:**
- Humanoid avatars or retargeting the old Mixamo clips.
- Any animator state beyond the idle/run blend tree.
- Editing animation curves to fix clipping.
- Mesh decimation, LODs or texture compression.
- Deleting `Character.fbx`, the Mixamo clips or the old material.

## Decisions

### Clips come from `retargeted_animations.fbx`, not the model FBX
That file has one clean take per move and no camera or light curves. The model FBX gets `importAnimation = false`, so its 69 duplicated takes disappear from clip pickers.

In the animations FBX importer, set `importCameras` and `importLights` to false and enable `loopTime` on `Idle_Sword` and `Sprint`. The file moves to `Assets/Art/Animations/retargeted_animations.fbx` with `AssetDatabase.MoveAsset`, which keeps its GUID.

Rejected alternatives:
- Using the model's own takes: three copies of each, and noisy camera and light curves.
- A separate Mesh2Motion run export: no longer needed.

### Put the `Animator` on `Null/Skinned_Mesh_0`
Generic clips bind by path relative to the `Animator`. With the `Animator` on `Null/Skinned_Mesh_0`, the clips' `root/...` paths resolve exactly, which the preview-scene sample confirmed. The `SkinnedMeshRenderer` at the model root follows its bone transforms wherever the `Animator` sits. `PlayerAnimation` uses `GetComponentInChildren<Animator>()` in `Awake`, so it still finds it.

The `Animator` is added as a component override on the model instance in the scene. The model root keeps no `Animator`.

Rejected alternatives:
- Rewriting the clips' paths into `.anim` copies: 25 duplicated assets that drift from the source.
- Re-exporting the model without `Null` and `Skinned_Mesh_0`: the textures would need fixing and the sword placing again.

### Importer: no cameras or lights on either FBX
Set `importCameras = false` and `importLights = false` on both files. This meets the "no stray cameras or lights" scenario and removes the dead curve targets.

### Fix clipping by rotating the sword socket, not by editing animation
The sword is rigid on `weapon_slot_r`, and the Mesh2Motion clips were authored without a sword. That means the grip angle is free to change. Override the local rotation, and if needed the position, of `weapon_slot_r` on the scene instance so the blade tilts away from the head and torso.

Tune it with the same preview-scene measurement used above. Sample `Idle_Sword` and `Sprint` at every frame, and take the minimum distance from blade vertices to the head bone and to the spine bones. The target is to keep the blade at least 0.15 m from the head-bone centre and at least 0.12 m from the `spine_03` centre. These thresholds are a stand-in for the head and torso surfaces and are confirmed visually.

The new rotation only affects idle and sprint now. Later attack changes check their own clips against it.

Rejected alternatives:
- Editing the clips' arm curves in Unity: fragile, and it diverges from the source FBX.
- An override animator layer with an arm mask: more machinery than one rotation.
- Fixing it in Blender: valid if the rotation alone can't clear both clips. That would fall back to the user.

### Materials as assets, textures from disk
- **Sword textures:** use the four maps in `Assets/Art/Textures/Props/`. Set `sword_normal` to `NormalMap` and import metallic and roughness as linear.
- **Body textures:** extract the embedded `char_albedo` and `char_normal` into `Assets/Art/Textures/Character/SwordCharacter/`.
- **Materials:** create `PlayerSwordCharacter.mat` and `Sword.mat` (URP Lit) under `Assets/Art/Materials/`. Remap them on the model importer so every instance uses them.
- **Smoothness:** URP Lit reads smoothness from the metallic map's alpha. Use a fixed smoothness slider for now. Baking `1 - roughness` into the metallic alpha is a follow-up.

### Replace the scene instance, keep `Player.controller` structure
Replace the `CharacterModel` child with the new FBX instance, under the same name and via MCP. The blend tree motions change: `Speed` 0 → `Idle_Sword`, 1 → `Sprint`. The parameters and `PlayerAnimation` are unchanged.

Scale and offset are measured again from CPU-baked vertices in the idle pose. Target a height of 1.8 m, with the soles at the controller bottom minus skin width, centred in XZ. Facing is checked by moving in four directions. If the model faces away from movement, rotate the child 180° on Y.

### No code changes
If a code change turns out to be needed, the design is wrong. Revisit it rather than patch around it.

## Risks / Trade-offs

- **[327k-vertex body, 49 MB FBX on WebGL]** Load time and skinning cost may suffer. → Note the Play-mode frame time in the ai-log. Decimation is its own change.
- **[Socket rotation can't clear both clips]** The sprint arm swing may still bring the blade to the head. → Report the measured gaps and the best rotation found, and fall back to adjusting the clip in Blender or Mesh2Motion (user).
- **[Distance thresholds are a proxy]** Bone-centre distances may miss a clip through the cheek or shoulder. → Confirm with side and gameplay-camera screenshots over a full cycle.
- **[Sprint speed vs 6 m/s max speed]** Feet may slide. → Accept for now; stride tuning is a follow-up.
- **[Socket override lives on the scene instance]** A second player instance would not get it. → Acceptable while the player is not a prefab. Note it for the prefab change.
- **[Smoothness from roughness]** The sword may look too shiny or too dull. → Tune the slider and note the value.

## Migration Plan

All asset changes are importer settings tracked in `.meta` files, or additive new assets. The asset move keeps its GUID. Everything can be reverted with git. The scene swap is undoable in the editor and recoverable from git. To restore the old player, re-instance `Character.fbx` and put back the old blend-tree motions.
