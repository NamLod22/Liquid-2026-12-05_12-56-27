using UnityEngine;
using LiquidSort.Data;

namespace LiquidSort.Core
{
    /// <summary>
    /// PlayerPrefs-backed persistence for container selection, level progress, scores, and audio settings.
    /// </summary>
    public static class SaveSystem
    {
        private const string KeyTubeStyle = "LiquidSort_TubeStyle";
        private const string KeyHighestLevel = "LiquidSort_HighestLevel";
        private const string KeyBestScorePrefix = "LiquidSort_BestScore_";
        private const string KeyBestTimePrefix = "LiquidSort_BestTime_";
        private const string KeySfxVol = "LiquidSort_SfxVol";
        private const string KeyMusicVol = "LiquidSort_MusicVol";
        private const string KeySfxMuted = "LiquidSort_SfxMuted";
        private const string KeyMusicMuted = "LiquidSort_MusicMuted";
        private const string KeyBestTotalScore = "LiquidSort_BestTotalScore";
        private const string KeyGold = "LiquidSort_Gold";
        private const string KeyBoosterPrefix = "LiquidSort_Booster_";
        private const string KeyEventGuidePrefix = "LiquidSort_EvtGuide_";
        private const string KeyCurrentRunLevel = "LiquidSort_CurrentRunLevel";
        private const string KeyCurrentRunScore = "LiquidSort_CurrentRunScore";
        private const string KeyAdminMode = "LiquidSort_AdminMode";

        public static bool IsAdminMode
        {
            get => PlayerPrefs.GetInt(KeyAdminMode, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyAdminMode, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static int CurrentRunLevel
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(KeyCurrentRunLevel, 1));
            set
            {
                PlayerPrefs.SetInt(KeyCurrentRunLevel, Mathf.Max(1, value));
                PlayerPrefs.Save();
            }
        }

        public static int CurrentRunScore
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(KeyCurrentRunScore, 0));
            set
            {
                PlayerPrefs.SetInt(KeyCurrentRunScore, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int Gold
        {
            get => PlayerPrefs.GetInt(KeyGold, 100);
            set
            {
                PlayerPrefs.SetInt(KeyGold, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int GetBoosterCount(BoosterType type)
        {
            return PlayerPrefs.GetInt(KeyBoosterPrefix + (int)type, 1);
        }

        public static void SetBoosterCount(BoosterType type, int count)
        {
            PlayerPrefs.SetInt(KeyBoosterPrefix + (int)type, Mathf.Max(0, count));
            PlayerPrefs.Save();
        }

        public static void AddBooster(BoosterType type, int delta)
        {
            SetBoosterCount(type, GetBoosterCount(type) + delta);
        }

        public static bool HasSeenEventGuide(LevelEventType evt)
        {
            if (evt == LevelEventType.None) return true;
            return PlayerPrefs.GetInt(KeyEventGuidePrefix + (int)evt, 0) == 1;
        }

        public static void MarkEventGuideSeen(LevelEventType evt)
        {
            if (evt == LevelEventType.None) return;
            PlayerPrefs.SetInt(KeyEventGuidePrefix + (int)evt, 1);
            PlayerPrefs.Save();
        }

        public static int GetSeenEventGuideCount()
        {
            int count = 0;
            for (int i = 0; i < LevelEventInfo.All.Length; i++)
            {
                if (HasSeenEventGuide(LevelEventInfo.All[i].Type))
                {
                    count++;
                }
            }
            return count;
        }

        public static void ResetAllEventGuides()
        {
            for (int i = 0; i < LevelEventInfo.All.Length; i++)
            {
                PlayerPrefs.DeleteKey(KeyEventGuidePrefix + (int)LevelEventInfo.All[i].Type);
            }
            PlayerPrefs.Save();
        }

        public static int BestTotalScore
        {
            get => PlayerPrefs.GetInt(KeyBestTotalScore, 0);
            set
            {
                PlayerPrefs.SetInt(KeyBestTotalScore, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static TubeStyleType SelectedTubeStyle
        {
            get
            {
                int val = PlayerPrefs.GetInt(KeyTubeStyle, (int)TubeStyleType.Beaker);
                if (val < 0 || val > (int)TubeStyleType.RoundFlask)
                {
                    val = 0;
                }
                return (TubeStyleType)val;
            }
            set
            {
                PlayerPrefs.SetInt(KeyTubeStyle, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static int HighestUnlockedLevel
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(KeyHighestLevel, 1));
            set
            {
                PlayerPrefs.SetInt(KeyHighestLevel, Mathf.Max(1, value));
                PlayerPrefs.Save();
            }
        }

        public static int GetBestScore(int level)
        {
            return PlayerPrefs.GetInt(KeyBestScorePrefix + level, 0);
        }

        public static float GetBestTime(int level)
        {
            return PlayerPrefs.GetFloat(KeyBestTimePrefix + level, 0f);
        }

        public static bool SaveLevelResult(int level, int score, float timeSeconds)
        {
            int prevBest = GetBestScore(level);
            bool isNewBest = score > prevBest;
            if (isNewBest)
            {
                PlayerPrefs.SetInt(KeyBestScorePrefix + level, score);
            }

            float prevTime = GetBestTime(level);
            if (prevTime <= 0f || timeSeconds < prevTime)
            {
                PlayerPrefs.SetFloat(KeyBestTimePrefix + level, timeSeconds);
            }

            if (level >= HighestUnlockedLevel)
            {
                PlayerPrefs.SetInt(KeyHighestLevel, level + 1);
            }

            PlayerPrefs.Save();
            return isNewBest;
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfxVol, 0.85f);
            set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KeyMusicVol, 0.45f);
            set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool SfxMuted
        {
            get => PlayerPrefs.GetInt(KeySfxMuted, 0) == 1;
            set { PlayerPrefs.SetInt(KeySfxMuted, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool MusicMuted
        {
            get => PlayerPrefs.GetInt(KeyMusicMuted, 0) == 1;
            set { PlayerPrefs.SetInt(KeyMusicMuted, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
