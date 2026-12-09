# Pose lab (plunge clips)

Authoring scripts for the hand-made plunge clips in `game/Assets/Art/Animations/Plunge/`.
They are not part of the Unity project: they run through the Unity MCP `script-execute` tool
(copied into `game/.ai-game-dev/snippets/` and passed with `include`).

- `PoseLab.cs`: clones `Player/CharacterModel` far below the level (no scripts, no animator),
  samples clips, poses bones with model-space rotations, aim and two-bone IK, renders side,
  front, iso and back views to PNG, and builds a generic `AnimationClip` from captured poses
  (local position and rotation of every bone).
- `PlungePoses.cs`: key poses on top of `Idle_Sword` frame 0, after the reference sheet:
  Windup (sword cocked over the right shoulder), Apex (both hands overhead, sword behind the
  head, legs tucked), Swing and Strike (the sword coming over and forward), Dive (hands at the
  hips, sword forward-down at -30 degrees, knees bent) and Impact (deep lunge, sword still at
  -30 degrees with its tip on the ground, not stabbed vertically).

Clips (30 fps):
- `Plunge_Rise`: Windup at 0, Apex at 0.2 s (held).
- `Plunge_Dive`: Apex 0, Swing 0.06 s, Strike 0.11 s, Dive 0.16 s (held to 0.3 s).
- `Plunge_Slam`: Impact 110 % at 0, 100 % at 0.1 s, 95 % at 0.4 s, back to Idle_Sword at 0.8 s.

Static fields do not survive between `script-execute` calls: call `Setup()`, do all the work,
and `Dispose()` in one snippet.
