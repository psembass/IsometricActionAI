# Tasks

## 1. Import settings and materials

- [x] 1.1 On `Character_retargeted_textured_sword.fbx`, turn off animation, camera and light import. Verify the model prefab has no `Camera*` or `Light*` objects and no animation clips.
- [x] 1.2 Move `retargeted_animations.fbx` to `Assets/Art/Animations/` with `AssetDatabase.MoveAsset`, turn off camera and light import, and set loop time on `Idle_Sword` and `Sprint`. Verify the GUID is unchanged, the 25 clips are listed, and both clips show as looping.
- [x] 1.3 Import the sword textures in `Assets/Art/Textures/Props/`: `sword_normal` as a normal map, metallic and roughness as linear. Verify each has a `.meta` and the normal map shows no "fix now" warning.
- [x] 1.4 Extract `char_albedo` and `char_normal` into `Assets/Art/Textures/Character/SwordCharacter/` and set `char_normal` as a normal map. Verify both import as textures.
- [x] 1.5 Create `Assets/Art/Materials/PlayerSwordCharacter.mat` (albedo and normal) and `Sword.mat` (albedo, normal, metallic, tuned smoothness), both URP Lit, and remap them on the model importer. Verify the model preview shows a textured body and a metallic sword.
- [x] 1.6 Add the new model, `retargeted_animations.fbx` (Mesh2Motion) and the sword textures to `docs/assets.md`, with source, license and tool for each. Verify the entries are present.

## 2. Animator

- [x] 2.1 In `Player.controller`, set the blend tree motions to `Idle_Sword` at `Speed` 0 and `Sprint` at `Speed` 1, with the `Speed` parameter unchanged. Verify in the Animator window that both motions are assigned and none are missing.

## 3. Scene swap (MCP only)

- [x] 3.1 Replace `Player/CharacterModel` with an instance of the sword FBX under the same name. Add an `Animator` with `Player.controller` and root motion off on its `Null/Skinned_Mesh_0` child, and leave none on the model root. Check the console. Verify there is one model child, no capsule renderer, only the `CharacterController` collider, and one `Animator` under `Player`.
- [x] 3.2 Measure the idle-pose height from baked vertices, set a uniform scale for 1.8 m, and offset the model so its soles sit at the controller bottom minus skin width, centred in XZ. Check the console. Verify the height is 1.8 m ± 0.02 and the lowest point is within 0.02 m of the ground in Play mode.
- [x] 3.3 In Play mode, move in all four directions. Apply a 180° Y rotation to the model child only if the character faces away from movement. Check the console. Verify the face points along the movement direction.

## 4. Sword clipping

- [x] 4.1 Write a read-only editor snippet that samples `Idle_Sword` and `Sprint` at every frame on a preview-scene instance and reports the minimum blade-vertex distance to the `head` and `spine_03` bone centres. Verify it reproduces the baseline (about 0.06 m to the head during `Sprint`).
- [x] 4.2 Override the local rotation, and if needed the position, of `weapon_slot_r` on the scene instance until both clips keep at least 0.15 m to `head` and 0.12 m to `spine_03`, with the grip still in the hand. Check the console. Verify by rerunning the snippet with the new socket values, and with side and gameplay-camera screenshots over a full sprint and idle cycle. If no rotation clears both clips, stop and report the best values and measured gaps.

## 5. Integration check

- [x] 5.1 Verify in Play mode every scenario in `specs/player-visual/spec.md`: textured body and sword, sword in the right hand without clipping, idle↔sprint switching and looping past clip length, no extra cameras or lights. Note the frame time with the new mesh. Run the EditMode tests and confirm they still pass.
- [x] 5.2 Append an entry to `docs/ai-log.md` covering the measured scale, offset, socket rotation, clearance numbers, smoothness value, frame-time observation and the user's corrections. Verify the entry exists.

## Workflow follow-up

- After review, archive the change with the `openspec-archive-change` skill so `player-visual` is updated.
- Later changes: attack/combo, dodge, jump and death states on the new rig; body mesh decimation for WebGL; turning the player into a prefab (carries the socket override).
