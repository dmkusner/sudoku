namespace Sudoku.Core.Generation;

/// <summary>
/// Technique-based difficulty bands for the current catalogue, easiest first.
/// <see cref="Advanced"/> means the puzzle needs techniques beyond the implemented catalogue
/// (fish, wings, chains, forcing) or cannot be solved by logic at all. M6 replaces these
/// bands with the calibrated nine-level ladder.
/// </summary>
public enum Difficulty
{
    /// <summary>Solvable with naked and hidden singles only.</summary>
    SinglesOnly = 0,

    /// <summary>Needs locked candidates (pointing/claiming) at some point.</summary>
    LockedCandidates = 1,

    /// <summary>Needs a naked or hidden pair, triple, or quad at some point.</summary>
    Subsets = 2,

    /// <summary>Beyond the current logical catalogue: requires more advanced techniques or guessing.</summary>
    Advanced = 3,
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
