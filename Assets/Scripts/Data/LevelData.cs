using System;
using System.Collections.Generic;

namespace LiquidSort.Data
{
    /// <summary>
    /// Represents a single liquid container's state (bottom-to-top color list, capacity 4).
    /// </summary>
    [Serializable]
    public class TubeState
    {
        public const int MaxCapacity = 4;

        public List<int> Colors = new List<int>(MaxCapacity);

        public TubeState() { }

        public TubeState(IEnumerable<int> initialColors)
        {
            if (initialColors != null)
            {
                foreach (int c in initialColors)
                {
                    if (Colors.Count < MaxCapacity)
                    {
                        Colors.Add(c);
                    }
                }
            }
        }

        public int Count => Colors.Count;
        public bool IsEmpty => Colors.Count == 0;
        public bool IsFull => Colors.Count >= MaxCapacity;
        public int FreeSpace => MaxCapacity - Colors.Count;

        public int TopColor => Colors.Count > 0 ? Colors[Colors.Count - 1] : -1;

        public int TopColorCount
        {
            get
            {
                if (Colors.Count == 0) return 0;
                int top = Colors[Colors.Count - 1];
                int count = 0;
                for (int i = Colors.Count - 1; i >= 0; i--)
                {
                    if (Colors[i] == top) count++;
                    else break;
                }
                return count;
            }
        }

        public bool IsUniform
        {
            get
            {
                if (Colors.Count == 0) return true;
                int first = Colors[0];
                for (int i = 1; i < Colors.Count; i++)
                {
                    if (Colors[i] != first) return false;
                }
                return true;
            }
        }

        /// <summary>
        /// A tube is solved if it is completely empty or completely full with one uniform color.
        /// </summary>
        public bool IsSolved => IsEmpty || (IsFull && IsUniform);

        public bool CanPourInto(TubeState target)
        {
            if (target == null || ReferenceEquals(this, target)) return false;
            if (IsEmpty || target.IsFull) return false;
            if (target.IsEmpty)
            {
                return true;
            }
            return TopColor == target.TopColor;
        }

        /// <summary>
        /// Used by solver, Hint booster, and deadlock detection to avoid pointless uniform-to-empty moves.
        /// </summary>
        public bool CanProductivelyPourInto(TubeState target)
        {
            if (!CanPourInto(target)) return false;
            if (target.IsEmpty && IsUniform) return false;
            return true;
        }

        public int PourInto(TubeState target)
        {
            if (!CanPourInto(target)) return 0;
            int color = TopColor;
            int amount = Math.Min(TopColorCount, target.FreeSpace);
            for (int i = 0; i < amount; i++)
            {
                Colors.RemoveAt(Colors.Count - 1);
                target.Colors.Add(color);
            }
            return amount;
        }

        public TubeState Clone()
        {
            return new TubeState(Colors);
        }
    }

    public readonly struct MoveRecord
    {
        public readonly int FromIndex;
        public readonly int ToIndex;
        public readonly int ColorId;
        public readonly int Amount;

        public MoveRecord(int fromIndex, int toIndex, int colorId, int amount)
        {
            FromIndex = fromIndex;
            ToIndex = toIndex;
            ColorId = colorId;
            Amount = amount;
        }
    }

    [Serializable]
    public class LevelConfig
    {
        public int LevelNumber;
        public int ColorCount;
        public int TubeCount;
        public float ParFastSeconds;
        public float MaxSlowSeconds;
        public List<int[]> InitialTubes = new List<int[]>();
    }
}
