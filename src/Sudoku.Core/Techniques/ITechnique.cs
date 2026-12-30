using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>A human-style solving technique that can look for its next application.</summary>
public interface ITechnique
{
    /// <summary>Stable kebab-case identifier, e.g. "naked-single".</summary>
    string Id { get; }

    /// <summary>Display name, e.g. "Naked Single".</summary>
    string Name { get; }

    /// <summary>Family the technique belongs to (for grouping and tutorials).</summary>
    TechniqueTier Tier { get; }

    /// <summary>Global order for simplest-first search; lower is simpler. Ranks must be unique within a catalog.</summary>
    int Rank { get; }

    /// <summary>
    /// Finds the next application of this technique without modifying the board,
    /// or returns null if none applies.
    /// </summary>
    TechniqueResult? Find(Board board);
}
