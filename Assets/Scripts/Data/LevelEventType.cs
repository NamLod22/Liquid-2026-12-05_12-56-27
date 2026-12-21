using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiquidSort.Data
{
    public enum LevelEventType
    {
        None = 0,
        Blackout = 1,
        LabQuake = 2,
        GoldenCatalyst = 3,
        BlindDye = 4,
        Overheat = 5
    }

    public readonly struct LevelEventInfo
    {
        public readonly LevelEventType Type;
        public readonly string Title;
        public readonly int UnlockLevel;
        public readonly float WarningSeconds;
        public readonly float ActiveSeconds;
        public readonly string[] BulletLines;
        public readonly Color AccentColor;

        public LevelEventInfo(
            LevelEventType type,
            string title,
            int unlockLevel,
            float warningSeconds,
            float activeSeconds,
            string[] bulletLines,
            Color accentColor)
        {
            Type = type;
            Title = title;
            UnlockLevel = unlockLevel;
            WarningSeconds = warningSeconds;
            ActiveSeconds = activeSeconds;
            BulletLines = bulletLines;
            AccentColor = accentColor;
        }

        public static readonly LevelEventInfo[] All =
        {
            new LevelEventInfo(
                LevelEventType.Blackout,
                "MẤT ĐIỆN (BLACKOUT)",
                3,
                2.0f,
                5.0f,
                new[]
                {
                    "PHÒNG THÍ NGHIỆM BỊ MẤT ĐIỆN TẠM THỜI.",
                    "CHỈ CÒN VÙNG ĐÈN PIN ĐI THEO NGÓN TAY CỦA BẠN.",
                    "DI CHUYỂN NGÓN TAY ĐỂ SOI MÀU VÀ RÓT NHƯ BÌNH THƯỜNG."
                },
                new Color(0.25f, 0.78f, 1f)),

            new LevelEventInfo(
                LevelEventType.LabQuake,
                "RUNG LẮC (LAB QUAKE)",
                6,
                1.5f,
                1.5f,
                new[]
                {
                    "PHÒNG LAB RUNG CHUYỂN MẠNH TRONG GIÂY LÁT.",
                    "2 ỐNG NGẪU NHIÊN SẼ TỰ ĐỔI VỊ TRÍ CHO NHAU.",
                    "QUAN SÁT KỸ VỊ TRÍ MỚI TRƯỚC KHI CHỌN ỐNG RÓT!"
                },
                new Color(1f, 0.65f, 0.2f)),

            new LevelEventInfo(
                LevelEventType.GoldenCatalyst,
                "XÚC TÁC VÀNG",
                9,
                1.5f,
                6.0f,
                new[]
                {
                    "SỰ KIỆN CÓ LỢI: ÁNH SÁNG VÀNG BAO PHỦ PHÒNG LAB!",
                    "MỖI ỐNG HOÀN THÀNH TRONG LÚC NÀY THƯỞNG +15 GOLD.",
                    "TẬN DỤNG CƠ HỘI ĐỂ KIẾM THÊM VÀNG MUA BOOSTER!"
                },
                new Color(1f, 0.85f, 0.2f)),

            new LevelEventInfo(
                LevelEventType.BlindDye,
                "NHIỄU MÀU (BLIND DYE)",
                12,
                2.0f,
                5.5f,
                new[]
                {
                    "CÁC LỚP DUNG DỊCH PHÍA DƯỚI BỊ HÓA XÁM TẠM THỜI.",
                    "CHỈ LỚP TRÊN CÙNG GIỮ NGUYÊN MÀU SẮC.",
                    "HÃY GHI NHỚ VỊ TRÍ CÁC MÀU ĐỂ TIẾP TỤC RÓT CHUẨN!"
                },
                new Color(0.75f, 0.55f, 1f)),

            new LevelEventInfo(
                LevelEventType.Overheat,
                "QUÁ NHIỆT (OVERHEAT)",
                15,
                2.0f,
                5.0f,
                new[]
                {
                    "NHIỆT ĐỘ TĂNG CAO KHIẾN THỜI GIAN TRÔI NHANH GẤP 1.5 LẦN!",
                    "THANH THỜI GIAN SẼ GIẢM NHANH HƠN BÌNH THƯỜNG.",
                    "DÙNG BOOSTER ĐÓNG BĂNG ĐỂ HÓA GIẢI SỰ KIỆN NÀY NGAY!"
                },
                new Color(1f, 0.32f, 0.36f))
        };

        public static LevelEventInfo GetInfo(LevelEventType type)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Type == type) return All[i];
            }
            return All[0];
        }

        public static LevelEventType GetNewlyIntroducedEvent(int level)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].UnlockLevel == level) return All[i].Type;
            }
            return LevelEventType.None;
        }

        public static List<LevelEventType> GetEventPoolForLevel(int level)
        {
            var pool = new List<LevelEventType>();
            if (level < 3) return pool;

            LevelEventType intro = GetNewlyIntroducedEvent(level);
            if (intro != LevelEventType.None)
            {
                pool.Add(intro);
                return pool;
            }

            var unlocked = new List<LevelEventType>();
            for (int i = 0; i < All.Length; i++)
            {
                if (level >= All[i].UnlockLevel)
                {
                    unlocked.Add(All[i].Type);
                }
            }

            if (unlocked.Count == 0) return pool;

            int desiredCount;
            if (level < 16)
            {
                desiredCount = 1;
            }
            else if (level >= 20 && level % 10 == 0)
            {
                // Milestone levels (20, 30, 40..100) pack the most events (2 -> 4 max)
                if (level == 20) desiredCount = 2;
                else if (level == 30) desiredCount = 3;
                else desiredCount = 4;
            }
            else if (level < 30)
            {
                desiredCount = 2;
            }
            else if (level < 50)
            {
                desiredCount = 3;
            }
            else
            {
                desiredCount = 3;
            }

            desiredCount = Mathf.Min(desiredCount, unlocked.Count);

            // Deterministic shuffle per level
            var rng = new System.Random(level * 4999 + 17);
            for (int i = unlocked.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (unlocked[i], unlocked[j]) = (unlocked[j], unlocked[i]);
            }

            for (int i = 0; i < desiredCount; i++)
            {
                pool.Add(unlocked[i]);
            }
            return pool;
        }
    }
}
