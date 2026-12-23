using System;
using NumberDrop.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class StartMenuView : OverlayView
    {
        public static readonly Color EasyColor = new Color(0.188f, 0.718f, 0.263f, 1f);      // #30B743
        public static readonly Color MediumColor = new Color(0.996f, 0.659f, 0.024f, 1f);    // #FEA806
        public static readonly Color HardColor = new Color(1.000f, 0.369f, 0.341f, 1f);      // #FF5E57
        public static readonly Color EasyDotColor = new Color(0.153f, 0.565f, 0.204f, 1f);   // #279034
        public static readonly Color MediumDotColor = new Color(0.792f, 0.518f, 0.004f, 1f); // #CA8401
        public static readonly Color HardDotColor = new Color(0.800f, 0.294f, 0.271f, 1f);   // #CC4B45

        [Header("Slider & Controls")]
        [SerializeField] private Slider difficultySlider;
        [SerializeField] private RectTransform sliderFillRect;
        [SerializeField] private Image sliderFillImage;
        [SerializeField] private Image sliderThumbInnerImage;
        [SerializeField] private Image playButtonImage;

        [Header("Rolling Label")]
        [SerializeField] private RectTransform labelTrack;
        [SerializeField] private TMP_Text easyLabel;
        [SerializeField] private TMP_Text mediumLabel;
        [SerializeField] private TMP_Text hardLabel;
        [SerializeField] private float labelStepHeight = 56f;

        [Header("Animated Mascot")]
        [SerializeField] private RectTransform mascotRoot;
        [SerializeField] private ProceduralMascotGraphic proceduralMascot;
        [SerializeField] private Image mascotEasyImage;
        [SerializeField] private Image mascotMediumImage;
        [SerializeField] private Image mascotHardImage;
        [SerializeField] private Image mascotFaceImage;
        [SerializeField] private RectTransform leftEar;
        [SerializeField] private RectTransform rightEar;
        [SerializeField] private RectTransform leftBrow;
        [SerializeField] private RectTransform rightBrow;
        [SerializeField] private RectTransform mouthRect;
        [SerializeField] private RectTransform leftEyeGlint;
        [SerializeField] private RectTransform rightEyeGlint;

        private GameDifficulty _selectedDifficulty = GameDifficulty.Normal;
        private float _visualT = 0.5f;
        private float _targetT = 0.5f;
        private bool _isDragging;
        private bool _suppressSliderCallback;
        private Vector2 _mascotBasePos;
        private bool _hasMascotBasePos;
        private float _bobTime;
        private float _snapPopTimer;
        private GameDifficulty _lastTickedDifficulty = GameDifficulty.Normal;

        public event Action<GameDifficulty> DifficultySelected;
        public event Action DifficultyZoneTicked;
        public GameDifficulty SelectedDifficulty { get { return _selectedDifficulty; } }

        public void ConfigureControls(
            Slider slider,
            RectTransform fillRect,
            Image fillImage,
            Image thumbInnerImage,
            Image playImage)
        {
            difficultySlider = slider;
            sliderFillRect = fillRect;
            sliderFillImage = fillImage;
            sliderThumbInnerImage = thumbInnerImage;
            playButtonImage = playImage;
        }

        public void ConfigureRollingLabel(
            RectTransform track,
            TMP_Text easy,
            TMP_Text medium,
            TMP_Text hard,
            float stepHeight)
        {
            labelTrack = track;
            easyLabel = easy;
            mediumLabel = medium;
            hardLabel = hard;
            labelStepHeight = Mathf.Max(32f, stepHeight);
        }

        public void ConfigureProceduralMascot(
            RectTransform root,
            ProceduralMascotGraphic graphic)
        {
            mascotRoot = root;
            proceduralMascot = graphic;
            mascotEasyImage = null;
            mascotMediumImage = null;
            mascotHardImage = null;
            if (mascotRoot != null)
            {
                _mascotBasePos = mascotRoot.anchoredPosition;
                _hasMascotBasePos = true;
            }
        }

        public void ConfigureMascotSprites(
            RectTransform root,
            Image easyImage,
            Image mediumImage,
            Image hardImage)
        {
            mascotRoot = root;
            mascotEasyImage = easyImage;
            mascotMediumImage = mediumImage;
            mascotHardImage = hardImage;
            if (mascotRoot != null)
            {
                _mascotBasePos = mascotRoot.anchoredPosition;
                _hasMascotBasePos = true;
            }
        }

        public void ConfigureMascot(
            RectTransform root,
            Image faceImage,
            RectTransform earLeft,
            RectTransform earRight,
            RectTransform browLeft,
            RectTransform browRight,
            RectTransform mouth,
            RectTransform glintLeft,
            RectTransform glintRight)
        {
            mascotRoot = root;
            mascotFaceImage = faceImage;
            leftEar = earLeft;
            rightEar = earRight;
            leftBrow = browLeft;
            rightBrow = browRight;
            mouthRect = mouth;
            leftEyeGlint = glintLeft;
            rightEyeGlint = glintRight;
            if (mascotRoot != null)
            {
                _mascotBasePos = mascotRoot.anchoredPosition;
                _hasMascotBasePos = true;
            }
        }

        private void Awake()
        {
            if (mascotRoot != null && !_hasMascotBasePos)
            {
                _mascotBasePos = mascotRoot.anchoredPosition;
                _hasMascotBasePos = true;
            }
            AttachSliderListeners();
        }

        private void OnEnable()
        {
            AttachSliderListeners();
            ApplyVisualState(_visualT);
        }

        private void OnDisable()
        {
            if (difficultySlider != null)
            {
                difficultySlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
            }
            _isDragging = false;
        }

        private void Update()
        {
            if (!UnityEngine.Application.isPlaying || !IsOpen) return;

            if (!_isDragging && Mathf.Abs(_visualT - _targetT) > 0.0005f)
            {
                _visualT = Mathf.MoveTowards(_visualT, _targetT, Time.unscaledDeltaTime * 5.2f);
                SyncSliderHandle(_visualT);
                ApplyVisualState(_visualT);
            }

            if (mascotRoot != null && _hasMascotBasePos)
            {
                _bobTime += Time.unscaledDeltaTime;
                float bobY = Mathf.Sin(_bobTime * 2.8f) * 3.0f;
                mascotRoot.anchoredPosition = _mascotBasePos + new Vector2(0f, bobY);

                float scale = 1f;
                if (_snapPopTimer > 0f)
                {
                    _snapPopTimer = Mathf.Max(0f, _snapPopTimer - Time.unscaledDeltaTime);
                    float p = 1f - (_snapPopTimer / 0.18f);
                    scale = 1f + Mathf.Sin(p * Mathf.PI) * 0.075f;
                }
                mascotRoot.localScale = Vector3.one * scale;
            }
        }

        public void ShowForDifficulty(GameDifficulty difficulty)
        {
            SetDifficultyImmediate(difficulty);
            base.Show();
        }

        public void SetDifficultyImmediate(GameDifficulty difficulty)
        {
            _selectedDifficulty = difficulty;
            _lastTickedDifficulty = difficulty;
            _targetT = DifficultyToNormalized(difficulty);
            _visualT = _targetT;
            _isDragging = false;
            SyncSliderHandle(_visualT);
            ApplyVisualState(_visualT);
        }

        public void SetPreviewNormalized(float normalized)
        {
            float clamped = Mathf.Clamp01(normalized);
            _visualT = clamped;
            _targetT = clamped;
            _selectedDifficulty = NormalizedToDifficulty(clamped);
            _lastTickedDifficulty = _selectedDifficulty;
            _isDragging = false;
            SyncSliderHandle(clamped);
            ApplyVisualState(clamped);
        }

        internal void NotifyPointerDown()
        {
            _isDragging = true;
        }

        internal void NotifyPointerUp()
        {
            _isDragging = false;
            GameDifficulty snapped = NormalizedToDifficulty(_visualT);
            _selectedDifficulty = snapped;
            _targetT = DifficultyToNormalized(snapped);
            _snapPopTimer = 0.18f;
            if (!UnityEngine.Application.isPlaying)
            {
                _visualT = _targetT;
                SyncSliderHandle(_visualT);
                ApplyVisualState(_visualT);
            }
            Action<GameDifficulty> changed = DifficultySelected;
            if (changed != null) changed(snapped);
        }

        private void AttachSliderListeners()
        {
            if (difficultySlider == null) return;
            difficultySlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
            difficultySlider.onValueChanged.AddListener(HandleSliderValueChanged);
            MenuDifficultySliderRelay relay = difficultySlider.GetComponent<MenuDifficultySliderRelay>();
            if (relay == null) relay = difficultySlider.gameObject.AddComponent<MenuDifficultySliderRelay>();
            relay.Bind(this);
        }

        private void HandleSliderValueChanged(float value)
        {
            if (_suppressSliderCallback) return;
            _visualT = Mathf.Clamp01(value);
            _targetT = _visualT;
            ApplyVisualState(_visualT);
            GameDifficulty zone = NormalizedToDifficulty(_visualT);
            if (_isDragging && zone != _lastTickedDifficulty)
            {
                _lastTickedDifficulty = zone;
                Action ticked = DifficultyZoneTicked;
                if (ticked != null) ticked();
            }
        }

        private void SyncSliderHandle(float normalized)
        {
            if (difficultySlider == null) return;
            _suppressSliderCallback = true;
            difficultySlider.value = Mathf.Clamp01(normalized);
            _suppressSliderCallback = false;
        }

        private void ApplyVisualState(float t)
        {
            t = Mathf.Clamp01(t);
            Color accent = EvaluateDifficultyColor(t);
            Color dotAccent = EvaluateKnobDotColor(t);

            if (sliderFillImage != null)
            {
                sliderFillImage.gameObject.SetActive(t > 0.03f);
                sliderFillImage.color = accent;
            }
            if (sliderThumbInnerImage != null) sliderThumbInnerImage.color = dotAccent;
            if (playButtonImage != null) playButtonImage.color = accent;
            if (sliderFillRect != null)
            {
                sliderFillRect.anchorMin = new Vector2(0f, 0f);
                sliderFillRect.anchorMax = new Vector2(Mathf.Lerp(0.10f, 0.90f, t), 1f);
                sliderFillRect.offsetMin = Vector2.zero;
                sliderFillRect.offsetMax = Vector2.zero;
            }

            // Rolling vertical label: Easy at t=0, Medium at t=0.5, Hard at t=1.0
            if (labelTrack != null)
            {
                float step = t * 2f; // 0..2
                labelTrack.anchoredPosition = new Vector2(0f, (step - 1f) * labelStepHeight);
            }
            if (easyLabel != null)
            {
                Color c = EasyColor;
                c.a = Mathf.Clamp01(1f - t * 2.4f);
                easyLabel.color = c;
            }
            if (mediumLabel != null)
            {
                Color c = MediumColor;
                c.a = Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 2.6f);
                mediumLabel.color = c;
            }
            if (hardLabel != null)
            {
                Color c = HardColor;
                c.a = Mathf.Clamp01((t - 0.55f) * 2.4f);
                hardLabel.color = c;
            }

            // Live real-time SDF procedural vector mascot driven continuously by t (0=Easy, 0.5=Medium, 1=Hard)
            if (proceduralMascot != null)
            {
                proceduralMascot.SetMorphState(t, accent);
                return;
            }

            // Crisp SDF vector mascot crossfade between Easy / Medium / Hard (legacy fallback)
            if (mascotEasyImage != null || mascotMediumImage != null || mascotHardImage != null)
            {
                float easyAlpha = Mathf.Clamp01(1f - t * 2.4f);
                float medAlpha = Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) * 2.5f);
                float hardAlpha = Mathf.Clamp01((t - 0.55f) * 2.4f);
                SetMascotSpriteState(mascotEasyImage, easyAlpha);
                SetMascotSpriteState(mascotMediumImage, medAlpha);
                SetMascotSpriteState(mascotHardImage, hardAlpha);
                return;
            }

            // Fallback primitive mascot morph (if sprite images are unassigned)
            if (mascotFaceImage != null) mascotFaceImage.color = accent;

            float earT = Mathf.Clamp01((t - 0.45f) / 0.55f);
            float earEase = earT * earT * (3f - 2f * earT);
            if (leftEar != null)
            {
                leftEar.localScale = Vector3.one * Mathf.Lerp(0.01f, 1f, earEase);
                leftEar.anchoredPosition = Vector2.Lerp(new Vector2(-20f, 20f), new Vector2(-38f, 38f), earEase);
            }
            if (rightEar != null)
            {
                rightEar.localScale = Vector3.one * Mathf.Lerp(0.01f, 1f, earEase);
                rightEar.anchoredPosition = Vector2.Lerp(new Vector2(20f, 20f), new Vector2(38f, 38f), earEase);
            }

            // Eyebrows/eyelids: tinted to face color so they slice angled tops out of the black eyes like the reference
            float browT = Mathf.Clamp01(t);
            float browY = Mathf.Lerp(17f, 8.5f, browT);
            float browAngle = Mathf.Lerp(0f, -24f, browT);
            float browScaleY = Mathf.Lerp(0.01f, 1f, Mathf.Clamp01((t - 0.15f) * 2.2f));
            if (leftBrow != null)
            {
                leftBrow.anchoredPosition = new Vector2(-15f, browY);
                leftBrow.localRotation = Quaternion.Euler(0f, 0f, browAngle);
                leftBrow.localScale = new Vector3(1f, browScaleY, 1f);
                Image img = leftBrow.GetComponent<Image>();
                if (img != null) img.color = accent;
            }
            if (rightBrow != null)
            {
                rightBrow.anchoredPosition = new Vector2(15f, browY);
                rightBrow.localRotation = Quaternion.Euler(0f, 0f, -browAngle);
                rightBrow.localScale = new Vector3(1f, browScaleY, 1f);
                Image img = rightBrow.GetComponent<Image>();
                if (img != null) img.color = accent;
            }

            // Eye glints shift slightly inward as mascot gets cheekier
            if (leftEyeGlint != null)
                leftEyeGlint.anchoredPosition = Vector2.Lerp(new Vector2(-3.5f, 3.5f), new Vector2(-2.5f, 1.5f), browT);
            if (rightEyeGlint != null)
                rightEyeGlint.anchoredPosition = Vector2.Lerp(new Vector2(-3.5f, 3.5f), new Vector2(-2.5f, 1.5f), browT);

            // Mouth shifts from centered smile (Easy) -> confident straight/slight smirk (Medium) -> tilted devil smirk (Hard)
            if (mouthRect != null)
            {
                float mouthX = Mathf.Lerp(0f, 4.5f, Mathf.Clamp01((t - 0.35f) / 0.65f));
                float mouthY = Mathf.Lerp(-16f, -15f, browT);
                float mouthAngle = Mathf.Lerp(0f, 14f, Mathf.Clamp01((t - 0.35f) / 0.65f));
                mouthRect.anchoredPosition = new Vector2(mouthX, mouthY);
                mouthRect.localRotation = Quaternion.Euler(0f, 0f, mouthAngle);
            }
        }

        private static void SetMascotSpriteState(Image img, float alpha)
        {
            if (img == null) return;
            bool visible = alpha > 0.01f;
            if (img.gameObject.activeSelf != visible) img.gameObject.SetActive(visible);
            if (!visible) return;
            img.color = new Color(1f, 1f, 1f, alpha);
            float scale = Mathf.Lerp(0.92f, 1f, alpha);
            img.rectTransform.localScale = Vector3.one * scale;
        }

        public static Color EvaluateDifficultyColor(float normalized)
        {
            float t = Mathf.Clamp01(normalized);
            return t <= 0.5f
                ? Color.Lerp(EasyColor, MediumColor, t * 2f)
                : Color.Lerp(MediumColor, HardColor, (t - 0.5f) * 2f);
        }

        public static Color EvaluateKnobDotColor(float normalized)
        {
            float t = Mathf.Clamp01(normalized);
            return t <= 0.5f
                ? Color.Lerp(EasyDotColor, MediumDotColor, t * 2f)
                : Color.Lerp(MediumDotColor, HardDotColor, (t - 0.5f) * 2f);
        }

        public static Color GetDifficultyColor(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy: return EasyColor;
                case GameDifficulty.Hard: return HardColor;
                default: return MediumColor;
            }
        }

        public static float DifficultyToNormalized(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy: return 0f;
                case GameDifficulty.Hard: return 1f;
                default: return 0.5f;
            }
        }

        public static GameDifficulty NormalizedToDifficulty(float normalized)
        {
            if (normalized < 0.25f) return GameDifficulty.Easy;
            if (normalized > 0.75f) return GameDifficulty.Hard;
            return GameDifficulty.Normal;
        }
    }

    public sealed class MenuDifficultySliderRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private StartMenuView _owner;

        public void Bind(StartMenuView owner)
        {
            _owner = owner;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_owner != null) _owner.NotifyPointerDown();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_owner != null) _owner.NotifyPointerUp();
        }
    }
}
