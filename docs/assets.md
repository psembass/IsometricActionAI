## Main character
Concept art - Gemini, Free Plan
3D Model - Hunyuan 3D, Free Plan
Animations - Mixamo
Textures - extracted from the Hunyuan 3D model (`Assets/Art/Textures/Character/`: albedo + normal map)

## Sword character (player-sword-character)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Rigged character with sword | `Assets/Art/Models/Characters/Character_retargeted_textured_sword.fbx` | Rigged from the Hunyuan 3D character model (see Main character), exported with a sword attached to `hand_r/weapon_slot_r` | Same as the Hunyuan 3D model; Mesh2Motion terms **TO CONFIRM** | Mesh2Motion (rigging), Hunyuan 3D (mesh) |
| Sword animations (24 clips incl. `Idle_Sword`, `Sprint`) | `Assets/Art/Animations/retargeted_animations.fbx` | Mesh2Motion animation library, retargeted to the character rig | Mesh2Motion terms **TO CONFIRM** | Mesh2Motion |
| Shield dash animation (`Shield_Dash_RM`, 1.08 s) | `Assets/Art/Animations/Shield_dash.fbx` | Mesh2Motion animation library, retargeted to the character rig (same as the sword animations; confirmed by the project owner) | Mesh2Motion terms **TO CONFIRM** | Mesh2Motion |
| Hit animation (`Hit_Chest`, 0.375 s), used for the player's stun (hit-stun) | `Assets/Art/Animations/hit-chest.fbx` | Mesh2Motion animation library, retargeted to the character rig (same as the sword animations; confirmed by the project owner) | Mesh2Motion terms **TO CONFIRM** | Mesh2Motion |
| Body textures `char_albedo`, `char_normal` | `Assets/Art/Textures/Character/SwordCharacter/` | Extracted from the model FBX | Same as the model | Mesh2Motion export |
| Sword textures `sword_albedo/normal/metallic/roughness` | `Assets/Art/Textures/Props/` | Generating tool **TO CONFIRM** (provided with the model export) | **TO CONFIRM** | **TO CONFIRM** |

## Enemy placeholders (enemy-placeholder-assets)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Orc Assassin (Asset Store product 117169, listed as "orc assasin"), version **TO CONFIRM** | `Assets/Art/Thirdparty/AssetStore/Orkassasin/` | Publisher Andryuha1981, Asset Store link **TO CONFIRM** | Unity Asset Store EULA (standard terms assumed, store page **TO CONFIRM**) | Unity Asset Store / Package Manager import |
| Orc Destroyer 2 (Asset Store product 126970), version **TO CONFIRM** | `Assets/Art/Thirdparty/AssetStore/OrkDestroyer2/` | Publisher Andryuha1981, Asset Store link **TO CONFIRM** | Unity Asset Store EULA (standard terms assumed, store page **TO CONFIRM**) | Unity Asset Store / Package Manager import |

## TextMeshPro essentials (player-death-and-hud)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| TMP Essential Resources (LiberationSans SDF font asset, TMP settings, shaders) | `Assets/TextMesh Pro/` | Bundled with `com.unity.ugui` 2.0.0 (`TMP Essential Resources.unitypackage`); font is Liberation Sans | Unity package license; Liberation Sans is SIL Open Font License 1.1 | Unity menu Window > TextMeshPro > Import TMP Essential Resources |

## Fort arena (fort-arena-scene)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Kenney Retro Fantasy Kit 2.0 (walls, towers, floors, roofs, stairs, structures, props, trees) | `Assets/Art/Thirdparty/kenney-retro-fantasy-kit/` | Kenney, www.kenney.nl (kit's `License.txt`) | CC0 1.0 (public domain, no attribution required) | Downloaded from Kenney.nl, used unmodified |

## Cel-shaded look (ai-lead branch, art direction pass 1)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| `Game/ToonLit` surface shader (+ `ToonInput`, `ToonForwardPass`, `ToonDepthPasses` HLSL) and `Game/InkOutline` full-screen outline shader | `Assets/Art/Shaders/` | Original, written for this project by the AI assistant | Project code | Claude Code (Opus) |
| Toon materials for the Kenney kit (`Kenney_*.mat`), `TorchFlame.mat`, `InkOutline.mat` | `Assets/Art/Materials/Toon/` | Original; the `Kenney_*` materials reuse the kit's CC0 textures | Project assets (textures CC0, see Fort arena) | Created through Unity MCP |
| Post-processing profile | `Assets/Settings/FortArenaVolumeProfile.asset` | Original | Project asset | Created through Unity MCP |
| `Game/SoftAdditive` and `Game/SlashTrail` shaders | `Assets/Art/Shaders/` | Original, written for this project by the AI assistant | Project code | Claude Code (Opus) |
| VFX materials and prefabs (`HitSparkStreak`, `HitFlash`, `SlashTrail`, `HitSpark`, `HitSparkPlayer`) | `Assets/Art/Materials/VFX/`, `Assets/Prefabs/VFX/` | Original, procedural (no textures) | Project assets | Created through Unity MCP |
| `Game/SoftRing` shader (parry shockwave ring) | `Assets/Art/Shaders/` | Original, written for this project by the AI assistant | Project code | Claude Code (Opus) |
| Parry VFX (`ParryStreak`, `ParryFlash`, `ParryRing` materials, `ParryBurst` prefab) | `Assets/Art/Materials/VFX/`, `Assets/Prefabs/VFX/` | Original, procedural (no textures) | Project assets | Created through Unity MCP |

## Hero character (ai-lead branch)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Hero source mesh (1M faces, 4K PBR textures), generated from the project owner's reference image `Character_ref.jpg` | `Assets/Art/Models/Characters/6c53d412fbefc83dc4407ad65a344722.glb` (not committed: 66 MB) | AI-generated by the project owner; generator **TO CONFIRM** | Generator terms **TO CONFIRM** | **TO CONFIRM** |
| Hero game mesh `Hero_Rigged.fbx` / `Hero_Body.asset` (48k tris, skinned to the existing Mesh2Motion rig) | `Assets/Art/Models/Characters/Hero/` | Derived from the source mesh above; weights copied from the previous player body | As the source mesh | Blender 5.3 headless, `tools/blender/fit_hero_to_rig.py`; Unity `HeroMeshBuilder` |
| Hero albedo, resized 4096 -> 2048 | `Assets/Art/Textures/Character/Hero/hero_albedo.png` | From the source mesh's base colour texture | As the source mesh | Blender |
| Plunge animation clips `Plunge_Rise`, `Plunge_Dive`, `Plunge_Slam` | `Assets/Art/Animations/Plunge/` | Original, posed on the Mesh2Motion rig with aim and IK from code (reference: a screenshot from the project owner) | Project assets | Claude Code via Unity MCP, `tools/unity/pose-lab/` |
| `Game/Afterimage` shader, `Afterimage.mat` (dash ghosts) | `Assets/Art/Shaders/`, `Assets/Art/Materials/VFX/` | Original, written for this project by the AI assistant | Project code / asset | Claude Code (Opus) |
| Mocap sword attack, source (`MocapAttack_1.fbx`, 66 frames at 30 fps, Mixamo-style 65-bone skeleton). Unity cannot import it ("File is corrupted"); Blender reads it | `Assets/Art/Animations/MocapAttack_1.fbx` | Motion capture added by the project owner; the file's creator field is "RGB MoCap". Performer and recording **TO CONFIRM** | **TO CONFIRM** | "RGB MoCap" (per the file header) |
| Mocap sword attack, retargeted (`MocapAttack_1`, 2.167 s), was the temporary middle-click preview (preview component removed by the test-combo-set change; clip unused) | `Assets/Art/Animations/MocapAttack_1_retargeted.fbx` | Derived from `MocapAttack_1.fbx`, retargeted to the Mesh2Motion rig (rest pose taken from `hit-chest.fbx`) | As the source mocap | Blender 5.3 headless, `tools/blender/retarget_mocap.py` (written by Claude Code) |
| Mocap attack source `Attack 1.fbx` (96 frames at 30 fps, same Mixamo-style skeleton as `MocapAttack_1.fbx`) | `art-source/mocap/Attack 1.fbx` (moved out of `Assets/` by the project owner, Git LFS) | Motion capture recorded by the project owner, same software as `MocapAttack_1.fbx` | **TO CONFIRM** | "RGB MoCap" (per the first file's header) |
| Mocap editing scene `Attack 1.blend` (hero body, in-game sword grip, `Attack 1` retargeted at 60 fps, raw mocap as hidden reference) | `art-source/mocap/Attack 1.blend` (outside `Assets/`, Git LFS) | Built from `Attack 1.fbx`, `Hero_Rigged.fbx`, `hero_albedo.png` and the sword from `Character_retargeted_textured_sword.fbx`; for hand-editing by the project owner | As its sources | Blender 5.3 headless, `tools/blender/mocap_edit_scene.py` (written by Claude Code) |
| Mocap attack `Attack_1` (70 frames at 60 fps, 1.167 s, in place, left-hand grip baked), step 1 of the temporary test combo set | `Assets/Art/Animations/Mocap/Attack_1.fbx` | Exported from `art-source/mocap/Attack 1.blend` as edited by the project owner (source mocap as `Attack 1.fbx` above) | As the source mocap | Blender 5.3 headless, `tools/blender/export_mocap_edit.py` (written by Claude Code); imported through Unity MCP |
| Test combo set `TestComboConfig.asset` (copy of `PlayerComboConfig`, step 1 on `Attack_1`) | `Assets/Data/Combat/TestComboConfig.asset` | Original | Project asset | Created through Unity MCP |
| Raw mocap attack sources `Attack 2.fbx`, `Attack 3.fbx`, `Attack 4.fbx`, `Attack Backslash.fbx`, `Attack LR Sweep.fbx`, `Attack RL Sweep_.fbx`, `Attack Strong.fbx` | `art-source/mocap/` (outside `Assets/`, Git LFS) | Motion capture recorded by the project owner, same software as `Attack 1.fbx` | **TO CONFIRM** | "RGB MoCap" (assumed, same pipeline as `Attack 1.fbx`) **TO CONFIRM** |
| Mocap editing scene `Attack 2.blend` | `art-source/mocap/Attack 2.blend` (outside `Assets/`, Git LFS) | Built from `Attack 2.fbx` like `Attack 1.blend`; hand-edited by the project owner | As its sources | Blender, `tools/blender/mocap_edit_scene.py` (written by Claude Code) |
| Mocap attack `Attack_2` (64 frames at 60 fps, 1.067 s), step 2 of the temporary test combo set (`Attack2_Mocap` state) | `Assets/Art/Animations/Mocap/Attack_2.fbx` | Exported from `art-source/mocap/Attack 2.blend` by the project owner | As the source mocap | Blender (export by the project owner) |

## Player HUD lifebar (player-hud-styled-bar)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Lifebar reference sheets `UI_lifebar.jpeg` (3/4 filled) and `UI_lifebar_2.jpeg` (empty + full) | `docs/art/` (outside `Assets/`) | AI-generated concept art, supplied by the project owner | Gemini terms | Gemini (confirmed by the project owner, 2026-12-19) |
| `Lifebar_empty.png`, `Lifebar_full.png` (transparent cut-outs of the reference sheet) | `docs/art/` | Cut out of `UI_lifebar_2.jpeg` by the project owner | As the reference sheet | Manual edit by the project owner (tool **TO CONFIRM**) |
| HUD frame sprite `Lifebar_empty` | `Assets/Art/UI/HUD/Lifebar_empty.png` | Copy of `docs/art/Lifebar_empty.png` | As the reference sheet | Imported through Unity MCP |
| HUD fill sprite `Lifebar_fill` (red slot only, transparent elsewhere) | `Assets/Art/UI/HUD/Lifebar_fill.png` | Derived from `docs/art/Lifebar_full.png`: shifted 1 px to align with the empty bar, then masked to red-dominant pixels (`r − max(g, b)` ramp 0.15–0.35) plus the white slot highlight | As the reference sheet | One-off Unity editor snippet run by Claude Code through MCP `script-execute` |

## End screen font (run-end-screen)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Grenze Gotisch variable font (`GrenzeGotisch[wght].ttf`, saved as `GrenzeGotisch.ttf`; Regular instance used) and its `OFL.txt` | `Assets/Art/UI/Fonts/GrenzeGotisch/` | Omnibus-Type, via the google/fonts repository (`ofl/grenzegotisch`), downloaded 2026-12-13 | SIL Open Font License 1.1 (license text shipped next to the font) | Downloaded by Claude Code with the owner's approval; unmodified |
| TMP font asset `GrenzeGotisch SDF` (dynamic SDF atlas, 1024², sampling 90, padding 9) | `Assets/Art/UI/Fonts/GrenzeGotisch/GrenzeGotisch SDF.asset` | Generated from the TTF above | OFL 1.1 (font software derivative) | `TMP_FontAsset.CreateFontAsset` via Unity MCP `script-execute` |
| Victory tuning `RunVictoryConfig.asset` | `Assets/Data/Combat/RunVictoryConfig.asset` | Original | Project asset | Created through Unity MCP |

## Character concept and mocap work (ai-lead branch)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Character reference image `Character_ref.jpg` | `Assets/Art/Models/Characters/Character_ref.jpg` | AI-generated by the project owner | Gemini terms | Gemini |
| Concept image `Gemini_Generated_Image.png` | `docs/art/Gemini_Generated_Image.png` | AI-generated by the project owner | Gemini terms | Gemini |
| Character model `6c53d412fbefc83dc4407ad65a344722.glb` | `Assets/Art/Models/Characters/` (Git LFS) | AI-generated by the project owner | Hunyuan 3D terms | Hunyuan 3D |
| Mocap attack `MocapAttack_1.fbx` and its retarget `MocapAttack_1_retargeted.fbx` | `Assets/Art/Animations/` | Motion capture recorded by the project owner, hand-edited in Blender | Project asset | toyxyz RGB MoCap, Blender |

## Dungeon (dungeon-scene)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Dungeon reference images `Dungeon.webp` and `Dungeon_2.webp` | `docs/art/` (outside `Assets/`) | AI-generated concept art, supplied by the project owner | Gemini terms | Gemini |
| VagrantFree pack (floor tiles, architecture pieces, props, texture atlas `VagrantLikeAssetPAck.png`) | `Assets/Art/Thirdparty/VagrantFree/` | Sherbakov, https://x.com/sherbakov_art (supplied by the project owner) | Free for commercial use, per the author (no license file in the pack) | Split from one Blender file into FBX by the included `export_fbx.py` (Blender); import settings remap its materials to `Vagrant_Atlas` |
| Toon material `Vagrant_Atlas.mat` | `Assets/Art/Materials/Toon/` | Original; uses the VagrantFree atlas | Project asset (texture: see VagrantFree) | Created through Unity MCP |
| Wall torch prefab `WallTorch.prefab` | `Assets/Prefabs/Environment/` | Made from a `FortArena` torch (project assets) | Project asset | Created through Unity MCP |
| Toon material `Vagrant_Floor.mat` (floor tiles, no alpha clipping) | `Assets/Art/Materials/Toon/` | Original; copy of `Vagrant_Atlas` | Project asset (texture: see VagrantFree) | Created through Unity MCP |
| Toon material `Vagrant_Wall.mat` (wall fade on) | `Assets/Art/Materials/Toon/` | Original; copy of `Vagrant_Atlas` | Project asset (texture: see VagrantFree) | Created through Unity MCP |
| Generated wall meshes `DungeonWallMeshes.asset` | `Assets/Scenes/Dungeon/` | Original; closed boxes generated by `Game > Level > Build Dungeon` (`AtlasBoxMesh`), textured with the VagrantFree atlas | Project asset (texture: see VagrantFree) | Generated by the project's editor builder |

## Combo tree (branching-combo)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Mocap editing scenes `Attack 3.blend`, `Attack 4.blend`, `Attack_1_STR.blend`, `Attack_2_STR.blend`, `Attack_3_STR.blend`, `Attack LR Sweep.blend` (the last is the source of `Attack_4_STR`) and their raw mocap `Attack_1_STR.fbx`, `Attack_2_STR.fbx`, `Attack_3_STR.fbx`, `Attack RL Sweep.fbx` | `art-source/mocap/` (outside `Assets/`, Git LFS) | Motion capture recorded and hand-edited by the project owner, same pipeline as `Attack 1.blend` | **TO CONFIRM** | "RGB MoCap" (assumed, same pipeline) **TO CONFIRM**; Blender |
| Mocap normal attacks `Attack_3`, `Attack_4` (50 frames each at 60 fps), combo moves N3 and N4 | `Assets/Art/Animations/Mocap/Attack_3.fbx`, `Attack_4.fbx` | Exported from `art-source/mocap/Attack 3.blend` and `Attack 4.blend` by the project owner | As the source mocap | Blender (export by the project owner) |
| Mocap strong attacks `Attack_1_STR` (115 f), `Attack_2_STR` (104 f), `Attack_3_STR` (117 f), `Attack_4_STR` (102 f; clip named `Attack_LR_Sweep`), combo moves S, NS, NNS, NNNS | `Assets/Art/Animations/Mocap/Attack_*_STR.fbx` | Exported by the project owner from the `.blend` files above. Camera and light import turned off through Unity MCP | As the source mocap | Blender (export by the project owner); import settings through Unity MCP |
| Combo tree tuning `PlayerComboTreeConfig.asset` (frame data from the clips' Blender markers; dash attack and plunge copied from `PlayerComboConfig`) | `Assets/Data/Combat/PlayerComboTreeConfig.asset` | Original | Project asset | Created through Unity MCP `script-execute` |
| Animator states `Combo_N1` … `Combo_NNNS` | `Assets/Art/Animators/Player.controller` | Original (states only, no transitions) | Project asset | Added through Unity MCP `script-execute` |

## Air combo (air-combo)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Air sword clips `Sword_Regular_A_Jump_air_Remix.fbx`, `Sword_Regular_B_Jump_air_Remix.fbx` and their recoveries `Sword_Regular_A_Rec_Jump_air_Remix.fbx`, `Sword_Regular_B_Rec_Jump_air_Remix.fbx`. Sources (75 keys at 24 fps each) are in `art-source/`; retimed to 30 frames at 60 fps (`art-source/Attack_Air_A.blend` by the project owner; `Attack_Air_B.blend`, `Attack_Air_A_Rec.blend`, `Attack_Air_B_Rec.blend` by `tools/blender/retime_clip.py`), exported with `tools/blender/export_clip.py`. Clips `AirAttack_A` (frames 0–26), `AirAttack_B` (0–23), `AirAttack_A_Rec`, `AirAttack_B_Rec` (0–29); cameras and lights off | `Assets/Art/Animations/` | mesh2motion (remixed from the `Sword_Regular` animations by the project owner) **TO CONFIRM** license | **TO CONFIRM** | mesh2motion; Blender 5.3 (retime, export); import settings through Unity MCP `script-execute` |
| Animator states `Combo_Air1`, `Combo_Air2`, `Combo_Air1_Rec`, `Combo_Air2_Rec` and the air moves in `PlayerComboTreeConfig.asset` | `Assets/Art/Animators/Player.controller`, `Assets/Data/Combat/` | Original | Project asset | Through Unity MCP `script-execute` |

## Moves list mouse icons (mouse-controls-move-list)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Mouse button icons `Mouse_L.png`, `Mouse_M.png`, `Mouse_R.png` (276×426, transparent), imported as single sprites | `Assets/Art/UI/HUD/` | AI-generated by the project owner | Gemini terms | Gemini (generated by the project owner); import settings through Unity MCP |
| Moves list data `MoveListConfig.asset` (six moves, the three icons) | `Assets/Data/UI/MoveListConfig.asset` | Original | Project asset | Created through Unity MCP `script-execute` |

## Music (background-music)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| Music `TWE_Intro.ogg` (32.3 s) and `TWE_Loop.ogg` (147.7 s), 44.1 kHz stereo | `Assets/Art/Thirdparty/` (ignored by Git on purpose; not in the repository) | Original music by the project owner | All rights reserved. Not licensed for use by anyone else | Composition tool not recorded; import settings (Decompress On Load) through Unity MCP |
| Music data `MusicConfig.asset` (intro, loop, volume 0.5) | `Assets/Resources/Music/MusicConfig.asset` | Original | Project asset | Created through Unity MCP `script-execute` |

## README and concept images (docs/art)
| Asset | Path | Source | License | Tool |
|---|---|---|---|---|
| README banner `Banner.jpeg` | `docs/art/` (outside `Assets/`) | AI-generated by the project owner | Gemini terms | Gemini |
| Background art `Background.jpeg` | `docs/art/` | AI-generated by the project owner | Gemini terms | Gemini |
| Concept images `Gemini_Character_Front.jpg`, `Gemini_Generated_Image.jpeg`, `Gemini_Generated_Image_cjojevcjojevcjoj.jpg`, `Gemini_Generated_Image_i8c0xbi8c0xbi8c0.jpg`, `Gemini_Generated_Image_wzn4iuwzn4iuwzn4.jpg`, `Gemini_Generated_Image_x4jsltx4jsltx4js.jpg` | `docs/art/` | AI-generated by the project owner | Gemini terms | Gemini |
| Gameplay screenshot `Screenshot.jpg` (used in the README) | `docs/art/` | Captured from the game by the project owner; shows the Asset Store orcs (see "Enemy placeholders") | Project asset; the orc models keep their Asset Store license | Unity |
| Look-development renders `toon-pass1-before.png`, `toon-pass1-after.png`, `toon-pass1-after-wide.png` | `docs/art/` | Renders of the game camera from the cel-shading pass | Project asset | Unity, through Unity MCP |
