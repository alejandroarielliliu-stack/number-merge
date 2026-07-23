# Persistence

## Location and files

All physical data lives under `Application.persistentDataPath`:

- `number_drop_save.json`
- `number_drop_save.backup.json`
- `number_drop_settings.json`
- `number_drop_settings.backup.json`

No gameplay data uses `PlayerPrefs`.

## Game-save envelope

The current envelope format is version 1 and contains:

```text
FormatVersion
WrittenAtUtc
GameState
Checksum
```

`GameState` is the Domain `SerializableGameState`: board dimensions and tiles, score, current/next values, difficulty, merge mode, pending undo snapshot, remaining undo count, complete PCG32 state and increment, global/weekly records, ISO week, historical counters and next tile ID.

Every `BigInteger` is stored as an invariant-culture base-10 string. Scientific notation and fixed 32/64-bit conversions are not used. Structural validation rejects invalid decimal strings, invalid powers of two, duplicate IDs or positions, unstable gravity, an inconsistent game-over flag and an invalid RNG increment.

The checksum is SHA-256 over a canonical concatenation of format version, UTC timestamp and compact serialized state. It detects accidental modification/corruption; it is not an authentication mechanism.

## Atomic write and recovery

1. Serialize a pure DTO on the main thread.
2. Write UTF-8 without BOM to `<main>.tmp` with `WriteThrough`.
3. Flush the stream to disk and close it.
4. Atomically replace the main file while moving the previous valid main to backup.
5. Use a portable copy/delete/move fallback only when `File.Replace` is unavailable.

Before replacement, an invalid current main file is moved to a timestamped `*.corrupt.*.json` quarantine name. This preserves evidence and prevents a corrupt file from replacing a valid backup.

Loading tries the main file first and then the backup. Invalid files are quarantined and logged. If neither is valid, bootstrap creates a new session without terminating the application. A valid backup is not immediately written over the main file.

`SaveMigrationRegistry` currently supports the explicit envelope migration from version 0 to version 1. Unknown or future versions are rejected rather than guessed.

Settings use the same atomic/backup/checksum pattern. Invalid settings fall back to defaults: Normal difficulty, 60 FPS, shake/haptics/music/effects enabled, music volume 0.7 and effects volume 1.0.
