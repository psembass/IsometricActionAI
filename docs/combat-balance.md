# Combat balance guide

Which values change how hard the combat feels, ordered by how much difficulty each one moves.
Start at the top. The lower sections are for fine-tuning feel, not for difficulty levels.

All values live in ScriptableObject assets under `game/Assets/Data/`; select one in the Project
window and edit it in the Inspector. Times written in **frames** are 60 fps frames (60 = 1 second).
Values below are the current defaults (Normal).

There is no difficulty switch in the game yet. To build Easy or Hard today, duplicate the assets
below and swap them on the prefabs and scene objects. A single `DifficultyProfile` asset that
scales the tier 1 and 2 values at runtime is the natural next step (see the end of this page).

---

## Tier 1: the main difficulty dials

These four groups decide most of how hard a fight is. Change them first.

### 1. How many enemies attack, and how often: `Combat/EnemyAttackTokens.asset`

The crowd shares attack slots. Only slot holders may wind up and swing; everyone else circles.
This asset is the single strongest difficulty lever in the game.

| Field | Default | Effect | Easier | Harder |
|---|---|---|---|---|
| `maxAttackers` | 2 | Enemies allowed to commit to an attack at once | 1 | 3 |
| `minHitGap` | 0.7 s | Least time between two enemies' hits landing; stops simultaneous hits | 1.0 | 0.4 |
| `breathSeconds` | 0.9 s | After the player is hit, nobody starts an attack for this long | 1.2 | 0.5 |
| `behindEngageDelay` | 3 s | Extra wait for an enemy behind the player (cannot be blocked) | 5 | 1 |
| `minStartSpacing` | 0.45 s | Least time between two enemies starting a swing | 0.8 | 0.3 |

`frontArcDegrees` (150) should match the guard's `blockArcDegrees`; leave it alone.

### 2. How much a hit hurts: health and damage

The number of hits the player can take is what the player feels.

| Asset | Field | Default | Meaning |
|---|---|---|---|
| `Combat/PlayerHealthConfig` | `maxHp` | 100 | Player health |
| `Combat/OrcAssassinAttackConfig` | `damage` | 8 | Light orc hit: about 13 hits to kill the player |
| `Combat/OrcDestroyerAttackConfig` | `damage` | 25 | Heavy orc hit: 4 hits to kill the player |

For difficulty levels, prefer scaling enemy `damage` (for example ×0.6 Easy, ×1.5 Hard) over player
`maxHp`. This keeps the health bar's meaning stable.

### 3. How many enemies come: `Waves/FortArenaWaves.asset`

Four waves: 3 light, 5 light, then 3 light + 1 heavy, then 4 light + 2 heavy. Each entry has a
prefab, a `count` and optional spawn points. Also `firstWaveDelay` (2 s) and `betweenWaveDelay` (3 s,
the player's rest between waves).

More enemies mostly adds pressure through circling and feints, because tier 1 slots cap the attackers.
More heavy orcs adds more damage per mistake.

### 4. How fast the player recovers from a hit: `Combat/PlayerStunConfig.asset`

| Field | Default | Effect | Easier | Harder |
|---|---|---|---|---|
| `postHitInvulnerabilitySeconds` | 0.5 s | Invulnerable after a non-lethal hit | 0.8 | 0.2 |
| `maxStunSeconds` | 0.6 s | Longest the player is stunned by a hit | 0.4 | 0.8 |
| `immunitySeconds` | 1 s | Time after a stun before the player can be stunned again | 1.5 | 0.6 |

Each attack's own stun length is `playerStunFrames` in the enemy attack configs (light 18, heavy 30).

---

## Tier 2: the skill windows (how forgiving defence is)

These decide whether a skilled player can avoid damage. Widen them for Easy and narrow them for Hard,
but keep the enemy wind-ups readable (see the warning below).

| Asset | Field | Default | Effect |
|---|---|---|---|
| `Combat/PlayerGuardConfig` | `parryWindowFrames` | 9 | Frames before a hit in which a Guard press parries. 12-15 is forgiving; 6 is strict. |
| | `chipDamageFraction` | 0.2 | Share of damage that gets through a block (0 = perfect block) |
| | `blockArcDegrees` | 150 | Front arc that blocks |
| | `mashLockoutFrames` | 30 | Pressing Guard again within this gives no parry (anti-mash) |
| `Movement/PlayerMobilityConfig` | `invulnerabilityEnd` | 0.25 s | Dash invulnerability (from `invulnerabilityStart` 0) |
| | `dashCooldown` | 0.4 s | Time between dashes |
| Enemy attack configs | `swing.startupFrames` | 29 light / 48 heavy | Wind-up before the hit (the telegraph). Longer is easier to read. |
| | `cooldownFrames` | 36 / 72 | Rest after an enemy's swing before it may attack again |

**Warning: enemy wind-ups are protected by tests.** `Combat/CombatTimingRules.asset` sets
`reactionFrames` (18) and `marginFrames` (4). An EditMode test fails if any enemy wind-up is too short
to dodge on reaction. If you shorten `startupFrames`, run the EditMode tests. Shortening the telegraph
is a fairness change, not just a difficulty change.

When you change `startupFrames`, `activeFrames` or `recoveryFrames`, also move the matching hit window
in `swing.windows` (type 0 = hit) and the animation markers (`animation.active.sourceFrame`), or the
animation and the hitbox drift apart. Prefer the tier 1 dials.

---

## Tier 3: player power (how fast fights end)

Longer fights mean more time under pressure, so kill speed is also difficulty.

| Asset | Field | Default | Note |
|---|---|---|---|
| `Combat/OrcAssassinHealthConfig` | `maxHp` | 60 | One full 3-hit combo (45) plus a hit |
| `Combat/OrcDestroyerHealthConfig` | `maxHp` | 120 | About three full combos |
| `Combat/PlayerComboConfig` | `attack1/2/3 .hit.damage` | 10 / 10 / 25 | The finisher does most of the work |
| | `dashAttack.hit.damage` | 20 | |
| | `plunge.hit.damage` | 35 | Air slam, area hit |
| `Combat/PlayerGuardConfig` | `counterDamageMultiplier` | 1.5 | Damage bonus on the first attack after a parry (`counterWindowFrames` 45) |

Scale enemy `maxHp` for difficulty rather than player damage. Player damage values are tied to how
each move should feel relative to the others.

---

## Tier 4: crowd control (how much room the player gets)

These shape how well the player can push the crowd away. They affect difficulty, but they mostly
decide how combat feels.

| Asset | Field | Default | Effect |
|---|---|---|---|
| `Combat/PlayerComboConfig` | `*.stunFrames` | 30 / 30 / 48, dash 42, plunge 60 | How long a hit enemy is stunned |
| | `*.knockbackDistance` | 0.4 / 0.5 / 2.2, dash 2.5, plunge 2.5 m | Push-back on hit |
| `Combat/Orc*StunConfig` | `stunScale` / `knockbackScale` | light 1 / 1, heavy 0.5 / 0.5 | How much each enemy type resists stun and push |
| | `postStunDelaySeconds` | 0.5 / 0.3 | Pause before an enemy acts after a stun |
| `Combat/PlayerGuardConfig` | `parryStaggerFrames` | 72 | How long a parried enemy is staggered |
| | `holdOffFrames` / `holdOffRadius` | 60 / 8 m | After a parry, nearby enemies drop their wind-up and hold off |
| | `parryGraceFrames` | 30 | Other hits are deflected right after a parry |

---

## Tier 5: enemy behaviour and feel (not for difficulty levels)

`Combat/OrcAssassinAiConfig` and `Combat/OrcDestroyerAiConfig` hold movement (`moveSpeed`,
`attackRange`) and the **Crowd** section: ring distance, strafing, spacing, step-backs, feints and
taunts. These change how alive the crowd looks.

Only two of them noticeably change difficulty:
- `moveSpeed`: how fast enemies close in after a dash away;
- `feintChance`: more feints mean more false alarms for the parry.

Leave these alone when making difficulty levels:
- **Animation timing:** combo `windows` (chain timing), animation segment markers, crossfades and
  `inputBufferFrames`. They are about responsiveness, and changing them breaks animation sync.
- **Assists:** the dash magnet (`magnet*` in `PlayerMobilityConfig`) is an assist, not a difficulty dial.
  It is also a candidate for an accessibility option.
- **Presentation:** `EnemyHitFeedbackConfig`, `CameraFollowConfig` and `CameraShakeChannel`.

---

## Suggested difficulty presets

A starting point to play-test, not a tested final table.

| Value | Easy | Normal | Hard |
|---|---|---|---|
| `maxAttackers` | 1 | 2 | 3 |
| `minHitGap` | 1.0 | 0.7 | 0.4 |
| `breathSeconds` | 1.2 | 0.9 | 0.5 |
| `behindEngageDelay` | 5 | 3 | 1 |
| Enemy `damage` | ×0.6 | ×1 | ×1.5 |
| Enemy `maxHp` | ×0.8 | ×1 | ×1.3 |
| `parryWindowFrames` | 13 | 9 | 6 |
| `chipDamageFraction` | 0.1 | 0.2 | 0.35 |
| `postHitInvulnerabilitySeconds` | 0.8 | 0.5 | 0.3 |
| Waves | fewer heavy orcs | as is | +1 light orc per wave |

## Next step: a difficulty profile

Duplicating assets does not scale. A `DifficultyProfile` ScriptableObject would carry multipliers for
enemy damage, enemy health, attack slots, hit gap and breather, and parry window. Each system would read
its base asset and apply the active profile. Then Easy, Normal and Hard would be three small assets,
picked from a menu.
