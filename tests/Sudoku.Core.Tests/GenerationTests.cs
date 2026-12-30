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
    public void Rate_puzzle_beyond_the_catalogue_as_advanced_and_not_solved()
    {
        DifficultyRating rating = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.AdvancedSample));

        Assert.Equal(Difficulty.Advanced, rating.Difficulty);
        Assert.False(rating.SolvedLogically);
        Assert.Equal("naked-pair", rating.HardestTechniqueId);
        Assert.Equal(400, rating.HardestRank);
        Assert.Equal(29, rating.StepCount);
        Assert.Equal(25, rating.ClueCount);
    }

    [Fact]
    public void Rate_with_a_weaker_catalog_reports_advanced_for_a_locked_candidates_puzzle()
    {
        DifficultyRating rating = DifficultyRater.Rate(
            PuzzleText.Parse(TestPuzzles.LockedCandidatesSample),
            SinglesOnlyCatalog);

        Assert.Equal(Difficulty.Advanced, rating.Difficulty);
        Assert.False(rating.SolvedLogically);
        Assert.NotNull(rating.HardestTechniqueId);
        Assert.True(rating.HardestRank <= 200);
        Assert.Equal(26, rating.ClueCount);
    }

    [Fact]
    public void Rate_empty_board_as_advanced_with_no_steps()
    {
        DifficultyRating rating = DifficultyRater.Rate(Board.Empty());

        Assert.Equal(Difficulty.Advanced, rating.Difficulty);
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
        Assert.Equal(Difficulty.Advanced, stuck.Difficulty);
        Assert.False(stuck.SolvedLogically);

        // One elimination is still sound before the solver runs out of candidates.
        Assert.Equal(1, stuck.StepCount);
        Assert.Equal("locked-candidates", stuck.HardestTechniqueId);
        Assert.Equal(9, stuck.ClueCount);

        DifficultyRating conflict = DifficultyRater.Rate(PuzzleText.Parse(TestPuzzles.RowConflict));
        Assert.Equal(Difficulty.Advanced, conflict.Difficulty);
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
    [InlineData(TechniqueTier.Fish, Difficulty.Advanced)]
    [InlineData(TechniqueTier.Wings, Difficulty.Advanced)]
    [InlineData(TechniqueTier.Coloring, Difficulty.Advanced)]
    [InlineData(TechniqueTier.Chains, Difficulty.Advanced)]
    [InlineData(TechniqueTier.Forcing, Difficulty.Advanced)]
    [InlineData(TechniqueTier.Uniqueness, Difficulty.Advanced)]
    public void BandOf_maps_technique_tiers(TechniqueTier tier, Difficulty expected)
    {
        Assert.Equal(expected, DifficultyRater.BandOf(tier));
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
    [InlineData(Difficulty.Advanced)]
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
            Assert.Equal(difficulty == Difficulty.Advanced, !generated.Rating.SolvedLogically);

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
        }
    }

    [Fact]
    public void Generated_advanced_sample_matches_the_pinned_puzzle_and_solution()
    {
        GeneratedPuzzle generated = PuzzleGenerator.Generate(1, Difficulty.Advanced);

        Assert.Equal(TestPuzzles.AdvancedSample, PuzzleText.Format(generated.Puzzle));
        Assert.Equal(TestPuzzles.AdvancedSampleSolution, PuzzleText.Format(generated.Solution));
        Assert.False(generated.Rating.SolvedLogically);
        Assert.Equal(Difficulty.Advanced, generated.Rating.Difficulty);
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
