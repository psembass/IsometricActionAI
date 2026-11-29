# Design Doc: Isometric Action Arena (Vertical Slice)

Status: draft v0.1 | Engine: Unity 6, C#, WebGL target | Team: one developer plus an AI coding assistant

## 1. Vision

A small, polished, combat-focused arena in the style of Darksiders Genesis, Devil May Cry and Castlevania: Lords of Shadow. The player fights waves of enemies on a single static arena. The slice exists to prove that the combat *feels* good, and to show a development process with AI.

## 2. Pillars

1. **Snappy combat feel (primary).** Responsive input, short anticipation, strong hit feedback (hit-stop, knockback, screen shake, sound), clear attack readability.
2. **Crowd control.** The player is regularly outnumbered, and the moveset gives real choices: crowd-clearing sweeps versus focused single-target strikes, and a dodge to reposition.
3. **Readable enemy design.** Each enemy type asks something different of the player and telegraphs its attacks.

Level design is explicitly out of the primary scope. A linear level of about 5 minutes is a stretch goal only.

## 3. Game Mode

**Arena mode:** one static arena, enemies arrive in waves, the player wins by clearing the final wave and loses at 0 HP. Win and lose are followed by a restart. There are no menus.

Wave outline (to be tuned, values in ScriptableObjects):

| Wave | Composition |
|---|---|
| 1 | A few Grunts |
| 2 | Grunts plus a Ranged enemy |
| 3 | A mix of both, with higher counts |
| 4 | Mixed group plus one Elite |

## 4. Player

- **Camera:** fixed 3D isometric or top-down-isometric angle, no player camera control. Exact angle decided in week 1.
- **Movement:** free 8-directional-plus (analog-ready) movement on the ground plane, relative to camera.
- **Light attack (horizontal):** wide sweep, hits several enemies, lower damage. Chains into a 2-3 hit combo.
- **Heavy attack (vertical):** narrow overhead strike, high damage to a single target, slower, can stagger. Combo branches: at least one light-to-heavy finisher.
- **Dodge:** short dash with a brief invulnerability window, with a cooldown or recovery to prevent spamming.
- **Health:** simple HP pool, shown in the HUD.

Later, not in this slice: block and parry, air launcher and juggling, air combat, special abilities.

## 5. Enemies

| Type | Role | Behavior sketch |
|---|---|---|
| **Grunt** | Basic melee | Approaches, telegraphed melee swing, can be staggered and knocked back |
| **Ranged** | Basic ranged | Keeps distance, fires a telegraphed projectile, pressures the player to move |
| **Elite** | Tougher mini-threat | More HP, a heavier attack with a longer telegraph, resists light-attack stagger (heavy staggers it) |

No boss in this slice.

## 6. Controls

Keyboard and mouse are the focus, designed so that every action maps cleanly onto a gamepad.

| Action | Keyboard/Mouse | Gamepad (future mapping) |
|---|---|---|
| Move | WASD | Left stick |
| Light attack | Left mouse | West button |
| Heavy attack | Right mouse | North button |
| Dodge / dash | Left Shift | East button |
| Jump | Space | South button |
| Restart (on win/lose) | R | Start |

All input goes through Input System actions, so adding gamepad bindings does not change gameplay code. Aiming is not needed (attacks are directional from movement or facing), which keeps gamepad parity cheap.

## 7. UI

Player HUD only: player health, enemy health bars, and wave counter. A simple win/lose message with restart prompt. No menus or settings.

## 8. Art and Audio

- Goal: use AI tools where they pay off, within the time budget.
- **Tool and model choices are a deliberate part of the process.** For each area (3D characters, animation, textures, VFX, sound effects, music, concept art) we compare candidate tools on quality, cost, licensing and integration effort, and record the decision and reasoning in `docs/ai-log.md`.
- Greybox first. Real or generated assets replace placeholders only after combat feels good.
- Every third-party or generated asset is listed in `docs/assets.md` with source, license and tool.

## 9. Technical Constraints

- Unity 6, C#, namespace `Game.*`, WebGL build.
- New Input System only.
- Gameplay logic (combo state machine, damage rules, enemy AI states, wave logic) is plain C# with no `MonoBehaviour` dependency, covered by EditMode tests. `MonoBehaviour`s stay thin.
- Tunable values live in ScriptableObjects or serialized fields.
- WebGL-safe: no threads, no blocking waits, no file writes outside `Application.persistentDataPath`.
- No new packages without approval.

### 9.1 Asset Folder Layout

Everything lives under `game/Assets`:

```
Art/          imported art and animation
  Models/       Characters, Environment, Props
  Animations/   animation clips (imported or authored)
  Animators/    Animator controllers and override controllers
  Materials/
  Textures/
  VFX/          particle materials, VFX graphs
Audio/        Music, SFX
Data/         ScriptableObject assets (tuning, stats, waves)
Prefabs/      Characters, Enemies, Environment
UI/           Fonts, Icons
Scenes/       gameplay scenes
Scripts/      code, mirroring the gameplay areas (Game.* assemblies)
Settings/     URP and volume profile assets
Tests/        EditMode test assemblies
```

Rules:

- An imported asset goes in the folder for its kind, not next to the prefab or scene that uses it.
- Tuning and stat data is a ScriptableObject in `Data/`, one subfolder per area once that area exists.
- New top-level folders need a reason; prefer deepening an existing branch.
- Empty folders carry a `.gitkeep` so the layout survives a fresh clone. Delete it once the folder holds real assets.

## 10. Process Rules (summary of AGENTS.md)

Spec-first (`/openspec`), plan files before editing and wait for approval, one small change at a time, verification steps after each change, entry in `docs/ai-log.md` after each task. The developer must understand each system, so explanations accompany non-trivial code.

## 11. Portfolio Deliverables

- Playable WebGL build (itch.io or similar).
- Short gameplay clip.
- EditMode tests for combat and damage logic.
- Specs in `/openspec` and `docs/ai-log.md` as evidence of the AI-assisted process.
- Tooling comparison notes (see section 8).

## 12. Open Questions

- Exact camera angle and field of view.
- Which tools and models to use for characters, animation, audio and VFX (decided per area when we reach it).
- Whether the combo allows cancels into dodge (likely yes, tuned in week 2).
