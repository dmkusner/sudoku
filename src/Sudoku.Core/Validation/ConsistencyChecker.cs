using Sudoku.Core.Model;

namespace Sudoku.Core.Validation;

public enum ConflictKind
{
    Row,
    Column,
    Box,
}

/// <summary>A digit placed more than once in a row, column, or box.</summary>
public sealed record Conflict(ConflictKind Kind, int HouseIndex, int Digit, IReadOnlyList<int> Cells)
{
    public House House => Kind switch
    {
        ConflictKind.Row => Units.Rows[HouseIndex],
        ConflictKind.Column => Units.Columns[HouseIndex],
        ConflictKind.Box => Units.Boxes[HouseIndex],
        _ => throw new InvalidOperationException($"Unknown conflict kind {Kind}."),
    };
}

/// <summary>The result of checking the placed digits of a board.</summary>
public sealed record ValidationReport(bool IsConsistent, IReadOnlyList<Conflict> Conflicts, bool IsComplete)
{
    /// <summary>True when the board is completely filled with no conflicts: a valid solution.</summary>
    public bool IsSolved => IsConsistent && IsComplete;
}

/// <summary>Detects duplicate digits in rows, columns, and boxes at any point in a game.</summary>
public static class ConsistencyChecker
{
    public static ValidationReport Check(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        var conflicts = new List<Conflict>();

        foreach (House house in Units.All)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                List<int>? cells = null;
                foreach (int cell in house.Cells)
                {
                    if (board.ValueAt(cell) != digit)
                    {
                        continue;
                    }

                    cells ??= new List<int>(2);
                    cells.Add(cell);
                }

                if (cells is { Count: >= 2 })
                {
                    ConflictKind kind = house.Kind switch
                    {
                        HouseKind.Row => ConflictKind.Row,
                        HouseKind.Column => ConflictKind.Column,
                        _ => ConflictKind.Box,
                    };
                    conflicts.Add(new Conflict(kind, house.Index, digit, cells));
                }
            }
        }

        return new ValidationReport(conflicts.Count == 0, conflicts, board.IsComplete());
    }
}
