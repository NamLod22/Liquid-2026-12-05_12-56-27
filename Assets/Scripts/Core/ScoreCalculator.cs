using UnityEngine;
using LiquidSort.Data;

namespace LiquidSort.Core
{
    /// <summary>
    /// Computes 1..100 time-based score and rank for a completed level.
    /// Faster completion yields higher score up to 100; slower completion bottoms at 1.
    /// </summary>
    public static class ScoreCalculator
    {
        public static int CalculateScore(float elapsedSeconds, LevelConfig config)
        {
            if (config == null) return 100;
            float parFast = Mathf.Max(2f, config.ParFastSeconds);
            float maxSlow = Mathf.Max(parFast + 5f, config.MaxSlowSeconds);

            if (elapsedSeconds <= parFast) return 100;
            if (elapsedSeconds >= maxSlow) return 1;

            float t = (elapsedSeconds - parFast) / (maxSlow - parFast);
            // Smooth curve: gently rewards fast play without punishing slightly-over-par harshly
            float curved = Mathf.Pow(1f - t, 1.15f);
            int score = Mathf.RoundToInt(Mathf.Lerp(1f, 100f, curved));
            return Mathf.Clamp(score, 1, 100);
        }

        public static float GetScoreRatio(float elapsedSeconds, LevelConfig config)
        {
            int score = CalculateScore(elapsedSeconds, config);
            return Mathf.InverseLerp(1f, 100f, score);
        }

        public static string GetRankLabel(int score)
        {
            if (score >= 90) return "S";
            if (score >= 75) return "A";
            if (score >= 50) return "B";
            return "C";
        }

        public static Color GetRankColor(int score)
        {
            if (score >= 90) return new Color(0.18f, 0.91f, 0.35f); // Bright Green
            if (score >= 75) return new Color(0.09f, 0.83f, 0.82f); // Cyan
            if (score >= 50) return new Color(1.00f, 0.78f, 0.16f); // Gold/Amber
            return new Color(0.95f, 0.35f, 0.35f);                  // Coral Red
        }
    }
}
