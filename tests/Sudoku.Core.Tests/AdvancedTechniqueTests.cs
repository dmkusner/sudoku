using Sudoku.Core.Model;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class AdvancedTechniqueTests
{
    [Fact]
    public void Als_and_forcing_techniques_are_ordered_before_forcing_chain_and_net()
    {
        ITechnique[] techniques =
        [
            AlmostLockedSetXz.Instance,
            AlmostLockedSetChain.Instance,
            SueDeCoq.Instance,
            ForcingChain.Instance,
            ForcingNet.Instance,
        ];

        Assert.All(techniques, technique => Assert.Equal(TechniqueTier.Forcing, technique.Tier));
        Assert.Equal(
            [AlmostLockedSetXz.Instance, AlmostLockedSetChain.Instance, SueDeCoq.Instance, ForcingChain.Instance, ForcingNet.Instance],
            techniques.OrderBy(technique => technique.Rank));
    }

    [Fact]
    public void Als_xz_does_not_apply_to_an_empty_board()
    {
        Assert.Null(AlmostLockedSetXz.Instance.Find(Board.Empty())?.Summary);
    }

    [Fact]
    public void Als_xz_uses_a_restricted_common_candidate_to_eliminate_a_shared_candidate()
    {
        Board board = CandidateBoard(
            (0, [1, 3]),
            (3, [2, 3]),
            (9, [1, 2]),
            (10, [1, 4]),
            (2, [2, 9]));
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = AlmostLockedSetXz.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(AlmostLockedSetXz.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Equal([new Elimination(2, 2)], result.Eliminations);
        Assert.Contains("ALS-XZ", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Als_chain_links_three_sets_and_eliminates_a_candidate_seeing_both_endpoints()
    {
        Board board = CandidateBoard(
            (0, [1, 2, 3]),
            (1, [1, 3]),
            (9, [1, 4, 5]),
            (10, [1, 5]),
            (13, [2, 4, 6]),
            (14, [4, 6]),
            (4, [2, 7, 9]));
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = AlmostLockedSetChain.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(AlmostLockedSetChain.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Contains(new Elimination(4, 2), result.Eliminations);
        Assert.Contains("ALS Chain", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HighlightCells.Count >= 6);
    }

    [Fact]
    public void Sue_de_coq_eliminates_candidates_from_the_line_and_box_groups()
    {
        Board board = CandidateBoard(
            (0, [1, 2, 3]),
            (1, [2, 3, 4]),
            (3, [1, 2]),
            (9, [3, 4]),
            (4, [1, 9]),
            (18, [3, 9]));
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = SueDeCoq.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(SueDeCoq.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Contains(new Elimination(4, 1), result.Eliminations);
        Assert.Contains(new Elimination(18, 3), result.Eliminations);
        Assert.Contains("Sue de Coq", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Three_d_medusa_finds_an_elimination_across_digit_strong_links()
    {
        Board board = CandidateBoard(
            (0, [1, 2]),
            (10, [2, 3]),
            (20, [1, 3]),
            (2, [1, 7, 9]),
            (11, [1, 7, 9]),
            (4, [1, 7, 9]));
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = ThreeDMedusa.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(ThreeDMedusa.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Contains(new Elimination(2, 1), result.Eliminations);
        Assert.Contains("sees both colors", result.Summary, StringComparison.Ordinal);
        Assert.Equal(2, result.CandidateHighlightGroups.Count);
        Assert.Contains(new CandidateRef(0, 1), result.CandidateHighlightGroups[0].Candidates);
        Assert.Contains(new CandidateRef(20, 1), result.CandidateHighlightGroups[1].Candidates);
        Assert.Contains("3D Medusa", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    private static Board CandidateBoard(params (int Cell, int[] Candidates)[] overrides)
    {
        Board board = Board.Empty();
        Dictionary<int, int[]> candidateOverrides = overrides.ToDictionary(
            item => item.Cell,
            item => item.Candidates);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (candidateOverrides.TryGetValue(cell, out int[]? candidates))
            {
                for (int digit = 1; digit <= 9; digit++)
                {
                    if (!candidates.Contains(digit))
                    {
                        board.EliminateCandidate(cell, digit);
                    }
                }
            }
            else
            {
                for (int digit = 1; digit < 9; digit++)
                {
                    board.EliminateCandidate(cell, digit);
                }
            }
        }

        return board;
    }
}
