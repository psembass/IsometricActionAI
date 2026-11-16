# Scope: Isometric Action Arena (Vertical Slice)

Budget: 4 weeks x 8 hrs/week = **32 hours**, one developer plus an AI assistant.
Rule of thumb: the Must list is sized at about 26 hrs, leaving about 6 hrs of buffer for bugs, debugging AI output and tuning.

## Must

| # | Item | Est. hrs |
|---|---|---|
| M1 | Project setup, Input System actions, folder and namespace structure | 2 |
| M2 | Isometric/top-down camera, free 3D movement, greybox arena | 3 |
| M3 | Combat core: light (horizontal) and heavy (vertical) attacks, 2-3 hit combo state machine (plain C#, EditMode tests) | 5 |
| M4 | Hitboxes, damage rules, knockback, hit-stop (EditMode tests on damage logic) | 3 |
| M5 | Dodge with invulnerability window | 2 |
| M6 | Two basic enemies (Grunt, Ranged) with AI state machines, telegraphs, stagger | 4 |
| M7 | One Elite enemy | 2 |
| M8 | Wave spawner and wave flow, win/lose, restart | 2 |
| M9 | Player HUD (player health, enemy health bars, wave counter) | 1.5 |
| M10 | Placeholder or free-pack art and audio, basic hit VFX and SFX | 2 |
| M11 | WebGL build, itch.io page, gameplay clip | 2 |
| | **Total** | **28.5** |

This is already tight. If week 2 or 3 slips, drop M10 down to primitives only before cutting any combat item.

## Should (only if Must is done and combat feels good)

- Gamepad bindings and a gamepad feel pass
- A special ability on a cooldown
- Extra combo branches (light-heavy variations)
- Generated textures, SFX or UI icons from AI tools, with the tool comparison written up
- Camera shake and extra juice on hits

## Could

- Air launcher and juggling
- Air attacks
- Linear level of about 5 minutes
- Generated or free rigged character models replacing greybox characters

## Won't (this slice)

- Block and parry
- Boss
- Menus, settings screen
- Save/load
- Loot, upgrades, inventory
- Co-op
- Minimap

## Week-by-Week Plan

| Week | Focus | Exit criteria |
|---|---|---|
| 1 | M1, M2, start M3 | Player moves in a greybox arena with an isometric camera, inputs go through Input System |
| 2 | M3, M4, M5 | Light and heavy combos, damage, knockback, hit-stop and dodge work against a training dummy, with EditMode tests passing |
| 3 | M6, M7, M8 | Full wave loop with Grunt, Ranged and Elite, win/lose and restart |
| 4 | M9, M10, M11 plus buffer | HUD, placeholder polish, WebGL build published, clip recorded |

## Risk Notes

- **Combat feel tuning** is the main time sink and can't be fully estimated, so it is protected by keeping Should items optional.
- **AI-generated code** needs review time. The estimates assume reviewing every diff.
- **WebGL build issues** surface late if only tested at the end, so do a test build at the end of week 1 and again in week 3.
- **Asset sourcing** can eat hours, so the cap is greybox plus free packs until week 4.

## Cut Order (if time runs short)

1. M10 art and audio: primitives and minimal SFX only
2. M7 Elite: reuse the Grunt with more HP and a modified attack
3. Ranged enemy: replace with a second melee variant
4. Never cut: movement, light/heavy combo, hit feedback, dodge, wave loop, WebGL build
