# Tasks

## 1. Death timeline (plain C#)

- [x] 1.1 Add `Game.Enemies.DeathTimings` (`LingerSeconds`, `SinkSeconds`, `SinkDistance`) with `Sanitize(out string error)` per design D1, in `Assets/Scripts/Enemies/`; verify with `DeathTimingsTests`: each negative or NaN field becomes 0 and is named in the error, and valid timings return no error and are unchanged
- [x] 1.2 Add `Game.Enemies.DeathSequence` (phases `Alive`/`Lingering`/`Sinking`/`Done`, `Begin`, `Tick` with overshoot carry, `SinkOffset`, `Finished` once) per design D1; verify with `DeathSequenceTests`: default timeline (still at T + 2.5 s, 0.3 m down at T + 3.0 s, 0.6 m down and Done at T + 3.5 s), sink distance 0 and sink time 0 each finish at T + 2.5 s with offset 0, all-zero timings finish inside `Begin`, one long tick crosses every phase, `Begin` twice keeps the schedule, `Tick` before `Begin` does nothing, `Finished` raised exactly once
- [x] 1.3 Run the full EditMode suite through MCP `tests-run`; verify every test passes, including the unchanged health, combo and hit tests, and record the count

## 2. Config assets

- [x] 2.1 Add `Game.Enemies.EnemyDeathConfig` ScriptableObject (`lingerSeconds = 2.5`, `sinkSeconds = 1.0`, `sinkDistance = 0.6`, `[Min(0)]`, tooltips, the linger tooltip saying it should be longer than the Death clip) with `ToTimings()`; verify it compiles and appears under Create → Game
- [x] 2.2 Create `Assets/Data/Combat/EnemyDeathConfig.asset` (defaults), `OrcAssassinHealthConfig.asset` (`maxHp = 60`) and `OrcDestroyerHealthConfig.asset` (`maxHp = 120`) through MCP, then check the console; verify the three assets exist with those values and the console is clean
- [x] 2.3 Add `EnemyHealthConfigTests` (loads both orc health assets with `AssetDatabase`, checks that both exist and the Destroyer's max HP is greater than the Assassin's); verify it passes in `tests-run`

## 3. Death adapter

- [x] 3.1 Add `Game.Enemies.EnemyDeath` per design D3: serialized references with one-time `Awake` fallbacks, trigger hash cached, disabled while alive, on `Died` turns off the hurtbox and body colliders, sets the trigger (or warns once with no animator), begins the sequence and enables itself; `Update` ticks and sinks the root; `Finished` calls the single `Despawn()` method that destroys the object; errors name the orc for a missing `HealthComponent`, a missing config and a sanitize error; verify it compiles with no `GetComponent`/`Find` outside `Awake` and no allocation in `Update` (code review)

## 4. Animator controllers

- [x] 4.1 In `OrcAssassin.controller` and `OrcDestroyer.controller`, add the trigger `Die` and an Any State → Death transition (condition `Die`, no exit time, 0.1 s, `canTransitionToSelf = false`, no transitions out of Death) through an MCP editor script using the `AnimatorController` API, then check the console; verify with a read-only MCP query that each controller has the parameter, the one transition with those settings, Idle still default, and that the console is clean

## 5. Prefabs and scene

- [x] 5.1 On the `OrcAssassin` prefab root, add `HealthComponent` (`OrcAssassinHealthConfig`), `Hurtbox` (team Enemy, health and colliders set to the root capsule) and `EnemyDeath` (references set explicitly, `EnemyDeathConfig`, trigger `Die`) through MCP, then check the console; verify with a read-only query that the root has the capsule plus exactly these three scripts and no rigidbody, and the console is clean
- [x] 5.2 Do the same on the `OrcDestroyer` prefab root with `OrcDestroyerHealthConfig`; verify the same way
- [x] 5.3 Query the two orc instances in `SampleScene` for overrides on the new components and for their distance from the Player spawn; if an override hides a prefab value or an orc is out of reach, report it and fix it through MCP (then check the console and save the scene); verify each instance shows the prefab values and stands at least 2 m from the other orc, so one swing hits one target (the scene has no training dummy)
- [x] 5.4 Update the `enemy-placeholder-assets`-era note in `docs/architecture.md` with an enemy section (HP assets, `DeathSequence`/`EnemyDeath`/`EnemyDeathConfig`, `Despawn()` as the pooling hook, "future AI must stop on `IsDead`"); verify the section is present

## 6. Hit feedback logic (plain C#)

- [x] 6.1 Add `Game.Enemies.HitFeedbackTimings` (flash time, flash colour, shake time, amplitude, frequency, push distance) with `Sanitize(out string error)` per design D9; verify with `HitFeedbackTimingsTests`: each negative or NaN field becomes 0 and is named in the error, and valid timings come back unchanged with no error
- [x] 6.2 Add `Game.Enemies.HitFlash` per design D8; verify with `HitFlashTests`: weight 1 at trigger, 0.5 at T + 0.05 s, 0 and inactive at T + 0.1 s, a re-trigger mid-flash restarts at 1, a flash time of 0 never activates, `Tick` before `Trigger` does nothing
- [x] 6.3 Add `Game.Enemies.HitShake` per design D8; verify with `HitShakeTests`: offset exactly zero at and after T + 0.15 s, size never above 0.13 m when sampled every 1 ms, the push part points along the given direction, no push with a zero direction, a re-trigger restarts the envelope, a shake time of 0 never activates
- [x] 6.4 Run the full EditMode suite through MCP `tests-run`; verify every test passes, including sections 1 to 5, and record the count

## 7. Hit feedback config, adapter and materials

- [x] 7.1 Add `Game.Enemies.EnemyHitFeedbackConfig` (defaults from design D9, `[Min(0)]`, HDR flash colour, tooltips) with `ToTimings()`, then create `Assets/Data/Combat/EnemyHitFeedbackConfig.asset` through MCP and check the console; verify the asset exists with the defaults and the console is clean
- [x] 7.2 Add `Game.Enemies.EnemyHitFeedback` per design D10 (cached references, trigger hash, property id and property block in `Awake`; disabled while idle; hit trigger only on non-lethal hits; `ResetTrigger` on `Died`; flash and shake on every damage notification; model offset through `InverseTransformVector`; restores the rest position, clears the property block and disables itself when done; errors name the orc for a missing `HealthComponent`, a missing config and a sanitize error); verify it compiles with no `GetComponent`/`Find` outside `Awake` and no allocation in `Update` (code review), and `EnemyDeath` is unchanged (`git diff` shows no edit to it)
- [x] 7.3 Turn on emission for the 21 materials in `Art/Materials/Enemies/` per design D11 through an MCP editor script, then check the console; verify with a read-only query that each has `_EMISSION` on and a black `_EmissionColor`, that no vendor material changed (`git status` under `Art/Thirdparty/` is clean), and that both orcs look the same in the Game view as before

## 8. Hit animator and prefabs

- [x] 8.1 In both orc controllers, add the trigger `Hit` and the transitions from design D7 (Idle, Move, Attack and Hit → Hit on `Hit`, no exit time, 0.05 s; Hit → Idle on exit time 1.0, 0.1 s) through an MCP `AnimatorController` script, then check the console; verify with a read-only query that each controller has both triggers, Death has no incoming transition other than Any State on `Die` and no outgoing one, and Idle is still the default
- [x] 8.2 Add `EnemyHitFeedback` to both orc prefab roots (references set explicitly: health, the `Model` animator and transform, every renderer under `Model`, `EnemyHitFeedbackConfig`, trigger `Hit`) through MCP, then check the console; verify with a read-only query that each root has the capsule plus exactly `HealthComponent`, `Hurtbox`, `EnemyDeath` and `EnemyHitFeedback`, and that the two `SampleScene` instances show the prefab values with no overrides on the new component
- [x] 8.3 Add the hit feedback to the enemy section of `docs/architecture.md` (`HitFlash`/`HitShake`/`EnemyHitFeedback`/`EnemyHitFeedbackConfig`, the explicit Hit transitions, emission on the orc materials, Hit being visual only until the AI change); verify the section is present

## 9. Play mode verification (you, in the editor)

- [x] 9.1 Kill the Assassin: open `SampleScene`, press Play, walk to the Orc Assassin, face it and do a full combo, then a second one; verify (HP is not shown in the Inspector, since `Health` is not serialized: ask the assistant to read `CurrentHp` through MCP while in Play mode) that it is at 15/60 after the first combo, dies on the second combo's Attack2, plays its death clip once, lies still for about 2.5 s, sinks for about 1 s and disappears from the Hierarchy
- [x] 9.2 Kill the Destroyer the same way; verify it is at 75/120 after one combo and 30/120 after two, dies on the third combo's Attack3, and is removed on the same timeline
- [x] 9.3 Hits on a dying orc: kill an orc and keep attacking it during the linger, then walk into its body; verify the HP stays at 0, the death clip does not restart, the removal time does not change, the player walks through the body, and the console shows no errors or warnings
- [x] 9.4 Tuning: with Play mode stopped, set `EnemyDeathConfig` linger to 5 and sink distance to 0, kill an orc; verify it stays 5 s and vanishes without sinking. Restore the defaults afterwards
- [x] 9.5 After both orcs are removed, swing where they stood; verify nothing is hit at the empty spots, no error or warning is logged, and the console is clean (the scene has no training dummy, so there is no other target to hit)
- [x] 9.6 Hit feedback per swing: in Play mode hit an orc with one full combo while watching it; verify that each of the three attacks gives exactly one white flash, one short shake leaning away from the player, and a restart of its hit clip, that it returns to idle after the last hit, and that its collider (Scene view, Gizmos on) does not move
- [x] 9.7 Lethal hit and dying orc: kill an orc, then keep hitting it during the linger; verify the lethal hit flashes and shakes once and goes straight into the death clip with no hit clip, and that later swings give no flash, shake or hit clip
- [x] 9.8 Feedback tuning: with Play mode stopped, set `EnemyHitFeedbackConfig` shake time to 0, then flash time to 0, hitting an orc after each; verify only the matching effect disappears, and that a hit with the flash back on still makes the orc look exactly as before once it fades. Restore the defaults afterwards
- [x] 9.9 Append the task entry to `docs/ai-log.md` (what was done, what you corrected, what is unsure); verify the entry is present

## Workflow follow-up

- After the Play mode checks pass, sync the deltas and archive the change (`openspec-archive-change`).
