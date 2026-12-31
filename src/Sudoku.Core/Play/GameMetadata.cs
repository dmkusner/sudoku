using Sudoku.Core.Generation;

namespace Sudoku.Core.Play;

/// <summary>Where a puzzle came from, used for labels, archive tracking, and statistics.</summary>
public enum PuzzleSource
{
    /// <summary>A randomly generated puzzle at a chosen difficulty.</summary>
    Generated,

    /// <summary>A date-based daily puzzle (deterministic per date and difficulty).</summary>
    Daily,

    /// <summary>A puzzle typed in by the player.</summary>
    Manual,
}

/// <summary>Describes the puzzle being played: its source, level, and daily date when applicable.</summary>
public sealed record GameMetadata(PuzzleSource Source, Difficulty Difficulty, DateOnly? DailyDate = null)
{
    public static GameMetadata Generated(Difficulty difficulty) => new(PuzzleSource.Generated, difficulty);

    public static GameMetadata Daily(DateOnly date, Difficulty difficulty) => new(PuzzleSource.Daily, difficulty, date);

    public static GameMetadata Manual { get; } = new(PuzzleSource.Manual, Difficulty.SinglesOnly);
}
