# Design

## Context

See proposal.md (Why) for motivation, and `specs/enemy-visual/spec.md` for the requirements.

Current state that shapes the approach:

- The project uses URP 17.2 (`Settings/PC_RPAsset`, `Mobile_RPAsset`) and targets WebGL.
- The player is a 1.8 m model on a 2 m `CharacterController` (radius 0.5), faces +Z, and its animator sits on a model child under the root (`player-visual`). The enemies follow the same layout.
- `Prefabs/Enemies/` and `Art/Animators/` exist but are empty, apart from `Player.controller`. The `Art/Thirdparty/AssetStore/` folder was created by the user during import (see D1).
- Both packs are owned in the user's Asset Store library and not yet downloaded: "orc assasin" (product 117169, spelled that way in the listing) and "Orc Destroyer 2" (product 126970). Publisher, version, rig, clips, shaders and sizes are **unknown until import**. No decision below assumes them.
- `hit-detection` only damages colliders that have a `Hurtbox`, so a plain capsule on an orc is inert.
- The Asset Store import dialog places files where the pack puts them (usually `Assets/<PublisherOrPack>/`). It does not let the user choose a destination.

## Goals / Non-Goals

**Goals:**
- Import with no side effects on project settings, code or the scene.
- Report facts measured from the imported assets, not guessed from store pages.
- Build prefabs and controllers that the later AI and stagger changes can extend without restructuring.

**Non-Goals:**
- Animator transitions and parameters. They encode gameplay rules (when a hit interrupts an attack, what drives Move), so they belong to the enemy AI change.
- Retargeting, decimating or re-texturing the orcs. If one is over budget, this change flags it and suggests a fix. Applying a fix is a follow-up the user decides on, apart from import-setting fixes such as texture max size.
- Any committed editor tooling. The inspection uses one-off read-only MCP scripts.

## Decisions

### D1. Folder layout: vendor under `Art/Thirdparty/AssetStore/`, project work in the usual folders

```
game/Assets/
  Art/
    Thirdparty/
      AssetStore/
        Orkassasin/         ← pack root, moved here as-is (vendor spelling)
        OrkDestroyer2/      ← pack root, moved here as-is (vendor spelling)
    Animators/Enemies/      OrcAssassin.controller, OrcDestroyer.controller
    Materials/Enemies/      only if URP conversion is needed (D5)
  Prefabs/
    Enemies/                OrcAssassin.prefab, OrcDestroyer.prefab
```

Why: the vendor content stays in one subtree that can be swapped, re-imported or git-ignored with one rule (D9). Project assets stay where `design-doc.md` says they go.
Alternatives: leave the packs at their default root (scatters vendor folders at `Assets/` level, mixed with the project's own); put the vendor folder at `Assets/Thirdparty/` (also fine, but `Art/` keeps all art together and matches the requested "under `game/Assets/Art`").

The move is done in the Unity Project window, never in Explorer, so the `.meta` GUIDs move with the files and references survive.

### D2. Importing: the user does it, with exclusions

The user downloads and imports in Package Manager → My Assets (steps in tasks.md). In the import dialog they untick:
- any `ProjectSettings/` entries (old "complete project" packs can overwrite the URP, Input System and tag settings),
- any `.cs` scripts (no third-party code without asking, and old scripts may not compile on Unity 6),
- demo scenes, only if they also contain scripts. Otherwise they may stay as reference.

If the list shows anything else unusual (packages, plugins, `.dll` files), the user stops and reports it before importing.

### D3. Prefab structure: thin root plus model child

```
OrcAssassin (root, scale 1, CapsuleCollider)
└── Model (FBX instance, Animator, controller, root motion off)
```

This is the same split as the player: the root is what later movement and AI move and rotate, and the model child carries visuals and rig. Height fixes, in order of preference:
1. If the FBX is in the wrong unit (for example centimetres), fix the model import **Scale Factor**, recorded as an import-setting change.
2. Otherwise set a uniform `localScale` on `Model`.

The Destroyer's base-mesh FBX contains an unused camera (`persp1`, exported from the modelling tool, not a game camera). The gameplay camera is the scene's own isometric camera. The prefab keeps the FBX rig and sets `persp1` inactive so no second camera exists.

Forward fixes, if the model faces −Z or ±X, are a Y rotation on `Model`. The pivot is checked with the model's bounds. If the feet are not at the model origin, `Model` is offset in Y. The root is never scaled or offset.
Alternative: a prefab variant of the FBX model prefab. Rejected because the collider and later components would sit on the rigged object itself, and scale fixes would scale the collider too.

### D4. Animator controller: states and clips, no transitions

Each orc gets `Art/Animators/Enemies/<Orc>.controller` with one layer and the states `Idle` (default), `Move`, `Attack`, `Hit` and `Death`. Each state's Motion is a clip from that orc's own FBX/anim files, matched by inspecting the clip, not just its name.

- **Move:** uses run if the pack has one, otherwise walk. The other one is listed in the report as a spare.
- **Attack:** uses the pack's main single attack. Extra attacks (for example a heavy or combo attack) are listed as spares for the Elite's heavy attack later.
- **Missing clip:** the state keeps an empty Motion and is listed as missing. No placeholder clip is generated.
- **Configurable attacks (decided after inspection):** the Attack clip is only the state's Motion, so swapping it is one drag in the Animator window. No clip name is used from code. Combo-like enemy attacks are added later by the enemy AI change as extra states (for example `Attack2`) or an attack config; the spare clips in `inspection.md` are the pool for that.
- **Loop:** Idle and Move clips loop; Attack, Hit and Death clips do not. This is set on the clip import settings (allowed by the spec, and logged).

Why no transitions or parameters yet: see Non-Goals. A controller with only states is enough to preview each clip and lets the AI change add `Speed` and triggers without undoing guesses.
Alternative: an override controller on a shared enemy base controller. That is better once there are several enemies with identical graphs, but premature before the AI change defines the graph. It can be introduced then, and this change's clip mapping table feeds it directly.

### D5. Materials: keep vendor materials if URP-compatible, else project-owned URP Lit copies

The inspection records each material's shader. If it is a URP shader (`Universal Render Pipeline/*` or a URP Shader Graph), the prefab uses it unchanged. If it is Built-in (`Standard`, `Legacy Shaders/*`, a custom Built-in shader), create `Art/Materials/Enemies/<Orc>_<Part>.mat` with `Universal Render Pipeline/Lit`, wire in the vendor textures (albedo, normal, metallic/smoothness or occlusion where present), and assign it on the prefab's renderer.
Alternative: Unity's Render Pipeline Converter. Rejected because it rewrites the vendor materials in place, which breaks D1 and the spec.

### D6. Inspection: read-only MCP scripts, report in the change folder

After import, the assistant runs read-only editor queries through MCP (`script-execute`) and writes `openspec/changes/enemy-placeholder-assets/inspection.md`. Per orc it records:

| Field | How it is measured |
|---|---|
| Publisher, pack version | Package Manager entry / pack folder contents |
| Rig type | `ModelImporter.animationType` (Humanoid, Generic, Legacy) and avatar validity |
| Clips | `ModelImporter.clipAnimations` / default clips and any `.anim` files: name, length, loop flag, and what it shows |
| Meshes | per `SkinnedMeshRenderer`/`MeshFilter`: `Mesh.vertexCount`, triangle count, bone count, submesh/material count |
| Textures | per texture: source size, WebGL import max size and format, estimated WebGL memory |
| Shaders | per material: shader name and Built-in/URP verdict |
| Extras | cameras, lights, scripts, colliders or demo scenes in the pack |

Texture memory estimate: `width × height × bytes per pixel × 1.33` (mipmaps), using the WebGL platform format (for example DXT1/BC1 0.5, DXT5/BC7 1, ASTC 6×6 about 0.89, RGBA32 4 bytes per pixel). The report states that this is an estimate, not a built-player measurement.

### D7. WebGL per-enemy budget

Limits per enemy: **15,000 vertices, 10,000 triangles, 2 skinned meshes, 75 bones, 8 MB textures at WebGL settings**, mirrored in the spec.
Reasoning: the arena may show about 6 to 8 enemies plus the player at once. 8 × 15k is about 120k skinned vertices and 8 × 8 MB is about 64 MB of textures, which mid-range laptop browsers handle under WebGL 2. These are planning numbers, not measured limits. A WebGL test build (scope.md risk list) can tighten them.
A first fix for texture overruns is an import-setting change (WebGL Max Size 1024, or 512 for small parts). Mesh overruns are only flagged, because decimating is a separate decision.

### D8. Target heights (proposed, confirmed after inspection)

Player: 1.8 m. **Approved by the user after inspection: Orc Assassin 1.7 m, Orc Destroyer 1.9 m**, to be revisited after comparing them next to the player in the scene. (The original proposal was 1.9 m and 2.4 m.) If a pack's native size in metres is already plausible, the native size is kept. The approved figure is written in the report and used by the spec's height scenario.

### D9. Third-party files and a public repository (decided after inspection)

The Asset Store EULA allows these assets in a shipped game but not redistribution of the source files. Because of D1 the choice is one line either way:
- (a) the repository stays private: commit everything;
- (b) the repository goes public: add `/game/Assets/Art/Thirdparty/AssetStore/` to `.gitignore` and note in the README that cloners must import the packs. Prefabs and controllers then show missing references until they do.

**Decided: (b).** The repository will be public, so the vendor folder is git-ignored and a README note tells cloners to import the packs.

## Risks / Trade-offs

- [Packs may be old and made for the Built-in pipeline] → D5 converts to URP Lit copies. Custom vendor shaders may lose effects (rim light, emission), which is acceptable for placeholders and noted in the report.
- [Rig may be Legacy animation type or have a broken avatar] → reported as found. Switching Legacy to Generic is an import-setting change the assistant proposes in the report, not one it makes unasked.
- [Pack may include ProjectSettings or scripts] → excluded at import (D2). If something slipped in, the console check after import catches compile errors. The user then removes the files, since the assistant does not delete files.
- [Moving folders breaks hard-coded paths in vendor demo scripts] → scripts are excluded. Demo scenes keep working because references are by GUID.
- [Clip names may be misleading (for example "attack2" is really a hit reaction)] → D4 matches by previewing the clip, and the report lists the evidence.
- [Budget numbers are assumptions] → they are explicit in D7 and the spec, so changing them is a one-line spec edit.
- [Import-setting changes modify vendor `.meta` files] → allowed only for scale, loop and WebGL texture size, each logged. A re-import of the pack overwrites them, so the report doubles as the re-apply list.

## Migration Plan

Additive only: new folders, assets and docs. There is no scene change unless the user asks.
Rollback: the user removes `Art/Thirdparty/AssetStore/`, `Art/Animators/Enemies/`, `Art/Materials/Enemies/` and the two prefabs from the Project window (the assistant does not delete files), and reverts the doc entries.

## Open Questions

These are put to the user after the inspection (tasks, section 3). They do not change the approach or the task breakdown:
- For each missing clip: leave the state empty for now, look for a clip later (for example from Mixamo for a Humanoid rig, which needs a package/asset decision), or drop that state for that orc.
- Both orcs in `SampleScene` now, one, or none (prefabs only).
- Approve or change the target heights in D8.
- D9: private repository, or git-ignore the vendor folder.
- Only if a pack is over budget: accept it for now, apply the suggested import-setting fix, or swap the asset.
