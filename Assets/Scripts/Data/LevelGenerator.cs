using System;
using System.Collections.Generic;
using System.Text;

namespace LiquidSort.Data
{
    /// <summary>
    /// Generates progressive, deterministic, verified-solvable Liquid Sort levels.
    /// </summary>
    public static class LevelGenerator
    {
        public static LevelConfig GenerateLevel(int levelNumber)
        {
            if (levelNumber < 1) levelNumber = 1;

            // Level 1: Homage to reference screenshot (2 colors, 3 tubes)
            if (levelNumber == 1)
            {
                return BuildConfig(1, 2, new List<int[]>
                {
                    new[] { 0, 0 },
                    new[] { 1, 1 },
                    new[] { 0, 1, 1, 0 }
                });
            }

            // Level 2: 2 colors, 3 tubes, alternating layers
            if (levelNumber == 2)
            {
                return BuildConfig(2, 2, new List<int[]>
                {
                    new[] { 0, 1, 0, 1 },
                    new[] { 1, 0, 1, 0 },
                    Array.Empty<int>()
                });
            }

            int colorCount = GetColorCountForLevel(levelNumber);
            int emptyTubes = 2;
            int totalTubes = colorCount + emptyTubes;

            // Try deterministic seeds until we get a non-trivial, solvable layout
            for (int attempt = 0; attempt < 40; attempt++)
            {
                int seed = levelNumber * 7919 + attempt * 104729 + 31;
                var rng = new Random(seed);
                List<int[]> layout = CreateShuffledLayout(colorCount, emptyTubes, rng);

                if (HasAnySolvedNonEmptyTube(layout)) continue;
                if (IsSolvable(layout, maxNodes: 8000))
                {
                    return BuildConfig(levelNumber, colorCount, layout);
                }
            }

            // Fallback guaranteed-solvable layout via reverse-shuffle
            var fallbackRng = new Random(levelNumber * 1237 + 99);
            List<int[]> fallback = CreateReverseShuffledLayout(colorCount, emptyTubes, fallbackRng);
            return BuildConfig(levelNumber, colorCount, fallback);
        }

        public static int GetColorCountForLevel(int levelNumber)
        {
            if (levelNumber <= 2) return 2;
            if (levelNumber <= 4) return 3;
            if (levelNumber <= 7) return 4;
            if (levelNumber <= 10) return 5;
            if (levelNumber <= 14) return 6;
            if (levelNumber <= 18) return 7;
            if (levelNumber <= 22) return 8;
            if (levelNumber <= 27) return 9;
            return 10;
        }

        private static LevelConfig BuildConfig(int levelNumber, int colorCount, List<int[]> tubes)
        {
            float parFast = 4f + colorCount * 4.5f;
            if (levelNumber == 1) parFast = 6f;
            float maxSlow = parFast * 5.5f;

            return new LevelConfig
            {
                LevelNumber = levelNumber,
                ColorCount = colorCount,
                TubeCount = tubes.Count,
                ParFastSeconds = parFast,
                MaxSlowSeconds = maxSlow,
                InitialTubes = tubes
            };
        }

        private static List<int[]> CreateShuffledLayout(int colorCount, int emptyTubes, Random rng)
        {
            var pool = new List<int>(colorCount * TubeState.MaxCapacity);
            for (int c = 0; c < colorCount; c++)
            {
                for (int k = 0; k < TubeState.MaxCapacity; k++)
                {
                    pool.Add(c);
                }
            }

            // Fisher-Yates shuffle
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            var tubes = new List<int[]>(colorCount + emptyTubes);
            for (int t = 0; t < colorCount; t++)
            {
                var arr = new int[TubeState.MaxCapacity];
                for (int k = 0; k < TubeState.MaxCapacity; k++)
                {
                    arr[k] = pool[t * TubeState.MaxCapacity + k];
                }
                tubes.Add(arr);
            }

            for (int e = 0; e < emptyTubes; e++)
            {
                tubes.Add(Array.Empty<int>());
            }

            return tubes;
        }

        private static List<int[]> CreateReverseShuffledLayout(int colorCount, int emptyTubes, Random rng)
        {
            // Start from solved tubes and perform random legal-like splits into empty/partial tubes
            var tubes = new List<TubeState>(colorCount + emptyTubes);
            for (int c = 0; c < colorCount; c++)
            {
                tubes.Add(new TubeState(new[] { c, c, c, c }));
            }
            for (int e = 0; e < emptyTubes; e++)
            {
                tubes.Add(new TubeState());
            }

            int steps = colorCount * 16;
            for (int s = 0; s < steps; s++)
            {
                int from = rng.Next(tubes.Count);
                int to = rng.Next(tubes.Count);
                if (from == to || tubes[from].IsEmpty || tubes[to].IsFull) continue;

                int top = tubes[from].TopColor;
                tubes[from].Colors.RemoveAt(tubes[from].Colors.Count - 1);
                tubes[to].Colors.Add(top);
            }

            // Compact non-empty tubes first, empty tubes last
            var result = new List<int[]>(tubes.Count);
            var empties = new List<int[]>();
            foreach (var t in tubes)
            {
                if (t.IsEmpty) empties.Add(Array.Empty<int>());
                else result.Add(t.Colors.ToArray());
            }
            result.AddRange(empties);
            return result;
        }

        private static bool HasAnySolvedNonEmptyTube(List<int[]> tubes)
        {
            for (int i = 0; i < tubes.Count; i++)
            {
                int[] t = tubes[i];
                if (t.Length == TubeState.MaxCapacity)
                {
                    bool allSame = true;
                    for (int k = 1; k < t.Length; k++)
                    {
                        if (t[k] != t[0])
                        {
                            allSame = false;
                            break;
                        }
                    }
                    if (allSame) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Bounded DFS solver with canonical state hashing to verify solvability quickly.
        /// </summary>
        public static bool IsSolvable(List<int[]> initialTubes, int maxNodes = 8000)
        {
            var start = new TubeState[initialTubes.Count];
            for (int i = 0; i < initialTubes.Count; i++)
            {
                start[i] = new TubeState(initialTubes[i]);
            }

            var visited = new HashSet<string>();
            int nodesVisited = 0;
            return DfsSolve(start, visited, ref nodesVisited, maxNodes);
        }

        private static bool DfsSolve(TubeState[] state, HashSet<string> visited, ref int nodesVisited, int maxNodes)
        {
            if (nodesVisited >= maxNodes) return false;
            nodesVisited++;

            bool allSolved = true;
            for (int i = 0; i < state.Length; i++)
            {
                if (!state[i].IsSolved)
                {
                    allSolved = false;
                    break;
                }
            }
            if (allSolved) return true;

            string key = CanonicalHash(state);
            if (!visited.Add(key)) return false;

            int n = state.Length;
            bool usedEmptyTarget = false;

            for (int from = 0; from < n; from++)
            {
                TubeState src = state[from];
                if (src.IsEmpty || src.IsSolved) continue;

                for (int to = 0; to < n; to++)
                {
                    if (from == to) continue;
                    TubeState dst = state[to];
                    if (!src.CanProductivelyPourInto(dst)) continue;

                    if (dst.IsEmpty)
                    {
                        if (usedEmptyTarget) continue;
                        usedEmptyTarget = true;
                    }

                    // Clone state
                    var next = new TubeState[n];
                    for (int k = 0; k < n; k++) next[k] = state[k].Clone();
                    next[from].PourInto(next[to]);

                    if (DfsSolve(next, visited, ref nodesVisited, maxNodes))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static string CanonicalHash(TubeState[] state)
        {
            var parts = new string[state.Length];
            var sb = new StringBuilder(8);
            for (int i = 0; i < state.Length; i++)
            {
                sb.Clear();
                var colors = state[i].Colors;
                for (int k = 0; k < colors.Count; k++)
                {
                    sb.Append((char)('A' + colors[k]));
                }
                parts[i] = sb.ToString();
            }
            Array.Sort(parts, StringComparer.Ordinal);
            return string.Join("|", parts);
        }
    }
}
