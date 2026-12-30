using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class SubsetTests
{
    [Fact]
    public void Naked_pair_eliminates_both_digits_from_the_rest_of_the_house()
    {
        Board board = TestBoards.WithCandidates((0, [1, 2]), (1, [1, 2]));

        TechniqueResult? result = NakedPair.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(NakedPair.Instance, result.Technique);
        Assert.Empty(result.Placements);
        IEnumerable<Elimination> expected = from cell in Enumerable.Range(2, 7)
                                            from digit in new[] { 1, 2 }
                                            select new Elimination(cell, digit);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 1], result.HighlightCells);
        Assert.Equal(
            [new CandidateRef(0, 1), new CandidateRef(0, 2), new CandidateRef(1, 1), new CandidateRef(1, 2)],
            result.HighlightCandidates);
        Assert.Equal(Enumerable.Range(2, 7), result.FocusCells);
        Assert.Equal(expected.Select(e => new CandidateRef(e.CellIndex, e.Digit)), result.FocusCandidates);
        Assert.Contains("naked pair", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("row 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{1, 2}", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1 and r1c2", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Naked_pair_accepts_two_cells_with_the_same_two_candidates_but_not_a_shared_digit()
    {
        // r1c1 = {1,2}, r1c2 = {2,3}: together they contain three digits, not two.
        Board notAPair = TestBoards.WithCandidates((0, [1, 2]), (1, [2, 3]));
        Assert.Null(NakedPair.Instance.Find(notAPair));

        // r1c1 = {1,2}, r1c2 = {1,2}: a genuine pair even though both cells hold the same set.
        Board pair = TestBoards.WithCandidates((0, [1, 2]), (1, [1, 2]));
        TechniqueResult? result = NakedPair.Instance.Find(pair);
        Assert.NotNull(result);
        Assert.Contains(new Elimination(2, 1), result.Eliminations);
        Assert.Contains(new Elimination(2, 2), result.Eliminations);
    }

    [Fact]
    public void Naked_triple_eliminates_three_digits_from_the_rest_of_the_house()
    {
        Board board = TestBoards.WithCandidates((0, [1, 2]), (1, [2, 3]), (2, [1, 3]));

        TechniqueResult? result = NakedTriple.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(NakedTriple.Instance, result.Technique);
        IEnumerable<Elimination> expected = from cell in Enumerable.Range(3, 6)
                                            from digit in new[] { 1, 2, 3 }
                                            select new Elimination(cell, digit);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 1, 2], result.HighlightCells);
        Assert.Equal(Enumerable.Range(3, 6), result.FocusCells);
        Assert.Contains("naked triple", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("{1, 2, 3}", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1, r1c2 and r1c3", result.Explanation, StringComparison.Ordinal);
    }

    [Fact]
    public void Naked_quad_eliminates_four_digits_from_the_rest_of_the_house()
    {
        Board board = TestBoards.WithCandidates((0, [1, 2]), (1, [2, 3]), (2, [3, 4]), (3, [1, 4]));

        TechniqueResult? result = NakedQuad.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(NakedQuad.Instance, result.Technique);
        IEnumerable<Elimination> expected = from cell in Enumerable.Range(4, 5)
                                            from digit in new[] { 1, 2, 3, 4 }
                                            select new Elimination(cell, digit);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 1, 2, 3], result.HighlightCells);
        Assert.Equal(Enumerable.Range(4, 5), result.FocusCells);
        Assert.Contains("naked quad", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("{1, 2, 3, 4}", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Hidden_pair_eliminates_other_candidates_from_the_two_cells()
    {
        // Row 1: r1c1 = {2,3,4,7}, r1c2 = {2,4,5,7}; digits 4 and 7 only appear in those two cells.
        Board board = TestBoards.WithExcluded(
            (0, [1, 5, 6, 8, 9]),
            (1, [1, 3, 6, 8, 9]),
            (2, [4, 7]), (3, [4, 7]), (4, [4, 7]), (5, [4, 7]), (6, [4, 7]), (7, [4, 7]), (8, [4, 7]));

        TechniqueResult? result = HiddenPair.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(HiddenPair.Instance, result.Technique);
        Assert.Empty(result.Placements);
        Assert.Equal(
            [new Elimination(0, 2), new Elimination(0, 3), new Elimination(1, 2), new Elimination(1, 5)],
            result.Eliminations);
        Assert.Equal([0, 1], result.HighlightCells);
        Assert.Equal(
            [new CandidateRef(0, 4), new CandidateRef(0, 7), new CandidateRef(1, 4), new CandidateRef(1, 7)],
            result.HighlightCandidates);
        Assert.Equal([0, 1], result.FocusCells);
        Assert.Equal(
            [new CandidateRef(0, 2), new CandidateRef(0, 3), new CandidateRef(1, 2), new CandidateRef(1, 5)],
            result.FocusCandidates);
        Assert.Contains("hidden pair", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("row 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{4, 7}", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1 and r1c2", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);
    }

    [Fact]
    public void Hidden_triple_eliminates_other_candidates_from_the_three_cells()
    {
        // Row 1: r1c1 = {1,4,5}, r1c2 = {2,5,6}, r1c3 = {3,4,6}; digits 4, 5, 6 only appear in those three cells.
        Board board = TestBoards.WithExcluded(
            (0, [2, 3, 6, 7, 8, 9]),
            (1, [1, 3, 4, 7, 8, 9]),
            (2, [1, 2, 5, 7, 8, 9]),
            (3, [4, 5, 6]), (4, [4, 5, 6]), (5, [4, 5, 6]), (6, [4, 5, 6]), (7, [4, 5, 6]), (8, [4, 5, 6]));

        TechniqueResult? result = HiddenTriple.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(HiddenTriple.Instance, result.Technique);
        Assert.Equal([new Elimination(0, 1), new Elimination(1, 2), new Elimination(2, 3)], result.Eliminations);
        Assert.Equal([0, 1, 2], result.HighlightCells);
        Assert.Contains("hidden triple", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("{4, 5, 6}", result.Summary, StringComparison.Ordinal);
        Assert.Null(HiddenPair.Instance.Find(board));
    }

    [Fact]
    public void Hidden_quad_eliminates_other_candidates_from_the_four_cells()
    {
        // Row 1: r1c1 = {1,4,5}, r1c2 = {2,5,6}, r1c3 = {3,6,7}, r1c4 = {4,7};
        // digits 4, 5, 6, 7 only appear in those four cells.
        Board board = TestBoards.WithExcluded(
            (0, [2, 3, 6, 7, 8, 9]),
            (1, [1, 3, 4, 7, 8, 9]),
            (2, [1, 2, 4, 5, 8, 9]),
            (3, [1, 2, 3, 5, 6, 8, 9]),
            (4, [4, 5, 6, 7]), (5, [4, 5, 6, 7]), (6, [4, 5, 6, 7]), (7, [4, 5, 6, 7]), (8, [4, 5, 6, 7]));

        TechniqueResult? result = HiddenQuad.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(HiddenQuad.Instance, result.Technique);
        Assert.Equal([new Elimination(0, 1), new Elimination(1, 2), new Elimination(2, 3)], result.Eliminations);
        Assert.Equal([0, 1, 2, 3], result.HighlightCells);
        Assert.Contains("hidden quad", result.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("{4, 5, 6, 7}", result.Summary, StringComparison.Ordinal);
        Assert.Null(HiddenTriple.Instance.Find(board));
    }

    [Fact]
    public void Applying_a_naked_subset_step_removes_only_the_listed_candidates()
    {
        Board board = TestBoards.WithCandidates((0, [1, 2]), (1, [1, 2]));
        TechniqueResult result = NakedPair.Instance.Find(board)!;

        Assert.True(board.CandidatesAt(2).Contains(1)); // Find is pure

        result.ApplyTo(board);

        foreach (int cell in Enumerable.Range(2, 7))
        {
            Assert.False(board.CandidatesAt(cell).Contains(1));
            Assert.False(board.CandidatesAt(cell).Contains(2));
            Assert.True(board.CandidatesAt(cell).Contains(3));
        }

        Assert.Equal(CandidateSet.Of(1, 2), board.CandidatesAt(0));
        Assert.Equal(CandidateSet.Of(1, 2), board.CandidatesAt(1));
        Assert.True(board.IsEmpty(0));
    }

    [Fact]
    public void Applying_a_hidden_subset_step_removes_only_the_listed_candidates()
    {
        Board board = TestBoards.WithExcluded(
            (0, [1, 5, 6, 8, 9]),
            (1, [1, 3, 6, 8, 9]),
            (2, [4, 7]), (3, [4, 7]), (4, [4, 7]), (5, [4, 7]), (6, [4, 7]), (7, [4, 7]), (8, [4, 7]));
        TechniqueResult result = HiddenPair.Instance.Find(board)!;

        result.ApplyTo(board);

        Assert.Equal(CandidateSet.Of(4, 7), board.CandidatesAt(0));
        Assert.Equal(CandidateSet.Of(4, 7), board.CandidatesAt(1));
        Assert.Equal(CandidateSet.Of(1, 2, 3, 5, 6, 8, 9), board.CandidatesAt(2));
    }

    [Fact]
    public void Subset_techniques_return_null_when_no_subset_applies()
    {
        ITechnique[] techniques =
        [
            NakedPair.Instance,
            HiddenPair.Instance,
            NakedTriple.Instance,
            HiddenTriple.Instance,
            NakedQuad.Instance,
            HiddenQuad.Instance,
        ];
        Board empty = Board.Empty();
        Board solved = PuzzleText.Parse(TestPuzzles.ClassicSolution);

        foreach (ITechnique technique in techniques)
        {
            Assert.Null(technique.Find(empty));
            Assert.Null(technique.Find(solved));
        }
    }

    [Fact]
    public void Generated_subsets_sample_needs_a_subset_technique_and_solves_to_its_solution()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.SubsetsSample);

        LogicalSolveResult result = new LogicalSolver().Solve(puzzle);

        Assert.True(result.Solved);
        Assert.Contains(result.Steps, step => step.Technique.Tier == TechniqueTier.Subsets);
        Assert.DoesNotContain(result.Steps, step => step.Technique.Tier > TechniqueTier.Subsets);
        Assert.Equal(TestPuzzles.SubsetsSampleSolution, PuzzleText.Format(result.Board));
    }

    [Fact]
    public void Generated_locked_candidates_sample_needs_locked_candidates_and_solves_to_its_solution()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);

        LogicalSolveResult result = new LogicalSolver().Solve(puzzle);

        Assert.True(result.Solved);
        Assert.Contains(result.Steps, step => step.Technique.Id == "locked-candidates");
        Assert.DoesNotContain(result.Steps, step => step.Technique.Tier > TechniqueTier.Intersections);
        Assert.Equal(TestPuzzles.LockedCandidatesSampleSolution, PuzzleText.Format(result.Board));
    }
}
