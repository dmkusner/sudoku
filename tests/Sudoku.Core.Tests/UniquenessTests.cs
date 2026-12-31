using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class UniquenessTests
{
    [Fact]
    public void UniqueRectangleType1_removes_the_pair_digits_from_the_guardian_corner()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),      // r1c1
            (2, [1, 2]),      // r1c3
            (27, [1, 2]),     // r4c1
            (29, [1, 2, 3])); // r4c3 guardian
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = UniqueRectangleType1.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType1.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(29, 1), new Elimination(29, 2)], result.Eliminations);
        Assert.Equal([0, 2, 27, 29], result.HighlightCells);
        Assert.Equal([29], result.FocusCells);
        Assert.Equal([new CandidateRef(29, 1), new CandidateRef(29, 2)], result.FocusCandidates);
        Assert.Contains("Unique Rectangle Type 1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{1, 2}", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r4c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r1c1", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(3), board.CandidatesAt(29));
        Assert.Equal(CandidateSet.Of(1, 2), board.CandidatesAt(0));
    }

    [Fact]
    public void UniqueRectangleType1_rejects_rectangles_in_one_box_or_without_three_floor_corners()
    {
        Board allFourPair = TestBoards.WithCandidates(
            (0, [1, 2]), (2, [1, 2]), (27, [1, 2]), (29, [1, 2]));
        Assert.Null(UniqueRectangleType1.Instance.Find(allFourPair));

        Board oneBoxRectangle = TestBoards.WithCandidates(
            (0, [1, 2]), (1, [1, 2]), (9, [1, 2]), (10, [1, 2, 3]));
        Assert.Null(UniqueRectangleType1.Instance.Find(oneBoxRectangle));

        Assert.Null(UniqueRectangleType1.Instance.Find(Board.Empty()));
    }

    [Fact]
    public void UniqueRectangleType2_removes_the_shared_roof_extra_from_common_peers()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),          // r1c1 floor
            (2, [1, 2]),          // r1c3 floor
            (27, [1, 2, 3]),      // r4c1 roof
            (29, [1, 2, 3]),      // r4c3 roof
            (28, [3, 4]));        // r4c2 target
        TestBoards.WithDigitLimitedTo(board, 3, 27, 28, 29);
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = UniqueRectangleType2.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType2.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(28, 3)], result.Eliminations);
        Assert.Equal([0, 2, 27, 29], result.HighlightCells);
        Assert.Equal([28], result.FocusCells);
        Assert.Equal([new CandidateRef(28, 3)], result.FocusCandidates);
        Assert.Contains("Unique Rectangle Type 2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("roofs r4c1 and r4c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r4c2", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(4), board.CandidatesAt(28));
        Assert.Equal(CandidateSet.Of(1, 2, 3), board.CandidatesAt(27));
    }

    [Fact]
    public void UniqueRectangleType2_requires_identical_single_extras_in_both_roofs()
    {
        Board differentExtras = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 4]),
            (28, [3, 4]));
        Assert.Null(UniqueRectangleType2.Instance.Find(differentExtras));

        Board threeFloors = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2]),
            (29, [1, 2, 3]));
        Assert.Null(UniqueRectangleType2.Instance.Find(threeFloors));

        Assert.Null(UniqueRectangleType2.Instance.Find(Board.Empty()));
    }

    [Fact]
    public void UniqueRectangleType3_pair_forms_a_naked_pair_with_a_helper_cell()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),      // r1c1 floor
            (2, [1, 2]),      // r1c3 floor
            (27, [1, 2, 3]),  // r4c1 roof guardian 3
            (29, [1, 2, 4]),  // r4c3 roof guardian 4
            (28, [3, 4]));    // r4c2 helper
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = UniqueRectangleType3.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType3.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal(
            [
                new Elimination(30, 3), new Elimination(30, 4),
                new Elimination(31, 3), new Elimination(31, 4),
                new Elimination(32, 3), new Elimination(32, 4),
                new Elimination(33, 3), new Elimination(33, 4),
                new Elimination(34, 3), new Elimination(34, 4),
                new Elimination(35, 3), new Elimination(35, 4),
            ],
            result.Eliminations);
        Assert.Equal([0, 2, 27, 28, 29], result.HighlightCells);
        Assert.Equal([30, 31, 32, 33, 34, 35], result.FocusCells);
        Assert.Contains("Unique Rectangle Type 3 (pair)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r4c2", result.Summary, StringComparison.Ordinal);
        Assert.Contains("row 4", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{3, 4}", result.Summary, StringComparison.Ordinal);
        Assert.Contains("row 4", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(1, 2, 5, 6, 7, 8, 9), board.CandidatesAt(30));
        Assert.Equal(CandidateSet.Of(1, 2, 3), board.CandidatesAt(27));

        Board again = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 4]),
            (28, [3, 4]));
        Assert.Equal(result.Summary, UniqueRectangleType3.Instance.Find(again)!.Summary);
    }

    [Fact]
    public void UniqueRectangleType3_triple_forms_a_naked_triple_with_two_helper_cells()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 4]),
            (28, [3, 5]),    // r4c2 helper
            (30, [4, 5]));   // r4c4 helper
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = UniqueRectangleType3.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType3.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        IEnumerable<Elimination> expected = from cell in Enumerable.Range(31, 5)
                                            from digit in new[] { 3, 4, 5 }
                                            select new Elimination(cell, digit);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 2, 27, 28, 29, 30], result.HighlightCells);
        Assert.Equal([31, 32, 33, 34, 35], result.FocusCells);
        Assert.Contains("Unique Rectangle Type 3 (triple)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r4c2 and r4c4", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{3, 4, 5}", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(1, 2, 6, 7, 8, 9), board.CandidatesAt(31));
    }

    [Fact]
    public void UniqueRectangleType3_quad_forms_a_naked_quad_with_three_helper_cells()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 4]),
            (28, [3, 5]),    // r4c2 helper
            (30, [4, 6]),    // r4c4 helper
            (31, [5, 6]));   // r4c5 helper
        string before = TestBoards.StateSignature(board);

        TechniqueResult? result = UniqueRectangleType3.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType3.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        IEnumerable<Elimination> expected = from cell in Enumerable.Range(32, 4)
                                            from digit in new[] { 3, 4, 5, 6 }
                                            select new Elimination(cell, digit);
        Assert.Equal(expected, result.Eliminations);
        Assert.Equal([0, 2, 27, 28, 29, 30, 31], result.HighlightCells);
        Assert.Equal([32, 33, 34, 35], result.FocusCells);
        Assert.Contains("Unique Rectangle Type 3 (quad)", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r4c2, r4c4 and r4c5", result.Summary, StringComparison.Ordinal);
        Assert.Contains("{3, 4, 5, 6}", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(1, 2, 7, 8, 9), board.CandidatesAt(32));
    }

    [Fact]
    public void UniqueRectangleType3_returns_null_without_a_matching_helper_subset()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 4]),
            (28, [3, 5]));

        Assert.Null(UniqueRectangleType3.Instance.Find(board));
        Assert.Null(UniqueRectangleType3.Instance.Find(Board.Empty()));
    }

    [Fact]
    public void UniqueRectangleType4_removes_the_other_pair_digit_when_one_is_confined_to_the_roofs()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),      // r1c1 floor
            (2, [1, 2]),      // r1c3 floor
            (27, [1, 2, 3]),  // r4c1 roof
            (29, [1, 2, 3])); // r4c3 roof
        foreach (int cell in new[] { 28, 30, 31, 32, 33, 34, 35 })
        {
            board.EliminateCandidate(cell, 1); // digit 1 is confined to the two roofs in row 4
        }

        string before = TestBoards.StateSignature(board);
        TechniqueResult? result = UniqueRectangleType4.Instance.Find(board);

        Assert.NotNull(result);
        Assert.Same(UniqueRectangleType4.Instance, result.Technique);
        Assert.Equal(before, TestBoards.StateSignature(board));
        Assert.Empty(result.Placements);
        Assert.Equal([new Elimination(27, 2), new Elimination(29, 2)], result.Eliminations);
        Assert.Equal([0, 2, 27, 29], result.HighlightCells);
        Assert.Equal([27, 29], result.FocusCells);
        Assert.Equal([new CandidateRef(27, 2), new CandidateRef(29, 2)], result.FocusCandidates);
        Assert.Contains("Unique Rectangle Type 4", result.Summary, StringComparison.Ordinal);
        Assert.Contains("1 is confined to roof cells r4c1 and r4c3", result.Summary, StringComparison.Ordinal);
        Assert.Contains("removes 2", result.Summary, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        result.ApplyTo(board);
        Assert.Equal(CandidateSet.Of(1, 3), board.CandidatesAt(27));
        Assert.Equal(CandidateSet.Of(1, 3), board.CandidatesAt(29));
    }

    [Fact]
    public void UniqueRectangleType4_requires_the_digit_to_be_confined_in_a_common_house()
    {
        Board board = TestBoards.WithCandidates(
            (0, [1, 2]),
            (2, [1, 2]),
            (27, [1, 2, 3]),
            (29, [1, 2, 3]),
            (30, [1, 4])); // extra 1 in row 4 leaves digit 1 unconfined
        Assert.Null(UniqueRectangleType4.Instance.Find(board));

        Assert.Null(UniqueRectangleType4.Instance.Find(Board.Empty()));
    }

    [Fact]
    public void BugPlusOne_places_the_extra_digit_in_the_trivalue_cell()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.UniquenessSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        Assert.True(trace.Solved, trace.StopReason);
        int stepIndex = trace.Steps.ToList().FindIndex(step => step.Technique == BugPlusOne.Instance);
        Assert.InRange(stepIndex, 0, trace.Steps.Count - 1);
        TechniqueResult expected = trace.Steps[stepIndex];

        Board before = puzzle.Clone();
        for (int i = 0; i < stepIndex; i++)
        {
            trace.Steps[i].ApplyTo(before);
        }

        string beforeSignature = TestBoards.StateSignature(before);
        TechniqueResult? result = BugPlusOne.Instance.Find(before);

        Assert.NotNull(result);
        Assert.Same(BugPlusOne.Instance, result.Technique);
        Assert.Equal(beforeSignature, TestBoards.StateSignature(before));
        Assert.Equal(expected.Summary, result.Summary);
        Assert.Equal(expected.Placements, result.Placements);
        Assert.Equal([new Placement(67, 3)], result.Placements);
        Assert.Empty(result.Eliminations);
        Assert.Equal([67], result.HighlightCells);
        Assert.Equal([new CandidateRef(67, 3)], result.HighlightCandidates);
        Assert.Equal([67], result.FocusCells);
        Assert.Equal([new CandidateRef(67, 3)], result.FocusCandidates);
        Assert.Contains("BUG+1", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r8c5", result.Summary, StringComparison.Ordinal);
        Assert.Contains("r8c5 = 3", result.Explanation, StringComparison.Ordinal);
        Assert.True(result.HasEffect);

        Board again = before.Clone();
        Assert.Equal(result.Summary, BugPlusOne.Instance.Find(again)!.Summary);

        result.ApplyTo(before);
        Assert.Equal(3, before.ValueAt(67));
        Assert.Equal(CandidateSet.None, before.CandidatesAt(67));
    }

    [Fact]
    public void BugPlusOne_returns_null_without_a_bug_plus_one_pattern()
    {
        Assert.Null(BugPlusOne.Instance.Find(Board.Empty()));
        Assert.Null(BugPlusOne.Instance.Find(PuzzleText.Parse(TestPuzzles.ClassicSolution)));
        Assert.Null(BugPlusOne.Instance.Find(PuzzleText.Parse(TestPuzzles.Classic)));
    }

    [Fact]
    public void Uniqueness_techniques_have_unique_ranks_and_expected_tier()
    {
        ITechnique[] techniques =
        [
            UniqueRectangleType1.Instance,
            UniqueRectangleType2.Instance,
            UniqueRectangleType3.Instance,
            UniqueRectangleType4.Instance,
            BugPlusOne.Instance,
        ];

        Assert.All(techniques, technique => Assert.Equal(TechniqueTier.Uniqueness, technique.Tier));
        Assert.Equal(techniques.Length, techniques.Select(technique => technique.Rank).Distinct().Count());
        Assert.Equal(techniques.OrderBy(technique => technique.Rank), techniques);
    }
}
