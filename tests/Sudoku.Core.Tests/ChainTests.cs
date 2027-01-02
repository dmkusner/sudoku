using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class ChainTests
{
    [Fact]
    public void XChain_eliminates_the_digit_from_a_cell_seeing_both_endpoints()
    {
        Board board = TestBoards.WithOnlyDigitCandidates(1, 0, 2, 3, 18, 21);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = XChain.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(XChain.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(2, 1)], result.Eliminations);
        Assert.Equal([0, 18, 21, 3], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(18, 1),
                new CandidateRef(21, 1),
                new CandidateRef(3, 1),
            ],
            result.HighlightCandidates);
        Assert.Equal([2], result.FocusCells);
        Assert.Equal([new CandidateRef(2, 1)], result.FocusCandidates);
        Assert.Contains("X-Chain", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c4", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("strong/weak chain", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r1c4", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = TestBoards.WithOnlyDigitCandidates(1, 0, 2, 3, 18, 21);
        TechniqueResult repeated = XChain.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(2).Contains(1));
        foreach (int cell in new[] { 0, 3, 18, 21 })
        {
            Assert.True(board.CandidatesAt(cell).Contains(1));
        }

        Assert.True(board.CandidatesAt(2).Contains(2));
    }

    [Fact]
    public void XYChain_uses_a_bivalue_cell_chain_to_eliminate_the_endpoint_digit()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),   // r1c1 endpoint
            (1, [2, 3]),   // r1c2 middle
            (10, [1, 3]),  // r2c2 endpoint
            (2, [1, 4]));  // r1c3 target
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = XYChain.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(XYChain.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal(
            [
                new Elimination(2, 1),
                new Elimination(9, 1),
                new Elimination(11, 1),
                new Elimination(18, 1),
                new Elimination(19, 1),
                new Elimination(20, 1),
            ],
            result.Eliminations);
        Assert.Equal([0, 1, 10], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(0, 2),
                new CandidateRef(1, 2),
                new CandidateRef(1, 3),
                new CandidateRef(10, 1),
                new CandidateRef(10, 3),
            ],
            result.HighlightCandidates);
        Assert.Equal([2, 9, 11, 18, 19, 20], result.FocusCells);
        Assert.Equal(
            [
                new CandidateRef(2, 1),
                new CandidateRef(9, 1),
                new CandidateRef(11, 1),
                new CandidateRef(18, 1),
                new CandidateRef(19, 1),
                new CandidateRef(20, 1),
            ],
            result.FocusCandidates);
        Assert.Contains("XY-Chain", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1, r1c2 and r2c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("bivalue cells", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("r2c2", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = TestBoards.WithCandidates(
            (0, [1, 2]),
            (1, [2, 3]),
            (10, [1, 3]),
            (2, [1, 4]));
        TechniqueResult repeated = XYChain.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(4), board.CandidatesAt(2));
        Assert.False(board.CandidatesAt(9).Contains(1));
        Assert.True(board.CandidatesAt(9).Contains(2));
        Assert.Equal(CandidateSet.Of(1, 2), board.CandidatesAt(0));
        Assert.Equal(CandidateSet.Of(2, 3), board.CandidatesAt(1));
        Assert.Equal(CandidateSet.Of(1, 3), board.CandidatesAt(10));
    }

    [Fact]
    public void AlternatingInferenceChain_eliminates_a_candidate_weakly_linked_to_both_endpoints()
    {
        Board board = TestBoards.WithOnlyDigitCandidates(1, 0, 2, 3, 18, 21);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = AlternatingInferenceChain.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(AlternatingInferenceChain.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(2, 1)], result.Eliminations);
        Assert.Equal([0, 18, 21, 3], result.HighlightCells);
        Assert.Equal(
            [
                new CandidateRef(0, 1),
                new CandidateRef(18, 1),
                new CandidateRef(21, 1),
                new CandidateRef(3, 1),
            ],
            result.HighlightCandidates);
        Assert.Equal([2], result.FocusCells);
        Assert.Equal([new CandidateRef(2, 1)], result.FocusCandidates);
        Assert.Contains("Alternating Inference Chain", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1(1)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c4(1)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("alternating chain", result.Explanation, StringComparison.Ordinal);
        Assert.Contains("weakly linked to both endpoints", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = TestBoards.WithOnlyDigitCandidates(1, 0, 2, 3, 18, 21);
        TechniqueResult repeated = AlternatingInferenceChain.Instance.Find(again)!;
        Assert.Equal(result.Summary, repeated.Summary);
        Assert.Equal(result.Eliminations, repeated.Eliminations);

        result.ApplyTo(board);
        Assert.False(board.CandidatesAt(2).Contains(1));
        Assert.True(board.CandidatesAt(2).Contains(2));
        Assert.True(board.CandidatesAt(0).Contains(1));
    }

    [Fact]
    public void Chain_techniques_return_null_when_no_chain_applies()
    {
        ITechnique[] techniques =
        [
            XChain.Instance,
            XYChain.Instance,
            AlternatingInferenceChain.Instance,
        ];
        Board empty = Board.Empty();
        Board solved = PuzzleText.Parse(TestPuzzles.ClassicSolution);
        Board shortDigitPath = TestBoards.WithOnlyDigitCandidates(1, 0, 1, 10);

        foreach (ITechnique technique in techniques)
        {
            Assert.Null(technique.Find(empty));
            Assert.Null(technique.Find(solved));
        }

        Assert.Null(XChain.Instance.Find(shortDigitPath));
        Assert.Null(AlternatingInferenceChain.Instance.Find(shortDigitPath));
    }

    [Fact]
    public void Chain_techniques_have_the_chains_tier_and_unique_ranks()
    {
        ITechnique[] techniques =
        [
            XChain.Instance,
            XYChain.Instance,
            AlternatingInferenceChain.Instance,
        ];

        Assert.All(techniques, technique => Assert.Equal(TechniqueTier.Chains, technique.Tier));
        Assert.Equal(techniques.Length, techniques.Select(technique => technique.Rank).Distinct().Count());
        Assert.Equal(
            [
                XChain.Instance,
                XYChain.Instance,
                AlternatingInferenceChain.Instance,
            ],
            techniques.OrderBy(technique => technique.Rank));
    }
}
