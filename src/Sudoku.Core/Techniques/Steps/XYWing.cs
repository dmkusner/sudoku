using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// XY-Wing (Y-Wing): a bivalue pivot {X,Y} and two bivalue wings {X,Z} and {Y,Z}
/// that both see the pivot. Any cell seeing both wings cannot contain Z.
/// </summary>
public sealed class XYWing : ITechnique
{
    public static XYWing Instance { get; } = new();

    private XYWing()
    {
    }

    public string Id => "xy-wing";

    public string Name => "XY-Wing";

    public TechniqueTier Tier => TechniqueTier.Wings;

    public int Rank => 900;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int pivot = 0; pivot < Board.CellCount; pivot++)
        {
            if (!TryBivalue(board, pivot, out int pivotA, out int pivotB))
            {
                continue;
            }

            var wings = new List<(int Cell, int Shared, int Other)>();
            foreach (int cell in Peers.Of(pivot))
            {
                if (!TryBivalue(board, cell, out int a, out int b))
                {
                    continue;
                }

                bool containsA = a == pivotA || b == pivotA;
                bool containsB = a == pivotB || b == pivotB;
                if (containsA == containsB)
                {
                    continue; // shares either both or neither pivot candidate
                }

                if (containsA)
                {
                    int other = a == pivotA ? b : a;
                    wings.Add((cell, pivotA, other));
                }
                else
                {
                    int other = a == pivotB ? b : a;
                    wings.Add((cell, pivotB, other));
                }
            }

            for (int i = 0; i < wings.Count; i++)
            {
                for (int j = i + 1; j < wings.Count; j++)
                {
                    (int wingX, int sharedX, int otherX) = wings[i];
                    (int wingY, int sharedY, int otherY) = wings[j];
                    if (sharedX == sharedY || otherX != otherY)
                    {
                        continue;
                    }

                    int z = otherX;
                    if (z == pivotA || z == pivotB)
                    {
                        continue;
                    }

                    var eliminations = new List<Elimination>();
                    var targets = new List<int>();
                    foreach (int cell in CommonPeers(wingX, wingY))
                    {
                        if (cell == pivot || cell == wingX || cell == wingY)
                        {
                            continue;
                        }

                        if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(z))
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
                    string pivotSet = TechniqueText.FormatDigits([pivotA, pivotB]);
                    int x = sharedX;
                    int y = sharedY;
                    return new TechniqueResult
                    {
                        Technique = this,
                        Summary =
                            $"XY-Wing: pivot {pivotName} {pivotSet} with wings {wingXName} {{{x}, {z}}} and {wingYName} {{{y}, {z}}}; removes {z} from {TechniqueText.JoinCells(targets)}",
                        Explanation =
                            $"The pivot {pivotName} has candidates {pivotSet}. The wings {wingXName} {{{x}, {z}}} and {wingYName} {{{y}, {z}}} both see the pivot. " +
                            $"If the pivot is {x}, then {wingXName} must be {z}; if the pivot is {y}, then {wingYName} must be {z}. " +
                            $"So at least one wing is {z}, and {z} is eliminated from every cell seeing both wings: {TechniqueText.JoinEliminations(eliminations)}.",
                        Eliminations = eliminations,
                        HighlightCells = [pivot, wingX, wingY],
                        HighlightCandidates =
                        [
                            .. new[] { pivotA, pivotB }.Select(d => new CandidateRef(pivot, d)),
                            .. new[] { x, z }.Select(d => new CandidateRef(wingX, d)),
                            .. new[] { y, z }.Select(d => new CandidateRef(wingY, d)),
                        ],
                        FocusCells = targets,
                        FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                    };
                }
            }
        }

        return null;
    }

    private static bool TryBivalue(Board board, int cell, out int first, out int second)
    {
        first = 0;
        second = 0;
        if (!board.IsEmpty(cell))
        {
            return false;
        }

        CandidateSet candidates = board.CandidatesAt(cell);
        if (candidates.Count != 2)
        {
            return false;
        }

        using IEnumerator<int> enumerator = candidates.Digits.GetEnumerator();
        enumerator.MoveNext();
        first = enumerator.Current;
        enumerator.MoveNext();
        second = enumerator.Current;
        return true;
    }

    private static IEnumerable<int> CommonPeers(int first, int second)
    {
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (cell != first && cell != second && IsPeer(first, cell) && IsPeer(second, cell))
            {
                yield return cell;
            }
        }
    }

    private static bool IsPeer(int first, int second) =>
        first != second
        && (Board.RowOf(first) == Board.RowOf(second)
            || Board.ColOf(first) == Board.ColOf(second)
            || Units.BoxOf(first) == Units.BoxOf(second));
}
