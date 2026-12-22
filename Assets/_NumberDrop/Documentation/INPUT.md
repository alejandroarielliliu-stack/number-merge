# Input

## Pointer flow

`TouchInputController` is attached only to the transparent board input surface. A pointer that starts there claims one pointer ID, updates the selected column while dragging and submits at most one drop on release. Leaving the board hides the preview; cancellation, disable and focus loss clear the pointer without submitting.

Buttons and blocking overlays sit above the board raycast surface, so gestures starting on UI never reach it. `GamePresentationController` applies the final common gate, preventing races between touch, mouse and keyboard.

## Keyboard

- Left / A: previous column.
- Right / D: next column.
- Enter / Space: drop.
- U: undo.
- Escape: close the top overlay or toggle pause.
- R: open restart confirmation in a Development Build.

The preview uses the session's current tile and `BoardState.TryGetLandingPosition` only to show whether a column accepts a drop. The actual result still comes exclusively from `GameSession.Drop`.

## V3 staging continuity

Pointer drag moves `ActiveTileView` horizontally across the five centers in
`DropStagingArea`; its Y is stable. A valid release captures the visual center before the domain
command and uses that converted point as the drop animation origin. A full column runs a short
horizontal shake and returns to its selected center without changing Y, advancing RNG or adding
undo history. Cancellation/background clears the gesture and resynchronizes the active/next views.

Touch remains the production input path. Keyboard controls are retained as Editor/development
accessibility aids and are not required to play on Android.
