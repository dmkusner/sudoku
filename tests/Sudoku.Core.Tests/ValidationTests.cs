using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Tests;

public class ValidationTests
{
    [Fact]
    public void A_valid_partial_puzzle_is_consistent_but_not_complete()
    {
        ValidationReport report = ConsistencyChecker.Check(PuzzleText.Parse(TestPuzzles.Classic));
        Assert.True(report.IsConsistent);
        Assert.Empty(report.Conflicts);
        Assert.False(report.IsComplete);
        Assert.False(report.IsSolved);
    }

    [Fact]
    public void A_valid_complete_solution_is_solved()
    {
        ValidationReport report = ConsistencyChecker.Check(PuzzleText.Parse(TestPuzzles.ClassicSolution));
        Assert.True(report.IsConsistent);
        Assert.Empty(report.Conflicts);
        Assert.True(report.IsComplete);
        Assert.True(report.IsSolved);
    }

    [Fact]
    public void Row_conflict_names_the_row_digit_and_cells()
    {
        Board board = Board.Empty();
        board.PlaceDigit(Board.CellIndex(0, 0), 5);
        board.PlaceDigit(Board.CellIndex(0, 3), 5);

        ValidationReport report = ConsistencyChecker.Check(board);
        Assert.False(report.IsConsistent);
        Conflict conflict = Assert.Single(report.Conflicts);
        Assert.Equal(ConflictKind.Row, conflict.Kind);
        Assert.Equal(0, conflict.HouseIndex);
        Assert.Equal(5, conflict.Digit);
        Assert.Equal(new[] { 0, 3 }, conflict.Cells);
        Assert.Equal("row 1", conflict.House.Name);
    }

    [Fact]
    public void Column_conflict_names_the_column_digit_and_cells()
    {
        Board board = Board.Empty();
        board.PlaceDigit(Board.CellIndex(0, 0), 5);
        board.PlaceDigit(Board.CellIndex(3, 0), 5);

        ValidationReport report = ConsistencyChecker.Check(board);
        Assert.False(report.IsConsistent);
        Conflict conflict = Assert.Single(report.Conflicts);
        Assert.Equal(ConflictKind.Column, conflict.Kind);
        Assert.Equal(0, conflict.HouseIndex);
        Assert.Equal(5, conflict.Digit);
        Assert.Equal(new[] { 0, 27 }, conflict.Cells);
        Assert.Equal("column 1", conflict.House.Name);
    }

    [Fact]
    public void Box_conflict_names_the_box_digit_and_cells()
    {
        Board board = Board.Empty();
        board.PlaceDigit(Board.CellIndex(0, 0), 5);
        board.PlaceDigit(Board.CellIndex(1, 1), 5);

        ValidationReport report = ConsistencyChecker.Check(board);
        Assert.False(report.IsConsistent);
        Conflict conflict = Assert.Single(report.Conflicts);
        Assert.Equal(ConflictKind.Box, conflict.Kind);
        Assert.Equal(0, conflict.HouseIndex);
        Assert.Equal(5, conflict.Digit);
        Assert.Equal(new[] { 0, 10 }, conflict.Cells);
        Assert.Equal("box 1", conflict.House.Name);
    }

    [Fact]
    public void Conflict_reports_all_cells_sharing_the_digit()
    {
        Board board = Board.Empty();
        board.PlaceDigit(Board.CellIndex(0, 0), 5);
        board.PlaceDigit(Board.CellIndex(0, 3), 5);
        board.PlaceDigit(Board.CellIndex(0, 6), 5);

        ValidationReport report = ConsistencyChecker.Check(board);
        Conflict conflict = Assert.Single(report.Conflicts);
        Assert.Equal(ConflictKind.Row, conflict.Kind);
        Assert.Equal(new[] { 0, 3, 6 }, conflict.Cells);
    }

    [Fact]
    public void Duplicated_givens_report_every_affected_house()
    {
        ValidationReport report = ConsistencyChecker.Check(PuzzleText.Parse(TestPuzzles.RowConflict));
        Assert.False(report.IsConsistent);
        Assert.Equal(2, report.Conflicts.Count);
        Assert.Contains(report.Conflicts, c => c.Kind == ConflictKind.Row && c.Digit == 1 && c.Cells.SequenceEqual(new[] { 0, 1 }));
        Assert.Contains(report.Conflicts, c => c.Kind == ConflictKind.Box && c.Digit == 1 && c.Cells.SequenceEqual(new[] { 0, 1 }));
        Assert.DoesNotContain(report.Conflicts, c => c.Kind == ConflictKind.Column);
    }

    [Fact]
    public void A_complete_grid_with_a_duplicate_is_not_a_solution()
    {
        // Put a 3 in r1c1 of the solved grid: it duplicates the 3 in r1c2 and in r9c1.
        string broken = "3" + TestPuzzles.ClassicSolution[1..];
        ValidationReport report = ConsistencyChecker.Check(PuzzleText.Parse(broken));

        Assert.False(report.IsConsistent);
        Assert.True(report.IsComplete);
        Assert.False(report.IsSolved);
        Assert.Contains(report.Conflicts, c => c.Kind == ConflictKind.Row && c.HouseIndex == 0 && c.Digit == 3 && c.Cells.SequenceEqual(new[] { 0, 1 }));
        Assert.Contains(report.Conflicts, c => c.Kind == ConflictKind.Column && c.HouseIndex == 0 && c.Digit == 3 && c.Cells.SequenceEqual(new[] { 0, 72 }));
    }

    [Fact]
    public void A_consistent_but_unsolvable_puzzle_passes_the_checker()
    {
        ValidationReport report = ConsistencyChecker.Check(PuzzleText.Parse(TestPuzzles.UnsolvableConsistent));
        Assert.True(report.IsConsistent);
        Assert.Empty(report.Conflicts);
        Assert.False(report.IsComplete);
        Assert.False(report.IsSolved);
    }
}
