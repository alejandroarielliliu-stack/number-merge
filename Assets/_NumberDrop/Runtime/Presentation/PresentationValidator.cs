using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class PresentationValidator : MonoBehaviour
    {
        [SerializeField] private GamePresentationController controller;
        [SerializeField] private BoardView board;
        [SerializeField] private TileViewPool pool;
        [SerializeField] private TileVisualCatalog catalog;
        [SerializeField] private TouchInputController touch;
        [SerializeField] private KeyboardInputController keyboard;

        public void Configure(
            GamePresentationController presentation,
            BoardView boardView,
            TileViewPool tilePool,
            TileVisualCatalog visualCatalog,
            TouchInputController touchInput,
            KeyboardInputController keyboardInput)
        {
            controller = presentation; board = boardView; pool = tilePool; catalog = visualCatalog;
            touch = touchInput; keyboard = keyboardInput;
        }

        public void CollectErrors(List<string> errors)
        {
            if (errors == null) throw new System.ArgumentNullException(nameof(errors));
            if (controller == null) errors.Add("GamePresentationController reference is missing.");
            if (board == null) errors.Add("BoardView reference is missing.");
            if (pool == null || pool.Prefab == null) errors.Add("TileViewPool prefab is missing.");
            if (catalog == null || catalog.Theme == null) errors.Add("TileVisualCatalog theme is missing.");
            if (touch == null) errors.Add("TouchInputController reference is missing.");
            if (keyboard == null) errors.Add("KeyboardInputController reference is missing.");
            if (board != null && board.GridCellCount != 0) errors.Add("V2 GridLayer must not contain visible cell images.");
            if (pool != null && pool.Prefab != null)
            {
                if (!pool.Prefab.IsSquare) errors.Add("TileView prefab must have a square 1:1 silhouette.");
                if (pool.Prefab.HasCircularMask) errors.Add("TileView prefab cannot use a Mask.");
                if (pool.Prefab.UsesCustomMaterial) errors.Add("TileView prefab cannot create a custom material.");
            }
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            if (systems.Length != 1) errors.Add("The scene must contain exactly one EventSystem.");
        }

        public bool IsValid(out string[] errors)
        {
            List<string> found = new List<string>();
            CollectErrors(found);
            errors = found.ToArray();
            return found.Count == 0;
        }
    }
}
