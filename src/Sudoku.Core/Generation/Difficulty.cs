namespace Sudoku.Core.Generation;

/// <summary>
/// Calibrated nine-level technique-based difficulty ladder, easiest first. Each level
/// may also require techniques from any easier level.
/// </summary>
public enum Difficulty
{
    /// <summary>Solvable with naked and hidden singles only.</summary>
    SinglesOnly = 0,

    /// <summary>Needs locked candidates (pointing/claiming) at some point.</summary>
    LockedCandidates = 1,

    /// <summary>Needs a naked or hidden pair, triple, or quad at some point.</summary>
    Subsets = 2,

    /// <summary>Needs a uniqueness technique (Unique Rectangle or BUG+1) at some point.</summary>
    Uniqueness = 3,

    /// <summary>Needs a fish (X-Wing, Swordfish, Jellyfish, Finned Fish, or Sashimi Fish).</summary>
    Fish = 4,

    /// <summary>Needs a wing (XY-Wing or XYZ-Wing).</summary>
    Wings = 5,

    /// <summary>Needs single-digit coloring (Simple Colors or Fishy Cycle).</summary>
    Coloring = 6,

    /// <summary>Needs at least two chain deductions, including one spanning six or more cells.</summary>
    Chains = 7,

    /// <summary>Needs at least three advanced deductions spanning chain and forcing techniques.</summary>
    Forcing = 8,
}

/// <summary>How a puzzle rates: the hardest technique needed under simplest-first solving.</summary>
public sealed record DifficultyRating(
    Difficulty Difficulty,
    bool SolvedLogically,
    string? HardestTechniqueId,
    string? HardestTechniqueName,
    int? HardestRank,
    int StepCount,
    int ClueCount);
