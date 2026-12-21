using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.Gameplay
{
    /// <summary>
    /// Orchestrates in-level events (Blackout, LabQuake, GoldenCatalyst, BlindDye, Overheat)
    /// with progressive pacing, warnings, and pause awareness.
    /// </summary>
    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        public LevelEventType CurrentEvent { get; private set; } = LevelEventType.None;
        public bool IsWarning { get; private set; }
        public bool IsGoldenCatalystActive => CurrentEvent == LevelEventType.GoldenCatalyst && !IsWarning;

        public event Action<string, Color, bool> OnEventBannerChanged;
        public event Action<bool> OnBlackoutChanged;
        public event Action<Color, bool> OnScreenTintChanged;

        private List<LevelEventType> _pool = new List<LevelEventType>();
        private LevelEventType _lastTriggered = LevelEventType.None;
        private int _currentLevel = 1;
        private Coroutine _loopRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelStarted += HandleLevelStarted;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelStarted -= HandleLevelStarted;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void HandleLevelStarted(LevelConfig config)
        {
            ResetAllEvents();
            _currentLevel = config != null ? config.LevelNumber : 1;
            _pool = LevelEventInfo.GetEventPoolForLevel(_currentLevel);
            _lastTriggered = LevelEventType.None;

            if (_pool.Count > 0)
            {
                _loopRoutine = StartCoroutine(EventLoopRoutine());
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (state != GameState.Playing && state != GameState.Paused && state != GameState.EventGuide)
            {
                ResetAllEvents();
            }
        }

        private void ResetAllEvents()
        {
            if (_loopRoutine != null)
            {
                StopCoroutine(_loopRoutine);
                _loopRoutine = null;
            }
            DeactivateCurrentEffects();
            CurrentEvent = LevelEventType.None;
            IsWarning = false;
            OnEventBannerChanged?.Invoke(string.Empty, Color.white, false);
        }

        private IEnumerator EventLoopRoutine()
        {
            // Initial grace period at start of level
            yield return WaitPlayingSeconds(6.0f);

            while (true)
            {
                LevelEventType next = PickNextEvent();
                if (next == LevelEventType.None) yield break;

                LevelEventInfo info = LevelEventInfo.GetInfo(next);

                // 1. Warning phase
                CurrentEvent = next;
                IsWarning = true;
                AudioManager.Instance?.PlayEventWarning();
                OnEventBannerChanged?.Invoke($"SẮP CÓ: {info.Title}", info.AccentColor, true);
                yield return WaitPlayingSeconds(info.WarningSeconds);

                // 2. Active phase
                IsWarning = false;
                OnEventBannerChanged?.Invoke($"ĐANG DIỄN RA: {info.Title}", info.AccentColor, true);
                ActivateEffect(next, info.AccentColor);

                float activeLeft = info.ActiveSeconds;
                while (activeLeft > 0f)
                {
                    if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                    {
                        if (next == LevelEventType.Overheat && GameManager.Instance.IsTimeFrozen)
                        {
                            // Freeze Booster cancels Overheat immediately
                            break;
                        }
                        activeLeft -= Time.deltaTime;
                    }
                    yield return null;
                }

                // 3. Cleanup & Cooldown
                DeactivateCurrentEffects();
                CurrentEvent = LevelEventType.None;
                OnEventBannerChanged?.Invoke(string.Empty, Color.white, false);

                float cooldown = (_currentLevel >= 20 && _currentLevel % 10 == 0)
                    ? UnityEngine.Random.Range(7.0f, 9.5f)
                    : UnityEngine.Random.Range(10.0f, 13.5f);
                yield return WaitPlayingSeconds(cooldown);
            }
        }

        private IEnumerator WaitPlayingSeconds(float seconds)
        {
            float left = seconds;
            while (left > 0f)
            {
                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
                {
                    left -= Time.deltaTime;
                }
                yield return null;
            }
        }

        private LevelEventType PickNextEvent()
        {
            if (_pool == null || _pool.Count == 0) return LevelEventType.None;
            if (_pool.Count == 1) return _pool[0];

            var candidates = new List<LevelEventType>(_pool.Count);
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != _lastTriggered) candidates.Add(_pool[i]);
            }
            LevelEventType chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            _lastTriggered = chosen;
            return chosen;
        }

        private void ActivateEffect(LevelEventType evt, Color accent)
        {
            switch (evt)
            {
                case LevelEventType.Blackout:
                    OnBlackoutChanged?.Invoke(true);
                    break;

                case LevelEventType.LabQuake:
                    StartCoroutine(CameraShakeRoutine());
                    BoardController.Instance?.SwapTwoRandomTubes();
                    break;

                case LevelEventType.GoldenCatalyst:
                    OnScreenTintChanged?.Invoke(new Color(1f, 0.84f, 0.15f, 0.16f), true);
                    break;

                case LevelEventType.BlindDye:
                    BoardController.Instance?.SetBlindDye(true);
                    OnScreenTintChanged?.Invoke(new Color(0.55f, 0.35f, 0.95f, 0.14f), true);
                    break;

                case LevelEventType.Overheat:
                    if (GameManager.Instance != null && !GameManager.Instance.IsTimeFrozen)
                    {
                        GameManager.Instance.TimeSpeedMultiplier = 1.5f;
                    }
                    OnScreenTintChanged?.Invoke(new Color(1f, 0.22f, 0.22f, 0.22f), true);
                    break;
            }
        }

        private void DeactivateCurrentEffects()
        {
            OnBlackoutChanged?.Invoke(false);
            OnScreenTintChanged?.Invoke(Color.clear, false);
            BoardController.Instance?.SetBlindDye(false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TimeSpeedMultiplier = 1f;
            }
        }

        private IEnumerator CameraShakeRoutine()
        {
            Camera cam = Camera.main;
            if (cam == null) yield break;
            Vector3 origin = cam.transform.position;
            float t = 0f;
            float dur = 0.45f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float amp = 0.14f * (1f - t / dur);
                cam.transform.position = origin + new Vector3(UnityEngine.Random.Range(-amp, amp), UnityEngine.Random.Range(-amp, amp), 0f);
                yield return null;
            }
            cam.transform.position = origin;
        }
    }
}
