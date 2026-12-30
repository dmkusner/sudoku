using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class TechniqueTests
{
    [Fact]
    public void Naked_single_finds_a_cell_with_one_candidate()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Row1Blanked);

        TechniqueResult? result = NakedSingle.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(NakedSingle.Instance, result.Technique);
        Assert.Equal(new Placement(0, 5), Assert.Single(result.Placements));
        Assert.Empty(result.Eliminations);
        Assert.Equal(new[] { 0 }, result.FocusCells);
        Assert.Equal(new[] { new CandidateRef(0, 5) }, result.FocusCandidates);
        Assert.Contains("r1c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("5", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        // Evidence: the cell itself plus its filled peers (those exclude the other digits).
        Assert.Equal(0, result.HighlightCells[0]);
        Assert.Equal(result.HighlightCells.Count, result.HighlightCells.Distinct().Count());
        Assert.All(result.HighlightCells, cell => Assert.True(cell == 0 || Peers.Of(0).Contains(cell)));
        Assert.All(Peers.Of(0), peer => Assert.Equal(!board.IsEmpty(peer), result.HighlightCells.Contains(peer)));
    }

    [Fact]
    public void Naked_single_returns_null_when_no_cell_has_exactly_one_candidate()
    {
        Assert.Null(NakedSingle.Instance.Find(Board.Empty()));
        Assert.Null(NakedSingle.Instance.Find(PuzzleText.Parse(TestPuzzles.SevensHiddenSingle)));
        Assert.Null(NakedSingle.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
    }

    [Fact]
    public void Hidden_single_finds_the_only_cell_for_a_digit_in_a_house()
    {
        Board board = PuzzleText.Parse(TestPuzzles.SevensHiddenSingle);

        TechniqueResult? result = HiddenSingle.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(HiddenSingle.Instance, result.Technique);
        Assert.Equal(new Placement(26, 7), Assert.Single(result.Placements));
        Assert.Empty(result.Eliminations);
        Assert.Equal(new[] { 26 }, result.FocusCells);
        Assert.Equal(new[] { new CandidateRef(26, 7) }, result.FocusCandidates);
        Assert.Equal(Units.Rows[2].Cells, result.HighlightCells);
        Assert.Equal(new[] { new CandidateRef(26, 7) }, result.HighlightCandidates);
        Assert.Contains("row 3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r3c9", result.Summary, StringComparison.Ordinal);
        Assert.Contains("row 3", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r3c9", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Hidden_single_returns_null_when_every_digit_has_multiple_positions()
    {
        Assert.Null(HiddenSingle.Instance.Find(Board.Empty()));
        Assert.Null(HiddenSingle.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
    }

    [Fact]
    public void Finding_is_pure_and_applying_updates_values_and_candidates()
    {
        Board board = PuzzleText.Parse(TestPuzzles.SevensHiddenSingle);
        string before = PuzzleText.Format(board);

        TechniqueResult result = HiddenSingle.Instance.Find(board)!;
        Assert.Equal(before, PuzzleText.Format(board));

        result.ApplyTo(board);
        Assert.Equal(7, board.ValueAt(26));
        Assert.Equal(CandidateSet.None, board.CandidatesAt(26));
        foreach (int peer in Peers.Of(26))
        {
            Assert.False(board.CandidatesAt(peer).Contains(7));
        }

        // All nine 7s are placed now, so no single of either kind remains.
        Assert.Null(HiddenSingle.Instance.Find(board));
        Assert.Null(NakedSingle.Instance.Find(board));
    }

    [Fact]
    public void Applying_a_naked_single_removes_the_digit_from_peers()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Row1Blanked);
        TechniqueResult result = NakedSingle.Instance.Find(board)!;

        result.ApplyTo(board);

        Assert.Equal(5, board.ValueAt(0));
        Assert.Equal(CandidateSet.None, board.CandidatesAt(0));
        foreach (int peer in Peers.Of(0))
        {
            Assert.False(board.CandidatesAt(peer).Contains(5));
        }
    }
}
