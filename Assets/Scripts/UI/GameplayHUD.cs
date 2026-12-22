using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait 1080x1920 Gameplay HUD:
    /// Top: Settings (left) | LVL X (center) | Gold (right).
    /// Bottom: 3 Boosters above draining gray/white timer bar, Live Score below bar.
    /// Includes Blackout spotlight overlay and event banner/tint.
    /// </summary>
    public class GameplayHUD : MonoBehaviour
    {
        private Text _levelText;
        private Text _goldText;
        private Text _liveScoreText;
        private RectTransform _timerFillRt;
        private Image _timerFillImg;

        private GameObject _eventBannerGo;
        private Text _eventBannerText;
        private Image _eventBannerBg;

        private Image _screenTintOverlay;
        private Image _freezeVignetteOverlay;
        private Image _freezeTimerBarOverlay;
        private RectTransform _blackoutSpotlightRt;
        private GameObject _blackoutRoot;

        private readonly List<(BoosterType type, Text badgeText, Image bg, RectTransform btnRt)> _boosterButtons = new List<(BoosterType, Text, Image, RectTransform)>();

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Event Screen Tint Overlay (non-blocking)
            var tintGo = new GameObject("ScreenTintOverlay", typeof(RectTransform));
            tintGo.transform.SetParent(transform, false);
            var tintRt = tintGo.GetComponent<RectTransform>();
            tintRt.anchorMin = Vector2.zero;
            tintRt.anchorMax = Vector2.one;
            tintRt.offsetMin = Vector2.zero;
            tintRt.offsetMax = Vector2.zero;
            _screenTintOverlay = tintGo.AddComponent<Image>();
            _screenTintOverlay.raycastTarget = false;
            _screenTintOverlay.gameObject.SetActive(false);

            // Freeze Screen Edge Vignette Overlay (9:16 edge frost, >85% center empty)
            var freezeVigGo = new GameObject("FreezeVignetteOverlay", typeof(RectTransform));
            freezeVigGo.transform.SetParent(transform, false);
            var fvRt = freezeVigGo.GetComponent<RectTransform>();
            fvRt.anchorMin = Vector2.zero;
            fvRt.anchorMax = Vector2.one;
            fvRt.offsetMin = Vector2.zero;
            fvRt.offsetMax = Vector2.zero;
            _freezeVignetteOverlay = freezeVigGo.AddComponent<Image>();
            _freezeVignetteOverlay.sprite = ProceduralSpriteFactory.GetFreezeVignetteSprite();
            _freezeVignetteOverlay.color = new Color(1f, 1f, 1f, 0f);
            _freezeVignetteOverlay.raycastTarget = false;
            freezeVigGo.SetActive(false);

            // Blackout Spotlight Overlay (non-blocking, follows pointer)
            _blackoutRoot = new GameObject("BlackoutOverlay", typeof(RectTransform));
            _blackoutRoot.transform.SetParent(transform, false);
            var boRt = _blackoutRoot.GetComponent<RectTransform>();
            boRt.anchorMin = Vector2.zero;
            boRt.anchorMax = Vector2.one;
            boRt.offsetMin = Vector2.zero;
            boRt.offsetMax = Vector2.zero;

            var spotGo = new GameObject("Spotlight", typeof(RectTransform));
            spotGo.transform.SetParent(_blackoutRoot.transform, false);
            _blackoutSpotlightRt = spotGo.GetComponent<RectTransform>();
            _blackoutSpotlightRt.sizeDelta = new Vector2(5400f, 5400f);
            var spotImg = spotGo.AddComponent<Image>();
            spotImg.sprite = ProceduralSpriteFactory.GetSpotlightOverlaySprite();
            spotImg.raycastTarget = false;
            _blackoutRoot.SetActive(false);

            // TOP BAR: Settings (left) | LVL X (center) | Gold (right)
            UIHelper.CreateGearButton(transform, new Vector2(0f, 1f), new Vector2(84f, -86f), () =>
            {
                UIManager.Instance?.OpenSettings();
            });

            var lvlRt = UIHelper.CreateRect(transform, "LevelLabel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(360f, 90f));
            _levelText = UIHelper.CreateText(lvlRt, "Txt", "LVL 1", 62, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var (_, goldTxt) = UIHelper.CreateGoldPill(transform, new Vector2(1f, 1f), new Vector2(-132f, -86f));
            _goldText = goldTxt;

            // Event Banner below top bar
            _eventBannerBg = UIHelper.CreateRoundedBox(transform, "EventBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -195f), new Vector2(780f, 70f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.CyanAccent, 20, false);
            _eventBannerGo = _eventBannerBg.gameObject;
            _eventBannerText = UIHelper.CreateText(_eventBannerBg.transform, "Txt", "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            _eventBannerGo.SetActive(false);

            // BOTTOM AREA: 3 Boosters (with cartoon icons) ABOVE gray/white timer bar; Score BELOW timer bar
            BoosterInfo[] boosters = BoosterInfo.All;
            float spacing = 270f;
            float startX = -spacing;
            for (int i = 0; i < boosters.Length; i++)
            {
                BoosterInfo info = boosters[i];
                var bImg = UIHelper.CreateRoundedBox(transform, $"Booster_{info.Type}", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(startX + i * spacing, 225f), new Vector2(235f, 138f),
                    UIHelper.AmberTop, UIHelper.AmberBottom, UIHelper.AmberBorder, 24, true);

                var btn = bImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = bImg;
                BoosterType captured = info.Type;
                RectTransform btnRt = bImg.rectTransform;
                btn.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null && GameManager.Instance.TryUseOrBuyBooster(captured))
                    {
                        StartCoroutine(PunchBoosterButton(btnRt));
                    }
                });

                // Booster 2.5D icon
                var iconRt = UIHelper.CreateRect(bImg.transform, "Icon", new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(88f, 88f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = ProceduralSpriteFactory.GetBoosterIconSprite(info.Type);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                // Short label below icon
                var lblRt = UIHelper.CreateRect(bImg.transform, "Lbl", new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(215f, 34f));
                UIHelper.CreateText(lblRt, "Txt", info.ShortLabel, 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

                // Count / Cost badge at top-right corner
                var badgeBg = UIHelper.CreateRoundedBox(bImg.transform, "BadgeBg", new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-12f, -12f), new Vector2(88f, 36f), UIHelper.GreenTop, UIHelper.GreenBottom, UIHelper.GreenBorder, 12, true);
                var badgeTxt = UIHelper.CreateText(badgeBg.transform, "Txt", "x1", 19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

                _boosterButtons.Add((info.Type, badgeTxt, bImg, btnRt));
            }

            // Gray/White draining Timer Bar (no numeric timer text!)
            var barBg = UIHelper.CreateRoundedBox(transform, "TimerBarBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 118f), new Vector2(820f, 20f),
                new Color(0.35f, 0.37f, 0.48f, 0.65f), new Color(0.35f, 0.37f, 0.48f, 0.65f), Color.clear, 10, false);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(barBg.transform, false);
            _timerFillRt = fillGo.GetComponent<RectTransform>();
            _timerFillRt.anchorMin = Vector2.zero;
            _timerFillRt.anchorMax = Vector2.one;
            _timerFillRt.offsetMin = Vector2.zero;
            _timerFillRt.offsetMax = Vector2.zero;
            _timerFillImg = fillGo.AddComponent<Image>();
            _timerFillImg.sprite = ProceduralSpriteFactory.GetWhiteSprite();
            _timerFillImg.color = Color.white;
            _timerFillImg.raycastTarget = false;

            // Freeze Timer Bar v2 Overlay (9-sliced ice frame over the gray timer bar)
            var freezeBarGo = new GameObject("FreezeTimerBarOverlay", typeof(RectTransform));
            freezeBarGo.transform.SetParent(barBg.transform, false);
            var fbRt = freezeBarGo.GetComponent<RectTransform>();
            fbRt.anchorMin = Vector2.zero;
            fbRt.anchorMax = Vector2.one;
            fbRt.offsetMin = new Vector2(-22f, -26f);
            fbRt.offsetMax = new Vector2(22f, 18f);
            _freezeTimerBarOverlay = freezeBarGo.AddComponent<Image>();
            _freezeTimerBarOverlay.sprite = ProceduralSpriteFactory.GetFreezeTimerBarSprite();
            _freezeTimerBarOverlay.type = Image.Type.Sliced;
            _freezeTimerBarOverlay.color = new Color(1f, 1f, 1f, 0f);
            _freezeTimerBarOverlay.raycastTarget = false;
            freezeBarGo.SetActive(false);

            // Live Score BELOW the gray/white bar
            var scoreRt = UIHelper.CreateRect(transform, "LiveScore", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(520f, 56f));
            _liveScoreText = UIHelper.CreateText(scoreRt, "Txt", "Điểm: 100", 36, UIHelper.GreenTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            RefreshGoldAndBoosters();
        }

        private void Update()
        {
            if (_blackoutRoot != null && _blackoutRoot.activeSelf && _blackoutSpotlightRt != null)
            {
                Vector2 screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                if (Pointer.current != null)
                {
                    screenPos = Pointer.current.position.ReadValue();
                }
                else if (Input.mousePresent)
                {
                    screenPos = Input.mousePosition;
                }
                _blackoutSpotlightRt.position = screenPos;
            }

            UpdateFreezeVisuals();
        }

        private void UpdateFreezeVisuals()
        {
            bool frozen = GameManager.Instance != null && GameManager.Instance.IsTimeFrozen;
            float rem = GameManager.Instance != null ? GameManager.Instance.FreezeRemainingSeconds : 0f;

            float targetVigAlpha = 0f;
            float targetBarAlpha = 0f;
            if (frozen)
            {
                if (rem <= 3f)
                {
                    // Warning blink in the last 3 seconds
                    float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                    targetVigAlpha = Mathf.Lerp(0.30f, 0.85f, blink);
                    targetBarAlpha = Mathf.Lerp(0.45f, 1.0f, blink);
                }
                else
                {
                    // Gentle breathing pulse
                    float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.2f);
                    targetVigAlpha = Mathf.Lerp(0.75f, 0.90f, breath);
                    targetBarAlpha = 1.0f;
                }
            }

            if (_freezeVignetteOverlay != null && _freezeVignetteOverlay.sprite != null)
            {
                float cur = _freezeVignetteOverlay.color.a;
                float next = Mathf.MoveTowards(cur, targetVigAlpha, Time.deltaTime * 3.5f);
                _freezeVignetteOverlay.gameObject.SetActive(frozen || next > 0.01f);
                Color c = _freezeVignetteOverlay.color;
                c.a = next;
                _freezeVignetteOverlay.color = c;
            }

            if (_freezeTimerBarOverlay != null && _freezeTimerBarOverlay.sprite != null)
            {
                float cur = _freezeTimerBarOverlay.color.a;
                float next = Mathf.MoveTowards(cur, targetBarAlpha, Time.deltaTime * 5.0f);
                _freezeTimerBarOverlay.gameObject.SetActive(frozen || next > 0.01f);
                Color c = _freezeTimerBarOverlay.color;
                c.a = next;
                _freezeTimerBarOverlay.color = c;
            }
        }

        private System.Collections.IEnumerator PunchBoosterButton(RectTransform btnRt)
        {
            if (btnRt == null) yield break;
            float t = 0f;
            float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Sin((t / dur) * Mathf.PI);
                btnRt.localScale = Vector3.one * (1f + p * 0.15f);
                yield return null;
            }
            btnRt.localScale = Vector3.one;
        }

        public void SetLevel(LevelConfig config)
        {
            if (_levelText != null && config != null)
            {
                _levelText.text = $"LVL {config.LevelNumber}";
            }
            UpdateTimer(0f, config);
            RefreshGoldAndBoosters();
        }

        public void UpdateTimer(float elapsedSeconds, LevelConfig config)
        {
            float maxTime = config != null ? config.MaxSlowSeconds : 60f;
            float remainingRatio = Mathf.Clamp01(1f - (elapsedSeconds / Mathf.Max(1f, maxTime)));

            if (_timerFillRt != null)
            {
                _timerFillRt.anchorMax = new Vector2(remainingRatio, 1f);
            }
            if (_timerFillImg != null)
            {
                bool frozen = GameManager.Instance != null && GameManager.Instance.IsTimeFrozen;
                if (frozen) _timerFillImg.color = UIHelper.CyanAccent;
                else if (remainingRatio <= 0.22f) _timerFillImg.color = UIHelper.Hex("#FF4D5A");
                else _timerFillImg.color = Color.white;
            }

            int estScore = ScoreCalculator.CalculateScore(elapsedSeconds, config);
            if (_liveScoreText != null)
            {
                _liveScoreText.text = $"Điểm: {estScore}";
                _liveScoreText.color = ScoreCalculator.GetRankColor(estScore);
            }
        }

        public void RefreshGoldAndBoosters()
        {
            if (_goldText != null)
            {
                _goldText.text = SaveSystem.Gold.ToString();
            }

            bool isAdmin = SaveSystem.IsAdminMode;
            for (int i = 0; i < _boosterButtons.Count; i++)
            {
                var item = _boosterButtons[i];
                if (isAdmin)
                {
                    item.badgeText.text = "∞";
                    item.bg.color = Color.white;
                    continue;
                }

                int count = SaveSystem.GetBoosterCount(item.type);
                BoosterInfo info = BoosterInfo.GetInfo(item.type);
                if (count > 0)
                {
                    item.badgeText.text = $"x{count}";
                    item.bg.color = Color.white;
                }
                else
                {
                    item.badgeText.text = $"{info.CostGold}G";
                    item.bg.color = SaveSystem.Gold >= info.CostGold ? new Color(1f, 0.94f, 0.8f) : new Color(0.55f, 0.55f, 0.62f, 0.85f);
                }
            }
        }

        public void SetEventBanner(string text, Color accent, bool visible)
        {
            if (_eventBannerGo == null) return;
            _eventBannerGo.SetActive(visible);
            if (visible && _eventBannerText != null)
            {
                _eventBannerText.text = text;
                _eventBannerText.color = accent;
            }
        }

        public void SetBlackout(bool active)
        {
            if (_blackoutRoot != null) _blackoutRoot.SetActive(active);
        }

        public void SetScreenTint(Color col, bool visible)
        {
            if (_screenTintOverlay == null) return;
            _screenTintOverlay.gameObject.SetActive(visible);
            if (visible) _screenTintOverlay.color = col;
        }
    }
}
