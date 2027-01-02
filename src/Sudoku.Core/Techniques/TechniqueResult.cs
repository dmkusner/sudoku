using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>A digit in a specific cell, e.g. a candidate to highlight.</summary>
public readonly record struct CandidateRef(int CellIndex, int Digit);

/// <summary>A digit a step places in a cell.</summary>
public readonly record struct Placement(int CellIndex, int Digit);

/// <summary>A candidate a step rules out.</summary>
public readonly record struct Elimination(int CellIndex, int Digit);

/// <summary>One visually distinct set of candidates used in a technique's reasoning.</summary>
public sealed record CandidateHighlightGroup(string Name, IReadOnlyList<CandidateRef> Candidates);

/// <summary>
/// The outcome of a technique's search. It describes a step without modifying the board,
/// so the same result can drive hint explanations, highlights, coloring, or be applied.
/// </summary>
public sealed class TechniqueResult
{
    public required ITechnique Technique { get; init; }

    /// <summary>One-line description, e.g. "Hidden single: 7 in row 4 can only go in r4c7".</summary>
    public required string Summary { get; init; }

    /// <summary>Plain-English reasoning for the hint panel.</summary>
    public required string Explanation { get; init; }

    /// <summary>Digits the step places.</summary>
    public IReadOnlyList<Placement> Placements { get; init; } = [];

    /// <summary>Candidates the step eliminates.</summary>
    public IReadOnlyList<Elimination> Eliminations { get; init; } = [];

    /// <summary>Cells that form the reasoning (the evidence), for highlighting.</summary>
    public IReadOnlyList<int> HighlightCells { get; init; } = [];

    /// <summary>Candidates that form the reasoning (the evidence), for highlighting.</summary>
    public IReadOnlyList<CandidateRef> HighlightCandidates { get; init; } = [];

    /// <summary>Candidate evidence partitioned into visual groups, such as coloring parities.</summary>
    public IReadOnlyList<CandidateHighlightGroup> CandidateHighlightGroups { get; init; } = [];

    /// <summary>Cells the step concludes about (placements).</summary>
    public IReadOnlyList<int> FocusCells { get; init; } = [];

    /// <summary>Candidates the step concludes about.</summary>
    public IReadOnlyList<CandidateRef> FocusCandidates { get; init; } = [];

    public bool HasEffect => Placements.Count > 0 || Eliminations.Count > 0;

    /// <summary>Applies the step's placements and eliminations to the board.</summary>
    public void ApplyTo(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        foreach (Placement placement in Placements)
        {
            board.PlaceDigit(placement.CellIndex, placement.Digit);
        }

        foreach (Elimination elimination in Eliminations)
        {
            board.EliminateCandidate(elimination.CellIndex, elimination.Digit);
        }
    }
}
