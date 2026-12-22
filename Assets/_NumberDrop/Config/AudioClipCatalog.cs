using System;
using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    public enum SfxCue
    {
        DropStart,
        Landing,
        Merge,
        Cascade,
        MergeBig,
        Invalid,
        Undo,
        Restart,
        GameOver,
        NewRecord,
        UiPress,
        OverlayOpen,
        OverlayClose,
        Confirm,
        Cancel,
        OptionChanged
    }

    [Serializable]
    public sealed class AudioClipCatalog
    {
        [SerializeField] private AudioClip dropStart;
        [SerializeField] private AudioClip landing;
        [SerializeField] private AudioClip merge;
        [SerializeField] private AudioClip cascade;
        [SerializeField] private AudioClip mergeBig;
        [SerializeField] private AudioClip invalid;
        [SerializeField] private AudioClip undo;
        [SerializeField] private AudioClip restart;
        [SerializeField] private AudioClip gameOver;
        [SerializeField] private AudioClip newRecord;
        [SerializeField] private AudioClip uiPress;
        [SerializeField] private AudioClip overlayOpen;
        [SerializeField] private AudioClip overlayClose;
        [SerializeField] private AudioClip confirm;
        [SerializeField] private AudioClip cancel;
        [SerializeField] private AudioClip optionChanged;

        public AudioClip Get(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.DropStart: return dropStart;
                case SfxCue.Landing: return landing;
                case SfxCue.Merge: return merge;
                case SfxCue.Cascade: return cascade;
                case SfxCue.MergeBig: return mergeBig;
                case SfxCue.Invalid: return invalid;
                case SfxCue.Undo: return undo;
                case SfxCue.Restart: return restart;
                case SfxCue.GameOver: return gameOver;
                case SfxCue.NewRecord: return newRecord;
                case SfxCue.UiPress: return uiPress;
                case SfxCue.OverlayOpen: return overlayOpen;
                case SfxCue.OverlayClose: return overlayClose;
                case SfxCue.Confirm: return confirm;
                case SfxCue.Cancel: return cancel;
                case SfxCue.OptionChanged: return optionChanged;
                default: return null;
            }
        }

        public void Set(SfxCue cue, AudioClip clip)
        {
            switch (cue)
            {
                case SfxCue.DropStart: dropStart = clip; break;
                case SfxCue.Landing: landing = clip; break;
                case SfxCue.Merge: merge = clip; break;
                case SfxCue.Cascade: cascade = clip; break;
                case SfxCue.MergeBig: mergeBig = clip; break;
                case SfxCue.Invalid: invalid = clip; break;
                case SfxCue.Undo: undo = clip; break;
                case SfxCue.Restart: restart = clip; break;
                case SfxCue.GameOver: gameOver = clip; break;
                case SfxCue.NewRecord: newRecord = clip; break;
                case SfxCue.UiPress: uiPress = clip; break;
                case SfxCue.OverlayOpen: overlayOpen = clip; break;
                case SfxCue.OverlayClose: overlayClose = clip; break;
                case SfxCue.Confirm: confirm = clip; break;
                case SfxCue.Cancel: cancel = clip; break;
                case SfxCue.OptionChanged: optionChanged = clip; break;
            }
        }

        public void CollectMissing(List<string> errors)
        {
            Array values = Enum.GetValues(typeof(SfxCue));
            for (int i = 0; i < values.Length; i++)
            {
                SfxCue cue = (SfxCue)values.GetValue(i);
                if (Get(cue) == null) errors.Add("Missing SFX clip: " + cue + ".");
            }
        }
    }
}
