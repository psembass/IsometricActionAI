# Design

## D1. Where the hits come from
`HitstopHit.Apply` already compares HP before and after the hit. It now returns `true` when HP was removed. `HitScanner.Scan` sums those and returns the count. `PlayerHitDetector` raises `event Action<int> EnemiesDamaged` when the count is above 0. Enemy attacks ignore the return value. Only the player's detector feeds the meter, so an enemy hitting another target never counts.

## D2. Plain C# rules
`ComboMeter` (namespace `Game.Combat`) owns the count and the time of the last hit. It takes the time as a parameter (`AddHits(int hits, float now)`, `Tick(float now)`), so it is tested without a clock. `Break()` resets to 0. `Changed` is raised only when the count changes.

## D3. Timeout uses scaled game time
The view passes `Time.time`. Hitstop in this project is a per-character clock, not `Time.timeScale`, so hitstop does not stretch the timeout. A paused game (`timeScale` 0) also pauses the timeout.

## D4. View
`ComboMeterView` (namespace `Game.UI`) has serialized references to the player's `PlayerHitDetector`, `HealthComponent` and a `TMP_Text`, plus `timeoutSeconds` (3) and `minimumShown` (2). It subscribes in `Start`, calls `Tick` in `Update` and writes the text only when the count changes. A missing reference logs one error and hides the label.

## Defaults

| Value | Default |
|---|---|
| Timeout | 3 s |
| Shown from | 2 hits |
