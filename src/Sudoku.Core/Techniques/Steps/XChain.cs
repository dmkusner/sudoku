using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// X-Chain: a single-digit alternating chain that starts and ends with strong
/// (conjugate-pair) links. At least one endpoint is true, so any candidate of that digit
/// seeing both endpoints is eliminated.
/// </summary>
public sealed class XChain : ITechnique
{
    public static XChain Instance { get; } = new();

    private XChain()
    {
    }

    public string Id => "x-chain";

    public string Name => "X-Chain";

    public TechniqueTier Tier => TechniqueTier.Chains;

    public int Rank => 1100;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int digit = 1; digit <= 9; digit++)
        {
            bool[] candidates = new bool[Board.CellCount];
            var cells = new List<int>();
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                {
                    candidates[cell] = true;
                    cells.Add(cell);
                }
            }

            if (cells.Count < 4)
            {
                continue;
            }

            var strong = new List<int>[Board.CellCount];
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                strong[cell] = [];
            }

            foreach (House house in Units.All)
            {
                var positions = new List<int>(2);
                foreach (int cell in house.Cells)
                {
                    if (candidates[cell])
                    {
                        positions.Add(cell);
                    }
                }

                if (positions.Count == 2)
                {
                    if (!strong[positions[0]].Contains(positions[1]))
                    {
                        strong[positions[0]].Add(positions[1]);
                    }

                    if (!strong[positions[1]].Contains(positions[0]))
                    {
                        strong[positions[1]].Add(positions[0]);
                    }
                }
            }

            int budget = 100000;
            var path = new List<int>();
            var visited = new bool[Board.CellCount];
            foreach (int start in cells)
            {
                if (strong[start].Count == 0)
                {
                    continue;
                }

                path.Clear();
                Array.Clear(visited);
                path.Add(start);
                visited[start] = true;
                TechniqueResult? found = Search(board, digit, start, path, visited, nextStrong: true, strong, candidates, ref budget);
                if (found is not null)
                {
                    return found;
                }

                if (budget <= 0)
                {
                    break;
                }
            }
        }

        return null;
    }

    private TechniqueResult? Search(
        Board board,
        int digit,
        int start,
        List<int> path,
        bool[] visited,
        bool nextStrong,
        List<int>[] strong,
        bool[] candidates,
        ref int budget)
    {
        if (--budget <= 0)
        {
            return null;
        }

        IEnumerable<int> neighbors = nextStrong
            ? strong[path[^1]]
            : Enumerable.Range(0, Board.CellCount).Where(cell => candidates[cell] && !visited[cell] && UniqueRectangleSupport.IsPeer(cell, path[^1]));

        foreach (int neighbor in neighbors)
        {
            if (nextStrong)
            {
                if (visited[neighbor])
                {
                    continue;
                }

                path.Add(neighbor);
                visited[neighbor] = true;
                if (path.Count % 2 == 0 && path.Count >= 4)
                {
                    TechniqueResult? result = TryEliminate(board, digit, start, neighbor, path);
                    if (result is not null)
                    {
                        return result;
                    }
                }

                TechniqueResult? nested = Search(board, digit, start, path, visited, nextStrong: false, strong, candidates, ref budget);
                if (nested is not null)
                {
                    return nested;
                }

                visited[neighbor] = false;
                path.RemoveAt(path.Count - 1);
            }
            else
            {
                if (visited[neighbor] || strong[neighbor].Count == 0)
                {
                    continue;
                }

                path.Add(neighbor);
                visited[neighbor] = true;
                TechniqueResult? nested = Search(board, digit, start, path, visited, nextStrong: true, strong, candidates, ref budget);
                if (nested is not null)
                {
                    return nested;
                }

                visited[neighbor] = false;
                path.RemoveAt(path.Count - 1);
            }

            if (budget <= 0)
            {
                return null;
            }
        }

        return null;
    }

    private TechniqueResult? TryEliminate(Board board, int digit, int start, int end, List<int> path)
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
        return new TechniqueResult
        {
            Technique = this,
            Summary =
                $"X-Chain: alternating {digit}-chain from {startName} to {endName}; removes {digit} from {TechniqueText.JoinCells(targets)}",
            Explanation =
                $"The candidates for {digit} form an alternating strong/weak chain starting at {startName} and ending at {endName}. " +
                $"The chain begins and ends with a strong link, so at least one endpoint must be {digit}. " +
                $"Any cell that sees both endpoints cannot be {digit}: {TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = [.. path],
            HighlightCandidates = [.. path.Select(cell => new CandidateRef(cell, digit))],
            CandidateHighlightGroups = [
                new("Even path positions", [.. path.Where((_, index) => index % 2 == 0).Select(cell => new CandidateRef(cell, digit))]),
                new("Odd path positions", [.. path.Where((_, index) => index % 2 != 0).Select(cell => new CandidateRef(cell, digit))]),
            ],
            FocusCells = targets,
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }
}
