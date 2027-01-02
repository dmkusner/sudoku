using Sudoku.Core.Generation;
using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Tests;

public class DifficultyRaterTests
{
    private static readonly TechniqueCatalog SinglesOnlyCatalog =
        new([NakedSingle.Instance, HiddenSingle.Instance]);

    [Fact]
    public void Rate_classic_puzzle_as_singles_only()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.Classic));

        Assert.Equal(Difficulty.SinglesOnly, rating.Difficulty);
        Assert.True(rating.SolvedLogically);
        Assert.Equal("naked-single", rating.HardestTechniqueId);
        Assert.Equal("Naked Single", rating.HardestTechniqueName);
        Assert.Equal(100, rating.HardestRank);
        Assert.Equal(51, rating.StepCount);
        Assert.Equal(30, rating.ClueCount);
    }

    [Fact]
    public void Rate_locked_candidates_sample_in_the_locked_candidates_band()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.LockedCandidatesSample));

        Assert.Equal(Difficulty.LockedCandidates, rating.Difficulty);
        Assert.True(rating.SolvedLogically);
        Assert.Equal("locked-candidates", rating.HardestTechniqueId);
        Assert.Equal(300, rating.HardestRank);
        Assert.Equal(58, rating.StepCount);
        Assert.Equal(26, rating.ClueCount);
    }

    [Fact]
    public void Rate_subsets_sample_in_the_subsets_band()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.SubsetsSample));

        Assert.Equal(Difficulty.Subsets, rating.Difficulty);
        Assert.True(rating.SolvedLogically);
        Assert.Equal("naked-pair", rating.HardestTechniqueId);
        Assert.Equal(400, rating.HardestRank);
        Assert.Equal(61, rating.StepCount);
        Assert.Equal(24, rating.ClueCount);
    }

    [Fact]
    public void Rate_fish_sample_in_the_fish_band()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.FishSample));

        Assert.Equal(Difficulty.Fish, rating.Difficulty);
        Assert.True(rating.SolvedLogically);
        Assert.Equal("sashimi-fish", rating.HardestTechniqueId);
        Assert.Equal("Sashimi Fish", rating.HardestTechniqueName);
        Assert.Equal(880, rating.HardestRank);
        Assert.Equal(63, rating.StepCount);
        Assert.Equal(25, rating.ClueCount);
    }

    [Theory]
    [InlineData(Difficulty.Uniqueness, "bug-plus-one", 740, 56, 25)]
    [InlineData(Difficulty.Wings, "xy-wing", 900, 70, 23)]
    [InlineData(Difficulty.Coloring, "simple-colors", 1000, 68, 25)]
    [InlineData(Difficulty.Chains, "xy-chain", 1150, 67, 24)]
    [InlineData(Difficulty.Forcing, "almost-locked-set-xz", 1210, 68, 25)]
    public void Rate_generated_band_samples_exactly(
        Difficulty expectedDifficulty,
        string expectedTechniqueId,
        int expectedRank,
        int expectedSteps,
        int expectedClues)
    {
        string sample = expectedDifficulty switch
        {
            Difficulty.Uniqueness => TestPuzzles.UniquenessSample,
            Difficulty.Wings => TestPuzzles.WingsSample,
            Difficulty.Coloring => TestPuzzles.ColoringSample,
            Difficulty.Chains => TestPuzzles.ChainsSample,
            Difficulty.Forcing => TestPuzzles.ForcingSample,
            _ => throw new InvalidOperationException(),
        };

        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(sample));

        Assert.Equal(expectedDifficulty, rating.Difficulty);
        Assert.True(rating.SolvedLogically);
        Assert.Equal(expectedTechniqueId, rating.HardestTechniqueId);
        Assert.Equal(expectedRank, rating.HardestRank);
        Assert.Equal(expectedSteps, rating.StepCount);
        Assert.Equal(expectedClues, rating.ClueCount);
    }

    [Fact]
    public void Rate_reports_a_puzzle_it_cannot_solve_at_the_hardest_band()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.BeyondCatalogueSample));

        Assert.Equal(Difficulty.Forcing, rating.Difficulty);
        Assert.False(rating.SolvedLogically);
        Assert.True(rating.HardestTechniqueId == "forcing-net", rating.ToString());
        Assert.Equal(1400, rating.HardestRank);
        Assert.Equal(5, rating.StepCount);
        Assert.Equal(21, rating.ClueCount);
    }

    [Fact]
    public void Rate_with_a_weaker_catalog_reports_hardest_band_for_a_locked_candidates_puzzle()
    {
        DifficultyRating rating = DifficultyRater.Rate(
            PuzzleText.Parse(TestPuzzles.LockedCandidatesSample),
            SinglesOnlyCatalog);

        Assert.Equal(Difficulty.Forcing, rating.Difficulty);
        Assert.False(rating.SolvedLogically);
        Assert.NotNull(rating.HardestTechniqueId);
        Assert.True(rating.HardestRank <= 200);
        Assert.Equal(26, rating.ClueCount);
    }

    [Fact]
    public void Rate_empty_board_at_hardest_band_with_no_steps()
    {
        DifficultyRating rating = DifficultyRater.Rate(Board.Empty());

        Assert.Equal(Difficulty.Forcing, rating.Difficulty);
        Assert.False(rating.SolvedLogically);
        Assert.Null(rating.HardestTechniqueId);
        Assert.Null(rating.HardestTechniqueName);
        Assert.Null(rating.HardestRank);
        Assert.Equal(0, rating.StepCount);
        Assert.Equal(0, rating.ClueCount);
    }

    [Fact]
    public void Rate_reports_consistent_but_unsolvable_and_conflicting_boards_as_not_solved()
    {
        DifficultyRating stuck = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.UnsolvableConsistent));
        Assert.Equal(Difficulty.Forcing, stuck.Difficulty);
        Assert.False(stuck.SolvedLogically);

        // Sound eliminations can still be made before the solver runs out of candidates.
        Assert.True(stuck.StepCount > 0);
        Assert.Equal("forcing-chain", stuck.HardestTechniqueId);
        Assert.Equal(9, stuck.ClueCount);

        DifficultyRating conflict = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.RowConflict));
        Assert.Equal(Difficulty.Forcing, conflict.Difficulty);
        Assert.False(conflict.SolvedLogically);
        Assert.Equal(0, conflict.StepCount);
        Assert.Equal(2, conflict.ClueCount);
    }

    [Fact]
    public void Rate_rejects_null()
    {
        Assert.Throws<ArgumentNullException>(() => DifficultyRater.Rate(null!));
    }

    [Theory]
    [InlineData(TechniqueTier.Singles, Difficulty.SinglesOnly)]
    [InlineData(TechniqueTier.Intersections, Difficulty.LockedCandidates)]
    [InlineData(TechniqueTier.Subsets, Difficulty.Subsets)]
    [InlineData(TechniqueTier.Uniqueness, Difficulty.Uniqueness)]
    [InlineData(TechniqueTier.Fish, Difficulty.Fish)]
    [InlineData(TechniqueTier.Wings, Difficulty.Wings)]
    [InlineData(TechniqueTier.Coloring, Difficulty.Coloring)]
    [InlineData(TechniqueTier.Chains, Difficulty.Chains)]
    [InlineData(TechniqueTier.Forcing, Difficulty.Forcing)]
    public void BandOf_maps_technique_tiers(TechniqueTier tier, Difficulty expected)
    {
        Assert.Equal(expected, DifficultyRater.BandOf(tier));
    }

    [Fact]
    public void Difficulty_ladder_has_nine_ordered_levels()
    {
        Difficulty[] levels = Enum.GetValues<Difficulty>();

        Assert.Equal(9, levels.Length);
        Assert.Equal(Enumerable.Range(0, 9), levels.Select(level => (int)level));
    }
}

public class PuzzleGeneratorTests
{
    [Fact]
    public void Generate_is_deterministic_for_the_same_seed_and_difficulty()
    {
        foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
        {
            GeneratedPuzzle first = PuzzleGenerator.Generate(42, difficulty);
            GeneratedPuzzle second = PuzzleGenerator.Generate(42, difficulty);

            Assert.Equal(first.Seed, second.Seed);
            Assert.Equal(first.Difficulty, second.Difficulty);
            Assert.Equal(PuzzleText.Format(first.Puzzle), PuzzleText.Format(second.Puzzle));
            Assert.Equal(PuzzleText.Format(first.Solution), PuzzleText.Format(second.Solution));
            Assert.Equal(first.Rating, second.Rating);
        }
    }

    [Fact]
    public void Generate_produces_different_puzzles_for_different_seeds()
    {
        GeneratedPuzzle first = PuzzleGenerator.Generate(1, Difficulty.SinglesOnly);
        GeneratedPuzzle second = PuzzleGenerator.Generate(2, Difficulty.SinglesOnly);

        Assert.NotEqual(PuzzleText.Format(first.Puzzle), PuzzleText.Format(second.Puzzle));
        Assert.NotEqual(PuzzleText.Format(first.Solution), PuzzleText.Format(second.Solution));
    }

    [Fact]
    public void Generate_rejects_an_unknown_difficulty()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PuzzleGenerator.Generate(1, (Difficulty)99));
    }

    [Theory]
    [InlineData(Difficulty.SinglesOnly)]
    [InlineData(Difficulty.LockedCandidates)]
    [InlineData(Difficulty.Subsets)]
    [InlineData(Difficulty.Uniqueness)]
    [InlineData(Difficulty.Fish)]
    [InlineData(Difficulty.Wings)]
    [InlineData(Difficulty.Coloring)]
    [InlineData(Difficulty.Chains)]
    [InlineData(Difficulty.Forcing)]
    public void Generate_builds_unique_puzzles_that_rate_at_the_requested_difficulty(Difficulty difficulty)
    {
        foreach (ulong seed in new ulong[] { 1, 2 })
        {
            GeneratedPuzzle generated = PuzzleGenerator.Generate(seed, difficulty);
            Board puzzle = generated.Puzzle;
            Board solution = generated.Solution;

            Assert.Equal(seed, generated.Seed);
            Assert.Equal(difficulty, generated.Difficulty);
            Assert.Equal(difficulty, generated.Rating.Difficulty);
            Assert.True(generated.Rating.SolvedLogically);

            // The solution is complete and consistent, and puzzle clues are exactly its givens.
            Assert.True(ConsistencyChecker.Check(solution).IsSolved);
            int clueCount = 0;
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (puzzle.IsEmpty(cell))
                {
                    continue;
                }

                clueCount++;
                Assert.True(puzzle.IsGiven(cell));
                Assert.Equal(solution.ValueAt(cell), puzzle.ValueAt(cell));
            }

            Assert.Equal(clueCount, generated.Rating.ClueCount);
            Assert.True(clueCount >= 17, $"A unique puzzle needs at least 17 clues, got {clueCount}.");
            Assert.True(clueCount < 40, $"Expected a sparsely clued puzzle, got {clueCount} clues.");

            // The puzzle has exactly one solution, and it is the one the generator reported.
            SolveResult exact = ExactSolver.Solve(puzzle);
            Assert.Equal(SolutionCount.Unique, exact.Count);
            Assert.NotNull(exact.Solution);
            Assert.Equal(PuzzleText.Format(solution), PuzzleText.Format(exact.Solution));

            // Logical solving from the puzzle (when it succeeds) reaches the same solution.
            LogicalSolveResult logical = new LogicalSolver().Solve(puzzle);
            Assert.Equal(generated.Rating.SolvedLogically, logical.Solved);
            if (logical.Solved)
            {
                Assert.Equal(PuzzleText.Format(solution), PuzzleText.Format(logical.Board));
            }

            if (difficulty == Difficulty.Chains)
            {
                Assert.True(logical.Steps.Count(step => step.Technique.Tier == TechniqueTier.Chains) >= 2);
                Assert.Contains(
                    logical.Steps,
                    step => step.Technique.Tier == TechniqueTier.Chains && step.HighlightCells.Count >= 6);
            }
            else if (difficulty == Difficulty.Forcing)
            {
                TechniqueResult[] advancedSteps =
                [
                    .. logical.Steps.Where(step => step.Technique.Tier >= TechniqueTier.Chains),
                ];
                Assert.True(advancedSteps.Length >= 3);
                Assert.True(advancedSteps.Select(step => step.Technique.Id).Distinct().Count() >= 2);
                Assert.Contains(advancedSteps, step => step.Technique.Tier == TechniqueTier.Chains);
                Assert.Contains(advancedSteps, step => step.Technique.Tier == TechniqueTier.Forcing);
            }
        }
    }

    [Fact]
    public void Generated_fish_sample_matches_the_pinned_puzzle_and_solution()
    {
        GeneratedPuzzle generated = PuzzleGenerator.Generate(1, Difficulty.Fish);

        Assert.Equal(TestPuzzles.FishSample, PuzzleText.Format(generated.Puzzle));
        Assert.Equal(TestPuzzles.FishSampleSolution, PuzzleText.Format(generated.Solution));
        Assert.True(generated.Rating.SolvedLogically);
        Assert.Equal(Difficulty.Fish, generated.Rating.Difficulty);
    }

    [Fact]
    public void Generated_puzzle_candidates_reflect_the_givens()
    {
        GeneratedPuzzle generated = PuzzleGenerator.Generate(7, Difficulty.SinglesOnly);
        Board parsed = PuzzleText.Parse(PuzzleText.Format(generated.Puzzle));

        Assert.Equal(PuzzleText.Format(generated.Puzzle), PuzzleText.Format(parsed));
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(generated.Puzzle.ValueAt(cell), parsed.ValueAt(cell));
            Assert.Equal(generated.Puzzle.CandidatesAt(cell), parsed.CandidatesAt(cell));
            Assert.Equal(generated.Puzzle.IsGiven(cell), parsed.IsGiven(cell));
        }

        ValidationReport report = ConsistencyChecker.Check(generated.Puzzle);
        Assert.False(report.IsSolved);
        Assert.True(report.IsConsistent);
    }
}

public class DailyPuzzleTests
{
    [Fact]
    public void Daily_seed_is_pinned_for_a_known_date()
    {
        // Pinned values guard the algorithm: changing it would change every player's daily puzzle.
        Assert.Equal(5391357831173765668UL, DailySeed.ForDate(new DateOnly(2026, 12, 30), 0));
        Assert.Equal(6138448225883432585UL, DailySeed.ForDate(new DateOnly(2026, 12, 30), 1));
        Assert.Equal(6191819561422499018UL, DailySeed.ForDate(new DateOnly(2026, 12, 31), 0));
    }

    [Fact]
    public void Daily_seed_varies_by_date_and_level()
    {
        DateOnly date = new(2026, 12, 30);

        Assert.Equal(DailySeed.ForDate(date, 0), DailySeed.ForDate(date, 0));
        Assert.NotEqual(DailySeed.ForDate(date, 0), DailySeed.ForDate(date.AddDays(1), 0));
        Assert.NotEqual(DailySeed.ForDate(date, 0), DailySeed.ForDate(date.AddDays(-1), 0));
        Assert.NotEqual(DailySeed.ForDate(date, 0), DailySeed.ForDate(date, 1));
        Assert.NotEqual(DailySeed.ForDate(date, 0), DailySeed.ForDate(date, 2));
    }

    [Fact]
    public void GenerateDaily_uses_the_date_seed_and_is_pinned_for_a_known_day()
    {
        DateOnly date = new(2026, 12, 30);

        GeneratedPuzzle daily = PuzzleGenerator.GenerateDaily(date, Difficulty.LockedCandidates);
        GeneratedPuzzle explicitSeed = PuzzleGenerator.Generate(
            DailySeed.ForDate(date, (int)Difficulty.LockedCandidates),
            Difficulty.LockedCandidates);

        Assert.Equal(PuzzleText.Format(explicitSeed.Puzzle), PuzzleText.Format(daily.Puzzle));
        Assert.Equal(PuzzleText.Format(explicitSeed.Solution), PuzzleText.Format(daily.Solution));
        Assert.Equal(
            "62..7..18..5.......9....6.2...2...3.....84......3..5.6...4.68.7.381......7.......",
            PuzzleText.Format(daily.Puzzle));
        Assert.Equal(24, daily.Rating.ClueCount);
        Assert.Equal("locked-candidates", daily.Rating.HardestTechniqueId);
        Assert.Equal(Difficulty.LockedCandidates, daily.Rating.Difficulty);
    }

    [Fact]
    public void GenerateDaily_is_repeatable_and_differs_by_date_and_difficulty()
    {
        DateOnly date = new(2026, 12, 30);

        GeneratedPuzzle first = PuzzleGenerator.GenerateDaily(date, Difficulty.SinglesOnly);
        GeneratedPuzzle again = PuzzleGenerator.GenerateDaily(date, Difficulty.SinglesOnly);
        GeneratedPuzzle nextDay = PuzzleGenerator.GenerateDaily(date.AddDays(1), Difficulty.SinglesOnly);
        GeneratedPuzzle harder = PuzzleGenerator.GenerateDaily(date, Difficulty.LockedCandidates);

        Assert.Equal(PuzzleText.Format(first.Puzzle), PuzzleText.Format(again.Puzzle));
        Assert.NotEqual(PuzzleText.Format(first.Puzzle), PuzzleText.Format(nextDay.Puzzle));
        Assert.NotEqual(PuzzleText.Format(first.Puzzle), PuzzleText.Format(harder.Puzzle));
        Assert.Equal(Difficulty.SinglesOnly, first.Rating.Difficulty);
        Assert.Equal(Difficulty.LockedCandidates, harder.Rating.Difficulty);
    }
}
