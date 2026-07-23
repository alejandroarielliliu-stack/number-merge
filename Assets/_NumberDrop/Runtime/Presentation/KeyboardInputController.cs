using UnityEngine;
using UnityEngine.InputSystem;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class KeyboardInputController : MonoBehaviour
    {
        [SerializeField] private GamePresentationController controller;
        [SerializeField] private bool developmentRestartShortcut = true;

        public void Configure(GamePresentationController value) { controller = value; }

        private void Update()
        {
            if (controller == null || Keyboard.current == null) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) controller.MoveKeyboardSelection(-1);
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) controller.MoveKeyboardSelection(1);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) controller.ConfirmKeyboardDrop();
            if (keyboard.uKey.wasPressedThisFrame) controller.RequestUndo();
            if (keyboard.escapeKey.wasPressedThisFrame) controller.HandleBack();
            if (developmentRestartShortcut && IsDevelopmentEnvironment && keyboard.rKey.wasPressedThisFrame) controller.OpenRestartConfirmation();
        }

        private static bool IsDevelopmentEnvironment
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                return Debug.isDebugBuild;
#endif
            }
        }
    }
}
