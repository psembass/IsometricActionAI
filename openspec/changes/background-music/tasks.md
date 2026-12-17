# Tasks

## 1. Rules (plain C#)
- [x] 1.1 `MusicSchedule` (D3).
- [x] 1.2 EditMode tests.

## 2. Player
- [x] 2.1 `MusicConfig` ScriptableObject: intro, loop, volume, schedule lead.
- [x] 2.2 `MusicPlayer`: start-up, `DontDestroyOnLoad`, two scheduled sources (D1, D2, D4).

## 3. Assets (through MCP)
- [x] 3.1 `Assets/Resources/Music/MusicConfig.asset` pointing at `TWE_Intro` and `TWE_Loop`.
- [x] 3.2 Clip import settings (D5). Console check.

## 4. Verify and document
- [x] 4.1 EditMode tests green.
- [x] 4.2 Play mode: intro then loop with no gap; Play again does not restart it. Scripted reload check, then the owner listened after the scheduling fix.
- [x] 4.3 `docs/assets.md`, `docs/ai-log.md`.

## 5. Browser: wait for audio (D6)
- [x] 5.1 `WebAudioState.jslib` and `Game.Audio.WebAudioState`; `MusicPlayer` schedules only once audio is running.
- [x] 5.2 Build check with audio blocked until a click: intro from its beginning, loop scheduled at its end.

## 6. Browser: exact seams (D7)
- [x] 6.1 Editor post-build step (WebGL only): copy the config's clips to `StreamingAssets/Music/intro.ogg` and `loop.ogg` in the build output; warn on a missing clip.
- [x] 6.2 `WebMusic.jslib`: load and decode on Unity's audio context, report loading / ready / failed, start intro and looping loop through one gain node.
- [x] 6.3 `MusicPlayer` on WebGL: start `WebMusic` once ready and audio is running; on failure log one warning and use the Unity audio path.
- [x] 6.4 Compile, console check, EditMode tests green.
- [x] 6.5 Build check in the browser: decoded lengths match the originals' sample counts; loop scheduled at the intro's decoded end; Play again does not restart; fallback when the files are removed from the build.
- [x] 6.6 Owner listens to both seams in the browser.
- [x] 6.7 `docs/ai-log.md`.
