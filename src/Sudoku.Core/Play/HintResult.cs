using Sudoku.Core.Techniques;

namespace Sudoku.Core.Play;

/// <summary>What happened when the player asked for a hint.</summary>
public enum HintAvailability
{
    /// <summary>A step was found; see <see cref="HintResult.Step"/>.</summary>
    Available,

    /// <summary>The puzzle is still being typed in by hand.</summary>
    NotInPlay,

    /// <summary>The grid contains duplicate digits; they must be fixed first.</summary>
    InvalidGrid,

    /// <summary>The grid is complete and valid.</summary>
    AlreadySolved,

    /// <summary>No completion exists from this position, so some entries must be wrong.</summary>
    NoSolution,

    /// <summary>Valid pencil marks were filled in; ask again to see the candidate-elimination hint.</summary>
    PencilMarksFilled,

    /// <summary>The position is valid but needs a technique beyond the current catalogue.</summary>
    NoTechnique,
}

/// <summary>
/// The answer to "what is the next step?". <see cref="Step"/> is non-null exactly when
/// <see cref="Availability"/> is <see cref="HintAvailability.Available"/>;
/// <see cref="Message"/> is always a readable one-line outcome (for an available step it
/// is the step's summary).
/// </summary>
public sealed record HintResult(HintAvailability Availability, TechniqueResult? Step, string Message)
{
    public bool HasStep => Step is not null;
}

/// <summary>What happened when the player asked to reveal the solution.</summary>
public enum RevealStatus
{
    /// <summary>The empty cells were filled with a valid solution; undoable.</summary>
    Revealed,

    /// <summary>The puzzle is still being typed in by hand.</summary>
    NotInPlay,

    /// <summary>The grid contains duplicate digits; they must be fixed first.</summary>
    InvalidGrid,

    /// <summary>The grid is already complete and valid.</summary>
    AlreadySolved,

    /// <summary>No completion exists from this position, so some entries must be wrong.</summary>
    NoSolution,
}

/// <summary>The outcome of <see cref="GameSession.RevealSolution"/>.</summary>
public sealed record RevealResult(RevealStatus Status, string Message)
{
    public bool Revealed => Status == RevealStatus.Revealed;
}
