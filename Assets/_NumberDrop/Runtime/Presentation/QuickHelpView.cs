using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class QuickHelpView : OverlayView
    {
        private static readonly Color DotActiveColor = new Color(0.976f, 0.604f, 0.365f, 1f);   // #F99A5D
        private static readonly Color DotInactiveColor = new Color(0.941f, 0.827f, 0.604f, 1f); // #F0D39A
        private static readonly Color NavActiveColor = new Color(0.580f, 0.349f, 0.600f, 1f);   // #945999
        private static readonly Color NavDisabledColor = new Color(0.357f, 0.420f, 0.431f, 1f); // #5B6B6E

        private static readonly string[] PageDescriptions =
        {
            "Pulsa y arrastra para seleccionar la columna en la que deseas colocar el bloque.",
            "Suelta para soltar el bloque rápidamente en la columna elegida.",
            "Los bloques con el mismo número se combinan y duplican su valor en cascada.",
            "Overflow Merge: si una columna está llena pero el bloque superior coincide, ¡aún puedes fusionarlo!",
            "Tienes 10 Deshacer por partida y guardado independiente en cada dificultad."
        };

        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private GameObject[] pageVisuals;
        [SerializeField] private Image[] pageDots;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;

        private int _pageIndex;

        public int PageCount { get { return PageDescriptions.Length; } }
        public int CurrentPage { get { return _pageIndex; } }

        public void ConfigureCarousel(
            TMP_Text body,
            GameObject[] visuals,
            Image[] dots,
            Button prev,
            Button next)
        {
            bodyLabel = body;
            pageVisuals = visuals;
            pageDots = dots;
            prevButton = prev;
            nextButton = next;
            ApplyPage(0);
        }

        private void OnEnable()
        {
            if (prevButton != null)
            {
                prevButton.onClick.RemoveListener(PreviousPage);
                prevButton.onClick.AddListener(PreviousPage);
            }
            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(NextPage);
                nextButton.onClick.AddListener(NextPage);
            }
        }

        public override void Show()
        {
            ApplyPage(0);
            base.Show();
        }

        public void NextPage()
        {
            if (_pageIndex < PageDescriptions.Length - 1)
                ApplyPage(_pageIndex + 1);
        }

        public void PreviousPage()
        {
            if (_pageIndex > 0)
                ApplyPage(_pageIndex - 1);
        }

        public void ApplyPage(int index)
        {
            _pageIndex = Mathf.Clamp(index, 0, PageDescriptions.Length - 1);
            if (bodyLabel != null) bodyLabel.text = PageDescriptions[_pageIndex];

            if (pageVisuals != null)
            {
                for (int i = 0; i < pageVisuals.Length; i++)
                {
                    if (pageVisuals[i] != null)
                        pageVisuals[i].SetActive(i == _pageIndex);
                }
            }

            if (pageDots != null)
            {
                for (int i = 0; i < pageDots.Length; i++)
                {
                    if (pageDots[i] == null) continue;
                    bool active = i == _pageIndex;
                    pageDots[i].color = active ? DotActiveColor : DotInactiveColor;
                    pageDots[i].rectTransform.localScale = Vector3.one * (active ? 1.15f : 1f);
                }
            }

            bool canPrev = _pageIndex > 0;
            bool canNext = _pageIndex < PageDescriptions.Length - 1;
            if (prevButton != null)
            {
                prevButton.interactable = canPrev;
                Image bg = prevButton.targetGraphic as Image;
                if (bg != null) bg.color = canPrev ? NavActiveColor : NavDisabledColor;
            }
            if (nextButton != null)
            {
                nextButton.interactable = canNext;
                Image bg = nextButton.targetGraphic as Image;
                if (bg != null) bg.color = canNext ? NavActiveColor : NavDisabledColor;
            }
        }
    }
}
