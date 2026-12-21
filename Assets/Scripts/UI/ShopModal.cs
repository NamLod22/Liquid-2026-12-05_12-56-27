using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LiquidSort.Core;
using LiquidSort.Data;
using LiquidSort.Visuals;

namespace LiquidSort.UI
{
    /// <summary>
    /// Portrait Shop Modal where players spend Gold earned from high scores to stock up on the 3 Boosters.
    /// </summary>
    public class ShopModal : MonoBehaviour
    {
        private Text _goldText;
        private readonly List<(BoosterType type, Text ownedText, Button buyBtn, Text buyBtnText)> _rows = new List<(BoosterType, Text, Button, Text)>();

        public void Build(Transform canvasRoot)
        {
            var rt = gameObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.08f, 0.82f);

            var card = UIHelper.CreateRoundedBox(transform, "ShopCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(920f, 1140f), UIHelper.DarkCardTop, UIHelper.DarkCardBottom, UIHelper.DarkCardBorder, 32, false);

            var titleRt = UIHelper.CreateRect(card.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(700f, 80f));
            UIHelper.CreateText(titleRt, "Txt", "CỬA HÀNG BOOSTER", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);

            var (_, goldTxt) = UIHelper.CreateGoldPill(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -158f));
            _goldText = goldTxt;

            BoosterInfo[] all = BoosterInfo.All;
            for (int i = 0; i < all.Length; i++)
            {
                BoosterInfo info = all[i];
                float y = 215f - i * 245f;

                var row = UIHelper.CreateRoundedBox(card.transform, $"Row_{info.Type}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(820f, 215f), UIHelper.Hex("#1A204C"), UIHelper.Hex("#121536"), UIHelper.DarkCardBorder, 24, false);

                var iconBox = UIHelper.CreateRoundedBox(row.transform, "IconBg", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(85f, 0f), new Vector2(124f, 124f), UIHelper.AmberTop, UIHelper.AmberBottom, UIHelper.AmberBorder, 22, true);
                var iconRt = UIHelper.CreateRect(iconBox.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = ProceduralSpriteFactory.GetBoosterIconSprite(info.Type);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var nameRt = UIHelper.CreateRect(row.transform, "Name", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(365f, -45f), new Vector2(400f, 52f));
                UIHelper.CreateText(nameRt, "Txt", info.DisplayName, 30, UIHelper.AmberTop, TextAnchor.MiddleLeft, FontStyle.Bold, true);

                var descRt = UIHelper.CreateRect(row.transform, "Desc", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(365f, -8f), new Vector2(400f, 92f));
                UIHelper.CreateText(descRt, "Txt", info.Description, 21, new Color(0.82f, 0.86f, 0.96f), TextAnchor.MiddleLeft, FontStyle.Normal);

                var ownedRt = UIHelper.CreateRect(row.transform, "Owned", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(365f, 34f), new Vector2(400f, 38f));
                var ownedTxt = UIHelper.CreateText(ownedRt, "Txt", "Đang có: 1", 22, UIHelper.CyanAccent, TextAnchor.MiddleLeft, FontStyle.Bold, true);

                BoosterType captured = info.Type;
                var buyBtn = UIHelper.CreateGlossyButton(row.transform, "BuyBtn", $"{info.CostGold} G", new Vector2(275f, 0f), new Vector2(210f, 92f), () =>
                {
                    if (GameManager.Instance != null && GameManager.Instance.TryBuyBoosterToInventory(captured))
                    {
                        Refresh();
                    }
                }, 30, true);

                _rows.Add((info.Type, ownedTxt, buyBtn, buyBtn.GetComponentInChildren<Text>()));
            }

            UIHelper.CreateGlossyButton(card.transform, "CloseBtn", "ĐÓNG", new Vector2(0f, -475f), new Vector2(320f, 92f), () =>
            {
                UIManager.Instance?.CloseShop();
            }, 34, false);

            Refresh();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Refresh()
        {
            if (_goldText != null) _goldText.text = SaveSystem.Gold.ToString();

            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                int owned = SaveSystem.GetBoosterCount(r.type);
                BoosterInfo info = BoosterInfo.GetInfo(r.type);
                r.ownedText.text = $"Đang có: {owned}";
                r.buyBtnText.text = $"MUA {info.CostGold}G";
                r.buyBtn.interactable = SaveSystem.Gold >= info.CostGold;
            }
        }
    }
}
