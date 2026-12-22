# Playable Presentation implementation report

## Implemented

- Responsive 5x8 uGUI board for the 432x960 reference resolution and portrait aspect ratios.
- Pooled `TileView` prefab with 40 prewarmed instances, `TileId` identity and deterministic visual recovery.
- Central BigInteger formatter, themed known values and deterministic fallback colors.
- Touch/mouse press-drag-release, keyboard controls and one shared command gate.
- TurnResult-driven drop, landing, merge, simultaneous gravity and cascade sequencing.
- Current/following tile, score, global/weekly records, difficulty and undo HUD.
- Undo resynchronization, restart confirmation, safe pause/resume, game over and settings overlays.
- Immediate persisted FPS, feedback, audio-placeholder and next-game difficulty settings.
- Board-only screen shake with exact position restoration.
- Idempotent scene/prefab setup, strict Presentation validation and five-resolution screenshot capture.

No normative Domain/Application rules were changed. The Pygame project remains untouched.

## Provisional seams

The generated rounded sprite, colors and typography are functional placeholders. Music/effects settings are persisted but no final audio assets or mixer are connected. Haptics are a safe setting seam with no Android adapter. Device profiling, APK generation, store signing and final art remain later phases.

## Validation

The validated delivery preserves the 45/12-test baseline and adds 20 EditMode plus 25 PlayMode tests. Final results are 65/65 EditMode and 37/37 PlayMode, with `BuildAll` passing twice, the strict Presentation validator passing, and all requested portrait captures inspected. Exact commands, dimensions and non-project batch diagnostics are recorded in [TESTING.md](TESTING.md).

## Number Drop V3

V3 removes the internal white highlight layer, introduces a visible drop staging lane with exact
release-to-fall coordinate conversion, advances the next preview synchronously on accepted drops,
stores the 10 most recent valid-turn snapshots for bounded undo, and adds 16 original generated SFX through a
fixed voice pool. Merge presentation timings are 20% shorter than V2 while preserving impact,
value-change, score, gravity and cascade order.

The setup command creates/repairs these structures idempotently, assigns audio assets, configures
Android 0.1.2/code 3 and never recreates `Highlight`, `TopEdge` or `UNDO ×1`.
