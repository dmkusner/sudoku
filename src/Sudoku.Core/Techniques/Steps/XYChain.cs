using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// XY-Chain: a chain of bivalue cells in which consecutive cells see each other and
/// share one candidate, starting and ending with the same digit X. At least one
/// endpoint is X, so X can be eliminated from cells seeing both endpoint cells.
/// </summary>
public sealed class XYChain : ITechnique
{
    private const int MaxPathCells = 16;

    public static XYChain Instance { get; } = new();

    private XYChain()
    {
    }

    public string Id => "xy-chain";

    public string Name => "XY-Chain";

    public TechniqueTier Tier => TechniqueTier.Chains;

    public int Rank => 1150;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        var bivalue = new (int First, int Second)[Board.CellCount];
        var cells = new List<int>();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                bivalue[cell] = (-1, -1);
                continue;
            }

            CandidateSet candidates = board.CandidatesAt(cell);
            if (candidates.Count == 2)
            {
                int[] digits = [.. candidates.Digits];
                bivalue[cell] = (digits[0], digits[1]);
                cells.Add(cell);
            }
            else
            {
                bivalue[cell] = (-1, -1);
            }
        }

        if (cells.Count < 3)
        {
            return null;
        }

        int budget = 200000;
        var path = new List<int>();
        var visited = new bool[Board.CellCount];
        foreach (int start in cells)
        {
            foreach (int endpointDigit in new[] { bivalue[start].First, bivalue[start].Second })
            {
                int exitDigit = bivalue[start].First == endpointDigit ? bivalue[start].Second : bivalue[start].First;
                path.Clear();
                Array.Clear(visited);
                path.Add(start);
                visited[start] = true;
                TechniqueResult? result = Search(
                    board,
                    start,
                    endpointDigit,
                    exitDigit,
                    bivalue,
                    cells,
                    path,
                    visited,
                    ref budget);
                if (result is not null)
                {
                    return result;
                }

                if (budget <= 0)
                {
                    return null;
                }
            }
        }

        return null;
    }

    private TechniqueResult? Search(
        Board board,
        int start,
        int endpointDigit,
        int linkDigit,
        (int First, int Second)[] bivalue,
        List<int> cells,
        List<int> path,
        bool[] visited,
        ref int budget)
    {
        if (--budget <= 0 || path.Count >= MaxPathCells)
        {
            return null;
        }

        int current = path[^1];
        foreach (int next in cells)
        {
            if (visited[next] || !UniqueRectangleSupport.IsPeer(current, next))
            {
                continue;
            }

            (int first, int second) = bivalue[next];
            if (first != linkDigit && second != linkDigit)
            {
                continue;
            }

            int nextLink = first == linkDigit ? second : first;
            path.Add(next);
            visited[next] = true;

            if (nextLink == endpointDigit && path.Count >= 2)
            {
                TechniqueResult? result = TryEliminate(board, endpointDigit, start, next, path, bivalue);
                if (result is not null)
                {
                    return result;
                }
            }

            TechniqueResult? nested = Search(
                board,
                start,
                endpointDigit,
                nextLink,
                bivalue,
                cells,
                path,
                visited,
                ref budget);
            if (nested is not null)
            {
                return nested;
            }

            visited[next] = false;
            path.RemoveAt(path.Count - 1);

            if (budget <= 0)
            {
                return null;
            }
        }

        return null;
    }

    private TechniqueResult? TryEliminate(
        Board board,
        int digit,
        int start,
        int end,
        List<int> path,
        (int First, int Second)[] bivalue)
    {
        var eliminations = new List<Elimination>();
        var targets = new List<int>();
        foreach (int cell in UniqueRectangleSupport.CommonPeers(start, end))
        {
            if (path.Contains(cell) || !board.IsEmpty(cell) || !board.CandidatesAt(cell).Contains(digit))
            {
                continue;
            }

            eliminations.Add(new Elimination(cell, digit));
            targets.Add(cell);
        }

        if (eliminations.Count == 0)
        {
            return null;
        }

        string startName = Board.CellName(start);
        string endName = Board.CellName(end);
        string chainText = TechniqueText.JoinCells(path);
        return new TechniqueResult
        {
            Technique = this,
            Summary =
                $"XY-Chain: bivalue chain {chainText} forces {digit} at an endpoint; removes {digit} from {TechniqueText.JoinCells(targets)}",
            Explanation =
                $"The cells {chainText} form a chain of bivalue cells: each consecutive pair sees the other and shares one digit. " +
                $"Starting from {startName} with {digit} impossible forces the chain along to {endName} = {digit}; the reverse direction gives the same result from the other end. " +
                $"So at least one of {startName} and {endName} must be {digit}, and any cell seeing both cannot contain {digit}: {TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = [.. path],
            HighlightCandidates =
            [
                .. path.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(d => new CandidateRef(cell, d))),
            ],
            CandidateHighlightGroups = [
                new("Even chain cells", [.. path.Where((_, index) => index % 2 == 0).SelectMany(cell => board.CandidatesAt(cell).Digits.Select(d => new CandidateRef(cell, d)))]),
                new("Odd chain cells", [.. path.Where((_, index) => index % 2 != 0).SelectMany(cell => board.CandidatesAt(cell).Digits.Select(d => new CandidateRef(cell, d)))]),
            ],
            FocusCells = targets,
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }
}
