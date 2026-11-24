# Tasks

## 1. Import the packs (done by the user in the Unity editor)

- [x] 1.1 (User) In the Project window, create `Assets/Art/Thirdparty/AssetStore/`. Verify: the folder shows in the Project window and the console is clean
- [x] 1.2 (User) Open **Window → Package Manager**, switch the left-hand source to **My Assets**, search "orc assasin" (product 117169, spelled that way in the listing), click **Download**, then **Import**. In the import dialog, untick any `ProjectSettings/` entries and any `.cs` scripts (design D2). If the list shows packages, plugins or `.dll` files, stop and tell the assistant before importing. Verify: the import finishes and the console has no compile errors
- [x] 1.3 (User) Note the root folder the pack created (usually `Assets/<Publisher or pack name>/`), then **in the Project window** (not Explorer) drag it into `Art/Thirdparty/AssetStore/` and rename it `Orkassasin` (vendor spelling). Verify: `Art/Thirdparty/AssetStore/Orkassasin/` contains the pack, nothing is left at the old root, and the console is clean
- [x] 1.4 (User) Repeat 1.2 and 1.3 for "Orc Destroyer 2" (product 126970), renaming its root to `OrkDestroyer2` (vendor spelling). Verify as in 1.3
- [x] 1.5 (User) Tell the assistant the import is done, with the pack versions shown in Package Manager and anything you unticked. Verify: the assistant confirms both folders through MCP and that the console is clean

## 2. Inspect the packs and write the report

- [x] 2.1 Run read-only MCP queries over both vendor folders for the fields in design D6 (publisher, version, rig type and avatar, every clip with length, loop and content, mesh vertices, triangles, bones, skinned mesh and material counts, textures with source size and WebGL format, shaders, and extras such as cameras, lights, scripts, colliders and demo scenes). Verify: the query output covers every model, texture and material in both folders
- [x] 2.2 Preview each candidate clip (MCP `screenshot-isolated` or the user's editor preview) to confirm what it shows, and fill the state-to-clip mapping table for Idle, Move, Attack, Hit and Death per design D4, marking missing states and listing spare clips. Verify: every state for each orc has a clip name or "missing", each with the evidence
- [x] 2.3 Give the URP verdict per material (URP-ready, or Built-in and needing a D5 copy). Verify: every material in both packs appears in the table
- [x] 2.4 Compute the WebGL budget table against design D7 (vertices, triangles, skinned meshes, bones, estimated texture memory), marking each orc "within budget" or "over budget" with the measured figure, the limit and a suggested fix. Verify: both orcs have all five figures and a verdict
- [x] 2.5 Write all of the above to `openspec/changes/enemy-placeholder-assets/inspection.md`, with native heights measured from mesh bounds and the proposed target heights (D8). Verify: the file exists and has a section per orc covering every bullet of the user's request (rig, clips, poly counts, texture sizes, shaders/URP, budget)
- [x] 2.6 Add a `docs/assets.md` entry per pack (name and version, publisher, Asset Store link, license "Standard Unity Asset Store EULA" confirmed from the store page, path, tool "Unity Asset Store / Package Manager import"). Verify: both entries are present with no **TO CONFIRM** left, or any unconfirmed field is marked as such

## 3. Stop: questions for the user

- [x] 3.1 Send the user the report summary and ask the design's open questions: how to handle each missing clip, both orcs, one or none in `SampleScene`, approve or change the target heights, private repository or git-ignore the vendor folder (D9), and, only if over budget, accept, apply the import-setting fix, or swap. Verify: the user has answered each question
- [x] 3.2 Record the answers in `inspection.md` under "Decisions" and, if an answer changes a requirement (for example dropping a state), update the change's spec and design before continuing. Verify: `openspec validate enemy-placeholder-assets` passes

## 4. Import settings and materials

- [x] 4.1 Apply only the import-setting changes the spec allows and the user approved: model Scale Factor (if the unit is wrong), loop on Idle/Move clips and off on Attack/Hit/Death, and WebGL texture Max Size (only if approved in 3.1). Log each one in `inspection.md`. Verify: the clip importer shows the expected loop flags, and the console is clean after re-import
- [x] 4.2 For each Built-in material, create `Art/Materials/Enemies/<Orc>_<Part>.mat` on `Universal Render Pipeline/Lit` with the vendor textures (design D5). Skip this if all materials are URP-ready. Verify: a sphere or model preview in the Inspector shows the texture, not magenta or grey, and the vendor `.mat` files are unchanged in `git status`

## 5. Animator controllers

- [x] 5.1 Create `Art/Animators/Enemies/OrcAssassin.controller` and `OrcDestroyer.controller`, each with the states Idle (default), Move, Attack, Hit and Death, no transitions and no parameters, and each state's Motion set from the approved mapping (missing states left empty). Verify: the MCP query of each controller lists the five states, the default state and the clip per state, matching `inspection.md`

## 6. Prefabs

- [x] 6.1 Create `Prefabs/Enemies/OrcAssassin.prefab` and `OrcDestroyer.prefab` per design D3: root at scale 1 with one `CapsuleCollider`, and a `Model` child with the FBX, `Animator` (own controller, Apply Root Motion off) and the project materials from 4.2 where needed. Verify: the prefab has one collider, no rigidbody, no scripts and no cameras or lights (MCP query)
- [x] 6.2 Fit height, pivot and facing: scale `Model` to the approved height (unless fixed by Scale Factor), offset it so the feet sit at the root origin, and rotate it to face +Z. Verify: measured renderer bounds give the target height within 5 percent, `bounds.min.y` is within 0.02 m of 0 with the root at the origin, and a top-view screenshot shows the orc facing +Z
- [x] 6.3 Size the capsule to enclose the idle pose (bottom at the feet, at most about 0.25 m wider than the body on each side). Verify: front and side screenshots with the collider gizmo
- [x] 6.4 Check the prefabs in a temporary preview only (MCP `screenshot-isolated`, no scene save). Verify: each orc renders textured, idles in place in a loop, and the console is clean

## 7. Scene placement (only if the user asked for it in 3.1)

- [x] 7.1 Through MCP only, place both orc prefab instances in `SampleScene` where the `TrainingDummy` stands (user: replace the dummy; keep the dummy's position for the Assassin and put the Destroyer about 2 m to its side), then save the scene and check the console. Verify: the console is clean, and in Play mode each orc idles on the plane, textured, and the player's attacks pass through it with no damage or error. If the user chose "none", tick this with a note

## 8. Verification and log

- [x] 8.1 Run the full EditMode suite through MCP `tests-run`. Verify: the same pass count as before this change (no code changed, so no new tests)
- [x] 8.2 (User) Editor check: open each prefab in prefab mode and confirm the height next to the player, feet on the ground, facing, collider fit and textures. Preview each Animator state in the Animator window, and confirm the missing states listed in `inspection.md` are the only empty ones. Verify: the user confirms
- [x] 8.3 Append the task entry to `docs/ai-log.md` (what was done, what the user corrected, what was uncertain, including any assumptions about budget numbers or clip identity). Verify: the entry is present

## Workflow follow-up

- Sync `specs/enemy-visual/spec.md` into `openspec/specs/enemy-visual/` and archive the change once the user has confirmed 8.2.
- If D9 chose "public repository", the `.gitignore` rule and README note go in with the commit for this change.
