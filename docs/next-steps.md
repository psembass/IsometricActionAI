# Next Steps: Starting Prompts

One session per step, in the order of `docs/scope.md`. Paste the prompt to start that step's OpenSpec proposal. Each prompt is a starting point: the proposal session still reads the existing specs and asks about anything unclear.

When a step is done, mark it here with the date and the change name.

## Core v1

### 1. Combat timing foundation

> /opsx propose combat-timing. Replace second-based, clip-length-tied attack timing with frame-based move data. Authoring unit: 60 fps frames, converted to time at runtime.
> - Each move has phases: startup, active, recovery. It also has a list of typed timed windows (hit, chain/cancel, invulnerability, armor), designed so guard and parry windows can be added later without restructuring.
> - Clips carry markers (the source frame where each phase starts). The animation is scaled per phase so the contact frame lands on the first active frame. The data drives the animation, never the reverse.
> - Hitstop pauses both sides' move timers and animators.
> - Add a debug view that colours characters by phase.
> - Migrate the existing `ComboConfig` (`player-combat`, including the dash attack) and `EnemyAttackTimeline` (`enemy-attack`) without changing the current feel.
> - Write the timing rules as EditMode tests, e.g. "enemy attack startup ≥ reaction frames + player dodge startup + margin". Reaction frames is a config value.
> - Out of scope: new moves, block/parry, reactions beyond what exists now.
> See `docs/design-doc.md` section 4.1.

After it is applied: make a **WebGL test build** and check the timing feels the same in the browser.

### 2. Hit reactions

> /opsx propose hit-reactions. Build on `combat-timing`.
> - One hit-resolution pipeline in plain C#, as ordered checks: invulnerable? → (reserved slot for guard/parry, not built) → poise → reaction. Propose whether it replaces or extends the current stun specs (`enemy-stun`, `player-stun`).
> - Reaction tiers as an enum: flinch and knockback now, built so stagger, knockdown and launch can be added later.
> - Per-character poise: hits below it cause no reaction. The Orc Destroyer gets high poise and acts as the Elite (only heavy hits make it react).
> - Hitstop value per attack.
> - v1 trade rule: a hit during an enemy's startup interrupts it unless the move has armor.
> - Out of scope: hitstun decay, knockdown, block/parry.
> See `docs/design-doc.md` section 5.1.

### 3. Attack tokens

> /opsx propose attack-tokens. Make crowds fair: an attack-token manager lets at most N enemies (config) be in wind-up at once, with a minimum gap (frames) between telegraph starts. Enemies without a token keep their distance or circle the player. Enemies off-screen in the isometric view never take a token. Plain C# logic with EditMode tests; extends `enemy-ai` and `enemy-attack`.

### 4. DMC-style dodge

> /opsx propose dodge-tuning. Make the existing dash (`player-dash`) a committed DMC-style dodge, not a Hades-style dash:
> - invulnerability window up front, then a recovery that can be punished;
> - attack recovery can be cancelled into a dodge through the cancel windows from `combat-timing`, but attack startup cannot;
> - review how the dash attack fits in.
> All values in frame data. Add a timing-rule test that the dodge's invulnerability can avoid every enemy attack when started within reaction time.

### 5. Heavy attack and animation trial

Install Blender MCP before this step.

> /opsx propose heavy-attack. Add a heavy (vertical) attack on right mouse: narrow hitbox, high damage, causes the knockback tier, makes the Elite react. Add a light → heavy finisher if the combo state machine allows it cleanly. Move data and logic first, with a placeholder clip.
> As part of this change, run an animation pipeline trial on the heavy attack clip:
> - (a) a library clip (Mesh2Motion or Mixamo) retimed only in Unity through phase markers;
> - (b) hybrid Blender: I set key poses (anticipation, contact, follow-through, recovery), you add in-betweens, retime to the frame data and export through Blender MCP.
> Compare them from the game camera, plus effort, license and how easy they are to redo after a timing change. Record the decision in `docs/ai-log.md` and each asset in `docs/assets.md`.

### 6. Playtest and tuning (checklist, no proposal)

- Fight waves 1–4. Note where telegraphs are unreadable, where stunlock happens, and where it feels sluggish.
- Tune only the config assets. Any rule change becomes a small spec change.
- Decide whether combat is OK enough to move on to presentation.

## Presentation

### 7. Character art

> /opsx explore character-art. My player and two orc models may be replaced by better generated ones. Plan a pipeline in Blender (through Blender MCP) that:
> - keeps the shared Humanoid skeleton so all clips keep working;
> - retopologizes or decimates to a WebGL-friendly triangle budget (propose one);
> - transfers skin weights;
> - keeps the weapon as a separate prop.
> Then propose a change for the first model.

### 8. Arena look

> /opsx explore arena-look. Plan a stylized visual pass for `FortArena` within WebGL limits: lighting, materials/shading, texture filtering for the Kenney kit, a few hero props, and optionally ground variation. Record tools and assets in `docs/assets.md`. Then propose the first change.

### 9. Release

> /opsx propose webgl-release. Produce the WebGL release build, an itch.io page (description, controls, credits from `docs/assets.md`) and a short gameplay clip. List the build settings and anything that differs from the editor.

## Later (only if time remains)

### Block and parry

> /opsx propose block-parry. Add a Royal Guard-style block and parry using the guard/parry slot reserved in the hit-resolution pipeline (`hit-reactions`). Block: hold to guard, chip damage or guard break (propose which). Parry: a short window at block start; success staggers the attacker and opens a punish window. All windows in frame data, with timing-rule tests (e.g. every enemy attack is parryable when reacted to within reaction time).

Next in the Later order: knockdown and get-up tier, hitstun decay, Ranged enemy, air attacks. Write their prompts when they come up.
