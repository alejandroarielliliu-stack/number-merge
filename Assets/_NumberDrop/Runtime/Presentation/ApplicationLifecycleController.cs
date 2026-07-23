using System;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ApplicationLifecycleController : MonoBehaviour
    {
        private bool _paused;
        private bool _focused = true;

        public GameRuntimeContext Context
        {
            get
            {
                return GameBootstrapper.Instance == null ? null : GameBootstrapper.Instance.Context;
            }
        }

        public bool IsPaused { get { return _paused; } }
        public bool IsFocused { get { return _focused; } }
        public int ResumeCount { get; private set; }

        public void HandlePause(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            GameRuntimeContext context = Context;
            if (context == null) return;

            if (paused)
            {
                context.Sessions.SetInteractionEnabled(false);
                context.Saves.RequestSave(DateTime.UtcNow, false);
            }
            else
            {
                ResumeCount++;
                context.FrameRate.Reapply();
                if (_focused) context.Sessions.SetInteractionEnabled(true);
            }
        }

        public void HandleFocus(bool focused)
        {
            if (_focused == focused) return;
            _focused = focused;
            GameRuntimeContext context = Context;
            if (context == null || _paused) return;

            if (!focused)
            {
                context.Sessions.SetInteractionEnabled(false);
                context.Saves.RequestSave(DateTime.UtcNow, false);
            }
            else
            {
                context.FrameRate.Reapply();
                context.Sessions.SetInteractionEnabled(true);
            }
        }

        public void HandleQuit()
        {
            GameRuntimeContext context = Context;
            if (context != null) context.Saves.RequestSave(DateTime.UtcNow, true);
        }

        private void OnApplicationPause(bool paused)
        {
            HandlePause(paused);
        }

        private void OnApplicationFocus(bool focused)
        {
            HandleFocus(focused);
        }

        private void OnApplicationQuit()
        {
            HandleQuit();
        }
    }
}
