using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class FishTests
{
    [Fact]
    public void XWing_eliminates_the_digit_from_the_cover_columns_outside_the_base_rows()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1]);
        RestrictDigitInRow(board, 1, row: 1, cols: [0, 1]);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = XWing.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(XWing.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Equal(FishResult(1, rows: [0, 1], cols: [0, 1]), result.Eliminations);
        Assert.Equal([0, 1, 9, 10], result.HighlightCells);
        Assert.Equal(
            [new CandidateRef(0, 1), new CandidateRef(1, 1), new CandidateRef(9, 1), new CandidateRef(10, 1)],
            result.HighlightCandidates);
        Assert.Equal([18, 27, 36, 45, 54, 63, 72, 19, 28, 37, 46, 55, 64, 73], result.FocusCells);
        Assert.Contains("X-Wing", result.Summary, StringComparison.Ordinal);
        Assert.Contains("rows 1, 2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("columns 1, 2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        foreach (Elimination elimination in result.Eliminations)
        {
            Assert.False(board.CandidatesAt(elimination.CellIndex).Contains(1));
        }

        Assert.True(board.CandidatesAt(0).Contains(1));
        Assert.True(board.CandidatesAt(10).Contains(1));
        Assert.True(board.CandidatesAt(20).Contains(1)); // outside the cover columns

        Board again = Board.Empty();
        RestrictDigitInRow(again, 1, row: 0, cols: [0, 1]);
        RestrictDigitInRow(again, 1, row: 1, cols: [0, 1]);
        TechniqueResult repeated = XWing.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);
    }

    [Fact]
    public void Swordfish_uses_three_base_rows_and_three_cover_columns()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1]);
        RestrictDigitInRow(board, 1, row: 1, cols: [1, 2]);
        RestrictDigitInRow(board, 1, row: 2, cols: [0, 2]);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = Swordfish.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(Swordfish.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        IEnumerable<Elimination> expected = from col in Enumerable.Range(0, 3)
                                            from row in Enumerable.Range(3, 6)
                                            select new Elimination((row * 9) + col, 1);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 1, 10, 11, 18, 20], result.HighlightCells);
        Assert.Contains("Swordfish", result.Summary, StringComparison.Ordinal);
        Assert.Contains("rows 1, 2, 3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("columns 1, 2, 3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(27).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(1));
        Assert.True(board.CandidatesAt(31).Contains(1)); // outside the cover columns
    }

    [Fact]
    public void Jellyfish_uses_four_base_rows_and_four_cover_columns()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1]);
        RestrictDigitInRow(board, 1, row: 1, cols: [1, 2]);
        RestrictDigitInRow(board, 1, row: 2, cols: [2, 3]);
        RestrictDigitInRow(board, 1, row: 3, cols: [0, 3]);

        TechniqueResult? result = Jellyfish.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(Jellyfish.Instance, result.Technique);
        IEnumerable<Elimination> expected = from col in Enumerable.Range(0, 4)
                                            from row in Enumerable.Range(4, 5)
                                            select new Elimination((row * 9) + col, 1);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 1, 10, 11, 20, 21, 27, 30], result.HighlightCells);
        Assert.Contains("Jellyfish", result.Summary, StringComparison.Ordinal);
        Assert.Contains("rows 1, 2, 3, 4", result.Summary, StringComparison.Ordinal);
        Assert.Contains("columns 1, 2, 3, 4", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(36).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(1));
    }

    [Fact]
    public void Finned_fish_eliminates_cover_line_candidates_inside_the_fin_box()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1, 3]); // r1c2 is the fin in box 1
        RestrictDigitInRow(board, 1, row: 1, cols: [0, 3]);    // full X-Wing core on columns 1 and 4
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = FinnedFish.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(FinnedFish.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Equal([new Elimination(18, 1)], result.Eliminations);
        Assert.Equal([0, 1, 3, 9, 12], result.HighlightCells);
        Assert.Equal([18], result.FocusCells);
        Assert.Equal([new CandidateRef(18, 1)], result.FocusCandidates);
        Assert.Contains("Finned Fish", result.Summary, StringComparison.Ordinal);
        Assert.Contains("X-Wing", result.Summary, StringComparison.Ordinal);
        Assert.Contains("fin r1c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r3c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
        // The same board also admits a different Sashimi view, so do not assert that
        // SashimiFish finds nothing here; the Sashimi test below covers the exclusive case.

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(18).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(1));
        Assert.True(board.CandidatesAt(1).Contains(1));
        Assert.True(board.CandidatesAt(20).Contains(1));
    }

    [Fact]
    public void Sashimi_fish_requires_at_least_one_missing_corner()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1, 3]);
        RestrictDigitInRow(board, 1, row: 1, cols: [0, 1]);    // missing the r2c4 corner; r1c2/r2c2 are fins
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = SashimiFish.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(SashimiFish.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Equal([new Elimination(18, 1)], result.Eliminations);
        Assert.Equal([0, 1, 3, 9, 10], result.HighlightCells);
        Assert.Equal([18], result.FocusCells);
        Assert.Contains("Sashimi Fish", result.Summary, StringComparison.Ordinal);
        Assert.Contains("fin r1c2 and r2c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
        Assert.Null(FinnedFish.Instance.Find(board));

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(18).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(1));
        Assert.True(board.CandidatesAt(10).Contains(1));
    }

    [Fact]
    public void Finned_fish_rejects_fins_in_different_boxes()
    {
        Board board = Board.Empty();
        RestrictDigitInRow(board, 1, row: 0, cols: [0, 1, 3]); // fin r1c2 in box 1
        RestrictDigitInRow(board, 1, row: 1, cols: [0, 3, 5]); // extra r2c6 in box 2

        Assert.Null(FinnedFish.Instance.Find(board));
        Assert.Null(SashimiFish.Instance.Find(board));
    }

    [Fact]
    public void Fish_techniques_return_null_when_no_eligible_pattern_exists()
    {
        ITechnique[] techniques =
        [
            XWing.Instance,
            Swordfish.Instance,
            Jellyfish.Instance,
            FinnedFish.Instance,
            SashimiFish.Instance,
        ];
        Board empty = Board.Empty();
        Board solved = PuzzleText.Parse(TestPuzzles.ClassicSolution);

        foreach (ITechnique technique in techniques)
        {
            Assert.Null(technique.Find(empty));
            Assert.Null(technique.Find(solved));
        }

        // A fish without any candidate outside its base rows has nothing to eliminate.
        Board noTargets = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 9, 10);
        Assert.Null(XWing.Instance.Find(noTargets));
    }

    private static void RestrictDigitInRow(Board board, int digit, int row, int[] cols)
    {
        var keep = new HashSet<int>(cols);
        for (int col = 0; col < 9; col++)
        {
            if (!keep.Contains(col))
            {
                board.EliminateCandidate((row * 9) + col, digit);
            }
        }
    }

    private static IEnumerable<Elimination> FishResult(int digit, int[] rows, int[] cols)
    {
        foreach (int col in cols)
        {
            for (int row = 0; row < 9; row++)
            {
                if (!rows.Contains(row))
                {
                    yield return new Elimination((row * 9) + col, digit);
                }
            }
        }
    }
}
