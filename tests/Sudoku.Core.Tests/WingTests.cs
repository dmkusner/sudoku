using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class WingTests
{
    [Fact]
    public void XYWing_eliminates_z_from_cells_that_see_both_wings()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),   // pivot
            (1, [1, 3]),   // wing r1c2
            (9, [2, 3]),   // wing r2c1
            (10, [3, 4])); // target r2c2
        foreach (int cell in new[] { 2, 11, 18, 19, 20 })
        {
            board.EliminateCandidate(cell, 3);
        }

        string before = TestBoards.StateSignature(board);
        TechniqueResult? result = XYWing.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(XYWing.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(10, 3)], result.Eliminations);
        Assert.Equal([0, 1, 9], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(0, 2),
                new CandidateRef(1, 1),
                new CandidateRef(1, 3),
                new CandidateRef(9, 2),
                new CandidateRef(9, 3),
            ],
            result.HighlightCandidates);
        Assert.Equal([10], result.FocusCells);
        Assert.Equal([new CandidateRef(10, 3)], result.FocusCandidates);
        Assert.Contains("XY-Wing", result.Summary, StringComparison.Ordinal);
        Assert.Contains("pivot r1c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r2c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c2", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(4), board.CandidatesAt(10));

        Board again = TestBoards.WithCandidates(
            (0, [1, 2]),
            (1, [1, 3]),
            (9, [2, 3]),
            (10, [3, 4]));
        foreach (int cell in new[] { 2, 11, 18, 19, 20 })
        {
            again.EliminateCandidate(cell, 3);
        }

        Assert.Equal(result.Summary, XYWing.Instance.Find(again)!.Summary);
    }

    [Fact]
    public void XYWing_requires_two_wings_sharing_the_same_other_candidate()
    {
        Board mismatched = TestBoards.WithCandidates(
            (0, [1, 2]),
            (1, [1, 3]),
            (9, [2, 4]),
            (10, [3, 4]));
        Assert.Null(XYWing.Instance.Find(mismatched));

        Board sameShared = TestBoards.WithCandidates(
            (0, [1, 2]),
            (1, [1, 3]),
            (9, [1, 3]),
            (10, [3, 4]));
        Assert.Null(XYWing.Instance.Find(sameShared));

        Assert.Null(XYWing.Instance.Find(Board.Empty()));
        Assert.Null(XYWing.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
    }

    [Fact]
    public void XYZWing_eliminates_z_from_cells_that_see_pivot_and_both_wings()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2, 3]), // pivot
            (1, [1, 3]),    // wing r1c2
            (9, [2, 3]),    // wing r2c1
            (10, [3, 4]));  // target r2c2
        foreach (int cell in new[] { 2, 11, 18, 19, 20 })
        {
            board.EliminateCandidate(cell, 3);
        }

        string before = TestBoards.StateSignature(board);
        TechniqueResult? result = XYZWing.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(XYZWing.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(10, 3)], result.Eliminations);
        Assert.Equal([0, 1, 9], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(0, 2),
                new CandidateRef(0, 3),
                new CandidateRef(1, 1),
                new CandidateRef(1, 3),
                new CandidateRef(9, 2),
                new CandidateRef(9, 3),
            ],
            result.HighlightCandidates);
        Assert.Equal([10], result.FocusCells);
        Assert.Equal([new CandidateRef(10, 3)], result.FocusCandidates);
        Assert.Contains("XYZ-Wing", result.Summary, StringComparison.Ordinal);
        Assert.Contains("pivot r1c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r2c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("both see it", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(4), board.CandidatesAt(10));
    }

    [Fact]
    public void XYZWing_requires_wings_with_a_single_shared_digit()
    {
        Board twoShared = TestBoards.WithCandidates(
            (0, [1, 2, 3]),
            (1, [1, 2]),
            (9, [1, 2]),
            (10, [3, 4]));
        Assert.Null(XYZWing.Instance.Find(twoShared));

        Board wingContainsOutside = TestBoards.WithCandidates(
            (0, [1, 2, 3]),
            (1, [1, 4]),
            (9, [2, 3]),
            (10, [3, 4]));
        Assert.Null(XYZWing.Instance.Find(wingContainsOutside));

        Assert.Null(XYZWing.Instance.Find(Board.Empty()));
        Assert.Null(XYZWing.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
    }
}
