using UnityEngine;

namespace LiquidSort.Data
{
    /// <summary>
    /// High-contrast liquid color palette matching the dark lab aesthetic.
    /// </summary>
    public static class LiquidColorPalette
    {
        public static readonly Color[] Colors =
        {
            Hex("#17D4D1"), // 0: Cyan
            Hex("#C8C9CC"), // 1: Silver Gray
            Hex("#2CE83E"), // 2: Neon Green
            Hex("#EE1E9D"), // 3: Magenta
            Hex("#FF8C1A"), // 4: Orange
            Hex("#2B59FF"), // 5: Royal Blue
            Hex("#9B2BFF"), // 6: Purple
            Hex("#FFD426"), // 7: Yellow
            Hex("#F23847"), // 8: Red
            Hex("#00A88F")  // 9: Teal
        };

        public static readonly string[] ColorNames =
        {
            "Cyan", "Silver", "Green", "Magenta", "Orange",
            "Blue", "Purple", "Yellow", "Red", "Teal"
        };

        public static int Count => Colors.Length;

        public static Color GetColor(int colorId)
        {
            if (colorId < 0 || colorId >= Colors.Length)
            {
                return Color.white;
            }
            return Colors[colorId];
        }

        public static Color GetMeniscusHighlight(int colorId)
        {
            Color baseCol = GetColor(colorId);
            return Color.Lerp(baseCol, Color.white, 0.35f);
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                return color;
            }
            return Color.white;
        }
    }
}
