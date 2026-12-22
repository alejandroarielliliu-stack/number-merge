# Number Drop architecture

## Assembly direction

```text
Domain <- Application <- Presentation <- Editor
   ^          ^               ^
 Config   Infrastructure -----+
```

- **Domain** is the only authority for board occupancy, merge groups, gravity, score, generation and game over.
- **Application** owns `GameSession`, commands, records and the active deterministic random stream.
- **Infrastructure** owns validated atomic persistence and settings.
- **Config** contains authoring values only; it never contains live state.
- **Presentation** receives input, calls `SessionCoordinator`, consumes `TurnResult` and renders it.
- **Editor** creates/repairs assets and scenes, validates the project and captures visual checks.

Presentation does not keep a second logical board. `BoardView` only indexes rented `TileView` instances by `TileId`. `BoardView.Synchronize` is the recovery boundary: missing views are rented, existing views are corrected and orphans are returned to the pool from an authoritative `BoardState` or `BoardSnapshot`.

## Startup and composition

`Boot.unity` contains the single persistent `GameBootstrapper`. It validates `GameConfig`, loads settings/save data and constructs one immutable `GameRuntimeContext`. `Game.unity` contains only scene views and controllers. `GamePresentationController` waits for that context and receives every view through serialized setup references; it performs no per-turn global lookup.

## Turn flow

```text
press / keyboard
    -> GamePresentationController
    -> SessionCoordinator.TryDrop
    -> GameSession / Domain
    -> TurnResult
    -> AnimationCoordinator
       spawn -> landing -> wave merge -> wave gravity -> next wave
    -> BoardView.Synchronize(GameSession.Board)
    -> HUD / next tile / game over
```

The `TurnAnimationSequence` is a read-only projection of `TurnResult`. It preserves wave order and never discovers merges or gravity. If focus is lost or an animation is cancelled, Presentation skips catch-up and synchronizes directly to the already committed session.

## Input and overlays

`PresentationState` is the common gate for pointer and keyboard commands. Animation, pause, restart confirmation, settings and game over block board input. Pause does not rely on `Time.timeScale`; visual transitions use unscaled time. Overlay buttons call the same controller commands as keyboard shortcuts.

See [PRESENTATION.md](PRESENTATION.md), [INPUT.md](INPUT.md) and [UI_FLOW.md](UI_FLOW.md).

## V3: presentation, undo and audio

`GameSession` owns an ordered stack containing at most the 10 most recent complete playable
snapshots. The bounded stack is serialized with the current playable state, while historical
records remain outside snapshots. `SessionCoordinator` exposes drop/undo only; Presentation never
recalculates a turn.

On an accepted drop, `GamePresentationController` immediately reads the advanced `Current` and
`Next` values from the session and updates HUD/`NextTileView` before starting
`AnimationCoordinator`. The active view lives in `DropStagingArea`; `BoardView` converts its
actual center and scale into `AnimatedTileLayer`, providing the exact drop origin.

`AudioService` is the single SFX authority. It owns a fixed eight-voice `AudioSource` pool and
reads preloaded clips from `AudioClipCatalog`. `GameplaySfxController` reacts to landing and merge
impact events; `UiSfxController` reacts to explicit UI commands. Domain has no Unity audio
dependency and playback does not poll in `Update`.
