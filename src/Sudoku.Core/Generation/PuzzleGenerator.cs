using Sudoku.Core.Model;
using Sudoku.Core.Solving;

namespace Sudoku.Core.Generation;

/// <summary>
/// Deterministic, seeded puzzle generator. A random complete grid is dug out in random
/// order while the puzzle keeps a unique solution and stays within the target difficulty.
/// </summary>
public static class PuzzleGenerator
{
    private const int MaxAttempts = 500;

    /// <summary>
    /// Generates a puzzle with a unique solution that rates exactly <paramref name="difficulty"/>.
    /// The same seed and difficulty always produce the same puzzle.
    /// </summary>
    public static GeneratedPuzzle Generate(ulong seed, Difficulty difficulty)
    {
        if (!Enum.IsDefined(difficulty))
        {
            throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Unknown difficulty.");
        }

        var rng = new SeededRandom(seed);
        var bandSolver = difficulty == Difficulty.Advanced
            ? null
            : new LogicalSolver(DifficultyRater.CatalogFor(difficulty));

        bool Acceptable(Board candidate)
        {
            if (ExactSolver.Solve(candidate).Count != SolutionCount.Unique)
            {
                return false;
            }

            // Bands up to Subsets: the puzzle must stay solvable with the allowed techniques,
            // so the final puzzle is no harder than the target band.
            // Advanced: dig on uniqueness alone; whether the result lies beyond the current
            // catalogue is checked on the finished puzzle below (removing the very first clue
            // of a full grid always leaves a solvable puzzle, so it cannot be a per-removal rule).
            return bandSolver is null || bandSolver.Solve(candidate).Solved;
        }

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            int[] solution = GenerateSolution(rng);
            Board puzzle = Dig(solution, rng, Acceptable);
            DifficultyRating rating = DifficultyRater.Rate(puzzle);
            bool matches = rating.Difficulty == difficulty
                && (difficulty != Difficulty.Advanced || !rating.SolvedLogically);
            if (matches)
            {
                return new GeneratedPuzzle(puzzle, Board.FromValues(solution), seed, difficulty, rating);
            }
        }

        throw new InvalidOperationException(
            $"Could not generate a {difficulty} puzzle for seed {seed} within {MaxAttempts} attempts.");
    }

    /// <summary>The puzzle for a calendar date and difficulty band (same for everyone, offline).</summary>
    public static GeneratedPuzzle GenerateDaily(DateOnly date, Difficulty difficulty) =>
        Generate(DailySeed.ForDate(date, (int)difficulty), difficulty);

    private static Board Dig(int[] solutionValues, SeededRandom rng, Func<Board, bool> acceptable)
    {
        var values = (int[])solutionValues.Clone();
        var order = new int[Board.CellCount];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }

        rng.Shuffle(order);

        foreach (int cell in order)
        {
            int removed = values[cell];
            values[cell] = 0;
            Board candidate = Board.FromValues(values, asGiven: true);
            if (!acceptable(candidate))
            {
                values[cell] = removed;
            }
        }

        return Board.FromValues(values, asGiven: true);
    }

    private static int[] GenerateSolution(SeededRandom rng)
    {
        var values = new int[Board.CellCount];
        var digits = new int[9];

        bool Fill(int cell)
        {
            if (cell == Board.CellCount)
            {
                return true;
            }

            for (int i = 0; i < 9; i++)
            {
                digits[i] = i + 1;
            }

            rng.Shuffle(digits);
            foreach (int digit in digits)
            {
                if (!IsAllowed(values, cell, digit))
                {
                    continue;
                }

                values[cell] = digit;
                if (Fill(cell + 1))
                {
                    return true;
                }

                values[cell] = 0;
            }

            return false;
        }

        if (!Fill(0))
        {
            throw new InvalidOperationException("Failed to generate a complete grid.");
        }

        return values;
    }

    private static bool IsAllowed(int[] values, int cell, int digit)
    {
        int row = cell / 9;
        int col = cell % 9;
        int boxRow = row / 3 * 3;
        int boxCol = col / 3 * 3;

        for (int i = 0; i < 9; i++)
        {
            if (values[(row * 9) + i] == digit || values[(i * 9) + col] == digit)
            {
                return false;
            }
        }

        for (int r = boxRow; r < boxRow + 3; r++)
        {
            for (int c = boxCol; c < boxCol + 3; c++)
            {
                if (values[(r * 9) + c] == digit)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
