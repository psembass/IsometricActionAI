# Design

## Context

`FortArena`'s `Main Camera` is orthographic (size 6.95), rotated (45, 45, 0), and has no script. At 16:9 it shows about 24.7 m across and 13.9 m up the screen; because of the 45 degree pitch, 1 m of ground toward screen-up covers only 0.71 m of screen. `PlayerMovement` reads only the camera's yaw (`cameraTransform.eulerAngles.y`), and moves the player through a `CharacterController` in `Update`. Cinemachine is not installed (only the MCP bridge for it is). Motivation: see proposal.md. Requirements: see `specs/camera-follow/spec.md`.

## Goals / Non-Goals

**Goals:**
- All follow maths in a plain C# solver driven by EditMode tests, one test (or more) per spec scenario that can be checked without a scene.
- A thin `MonoBehaviour` that only reads the player transform, feeds the solver, and writes the camera position.

**Non-Goals:**
- Perspective cameras. The solver assumes orthographic projection.
- A general camera system (priorities, blending between cameras, shake). Shake can later be added as an offset on top of the solver's output.

## Decisions

### 1. Own solver instead of Cinemachine
Cinemachine 3's Position Composer and Confiner give dead zone, hard limit, damping, look-ahead and bounds out of the box. It is not used because it is a new package (AGENTS.md: ask first), its logic lives in components that EditMode tests cannot drive, and the behaviour here is about 150 lines. If later work needs blending or shake channels, switching to Cinemachine is a contained change: the config values map almost one to one onto Position Composer settings.

### 2. Work in screen-plane metres
The solver gets the camera's right vector and its forward vector flattened onto the ground, plus the pitch. A ground offset `d` from the view centre becomes a screen offset `(x, y) = (dot(d, right), dot(d, forwardFlat) * sin(pitch))` in metres, and the view's half-extents are `(orthoSize * aspect, orthoSize)`. Dead zone and hard limit are given as fractions of the view, so they keep meaning the same thing if the orthographic size or window shape changes. All per-axis logic (dead zone, damping, hard limit) runs on these two screen axes, which is what makes "the player stays within 0.35 of the view" exact rather than approximate. Results are converted back to a ground-plane view centre.

Alternative: run on world X/Z. Rejected: with a 45 degree yaw the world axes are diagonal on screen, so a box dead zone in world space is a diamond on screen and the hard limit would not match the screen edge.

### 3. Order of operations in one step
1. Ground position `p` = player position with Y replaced by the fixed ground height (captured at start). This is why jumps do not move the camera.
2. Look-ahead: target lead = player horizontal velocity / full speed * look-ahead distance, clamped to the look-ahead distance (a 13 m/s dash gives the same lead as running). Velocity is the frame's position delta / dt, so the camera needs nothing from the player scripts. The current lead eases toward the target with a critically damped spring using the look-ahead smoothing time.
3. Tracked point = `p` + lead. Per screen axis: if the tracked point is outside the dead zone around the current view centre, the desired centre is the one that puts it on the dead zone edge; otherwise the desired centre is the current one.
4. The view centre eases toward the desired centre per axis with a critically damped spring (damping time), with the step clamped so it never passes the desired centre (no overshoot).
5. Hard limit: per axis, if the real player position `p` (no lead) is beyond the hard limit, push the centre just enough to bring it back.
6. Level bounds: clamp the centre's X and Z into the bounds rectangle. Last, so it wins over everything above (spec: bounds take priority).

With `dt = 0` (paused) steps 2 and 4 do nothing and the velocity is treated as zero, so the camera holds still.

Alternative to the spring: `Vector3.SmoothDamp`. Not used because it couples the axes and is harder to pin exactly in tests; a per-axis spring with an explicit no-overshoot clamp is easy to test frame by frame.

### 4. Camera position from the view centre
Camera position = view centre - camera forward * a fixed distance (the distance from the saved camera to its own ground point at start). With orthographic projection the distance does not change the image; keeping it constant keeps the existing clip planes valid.

### 5. Where the values live
`CameraFollowConfig` (`ScriptableObject`, `Assets/Data/Camera/CameraFollowConfig.asset`) holds dead zone, damping, look-ahead distance, full speed reference (6 m/s), look-ahead smoothing and hard limit. Level bounds are per scene, so they are serialized fields on the `CameraFollow` component (centre and size of a ground rectangle), drawn as a gizmo in the Scene view. Validation is a plain C# function returning the first invalid field name, used by the component and by tests.

Starting values: dead zone 0.1 x 0.1, damping 0.25 s, look-ahead 1.5 m, smoothing 0.5 s, hard limit 0.35 x 0.35. FortArena bounds start at a centre of (0, 0) and a size of about 14 x 14 m, then are tuned by screenshot so the walls are fully visible at each edge and little water shows. Final values: the user checked the walls in Play mode and accepted the starting values, so FortArena keeps a centre of (0, 0) and a size of 14 x 14 m.

### 6. Update timing
`CameraFollow` runs in `LateUpdate`, after `PlayerMovement` has moved the player in `Update`, using `Time.deltaTime`. It caches the player transform and the `Camera` in `Awake`; no lookups per frame. In `Start` it snaps: view centre = clamped player ground position, lead = 0. Missing config, missing player or a non-orthographic camera log an error naming the camera object and disable following.

## Risks / Trade-offs

- [The low-res kit textures shimmer while an orthographic camera moves by sub-pixel amounts] → Accept for now; pixel snapping is a separate change if it bothers in play.
- [Hard-limit pushes can look abrupt during long dashes] → The defaults leave 0.25 of the view between dead zone and hard limit, so a 4 m dash only reaches it from an already off-centre start. Tune in play.
- [Look-ahead from raw frame deltas is noisy at low frame rates or on collisions] → The look-ahead spring filters it; the dead zone absorbs the remaining wobble.
- [Bounds tuned for 16:9 show more water at wider aspect ratios] → Accept; WebGL canvas is fixed at 16:9 for the slice.
- [`Game.Camera` would hide `UnityEngine.Camera` inside `Game.*` code] → Namespace and folder are `Game.Cameras` / `Cameras`.
