using System.Numerics;
using Sudoku.Core.Model;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Solving;

public enum SolutionCount
{
    None,
    Unique,
    Multiple,
}

/// <summary>
/// Result of an exact solve. <see cref="Solution"/> is the first solution found when
/// at least one exists (for <see cref="SolutionCount.Multiple"/> it is one of them).
/// </summary>
public sealed record SolveResult(SolutionCount Count, Board? Solution)
{
    public bool HasUniqueSolution => Count == SolutionCount.Unique;
}

/// <summary>
/// Exact backtracking solver with minimum-remaining-values cell selection.
/// Counts solutions up to two and returns the first solution found.
/// </summary>
public static class ExactSolver
{
    private const int SolutionLimit = 2;

    public static SolveResult Solve(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        // Duplicate givens never leave an empty cell without candidates, so backtracking
        // would not detect them until exhausting the search. Rule them out immediately.
        if (!ConsistencyChecker.Check(board).IsConsistent)
        {
            return new SolveResult(SolutionCount.None, null);
        }

        var values = new int[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            values[cell] = board.ValueAt(cell);
        }

        int found = 0;
        int[]? firstSolution = null;
        Search(values, ref found, ref firstSolution);

        SolutionCount count = found switch
        {
            0 => SolutionCount.None,
            1 => SolutionCount.Unique,
            _ => SolutionCount.Multiple,
        };
        return new SolveResult(count, firstSolution is null ? null : Board.FromValues(firstSolution));
    }

    private static void Search(int[] values, ref int found, ref int[]? firstSolution)
    {
        if (found >= SolutionLimit)
        {
            return;
        }

        int bestCell = -1;
        int bestCount = 10;
        ushort bestMask = 0;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (values[cell] != 0)
            {
                continue;
            }

            ushort mask = CandidateMask(values, cell);
            int count = BitOperations.PopCount(mask);
            if (count == 0)
            {
                return;
            }

            if (count < bestCount)
            {
                bestCount = count;
                bestCell = cell;
                bestMask = mask;
                if (count == 1)
                {
                    break;
                }
            }
        }

        if (bestCell == -1)
        {
            found++;
            firstSolution ??= (int[])values.Clone();
            return;
        }

        for (int digit = 1; digit <= 9; digit++)
        {
            if ((bestMask & (1 << (digit - 1))) == 0)
            {
                continue;
            }

            values[bestCell] = digit;
            Search(values, ref found, ref firstSolution);
            values[bestCell] = 0;
            if (found >= SolutionLimit)
            {
                return;
            }
        }
    }

    private static ushort CandidateMask(int[] values, int cell)
    {
        ushort mask = CandidateSet.AllDigitsMask;
        foreach (int peer in Peers.Of(cell))
        {
            int value = values[peer];
            if (value != 0)
            {
                mask &= (ushort)~(1 << (value - 1));
            }
        }

        return mask;
    }
}
