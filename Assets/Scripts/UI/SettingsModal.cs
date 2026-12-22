using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait Settings modal: pauses timer, controls SFX/Music volume & mute,
    /// switches container styles, and offers Restart/Menu/Resume.
    /// </summary>
    public class SettingsModal : MonoBehaviour
    {
        private Slider _sfxSlider;
        private Slider _musicSlider;
        private Text _sfxMuteText;
        private Text _musicMuteText;
        private readonly List<Image> _styleBtns = new List<Image>();
        private GameObject _restartBtnObj;
        private GameObject _menuBtnObj;
        private GameObject _adminCodePanel;
        private InputField _adminCodeInput;
        private GameObject _adminControlsRow;
        private int _titleTapCount;
        private float _lastTitleTapTime;

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.80f);

            var card = UIHelper.CreateRoundedBox(transform, "ModalCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900f, 1080f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.DarkCardBorder, 32, false);

            var titleRt = UIHelper.CreateRect(card.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(600f, 76f));
            UIHelper.CreateText(titleRt, "Txt", "CÀI ĐẶT", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            var titleBtn = titleRt.gameObject.AddComponent<Button>();
            titleBtn.transition = Selectable.Transition.None;
            titleBtn.onClick.AddListener(OnTitleTapped);

            // SFX Row
            var sfxLblRt = UIHelper.CreateRect(card.transform, "SfxLbl", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(165f, -195f), new Vector2(220f, 54f));
            UIHelper.CreateText(sfxLblRt, "Txt", "Âm thanh", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);

            _sfxSlider = UIHelper.CreateSlider(card.transform, "SfxSlider", new Vector2(30f, 295f), new Vector2(340f, 46f), SaveSystem.SfxVolume, val =>
            {
                SaveSystem.SfxVolume = val;
                AudioManager.Instance?.ApplyVolumes();
            });

            var sfxMuteBtn = UIHelper.CreateGlossyButton(card.transform, "SfxMuteBtn", "BẬT", new Vector2(315f, 295f), new Vector2(140f, 64f), () =>
            {
                SaveSystem.SfxMuted = !SaveSystem.SfxMuted;
                AudioManager.Instance?.ApplyVolumes();
                RefreshControls();
            }, 26, true);
            _sfxMuteText = sfxMuteBtn.GetComponentInChildren<Text>();

            // Music Row
            var musLblRt = UIHelper.CreateRect(card.transform, "MusLbl", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(165f, -295f), new Vector2(220f, 54f));
            UIHelper.CreateText(musLblRt, "Txt", "Nhạc nền", 30, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);

            _musicSlider = UIHelper.CreateSlider(card.transform, "MusicSlider", new Vector2(30f, 195f), new Vector2(340f, 46f), SaveSystem.MusicVolume, val =>
            {
                SaveSystem.MusicVolume = val;
                AudioManager.Instance?.ApplyVolumes();
            });

            var musMuteBtn = UIHelper.CreateGlossyButton(card.transform, "MusMuteBtn", "BẬT", new Vector2(315f, 195f), new Vector2(140f, 64f), () =>
            {
                SaveSystem.MusicMuted = !SaveSystem.MusicMuted;
                AudioManager.Instance?.ApplyVolumes();
                RefreshControls();
            }, 26, true);
            _musicMuteText = musMuteBtn.GetComponentInChildren<Text>();

            // Tube style quick switcher
            var tubeLblRt = UIHelper.CreateRect(card.transform, "TubeLbl", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(680f, 50f));
            UIHelper.CreateText(tubeLblRt, "Txt", "Kiểu ống chứa dung dịch", 30, new Color(0.8f, 0.88f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold, true);

            TubeStyleInfo[] styles = TubeStyleInfo.All;
            float spacing = 195f;
            float startX = -spacing * 1.5f;
            for (int i = 0; i < styles.Length; i++)
            {
                TubeStyleInfo info = styles[i];
                var box = UIHelper.CreateRoundedBox(card.transform, $"Style_{info.Type}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * spacing, -35f), new Vector2(170f, 185f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.DarkCardBorder, 20, false);
                _styleBtns.Add(box);

                var btn = box.gameObject.AddComponent<Button>();
                btn.targetGraphic = box;
                TubeStyleType captured = info.Type;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlaySelect();
                    GameManager.Instance?.SelectTubeStyle(captured);
                    RefreshControls();
                });

                var iconRt = UIHelper.CreateRect(box.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(105f, 148f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = ProceduralSpriteFactory.GetTubeVisuals(info.Type).Preview;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            // Action buttons
            var restartBtn = UIHelper.CreateGlossyButton(card.transform, "RestartBtn", "CHƠI LẠI", new Vector2(-200f, -205f), new Vector2(300f, 84f), () =>
            {
                UIManager.Instance?.CloseSettings(resumeGameplay: false);
                GameManager.Instance?.RestartCurrentLevel();
            }, 30, false);
            _restartBtnObj = restartBtn.gameObject;

            var menuBtn = UIHelper.CreateGlossyButton(card.transform, "MenuBtn", "MAIN MENU", new Vector2(200f, -205f), new Vector2(300f, 84f), () =>
            {
                UIManager.Instance?.CloseSettings(resumeGameplay: false);
                GameManager.Instance?.ShowMainMenu();
            }, 30, false);
            _menuBtnObj = menuBtn.gameObject;

            // Admin Controls Row (visible only when Admin Mode is active)
            var adminRowRt = UIHelper.CreateRect(card.transform, "AdminControlsRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -315f), new Vector2(820f, 84f));
            _adminControlsRow = adminRowRt.gameObject;

            UIHelper.CreateGlossyButton(_adminControlsRow.transform, "AddGoldBtn", "+1000 GOLD", new Vector2(-260f, 0f), new Vector2(240f, 72f), () =>
            {
                GameManager.Instance?.AddGold(1000);
                AudioManager.Instance?.PlayGoldEarned();
            }, 22, false);

            UIHelper.CreateGlossyButton(_adminControlsRow.transform, "ResetGuideBtn", "RESET HD EVENT", new Vector2(0f, 0f), new Vector2(250f, 72f), () =>
            {
                SaveSystem.ResetAllEventGuides();
                AudioManager.Instance?.PlayClick();
            }, 20, false);

            UIHelper.CreateGlossyButton(_adminControlsRow.transform, "DisableAdminBtn", "TẮT ADMIN", new Vector2(260f, 0f), new Vector2(230f, 72f), () =>
            {
                GameManager.Instance?.DisableAdminMode();
                RefreshControls();
            }, 22, false);

            UIHelper.CreateGlossyButton(card.transform, "ResumeBtn", "TIẾP TỤC", new Vector2(0f, -430f), new Vector2(400f, 94f), () =>
            {
                UIManager.Instance?.CloseSettings(resumeGameplay: true);
            }, 36, true);

            BuildAdminCodeOverlay(card.transform);
            RefreshControls();
        }

        private void BuildAdminCodeOverlay(Transform cardParent)
        {
            var panel = UIHelper.CreateRoundedBox(cardParent, "AdminCodeOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 360f), UIHelper.Hex("#14193B"), UIHelper.Hex("#0D1028"), UIHelper.AmberTop, 28, false);
            _adminCodePanel = panel.gameObject;

            var lblRt = UIHelper.CreateRect(panel.transform, "Lbl", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(580f, 54f));
            UIHelper.CreateText(lblRt, "Txt", "NHẬP MÃ ADMIN", 34, UIHelper.AmberTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var inputBg = UIHelper.CreateRoundedBox(panel.transform, "InputBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(480f, 82f), UIHelper.Hex("#0B0E24"), UIHelper.Hex("#0B0E24"), UIHelper.DarkCardBorder, 18, false);
            _adminCodeInput = inputBg.gameObject.AddComponent<InputField>();
            _adminCodeInput.contentType = InputField.ContentType.Pin;
            _adminCodeInput.characterLimit = 12;

            var inputText = UIHelper.CreateText(inputBg.transform, "Text", "", 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            inputText.supportRichText = false;
            _adminCodeInput.textComponent = inputText;

            var placeholder = UIHelper.CreateText(inputBg.transform, "Placeholder", "••••••", 32, new Color(0.5f, 0.55f, 0.7f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Normal, false);
            _adminCodeInput.placeholder = placeholder;

            UIHelper.CreateGlossyButton(panel.transform, "CancelAdminBtn", "HỦY", new Vector2(-145f, -105f), new Vector2(220f, 76f), () =>
            {
                _adminCodePanel.SetActive(false);
            }, 28, false);

            UIHelper.CreateGlossyButton(panel.transform, "UnlockAdminBtn", "MỞ KHÓA", new Vector2(145f, -105f), new Vector2(240f, 76f), () =>
            {
                if (GameManager.Instance != null && GameManager.Instance.TryUnlockAdmin(_adminCodeInput.text))
                {
                    _adminCodePanel.SetActive(false);
                    RefreshControls();
                }
            }, 28, true);

            _adminCodePanel.SetActive(false);
        }

        private void OnTitleTapped()
        {
            if (Time.unscaledTime - _lastTitleTapTime > 2.5f)
            {
                _titleTapCount = 0;
            }
            _lastTitleTapTime = Time.unscaledTime;
            _titleTapCount++;

            if (_titleTapCount >= 5)
            {
                _titleTapCount = 0;
                if (_adminCodePanel != null)
                {
                    _adminCodeInput.text = string.Empty;
                    _adminCodePanel.SetActive(true);
                    _adminCodeInput.ActivateInputField();
                }
            }
        }

        public void Open(bool inGameplay)
        {
            gameObject.SetActive(true);
            if (_restartBtnObj != null) _restartBtnObj.SetActive(inGameplay);
            if (_menuBtnObj != null) _menuBtnObj.SetActive(inGameplay);
            RefreshControls();
        }

        public void RefreshControls()
        {
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(SaveSystem.SfxVolume);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(SaveSystem.MusicVolume);
            if (_sfxMuteText != null) _sfxMuteText.text = SaveSystem.SfxMuted ? "TẮT" : "BẬT";
            if (_musicMuteText != null) _musicMuteText.text = SaveSystem.MusicMuted ? "TẮT" : "BẬT";

            TubeStyleType active = GameManager.Instance != null ? GameManager.Instance.SelectedTubeStyle : SaveSystem.SelectedTubeStyle;
            TubeStyleInfo[] styles = TubeStyleInfo.All;
            for (int i = 0; i < styles.Length && i < _styleBtns.Count; i++)
            {
                bool isSel = styles[i].Type == active;
                _styleBtns[i].color = isSel ? new Color(0.55f, 1.35f, 0.85f, 1f) : new Color(0.8f, 0.8f, 0.9f, 1f);
            }

            if (_adminControlsRow != null)
            {
                _adminControlsRow.SetActive(SaveSystem.IsAdminMode);
            }
        }
    }
}
