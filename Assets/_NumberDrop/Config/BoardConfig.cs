using System.Collections.Generic;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Board", fileName = "BoardConfig")]
    public sealed class BoardConfig : ValidatedConfigAsset
    {
        [SerializeField] private int columns = GameRules.DefaultColumns;
        [SerializeField] private int rows = GameRules.DefaultRows;
        [SerializeField] private MergeMode mergeMode = MergeMode.Adjacent;
        [SerializeField] private Vector2 tileVisualSize = new Vector2(72f, 72f);
        [SerializeField] private Vector2 tileSpacing = new Vector2(2.5f, 2.5f);
        [SerializeField] private Vector4 boardMargins = new Vector4(7.5f, 7.5f, 7.5f, 7.5f);

        public int Columns { get { return columns; } }
        public int Rows { get { return rows; } }
        public MergeMode MergeMode { get { return mergeMode; } }
        public Vector2 TileVisualSize { get { return tileVisualSize; } }
        public Vector2 TileSpacing { get { return tileSpacing; } }
        public Vector4 BoardMargins { get { return boardMargins; } }

        public void ApplyDefaults()
        {
            columns = GameRules.DefaultColumns;
            rows = GameRules.DefaultRows;
            mergeMode = MergeMode.Adjacent;
            tileVisualSize = new Vector2(72f, 72f);
            tileSpacing = new Vector2(2.5f, 2.5f);
            boardMargins = new Vector4(7.5f, 7.5f, 7.5f, 7.5f);
        }

        public void ApplyVisualDefaults()
        {
            tileVisualSize = new Vector2(72f, 72f);
            tileSpacing = new Vector2(2.5f, 2.5f);
            boardMargins = new Vector4(7.5f, 7.5f, 7.5f, 7.5f);
        }

        public void SetDimensions(int newColumns, int newRows)
        {
            columns = newColumns;
            rows = newRows;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (columns != GameRules.DefaultColumns)
            {
                errors.Add("Columns must be exactly 5 for rules version 1.");
            }

            if (rows != GameRules.DefaultRows)
            {
                errors.Add("Rows must be exactly 6 for rules version 1.");
            }

            if (!System.Enum.IsDefined(typeof(MergeMode), mergeMode))
            {
                errors.Add("Merge mode is not supported.");
            }

            if (tileVisualSize.x <= 0f || tileVisualSize.y <= 0f)
            {
                errors.Add("Tile visual size must be positive.");
            }
            else if (!Mathf.Approximately(tileVisualSize.x, tileVisualSize.y))
            {
                errors.Add("Tile visual size must remain square (1:1).");
            }

            if (tileSpacing.x < 0f || tileSpacing.y < 0f)
            {
                errors.Add("Tile spacing cannot be negative.");
            }

            if (boardMargins.x < 0f || boardMargins.y < 0f ||
                boardMargins.z < 0f || boardMargins.w < 0f)
            {
                errors.Add("Board margins cannot be negative.");
            }
        }
    }
}
