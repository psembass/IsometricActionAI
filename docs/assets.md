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
