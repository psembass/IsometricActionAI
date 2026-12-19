# Design

## Context

- Enemies move with a `NavMeshAgent`. Knockback moves the agent with `agent.Move`, so it stays on the NavMesh (`EnemyStun`, `KnockbackSlide`).
- The hurtbox and body colliders are children of the enemy's transform.
- Player hits reach enemies through `HitScanner`, as a `DamageInfo` that carries the stun, the hitstop and the knockback.
- The player's jump reaches 2.0 m. During the air combo the player hangs (`airAttackFallSpeed` 0).
- The plunge's slam hits when the player lands. Its hitbox reaches only about 0.3 m above the player's centre.

## Goals / Non-Goals

**Goals:**
- S launches.
- Air attacks keep a launched enemy up.
- The plunge brings it down.
- The enemy can't fight back while airborne.
- All of it is tunable and validated per enemy type.

**Non-Goals:**
- A new enemy animation clip for the airborne state (the death clip is reused).
- Launching from any move other than S.
- Steering the player's jump toward the launched enemy.
- Ground attacks that juggle.

## Decisions

### D1. Lift with the agent's base offset
- An airborne enemy's height is `NavMeshAgent.baseOffset`. The agent stays on the NavMesh, so pathing and knockback work as before, while the transform, model, hurtbox and colliders rise.
- Without an agent, the adapter adds the height to the transform's y.
- Alternatives:
  - disabling the agent and moving the transform: it loses the NavMesh, and the enemy must be placed back on it when it lands;
  - a rigidbody: that needs a physics setup, and physics doesn't respect hitstop.

### D2. Plain C# `AirborneMotion`
- States: Grounded, Rising, Hanging, Falling and Slamming.
- `Launch(height, riseSeconds, hangSeconds)` rises from the current height to `height` with an ease-out, then hangs.
- `Hold(seconds)` pauses a Falling or Hanging enemy at its current height for that long, never shorter than a hang already running. It does nothing when grounded.
- `Slam(speed)` falls at a constant speed.
- Falling uses the type's gravity from rest.
- `Tick(dt)` returns the new height and raises `Landed` when the height reaches 0.
- `Tick` is not called during the enemy's hitstop, so the motion freezes with the hit.

### D3. Hit fields
`AttackStepConfig` gains:
- `launchHeight` in metres (0 = no launch);
- `airHoldFrames` (0 = no hold);
- `slamsAirborne` (bool).

`DamageInfo` gains the matching optional fields `LaunchHeight`, `AirHoldSeconds` and `Slam`, which `HitScanner` passes through. `Health` ignores them, as it ignores knockback.

### D4. `EnemyAirborne` adapter
It is a component on each enemy. It listens to `HealthComponent.Damaged` and runs `AirborneMotion`.
- **Launch:** a non-lethal hit with a launch height, when the type's launch scale is above 0 and no Armor window is open (the same rule as knockback). The height is the hit's height times the launch scale.
- **Hold:** a hit with a hold while airborne.
- **Slam:** a hit that slams while airborne.
- **Landing:** sets the base offset back to 0.
- **Stun:** while airborne, it asks `EnemyStun` to keep the stun running until landing plus the landing stun. `EnemyStun` gets a method that extends the stun to at least a given time.

### D5. Death in the air
- A lethal hit while airborne switches the motion to Falling, with no hold.
- `EnemyDeath` waits for `EnemyAirborne` to report the landing before it records the start position of its sink.
- The death animation itself starts at once, as it does now.

### D5a. Airborne pose (playtest feedback)
- Both orcs have only their death clip lying flat, and no get-up clip.
- `EnemyAirborne` crossfades the animator by state name:
  - into `Launched` (the death clip forward, not looping, so it holds the flat last frame) when a grounded enemy is launched;
  - into `GetUp` (the same clip at a negative speed, entered at normalized time 0, which with a negative speed is the clip's last frame) when it lands alive;
  - back to `Idle` when the stun ends.
- The GetUp speed is set in the controller so the get-up lasts about the landing stun.
- `EnemyAirborne.IsDown` is true while airborne or getting up:
  - `EnemyHitFeedback` skips the Hit trigger while it is true;
  - `EnemyAirborne` also resets the Hit trigger when it starts the Launched pose, whichever handler ran first;
  - `EnemyDeath` skips the Die trigger while airborne.
- A dead enemy's fall ignores hitstop. On enemies the hitstop clock is advanced only by `EnemyAttack`, which turns off on death, so a killing blow's hitstop would otherwise never end.

### D6. Defaults

| Field | Value |
|---|---|
| S `launchHeight` | 2.0 m |
| S knockback | 0.5 m (was 1.5 m) |
| AirAttack1 and AirAttack2 `airHoldFrames` | 24 |
| Plunge `slamsAirborne` | true |
| Plunge hitbox | centre y 1.0, height 4.2 (from -1.1 to +3.1 around the player's centre) |
| Per type: launch scale | Assassin 1; Destroyer 0 (a heavy enemy: S still hits and knocks it back, but never lifts it) |
| Per type: rise | 18 frames |
| Per type: hang at the top | 0 frames (the ease-out rise already slows to a stop at the top; a 30-frame hang looked like the enemy was stuck) |
| Per type: fall gravity | 14 m/s² |
| Per type: slam speed | 20 m/s |
| Per type: landing stun | 45 frames (the length of the get-up) |

The player's jump to 2 m takes about 0.45 s. A launched enemy is in the air for about 0.85 s without hits (an 18-frame rise, then 2 m at 14 m/s²), and the air attacks' hitbox reaches about 1.9 m below the player, so a jump after S's hit still catches it on the way down.

### D7. Validation
Each of these is an error that names the config and the field:
- a negative launch height or hold;
- a non-positive rise, gravity or slam speed;
- a negative launch scale, hang or landing stun.

## Risks / Trade-offs

- **The enemy keeps its idle or run animation in the air**, apart from the hit animation each hit replays. This is acceptable for the blockout. Mitigation: a dedicated pose later.
- **Ground attacks may still reach a low airborne enemy**, depending on their hitbox heights. They hit it normally but don't hold it, so it keeps falling.
- **The taller plunge hitbox also hits ground enemies as before.** It only grows upward, so the ground area doesn't change.
- **`baseOffset` and `agent.Move` in the same frame.** Knockback moves the agent horizontally, and the base offset only changes the transform's height, so they don't fight. This needs checking in Play mode.
