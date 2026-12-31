using Sudoku.Core.Model;

namespace Sudoku.Core.Tests;

/// <summary>Helpers for crafting boards with specific candidate patterns.</summary>
internal static class TestBoards
{
    /// <summary>
    /// An empty board where the listed cells are limited to the given candidates; cells not
    /// listed keep all nine candidates. Note that the candidate state is shaped directly,
    /// not derived from placed digits.
    /// </summary>
    public static Board WithCandidates(params (int Cell, int[] Digits)[] cells)
    {
        Board board = Board.Empty();
        foreach ((int cell, int[] digits) in cells)
        {
            CandidateSet keep = CandidateSet.Of(digits);
            for (int digit = 1; digit <= 9; digit++)
            {
                if (!keep.Contains(digit))
                {
                    board.EliminateCandidate(cell, digit);
                }
            }
        }

        return board;
    }

    /// <summary>An empty board with the listed candidates removed from the listed cells.</summary>
    public static Board WithExcluded(params (int Cell, int[] Digits)[] exclusions)
    {
        Board board = Board.Empty();
        foreach ((int cell, int[] digits) in exclusions)
        {
            foreach (int digit in digits)
            {
                board.EliminateCandidate(cell, digit);
            }
        }

        return board;
    }

    /// <summary>An empty board where one digit is a candidate only in the listed cells (other digits remain everywhere).</summary>
    public static Board WithOnlyDigitCandidates(int digit, params int[] cells)
    {
        Board board = Board.Empty();
        var keep = new HashSet<int>(cells);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!keep.Contains(cell))
            {
                board.EliminateCandidate(cell, digit);
            }
        }

        return board;
    }

    /// <summary>Values and candidates of every cell, for checking that finders do not mutate the board.</summary>
    public static string StateSignature(Board board)
    {
        return string.Join(
            "|",
            Enumerable.Range(0, Board.CellCount).Select(cell => $"{board.ValueAt(cell)}:{board.CandidatesAt(cell)}"));
    }

    /// <summary>Removes one digit from every cell except the listed cells.</summary>
    public static Board WithDigitLimitedTo(Board board, int digit, params int[] cells)
    {
        var keep = new HashSet<int>(cells);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!keep.Contains(cell))
            {
                board.EliminateCandidate(cell, digit);
            }
        }

        return board;
    }
}
