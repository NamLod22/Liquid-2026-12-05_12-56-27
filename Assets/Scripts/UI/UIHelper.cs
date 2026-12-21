using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Factory helpers for creating cartoon-styled uGUI elements for 1080x1920 portrait mobile.
    /// </summary>
    public static class UIHelper
    {
        private static Font _defaultFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _defaultFont = null;
        }

        public static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                {
                    _defaultFont = Resources.Load<Font>("Fonts/CartoonFont");
                    if (_defaultFont == null)
                    {
                        _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return _defaultFont;
            }
        }

        public static readonly Color GreenTop = Hex("#62EC31");
        public static readonly Color GreenBottom = Hex("#24AD18");
        public static readonly Color GreenBorder = Hex("#196E11");

        public static readonly Color AmberTop = Hex("#FFD43B");
        public static readonly Color AmberBottom = Hex("#E8920C");
        public static readonly Color AmberBorder = Hex("#9E5B00");

        public static readonly Color DarkCardTop = Hex("#1F2554");
        public static readonly Color DarkCardBottom = Hex("#141738");
        public static readonly Color DarkCardBorder = Hex("#3A448A");

        public static readonly Color CyanAccent = Hex("#17D4D1");

        public static GameObject CreatePanel(Transform parent, string name, Color? bgColor = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (bgColor.HasValue)
            {
                var img = go.AddComponent<Image>();
                img.color = bgColor.Value;
            }
            return go;
        }

        public static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image CreateRoundedBox(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color top, Color bottom, Color border, int radius = 20, bool glossy = false)
        {
            var rt = CreateRect(parent, name, anchorMin, anchorMax, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ProceduralSpriteFactory.GetRoundedPanelSprite(128, 64, radius, top, bottom, border, glossy);
            img.type = Image.Type.Sliced;
            return img;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, bool thickOutline = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var txt = go.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -3f);

            if (thickOutline)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.05f, 0.06f, 0.14f, 0.95f);
                outline.effectDistance = new Vector2(3f, -3f);
            }

            return txt;
        }

        public static Button CreateGlossyButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, UnityAction onClick, int fontSize = 34, bool green = true)
        {
            Color top = green ? GreenTop : DarkCardTop;
            Color bot = green ? GreenBottom : DarkCardBottom;
            Color bdr = green ? GreenBorder : DarkCardBorder;

            var img = CreateRoundedBox(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, top, bot, bdr, 24, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;

            var txt = CreateText(img.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    onClick.Invoke();
                });
            }
            return btn;
        }

        public static Button CreateGearButton(Transform parent, Vector2 anchor, Vector2 anchoredPos, UnityAction onClick)
        {
            var rt = CreateRect(parent, "SettingsButton", anchor, anchor, anchoredPos, new Vector2(94f, 94f));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = ProceduralSpriteFactory.GetRoundedPanelSprite(96, 96, 24, GreenTop, GreenBottom, GreenBorder, true);
            bg.type = Image.Type.Sliced;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            var iconRt = CreateRect(rt, "GearIcon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = ProceduralSpriteFactory.GetGearSprite();
            iconImg.raycastTarget = false;

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    onClick.Invoke();
                });
            }
            return btn;
        }

        public static (GameObject root, Text amountText) CreateGoldPill(Transform parent, Vector2 anchor, Vector2 anchoredPos)
        {
            var pill = CreateRoundedBox(parent, "GoldPill", anchor, anchor, anchoredPos, new Vector2(210f, 70f),
                DarkCardTop, DarkCardBottom, AmberBorder, 24, false);

            var coinRt = CreateRect(pill.transform, "CoinIcon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(46f, 46f));
            var coinImg = coinRt.gameObject.AddComponent<Image>();
            coinImg.sprite = ProceduralSpriteFactory.GetCoinSprite();
            coinImg.raycastTarget = false;

            var txtRt = CreateRect(pill.transform, "GoldTxt", new Vector2(0.62f, 0.5f), new Vector2(0.62f, 0.5f), Vector2.zero, new Vector2(130f, 52f));
            var txt = CreateText(txtRt, "Txt", "100", 30, AmberTop, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            return (pill.gameObject, txt);
        }

        public static Slider CreateSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, float initialValue, UnityAction<float> onChanged)
        {
            var rt = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size);
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialValue;

            var bg = CreateRoundedBox(rt, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Hex("#111432"), Hex("#111432"), DarkCardBorder, 10, false);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var fillArea = CreateRect(rt, "Fill Area", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);

            var fillImg = CreateRoundedBox(fillArea, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, GreenTop, GreenBottom, Color.clear, 8, true);
            slider.fillRect = fillImg.rectTransform;

            var handleArea = CreateRect(rt, "Handle Slide Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);

            var handleRt = CreateRect(handleArea, "Handle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            var handleImg = handleRt.gameObject.AddComponent<Image>();
            handleImg.sprite = ProceduralSpriteFactory.GetCircleSprite();
            handleImg.color = Color.white;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;

            if (onChanged != null)
            {
                slider.onValueChanged.AddListener(onChanged);
            }
            return slider;
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }
    }
}
