using Sudoku.Core.Model;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Generation;

/// <summary>Solves a puzzle with the simplest-first strategy and rates it by its hardest step.</summary>
public static class DifficultyRater
{
    private const int MinimumChainStepsForExtreme = 2;
    private const int MinimumChainCellsForExtreme = 6;
    private const int MinimumAdvancedStepsForNightmare = 3;

    /// <summary>
    /// Rates a puzzle with the given catalog (default: the full catalogue). A puzzle that
    /// the catalog cannot solve rates at the hardest band with
    /// <see cref="DifficultyRating.SolvedLogically"/> false.
    /// </summary>
    public static DifficultyRating Rate(Board puzzle, TechniqueCatalog? catalog = null) =>
        Analyze(puzzle, catalog).Rating;

    internal static (DifficultyRating Rating, IReadOnlyList<TechniqueResult> Steps) Analyze(
        Board puzzle,
        TechniqueCatalog? catalog = null)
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
            return (
                new DifficultyRating(
                    Difficulty.Forcing,
                    false,
                    hardest?.Id,
                    hardest?.Name,
                    hardest?.Rank,
                    result.Steps.Count,
                    clueCount),
                result.Steps);
        }

        Difficulty band = hardest is null ? Difficulty.SinglesOnly : BandOf(hardest.Tier);
        return (
            new DifficultyRating(
                band,
                true,
                hardest?.Id,
                hardest?.Name,
                hardest?.Rank,
                result.Steps.Count,
                clueCount),
            result.Steps);
    }

    internal static bool MeetsGenerationCalibration(
        Difficulty difficulty,
        IReadOnlyList<TechniqueResult> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        return difficulty switch
        {
            Difficulty.Chains =>
                steps.Count(step => step.Technique.Tier == TechniqueTier.Chains) >= MinimumChainStepsForExtreme &&
                steps.Any(step =>
                    step.Technique.Tier == TechniqueTier.Chains &&
                    step.HighlightCells.Count >= MinimumChainCellsForExtreme),
            Difficulty.Forcing => MeetsNightmareCalibration(steps),
            _ => true,
        };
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

    private static bool MeetsNightmareCalibration(IReadOnlyList<TechniqueResult> steps)
    {
        TechniqueResult[] advancedSteps =
        [
            .. steps.Where(step => step.Technique.Tier >= TechniqueTier.Chains),
        ];

        return advancedSteps.Length >= MinimumAdvancedStepsForNightmare &&
            advancedSteps.Select(step => step.Technique.Id).Distinct(StringComparer.Ordinal).Count() >= 2 &&
            advancedSteps.Any(step => step.Technique.Tier == TechniqueTier.Chains) &&
            advancedSteps.Any(step => step.Technique.Tier == TechniqueTier.Forcing);
    }
}
