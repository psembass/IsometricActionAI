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
