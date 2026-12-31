using System.Text.Json.Serialization;
using Sudoku.Core.Generation;
using Sudoku.Core.Play;

namespace Sudoku.Core.Persistence;

/// <summary>One completed daily puzzle, identified by its puzzle date and difficulty.</summary>
public sealed record DailyCompletion(DateOnly Date, Difficulty Difficulty);

/// <summary>
/// Persistent player statistics: games started/solved, solves per difficulty level,
/// unique daily completions, and current/longest daily streaks. A daily streak counts
/// consecutive calendar dates with at least one completed daily puzzle; today counts as
/// still open when yesterday was completed.
/// </summary>
public sealed class PlayerStatistics
{
    public const int LevelCount = 9;

    public int GamesStarted { get; set; }

    public int GamesSolved { get; set; }

    /// <summary>Solved-game counts indexed by <c>(int)Difficulty</c>.</summary>
    public int[] SolvedByDifficulty { get; set; } = new int[LevelCount];

    public List<DailyCompletion> DailyCompletions { get; set; } = [];

    public int CurrentDailyStreak { get; set; }

    public int LongestDailyStreak { get; set; }

    public DateOnly? LastDailyCompletionDate { get; set; }

    /// <summary>Number of distinct date + difficulty daily puzzles completed.</summary>
    [JsonIgnore]
    public int DailySolvedCount => DailyCompletions?.Count ?? 0;

    public int SolvedCount(Difficulty difficulty)
    {
        int index = (int)difficulty;
        if (!Enum.IsDefined(difficulty) || SolvedByDifficulty is null || index >= SolvedByDifficulty.Length)
        {
            return 0;
        }

        return SolvedByDifficulty[index];
    }

    public bool HasCompletedDaily(DateOnly date, Difficulty difficulty) =>
        DailyCompletions?.Any(completion => completion.Date == date && completion.Difficulty == difficulty) ?? false;

    public void RecordGameStarted()
    {
        EnsureShape();
        GamesStarted++;
    }

    /// <summary>
    /// Records a solved game. Daily completions are unique per puzzle date and level;
    /// returns true when this solve added a new daily completion.
    /// </summary>
    public bool RecordGameSolved(GameMetadata? metadata, DateOnly today)
    {
        EnsureShape();
        GamesSolved++;

        bool newDaily = false;
        if (metadata is not null)
        {
            bool validDifficulty = Enum.IsDefined(metadata.Difficulty);
            if (metadata.Source != PuzzleSource.Manual && validDifficulty)
            {
                SolvedByDifficulty[(int)metadata.Difficulty]++;
            }

            if (metadata.Source == PuzzleSource.Daily
                && validDifficulty
                && metadata.DailyDate is DateOnly date)
            {
                var completion = new DailyCompletion(date, metadata.Difficulty);
                if (!DailyCompletions.Any(existing =>
                        existing.Date == date && existing.Difficulty == metadata.Difficulty))
                {
                    DailyCompletions.Add(completion);
                    DailyCompletions.Sort(CompareCompletions);
                    newDaily = true;
                }
            }
        }

        if (metadata?.Source == PuzzleSource.Daily)
        {
            RefreshStreaks(today);
        }

        return newDaily;
    }

    /// <summary>
    /// Recomputes the current and longest daily streaks from the stored completions,
    /// relative to <paramref name="today"/> for the current streak.
    /// </summary>
    public void RefreshStreaks(DateOnly today)
    {
        EnsureShape();

        List<DateOnly> dates = DailyCompletions
            .Select(completion => completion.Date)
            .Distinct()
            .OrderBy(date => date)
            .ToList();

        int longest = LongestRun(dates);
        LongestDailyStreak = Math.Max(LongestDailyStreak, longest);
        LastDailyCompletionDate = dates.Count == 0 ? null : dates[^1];

        var completedDates = dates.ToHashSet();
        int current = 0;
        DateOnly cursor = today;
        if (!completedDates.Contains(cursor))
        {
            // Today is still open: a streak through yesterday is still alive.
            cursor = today.AddDays(-1);
        }

        while (completedDates.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }

        CurrentDailyStreak = current;
    }

    /// <summary>Repairs shape after loading: resizes counts, removes invalid/duplicate completions, and recomputes history.</summary>
    public void Normalize()
    {
        EnsureShape();

        List<DateOnly> dates = DailyCompletions
            .Select(completion => completion.Date)
            .Distinct()
            .OrderBy(date => date)
            .ToList();

        LongestDailyStreak = Math.Max(LongestDailyStreak, LongestRun(dates));
        LastDailyCompletionDate = dates.Count == 0 ? null : dates[^1];
    }

    private void EnsureShape()
    {
        int[] counts = SolvedByDifficulty ?? [];
        if (counts.Length != LevelCount)
        {
            var resized = new int[LevelCount];
            Array.Copy(counts, resized, Math.Min(counts.Length, LevelCount));
            SolvedByDifficulty = resized;
        }

        var clean = new List<DailyCompletion>();
        var seen = new HashSet<(DateOnly Date, Difficulty Difficulty)>();
        List<DailyCompletion>? existing = DailyCompletions;
        if (existing is not null)
        {
            foreach (DailyCompletion? completion in existing)
            {
                if (completion is null || !Enum.IsDefined(completion.Difficulty))
                {
                    continue;
                }

                if (seen.Add((completion.Date, completion.Difficulty)))
                {
                    clean.Add(completion);
                }
            }
        }

        clean.Sort(CompareCompletions);
        DailyCompletions = clean;
        GamesStarted = Math.Max(0, GamesStarted);
        GamesSolved = Math.Max(0, GamesSolved);
        CurrentDailyStreak = Math.Max(0, CurrentDailyStreak);
        LongestDailyStreak = Math.Max(0, LongestDailyStreak);
    }

    private static int CompareCompletions(DailyCompletion left, DailyCompletion right)
    {
        int byDate = left.Date.CompareTo(right.Date);
        return byDate != 0 ? byDate : left.Difficulty.CompareTo(right.Difficulty);
    }

    private static int LongestRun(IReadOnlyList<DateOnly> orderedDates)
    {
        int longest = 0;
        int run = 0;
        DateOnly? previous = null;
        foreach (DateOnly date in orderedDates)
        {
            run = previous is DateOnly last && date == last.AddDays(1) ? run + 1 : 1;
            if (run > longest)
            {
                longest = run;
            }

            previous = date;
        }

        return longest;
    }
}
