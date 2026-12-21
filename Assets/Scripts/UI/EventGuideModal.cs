using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;

namespace LiquidSort.UI
{
    /// <summary>
    /// Event Guide modal styled after reference Image 9:
    /// Dark rounded panel with bright green border, overlapping chunky cartoon header,
    /// outlined bullet lines, and overlapping MENU / PLAY buttons at the bottom corners.
    /// </summary>
    public class EventGuideModal : MonoBehaviour
    {
        private Text _titleText;
        private Text _eventNameText;
        private readonly Text[] _bulletTexts = new Text[3];
        private Image _badgeIcon;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.85f);

            // Main dark card with bright green border (Image 9 style)
            var card = UIHelper.CreateRoundedBox(transform, "GuideCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(920f, 820f),
                UIHelper.Hex("#1A1F40"), UIHelper.Hex("#10132B"), UIHelper.GreenTop, 32, false);

            // Overlapping top-left chunky cartoon title
            var titleRt = UIHelper.CreateRect(card.transform, "Header", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280f, 8f), new Vector2(560f, 100f));
            _titleText = UIHelper.CreateText(titleRt, "Txt", "HƯỚNG DẪN", 62, UIHelper.GreenTop, TextAnchor.MiddleLeft, FontStyle.Bold, true);

            // Event subtitle + accent badge
            var badgeBg = UIHelper.CreateRoundedBox(card.transform, "EventBadge", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(780f, 86f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.CyanAccent, 22, false);
            _badgeIcon = badgeBg;
            _eventNameText = UIHelper.CreateText(badgeBg.transform, "Txt", "MẤT ĐIỆN (BLACKOUT)", 38, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // 3 Bold outlined cartoon bullet lines
            for (int i = 0; i < 3; i++)
            {
                var lineRt = UIHelper.CreateRect(card.transform, $"Bullet_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 95f - i * 135f), new Vector2(820f, 115f));
                _bulletTexts[i] = UIHelper.CreateText(lineRt, "Txt", "", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            }

            // Overlapping MENU (bottom-left) and PLAY (bottom-right) buttons matching Image 9
            var menuBtn = UIHelper.CreateGlossyButton(card.transform, "MenuBtn", "MENU", new Vector2(-285f, -405f), new Vector2(250f, 96f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 38, true);

            var playBtn = UIHelper.CreateGlossyButton(card.transform, "PlayBtn", "PLAY", new Vector2(285f, -405f), new Vector2(250f, 96f), () =>
            {
                GameManager.Instance?.ConfirmEventGuideAndPlay();
            }, 40, true);
        }

        public void Show(LevelEventType evt)
        {
            gameObject.SetActive(true);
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
