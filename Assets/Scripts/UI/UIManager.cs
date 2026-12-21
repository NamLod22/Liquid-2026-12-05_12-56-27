using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Gameplay;

namespace LiquidSort.UI
{
    /// <summary>
    /// Coordinates all uGUI screens and modals over a 1080x1920 Portrait ScreenSpaceOverlay Canvas.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private Canvas _canvas;
        private MainMenuPanel _mainMenu;
        private TubeSelectPanel _tubeSelect;
        private LevelSelectPanel _levelSelect;
        private GameplayHUD _hud;
        private SettingsModal _settings;
        private LevelCompleteModal _levelComplete;
        private GameOverModal _gameOver;
        private EventGuideModal _eventGuide;
        private ShopModal _shop;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildCanvasAndPanels();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnLevelStarted += HandleLevelStarted;
                GameManager.Instance.OnTimerUpdated += HandleTimerUpdated;
                GameManager.Instance.OnLevelCompleted += HandleLevelCompleted;
                GameManager.Instance.OnGameOver += HandleGameOver;
                GameManager.Instance.OnTubeStyleChanged += HandleTubeStyleChanged;
                GameManager.Instance.OnGoldChanged += HandleGoldOrBoosterChanged;
                GameManager.Instance.OnBoostersChanged += HandleBoostersChanged;
                GameManager.Instance.OnShowEventGuide += HandleShowEventGuide;
                HandleStateChanged(GameManager.Instance.CurrentState);
            }

            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventBannerChanged += _hud.SetEventBanner;
                EventManager.Instance.OnBlackoutChanged += _hud.SetBlackout;
                EventManager.Instance.OnScreenTintChanged += _hud.SetScreenTint;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnLevelStarted -= HandleLevelStarted;
                GameManager.Instance.OnTimerUpdated -= HandleTimerUpdated;
                GameManager.Instance.OnLevelCompleted -= HandleLevelCompleted;
                GameManager.Instance.OnGameOver -= HandleGameOver;
                GameManager.Instance.OnTubeStyleChanged -= HandleTubeStyleChanged;
                GameManager.Instance.OnGoldChanged -= HandleGoldOrBoosterChanged;
                GameManager.Instance.OnBoostersChanged -= HandleBoostersChanged;
                GameManager.Instance.OnShowEventGuide -= HandleShowEventGuide;
            }

            if (EventManager.Instance != null && _hud != null)
            {
                EventManager.Instance.OnEventBannerChanged -= _hud.SetEventBanner;
                EventManager.Instance.OnBlackoutChanged -= _hud.SetBlackout;
                EventManager.Instance.OnScreenTintChanged -= _hud.SetScreenTint;
            }
        }

        private void BuildCanvasAndPanels()
        {
            var canvasGo = new GameObject("UICanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            _mainMenu = CreateSubPanel<MainMenuPanel>("MainMenuPanel");
            _mainMenu.Build(_canvas.transform);

            _tubeSelect = CreateSubPanel<TubeSelectPanel>("TubeSelectPanel");
            _tubeSelect.Build(_canvas.transform);

            _levelSelect = CreateSubPanel<LevelSelectPanel>("LevelSelectPanel");
            _levelSelect.Build(_canvas.transform);

            _hud = CreateSubPanel<GameplayHUD>("GameplayHUD");
            _hud.Build(_canvas.transform);

            _settings = CreateSubPanel<SettingsModal>("SettingsModal");
            _settings.Build(_canvas.transform);

            _levelComplete = CreateSubPanel<LevelCompleteModal>("LevelCompleteModal");
            _levelComplete.Build(_canvas.transform);

            _gameOver = CreateSubPanel<GameOverModal>("GameOverModal");
            _gameOver.Build(_canvas.transform);

            _eventGuide = CreateSubPanel<EventGuideModal>("EventGuideModal");
            _eventGuide.Build(_canvas.transform);
            _eventGuide.gameObject.SetActive(false);

            _shop = CreateSubPanel<ShopModal>("ShopModal");
            _shop.Build(_canvas.transform);
            _shop.gameObject.SetActive(false);
        }

        private T CreateSubPanel<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_canvas.transform, false);
            return go.AddComponent<T>();
        }

        private void HandleStateChanged(GameState state)
        {
            _mainMenu.gameObject.SetActive(state == GameState.MainMenu);
            _tubeSelect.gameObject.SetActive(state == GameState.TubeSelect);
            _levelSelect.gameObject.SetActive(state == GameState.LevelSelect);
            _hud.gameObject.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.LevelComplete || state == GameState.GameOver || state == GameState.EventGuide);

            if (state != GameState.Paused) _settings.gameObject.SetActive(false);
            if (state != GameState.LevelComplete) _levelComplete.gameObject.SetActive(false);
            if (state != GameState.GameOver) _gameOver.gameObject.SetActive(false);
            if (state != GameState.EventGuide) _eventGuide.gameObject.SetActive(false);

            if (state == GameState.MainMenu) _mainMenu.Refresh();
            if (state == GameState.TubeSelect) _tubeSelect.Refresh();
            if (state == GameState.LevelSelect) _levelSelect.Refresh();
        }

        private void HandleLevelStarted(LevelConfig config)
        {
            _hud.SetLevel(config);
        }

        private void HandleTimerUpdated(float elapsed)
        {
            _hud.UpdateTimer(elapsed, GameManager.Instance?.CurrentLevelConfig);
        }

        private void HandleLevelCompleted(int level, float time, int score, int bestScore, bool isNewBest, int goldEarned)
        {
            _levelComplete.Show(level, time, score, bestScore, isNewBest, goldEarned);
        }

        private void HandleGameOver(int level, int score, int bestTotalScore, string reason)
        {
            _gameOver.Show(level, score, bestTotalScore, reason);
        }

        private void HandleTubeStyleChanged(TubeStyleType style)
        {
            _mainMenu.Refresh();
        }

        private void HandleGoldOrBoosterChanged(int newGold)
        {
            _mainMenu.Refresh();
            _hud.RefreshGoldAndBoosters();
            if (_shop.gameObject.activeSelf) _shop.Refresh();
        }

        private void HandleBoostersChanged()
        {
            _hud.RefreshGoldAndBoosters();
            if (_shop.gameObject.activeSelf) _shop.Refresh();
        }

        private void HandleShowEventGuide(LevelEventType evt)
        {
            _eventGuide.Show(evt);
        }

        public void OpenSettings()
        {
            bool inGameplay = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            if (inGameplay)
            {
                GameManager.Instance.SetPaused(true);
            }
            _settings.Open(inGameplay);
        }

        public void CloseSettings(bool resumeGameplay)
        {
            _settings.gameObject.SetActive(false);
            if (resumeGameplay && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                GameManager.Instance.SetPaused(false);
            }
        }

        public void OpenShop()
        {
            _shop.Open();
        }

        public void CloseShop()
        {
            _shop.gameObject.SetActive(false);
        }
    }
}
