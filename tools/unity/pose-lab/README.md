# Pose lab (plunge clips)

Authoring scripts for the hand-made plunge clips in `game/Assets/Art/Animations/Plunge/`.
They are not part of the Unity project: they run through the Unity MCP `script-execute` tool
(copied into `game/.ai-game-dev/snippets/` and passed with `include`).

- `PoseLab.cs`: clones `Player/CharacterModel` far below the level (no scripts, no animator),
  samples clips, poses bones with model-space rotations, aim and two-bone IK, renders side,
  front, iso and back views to PNG, and builds a generic `AnimationClip` from captured poses
  (local position and rotation of every bone).
- `PlungePoses.cs`: the three key poses on top of `Idle_Sword` frame 0: Raise (sword
  overhead in both hands, legs tucked), Dive (body pitched forward, sword leading
  forward-down, legs trailing) and Impact (kneeling crouch, sword driven into the ground).

Clips (30 fps):
- `Plunge_Rise`: Raise at 60 % arch, then full Raise at 0.2 s (held).
- `Plunge_Dive`: Dive held.
- `Plunge_Slam`: Impact 110 % at 0, 100 % at 0.1 s, 95 % at 0.4 s, back to Idle_Sword at 0.8 s.

Static fields do not survive between `script-execute` calls: call `Setup()`, do all the work,
and `Dispose()` in one snippet.
