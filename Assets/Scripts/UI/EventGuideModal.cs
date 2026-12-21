using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;

namespace LiquidSort.UI
{
    /// <summary>
    /// Event Guide modal styled after reference Image 9:
    /// Shows when encountering any of the 5 events for the first time (stops once all 5 are seen),
    /// clearly explaining its gameplay effect with overlapping cartoon header and MENU/PLAY buttons.
    /// </summary>
    public class EventGuideModal : MonoBehaviour
    {
        private Text _titleText;
        private Text _eventNameText;
        private readonly Text[] _bulletTexts = new Text[3];

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.86f);

            // Responsive dark card with bright green border (Image 9 style)
            var card = UIHelper.CreateRoundedBox(transform, "GuideCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(880f, 760f),
                UIHelper.Hex("#1A1F40"), UIHelper.Hex("#10132B"), UIHelper.GreenTop, 32, false);

            // Overlapping top-left chunky cartoon title
            var titleRt = UIHelper.CreateRect(card.transform, "Header", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(310f, 12f), new Vector2(620f, 96f));
            _titleText = UIHelper.CreateText(titleRt, "Txt", "SỰ KIỆN MỚI (1/5)", 52, UIHelper.GreenTop, TextAnchor.MiddleLeft, FontStyle.Bold, true);

            // Event subtitle badge
            var badgeBg = UIHelper.CreateRoundedBox(card.transform, "EventBadge", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -108f), new Vector2(760f, 80f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.CyanAccent, 22, false);
            _eventNameText = UIHelper.CreateText(badgeBg.transform, "Txt", "MẤT ĐIỆN (BLACKOUT)", 36, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Section label
            var effectLblRt = UIHelper.CreateRect(card.transform, "EffectLabel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -182f), new Vector2(780f, 44f));
            UIHelper.CreateText(effectLblRt, "Txt", "TÁC ĐỘNG ĐẾN MÀN CHƠI:", 26, UIHelper.AmberTop, TextAnchor.MiddleLeft, FontStyle.Bold, true);

            // 3 Bold outlined cartoon bullet lines
            for (int i = 0; i < 3; i++)
            {
                var lineRt = UIHelper.CreateRect(card.transform, $"Bullet_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 65f - i * 120f), new Vector2(780f, 108f));
                _bulletTexts[i] = UIHelper.CreateText(lineRt, "Txt", "", 27, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            }

            // Overlapping MENU (bottom-left) and PLAY (bottom-right) buttons matching Image 9
            UIHelper.CreateGlossyButton(card.transform, "MenuBtn", "MENU", new Vector2(-275f, -372f), new Vector2(240f, 92f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 36, true);

            UIHelper.CreateGlossyButton(card.transform, "PlayBtn", "PLAY", new Vector2(275f, -372f), new Vector2(240f, 92f), () =>
            {
                GameManager.Instance?.ConfirmEventGuideAndPlay();
            }, 38, true);
        }

        public void Show(LevelEventType evt)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            int step = Mathf.Min(LevelEventInfo.All.Length, SaveSystem.GetSeenEventGuideCount() + 1);
            if (_titleText != null)
            {
                _titleText.text = $"SỰ KIỆN MỚI ({step}/{LevelEventInfo.All.Length})";
            }

            LevelEventInfo info = LevelEventInfo.GetInfo(evt);
            if (_eventNameText != null)
            {
                _eventNameText.text = info.Title;
                _eventNameText.color = info.AccentColor;
            }

            for (int i = 0; i < _bulletTexts.Length; i++)
            {
                if (_bulletTexts[i] != null)
                {
                    _bulletTexts[i].text = (info.BulletLines != null && i < info.BulletLines.Length)
                        ? $"• {info.BulletLines[i]}"
                        : string.Empty;
                }
            }
        }
    }
}
