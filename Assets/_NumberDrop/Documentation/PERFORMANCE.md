# Performance notes

- Tile views are pooled and prewarmed to the 40-cell maximum.
- No tile has `Update`, a permanent coroutine, a unique material or a physics body.
- Gameplay has no repeated `Find*`, LINQ, `GetComponent` in `Update`, `Invoke` or frame-count waits.
- Animation uses one coordinator coroutine, unscaled delta time and arrays only at turn boundaries.
- Noninteractive graphics have raycast disabled; animated cells do not use layout groups or content fitters.
- HUD strings are rebuilt only on state transitions or during the bounded score animation.

For Honor X7 profiling, measure main-thread UI rebuilds, TMP mesh generation during very large values, turn-boundary managed allocations, overdraw from translucent overlays and the first pool expansion. Validate both 60 FPS and 30 FPS settings on device; no device result is claimed in this Editor-only phase.
