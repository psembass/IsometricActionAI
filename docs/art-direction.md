# Art Direction

Target: Ravenswatch-like dark-fantasy cel shading, seen from the isometric camera.

## Rules of the look
- **Cel shading.** Every lit surface uses `Game/ToonLit`: one hard light/shade split from the main light (shadows folded into the same split), a tinted shadow colour instead of black, and a rim light on characters. New materials use this shader, never URP Lit.
- **Ink lines.** `Game/InkOutline` runs as a URP Full Screen Pass on both renderers (`PC_Renderer`, `Mobile_Renderer`), before post-processing. It draws lines from depth jumps and normal creases, so a new mesh gets outlines for free as long as its shader writes a `DepthNormals` pass.
- **Night palette.** Cool, slightly blue moonlight and trilight ambient; warm torch light pools (`LightFlicker`) for contrast; a soft warm `HeroLight` on the player so the hero always reads.
- **Calm textures.** Busy tiling textures are flattened with the shader's `Texture Detail Contrast` (floor 0.5, walls 0.55-0.7). Shapes and light carry the picture, not texture noise.
- **Post.** Neutral tonemapping, bloom for emissive flames and VFX, vignette, a little contrast and saturation, cool shadows / warm highlights split toning (`FortArenaVolumeProfile`).
- **Framing.** Orthographic size 5.5 (was 6.95), so characters are big enough to read their animation.

## Pipeline notes
- The Kenney kit folder is not in git. `Assets/Editor/KenneyToonRemap.cs` remaps its embedded materials to `Assets/Art/Materials/Toon/Kenney_*.mat` on import. After a fresh download of the kit, run **Game > Art > Re-import Kenney Kit With Toon Materials**.
- WebGL uses the `Mobile` quality level (`Mobile_RPAsset`, Forward, 4 additional lights per object). A large mesh touched by more than four lights (torches plus `HeroLight`) drops some of them on WebGL: keep torches spread out, and check the WebGL build when adding lights.

## Combat effects
- **Hit sparks.** `HitImpactFeedback` on every damageable character emits a pooled spark (`Assets/Prefabs/VFX/HitSpark.prefab`: flash, streaks, shards; additive `Game/SoftAdditive`) at the contact point, flying away from the attacker. Hits on the hero use the red `HitSparkPlayer` variant so taking damage reads differently from dealing it.
- **Camera shake.** Trauma model (`TraumaShake`): hits add trauma, offset grows with trauma squared. Dealing a hit is subtle (0.22), a kill is stronger (0.45), being hit is strongest (0.55, 0.8 on death). Raised through the `CameraShakeChannel` asset; `CameraShake` offsets the camera only while URP renders it, so gameplay never reads a shaken camera.
- **Slash trails.** `BladeTrail` on the sword records blade base and tip during the active phase and draws a Catmull-Rom smoothed crescent (`Game/SlashTrail`): hard white cutting edge at the tip, orange body that retreats toward the tip as it ages.
- **Dash afterimages.** `DashAfterimages` on the player bakes the hero and sword every 0.04 s during a dash (and the plunge dive) and draws the copies with `Game/Afterimage`: additive blue body with a brighter two-band edge, fading over 0.22 s. No depth write, so the ink outline ignores the ghosts and they never cover the hero.
- **Hitstop.** Light hits 4 frames, finisher 8, dash attack 5; Assassin hits 6, Destroyer hits 8. Freeze frames sell weight more than any particle does.
- The existing enemy hit flash (`EnemyHitFeedback` through `CharacterTint`) works with `Game/ToonLit`, which reads the same `_EmissionColor` property.

## Outlines
- `InkOutline.mat`: thickness 0.5 (about 1 px lines at 1080p), normal threshold 0.65 so only real creases get ink.
- Outline edges fade in over a soft range below each threshold (full ink at the threshold), so diagonal lines are antialiased instead of stair-stepped. Main Camera uses FXAA on top.
- `Game/ToonLit` widens the light/shadow step and the rim edge to at least about a pixel (`fwidth`), so small forms far from the camera don't break into single-pixel specks.

## Enemy telegraphs
- Release-build tell: `WindUpGlow` turns each orc's rim light hot orange-red through the wind-up. It builds quietly with an ease-in (`WindUpGlowCurve`, up to 55%), then flashes at full strength with a wider band over the last 20% of the wind-up: "dodge now". It writes only the rim override of `CharacterTint`, so the hit flash and the F3 debug tint still stack with it.
- Debug view only: shown while F3 (phase debug view) is on, so never in release builds. `AttackTelegraph` on each orc draws its real hitbox footprint on the ground (`Game/TelegraphDecal`) while it swings: a faint red area with a hard border shows the reach at once, a fill grows from the enemy to the far edge over the wind-up (`EnemyAttackTimeline.WindUpProgress`), and the whole area flashes hot during the hit frames, then fades in recovery.
- Built from the attack config's own hitbox, so the marker can never disagree with the damage.

## Hero
- `Hero_Body.asset` (48k tris, seams welded before decimation) with `HeroCharacter.mat`: base colour slightly above 1, a light shadow tint, strong ambient and a cool rim so the black armour separates from the night floor without a light of its own (the old `HeroLight` lit nearby walls; it is disabled). Shading normals come from a smoothed copy of the body (30 iterations), so toon bands and ink lines follow the big forms while the silhouette keeps its hard shapes (no remesh). Pipeline: `tools/blender/fit_hero_to_rig.py` then **Game > Art > Build Hero Mesh**.
