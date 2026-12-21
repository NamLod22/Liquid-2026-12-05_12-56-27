using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait Game Over modal displaying score achieved and restart options.
    /// </summary>
    public class GameOverModal : MonoBehaviour
    {
        private Text _reasonText;
        private Text _levelText;
        private Text _scoreText;
        private Text _bestText;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.86f);

            var card = UIHelper.CreateRoundedBox(transform, "GameOverCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 780f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.Hex("#FF3B4E"), 32, false);

            var titleRt = UIHelper.CreateRect(card.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(720f, 96f));
            UIHelper.CreateText(titleRt, "Txt", "GAME OVER", 72, UIHelper.Hex("#FF3B4E"), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var reasonRt = UIHelper.CreateRect(card.transform, "Reason", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(740f, 54f));
            _reasonText = UIHelper.CreateText(reasonRt, "Txt", "Hết thời gian!", 30, new Color(0.86f, 0.88f, 0.96f), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var lvlRt = UIHelper.CreateRect(card.transform, "Level", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 108f), new Vector2(620f, 54f));
            _levelText = UIHelper.CreateText(lvlRt, "Txt", "Màn: LVL 1", 34, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var scoreRt = UIHelper.CreateRect(card.transform, "Score", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(740f, 96f));
            _scoreText = UIHelper.CreateText(scoreRt, "Txt", "Điểm đạt được: 0", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var bestRt = UIHelper.CreateRect(card.transform, "Best", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), new Vector2(680f, 54f));
            _bestText = UIHelper.CreateText(bestRt, "Txt", "Kỷ lục: 0", 30, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            UIHelper.CreateGlossyButton(card.transform, "RetryLevelBtn", "CHƠI LẠI MÀN NÀY", new Vector2(0f, -170f), new Vector2(480f, 102f), () =>
            {
                GameManager.Instance?.RestartCurrentLevel();
            }, 34, true);

            UIHelper.CreateGlossyButton(card.transform, "RestartAllBtn", "BẮT ĐẦU LẠI (LVL 1)", new Vector2(-180f, -300f), new Vector2(360f, 84f), () =>
            {
                GameManager.Instance?.RestartFromBeginning();
            }, 24, false);

            UIHelper.CreateGlossyButton(card.transform, "MenuBtn", "MENU", new Vector2(215f, -300f), new Vector2(240f, 84f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 28, false);
        }

        public void Show(int level, int score, int bestTotalScore, string reason)
        {
            gameObject.SetActive(true);
            if (_reasonText != null) _reasonText.text = reason;
            if (_levelText != null) _levelText.text = $"Màn: LVL {level}";
            if (_scoreText != null) _scoreText.text = $"Điểm đạt được: {score}";
            if (_bestText != null) _bestText.text = $"Kỷ lục: {bestTotalScore}";
        }
    }
}
