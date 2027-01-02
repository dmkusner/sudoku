using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Alternating Inference Chain (AIC): a chain of candidate nodes whose links alternate
/// strong and weak, starting and ending with strong links. At least one endpoint is true;
/// any candidate weakly linked to both endpoints is eliminated.
/// </summary>
public sealed class AlternatingInferenceChain : ITechnique
{
    private const int MaxPathNodes = 12;

    public static AlternatingInferenceChain Instance { get; } = new();

    private AlternatingInferenceChain()
    {
    }

    public string Id => "alternating-inference-chain";

    public string Name => "Alternating Inference Chain";

    public TechniqueTier Tier => TechniqueTier.Chains;

    public int Rank => 1200;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        const int nodeCount = Board.CellCount * 9;
        var present = new bool[nodeCount];
        var strong = new List<int>[nodeCount];
        var weak = new List<int>[nodeCount];
        for (int node = 0; node < nodeCount; node++)
        {
            strong[node] = [];
            weak[node] = [];
        }

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (board.IsEmpty(cell))
            {
                foreach (int digit in board.CandidatesAt(cell).Digits)
                {
                    present[Node(cell, digit)] = true;
                }
            }
        }

        // Strong links inside bivalue cells.
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            CandidateSet candidates = board.CandidatesAt(cell);
            if (candidates.Count == 2)
            {
                int[] digits = [.. candidates.Digits];
                AddStrongEdge(strong, Node(cell, digits[0]), Node(cell, digits[1]));
            }
        }

        // Strong links between conjugate candidates of one digit in a house.
        for (int digit = 1; digit <= 9; digit++)
        {
            foreach (House house in Units.All)
            {
                var positions = new List<int>(2);
                foreach (int cell in house.Cells)
                {
                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        positions.Add(cell);
                    }
                }

                if (positions.Count == 2)
                {
                    AddStrongEdge(strong, Node(positions[0], digit), Node(positions[1], digit));
                }
            }
        }

        // Weak links: two candidates in one cell, or the same digit in peer cells.
        var nodes = new List<int>();
        for (int node = 0; node < nodeCount; node++)
        {
            if (!present[node])
            {
                continue;
            }

            nodes.Add(node);
            int cell = node / 9;
            int digit = (node % 9) + 1;
            foreach (int otherDigit in board.CandidatesAt(cell).Digits)
            {
                if (otherDigit != digit && present[Node(cell, otherDigit)])
                {
                    AddWeakEdge(weak, node, Node(cell, otherDigit));
                }
            }

            foreach (int peer in Peers.Of(cell))
            {
                if (present[Node(peer, digit)])
                {
                    AddWeakEdge(weak, node, Node(peer, digit));
                }
            }
        }

        int budget = 150000;
        var path = new List<int>();
        var visited = new bool[nodeCount];
        foreach (int start in nodes)
        {
            if (strong[start].Count == 0)
            {
                continue;
            }

            path.Clear();
            Array.Clear(visited);
            path.Add(start);
            visited[start] = true;
            TechniqueResult? result = Search(board, start, path, visited, nextStrong: true, strong, weak, ref budget);
            if (result is not null)
            {
                return result;
            }

            if (budget <= 0)
            {
                return null;
            }
        }

        return null;
    }

    private TechniqueResult? Search(
        Board board,
        int start,
        List<int> path,
        bool[] visited,
        bool nextStrong,
        List<int>[] strong,
        List<int>[] weak,
        ref int budget)
    {
        if (--budget <= 0 || path.Count >= MaxPathNodes)
        {
            return null;
        }

        int current = path[^1];
        List<int> neighbors = nextStrong ? strong[current] : weak[current];
        foreach (int neighbor in neighbors)
        {
            if (visited[neighbor])
            {
                continue;
            }

            if (!nextStrong && !strong[neighbor].Exists(node => !visited[node]))
            {
                continue;
            }

            path.Add(neighbor);
            visited[neighbor] = true;

            if (nextStrong && path.Count >= 4 && path.Count % 2 == 0)
            {
                TechniqueResult? result = TryEliminate(board, start, neighbor, path);
                if (result is not null)
                {
                    return result;
                }
            }

            TechniqueResult? nested = Search(board, start, path, visited, !nextStrong, strong, weak, ref budget);
            if (nested is not null)
            {
                return nested;
            }

            visited[neighbor] = false;
            path.RemoveAt(path.Count - 1);

            if (budget <= 0)
            {
                return null;
            }
        }

        return null;
    }

    private TechniqueResult? TryEliminate(Board board, int start, int end, List<int> path)
    {
        var eliminations = new List<Elimination>();
        var targets = new List<int>();
        for (int node = 0; node < Board.CellCount * 9; node++)
        {
            if (path.Contains(node) || !IsPresent(board, node))
            {
                continue;
            }

            if (!IsWeaklyLinked(board, node, start) || !IsWeaklyLinked(board, node, end))
            {
                continue;
            }

            int cell = node / 9;
            int digit = (node % 9) + 1;
            eliminations.Add(new Elimination(cell, digit));
            if (!targets.Contains(node))
            {
                targets.Add(node);
            }
        }

        if (eliminations.Count == 0)
        {
            return null;
        }

        int startCell = start / 9;
        int endCell = end / 9;
        int startDigit = (start % 9) + 1;
        int endDigit = (end % 9) + 1;
        string pathText = string.Join(" - ", path.Select(node =>
        {
            int cell = node / 9;
            int digit = (node % 9) + 1;
            return $"{Board.CellName(cell)}({digit})";
        }));
        string targetText = TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct());
        return new TechniqueResult
        {
            Technique = this,
            Summary =
                $"Alternating Inference Chain: {Board.CellName(startCell)}({startDigit}) to {Board.CellName(endCell)}({endDigit}) eliminates {TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct())}",
            Explanation =
                $"The alternating chain {pathText} starts and ends with strong links, so at least one endpoint must be true. " +
                $"Every listed target candidate is weakly linked to both endpoints, so it cannot be true whichever endpoint is true: " +
                $"{TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = [.. path.Select(node => node / 9).Distinct()],
            HighlightCandidates = [.. path.Select(node => new CandidateRef(node / 9, (node % 9) + 1))],
            CandidateHighlightGroups = [
                new("Even path positions", [.. path.Where((_, index) => index % 2 == 0).Select(node => new CandidateRef(node / 9, (node % 9) + 1))]),
                new("Odd path positions", [.. path.Where((_, index) => index % 2 != 0).Select(node => new CandidateRef(node / 9, (node % 9) + 1))]),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private static bool IsPresent(Board board, int node)
    {
        int cell = node / 9;
        int digit = (node % 9) + 1;
        return board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit);
    }

    private static bool IsWeaklyLinked(Board board, int first, int second)
    {
        int firstCell = first / 9;
        int firstDigit = (first % 9) + 1;
        int secondCell = second / 9;
        int secondDigit = (second % 9) + 1;
        if (firstCell == secondCell)
        {
            return firstDigit != secondDigit;
        }

        return firstDigit == secondDigit && UniqueRectangleSupport.IsPeer(firstCell, secondCell);
    }

    private static int Node(int cell, int digit) => (cell * 9) + (digit - 1);

    private static void AddStrongEdge(List<int>[] graph, int first, int second)
    {
        if (!graph[first].Contains(second))
        {
            graph[first].Add(second);
        }

        if (!graph[second].Contains(first))
        {
            graph[second].Add(first);
        }
    }

    private static void AddWeakEdge(List<int>[] graph, int first, int second)
    {
        if (!graph[first].Contains(second))
        {
            graph[first].Add(second);
        }

        if (!graph[second].Contains(first))
        {
            graph[second].Add(first);
        }
    }
}
