using System;
using NumberDrop.Infrastructure;

namespace NumberDrop.Presentation
{
    public sealed class SaveCoordinator : IDisposable
    {
        private readonly GameSaveRepository _repository;
        private readonly SessionCoordinator _sessions;
        private readonly TimeSpan _debounce;
        private readonly bool _useDifficultySlots;
        private DateTime _lastRequestedAtUtc = DateTime.MinValue;
        private bool _savePending;
        private bool _disposed;

        public SaveCoordinator(
            GameSaveRepository repository,
            SessionCoordinator sessions,
            TimeSpan debounce,
            bool useDifficultySlots = false)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            if (debounce < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(debounce));
            _debounce = debounce;
            _useDifficultySlots = useDifficultySlots;
            _sessions.SessionChanged += HandleSessionChanged;
        }

        public int SaveAttemptCount { get; private set; }
        public bool HasPendingSave { get { return _savePending; } }

        public bool SaveNow()
        {
            ThrowIfDisposed();
            return PersistCurrentSession();
        }

        public bool RequestSave(DateTime utcNow, bool force)
        {
            ThrowIfDisposed();
            DateTime normalized = utcNow.ToUniversalTime();
            if (!force && normalized - _lastRequestedAtUtc < _debounce)
            {
                _savePending = true;
                return false;
            }
            _lastRequestedAtUtc = normalized;
            return PersistCurrentSession();
        }

        public bool FlushPending()
        {
            ThrowIfDisposed();
            return !_savePending || PersistCurrentSession();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _sessions.SessionChanged -= HandleSessionChanged;
            if (_savePending) PersistCurrentSession();
            _disposed = true;
        }

        private void HandleSessionChanged()
        {
            RequestSave(DateTime.UtcNow, false);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SaveCoordinator));
        }

        private bool PersistCurrentSession()
        {
            SaveAttemptCount++;
            bool saved = _useDifficultySlots
                ? _repository.SaveForDifficulty(_sessions.Session)
                : _repository.Save(_sessions.Session);
            _savePending = !saved;
            return saved;
        }
    }
}
