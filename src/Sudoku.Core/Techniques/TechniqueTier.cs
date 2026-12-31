namespace Sudoku.Core.Techniques;

/// <summary>
/// Family a technique belongs to. Used for grouping in docs, tutorials, and the
/// nine-level difficulty ladder; simplest-first ordering is controlled by
/// <see cref="ITechnique.Rank"/>, not by this enum.
/// </summary>
public enum TechniqueTier
{
    Singles = 0,
    Intersections = 1,
    Subsets = 2,
    Uniqueness = 3,
    Fish = 4,
    Wings = 5,
    Coloring = 6,
    Chains = 7,
    Forcing = 8,
}
