# Proposal

## Why

The player is still a built-in Unity capsule, so the vertical slice shows no character even though the project now contains a rigged, textured knight in `game/Assets/Art/Models/Characters/Character.fbx` plus Idle and Run clips. Movement, camera framing and readability of the arena all depend on seeing an actual character of a known height, and a character that slides around without animation looks broken.

## What Changes

- Show the rigged character model as the player: the model becomes a child of the `Player` object that owns the `CharacterController` and `PlayerMovement`, so movement code and collider behaviour stay unchanged.
- Remove the capsule's visible `MeshFilter` and `MeshRenderer`, and remove the redundant `CapsuleCollider` that duplicated the `CharacterController`. The `CharacterController` remains the only physics shape.
- Extract the PBR textures embedded in the model (albedo + normal), import the normal map correctly, and give the character a material asset so it is no longer a grey mannequin.
- Play the existing `Great Sword Idle` and `Great Sword Run` clips through an `Animator`: idle while standing, run while moving, blended by horizontal speed. A thin component feeds the speed from the `CharacterController`; the animation clips keep their own timing.
- Normalise the model: it imports small at scale 1 (about 0.54 m tall in the idle pose). Scale it to 1.8 m and place its soles at the bottom of the 2 m controller, one skin width above the floor. No rotation is needed because the animation clips already face the movement direction.
- Mark both clips as looping in their import settings.

Out of scope: attack, hit, death or jump animations; an animation state machine beyond idle/run; foot-sliding tuning; prefabbing the player; camera work.

## Capabilities

### New Capabilities
- `player-visual`: how the player character is represented in the scene - model, material, size, ground alignment, facing, and the idle/run animation driven by movement.

### Modified Capabilities
None. `player-movement` behaviour (speed, stopping, turning) does not change; the visual and animation requirements are separate.

## Impact

- **Scene**: `game/Assets/Scenes/SampleScene.unity` - `Player` gains a `CharacterModel` child with an `Animator`; its capsule mesh components and `CapsuleCollider` are removed. Edited through the Unity MCP tools, not by editing YAML.
- **New assets**: extracted textures under `game/Assets/Art/Textures/Character/`, a material in `game/Assets/Art/Materials/`, and an animator controller in `game/Assets/Art/Animators/`.
- **Import settings**: loop time enabled on the two animation FBX clips; normal-map texture type on the extracted normal map. Existing `.meta` files change for the animation FBXs.
- **New code**: a thin `PlayerAnimation` component that reads `CharacterController.velocity` in `LateUpdate` and sets one animator float. No gameplay logic moves into it.
- **Assets reused**: `Character.fbx` and the two animation FBXs, all already credited in `docs/assets.md`. No new packages or dependencies.
- **Not affected**: input, movement solver, EditMode tests, WebGL build. One extra skinned mesh (~57k vertices) and two clips is well within a WebGL slice budget.
