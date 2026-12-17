# Tasks

## 1. Hit data (plain C#)
- [x] 1.1 `AttackStepConfig`: `launchHeight`, `airHoldFrames` and `slamsAirborne`. `ComboTimings` validates negative values (D3, D7).
- [x] 1.2 `DamageInfo`: optional `LaunchHeight`, `AirHoldSeconds` and `Slam`. `HitScanner` and `PlayerHitDetector` pass them from the step.
- [x] 1.3 EditMode tests: validation, and the fields reaching `DamageInfo`.

## 2. Airborne motion (plain C#)
- [x] 2.1 `AirborneMotion`: Launch, Hold, Slam, gravity fall, landing event (D2).
- [x] 2.2 `EnemyStunSettings` and `EnemyStunConfig`: the airborne tuning and its sanitizing (D7).
- [x] 2.3 EditMode tests: one per enemy-airborne scenario that runs without a scene.

## 3. Adapters
- [x] 3.1 `EnemyAirborne`: listens to damage, applies the launch, hold and slam rules, drives `baseOffset`, and freezes during hitstop (D1, D4).
- [x] 3.2 `EnemyStun`: keeps the stun running until landing plus the landing stun.
- [x] 3.3 `EnemyDeath`: the sink waits for the landing (D5).

## 4. Content (through MCP, with a console check after each)
- [x] 4.1 `PlayerComboTreeConfig`: S launches 2.0 m with a 0.5 m knockback, the air moves hold 24 frames, the plunge slams with a taller hitbox (D6).
- [x] 4.2 Orc stun configs: airborne defaults.
- [x] 4.3 Add `EnemyAirborne` to the Assassin and Destroyer prefabs.

## 5. Verify and document
- [x] 5.1 EditMode tests green.
- [ ] 5.2 Play mode: S launches an orc, jump plus the air combo juggles it, the plunge slams it, it lands and stays stunned briefly, and a kill in the air falls before sinking. Scripted check done (launch, hold, landing stun, slam, death fall on a spawned Assassin, hits applied from code); the owner's check with real jumps and air-combo hitboxes is still open.
- [x] 5.3 `docs/ai-log.md`.

## 6. Playtest feedback
- [x] 6.1 A corpse killed in the air falls: a dead enemy's fall ignores hitstop. Test.
- [x] 6.2 Flat airborne pose: `Launched` and `GetUp` states on both orc controllers (through MCP); `EnemyAirborne` crossfades and `IsDown`; `EnemyHitFeedback` and `EnemyDeath` skip their triggers; landing stun 45 frames.
- [ ] 6.3 Owner Play mode check: launched orcs lie flat, get up after landing, and a kill in the air drops the corpse.
