using Sudoku.Core.Generation;
using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Persistence;
using Sudoku.Core.Play;

namespace Sudoku.Core.Tests;

public class PlayerStatisticsTests
{
    [Fact]
    public void RecordGameStarted_and_RecordGameSolved_update_totals_and_level_counts()
    {
        var stats = new PlayerStatistics();
        var today = new DateOnly(2026, 12, 31);

        stats.RecordGameStarted();
        stats.RecordGameStarted();
        Assert.Equal(2, stats.GamesStarted);
        Assert.Equal(0, stats.GamesSolved);

        Assert.False(stats.RecordGameSolved(GameMetadata.Generated(Difficulty.SinglesOnly), today));
        Assert.False(stats.RecordGameSolved(GameMetadata.Generated(Difficulty.Fish), today));
        Assert.False(stats.RecordGameSolved(GameMetadata.Manual, today));
        Assert.False(stats.RecordGameSolved(null, today));
        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(today, Difficulty.Subsets), today));

        Assert.Equal(5, stats.GamesSolved);
        Assert.Equal(1, stats.SolvedCount(Difficulty.SinglesOnly));
        Assert.Equal(0, stats.SolvedCount(Difficulty.LockedCandidates));
        Assert.Equal(1, stats.SolvedCount(Difficulty.Subsets));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Uniqueness));
        Assert.Equal(1, stats.SolvedCount(Difficulty.Fish));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Wings));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Coloring));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Chains));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Forcing));
        Assert.Equal(1, stats.DailySolvedCount);
        Assert.Equal(1, stats.CurrentDailyStreak);
        Assert.Equal(1, stats.LongestDailyStreak);
        Assert.Equal(today, stats.LastDailyCompletionDate);
    }

    [Fact]
    public void Daily_completions_are_unique_per_date_and_level_and_drive_streaks()
    {
        var stats = new PlayerStatistics();
        var day29 = new DateOnly(2026, 12, 29);
        var day30 = new DateOnly(2026, 12, 30);
        var day31 = new DateOnly(2026, 12, 31);

        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(day29, Difficulty.SinglesOnly), day29));
        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(day30, Difficulty.SinglesOnly), day30));
        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(day31, Difficulty.SinglesOnly), day31));
        Assert.Equal(3, stats.DailySolvedCount);
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);
        Assert.Equal(day31, stats.LastDailyCompletionDate);

        // Replaying the same daily at the same level does not add another completion.
        Assert.False(stats.RecordGameSolved(GameMetadata.Daily(day31, Difficulty.SinglesOnly), day31));
        Assert.Equal(4, stats.GamesSolved);
        Assert.Equal(3, stats.DailySolvedCount);
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);

        // A different level on the same date adds to the completion count but not the date streak.
        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(day31, Difficulty.Fish), day31));
        Assert.Equal(4, stats.DailySolvedCount);
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(1, stats.SolvedCount(Difficulty.Fish));

        // Completing an old archive puzzle does not extend the current streak.
        var oldDay = new DateOnly(2026, 12, 20);
        Assert.True(stats.RecordGameSolved(GameMetadata.Daily(oldDay, Difficulty.SinglesOnly), day31));
        Assert.Equal(5, stats.DailySolvedCount);
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);
    }

    [Fact]
    public void RefreshStreaks_handles_gaps_grace_for_today_and_streak_decay()
    {
        var stats = new PlayerStatistics();
        var day1 = new DateOnly(2026, 12, 1);
        stats.RecordGameSolved(GameMetadata.Daily(day1, Difficulty.SinglesOnly), day1);
        stats.RecordGameSolved(GameMetadata.Daily(day1.AddDays(1), Difficulty.SinglesOnly), day1.AddDays(1));
        stats.RecordGameSolved(GameMetadata.Daily(day1.AddDays(2), Difficulty.SinglesOnly), day1.AddDays(2));

        // Completing three consecutive days gives a streak of three.
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);

        // Today is still open when yesterday was completed.
        stats.RefreshStreaks(day1.AddDays(3));
        Assert.Equal(3, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);

        // Completing day 5 after a missed day resets the current streak but keeps history.
        stats.RecordGameSolved(GameMetadata.Daily(day1.AddDays(4), Difficulty.SinglesOnly), day1.AddDays(4));
        Assert.Equal(1, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);

        // Missing both today and yesterday ends the current streak.
        stats.RefreshStreaks(day1.AddDays(7));
        Assert.Equal(0, stats.CurrentDailyStreak);
        Assert.Equal(3, stats.LongestDailyStreak);
    }

    [Fact]
    public void RefreshStreaks_is_zero_when_only_an_old_archived_puzzle_is_complete()
    {
        var stats = new PlayerStatistics();
        var date = new DateOnly(2026, 12, 20);
        stats.RecordGameSolved(GameMetadata.Daily(date, Difficulty.SinglesOnly), date);

        stats.RefreshStreaks(new DateOnly(2026, 12, 31));

        Assert.Equal(0, stats.CurrentDailyStreak);
        Assert.Equal(1, stats.LongestDailyStreak);
        Assert.Equal(date, stats.LastDailyCompletionDate);
    }

    [Fact]
    public void Normalize_repairs_shape_deduplicates_and_recomputes_history()
    {
        var stats = new PlayerStatistics
        {
            GamesStarted = -2,
            GamesSolved = -1,
            SolvedByDifficulty = [4, 2],
            DailyCompletions =
            [
                new DailyCompletion(new DateOnly(2026, 12, 2), Difficulty.SinglesOnly),
                new DailyCompletion(new DateOnly(2026, 12, 1), Difficulty.SinglesOnly),
                new DailyCompletion(new DateOnly(2026, 12, 2), Difficulty.SinglesOnly),
                new DailyCompletion(new DateOnly(2026, 12, 3), (Difficulty)42),
                null!,
            ],
            LongestDailyStreak = 0,
        };

        stats.Normalize();

        Assert.Equal(9, stats.SolvedByDifficulty.Length);
        Assert.Equal(4, stats.SolvedCount(Difficulty.SinglesOnly));
        Assert.Equal(2, stats.SolvedCount(Difficulty.LockedCandidates));
        Assert.Equal(0, stats.SolvedCount(Difficulty.Forcing));
        Assert.Equal(0, stats.GamesStarted);
        Assert.Equal(0, stats.GamesSolved);
        Assert.Equal(2, stats.DailySolvedCount);
        Assert.Equal(2, stats.LongestDailyStreak);
        Assert.Equal(new DateOnly(2026, 12, 2), stats.LastDailyCompletionDate);
        Assert.Equal(
            [
                new DailyCompletion(new DateOnly(2026, 12, 1), Difficulty.SinglesOnly),
                new DailyCompletion(new DateOnly(2026, 12, 2), Difficulty.SinglesOnly),
            ],
            stats.DailyCompletions);
    }
}

public class DailyArchiveTests
{
    [Fact]
    public void RecentDates_lists_recent_days_newest_first_and_validates_count()
    {
        var today = new DateOnly(2026, 12, 31);

        IReadOnlyList<DateOnly> dates = DailyArchive.RecentDates(today);

        Assert.Equal(DailyArchive.DefaultWindowDays, dates.Count);
        Assert.Equal(today, dates[0]);
        Assert.Equal(new DateOnly(2026, 12, 18), dates[^1]);
        Assert.Equal(Enumerable.Range(0, dates.Count).Select(offset => today.AddDays(-offset)), dates);

        Assert.Equal([today, today.AddDays(-1)], DailyArchive.RecentDates(today, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => DailyArchive.RecentDates(today, 0));
    }

    [Fact]
    public void Labels_describe_today_yesterday_and_dates_in_an_invariant_culture()
    {
        var today = new DateOnly(2026, 12, 31);

        Assert.Equal("Today", DailyArchive.Label(today, today));
        Assert.Equal("Yesterday", DailyArchive.Label(today.AddDays(-1), today));
        Assert.Equal("Dec 29", DailyArchive.Label(today.AddDays(-2), today));
        Assert.Equal("Dec 31, 2025", DailyArchive.Label(new DateOnly(2025, 12, 31), today));
        Assert.Equal("Dec 31, 2026", DailyArchive.DisplayDate(today));
    }
}

public class PlayerStoreTests
{
    [Fact]
    public void Load_returns_empty_data_when_the_file_is_missing_or_corrupt()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        Assert.False(File.Exists(store.DataFilePath));

        PlayerData missing = store.Load();
        Assert.Empty(missing.SavedGames);
        Assert.Equal(0, missing.Statistics.GamesStarted);
        Assert.Equal(0, missing.Statistics.GamesSolved);

        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(store.DataFilePath, "{ this is not json");
        PlayerData corrupt = store.Load();
        Assert.Empty(corrupt.SavedGames);
        Assert.Equal(0, corrupt.Statistics.GamesStarted);
        Assert.NotNull(corrupt.Statistics.SolvedByDifficulty);
        Assert.Equal(PlayerStatistics.LevelCount, corrupt.Statistics.SolvedByDifficulty.Length);
    }

    [Fact]
    public void Save_and_Load_round_trip_saved_games_and_statistics()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        var date = new DateOnly(2026, 12, 31);
        var metadata = GameMetadata.Daily(date, Difficulty.Fish);

        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic), metadata);
        session.SelectCell(2);
        Assert.True(session.EnterDigit(4));
        Assert.True(session.ToggleMode());
        session.SelectCell(3);
        Assert.True(session.EnterDigit(7));
        Assert.True(session.ToggleMode());
        Assert.True(session.ToggleCellColor(2, ColoringPalette.ColorIndex(0, 0)));
        Assert.True(session.ToggleCandidateColor(3, 7, ColoringPalette.ColorIndex(1, 1)));
        SavedGame saved = session.CreateSavedGame("save-1", new DateTimeOffset(2026, 12, 31, 8, 15, 0, TimeSpan.Zero));

        var stats = new PlayerStatistics();
        stats.RecordGameStarted();
        stats.RecordGameSolved(metadata, date);
        var data = new PlayerData
        {
            SavedGames = [saved],
            Statistics = stats,
        };

        store.Save(data);
        Assert.True(File.Exists(store.DataFilePath));
        Assert.False(File.Exists(store.DataFilePath + ".tmp"));

        PlayerData loaded = store.Load();
        SavedGame loadedGame = Assert.Single(loaded.SavedGames);
        Assert.Equal(saved.Id, loadedGame.Id);
        Assert.Equal(saved.SavedAtUtc, loadedGame.SavedAtUtc);
        Assert.Equal(saved.Metadata, loadedGame.Metadata);
        Assert.Equal(saved.Puzzle, loadedGame.Puzzle);
        Assert.Equal(saved.State.Values, loadedGame.State.Values);
        Assert.Equal(saved.State.Givens, loadedGame.State.Givens);
        Assert.Equal(saved.State.Marks, loadedGame.State.Marks);
        Assert.Equal(saved.State.Eliminations, loadedGame.State.Eliminations);
        Assert.Equal(saved.State.CellColors, loadedGame.State.CellColors);
        Assert.Equal(saved.State.CandidateColors, loadedGame.State.CandidateColors);
        Assert.Equal(saved.State.SelectedCell, loadedGame.State.SelectedCell);
        Assert.Equal(saved.State.Mode, loadedGame.State.Mode);
        Assert.Equal(saved.State.Phase, loadedGame.State.Phase);
        Assert.Equal(saved.State.SolutionRevealed, loadedGame.State.SolutionRevealed);
        Assert.Equal(1, loaded.Statistics.GamesStarted);
        Assert.Equal(1, loaded.Statistics.GamesSolved);
        Assert.Equal(1, loaded.Statistics.SolvedCount(Difficulty.Fish));
        Assert.Equal(1, loaded.Statistics.DailySolvedCount);
        Assert.Equal(1, loaded.Statistics.CurrentDailyStreak);
        Assert.Equal(1, loaded.Statistics.LongestDailyStreak);
        Assert.Equal(date, loaded.Statistics.LastDailyCompletionDate);

        var restored = new GameSession();
        restored.LoadSavedGame(loadedGame);
        Assert.Equal(TestPuzzles.Classic, restored.PuzzleText);
        Assert.Equal(4, restored.ValueAt(2));
        Assert.Equal(CandidateSet.Of(7), restored.MarksAt(3));
        Assert.Equal(ColoringPalette.ColorIndex(0, 0), restored.CellColorAt(2));
        Assert.Equal(ColoringPalette.ColorIndex(1, 1), restored.CandidateColorAt(3, 7));
    }

    [Fact]
    public void Save_creates_directories_and_overwrites_previous_data()
    {
        using var temp = new TempDirectory();
        string nested = Path.Combine(temp.Path, "deep", "nested");
        var store = new PlayerStore(nested);
        var first = new PlayerData();
        first.Statistics.RecordGameStarted();
        store.Save(first);
        Assert.True(File.Exists(store.DataFilePath));
        Assert.Equal(1, store.Load().Statistics.GamesStarted);

        var second = new PlayerData();
        second.Statistics.RecordGameStarted();
        second.Statistics.RecordGameStarted();
        store.Save(second);

        Assert.Equal(2, store.Load().Statistics.GamesStarted);
        Assert.False(File.Exists(store.DataFilePath + ".tmp"));
    }

    [Fact]
    public void Store_rejects_an_empty_data_directory()
    {
        Assert.Throws<ArgumentException>(() => new PlayerStore(" "));
        Assert.Throws<ArgumentException>(() => new PlayerStore(string.Empty));
    }

    [Fact]
    public void Load_drops_saved_games_with_missing_or_malformed_state()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic), GameMetadata.Generated(Difficulty.SinglesOnly));
        SavedGame valid = session.CreateSavedGame("valid", DateTimeOffset.UtcNow);
        var data = new PlayerData
        {
            SavedGames =
            [
                valid,
                new SavedGame("null-state", DateTimeOffset.UtcNow, null, TestPuzzles.Classic, null!),
                valid with { Id = "", State = valid.State with { Values = new int[3] } },
                valid with { Puzzle = " " },
            ],
        };

        store.Save(data);
        PlayerData loaded = store.Load();

        SavedGame only = Assert.Single(loaded.SavedGames);
        Assert.Equal("valid", only.Id);
        Assert.Equal(TestPuzzles.Classic, only.Puzzle);
    }

    [Fact]
    public void Save_overwrites_a_corrupt_file_with_valid_data()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(store.DataFilePath, "garbage");
        Assert.Empty(store.Load().SavedGames);

        var data = new PlayerData();
        data.Statistics.RecordGameStarted();
        store.Save(data);

        Assert.Equal(1, store.Load().Statistics.GamesStarted);
    }
}

public class PlayerProfileTests
{
    private static readonly DateOnly Today = new DateOnly(2026, 12, 31);

    [Fact]
    public void Profile_loads_statistics_and_refreshes_the_current_streak_for_today()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        var stats = new PlayerStatistics();
        var day29 = Today.AddDays(-2);
        var day30 = Today.AddDays(-1);
        stats.RecordGameSolved(GameMetadata.Daily(day29, Difficulty.SinglesOnly), day29);
        stats.RecordGameSolved(GameMetadata.Daily(day30, Difficulty.SinglesOnly), day30);
        store.Save(new PlayerData { Statistics = stats });

        var clock = new FixedTimeProvider(Today);
        var profile = new PlayerProfile(store, clock);

        // Today is not done yet, but yesterday was, so the streak is still alive.
        Assert.Equal(Today, profile.Today);
        Assert.Equal(2, profile.Statistics.GamesSolved);
        Assert.Equal(2, profile.Statistics.CurrentDailyStreak);
        Assert.Equal(2, profile.Statistics.LongestDailyStreak);

        // Loading two days later with no new completions ends the current streak.
        clock.Set(Today.AddDays(2));
        var later = new PlayerProfile(store, clock);
        Assert.Equal(0, later.Statistics.CurrentDailyStreak);
        Assert.Equal(2, later.Statistics.LongestDailyStreak);
    }

    [Fact]
    public void Profile_records_started_solved_and_daily_completion_and_persists_them()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        var clock = new FixedTimeProvider(Today);
        var profile = new PlayerProfile(store, clock);

        profile.RecordGameStarted();
        Assert.Null(profile.LastSaveError);
        Assert.True(profile.RecordGameSolved(GameMetadata.Daily(Today, Difficulty.Subsets)));
        Assert.Equal(1, profile.Statistics.GamesStarted);
        Assert.Equal(1, profile.Statistics.GamesSolved);
        Assert.Equal(1, profile.Statistics.DailySolvedCount);
        Assert.Equal(1, profile.Statistics.SolvedCount(Difficulty.Subsets));
        Assert.Equal(1, profile.Statistics.CurrentDailyStreak);
        Assert.True(profile.Statistics.HasCompletedDaily(Today, Difficulty.Subsets));
        Assert.False(profile.Statistics.HasCompletedDaily(Today, Difficulty.Fish));

        // Re-solving the same daily is counted as a solve but not a second daily completion.
        Assert.False(profile.RecordGameSolved(GameMetadata.Daily(Today, Difficulty.Subsets)));
        Assert.Equal(2, profile.Statistics.GamesSolved);
        Assert.Equal(1, profile.Statistics.DailySolvedCount);
        Assert.Equal(1, profile.Statistics.CurrentDailyStreak);

        var reloaded = new PlayerProfile(store, clock);
        Assert.Equal(1, reloaded.Statistics.GamesStarted);
        Assert.Equal(2, reloaded.Statistics.GamesSolved);
        Assert.Equal(1, reloaded.Statistics.DailySolvedCount);
        Assert.Equal(1, reloaded.Statistics.CurrentDailyStreak);
        Assert.Equal(1, reloaded.Statistics.LongestDailyStreak);
        Assert.Equal(Today, reloaded.Statistics.LastDailyCompletionDate);
    }

    [Fact]
    public void Profile_saves_lists_newest_first_loads_and_deletes_games()
    {
        using var temp = new TempDirectory();
        var store = new PlayerStore(temp.Path);
        var clock = new FixedTimeProvider(Today);
        var profile = new PlayerProfile(store, clock);

        var firstSession = new GameSession();
        firstSession.StartGame(PuzzleText.Parse(TestPuzzles.Classic), GameMetadata.Generated(Difficulty.Subsets));
        firstSession.SelectCell(2);
        Assert.True(firstSession.EnterDigit(4));
        SavedGame first = profile.SaveGame(firstSession);

        clock.Set(Today.AddDays(1));
        var secondSession = new GameSession();
        secondSession.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked), GameMetadata.Daily(Today, Difficulty.SinglesOnly));
        secondSession.SelectCell(0);
        Assert.True(secondSession.EnterDigit(5));
        SavedGame second = profile.SaveGame(secondSession);

        Assert.Null(profile.LastSaveError);
        Assert.Equal(2, profile.SavedGames.Count);
        Assert.Equal(second.Id, profile.SavedGames[0].Id);
        Assert.Equal(first.Id, profile.SavedGames[1].Id);
        Assert.Equal(Today.AddDays(1), DateOnly.FromDateTime(second.SavedAtUtc.UtcDateTime));

        var reloaded = new PlayerProfile(store, clock);
        Assert.Equal([second.Id, first.Id], reloaded.SavedGames.Select(game => game.Id));

        var restored = new GameSession();
        restored.LoadSavedGame(reloaded.SavedGames[1]);
        Assert.Equal(TestPuzzles.Classic, restored.PuzzleText);
        Assert.Equal(4, restored.ValueAt(2));
        Assert.Equal(Difficulty.Subsets, restored.Metadata!.Difficulty);

        Assert.True(profile.DeleteSavedGame(first.Id));
        Assert.False(profile.DeleteSavedGame(first.Id));
        Assert.False(profile.DeleteSavedGame(""));
        Assert.Single(profile.SavedGames);
        Assert.Equal(second.Id, profile.SavedGames[0].Id);
        Assert.Single(new PlayerProfile(store, clock).SavedGames);
    }

    [Fact]
    public void Profile_reports_write_failures_through_LastSaveError_without_losing_memory_state()
    {
        using var temp = new TempDirectory();
        string blocker = Path.Combine(temp.Path, "blocker");
        Directory.CreateDirectory(temp.Path);
        File.WriteAllText(blocker, "not a directory");
        var store = new PlayerStore(Path.Combine(blocker, "data"));
        var profile = new PlayerProfile(store, new FixedTimeProvider(Today));

        profile.RecordGameStarted();
        Assert.NotNull(profile.LastSaveError);
        Assert.Equal(1, profile.Statistics.GamesStarted);

        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        SavedGame saved = profile.SaveGame(session);
        Assert.NotNull(profile.LastSaveError);
        SavedGame listed = Assert.Single(profile.SavedGames);
        Assert.Equal(saved.Id, listed.Id);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public FixedTimeProvider(DateOnly date)
        {
            _now = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        }

        public void Set(DateOnly date)
        {
            _now = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sudoku-tests-" + Guid.NewGuid().ToString("N"));
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
