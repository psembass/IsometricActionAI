# Proposal

## Why

The owner wants their own music to play in the game, without bringing in FMOD for one track. It has an intro and a loop: `TWE_Intro` then `TWE_Loop`.

## What Changes

- **Intro, then loop.** On game load the intro plays once, then the loop plays and repeats forever, with no gap between them.
- **Starts once.** Music starts only when the game loads. Play again (a scene reload) and any other scene load MUST NOT restart or interrupt it.
- **Built-in audio.** Unity `AudioSource`s only. No FMOD, no new packages.
- **Clips stay out of Git.** The clips stay in `Assets/Art/Thirdparty/` (ignored by Git) on purpose. The music is the owner's and is not licensed to anyone else. Without the clips (a fresh clone) the game runs silently without errors.

Out of scope: sound effects, a volume or mute option in the game, pausing music, other tracks or crossfades.

## Capabilities

### New Capabilities
- `background-music`: when the music starts, how intro and loop chain, and that it survives scene reloads.

## Impact

- Code: ScriptableObject `MusicConfig`, plain C# `MusicSchedule`, thin `MusicPlayer` (namespace `Game.Audio`).
- Assets: `Assets/Resources/Music/MusicConfig.asset` (committed; it points at the clips, which are not). Clip import settings, made through MCP (stored in the ignored `.meta` files).
- Scenes: none.
- No new packages.
