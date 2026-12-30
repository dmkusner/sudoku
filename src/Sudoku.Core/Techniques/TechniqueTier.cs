namespace Sudoku.Core.Techniques;

/// <summary>
/// Family a technique belongs to. Used for grouping in docs and tutorials only:
/// simplest-first ordering is controlled by <see cref="ITechnique.Rank"/>, not by this enum.
/// </summary>
public enum TechniqueTier
{
    Singles = 0,
    Intersections = 1,
    Subsets = 2,
    Fish = 3,
    Wings = 4,
    Coloring = 5,
    Chains = 6,
    Forcing = 7,
    Uniqueness = 8,
}
