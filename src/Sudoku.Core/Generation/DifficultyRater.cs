using Sudoku.Core.Model;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Generation;

/// <summary>Solves a puzzle with the simplest-first strategy and rates it by its hardest step.</summary>
public static class DifficultyRater
{
    /// <summary>
    /// Rates a puzzle with the given catalog (default: the full catalogue). A puzzle that
    /// the catalog cannot solve rates at the hardest band with
    /// <see cref="DifficultyRating.SolvedLogically"/> false.
    /// </summary>
    public static DifficultyRating Rate(Board puzzle, TechniqueCatalog? catalog = null)
    {
        ArgumentNullException.ThrowIfNull(puzzle);
        catalog ??= TechniqueCatalog.Default;

        LogicalSolveResult result = new LogicalSolver(catalog).Solve(puzzle);

        int clueCount = 0;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!puzzle.IsEmpty(cell))
            {
                clueCount++;
            }
        }

        ITechnique? hardest = null;
        foreach (TechniqueResult step in result.Steps)
        {
            if (hardest is null || step.Technique.Rank > hardest.Rank)
            {
                hardest = step.Technique;
            }
        }

        if (!result.Solved)
        {
            return new DifficultyRating(
                Difficulty.Forcing,
                false,
                hardest?.Id,
                hardest?.Name,
                hardest?.Rank,
                result.Steps.Count,
                clueCount);
        }

        Difficulty band = hardest is null ? Difficulty.SinglesOnly : BandOf(hardest.Tier);
        return new DifficultyRating(
            band,
            true,
            hardest?.Id,
            hardest?.Name,
            hardest?.Rank,
            result.Steps.Count,
            clueCount);
    }

    /// <summary>The difficulty level a technique family belongs to.</summary>
    public static Difficulty BandOf(TechniqueTier tier) => tier switch
    {
        TechniqueTier.Singles => Difficulty.SinglesOnly,
        TechniqueTier.Intersections => Difficulty.LockedCandidates,
        TechniqueTier.Subsets => Difficulty.Subsets,
        TechniqueTier.Uniqueness => Difficulty.Uniqueness,
        TechniqueTier.Fish => Difficulty.Fish,
        TechniqueTier.Wings => Difficulty.Wings,
        TechniqueTier.Coloring => Difficulty.Coloring,
        TechniqueTier.Chains => Difficulty.Chains,
        TechniqueTier.Forcing => Difficulty.Forcing,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Unknown technique tier."),
    };

    /// <summary>A catalog containing only catalog techniques of the given band or simpler ones.</summary>
    internal static TechniqueCatalog CatalogFor(Difficulty band)
    {
        ITechnique[] techniques = [.. TechniqueCatalog.Default.Techniques.Where(t => BandOf(t.Tier) <= band)];
        return new TechniqueCatalog(techniques);
    }
}
