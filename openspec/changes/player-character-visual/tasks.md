# Tasks

## 1. Textures and material

- [x] 1.1 Extract the embedded textures to `game/Assets/Art/Textures/Character/`, rename the extensionless normal map to `.png` and set its importer to `NormalMap`; verify the albedo loads as a 1024×1024 `Texture2D` and the normal map loads as a `Texture2D` (not a `DefaultAsset`).
- [x] 1.2 Create `game/Assets/Art/Materials/PlayerCharacter.mat` (URP Lit, albedo into `_BaseMap`, normal into `_BumpMap`, normal keyword on) and assign it to the model's `SkinnedMeshRenderer`; verify an isolated screenshot shows the albedo texture instead of flat grey.

## 2. Animation

- [x] 2.1 Enable loop time on `Great Sword Idle` and `Great Sword Run` through their model importers; verify `AnimationUtility.GetAnimationClipSettings(...).loopTime` is `true` for both after reimport.
- [x] 2.2 Create `game/Assets/Art/Animators/Player.controller` with a `Speed` float parameter and a 1D blend tree (0 → Idle, 1 → Run); verify the Animator window shows both motions at the right thresholds and no console errors.
- [x] 2.3 Implement `PlayerAnimation` in `Game.Movement`: cache the `CharacterController` and `Animator` in `Awake`, read the controller's XZ velocity in `LateUpdate`, normalise by `maxSpeed` and set the `Speed` parameter; verify in Play mode that the character idles at rest and runs while moving.

## 3. Scene wiring

- [x] 3.1 Add `Character.fbx` to `SampleScene` as a `CharacterModel` child of `Player`, with no rotation (the clips already face +Z), scaled so its skinned-vertex height is 1.8 m, and offset so its soles sit at the controller bottom minus skin width (`local y = -1.08`); verify by CPU-skinning the vertices, not `SkinnedMeshRenderer.bounds`, which is padded.
- [x] 3.2 Add an `Animator` to `CharacterModel` and assign `Player.controller`; verify Play mode shows the idle clip without avatar or binding errors.
- [x] 3.3 Remove the capsule `MeshFilter`, `MeshRenderer` and `CapsuleCollider` from `Player`; verify exactly one collider (`CharacterController`) remains and no console error appears.
- [x] 3.4 Save `SampleScene` and run the console check; verify no new errors or warnings from the change.

## 4. Documentation

- [x] 4.1 Record the measured model size, pivot, facing, final transform values and texture/material setup in `docs/ai-log.md`; verify the entry names the asset paths and the verification steps used.
- [x] 4.2 Confirm `docs/assets.md` credits the model, textures and animations with source, license and tool; verify no new asset is missing from it.

## 5. Integration checks

- [x] 5.1 Play mode: press each movement key and confirm the character faces its movement direction, stays grounded, switches between idle and run, and returns to idle on release.
- [x] 5.2 Take an isolated screenshot from the isometric camera's angle and confirm the character reads correctly, with no capsule remnant, floating/sinking or frozen animation.
- [x] 5.3 Run the EditMode suite and confirm it still passes (no gameplay code changed).

## Workflow follow-up

- Review the proposal, spec delta, design and tasks with the developer before implementation.
- Archive the change after verification so the `player-visual` capability lands in `openspec/specs/`.
