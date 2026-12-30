using Sudoku.Core.Model;

namespace Sudoku.Core.Generation;

/// <summary>A generated puzzle: the givens board, the full solution, and how the puzzle rated.</summary>
public sealed record GeneratedPuzzle(
    Board Puzzle,
    Board Solution,
    ulong Seed,
    Difficulty Difficulty,
    DifficultyRating Rating);
