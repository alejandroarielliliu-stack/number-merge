# Presentation

## Board and pool

`BoardLayout` calculates floating-point cell size and position from `BoardConfig`, margins, spacing and the current `RectTransform`. `BoardView` owns no rules: its dictionary only maps domain `TileId` values to visual instances. The pool prewarms 40 views (the board maximum), can grow, and resets scale, alpha, parent and identity before reuse.

`Synchronize` is intentionally idempotent and is called after load, undo, restart, animation completion and interruption. It is the only required recovery operation.

## Animation contract

`AnimationCoordinator` reads, in order:

1. `TurnResult.Spawn` for the continuous drop and landing pulse.
2. Every `MergeWave.GetMerges()` for absorbed convergence and survivor value/color replacement.
3. Every `MergeWave.GetGravityMovements()` for simultaneous movement to exact recorded destinations.
4. `TurnResult.After` for final correction.

No Physics2D, alternate flood fill, gravity calculation or score accumulation exists in Presentation. Score interpolation uses authoritative start/end values and is corrected from `GameSession` when the turn ends.

## Visual strategy

Values through six decimal digits are shown in full. Larger values use trimmed K/M/B/T/Q suffixes; still larger values use three significant digits and decimal scientific notation, without converting the `BigInteger` to floating point. TMP auto-sizing keeps text within the tile.

The current look is provisional: one generated white rounded nine-slice sprite, tint colors from `VisualTheme`, translucent panels and centered TMP labels.
