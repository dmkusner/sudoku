namespace Sudoku.Core.Play;

/// <summary>
/// A complete, serializable snapshot of a <see cref="GameSession"/>: the grid, clues,
/// pencil marks, applied-hint eliminations, scratch coloring, selection, mode, phase,
/// and whether the solution was revealed. Undo history and transient UI state are not
/// included.
/// </summary>
public sealed record GameState(
    int[] Values,
    bool[] Givens,
    ushort[] Marks,
    ushort[] Eliminations,
    int[] CellColors,
    int[] CandidateColors,
    int SelectedCell = 0,
    EntryMode Mode = EntryMode.Value,
    GamePhase Phase = GamePhase.Playing,
    bool SolutionRevealed = false);
