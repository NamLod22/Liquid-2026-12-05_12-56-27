using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Carousel Tube Selection with proportional anchors so title, tube preview, name,
    /// and buttons never overlap on any aspect ratio.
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

            var titleRt = UIHelper.CreateRect(transform, "Title", new Vector2(0.5f, 0.90f), new Vector2(0.5f, 0.90f), Vector2.zero, new Vector2(920f, 110f));
            UIHelper.CreateText(titleRt, "Txt", "SELECT TUBE", 70, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Proportional container for vessel preview so it never touches title or name
            var previewGo = new GameObject("PreviewTube", typeof(RectTransform));
            previewGo.transform.SetParent(transform, false);
            var previewRt = previewGo.GetComponent<RectTransform>();
            previewRt.anchorMin = new Vector2(0.22f, 0.34f);
            previewRt.anchorMax = new Vector2(0.78f, 0.78f);
            previewRt.offsetMin = Vector2.zero;
            previewRt.offsetMax = Vector2.zero;
            _previewImage = previewGo.AddComponent<Image>();
            _previewImage.preserveAspect = true;
            _previewImage.raycastTarget = false;

            var nameRt = UIHelper.CreateRect(transform, "TubeName", new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(760f, 60f));
            _tubeNameText = UIHelper.CreateText(nameRt, "Txt", "", 38, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Carousel controls: [<-] [SELECT] [->]
            CreateArrowButton("PrevBtn", false, new Vector2(0.5f, 0.17f), new Vector2(-260f, 0f), () => Cycle(-1));

            var selBtn = UIHelper.CreateGlossyButton(transform, "SelectBtn", "SELECT", Vector2.zero, new Vector2(330f, 108f), () =>
            {
                TubeStyleInfo[] styles = TubeStyleInfo.All;
                TubeStyleType chosen = styles[_currentIndex].Type;
                GameManager.Instance?.SelectTubeStyle(chosen);
                int lvl = SaveSystem.HighestUnlockedLevel;
                GameManager.Instance?.StartLevel(lvl);
            }, 44, true);
            var selRt = selBtn.GetComponent<RectTransform>();
            selRt.anchorMin = new Vector2(0.5f, 0.17f);
            selRt.anchorMax = new Vector2(0.5f, 0.17f);
            selRt.anchoredPosition = Vector2.zero;

            CreateArrowButton("NextBtn", true, new Vector2(0.5f, 0.17f), new Vector2(260f, 0f), () => Cycle(1));

            var backBtn = UIHelper.CreateGlossyButton(transform, "BackBtn", "BACK", Vector2.zero, new Vector2(250f, 76f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 30, false);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.5f, 0.065f);
            backRt.anchorMax = new Vector2(0.5f, 0.065f);
            backRt.anchoredPosition = Vector2.zero;

            Refresh();
        }

        private void CreateArrowButton(string name, bool right, Vector2 anchor, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var img = UIHelper.CreateRoundedBox(transform, name, anchor, anchor,
                pos, new Vector2(114f, 108f), UIHelper.GreenTop, UIHelper.GreenBottom, UIHelper.GreenBorder, 28, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var iconRt = UIHelper.CreateRect(img.transform, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 62f));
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
