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

## V3 flat tiles and staging

The shared tile sprite remains a square 1:1 silhouette with straight sides and a 10/64 corner
radius. Tile interiors now contain only the solid value color and centered number. The obsolete
`Highlight`/`TopEdge` child images and highlight style data were removed from prefab, active tile,
next tile and setup generation; an optional dark exterior shadow is the only allowed depth cue.

`DropStagingArea` is a dedicated Safe Area child directly above `BoardRoot`. `BoardLayout` is the
single source for all five column centers. At release, `BoardView.ConvertCenterToAnimatedLayer`
converts the active tile center between RectTransform spaces; the pooled falling tile is placed at
that exact coordinate before the staging tile is hidden. Diagnostic properties expose release Y,
drop-start Y and their difference.

The next preview changes synchronously after `SessionCoordinator.TryDrop` accepts the command and
before `AnimationCoordinator.Play`. Rejected drops leave active/next values and RNG unchanged.
Undo, restart, load, resume and cancel all call the same stable-view synchronization.

V3 merge timing is configurable in `AnimationConfig`: converge 0.136 s, result pulse 0.116 s,
post-impact delay 0 s, cascade gap 0.064 s and floating score 0.48 s. The merge visual core is
0.80 of V2 (0.252 s versus 0.315 s). Coroutines use `Time.unscaledDeltaTime`; impact events fire
at the same point as survivor value/color replacement and before gravity.
