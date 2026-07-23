# UI flow

```text
Gameplay
 |- Pause -> Resume
 |        -> Settings -> Pause
 |        -> Restart confirmation -> Gameplay
 |- Restart confirmation -> Cancel -> Gameplay
 |                       -> Confirm -> restarted Gameplay
 |- Settings -> Gameplay
 `- Game over -> Settings -> Game over
              -> New game -> Gameplay
```

All overlays block board input through `PresentationState` and `SessionCoordinator.InteractionEnabled`. Pause cancels any partial visual animation, resynchronizes the committed session and does not reload scenes or destroy `GameSession`. Settings persist immediately; difficulty is labelled for the next game and never mutates an active session.
