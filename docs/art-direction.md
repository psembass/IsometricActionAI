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
