using System.Text.Json;
using Sudoku.Core.Play;
using Sudoku.Core.Learning;

namespace Sudoku.Core.Persistence;

/// <summary>
/// In-memory player data backed by a <see cref="PlayerStore"/>: saved games, statistics,
/// daily completion history, and streaks. All mutations persist immediately; write
/// failures are surfaced through <see cref="LastSaveError"/> without losing in-memory
/// progress.
/// </summary>
public sealed class PlayerProfile
{
    private readonly PlayerStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly PlayerData _data;

    public PlayerProfile(PlayerStore store, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store = store;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _data = store.Load();
        _data.SavedGames ??= [];
        _data.Statistics ??= new PlayerStatistics();
        _data.TutorialProgress ??= new TutorialProgress();
        _data.TutorialProgress.Normalize();
        _data.Statistics.Normalize();
        _data.Statistics.RefreshStreaks(Today);
    }

    public static PlayerProfile CreateDefault() => new(PlayerStore.CreateDefault());

    public PlayerStore Store => _store;

    public PlayerStatistics Statistics => _data.Statistics;

    public TutorialProgress TutorialProgress => _data.TutorialProgress;

    public bool CompleteTutorialLesson(string lessonId)
    {
        bool completed = _data.TutorialProgress.Complete(lessonId);
        if (completed)
        {
            Persist();
        }

        return completed;
    }

    public DateTimeOffset UtcNow => _timeProvider.GetUtcNow();

    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Message of the most recent failed write, or null when the last write succeeded.</summary>
    public string? LastSaveError { get; private set; }

    /// <summary>Saved games newest first.</summary>
    public IReadOnlyList<SavedGame> SavedGames =>
        _data.SavedGames
            .OrderByDescending(game => game.SavedAtUtc)
            .ThenByDescending(game => game.Id, StringComparer.Ordinal)
            .ToList();

    public void RecordGameStarted()
    {
        _data.Statistics.RecordGameStarted();
        Persist();
    }

    /// <summary>Records a solved game and returns true when it added a new daily completion.</summary>
    public bool RecordGameSolved(GameMetadata? metadata)
    {
        bool newDaily = _data.Statistics.RecordGameSolved(metadata, Today);
        Persist();
        return newDaily;
    }

    public SavedGame SaveGame(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        SavedGame saved = session.CreateSavedGame(Guid.NewGuid().ToString("N"), UtcNow);
        _data.SavedGames.Add(saved);
        Persist();
        return saved;
    }

    public bool DeleteSavedGame(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        if (_data.SavedGames.RemoveAll(game => game.Id == id) == 0)
        {
            return false;
        }

        Persist();
        return true;
    }

    private void Persist()
    {
        try
        {
            _store.Save(_data);
            LastSaveError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            LastSaveError = ex.Message;
        }
    }
}
