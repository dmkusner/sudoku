using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// XYZ-Wing: a trivalue pivot {X,Y,Z} and two bivalue wings {X,Z} and {Y,Z}
/// that both see the pivot. Any cell seeing all three cells cannot contain Z.
/// </summary>
public sealed class XYZWing : ITechnique
{
    public static XYZWing Instance { get; } = new();

    private XYZWing()
    {
    }

    public string Id => "xyz-wing";

    public string Name => "XYZ-Wing";

    public TechniqueTier Tier => TechniqueTier.Wings;

    public int Rank => 920;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int pivot = 0; pivot < Board.CellCount; pivot++)
        {
            if (!board.IsEmpty(pivot))
            {
                continue;
            }

            CandidateSet pivotCandidates = board.CandidatesAt(pivot);
            if (pivotCandidates.Count != 3)
            {
                continue;
            }

            int[] pivotDigits = [.. pivotCandidates.Digits];
            var wings = new List<(int Cell, int First, int Second)>();
            foreach (int cell in Peers.Of(pivot))
            {
                if (!board.IsEmpty(cell))
                {
                    continue;
                }

                CandidateSet candidates = board.CandidatesAt(cell);
                if (candidates.Count != 2)
                {
                    continue;
                }

                // A wing is a two-digit subset of the pivot's three candidates.
                if (!pivotCandidates.Contains(candidates.Digits.First())
                    || !pivotCandidates.Contains(candidates.Digits.Last()))
                {
                    continue;
                }

                int[] digits = [.. candidates.Digits];
                wings.Add((cell, digits[0], digits[1]));
            }

            for (int i = 0; i < wings.Count; i++)
            {
                for (int j = i + 1; j < wings.Count; j++)
                {
                    (int wingX, int x1, int x2) = wings[i];
                    (int wingY, int y1, int y2) = wings[j];
                    if (wingX == wingY)
                    {
                        continue;
                    }

                    // They must overlap in exactly one digit Z and together cover all three pivot digits.
                    var shared = new List<int>();
                    foreach (int digit in new[] { x1, x2 })
                    {
                        if (digit == y1 || digit == y2)
                        {
                            shared.Add(digit);
                        }
                    }

                    if (shared.Count != 1)
                    {
                        continue;
                    }

                    int z = shared[0];
                    var unique = new List<int>();
                    foreach (int digit in new[] { x1, x2, y1, y2 })
                    {
                        if (digit != z && !unique.Contains(digit))
                        {
                            unique.Add(digit);
                        }
                    }

                    if (unique.Count != 2 || unique[0] == unique[1])
                    {
                        continue;
                    }

                    var eliminations = new List<Elimination>();
                    var targets = new List<int>();
                    for (int cell = 0; cell < Board.CellCount; cell++)
                    {
                        if (cell == pivot || cell == wingX || cell == wingY)
                        {
                            continue;
                        }

                        if (IsPeer(cell, pivot)
                            && IsPeer(cell, wingX)
                            && IsPeer(cell, wingY)
                            && board.IsEmpty(cell)
                            && board.CandidatesAt(cell).Contains(z))
                        {
                            eliminations.Add(new Elimination(cell, z));
                            targets.Add(cell);
                        }
                    }

                    if (eliminations.Count == 0)
                    {
                        continue;
                    }

                    string pivotName = Board.CellName(pivot);
                    string wingXName = Board.CellName(wingX);
                    string wingYName = Board.CellName(wingY);
                    string pivotText = TechniqueText.FormatDigits(pivotDigits);
                    string wingXText = TechniqueText.FormatDigits([x1, x2]);
                    string wingYText = TechniqueText.FormatDigits([y1, y2]);
                    return new TechniqueResult
                    {
                        Technique = this,
                        Summary =
                            $"XYZ-Wing: pivot {pivotName} {pivotText} with wings {wingXName} {wingXText} and {wingYName} {wingYText}; removes {z} from {TechniqueText.JoinCells(targets)}",
                        Explanation =
                            $"The pivot {pivotName} can be {pivotText}, and the two wings {wingXName} {wingXText} and {wingYName} {wingYText} both see it. " +
                            $"The wings share only {z}; if the pivot is {z}, it removes {z} from the cells seeing it, while if the pivot is either other digit, one of the wings must be {z}. " +
                            $"Therefore any cell seeing all three cells cannot contain {z}: {TechniqueText.JoinEliminations(eliminations)}.",
                        Eliminations = eliminations,
                        HighlightCells = [pivot, wingX, wingY],
                        HighlightCandidates =
                        [
                            .. pivotDigits.Select(d => new CandidateRef(pivot, d)),
                            .. new[] { x1, x2 }.Select(d => new CandidateRef(wingX, d)),
                            .. new[] { y1, y2 }.Select(d => new CandidateRef(wingY, d)),
                        ],
                        FocusCells = targets,
                        FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                    };
                }
            }
        }

        return null;
    }

    private static bool IsPeer(int first, int second) =>
        first != second
        && (Board.RowOf(first) == Board.RowOf(second)
            || Board.ColOf(first) == Board.ColOf(second)
            || Units.BoxOf(first) == Units.BoxOf(second));
}
