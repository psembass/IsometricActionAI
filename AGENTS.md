# AGENTS.md

Project: isometric action game vertical slice (Unity 6, C#, WebGL target). Portfolio project. The process matters as much as the result.

## Workflow
1. Work **spec-first**. Every feature has a spec in `/openspec`. Read it before coding. If a spec is missing or unclear, ask me; do not invent requirements.
2. Before editing files, list the files you plan to create or change and wait for my approval.
3. Make small changes: one feature or fix per change, easy to review as a single diff.
4. After a change, tell me how to verify it in the Unity editor (exact steps) and run any EditMode tests you can.

## Code rules
- C# only for game code. Namespace `Game.*`.
- Prefer composition over inheritance. Keep gameplay logic (state machines, damage rules) in plain C# classes with no `MonoBehaviour` dependency so it is unit-testable. `MonoBehaviour`s stay thin.
- Tunable values live in `ScriptableObject`s or serialized fields, never as magic numbers.
- No `Find*`/`GetComponent` calls in `Update`. Cache references.
- Use the new Input System, not the legacy `Input` class.
- Keep everything WebGL-safe: no threads, no `System.IO` writes outside `Application.persistentDataPath`, no blocking waits.
- Do not add packages or dependencies without asking.

## Things you must not do
- Scene changes go through MCP tools only, never by editing YAML, and each change is followed by a console check. If not possible tell me what to change in the editor instead.
- Do not delete files or rewrite history.
- Do not claim something works unless you ran it or told me how to check it.

## Logging
At the end of each task, append a short entry to `docs/ai-log.md`:
- what you did, and what I had to correct
- anything you were unsure about

## Asset licensing
Every third-party or AI-generated asset must be listed in `docs/assets.md` with source, license, and tool used.
