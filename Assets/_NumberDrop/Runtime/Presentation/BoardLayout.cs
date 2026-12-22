using System;
using NumberDrop.Config;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [Serializable]
    public sealed class BoardLayout
    {
        private int _rows;
        private int _columns;
        private Vector4 _margins;
        private Vector2 _spacing;
        private Vector2 _cellSize;
        private Vector2 _contentSize;

        public int Rows { get { return _rows; } }
        public int Columns { get { return _columns; } }
        public Vector2 Spacing { get { return _spacing; } }
        public Vector2 CellSize { get { return _cellSize; } }
        public Vector2 ContentSize { get { return _contentSize; } }

        public void Calculate(Vector2 availableSize, BoardConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            Calculate(availableSize, config.Rows, config.Columns, config.BoardMargins, config.TileSpacing,
                config.TileVisualSize.x / config.TileVisualSize.y);
        }

        public void Calculate(
            Vector2 availableSize,
            int rows,
            int columns,
            Vector4 margins,
            Vector2 spacing,
            float preferredAspect)
        {
            if (rows <= 0 || columns <= 0) throw new ArgumentOutOfRangeException("Board dimensions must be positive.");
            if (availableSize.x <= 0f || availableSize.y <= 0f) throw new ArgumentOutOfRangeException(nameof(availableSize));
            _rows = rows;
            _columns = columns;
            _margins = margins;
            _spacing = spacing;

            float width = Mathf.Max(1f, availableSize.x - margins.x - margins.z - spacing.x * (columns - 1));
            float height = Mathf.Max(1f, availableSize.y - margins.y - margins.w - spacing.y * (rows - 1));
            float cellWidth = width / columns;
            float cellHeight = height / rows;
            if (preferredAspect > 0f)
            {
                if (cellWidth / cellHeight > preferredAspect) cellWidth = cellHeight * preferredAspect;
                else cellHeight = cellWidth / preferredAspect;
            }

            _cellSize = new Vector2(cellWidth, cellHeight);
            _contentSize = new Vector2(
                cellWidth * columns + spacing.x * (columns - 1),
                cellHeight * rows + spacing.y * (rows - 1));
        }

        public Vector2 GetLocalPosition(BoardPosition position)
        {
            if (position.Row < 0 || position.Row >= _rows || position.Column < 0 || position.Column >= _columns)
                throw new ArgumentOutOfRangeException(nameof(position));
            float left = -_contentSize.x * 0.5f + _cellSize.x * 0.5f;
            float top = _contentSize.y * 0.5f - _cellSize.y * 0.5f;
            return new Vector2(
                left + position.Column * (_cellSize.x + _spacing.x),
                top - position.Row * (_cellSize.y + _spacing.y));
        }

        public float GetColumnCenterX(int column)
        {
            if (column < 0 || column >= _columns)
                throw new ArgumentOutOfRangeException(nameof(column));
            float left = -_contentSize.x * 0.5f + _cellSize.x * 0.5f;
            return left + column * (_cellSize.x + _spacing.x);
        }

        public float GetColumnBoundaryX(int boundary)
        {
            if (boundary <= 0 || boundary >= _columns)
                throw new ArgumentOutOfRangeException(nameof(boundary));
            return (GetColumnCenterX(boundary - 1) + GetColumnCenterX(boundary)) * 0.5f;
        }

        public Vector2 GetStagingLocalPosition(int column)
        {
            return new Vector2(GetColumnCenterX(column), 0f);
        }

        public int GetColumnAtLocal(Vector2 localPoint)
        {
            float left = -_contentSize.x * 0.5f;
            float normalized = (localPoint.x - left) / Mathf.Max(1f, _contentSize.x);
            int column = Mathf.FloorToInt(normalized * _columns);
            return Mathf.Clamp(column, 0, _columns - 1);
        }

        public bool ContainsLocal(Vector2 localPoint)
        {
            return Mathf.Abs(localPoint.x) <= _contentSize.x * 0.5f &&
                   Mathf.Abs(localPoint.y) <= _contentSize.y * 0.5f;
        }
    }
}
