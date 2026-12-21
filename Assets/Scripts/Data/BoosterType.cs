namespace LiquidSort.Data
{
    public enum BoosterType
    {
        ExtraTube = 0,
        FreezeTime = 1,
        Hint = 2
    }

    public readonly struct BoosterInfo
    {
        public readonly BoosterType Type;
        public readonly string DisplayName;
        public readonly string ShortLabel;
        public readonly int CostGold;
        public readonly string Description;

        public BoosterInfo(BoosterType type, string displayName, string shortLabel, int costGold, string description)
        {
            Type = type;
            DisplayName = displayName;
            ShortLabel = shortLabel;
            CostGold = costGold;
            Description = description;
        }

        public static readonly BoosterInfo[] All =
        {
            new BoosterInfo(
                BoosterType.ExtraTube,
                "Thêm Ống Trống",
                "+1 Ống",
                100,
                "Thêm ngay 1 ống rỗng vào màn chơi hiện tại để dễ xoay sở."),
            new BoosterInfo(
                BoosterType.FreezeTime,
                "Đóng Băng Thời Gian",
                "Đóng Băng",
                60,
                "Đóng băng đồng hồ đếm ngược 15 giây và hóa giải Quá Nhiệt."),
            new BoosterInfo(
                BoosterType.Hint,
                "Gợi Ý Nước Đi",
                "Gợi Ý",
                50,
                "Tự động tìm và rót một nước đi hợp lý hướng tới lời giải.")
        };

        public static BoosterInfo GetInfo(BoosterType type)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Type == type) return All[i];
            }
            return All[0];
        }
    }
}
