using System.Globalization;

namespace Sudoku.Core.Generation;

/// <summary>Derives stable seeds for date-based ("daily") puzzles.</summary>
public static class DailySeed
{
    /// <summary>
    /// A seed determined only by the date and an optional level salt, so every player gets
    /// the same daily puzzle for the same date and level without a server.
    /// </summary>
    public static ulong ForDate(DateOnly date, int level = 0)
    {
        // FNV-1a 64 over "yyyy-MM-dd:level", followed by a SplitMix64 avalanche step.
        string text = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            + ":"
            + level.ToString(CultureInfo.InvariantCulture);
        ulong hash = 14695981039346656037UL;
        foreach (char ch in text)
        {
            hash ^= ch;
            hash *= 1099511628211UL;
        }

        hash += 0x9E3779B97F4A7C15UL;
        hash = (hash ^ (hash >> 30)) * 0xBF58476D1CE4E5B9UL;
        hash = (hash ^ (hash >> 27)) * 0x94D049BB133111EBUL;
        return hash ^ (hash >> 31);
    }
}
