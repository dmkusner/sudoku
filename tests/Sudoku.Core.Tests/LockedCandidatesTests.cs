using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class LockedCandidatesTests
{
    [Fact]
    public void Pointing_in_a_box_eliminates_the_digit_from_the_rest_of_its_row()
    {
        // In box 1, digit 5 can only go in r1c1, r1c2, r1c3, all of which are in row 1.
        Board board = TestBoards.WithExcluded(
            (9, [5]), (10, [5]), (11, [5]),
            (18, [5]), (19, [5]), (20, [5]));

        TechniqueResult? result = LockedCandidates.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(LockedCandidates.Instance, result.Technique);
        Assert.Empty(result.Placements);
        Assert.Equal(Enumerable.Range(3, 6).Select(cell => new Elimination(cell, 5)), result.Eliminations);
        Assert.Equal(new[] { 0, 1, 2 }, result.HighlightCells);
        Assert.Equal(new[] { new CandidateRef(0, 5), new CandidateRef(1, 5), new CandidateRef(2, 5) }, result.HighlightCandidates);
        Assert.Equal(Enumerable.Range(3, 6), result.FocusCells);
        Assert.Equal(Enumerable.Range(3, 6).Select(cell => new CandidateRef(cell, 5)), result.FocusCandidates);
        Assert.Contains("pointing", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("box 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("row 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Pointing_in_a_box_eliminates_the_digit_from_the_rest_of_its_column()
    {
        // In box 1, digit 5 can only go in r1c1, r2c1, r3c1 (column 1).
        Board board = TestBoards.WithExcluded(
            (1, [5]), (2, [5]), (10, [5]), (11, [5]), (19, [5]), (20, [5]));

        TechniqueResult? result = LockedCandidates.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Equal(new[] { 27, 36, 45, 54, 63, 72 }.Select(cell => new Elimination(cell, 5)), result.Eliminations);
        Assert.Equal(new[] { 0, 9, 18 }, result.HighlightCells);
        Assert.Contains("pointing", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("column 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Claiming_in_a_row_eliminates_the_digit_from_the_rest_of_its_box()
    {
        // In row 1, digit 5 can only go in r1c1 and r1c2, both in box 1.
        Board board = TestBoards.WithExcluded(
            (2, [5]), (3, [5]), (4, [5]), (5, [5]), (6, [5]), (7, [5]), (8, [5]));

        TechniqueResult? result = LockedCandidates.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Empty(result.Placements);
        Assert.Equal(new[] { 9, 10, 11, 18, 19, 20 }.Select(cell => new Elimination(cell, 5)), result.Eliminations);
        Assert.Equal(new[] { 0, 1 }, result.HighlightCells);
        Assert.Equal(new[] { 9, 10, 11, 18, 19, 20 }, result.FocusCells);
        Assert.Contains("claiming", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("row 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1 and r1c2", result.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void Claiming_in_a_column_eliminates_the_digit_from_the_rest_of_its_box()
    {
        // In column 1, digit 5 can only go in r1c1, r2c1, r3c1 (box 1).
        Board board = TestBoards.WithExcluded(
            (27, [5]), (36, [5]), (45, [5]), (54, [5]), (63, [5]), (72, [5]));

        TechniqueResult? result = LockedCandidates.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Equal(new[] { 1, 2, 10, 11, 19, 20 }.Select(cell => new Elimination(cell, 5)), result.Eliminations);
        Assert.Equal(new[] { 0, 9, 18 }, result.HighlightCells);
        Assert.Contains("claiming", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("column 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Applying_removes_candidates_while_finding_leaves_the_board_alone()
    {
        Board board = TestBoards.WithExcluded(
            (9, [5]), (10, [5]), (11, [5]),
            (18, [5]), (19, [5]), (20, [5]));
        TechniqueResult result = LockedCandidates.Instance.Find(board)!;

        Assert.True(board.CandidatesAt(3).Contains(5)); // Find is pure

        result.ApplyTo(board);

        foreach (int cell in Enumerable.Range(3, 6))
        {
            Assert.False(board.CandidatesAt(cell).Contains(5));
        }

        Assert.True(board.CandidatesAt(0).Contains(5)); // the locked cells keep the candidate
        Assert.True(board.CandidatesAt(3).Contains(4)); // other candidates are untouched
    }

    [Fact]
    public void Returns_null_when_no_locked_candidate_applies()
    {
        Assert.Null(LockedCandidates.Instance.Find(Board.Empty()));
        Assert.Null(LockedCandidates.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
    }
}
