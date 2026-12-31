using Sudoku.Core.Play;

namespace Sudoku.Core.Persistence;

/// <summary>Everything persisted for a player locally: saved games and statistics.</summary>
public sealed class PlayerData
{
    public List<SavedGame> SavedGames { get; set; } = [];

    public PlayerStatistics Statistics { get; set; } = new();
}
