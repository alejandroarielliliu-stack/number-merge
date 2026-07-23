# Android setup

`Tools > Number Drop > Build or Repair Project` applies the approved Android baseline:

| Setting | Value |
|---|---|
| Unity | 6000.5.4f1 |
| Render pipeline | Universal 2D |
| Input | New Input System |
| Company | Alejandro Li |
| Product | Number Drop |
| Identifier | `com.alejandroli.numberdrop` |
| Orientation | Portrait |
| Scripting backend | IL2CPP |
| Architecture | ARM64 only |
| Minimum API | 26 |
| Bundle version | 0.1.0 |
| Version code | 1 |

Build Settings contains only these enabled scenes in order:

1. `Assets/_NumberDrop/Scenes/Boot.unity`
2. `Assets/_NumberDrop/Scenes/Game.unity`

Use `Tools > Number Drop > Validate Project` before an Android build. A production signing keystore, store credentials, adaptive icons and final device QA are intentionally not configured in this structural phase.
