using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait Level Complete modal showing 1..100 score, rank, time, and +Gold earned.
    /// </summary>
    public class LevelCompleteModal : MonoBehaviour
    {
        private Text _titleText;
        private Text _timeText;
        private Text _scoreText;
        private Text _rankText;
        private Text _goldEarnedText;
        private Text _bestText;
        private Coroutine _animRoutine;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.82f);

            var card = UIHelper.CreateRoundedBox(transform, "WinCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 820f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.DarkCardBorder, 32, false);

            var titleRt = UIHelper.CreateRect(card.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(760f, 84f));
            _titleText = UIHelper.CreateText(titleRt, "Txt", "HOÀN THÀNH MÀN 1!", 46, UIHelper.GreenTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Rank badge
            var rankRt = UIHelper.CreateRect(card.transform, "Rank", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-215f, 130f), new Vector2(180f, 180f));
            var rankBg = UIHelper.CreateRoundedBox(rankRt, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.14f, 0.18f, 0.42f), new Color(0.10f, 0.12f, 0.30f), UIHelper.DarkCardBorder, 32, false);
            _rankText = UIHelper.CreateText(rankBg.transform, "Txt", "S", 96, UIHelper.GreenTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            // Score 1..100
            var scoreRt = UIHelper.CreateRect(card.transform, "Score", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, 165f), new Vector2(400f, 100f));
            _scoreText = UIHelper.CreateText(scoreRt, "Txt", "100 / 100", 66, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var timeRt = UIHelper.CreateRect(card.transform, "Time", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, 92f), new Vector2(400f, 54f));
            _timeText = UIHelper.CreateText(timeRt, "Txt", "Thời gian: 0.0s", 30, UIHelper.CyanAccent, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var goldRt = UIHelper.CreateRect(card.transform, "GoldEarned", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(680f, 64f));
            _goldEarnedText = UIHelper.CreateText(goldRt, "Txt", "+70 GOLD", 44, UIHelper.AmberTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var bestRt = UIHelper.CreateRect(card.transform, "Best", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(680f, 52f));
            _bestText = UIHelper.CreateText(bestRt, "Txt", "Kỷ lục: 100/100", 28, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            UIHelper.CreateGlossyButton(card.transform, "NextBtn", "MÀN TIẾP THEO", new Vector2(0f, -205f), new Vector2(460f, 106f), () =>
            {
                GameManager.Instance?.StartNextLevel();
            }, 38, true);

            UIHelper.CreateGlossyButton(card.transform, "ReplayBtn", "CHƠI LẠI", new Vector2(-190f, -335f), new Vector2(300f, 84f), () =>
            {
                GameManager.Instance?.RestartCurrentLevel();
            }, 30, false);

            UIHelper.CreateGlossyButton(card.transform, "MenuBtn", "MENU", new Vector2(190f, -335f), new Vector2(300f, 84f), () =>
            {
                GameManager.Instance?.ShowMainMenu();
            }, 30, false);
        }

        public void Show(int level, float elapsedSeconds, int score, int bestScore, bool isNewBest, int goldEarned)
        {
            gameObject.SetActive(true);
            _titleText.text = $"HOÀN THÀNH MÀN {level}!";
            _timeText.text = $"Thời gian: {elapsedSeconds:0.0}s";
            _rankText.text = ScoreCalculator.GetRankLabel(score);
            _rankText.color = ScoreCalculator.GetRankColor(score);
            _goldEarnedText.text = $"+{goldEarned} GOLD";
            _bestText.text = isNewBest ? $"KỶ LỤC MỚI: {bestScore} / 100!" : $"Điểm cao nhất: {bestScore} / 100";

            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(AnimateScoreRoutine(score));
        }

        private IEnumerator AnimateScoreRoutine(int targetScore)
        {
            float dur = 0.55f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                int shown = Mathf.RoundToInt(Mathf.Lerp(1f, targetScore, Mathf.SmoothStep(0f, 1f, t / dur)));
                _scoreText.text = $"{shown} / 100";
                yield return null;
            }
            _scoreText.text = $"{targetScore} / 100";
        }
    }
}
