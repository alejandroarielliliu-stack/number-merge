using System.Collections.Generic;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Config
{
    [CreateAssetMenu(menuName = "Number Drop/Config/Game Root", fileName = "GameConfig")]
    public sealed class GameConfig : ValidatedConfigAsset
    {
        [SerializeField] private BoardConfig board;
        [SerializeField] private GeneratorConfig generator;
        [SerializeField] private ScoringConfig scoring;
        [SerializeField] private AnimationConfig animation;
        [SerializeField] private VisualTheme visualTheme;
        [SerializeField] private AudioConfig audio;
        [SerializeField] private MobileConfig mobile;

        public BoardConfig Board { get { return board; } }
        public GeneratorConfig Generator { get { return generator; } }
        public ScoringConfig Scoring { get { return scoring; } }
        public AnimationConfig Animation { get { return animation; } }
        public VisualTheme VisualTheme { get { return visualTheme; } }
        public AudioConfig Audio { get { return audio; } }
        public MobileConfig Mobile { get { return mobile; } }

        public void SetReferencesIfMissing(
            BoardConfig boardConfig,
            GeneratorConfig generatorConfig,
            ScoringConfig scoringConfig,
            AnimationConfig animationConfig,
            VisualTheme themeConfig,
            AudioConfig audioConfig,
            MobileConfig mobileConfig)
        {
            if (board == null) board = boardConfig;
            if (generator == null) generator = generatorConfig;
            if (scoring == null) scoring = scoringConfig;
            if (animation == null) animation = animationConfig;
            if (visualTheme == null) visualTheme = themeConfig;
            if (audio == null) audio = audioConfig;
            if (mobile == null) mobile = mobileConfig;
        }

        public GameRules CreateRules(GameDifficulty difficulty)
        {
            if (board == null)
            {
                throw new System.InvalidOperationException("BoardConfig is missing.");
            }

            return new GameRules(board.Rows, board.Columns, difficulty, board.MergeMode, true);
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            ValidateChild(board, "BoardConfig", errors);
            ValidateChild(generator, "GeneratorConfig", errors);
            ValidateChild(scoring, "ScoringConfig", errors);
            ValidateChild(animation, "AnimationConfig", errors);
            ValidateChild(visualTheme, "VisualTheme", errors);
            ValidateChild(audio, "AudioConfig", errors);
            ValidateChild(mobile, "MobileConfig", errors);

            if (board != null && (board.Columns != GameRules.DefaultColumns || board.Rows != GameRules.DefaultRows))
            {
                errors.Add("Board dimensions contradict GameRules (5 × 8).");
            }

            if (scoring != null &&
                (scoring.FirstWaveIndex != 1 || scoring.WaveOffset != 3 || scoring.Divisor != 4))
            {
                errors.Add("ScoringConfig contradicts ScoreCalculator.");
            }
        }

        private static void ValidateChild(ValidatedConfigAsset child, string label, List<string> errors)
        {
            if (child == null)
            {
                errors.Add(label + " reference is missing.");
                return;
            }

            List<string> childErrors = new List<string>();
            child.CollectValidationErrors(childErrors);
            for (int i = 0; i < childErrors.Count; i++)
            {
                errors.Add(label + ": " + childErrors[i]);
            }
        }
    }
}
