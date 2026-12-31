using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Unique Rectangle Type 2: two corners are {a,b}; the other two corners both contain
/// {a,b} plus the same single extra candidate x. At least one of those two corners must
/// be x, so x can be eliminated from cells seeing both of them.
/// </summary>
public sealed class UniqueRectangleType2 : ITechnique
{
    public static UniqueRectangleType2 Instance { get; } = new();

    private UniqueRectangleType2()
    {
    }

    public string Id => "unique-rectangle-type-2";

    public string Name => "Unique Rectangle Type 2";

    public TechniqueTier Tier => TechniqueTier.Uniqueness;

    public int Rank => 710;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        foreach (UniqueRectangleSupport.Rectangle rectangle in UniqueRectangleSupport.Enumerate())
        {
            int[] cells = rectangle.Cells;
            if (cells.Any(cell => !board.IsEmpty(cell)))
            {
                continue;
            }

            foreach ((int first, int second) in UniqueRectangleSupport.DigitPairs())
            {
                CandidateSet pair = CandidateSet.Of(first, second);
                var floorCells = new List<int>();
                foreach (int cell in cells)
                {
                    if (board.CandidatesAt(cell) == pair)
                    {
                        floorCells.Add(cell);
                    }
                }

                if (floorCells.Count != 2)
                {
                    continue;
                }

                int[] roofCells = [.. cells.Where(cell => !floorCells.Contains(cell))];
                int extra = 0;
                bool valid = true;
                foreach (int roof in roofCells)
                {
                    CandidateSet candidates = board.CandidatesAt(roof);
                    if (!candidates.Contains(first) || !candidates.Contains(second) || candidates.Count != 3)
                    {
                        valid = false;
                        break;
                    }

                    int roofExtra = candidates.Digits.Single(digit => digit != first && digit != second);
                    if (extra == 0)
                    {
                        extra = roofExtra;
                    }
                    else if (extra != roofExtra)
                    {
                        valid = false;
                        break;
                    }
                }

                if (!valid || extra == 0)
                {
                    continue;
                }

                var eliminations = new List<Elimination>();
                var targets = new List<int>();
                foreach (int cell in UniqueRectangleSupport.CommonPeers(roofCells[0], roofCells[1]))
                {
                    if (cells.Contains(cell))
                    {
                        continue;
                    }

                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(extra))
                    {
                        eliminations.Add(new Elimination(cell, extra));
                        targets.Add(cell);
                    }
                }

                if (eliminations.Count == 0)
                {
                    continue;
                }

                string pairText = TechniqueText.FormatDigits([first, second]);
                string floorText = TechniqueText.JoinCells(floorCells);
                string roofText = TechniqueText.JoinCells(roofCells);
                return new TechniqueResult
                {
                    Technique = this,
                    Summary =
                        $"Unique Rectangle Type 2: {extra} in roofs {roofText} of the {pairText} rectangle; removes {extra} from {TechniqueText.JoinCells(targets)}",
                    Explanation =
                        $"The cells {TechniqueText.JoinCells(cells)} form a Unique Rectangle with {pairText}. The floor cells {floorText} contain only {pairText}; " +
                        $"the roof cells {roofText} each contain {pairText} plus {extra}. At least one roof must be {extra} to avoid the deadly {pairText} pattern. " +
                        $"Therefore {extra} cannot appear in any cell that sees both roofs: {TechniqueText.JoinEliminations(eliminations)}.",
                    Eliminations = eliminations,
                    HighlightCells = [.. cells],
                    HighlightCandidates =
                    [
                        .. cells.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))),
                    ],
                    FocusCells = targets,
                    FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                };
            }
        }

        return null;
    }
}
