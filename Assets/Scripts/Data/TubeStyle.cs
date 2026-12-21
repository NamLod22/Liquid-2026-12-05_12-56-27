using System;
using UnityEngine;

namespace LiquidSort.Data
{
    /// <summary>
    /// Supported glass container styles that the player can select.
    /// </summary>
    public enum TubeStyleType
    {
        Beaker = 0,
        TestTube = 1,
        ErlenmeyerFlask = 2,
        RoundFlask = 3
    }

    /// <summary>
    /// Layout and metadata for each glass container style.
    /// Normalized coordinates are relative to the 256x384 procedural sprite (pivot center).
    /// </summary>
    public readonly struct TubeStyleInfo
    {
        public readonly TubeStyleType Type;
        public readonly string DisplayName;
        public readonly string Subtitle;
        public readonly float LiquidBottomNorm;
        public readonly float LiquidTopNorm;
        public readonly float PourLipOffsetX;
        public readonly float PourLipOffsetY;

        public TubeStyleInfo(
            TubeStyleType type,
            string displayName,
            string subtitle,
            float liquidBottomNorm,
            float liquidTopNorm,
            float pourLipOffsetX,
            float pourLipOffsetY)
        {
            Type = type;
            DisplayName = displayName;
            Subtitle = subtitle;
            LiquidBottomNorm = liquidBottomNorm;
            LiquidTopNorm = liquidTopNorm;
            PourLipOffsetX = pourLipOffsetX;
            PourLipOffsetY = pourLipOffsetY;
        }

        public static readonly TubeStyleInfo[] All =
        {
            new TubeStyleInfo(
                TubeStyleType.Beaker,
                "Cốc thí nghiệm",
                "Beaker cổ điển",
                -0.42f,
                0.34f,
                0.33f,
                0.43f),
            new TubeStyleInfo(
                TubeStyleType.TestTube,
                "Ống nghiệm",
                "Thon dài phòng lab",
                -0.43f,
                0.35f,
                0.24f,
                0.43f),
            new TubeStyleInfo(
                TubeStyleType.ErlenmeyerFlask,
                "Bình tam giác",
                "Erlenmeyer Flask",
                -0.42f,
                0.28f,
                0.15f,
                0.43f),
            new TubeStyleInfo(
                TubeStyleType.RoundFlask,
                "Bình cầu",
                "Round-Bottom Flask",
                -0.42f,
                0.24f,
                0.15f,
                0.43f)
        };

        public static TubeStyleInfo GetInfo(TubeStyleType type)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Type == type)
                {
                    return All[i];
                }
            }
            return All[0];
        }
    }
}
