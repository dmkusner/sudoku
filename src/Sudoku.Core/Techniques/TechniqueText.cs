using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Formatting helpers shared by technique explanations.</summary>
internal static class TechniqueText
{
    /// <summary>"r1c1", "r1c1 and r1c2", or "r1c1, r1c2 and r1c3".</summary>
    public static string JoinCells(IEnumerable<int> cells)
    {
        string[] names = [.. cells.Select(Board.CellName)];
        return names.Length switch
        {
            0 => string.Empty,
            1 => names[0],
            2 => $"{names[0]} and {names[1]}",
            _ => string.Join(", ", names[..^1]) + " and " + names[^1],
        };
    }

    /// <summary>"{4, 7}".</summary>
    public static string FormatDigits(IEnumerable<int> digits) => "{" + string.Join(", ", digits) + "}";

    /// <summary>"4 from r1c5, 7 from r1c6".</summary>
    public static string JoinEliminations(IEnumerable<Elimination> eliminations) =>
        string.Join(", ", eliminations.Select(e => $"{e.Digit} from {Board.CellName(e.CellIndex)}"));
}
