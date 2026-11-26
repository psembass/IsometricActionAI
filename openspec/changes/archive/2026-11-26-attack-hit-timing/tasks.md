# Tasks

## 1. Retune the combo configuration

- [x] 1.1 Add `PlayerComboConfigTests` in `Assets/Tests/EditMode/Combat/` per design D3 (loads `PlayerComboConfig.asset`; per attack the window start lies within 0.03 s before the blade's 1.0 m crossing time (Attack1 0.228 s, Attack2 0.238 s, Attack3 0.652 s), the window end is after the start and not past the duration, the box reaches below the player origin, and `ToTimings()` validates); verify it fails against the current asset (windows 0.10 to 0.20 s, 0.12 to 0.25 s, 0.25 to 0.45 s) with a message naming each attack
- [x] 1.2 Through an MCP editor script set the three attacks' hit values in `PlayerComboConfig.asset` per design D1 and D2 (windows 0.23 to 0.29, 0.24 to 0.29, 0.655 to 0.74 s; boxes centre (0, -0.35, 1.1) size (1.8, 1.5, 1.4) for Attacks 1 and 2, centre (0, -0.5, 1.3) size (2.4, 1.2, 1.8) for Attack3; damage 10, 10 and 25, every other field unchanged), then check the console; verify with a read-only query that the asset holds those values and nothing else changed, and the console is clean
- [x] 1.3 Run the full EditMode suite through MCP `tests-run` with the editor out of Play mode; verify every test passes, including the new `PlayerComboConfigTests` and the 185 existing tests, and record the count
- [x] 1.4 Add the measurement (method, the table of crossing times and reach, the new values) to the hit-detection section of `docs/architecture.md`; verify the section is present

## 2. Play mode verification (you, in the editor)

- [x] 2.1 Select the Player in Play mode with Gizmos on and swing at an orc standing 1.5 m away (walk in until the Scene view shows the orc about one sword length ahead); verify the red box appears only as the sword comes down on the orc, and the orc's flash, shake and hit clip start when the blade touches it, on Attack1, Attack2 and Attack3 (Attack3 after its long wind-up)
- [x] 2.2 Swing from the orcs' spawn distance (2.5 m) and from 3 m; verify that an orc at 3 m takes no hit, and at 2.5 m you hit it only after stepping in (or by the lunge), not from far away
- [x] 2.3 If a swing still feels early or late, change that attack's Hit Window Start or End in `PlayerComboConfig` by 0.02 to 0.03 s and swing again; verify, and tell the assistant the final values so the test constants and design are updated
- [x] 2.4 Append the task entry to `docs/ai-log.md` (what was done, what you corrected, what is unsure); verify the entry is present

## Workflow follow-up

- After the Play mode checks pass, run the Play checks of `enemy-health-death` (its section 9) with the new timing, then sync the delta into `openspec/specs/hit-detection/` and archive both changes (`openspec-archive-change`).
