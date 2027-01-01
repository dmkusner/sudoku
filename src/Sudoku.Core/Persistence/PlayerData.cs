using Sudoku.Core.Play;
using Sudoku.Core.Learning;

namespace Sudoku.Core.Persistence;

/// <summary>Everything persisted for a player locally: saved games and statistics.</summary>
public sealed class PlayerData
{
    public List<SavedGame> SavedGames { get; set; } = [];

    public PlayerStatistics Statistics { get; set; } = new();

    public TutorialProgress TutorialProgress { get; set; } = new();
}
