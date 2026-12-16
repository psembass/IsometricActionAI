# Design Doc: Isometric Action Arena (Vertical Slice)

Status: draft v0.1 | Engine: Unity 6, C#, WebGL target | Team: one developer plus an AI coding assistant

## 1. Vision

A small, polished, combat-focused action game in the style of Darksiders Genesis, Devil May Cry and Castlevania: Lords of Shadow. The player fights groups of enemies room by room through a small dungeon; the original arena stays as a second scene. The slice exists to prove that the combat *feels* good, and to show a development process with AI.

## 2. Pillars

1. **Snappy combat feel (primary).** Responsive input, short anticipation, strong hit feedback (hit-stop, knockback, screen shake, sound), clear attack readability.
2. **Crowd control.** The player is regularly outnumbered, and the moveset gives real choices: crowd-clearing sweeps versus focused single-target strikes, and a dodge to reposition.
3. **Readable enemy design.** Each enemy type asks something different of the player and telegraphs its attacks.

Level design is in scope, in service of the combat: the main level is one dungeon in the Diablo / Path of Exile style, with rooms built for fights against several enemies at once. It is a branching level, not a linear one.

## 3. Game Modes

**Dungeon (main level, the first scene of the build):** six rooms joined by passages, on two heights: the ground, and balconies and galleries 3 m up, reached only by staircases and closed by railings. The Entry leads through the Guard hall (with a rampart) to the Great hall (with a gallery along its north side). The Crypt and the Prison (with a walkway) branch off the Great hall at ground level, and the Sanctum is reached only through the gallery. The layout is a text grid built by an editor command, and it is dark and torch-lit. It is planned as five OpenSpec changes, listed in `docs/scope.md`:
- the camera follows the floor height;
- the dungeon scene itself;
- enemies chase over stairs to the player's real height;
- room encounters: a pre-placed pack plus optional summoned waves, with gates that lock until the room is cleared;
- progression: the Sanctum opens once the Crypt and Prison are cleared, and clearing the Sanctum is the victory.

Until encounters exist, the dungeon has no enemies and no victory screen. Losing at 0 HP restarts the dungeon.

**Arena mode (`FortArena`):** one static arena, enemies arrive in waves, the player wins by clearing the final wave and loses at 0 HP. Win and lose are followed by a restart. There are no menus.

Wave outline (to be tuned, values in ScriptableObjects):

| Wave | Composition |
|---|---|
| 1 | A few Grunts |
| 2 | More Grunts |
| 3 | Grunts with higher counts (plus a Ranged enemy, if it is built) |
| 4 | Mixed group plus one Elite |

## 4. Player

- **Camera:** fixed 3D isometric or top-down-isometric angle, no player camera control. Exact angle decided in week 1.
- **Movement:** free 8-directional-plus (analog-ready) movement on the ground plane, relative to camera.
- **Light attack (horizontal):** wide sweep, hits several enemies, lower damage. Chains into a 2-3 hit combo.
- **Heavy attack (vertical):** narrow overhead strike, high damage to a single target, slower, can stagger. Combo branches: at least one light-to-heavy finisher.
- **Dodge (DMC-style, not Hades-style):** a short, committed dodge. Invulnerability comes up front, then a recovery the enemy can punish. It is the only defensive move in core v1.
- **Cancels:** an attack's recovery can be cancelled into a dodge; its startup cannot. Cancel windows are part of each move's timing data.
- **Health:** simple HP pool, shown in the HUD.

Later, if time remains (see `docs/scope.md`): block and parry in a Royal Guard style first, then air launcher, juggling and air attacks. Special abilities are out of this slice.

### 4.1 Timing Model

- Every move (player and enemy) is data: phases (startup, active, recovery) in 60 fps authoring frames, plus typed timing windows (hit, chain/cancel, invulnerability, armor; guard and parry later).
- **Data drives animation.** Each clip has markers for its phase starts, and is played faster or slower per phase so its contact frame lands on the first active frame. Clips can be replaced without changing balance.
- Hitstop pauses both the attacker's and the target's timers and animators.
- Timing rules are checked by EditMode tests, for example: every enemy attack's startup is at least the reaction time plus the player's dodge startup plus a margin.

## 5. Enemies

| Type | Role | Behavior sketch |
|---|---|---|
| **Grunt** (Orc Assassin) | Basic melee | Approaches, telegraphed melee swing, can be staggered and knocked back |
| **Elite** (Orc Destroyer) | Tougher mini-threat | More HP, a heavier attack with a longer telegraph, high poise: light attacks do not make it react, heavy attacks do |
| **Ranged** (later) | Basic ranged | Keeps distance, fires a telegraphed projectile, pressures the player to move |

No boss in this slice.

### 5.1 Crowd Control Rules

- **Hit resolution** is one pipeline of ordered checks: invulnerable? → (reserved slot for guard and parry, later) → poise → reaction.
- **Reaction tiers:** flinch and knockback in core v1. Stagger, knockdown and launch can be added later as new tiers.
- **Poise:** each character has a poise value. A hit below it causes no reaction, which keeps big enemies from being stunlocked.
- **Trades (v1 rule):** a hit during an enemy's startup interrupts its attack unless the move has armor.
- **Attack tokens:** at most N enemies may be winding up an attack at once, with a minimum gap between telegraph starts. Enemies off-screen never attack.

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
- Which tools and models to use for characters, animation, audio and VFX (decided per area when we reach it). Animation: decided by the trial on the heavy attack (retimed library clip vs. hybrid Blender).
