using System;
using UnityEngine;
using LiquidSort.Data;
using LiquidSort.Gameplay;
using LiquidSort.Visuals;

namespace LiquidSort.Core
{
    /// <summary>
    /// Central game state, level lifecycle, timer, Gold economy, boosters, and event guide coordinator.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int CurrentLevelNumber { get; private set; } = 1;
        public LevelConfig CurrentLevelConfig { get; private set; }
        public float ElapsedTime { get; private set; }
        public TubeStyleType SelectedTubeStyle { get; private set; }
        public int TotalSessionScore { get; private set; }
        public string LastGameOverReason { get; private set; }
        public int LastGameOverScore { get; private set; }

        public float TimeSpeedMultiplier { get; set; } = 1f;
        public float FreezeRemainingSeconds { get; private set; }
        public bool IsTimeFrozen => FreezeRemainingSeconds > 0f;
        public LevelEventType PendingGuideEvent { get; private set; } = LevelEventType.None;

        public int Gold => SaveSystem.Gold;
        public const string AdminSecretCode = "220307";
        public bool IsAdminMode => SaveSystem.IsAdminMode;

        public event Action<GameState> OnStateChanged;
        public event Action<LevelConfig> OnLevelStarted;
        public event Action<int, float, int, int, bool, int> OnLevelCompleted; // level, time, score, bestScore, isNewBest, goldEarned
        public event Action<int, int, int, string> OnGameOver; // level, score, bestTotalScore, reason
        public event Action<float> OnTimerUpdated;
        public event Action<TubeStyleType> OnTubeStyleChanged;
        public event Action<int> OnGoldChanged;
        public event Action OnBoostersChanged;
        public event Action<LevelEventType> OnShowEventGuide;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SelectedTubeStyle = SaveSystem.SelectedTubeStyle;
            CurrentLevelNumber = SaveSystem.CurrentRunLevel;
            TotalSessionScore = SaveSystem.CurrentRunScore;
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                if (FreezeRemainingSeconds > 0f)
                {
                    FreezeRemainingSeconds = Mathf.Max(0f, FreezeRemainingSeconds - Time.deltaTime);
                    OnTimerUpdated?.Invoke(ElapsedTime);
                }
                else
                {
                    ElapsedTime += Time.deltaTime * TimeSpeedMultiplier;
                    OnTimerUpdated?.Invoke(ElapsedTime);

                    if (CurrentLevelConfig != null && ElapsedTime >= CurrentLevelConfig.MaxSlowSeconds)
                    {
                        TriggerGameOver("Hết thời gian!", 0);
                    }
                }
            }
        }

        public void ShowMainMenu()
        {
            SetState(GameState.MainMenu);
        }

        public void ShowTubeSelect()
        {
            SetState(GameState.TubeSelect);
        }

        public void ShowLevelSelect()
        {
            SetState(GameState.LevelSelect);
        }

        public void StartLevel(int levelNumber)
        {
            CurrentLevelNumber = Mathf.Max(1, levelNumber);
            if (CurrentLevelNumber == 1)
            {
                TotalSessionScore = 0;
                SaveSystem.CurrentRunScore = 0;
            }
            SaveSystem.CurrentRunLevel = CurrentLevelNumber;

            FreezeRemainingSeconds = 0f;
            TimeSpeedMultiplier = 1f;
            CurrentLevelConfig = LevelGenerator.GenerateLevel(CurrentLevelNumber);
            ElapsedTime = 0f;

            OnLevelStarted?.Invoke(CurrentLevelConfig);
            OnTimerUpdated?.Invoke(ElapsedTime);

            LevelEventType unseenEvent = FindFirstUnseenEventForLevel(CurrentLevelNumber);
            if (unseenEvent != LevelEventType.None)
            {
                PendingGuideEvent = unseenEvent;
                SetState(GameState.EventGuide);
                OnShowEventGuide?.Invoke(unseenEvent);
            }
            else
            {
                PendingGuideEvent = LevelEventType.None;
                SetState(GameState.Playing);
            }
        }

        private LevelEventType FindFirstUnseenEventForLevel(int level)
        {
            // Stop showing guides once all 5 events have been encountered
            if (SaveSystem.GetSeenEventGuideCount() >= LevelEventInfo.All.Length)
            {
                return LevelEventType.None;
            }

            LevelEventType intro = LevelEventInfo.GetNewlyIntroducedEvent(level);
            if (intro != LevelEventType.None && !SaveSystem.HasSeenEventGuide(intro))
            {
                return intro;
            }

            var pool = LevelEventInfo.GetEventPoolForLevel(level);
            for (int i = 0; i < pool.Count; i++)
            {
                if (!SaveSystem.HasSeenEventGuide(pool[i]))
                {
                    return pool[i];
                }
            }
            return LevelEventType.None;
        }

        public void ConfirmEventGuideAndPlay()
        {
            if (PendingGuideEvent != LevelEventType.None)
            {
                SaveSystem.MarkEventGuideSeen(PendingGuideEvent);
                PendingGuideEvent = LevelEventType.None;
            }
            if (CurrentState == GameState.EventGuide)
            {
                SetState(GameState.Playing);
            }
        }

        public void RestartCurrentLevel()
        {
            StartLevel(CurrentLevelNumber);
        }

        public void RestartFromBeginning()
        {
            TotalSessionScore = 0;
            SaveSystem.CurrentRunScore = 0;
            SaveSystem.CurrentRunLevel = 1;
            StartLevel(1);
        }

        public void StartNextLevel()
        {
            StartLevel(CurrentLevelNumber + 1);
        }

        public void SetPaused(bool paused)
        {
            if (paused && CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (!paused && CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void SelectTubeStyle(TubeStyleType style)
        {
            SelectedTubeStyle = style;
            SaveSystem.SelectedTubeStyle = style;
            OnTubeStyleChanged?.Invoke(style);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            SaveSystem.Gold += amount;
            OnGoldChanged?.Invoke(SaveSystem.Gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount <= 0) return true;
            if (SaveSystem.Gold < amount) return false;
            SaveSystem.Gold -= amount;
            OnGoldChanged?.Invoke(SaveSystem.Gold);
            return true;
        }

        public bool TryBuyBoosterToInventory(BoosterType type)
        {
            BoosterInfo info = BoosterInfo.GetInfo(type);
            if (!TrySpendGold(info.CostGold))
            {
                AudioManager.Instance?.PlayInvalid();
                return false;
            }
            SaveSystem.AddBooster(type, 1);
            AudioManager.Instance?.PlayGoldEarned();
            OnBoostersChanged?.Invoke();
            return true;
        }

        public void ActivateFreeze(float seconds)
        {
            FreezeRemainingSeconds = Mathf.Max(FreezeRemainingSeconds, seconds);
            if (TimeSpeedMultiplier > 1f)
            {
                TimeSpeedMultiplier = 1f;
            }
            OnTimerUpdated?.Invoke(ElapsedTime);
        }

        public bool TryUnlockAdmin(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Trim() != AdminSecretCode)
            {
                AudioManager.Instance?.PlayInvalid();
                return false;
            }
            SaveSystem.IsAdminMode = true;
            AudioManager.Instance?.PlayLevelWin();
            OnBoostersChanged?.Invoke();
            OnGoldChanged?.Invoke(SaveSystem.Gold);
            return true;
        }

        public void DisableAdminMode()
        {
            SaveSystem.IsAdminMode = false;
            OnBoostersChanged?.Invoke();
            OnGoldChanged?.Invoke(SaveSystem.Gold);
        }

        public bool TryUseOrBuyBooster(BoosterType type)
        {
            if (CurrentState != GameState.Playing) return false;

            if (IsAdminMode)
            {
                if (!ExecuteBoosterEffect(type))
                {
                    AudioManager.Instance?.PlayInvalid();
                    return false;
                }
                AudioManager.Instance?.PlayBooster();
                OnBoostersChanged?.Invoke();
                return true;
            }

            int owned = SaveSystem.GetBoosterCount(type);
            BoosterInfo info = BoosterInfo.GetInfo(type);

            if (owned <= 0 && SaveSystem.Gold < info.CostGold)
            {
                AudioManager.Instance?.PlayInvalid();
                return false;
            }

            if (!ExecuteBoosterEffect(type))
            {
                AudioManager.Instance?.PlayInvalid();
                return false;
            }

            if (owned > 0)
            {
                SaveSystem.AddBooster(type, -1);
            }
            else
            {
                TrySpendGold(info.CostGold);
            }

            AudioManager.Instance?.PlayBooster();
            OnBoostersChanged?.Invoke();
            return true;
        }

        private bool ExecuteBoosterEffect(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.ExtraTube:
                    return BoardController.Instance != null && BoardController.Instance.AddExtraEmptyTube();

                case BoosterType.FreezeTime:
                    ActivateFreeze(15f);
                    return true;

                case BoosterType.Hint:
                    return BoardController.Instance != null && BoardController.Instance.TriggerHintMove();

                default:
                    return false;
            }
        }

        public void CompleteCurrentLevel()
        {
            if (CurrentState != GameState.Playing) return;

            SetState(GameState.LevelComplete);
            int score = ScoreCalculator.CalculateScore(ElapsedTime, CurrentLevelConfig);
            int colorCount = CurrentLevelConfig != null ? CurrentLevelConfig.ColorCount : 2;
            int goldEarned = 10 + (score / 2) + (colorCount * 5);

            AddGold(goldEarned);

            TotalSessionScore += score;
            SaveSystem.CurrentRunScore = TotalSessionScore;
            SaveSystem.CurrentRunLevel = CurrentLevelNumber + 1;
            if (TotalSessionScore > SaveSystem.BestTotalScore)
            {
                SaveSystem.BestTotalScore = TotalSessionScore;
            }

            bool isNewBest = SaveSystem.SaveLevelResult(CurrentLevelNumber, score, ElapsedTime);
            int bestScore = SaveSystem.GetBestScore(CurrentLevelNumber);

            OnLevelCompleted?.Invoke(CurrentLevelNumber, ElapsedTime, score, bestScore, isNewBest, goldEarned);
        }

        public void TriggerGameOver(string reason, int solvedNonEmptyTubes = 0)
        {
            if (CurrentState != GameState.Playing) return;

            SetState(GameState.GameOver);
            int colorCount = CurrentLevelConfig != null ? Mathf.Max(1, CurrentLevelConfig.ColorCount) : 1;
            int partialScore = Mathf.RoundToInt((solvedNonEmptyTubes / (float)colorCount) * 25f);
            int finalScore = TotalSessionScore + partialScore;

            if (finalScore > SaveSystem.BestTotalScore)
            {
                SaveSystem.BestTotalScore = finalScore;
            }

            LastGameOverReason = reason;
            LastGameOverScore = finalScore;

            // Reset saved run checkpoint back to LVL 1 when player loses
            SaveSystem.CurrentRunLevel = 1;
            SaveSystem.CurrentRunScore = 0;

            AudioManager.Instance?.PlayGameOver();
            OnGameOver?.Invoke(CurrentLevelNumber, finalScore, SaveSystem.BestTotalScore, reason);
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }
    }
}
