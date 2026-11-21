# Design

## Context

See `proposal.md` for motivation and `specs/player-visual/spec.md` for the behaviour contract.

Measured in the editor:

- `Player` is at `(0, 1.39, 0)` and owns `MeshFilter`/`MeshRenderer` (built-in `Capsule` mesh, `Lit` material), `CapsuleCollider`, `CharacterController` (height 2, radius 0.5, center 0) and `PlayerMovement`. `PlayerMovement` applies the solver result with `CharacterController.Move` on the same object.
- `Character.fbx` is a skinned mesh: `SkinnedMeshRenderer` `node_0.1660`, 56,687 vertices, 34 `mixamorig:*` bones. It imports as `Generic` with `NoAvatar`, scale 1, is 0.65 m tall in the idle pose, has a pivot near the feet (bounds bottom ≈ −0.08 m), and faces −Z.
- The FBX embeds a 1024×1024 albedo (`texture_pbr_20250901.001.jpg`) and a normal map, but Unity does not extract them, and the embedded `Material.002` (URP Lit, colour 0.906 grey) has no texture slots filled. `ModelImporter.ExtractTextures` produces both files; the normal map comes out with no file extension and imports as a `DefaultAsset` until renamed.
- `Great Sword Idle` (3.70 s) and `Great Sword Run` (0.60 s) are `Generic` clips with `mixamorig:*` paths that match the model's hierarchy. `AnimationClip.SampleAnimation` on the model reproduces the idle pose correctly, so path binding works without retargeting. Both clips have `loopTime = false` by default.
- The model has no thumb bones; the clips animate thumbs. Missing paths are simply not bound.

## Goals / Non-Goals

**Goals:**
- Swap the capsule for the textured, animated character without touching movement code or the controller's geometry.
- Make the model's size, ground contact, facing and animation state predictable and documented, so later work can rely on a 1.8 m character that idles and runs.

**Non-Goals:**
- Humanoid retargeting, attack/hit/death/jump states, or an animation state machine beyond idle/run.
- Foot-slide tuning, material polish beyond albedo + normal, LODs or texture compression.
- Turning the player into a prefab or restructuring the scene hierarchy.

## Decisions

### Keep the Generic rig; do not convert to Humanoid
The clips already bind by transform path (`mixamorig:Hips/...`) and were verified on the model. Converting the model and both animation files to Humanoid would add three avatar assets, retargeting risk and `.meta` churn for no benefit while every clip comes from the same Mixamo skeleton.
Alternative rejected: Humanoid retargeting for future Mixamo drops - a later animation change can convert then, and the clips would still be reusable.

### Extract textures into `Assets/Art/Textures/Character/` and author a material asset
`ModelImporter.ExtractTextures` is the supported way to pull embedded media out; the embedded material itself is read-only, so the material lives in `Assets/Art/Materials/PlayerCharacter.mat` (URP Lit, albedo into `_BaseMap`, normal into `_BumpMap`, normal-map keyword on) and is assigned to the `SkinnedMeshRenderer` as a prefab override.
The extracted normal map arrives without an extension (`texture_pbr_20250901_normal_001`), so it is renamed to `.png` and its importer set to `NormalMap` before use.
Alternative rejected: editing the FBX's embedded material - changes are lost on reimport.

### Enable loop time on the two clips in their importers
`loopTime` is off for both clips, so an Animator state would play them once and freeze. Setting `loopTime = true` through `ModelImporter.clipAnimations` keeps the clips as the single source of truth.
Alternative rejected: duplicating the clips as separate assets with looping enabled - extra assets that drift from the source.

### One AnimatorController with a 1D blend tree
`Assets/Art/Animators/Player.controller` has a `Speed` float parameter and one blend tree: `Speed` 0 → Idle, 1 → Run. A blend tree gives partial-stick speeds for free and avoids hand-written transition conditions.
Alternative rejected: two states with a threshold transition - fewer moving parts, but it snaps and needs a second parameter later for blending.

### Feed the animator from `CharacterController.velocity`, not from input
A thin `PlayerAnimation` component on `Player` reads the controller's last displacement in `LateUpdate` (after `PlayerMovement.Update`), takes the XZ magnitude, divides by the serialized `maxSpeed` and sets `Speed`. Actual displacement is the right signal: pushing into a wall or cancelling keys yields zero, so the character idles instead of running on the spot.
Alternative rejected: `PlayerMovement` exposing its solver state - works, but couples presentation to movement internals and duplicates a value the controller already publishes. Alternative rejected: reading the input action again - ignores collisions and cancellation.

### Normalise scale and offset from the measured idle pose
Target height 1.8 m for the 2 m controller, measured on the CPU-skinned vertices in the idle pose. `SkinnedMeshRenderer.bounds` is padded and overstates both height and foot position, so it is not used. The 0.65 m imported figure was a bounds reading; the real idle height at scale 1 is about 0.54 m, giving a scale of about 3.35. After scaling, the model is shifted so its soles sit at the controller bottom minus the controller's skin width (`local y = -1.08`), because a grounded `CharacterController` rests one skin width above the floor. No rotation is applied: the Mixamo clips already face +Z, and a 180 degree turn made both clips move backward. The small horizontal pivot offset is cancelled so the model stands centred in the capsule.

## Risks / Trade-offs

- **Foot sliding**: the 0.60 s run cycle was authored for a different stride, so at 6 m/s the feet may skate. → Accept for the slice; tune the state speed multiplier or max speed in a follow-up, not here.
- **Normal map size**: the extracted PNG is ~9.7 MB. → Import it capped at 2048 and note compression as a follow-up if the WebGL build budget complains.
- **Generic avatar**: with `NoAvatar` the Animator has no avatar. Generic clips bind by path, but if a future root-motion or retargeting need appears, set `avatarSetup = CreateFromThisModel` then. → If the Animator refuses to play, that is the first thing to change.
- **Skinned bounds are bind-pose**: the renderer's bounds may not cover every animated pose. → The character stays near the pivot, so culling is not expected; check in Play mode.
- **Hard-coded 3.35 scale** breaks if the FBX is re-imported at a different size. → Transform values are recorded in the ai-log; a model swap re-measures.

## Migration Plan

Scene changes are undoable (Ctrl+Z) and the scene can be restored from git. New assets (textures, material, controller) are additive. The animation importers' loop-time change is visible in git diff and can be reverted by reimporting the FBX.
