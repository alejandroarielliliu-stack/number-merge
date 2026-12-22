# Audio V3

Number Drop V3 contains 16 original short WAV effects generated deterministically by
`NumberDropProjectSetup` at 22.05 kHz, mono, PCM. They use synthesized sine/square tone mixtures,
short envelopes and no third-party samples:

- gameplay: drop start, landing, merge, cascade, large merge, invalid column, undo, restart,
  game over and new record;
- UI: press, overlay open, overlay close, confirm, cancel and option change.

Assets live in `Assets/_NumberDrop/Audio/SFX/`. Setup imports them decompressed, forces mono and
assigns them to `AudioClipCatalog`; runtime performs no `Resources.Load`.

`AudioService` is unique in `Game.unity` and owns eight pre-created 2D `AudioSource` voices.
Playback reuses the first free voice or safely steals the next one when saturated. It never
instantiates or destroys an audio object per cue. Pitch is clamped to 0.88–1.16; a very small
deterministic variation avoids repetition, and cascade waves add 0.045 per wave within that range.
Only one cue is emitted per `MergeWave`.

`GameplaySfxController` receives explicit drop, landing, impact, invalid, undo, restart, game-over
and record events. `UiSfxController` receives explicit button/overlay actions. The merge cue fires
at `AnimationCoordinator.MergeImpacted`, exactly when survivor value/color changes.

`AudioService` binds to `UserSettingsService.Changed`. `Effects Enabled` and `Effects Volume`
apply immediately and persist through the existing settings repository; disabling effects stops
current voices. Background/disable stops all effects, resume does not replay old cues. Music
settings remain persisted but no filler music was added.
