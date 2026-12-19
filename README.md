# Pavel May Cry — Isometric Action AI

![Banner](docs/art/Banner.jpeg)

A small, combat-focused isometric action game in the spirit of Devil May Cry and Darksiders Genesis: one sword, a branching combo tree, dash, jump, air juggles, block and parry, against waves of orcs. Built in **Unity 6 for WebGL** by one developer working with an AI coding assistant. It is a portfolio project, and the process (specs, tests, a decision log) is as much the point as the game.

**▶ Play it in the browser: [psembass.itch.io/pavel-may-cry](https://psembass.itch.io/pavel-may-cry)**

![Gameplay screenshot](docs/art/Screenshot.jpg)

## Features

- **Branching two-button combo tree.** Four normal attacks, strong finishers that branch off any point of the chain (Swordplay, Vortex, Severance, Backslash, Rising Strike), multi-hit moves, input buffering and cancel windows.
- **Frame-data driven combat.** Every move is authored in 60 fps frames (startup, active, recovery, typed windows). Animations are retimed per phase to fit the data, never the other way round. Hitstop, knockback and camera shake on every hit.
- **Mobility.** Dash and directional dodges with an invulnerability window and a magnet toward the nearest enemy, a dash attack, jump, air combo and a plunge attack.
- **Launcher and juggle.** Rising Strike launches orcs; jump after them and keep them in the air with the air combo, then slam them down.
- **Block and parry** (Royal Guard style). A parry staggers the attacker, slows time for a beat and holds the crowd off.
- **Readable crowd AI.** Enemies telegraph their swings, take turns through attack slots, and circle, feint and taunt while they wait, so the player faces one committed attacker at a time.
- **Enemy waves** with summon circles, a lifebar HUD, combo meter, moves list, and Game Over / victory screens.
- **Look:** cel shading with ink outlines, torch-lit night palette, slash trails and dash afterimages.
- **Two scenes:** `FortArena` (wave arena, the shipped build) and `Dungeon` (a branching, two-level dungeon blockout, work in progress).

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD / arrow keys | Left stick |
| Attack | Left mouse | West |
| Strong attack | Right mouse | — |
| Block / parry (hold / tap) | Middle mouse | Right shoulder |
| Dash / dodge | Left Shift | East |
| Jump | Space | South |
| Restart (on the end screen) | R | Start |
| Phase debug view (editor and dev builds) | F3 | — |

The moves list in the bottom-right corner of the HUD shows the combo inputs.

## Tech

Unity **6000.2.7f2**, URP, C#, the new Input System, NavMesh (AI Navigation), TextMeshPro. Target: **WebGL** (Brotli with decompression fallback; music through Web Audio for gapless loops).

## How it is built

The game is written by an AI coding assistant (Claude Code) under the developer's direction, inside a fixed workflow:

- **Spec-first with [OpenSpec](openspec/).** Every feature starts as a change in `openspec/changes/` (proposal, requirements with scenarios, design, tasks). Finished changes are archived and merged into the living specs in [`openspec/specs/`](openspec/specs/).
- **Rules for the assistant** are in [`AGENTS.md`](AGENTS.md): small reviewable changes, file list approved before editing, scene edits only through Unity MCP tools, no claims without a check.
- **Testable architecture.** Gameplay rules are plain C# classes with no `MonoBehaviour` dependency; `MonoBehaviour`s are thin adapters; tuning lives in `ScriptableObject`s. About 1,200 EditMode tests cover the rules. See [`docs/architecture.md`](docs/architecture.md).
- **Decision log.** [`docs/ai-log.md`](docs/ai-log.md) records every task: what the AI did, what the developer had to correct, and what stayed uncertain.
- **Tooling:** Unity MCP (scene and asset edits, tests, screenshots), Blender MCP and scripts in [`tools/`](tools/) (pose lab, mocap retargeting).

## Documentation

| Document | What it covers |
|---|---|
| [`docs/design-doc.md`](docs/design-doc.md) | Vision, pillars, game modes, moveset, enemies, controls |
| [`docs/scope.md`](docs/scope.md) | What is done, the priority order, what is out of scope, risks and cut order |
| [`docs/architecture.md`](docs/architecture.md) | How the code is organised and why: the logic / adapter / config pattern, module tour, frame order, testing |
| [`docs/combat-balance.md`](docs/combat-balance.md) | The values that set combat difficulty, ordered by impact, with Easy / Normal / Hard suggestions |
| [`docs/art-direction.md`](docs/art-direction.md) | Cel shading, outlines, palette, combat effects and telegraphs |
| [`docs/next-steps.md`](docs/next-steps.md) | Starting prompts for each planned step |
| [`docs/ai-log.md`](docs/ai-log.md) | Per-task log of AI work, corrections and open questions |
| [`docs/assets.md`](docs/assets.md) | Source, license and tool for every third-party or AI-generated asset |
| [`openspec/specs/`](openspec/specs/) | Current behaviour, one spec per capability |

## Repository layout

```
docs/                 design, scope, architecture, balance, art direction, AI log, asset list
openspec/             specs (current behaviour) and changes (active and archived)
tools/                Blender and Unity helper scripts
game/                 the Unity project
  Assets/Scripts/       gameplay code (Game.Runtime)
  Assets/Editor/        editor tools (Game.Editor)
  Assets/Tests/EditMode EditMode tests (Game.Tests.EditMode)
  Assets/Data/          ScriptableObject tuning assets
  Assets/Scenes/        FortArena, Dungeon, SampleScene (test scene)
```

## Running the project

1. Open `game/` with Unity **6000.2.7f2** (Unity Hub > Add project from disk).
2. Open `Assets/Scenes/FortArena.unity` and press Play.
3. Run the tests from **Window > General > Test Runner > EditMode**.

Some assets are not in the repository and must be added by hand:

- **Orc enemies.** The two orc models ("orc assasin" and "Orc Destroyer 2" by Andryuha1981) come from the Unity Asset Store, whose license does not allow redistribution. Import both packs through **Window > Package Manager > My Assets** and move them to `Assets/Art/Thirdparty/AssetStore/Orkassasin/` and `Assets/Art/Thirdparty/AssetStore/OrkDestroyer2/`. Until then the enemy prefabs show missing references.
- **Music.** The soundtrack belongs to the developer and is not in Git. Without it the game runs silently.
- **Environment kits.** The Kenney Retro Fantasy Kit and the VagrantFree pack also sit in the ignored `Assets/Art/Thirdparty/` folder. After downloading the Kenney kit, run **Game > Art > Re-import Kenney Kit With Toon Materials** (see [`docs/art-direction.md`](docs/art-direction.md)).

See [`docs/assets.md`](docs/assets.md) for the full list.

## Assets and licensing

Every third-party or AI-generated asset is listed in [`docs/assets.md`](docs/assets.md) with its source, license and the tool used. The banner and the other 2D concept images were generated with Gemini.
