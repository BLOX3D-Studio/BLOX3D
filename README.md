# BLOX3D

## Level visual framing

`LevelVisualFrameManager` owns the runtime visual frame for every loaded level. When `GameManager` loads a level, the manager calculates the full X/Z bounds from the level start, goal, tiles, and special tiles, then uses that single bounds result for the background floor, grid overlay, and camera framing.

The background is intentionally oversized instead of tightly fitted:

```csharp
safeSize = Mathf.Max(300f, maxDimension * 8f);
```

For a cube floor, the manager scales it to `(safeSize, 0.2f, safeSize)`. For a Unity Plane mesh, it scales X/Z by `safeSize / 10f` because Unity planes are 10 world units by default. The floor is always positioned at the level bounds center, so large maps no longer drift away from the background.

The grid overlay is generated from the same center and `safeSize`. It is a single soft blue mesh with stable cell spacing, covers about two thirds of the safe floor, and never extends past the safe background. Legacy origin-locked grid objects are disabled at runtime so old scene rebuilds cannot show a second, misaligned grid.

The camera reads the same bounds through `CameraFollow.ConfigureLevelFrame`. Orthographic cameras use:

```csharp
orthoSize = Mathf.Clamp(maxDimension * 0.75f, 7.5f, 28f);
```

For maps wider than about 12 cells, the camera applies up to about a 30% close-in factor so late-game maps stay readable instead of feeling tiny on screen. The follow target blends player position toward the level center, so small levels are not excessively close and large levels pull back without losing the player. Perspective cameras use a matching distance clamp based on `maxDimension * 1.6f`.

Large backdrop wall and glow panels are treated as optional decoration. `LevelVisualFrameManager` disables the old fixed panels when present; the safe floor, dark background, soft stars, and subtle grid carry the scene without cluttering the puzzle area.

Use `Tools > Validate BLOX3D Levels` after level or visual framing changes. The validator now checks that bounds can be calculated, the safe background size uses the guaranteed formula, grid coverage stays inside the floor, and camera zoom remains within the safe range.

Especially test these levels after framing changes:

- Level 8 for the small-map minimum camera distance.
- Level 49 for late-game large-map background coverage.
- Level 51, Level 52, and Level 54 for wide/deep bounds and camera balance.
