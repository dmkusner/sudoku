using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class LogicalSolverTests
{
    [Fact]
    public void Default_catalog_is_ordered_simplest_first()
    {
        var techniques = TechniqueCatalog.Default.Techniques;

        Assert.Equal(
            [
                "naked-single",
                "hidden-single",
                "locked-candidates",
                "naked-pair",
                "hidden-pair",
                "naked-triple",
                "hidden-triple",
                "naked-quad",
                "hidden-quad",
                "unique-rectangle-type-1",
                "unique-rectangle-type-2",
                "unique-rectangle-type-3",
                "unique-rectangle-type-4",
                "bug-plus-one",
                "x-wing",
                "swordfish",
                "jellyfish",
                "finned-fish",
                "sashimi-fish",
                "xy-wing",
                "xyz-wing",
                "simple-colors",
                "fishy-cycle",
                "3d-medusa",
                "x-chain",
                "xy-chain",
                "alternating-inference-chain",
                "almost-locked-set-xz",
                "almost-locked-set-chain",
                "sue-de-coq",
                "forcing-chain",
                "forcing-net",
            ],
            techniques.Select(t => t.Id));
        Assert.Equal(techniques.OrderBy(t => t.Rank), techniques);
        Assert.Equal(techniques.Count, techniques.Select(t => t.Id).Distinct().Count());
        Assert.Equal(techniques.Count, techniques.Select(t => t.Rank).Distinct().Count());
    }

    [Fact]
    public void Catalog_sorts_by_rank_and_rejects_duplicate_ranks()
    {
        StubTechnique high = new("high", 300, (_, _) => null);
        StubTechnique low = new("low", 100, (_, _) => null);
        StubTechnique mid = new("mid", 200, (_, _) => null);

        var catalog = new TechniqueCatalog([high, low, mid]);

        Assert.Equal(new[] { "low", "mid", "high" }, catalog.Techniques.Select(t => t.Id));
        Assert.Throws<ArgumentException>(() => new TechniqueCatalog(
        [
            new StubTechnique("a", 100, (_, _) => null),
            new StubTechnique("b", 100, (_, _) => null),
        ]));
    }

    [Fact]
    public void FindNextStep_prefers_the_lowest_ranked_technique_that_applies()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Row1Blanked);
        StubTechnique silentLow = new("silent-low", 100, (_, _) => null);
        StubTechnique activeMid = new("active-mid", 200, (_, t) => ResultFor(t, 0, 5));
        StubTechnique activeHigh = new("active-high", 300, (_, t) => ResultFor(t, 2, 4));
        var solver = new LogicalSolver(new TechniqueCatalog([activeHigh, activeMid, silentLow]));

        TechniqueResult? step = solver.FindNextStep(board);

        Assert.NotNull(step);
        Assert.Equal("active-mid", step.Technique.Id);
        Assert.Equal(new Placement(0, 5), Assert.Single(step.Placements));
    }

    [Fact]
    public void Solve_applies_naked_singles_step_by_step_and_replays_cleanly()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.Row1Blanked);
        string before = PuzzleText.Format(puzzle);

        LogicalSolveResult result = new LogicalSolver().Solve(puzzle);

        Assert.True(result.Solved);
        Assert.Null(result.StopReason);
        Assert.Equal(9, result.Steps.Count);
        Assert.All(result.Steps, step => Assert.IsType<NakedSingle>(step.Technique));
        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(result.Board));
        Assert.Equal(before, PuzzleText.Format(puzzle)); // input untouched

        Board replay = puzzle.Clone();
        foreach (TechniqueResult step in result.Steps)
        {
            step.ApplyTo(replay);
        }

        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(replay));
    }

    [Fact]
    public void Solve_classic_puzzle_uses_only_singles_and_matches_the_known_solution()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(PuzzleText.Parse(TestPuzzles.Classic));

        Assert.True(result.Solved, result.StopReason);
        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(result.Board));
        Assert.Equal(51, result.Steps.Count); // 81 cells minus 30 givens
        Assert.All(result.Steps, step =>
        {
            Assert.Contains(step.Technique.Id, new[] { "naked-single", "hidden-single" });
            Assert.True(step.HasEffect);
            Assert.NotEmpty(step.Placements);
            Assert.False(string.IsNullOrWhiteSpace(step.Summary));
            Assert.False(string.IsNullOrWhiteSpace(step.Explanation));
        });
    }

    [Fact]
    public void Solve_already_solved_board_takes_no_steps()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(PuzzleText.Parse(TestPuzzles.ClassicSolution));

        Assert.True(result.Solved);
        Assert.Empty(result.Steps);
        Assert.Null(result.StopReason);
    }

    [Fact]
    public void Solve_empty_board_reports_being_stuck()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(Board.Empty());

        Assert.False(result.Solved);
        Assert.Empty(result.Steps);
        Assert.NotNull(result.StopReason);
    }

    [Fact]
    public void Solve_consistent_but_unsolvable_board_reports_being_stuck()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(PuzzleText.Parse(TestPuzzles.UnsolvableConsistent));

        Assert.False(result.Solved);
        Assert.NotNull(result.StopReason);
    }

    [Fact]
    public void Solve_conflicting_board_refuses_to_start()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(PuzzleText.Parse(TestPuzzles.RowConflict));

        Assert.False(result.Solved);
        Assert.Empty(result.Steps);
        Assert.NotNull(result.StopReason);
        Assert.Contains("conflicting", result.StopReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Solve_respects_the_step_limit()
    {
        LogicalSolveResult result = new LogicalSolver().Solve(PuzzleText.Parse(TestPuzzles.Row1Blanked), maxSteps: 1);

        Assert.False(result.Solved);
        Assert.Single(result.Steps);
        Assert.NotNull(result.StopReason);
    }

    [Fact]
    public void Solve_rejects_techniques_that_do_not_change_the_board()
    {
        StubTechnique noOp = new("no-op", 100, (_, t) => new TechniqueResult
        {
            Technique = t,
            Summary = "no-op",
            Explanation = "no-op",
            Eliminations = [new Elimination(0, 4)], // 4 is not a candidate in r1c1, so nothing changes
        });
        var solver = new LogicalSolver(new TechniqueCatalog([noOp]));

        Assert.Throws<InvalidOperationException>(() => solver.Solve(PuzzleText.Parse(TestPuzzles.Row1Blanked)));
    }

    private static TechniqueResult ResultFor(ITechnique technique, int cell, int digit) => new()
    {
        Technique = technique,
        Summary = $"{technique.Name}: stub",
        Explanation = "stub",
        Placements = [new Placement(cell, digit)],
    };

    private sealed class StubTechnique(string id, int rank, Func<Board, StubTechnique, TechniqueResult?> find) : ITechnique
    {
        public string Id => id;

        public string Name => id;

        public TechniqueTier Tier => TechniqueTier.Singles;

        public int Rank => rank;

        public TechniqueResult? Find(Board board) => find(board, this);
    }
}
