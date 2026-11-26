# Design

## Context

Hit detection (`PlayerHitDetector`) overlaps one static box per attack, placed in the player's local space, on every frame in which that attack's hit window was open. A target inside the box is damaged the first frame the window opens. So the time damage lands is `hitWindowStart`, and the position of the box decides which targets can be hit at all. See proposal.md for why this feels wrong.

Measured on the real assets (sword tip = farthest vertex of the sword mesh from the grip, sampled at 60 Hz, in the player's local space, z forward, origin at the middle of the body capsule, so the floor is about 1 m below):

| Attack | Clip played | Blade tip passes z = 1.0 m | Peak reach (z) | Back under z = 1.0 m | Current window |
| --- | --- | --- | --- | --- | --- |
| 1 | `Sword_Regular_A`, 0.375 s | about 0.23 s | 1.66 at 0.25 s | about 0.29 s | 0.10 to 0.20 s |
| 2 | `Sword_Regular_B`, 0.458 s | about 0.24 s | 1.75 at 0.25 to 0.27 s | about 0.29 s | 0.12 to 0.25 s |
| 3 | `Sword_Regular_C`, 1.667 s (attack 0.75 s plus its own recovery) | about 0.65 s | 1.89 at 0.68 s | stays near 0.85 to 1.2 until the clip ends | 0.25 to 0.45 s |

- Attacks 1 and 2: the current windows open while the tip is still behind the player (z about -0.7 to 0.0) and Attack1's window closes before the strike starts. Damage lands about 0.12 s too early.
- Attack3: the clip winds up for about 0.6 s, with a small forward move at 0.1 to 0.3 s that the old window sat on, then strikes at 0.65 to 0.75 s. Damage lands about 0.4 s too early. This is the case the user noticed.
- Height: the strikes run from about 1.05 m below the origin (floor) to 0.2 m above it, but the boxes are centred 1 m above the origin, which is about 2 m above the floor and above an orc's head. They overlap an orc only at its top, which hides the problem when testing.
- The lunge (Attack1 and 2: 0.3 m in 0.1 s, Attack3: 0.5 m in 0.15 s) finishes before the contact, and the box moves with the player, so it needs no allowance.

## Goals / Non-Goals

**Goals:**
- Damage, hit clip, flash and shake land within about one animation frame (0.03 s) of the visible contact on every attack.
- The boxes cover where the blade actually travels and stop at its reach.
- The result stays tunable in `PlayerComboConfig` in Play mode, and a test keeps the windows honest.

**Non-Goals:**
- A weapon-attached collider or swept check (option 2 in the discussion). It stays available if box timing proves not enough.
- Any new hit-detection code, new config fields or changes to the combo timeline.
- Changing animations, durations, chain windows, lunges or damage.
- Per-target timing (a target at the edge of the box is still hit when the window opens).

## Decisions

**D1: Window start is when the tip passes about 1 m in front of the player, end is when it is back under 1 m.**
The static box means damage lands at the window start, so the start is the moment that must look like contact. About 1 m is where an orc's near surface typically is (capsule radius 0.4, centre about 1.5 m away after the lunge). Alternatives: peak reach (too late for orcs nearer than 1.5 m, which then look hit late), or the very first forward motion (the current problem).
Starting values: Attack1 0.23 to 0.29 s, Attack2 0.24 to 0.29 s, Attack3 0.655 to 0.74 s. Attack3 ends at 0.74 s because its attack state ends at 0.75 s and a window may not exceed the duration; the rest of its swing plays in the recovery and cannot hit, which is acceptable because the first 0.1 s of the strike already covers the contact.

**D2: Boxes are lowered and capped at the blade's reach.**
Starting values (local space, x right, y up from the capsule middle, z forward):
- Attacks 1 and 2: centre (0, -0.35, 1.1), size (1.8, 1.5, 1.4). Covers y from -1.1 to 0.4 (floor to chest) and z from 0.4 to 1.8, just beyond the tips' 1.66 and 1.75.
- Attack3: centre (0, -0.5, 1.3), size (2.4, 1.2, 1.8). Covers y from -1.1 to 0.1 (the slam is low), z from 0.4 to 2.2, just beyond the 1.89 reach, and x ±1.2 for the sweep from 1.7 to -0.9.
The depth caps make a 3.0 m target unreachable (with the lunge, Attack1 reaches 2.1 m) while orcs spawned at 2.5 m need a step forward, which is the intended spacing.
Alternative: keep the old boxes and only move the times. Rejected: the boxes sit above the orcs' heads and would not match the blade's path.

**D3: A test pins the windows to the measured intervals.**
`PlayerComboConfigTests` loads the asset and asserts, per attack: the window start lies within 0.03 s before the blade's 1.0 m crossing time and the window end is after the start and not past the duration; the box's lower edge reaches below the origin (covers the blade's strike height); and `ToTimings()` validates. The crossing times are constants in the test, taken from this measurement, with a comment on how to remeasure. If someone retunes in Play mode and keeps the result, the test fails with the attack's name, and the constants are updated with the new measurement in the same change.
Alternative: no test (config only). Rejected: this is exactly how the placeholder values went unnoticed.

**D4: The measurement is an MCP editor script, not committed.**
It instantiates the player model in a preview scene, samples each clip with `AnimationClip.SampleAnimation`, and reads the sword tip in the player's local space. The method and numbers are written into `docs/architecture.md` so it can be repeated if the animations change.

## Risks / Trade-offs

- [Static box, not a sweep: a target at the box's near edge is hit when the window opens, before the tip reaches it] → The window opens at 1 m, and the near edge is 0.4 m, so a target hugging the player is hit up to about 0.03 s early, below one frame of the clip. Accepted.
- [State-machine time and the animator drift apart] → The crossfade into an attack is 0.05 s from the attack's start, so the clip plays from its start with a blend, not offset. Verify in Play; tune the window by ±0.03 s if it looks off.
- [Measured on the player at its scene scale (1.02) with the tip as the farthest mesh vertex] → If the model or sword changes, remeasure (D4).
- [Boxes now cover the floor-level strike, so low targets are hit that were not before] → Intended. Nothing in the scene other than orcs has a hurtbox.
- [Attack3's window ends at 0.74 s, before the clip's slam finishes] → The second half of the slam cannot hit. A target hit by the first 0.1 s of the strike is already damaged once per swing, so only a target stepping in late would be missed.
