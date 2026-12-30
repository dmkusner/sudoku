using Sudoku.Core.Model;
using Sudoku.Core.Techniques;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Solving;

/// <summary>
/// Outcome of <see cref="LogicalSolver.Solve"/>. <see cref="Board"/> is the final
/// board state (a clone; the input board is never modified).
/// </summary>
public sealed record LogicalSolveResult(bool Solved, IReadOnlyList<TechniqueResult> Steps, Board Board, string? StopReason);

/// <summary>Solves (or explains) a puzzle by always applying the simplest available technique.</summary>
public sealed class LogicalSolver
{
    private readonly TechniqueCatalog _catalog;

    public LogicalSolver(TechniqueCatalog? catalog = null) => _catalog = catalog ?? TechniqueCatalog.Default;

    public TechniqueCatalog Catalog => _catalog;

    /// <summary>The simplest technique that applies to the board, without modifying it, or null if none does.</summary>
    public TechniqueResult? FindNextStep(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        foreach (ITechnique technique in _catalog.Techniques)
        {
            TechniqueResult? result = technique.Find(board);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>Applies techniques in simplest-first order until the board is complete or none applies.</summary>
    public LogicalSolveResult Solve(Board board, int maxSteps = 1000)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSteps);

        Board current = board.Clone();
        var steps = new List<TechniqueResult>();

        if (!ConsistencyChecker.Check(current).IsConsistent)
        {
            return new LogicalSolveResult(false, steps, current, "The board contains conflicting digits.");
        }

        while (!current.IsComplete())
        {
            if (steps.Count >= maxSteps)
            {
                return new LogicalSolveResult(false, steps, current, $"Stopped after {maxSteps} steps without completing the puzzle.");
            }

            TechniqueResult? step = FindNextStep(current);
            if (step is null)
            {
                return new LogicalSolveResult(false, steps, current, "No technique in the catalog applies to the current position.");
            }

            if (!step.HasEffect)
            {
                throw new InvalidOperationException($"Technique '{step.Technique.Name}' returned a step with no placements or eliminations.");
            }

            string before = current.StateSignature();
            step.ApplyTo(current);
            if (current.StateSignature() == before)
            {
                throw new InvalidOperationException($"Technique '{step.Technique.Name}' returned a step that does not change the board.");
            }

            steps.Add(step);
        }

        return new LogicalSolveResult(true, steps, current, null);
    }
}
