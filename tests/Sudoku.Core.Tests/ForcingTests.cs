using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class ForcingTests
{
    [Fact]
    public void ForcingChain_eliminates_a_candidate_whose_assumption_contradicts_singles_propagation()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.ForcingSample);
        ITechnique[] catalogTechniques =
        [
            .. TechniqueCatalog.Default.Techniques.Where(technique =>
                technique != ThreeDMedusa.Instance &&
                technique != AlmostLockedSetXz.Instance &&
                technique != AlmostLockedSetChain.Instance &&
                technique != SueDeCoq.Instance),
        ];
        LogicalSolveResult trace = new LogicalSolver(new TechniqueCatalog(catalogTechniques)).Solve(puzzle);
        Assert.True(trace.Solved, trace.StopReason);
        int stepIndex = trace.Steps.ToList().FindIndex(step => step.Technique == ForcingChain.Instance);
        Assert.InRange(stepIndex, 0, trace.Steps.Count - 1);
        TechniqueResult expected = trace.Steps[stepIndex];

        Board before = puzzle.Clone();
        for (int i = 0; i < stepIndex; i++)
        {
            trace.Steps[i].ApplyTo(before);
        }

        string beforeSignature = TestBoards.StateSignature(before);
        TechniqueResult? result = ForcingChain.Instance.Find(before);

        Assert.NotNull(result);
        Assert.Same(ForcingChain.Instance, result.Technique);
        Assert.Equal(beforeSignature, TestBoards.StateSignature(before));
        Assert.Equal(expected.Summary, result.Summary);
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(1, 3)], result.Eliminations);
        Assert.Equal([1], result.FocusCells);
        Assert.Equal([new CandidateRef(1, 3)], result.FocusCandidates);
        Assert.Equal([new CandidateRef(1, 3)], result.HighlightCandidates);
        Assert.Contains("Forcing Chain", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c2 = 3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("contradiction", result.Summary, StringComparison.Ordinal);
        Assert.Contains("Assume r1c2 = 3", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("contradiction", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("row 6", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = before.Clone();
        TechniqueResult repeated = ForcingChain.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(before);
        Assert.False(before.CandidatesAt(1).Contains(3));
        Assert.True(before.CandidatesAt(1).Contains(1));
    }

    [Fact]
    public void ForcingNet_eliminates_a_candidate_whose_branching_contradicts_even_when_a_chain_does_not()
    {
        Board board = PuzzleText.Parse(TestPuzzles.BeyondCatalogueSample);
        string before = TestBoards.StateSignature(board);
        CandidateSet cellCandidatesBefore = board.CandidatesAt(26);

        Assert.Null(ForcingChain.Instance.Find(board));
        TechniqueResult? result = ForcingNet.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(ForcingNet.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(26, 5)], result.Eliminations);
        Assert.Equal([26, 51, 54, 13, 2, 79, 9], result.HighlightCells);
        Assert.Equal([new CandidateRef(26, 5)], result.HighlightCandidates);
        Assert.Equal([26], result.FocusCells);
        Assert.Equal([new CandidateRef(26, 5)], result.FocusCandidates);
        Assert.Contains("Forcing Net", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r3c9 = 5", result.Summary, StringComparison.Ordinal);
        Assert.Contains("branching", result.Summary, StringComparison.Ordinal);
        Assert.Contains("Assume r3c9 = 5", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("contradiction in every branch", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r7c5 has no candidate", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = board.Clone();
        TechniqueResult repeated = ForcingNet.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.Equal(cellCandidatesBefore.Remove(5), board.CandidatesAt(26));
        Assert.False(board.CandidatesAt(26).Contains(5));
    }

    [Fact]
    public void Forcing_techniques_return_null_on_solved_board()
    {
        Board solved = PuzzleText.Parse(TestPuzzles.ClassicSolution);

        Assert.Null(ForcingChain.Instance.Find(solved));
        Assert.Null(ForcingNet.Instance.Find(solved));
    }

    [Fact]
    public void Forcing_techniques_have_the_forcing_tier_and_unique_ranks()
    {
        ITechnique[] techniques = [ForcingChain.Instance, ForcingNet.Instance];

        Assert.All(techniques, technique => Assert.Equal(TechniqueTier.Forcing, technique.Tier));
        Assert.Equal(techniques.Length, techniques.Select(technique => technique.Rank).Distinct().Count());
        Assert.Equal([ForcingChain.Instance, ForcingNet.Instance], techniques.OrderBy(t => t.Rank));
    }
}
