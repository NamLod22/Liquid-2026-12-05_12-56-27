using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait 4x6 level selection grid (Levels 1..24) for 1080x1920 mobile.
    /// </summary>
    public class LevelSelectPanel : MonoBehaviour
    {
        private const int TotalDisplayedLevels = 24;
        private readonly List<(Button btn, Image bg, Text title, Text sub)> _cells = new List<(Button, Image, Text, Text)>();

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var titleRt = UIHelper.CreateRect(transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(800f, 100f));
            UIHelper.CreateText(titleRt, "Txt", "CHỌN MÀN CHƠI", 58, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            const int cols = 4;
            const int rows = 6;
            float cellW = 215f;
            float cellH = 165f;
            float gapX = 24f;
            float gapY = 24f;

            float totalW = cols * cellW + (cols - 1) * gapX;
            float totalH = rows * cellH + (rows - 1) * gapY;

            for (int i = 0; i < TotalDisplayedLevels; i++)
            {
                int lvl = i + 1;
                int r = i / cols;
                int c = i % cols;

                float x = -totalW * 0.5f + cellW * 0.5f + c * (cellW + gapX);
                float y = totalH * 0.5f - cellH * 0.5f - r * (cellH + gapY) + 30f;

                var card = UIHelper.CreateRoundedBox(transform, $"Level_{lvl}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, y), new Vector2(cellW, cellH), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.DarkCardBorder, 24, true);

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                int capturedLvl = lvl;
                btn.onClick.AddListener(() =>
                {
                    Visuals.AudioManager.Instance?.PlayClick();
                    GameManager.Instance?.StartLevel(capturedLvl);
                });

                var numRt = UIHelper.CreateRect(card.transform, "Num", new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(195f, 60f));
                var numTxt = UIHelper.CreateText(numRt, "Txt", $"LVL {lvl}", 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

                var subRt = UIHelper.CreateRect(card.transform, "Sub", new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(195f, 44f));
                var subTxt = UIHelper.CreateText(subRt, "Txt", "", 22, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

                _cells.Add((btn, card, numTxt, subTxt));
            }

            UIHelper.CreateGlossyButton(transform, "BackButton", "QUAY LẠI", new Vector2(0f, -740f), new Vector2(320f, 96f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 34, false);

            Refresh();
        }

        public void Refresh()
        {
            int unlocked = SaveSystem.HighestUnlockedLevel;
            bool isAdmin = SaveSystem.IsAdminMode;
            for (int i = 0; i < _cells.Count; i++)
            {
                int lvl = i + 1;
                var cell = _cells[i];
                bool isUnlocked = isAdmin || lvl <= unlocked;
                int best = SaveSystem.GetBestScore(lvl);
                int colors = LevelGenerator.GetColorCountForLevel(lvl);

                cell.btn.interactable = isUnlocked;
                cell.bg.color = isUnlocked ? Color.white : new Color(0.45f, 0.45f, 0.55f, 0.75f);
                cell.title.color = isUnlocked ? Color.white : new Color(0.6f, 0.6f, 0.7f, 0.8f);

                if (!isUnlocked)
                {
                    cell.sub.text = $"Khóa ({colors} màu)";
                    cell.sub.color = new Color(0.6f, 0.65f, 0.78f);
                }
                else if (best > 0)
                {
                    cell.sub.text = $"{best}/100 đ";
                    cell.sub.color = ScoreCalculator.GetRankColor(best);
                }
                else
                {
                    cell.sub.text = $"{colors} màu";
                    cell.sub.color = UIHelper.CyanAccent;
                }
            }
        }
    }
}
