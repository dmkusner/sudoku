using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class ColoringTests
{
    [Fact]
    public void SimpleColors_color_wrap_removes_all_candidates_of_the_conflicting_color()
    {
        Board board = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 10);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = SimpleColors.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(SimpleColors.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(0, 1), new Elimination(10, 1)], result.Eliminations);
        Assert.Equal([0, 1, 10], result.HighlightCells);
        Assert.Equal(
            [new CandidateRef(0, 1), new CandidateRef(1, 1), new CandidateRef(10, 1)],
            result.HighlightCandidates);
        Assert.Equal(2, result.CandidateHighlightGroups.Count);
        Assert.Contains(new CandidateRef(0, 1), result.CandidateHighlightGroups[0].Candidates);
        Assert.Contains(new CandidateRef(1, 1), result.CandidateHighlightGroups[1].Candidates);
        Assert.Equal([0, 10], result.FocusCells);
        Assert.Equal([new CandidateRef(0, 1), new CandidateRef(10, 1)], result.FocusCandidates);
        Assert.Contains("Simple Colors", result.Summary, StringComparison.Ordinal);
        Assert.Contains("first color", result.Summary, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r2c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("conjugate links", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("box 1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 10);
        TechniqueResult repeated = SimpleColors.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(0).Contains(1));
        Assert.False(board.CandidatesAt(10).Contains(1));
        Assert.True(board.CandidatesAt(1).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(2));
    }

    [Fact]
    public void SimpleColors_color_trap_removes_a_candidate_seeing_both_colors()
    {
        Board board = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 11);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = SimpleColors.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(SimpleColors.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(11, 1)], result.Eliminations);
        Assert.Equal([0, 1], result.HighlightCells);
        Assert.Equal([new CandidateRef(0, 1), new CandidateRef(1, 1)], result.HighlightCandidates);
        Assert.Equal([11], result.FocusCells);
        Assert.Equal([new CandidateRef(11, 1)], result.FocusCandidates);
        Assert.Contains("Simple Colors", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r2c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("sees both colors", result.Summary, StringComparison.Ordinal);
        Assert.Contains("both colors", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(11).Contains(1));
        Assert.True(board.CandidatesAt(0).Contains(1));
        Assert.True(board.CandidatesAt(1).Contains(1));
        Assert.True(board.CandidatesAt(11).Contains(2));
    }

    [Fact]
    public void FishyCycle_removes_a_candidate_that_sees_both_parities_of_a_loop()
    {
        Board board = TestBoards.WithOnlyDigitCandidates(1, 0, 3, 9, 12, 19);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = FishyCycle.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(FishyCycle.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(19, 1)], result.Eliminations);
        Assert.Equal([0, 3, 12, 9], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(3, 1),
                new CandidateRef(12, 1),
                new CandidateRef(9, 1),
            ],
            result.HighlightCandidates);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(12, 1),
            ],
            result.CandidateHighlightGroups[0].Candidates);
        Assert.Equal(
            [
                new CandidateRef(3, 1),
                new CandidateRef(9, 1),
            ],
            result.CandidateHighlightGroups[1].Candidates);
        Assert.Equal([19], result.FocusCells);
        Assert.Equal([new CandidateRef(19, 1)], result.FocusCandidates);
        Assert.Contains("Fishy Cycle", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r3c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("both parities", result.Summary, StringComparison.Ordinal);
        Assert.Contains("closed strong/weak loop", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r3c2", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = TestBoards.WithOnlyDigitCandidates(1, 0, 3, 9, 12, 19);
        TechniqueResult repeated = FishyCycle.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(19).Contains(1));
        foreach (int cell in new[] { 0, 3, 9, 12 })
        {
            Assert.True(board.CandidatesAt(cell).Contains(1));
        }

        Assert.True(board.CandidatesAt(19).Contains(2));
    }

    [Fact]
    public void Coloring_techniques_return_null_when_no_pattern_exists()
    {
        ITechnique[] techniques = [SimpleColors.Instance, FishyCycle.Instance, ThreeDMedusa.Instance];
        Board empty = Board.Empty();
        Board solved = PuzzleText.Parse(TestPuzzles.ClassicSolution);
        Board singleCandidate = TestBoards.WithOnlyDigitCandidates(1, 0);
        Board twoCandidates = TestBoards.WithOnlyDigitCandidates(1, 0, 1);
        Board shortPath = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 10);

        foreach (ITechnique technique in techniques)
        {
            Assert.Null(technique.Find(empty));
            Assert.Null(technique.Find(solved));
            Assert.Null(technique.Find(singleCandidate));
            Assert.Null(technique.Find(twoCandidates));
        }

        // FishyCycle needs at least four candidates to form a loop; this three-cell path
        // is still a Simple Colors wrap, covered by the positive test above.
        Assert.Null(FishyCycle.Instance.Find(shortPath));
    }

    [Fact]
    public void Coloring_techniques_have_the_coloring_tier_and_unique_ranks()
    {
        ITechnique[] techniques = [SimpleColors.Instance, FishyCycle.Instance, ThreeDMedusa.Instance];

        Assert.All(techniques, technique => Assert.Equal(TechniqueTier.Coloring, technique.Tier));
        Assert.Equal(techniques.Length, techniques.Select(technique => technique.Rank).Distinct().Count());
        Assert.Equal([SimpleColors.Instance, FishyCycle.Instance, ThreeDMedusa.Instance], techniques.OrderBy(t => t.Rank));
    }
}
