# Testing

## Test inventory

- Existing EditMode baseline: 45 Domain/Application/Infrastructure tests.
- Presentation EditMode: 20 tests for formatting, layout, command state and animation ordering.
- Existing PlayMode baseline: 12 bootstrap/lifecycle tests.
- Presentation PlayMode: 25 view, pool, synchronization, overlay, cancellation and layout tests.

Run EditMode and PlayMode from **Window > General > Test Runner**. When the main editor is open, batch validation must use an exact temporary project copy:

```powershell
Unity.exe -batchmode -nographics -projectPath <copy> -runTests -testPlatform EditMode -testResults <edit-results.xml>
Unity.exe -batchmode -nographics -projectPath <copy> -runTests -testPlatform PlayMode -testResults <play-results.xml>
```

The Unity Test Framework exits the batch process when the run completes. Avoid an
explicit `-quit` here: after a script/domain recompile Unity 6 can honor it before
the test runner writes its XML result.

Project entry points:

```text
NumberDrop.Editor.NumberDropProjectSetup.BuildAll
NumberDrop.Editor.NumberDropProjectValidator.ValidateAllBatch
NumberDrop.Editor.NumberDropVisualValidation.CaptureScreenshotsBatch
```

Idempotence validation executes `BuildAll` twice, then checks component counts, serialized references, prefab validity, canvas scaler, scene names and Android settings. Visual captures cover 432x960, 720x1600, 1080x2400, 1080x2340 and 1440x3200.

## Validated delivery - 2026-07-22

- EditMode: 65 total, 65 passed, 0 failed, 0 skipped (45 baseline + 20 Presentation).
- PlayMode: 37 total, 37 passed, 0 failed, 0 skipped (12 baseline + 25 Presentation).
- `BuildAll`: passed twice consecutively on an exact project copy.
- `ValidateAllBatch`: passed after the second setup run.
- Visual validation: all five requested gameplay resolutions plus the 1080x2340 pause overlay were captured and inspected; PNG dimensions match their filenames exactly.
- Project code: no compiler errors, assertion failures, null-reference errors or missing-reference errors in the successful runs. Unity emitted non-project licensing/asset-worker shutdown diagnostics in batch mode.
- One validator process crashed natively in Unity's `TcpMessagingSession` after already reporting success; an immediate clean retry repeated the validation, exited normally and returned code 0. No Number Drop stack frame was involved.

## V3 validation scope

The V3 suites add coverage for ten consecutive undo operations, deterministic replay, branch
semantics, game-over undo, multi-snapshot save/load, corrupt-history rejection/backup, exact
staging column centers, immediate real-next synchronization, zero release/start delta, invalid
horizontal-only feedback, fixed audio pool, 16 assigned cues and configurable 20% faster merges.

Final counts, setup hashes, portrait capture paths, motion-video path and APK checks are written
here after the automated validation run; earlier V2 counts above remain historical evidence.
