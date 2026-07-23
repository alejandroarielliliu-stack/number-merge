using BigInteger = System.Numerics.BigInteger;
using NUnit.Framework;
using NumberDrop.Config;
using NumberDrop.Domain;
using NumberDrop.Presentation;
using UnityEngine;

namespace NumberDrop.Tests.EditMode
{
    public sealed class PresentationEditModeTests
    {
        [Test] public void Formatter_Zero_IsFull() { Assert.AreEqual("0", TileValueFormatter.Format(BigInteger.Zero)); }
        [Test] public void Formatter_SixDigits_IsFull() { Assert.AreEqual("999999", TileValueFormatter.Format(999999)); }
        [Test] public void Formatter_OneMillion_UsesM() { Assert.AreEqual("1M", TileValueFormatter.Format(1000000)); }
        [Test] public void Formatter_FractionalMillion_IsTrimmed() { Assert.AreEqual("1.25M", TileValueFormatter.Format(1250000)); }
        [Test] public void Formatter_Billion_UsesB() { Assert.AreEqual("9.5B", TileValueFormatter.Format(BigInteger.Parse("9500000000"))); }
        [Test] public void Formatter_HugeValue_UsesScientificNotation() { Assert.AreEqual("1.23e30", TileValueFormatter.Format(BigInteger.Parse("1230000000000000000000000000000"))); }
        [Test] public void Formatter_Negative_PreservesSign() { Assert.AreEqual("-2M", TileValueFormatter.Format(-2000000)); }

        [Test]
        public void Layout_HasFiveByEightGeometry()
        {
            BoardLayout layout = CreateLayout();
            Assert.AreEqual(5, layout.Columns);
            Assert.AreEqual(8, layout.Rows);
            Assert.Greater(layout.CellSize.x, 0f);
            Assert.Greater(layout.CellSize.y, 0f);
        }

        [Test]
        public void Layout_FirstCellIsTopLeft()
        {
            BoardLayout layout = CreateLayout();
            Vector2 first = layout.GetLocalPosition(new BoardPosition(0, 0));
            Vector2 last = layout.GetLocalPosition(new BoardPosition(7, 4));
            Assert.Less(first.x, last.x);
            Assert.Greater(first.y, last.y);
        }

        [Test] public void Layout_MapsLeftEdgeToColumnZero() { Assert.AreEqual(0, CreateLayout().GetColumnAtLocal(new Vector2(-190f, 0f))); }
        [Test] public void Layout_MapsRightEdgeToColumnFour() { Assert.AreEqual(4, CreateLayout().GetColumnAtLocal(new Vector2(190f, 0f))); }
        [Test] public void Layout_CenterIsInside() { Assert.IsTrue(CreateLayout().ContainsLocal(Vector2.zero)); }
        [Test] public void Layout_DistantPointIsOutside() { Assert.IsFalse(CreateLayout().ContainsLocal(new Vector2(900f, 0f))); }

        [Test]
        public void PresentationState_DefaultAcceptsInput()
        {
            Assert.IsTrue(new PresentationState().CanAcceptBoardInput);
        }

        [Test]
        public void PresentationState_AnimationBlocksInput()
        {
            PresentationState state = new PresentationState(); state.SetAnimating(true);
            Assert.IsFalse(state.CanAcceptBoardInput);
        }

        [Test]
        public void PresentationState_EachOverlayBlocksInput()
        {
            PresentationState state = new PresentationState(); state.SetSettings(true);
            Assert.IsTrue(state.HasBlockingOverlay); Assert.IsFalse(state.CanAcceptBoardInput);
        }

        [Test]
        public void PresentationState_ResetClearsTransientOverlays()
        {
            PresentationState state = new PresentationState();
            state.SetPaused(true); state.SetSettings(true); state.SetRestartConfirmation(true); state.SetAnimating(true);
            state.ResetForSession(false);
            Assert.IsTrue(state.CanAcceptBoardInput);
        }

        [Test]
        public void TurnSequence_NoMerge_HasDropLandingComplete()
        {
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new MergeWave[0]));
            Assert.AreEqual(3, sequence.Count);
            Assert.AreEqual(TurnAnimationStepType.SpawnDrop, sequence[0].Type);
            Assert.AreEqual(TurnAnimationStepType.Landing, sequence[1].Type);
            Assert.AreEqual(TurnAnimationStepType.Complete, sequence[2].Type);
        }

        [Test]
        public void TurnSequence_WaveWithGravity_PreservesOrder()
        {
            TileMovement movement = new TileMovement(1, 2, new BoardPosition(0, 0), new BoardPosition(7, 0));
            MergeWave wave = new MergeWave(1, new TileMerge[0], new[] { movement }, new long[0], BigInteger.Zero);
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new[] { wave }));
            Assert.AreEqual(TurnAnimationStepType.Merge, sequence[2].Type);
            Assert.AreEqual(TurnAnimationStepType.Gravity, sequence[3].Type);
        }

        [Test]
        public void TurnSequence_TwoWaves_InsertsCascadePause()
        {
            MergeWave one = new MergeWave(1, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero);
            MergeWave two = new MergeWave(2, new TileMerge[0], new TileMovement[0], new long[0], BigInteger.Zero);
            TurnAnimationSequence sequence = new TurnAnimationSequence(CreateResult(new[] { one, two }));
            Assert.AreEqual(TurnAnimationStepType.CascadePause, sequence[3].Type);
            Assert.AreEqual(1, sequence[3].WaveIndex);
        }

        [Test]
        public void V2_BoardConfigRequiresSquareTiles()
        {
            BoardConfig config = ScriptableObject.CreateInstance<BoardConfig>();
            try { config.ApplyDefaults(); Assert.AreEqual(config.TileVisualSize.x, config.TileVisualSize.y); }
            finally { Object.DestroyImmediate(config); }
        }

        [Test]
        public void V2_TileSpacingIsUniform()
        {
            BoardConfig config = ScriptableObject.CreateInstance<BoardConfig>();
            try { config.ApplyDefaults(); Assert.AreEqual(config.TileSpacing.x, config.TileSpacing.y); }
            finally { Object.DestroyImmediate(config); }
        }

        [Test] public void V2_CornerRadiusIsAtLeastTwelvePercent() { Assert.GreaterOrEqual(VisualTheme.TileCornerRadiusRatio, 0.12f); }
        [Test] public void V2_CornerRadiusIsAtMostEighteenPercent() { Assert.LessOrEqual(VisualTheme.TileCornerRadiusRatio, 0.18f); }
        [Test] public void V2_CornerRadiusIsTenOfSixtyFourPixels() { Assert.AreEqual(10f / 64f, VisualTheme.TileCornerRadiusRatio); }

        [Test]
        public void V2_StraightSideOccupiesMoreThanSixtyFourPercent()
        {
            float straight = (VisualTheme.TileSpriteSizePixels - 2f * VisualTheme.TileCornerRadiusPixels) /
                             VisualTheme.TileSpriteSizePixels;
            Assert.GreaterOrEqual(straight, 0.64f);
        }

        [Test] public void V2_LandingSquashStartsUniform() { Assert.AreEqual(Vector3.one, AnimationCoordinator.LandingSquashScale(0f)); }
        [Test] public void V2_LandingSquashEndsUniform() { Assert.Less(Vector3.Distance(Vector3.one, AnimationCoordinator.LandingSquashScale(1f)), 0.0001f); }
        [Test] public void V2_LandingSquashExpandsWidthModerately() { Assert.That(AnimationCoordinator.LandingSquashScale(0.5f).x, Is.InRange(1.01f, 1.05f)); }
        [Test] public void V2_LandingSquashCompressesHeightModerately() { Assert.That(AnimationCoordinator.LandingSquashScale(0.5f).y, Is.InRange(0.90f, 0.99f)); }
        [Test] public void V2_LandingSquashNeverChangesDepth() { Assert.AreEqual(1f, AnimationCoordinator.LandingSquashScale(0.5f).z); }

        [TestCase(432f, 658f)]
        [TestCase(720f, 1096f)]
        [TestCase(1080f, 1644f)]
        [TestCase(1440f, 2192f)]
        public void V2_LayoutRemainsSquareAtPortraitWidths(float width, float height)
        {
            BoardLayout layout = new BoardLayout();
            layout.Calculate(new Vector2(width * 0.92f, height), 8, 5,
                new Vector4(8f, 8f, 8f, 8f), new Vector2(4f, 4f), 1f);
            Assert.AreEqual(layout.CellSize.x, layout.CellSize.y, 0.001f);
        }

        [Test]
        public void V2_BigIntegerFormattingDoesNotMutateValue()
        {
            BigInteger value = BigInteger.Parse("123456789012345678901234567890");
            BigInteger before = value;
            Assert.IsNotEmpty(TileValueFormatter.Format(value));
            Assert.AreEqual(before, value);
        }

        private static BoardLayout CreateLayout()
        {
            BoardLayout layout = new BoardLayout();
            layout.Calculate(new Vector2(400f, 540f), 8, 5, new Vector4(7f, 7f, 7f, 7f), new Vector2(5f, 5f), 69f / 48.5f);
            return layout;
        }

        private static TurnResult CreateResult(MergeWave[] waves)
        {
            BoardSnapshot before = new BoardSnapshot(8, 5, new TileState[0]);
            TileState tile = new TileState(1, 2, new BoardPosition(7, 2));
            BoardSnapshot after = new BoardSnapshot(8, 5, new[] { tile });
            return TurnResult.Accept(before, after, new TileSpawn(1, 2, tile.Position), waves,
                BigInteger.Zero, false, 4, 8);
        }
    }
}
