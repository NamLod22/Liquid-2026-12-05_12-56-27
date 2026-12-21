using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Carousel Tube Selection matching reference Images 2-7:
    /// SELECT TUBE title, large centered vessel preview, and [Left] [SELECT] [Right] buttons.
    /// </summary>
    public class TubeSelectPanel : MonoBehaviour
    {
        private Image _previewImage;
        private Text _tubeNameText;
        private int _currentIndex;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var titleRt = UIHelper.CreateRect(transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(920f, 130f));
            UIHelper.CreateText(titleRt, "Txt", "SELECT TUBE", 74, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Large centered vessel preview
            var previewRt = UIHelper.CreateRect(transform, "PreviewTube", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(400f, 600f));
            _previewImage = previewRt.gameObject.AddComponent<Image>();
            _previewImage.preserveAspect = true;
            _previewImage.raycastTarget = false;

            var nameRt = UIHelper.CreateRect(transform, "TubeName", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -255f), new Vector2(700f, 60f));
            _tubeNameText = UIHelper.CreateText(nameRt, "Txt", "", 34, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Carousel controls: [<-] [SELECT] [->]
            CreateArrowButton("PrevBtn", false, new Vector2(-280f, -395f), () => Cycle(-1));
            UIHelper.CreateGlossyButton(transform, "SelectBtn", "SELECT", new Vector2(0f, -395f), new Vector2(360f, 120f), () =>
            {
                TubeStyleInfo[] styles = TubeStyleInfo.All;
                TubeStyleType chosen = styles[_currentIndex].Type;
                GameManager.Instance?.SelectTubeStyle(chosen);
                int lvl = SaveSystem.HighestUnlockedLevel;
                GameManager.Instance?.StartLevel(lvl);
            }, 46, true);
            CreateArrowButton("NextBtn", true, new Vector2(280f, -395f), () => Cycle(1));

            UIHelper.CreateGlossyButton(transform, "BackBtn", "QUAY LẠI", new Vector2(0f, -565f), new Vector2(280f, 82f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 30, false);

            Refresh();
        }

        private void CreateArrowButton(string name, bool right, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var img = UIHelper.CreateRoundedBox(transform, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, new Vector2(124f, 118f), UIHelper.GreenTop, UIHelper.GreenBottom, UIHelper.GreenBorder, 28, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var iconRt = UIHelper.CreateRect(img.transform, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
            var icon = iconRt.gameObject.AddComponent<Image>();
            icon.sprite = ProceduralSpriteFactory.GetArrowSprite(right);
            icon.raycastTarget = false;

            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySelect();
                onClick?.Invoke();
            });
        }

        private void Cycle(int delta)
        {
            TubeStyleInfo[] styles = TubeStyleInfo.All;
            _currentIndex = (_currentIndex + delta + styles.Length) % styles.Length;
            GameManager.Instance?.SelectTubeStyle(styles[_currentIndex].Type);
            UpdateDisplay();
        }

        public void Refresh()
        {
            TubeStyleType active = GameManager.Instance != null ? GameManager.Instance.SelectedTubeStyle : SaveSystem.SelectedTubeStyle;
            TubeStyleInfo[] styles = TubeStyleInfo.All;
            _currentIndex = 0;
            for (int i = 0; i < styles.Length; i++)
            {
                if (styles[i].Type == active)
                {
                    _currentIndex = i;
                    break;
                }
            }
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            TubeStyleInfo info = TubeStyleInfo.All[_currentIndex];
            if (_previewImage != null)
            {
                _previewImage.sprite = ProceduralSpriteFactory.GetTubeVisuals(info.Type).Preview;
            }
            if (_tubeNameText != null)
            {
                _tubeNameText.text = info.DisplayName;
            }
        }
    }
}
