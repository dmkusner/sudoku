using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Locked candidates (pointing and claiming).
/// <list type="bullet">
/// <item>Pointing: a digit's candidates in a box all lie in one row or column, so the
/// digit can be eliminated from the rest of that line.</item>
/// <item>Claiming: a digit's candidates in a row or column all lie in one box, so the
/// digit can be eliminated from the rest of that box.</item>
/// </list>
/// Boxes are scanned first (pointing), then rows and columns (claiming); inside each
/// house, digits are tried 1-9. A digit confined to a single cell is a hidden single and
/// is ignored here.
/// </summary>
public sealed class LockedCandidates : ITechnique
{
    public static LockedCandidates Instance { get; } = new();

    private LockedCandidates()
    {
    }

    public string Id => "locked-candidates";

    public string Name => "Locked Candidate";

    public TechniqueTier Tier => TechniqueTier.Intersections;

    public int Rank => 300;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        // Pointing: box -> line.
        foreach (House box in Units.Boxes)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                List<int> positions = CandidatePositions(board, box, digit);
                if (positions.Count < 2)
                {
                    continue;
                }

                int row = Board.RowOf(positions[0]);
                if (positions.TrueForAll(cell => Board.RowOf(cell) == row))
                {
                    House line = Units.Rows[row];
                    List<int> eliminated = FindEliminations(board, line, box, digit);
                    if (eliminated.Count > 0)
                    {
                        return BuildPointing(box, line, digit, positions, eliminated);
                    }
                }

                int column = Board.ColOf(positions[0]);
                if (positions.TrueForAll(cell => Board.ColOf(cell) == column))
                {
                    House line = Units.Columns[column];
                    List<int> eliminated = FindEliminations(board, line, box, digit);
                    if (eliminated.Count > 0)
                    {
                        return BuildPointing(box, line, digit, positions, eliminated);
                    }
                }
            }
        }

        // Claiming: line -> box.
        foreach (House line in Units.Rows.Concat(Units.Columns))
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                List<int> positions = CandidatePositions(board, line, digit);
                if (positions.Count < 2)
                {
                    continue;
                }

                int boxIndex = Units.BoxOf(positions[0]);
                if (!positions.TrueForAll(cell => Units.BoxOf(cell) == boxIndex))
                {
                    continue;
                }

                House box = Units.Boxes[boxIndex];
                List<int> eliminated = FindEliminations(board, box, line, digit);
                if (eliminated.Count > 0)
                {
                    return BuildClaiming(line, box, digit, positions, eliminated);
                }
            }
        }

        return null;
    }

    private TechniqueResult BuildPointing(House box, House line, int digit, List<int> positions, List<int> eliminatedCells)
    {
        var eliminations = eliminatedCells.Select(cell => new Elimination(cell, digit)).ToList();
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"Locked candidate (pointing): {digit} in {box.Name} lies in {line.Name}; removes {digit} from {TechniqueText.JoinCells(eliminatedCells)}",
            Explanation =
                $"In {box.Name}, the digit {digit} can only go in {TechniqueText.JoinCells(positions)}, and all of those cells are in {line.Name}. " +
                $"Therefore {digit} cannot go anywhere else in {line.Name}: it is eliminated from {TechniqueText.JoinCells(eliminatedCells)}.",
            Eliminations = eliminations,
            HighlightCells = positions,
            HighlightCandidates = [.. positions.Select(cell => new CandidateRef(cell, digit))],
            FocusCells = eliminatedCells,
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private TechniqueResult BuildClaiming(House line, House box, int digit, List<int> positions, List<int> eliminatedCells)
    {
        var eliminations = eliminatedCells.Select(cell => new Elimination(cell, digit)).ToList();
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"Locked candidate (claiming): {digit} in {line.Name} lies in {box.Name}; removes {digit} from {TechniqueText.JoinCells(eliminatedCells)}",
            Explanation =
                $"In {line.Name}, the digit {digit} can only go in {TechniqueText.JoinCells(positions)}, and all of those cells are in {box.Name}. " +
                $"Therefore {digit} cannot go anywhere else in {box.Name}: it is eliminated from {TechniqueText.JoinCells(eliminatedCells)}.",
            Eliminations = eliminations,
            HighlightCells = positions,
            HighlightCandidates = [.. positions.Select(cell => new CandidateRef(cell, digit))],
            FocusCells = eliminatedCells,
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private static List<int> CandidatePositions(Board board, House house, int digit)
    {
        var positions = new List<int>(9);
        foreach (int cell in house.Cells)
        {
            if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
            {
                positions.Add(cell);
            }
        }

        return positions;
    }

    private static List<int> FindEliminations(Board board, House target, House source, int digit)
    {
        var eliminated = new List<int>();
        foreach (int cell in target.Cells)
        {
            if (source.Cells.Contains(cell))
            {
                continue;
            }

            if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
            {
                eliminated.Add(cell);
            }
        }

        return eliminated;
    }
}
