using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait 1080x1920 Main Menu: chunky cartoon LIQUID SORT title,
    /// bare enlarged tilted tube beside the logo (no card frame), Gold pill, Settings, PLAY, LEVELS, SHOP.
    /// </summary>
    public class MainMenuPanel : MonoBehaviour
    {
        private Image _tubePreviewImg;
        private Text _goldText;
        private Text _playSubText;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Top-left Gold pill
            var (_, goldTxt) = UIHelper.CreateGoldPill(transform, new Vector2(0f, 1f), new Vector2(140f, -86f));
            _goldText = goldTxt;

            // Top-right Settings gear
            UIHelper.CreateGearButton(transform, new Vector2(1f, 1f), new Vector2(-84f, -86f), () =>
            {
                UIManager.Instance?.OpenSettings();
            });

            // Chunky cartoon "LIQUID" letters + "SORT"
            var logoContainer = UIHelper.CreateRect(transform, "Logo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-105f, 340f), new Vector2(700f, 320f));
            string[] letters = { "L", "I", "Q", "U", "I", "D" };
            Color[] letterColors =
            {
                UIHelper.Hex("#13D48E"),
                UIHelper.Hex("#8817E8"),
                UIHelper.Hex("#FF168E"),
                UIHelper.Hex("#FF8800"),
                UIHelper.Hex("#284CFF"),
                UIHelper.Hex("#17D4D1")
            };

            float startX = -255f;
            float stepX = 102f;
            for (int i = 0; i < letters.Length; i++)
            {
                var lRt = UIHelper.CreateRect(logoContainer, $"Letter_{letters[i]}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(startX + i * stepX, 75f), new Vector2(120f, 150f));
                UIHelper.CreateText(lRt, "Txt", letters[i], 124, letterColors[i], TextAnchor.MiddleCenter, FontStyle.Bold, true);
            }

            var sortRt = UIHelper.CreateRect(logoContainer, "SortWord", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-15f, -72f), new Vector2(600f, 145f));
            UIHelper.CreateText(sortRt, "Txt", "SORT", 120, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Bare enlarged tube tilted slightly right beside the title (no frame, no text)
            var tubeRt = UIHelper.CreateRect(transform, "LogoTube", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(335f, 330f), new Vector2(250f, 375f));
            tubeRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
            _tubePreviewImg = tubeRt.gameObject.AddComponent<Image>();
            _tubePreviewImg.preserveAspect = true;
            _tubePreviewImg.raycastTarget = false;

            // PLAY & LEVELS row
            UIHelper.CreateGlossyButton(transform, "PlayButton", "PLAY", new Vector2(-190f, -120f), new Vector2(330f, 118f), () =>
            {
                GameManager.Instance?.ShowTubeSelect();
            }, 48, true);

            UIHelper.CreateGlossyButton(transform, "LevelsButton", "LEVELS", new Vector2(190f, -120f), new Vector2(330f, 118f), () =>
            {
                GameManager.Instance?.ShowLevelSelect();
            }, 44, true);

            // SHOP button
            UIHelper.CreateGlossyButton(transform, "ShopButton", "SHOP BOOSTER", new Vector2(0f, -275f), new Vector2(440f, 102f), () =>
            {
                UIManager.Instance?.OpenShop();
            }, 36, false);

            // Progress hint
            var subRt = UIHelper.CreateRect(transform, "ProgressHint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -430f), new Vector2(920f, 60f));
            _playSubText = UIHelper.CreateText(subRt, "Txt", "", 28, new Color(0.76f, 0.82f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            Refresh();
        }

        public void Refresh()
        {
            TubeStyleType style = GameManager.Instance != null ? GameManager.Instance.SelectedTubeStyle : SaveSystem.SelectedTubeStyle;
            TubeVisualSet visuals = ProceduralSpriteFactory.GetTubeVisuals(style);
            if (_tubePreviewImg != null) _tubePreviewImg.sprite = visuals.Preview;
            if (_goldText != null) _goldText.text = SaveSystem.Gold.ToString();
            if (_playSubText != null)
            {
                int runLvl = SaveSystem.CurrentRunLevel;
                int unlocked = SaveSystem.HighestUnlockedLevel;
                _playSubText.text = runLvl > 1
                    ? $"Tiếp tục: LVL {runLvl}  •  Mở khóa: LVL {unlocked}"
                    : $"Bắt đầu: LVL 1  •  Mở khóa: LVL {unlocked}";
            }
        }
    }
}
