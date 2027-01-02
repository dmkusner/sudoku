using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Multi-digit coloring over strong links between candidates.</summary>
public sealed class ThreeDMedusa : ITechnique
{
    private const int NodeCount = Board.CellCount * 9;

    public static ThreeDMedusa Instance { get; } = new();

    private ThreeDMedusa()
    {
    }

    public string Id => "3d-medusa";

    public string Name => "3D Medusa";

    public TechniqueTier Tier => TechniqueTier.Coloring;

    public int Rank => 1070;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        bool[] present = BuildPresent(board);
        List<int>[] strong = BuildStrongLinks(board, present);
        var colors = new int[NodeCount];
        Array.Fill(colors, -1);

        for (int start = 0; start < NodeCount; start++)
        {
            if (!present[start] || colors[start] >= 0 || strong[start].Count == 0)
            {
                continue;
            }

            List<int> component = [];
            var queue = new Queue<int>();
            colors[start] = 0;
            queue.Enqueue(start);
            bool bipartite = true;
            while (queue.Count > 0)
            {
                int node = queue.Dequeue();
                component.Add(node);
                foreach (int neighbor in strong[node])
                {
                    if (colors[neighbor] < 0)
                    {
                        colors[neighbor] = 1 - colors[node];
                        queue.Enqueue(neighbor);
                    }
                    else if (colors[neighbor] == colors[node])
                    {
                        bipartite = false;
                    }
                }
            }

            if (!bipartite || component.Count < 2)
            {
                continue;
            }

            TechniqueResult? wrap = FindWrap(component, colors);
            if (wrap is not null)
            {
                return wrap;
            }

            TechniqueResult? trap = FindTrap(present, component, colors);
            if (trap is not null)
            {
                return trap;
            }
        }

        return null;
    }

    private TechniqueResult? FindWrap(List<int> component, int[] colors)
    {
        for (int color = 0; color <= 1; color++)
        {
            for (int firstIndex = 0; firstIndex < component.Count; firstIndex++)
            {
                int first = component[firstIndex];
                if (colors[first] != color)
                {
                    continue;
                }

                for (int secondIndex = firstIndex + 1; secondIndex < component.Count; secondIndex++)
                {
                    int second = component[secondIndex];
                    if (colors[second] != color || !AreWeaklyLinked(first, second))
                    {
                        continue;
                    }

                    Elimination[] eliminationsForColor =
                    [
                        .. component.Where(node => colors[node] == color)
                            .Select(NodeElimination),
                    ];
                    string firstName = CandidateName(first);
                    string secondName = CandidateName(second);
                    string colorName = color == 0 ? "first" : "second";
                    return CreateResult(
                        component,
                        colors,
                        eliminationsForColor,
                        $"3D Medusa: the {colorName} color conflicts at {firstName} and {secondName}",
                        $"Candidates {firstName} and {secondName} have the {colorName} color but cannot both be true. That color is impossible, so all candidates of that color are eliminated.");
                }
            }
        }

        return null;

        static Elimination NodeElimination(int node) => new(node / 9, (node % 9) + 1);
    }

    private TechniqueResult? FindTrap(
        bool[] present,
        List<int> component,
        int[] colors)
    {
        for (int target = 0; target < NodeCount; target++)
        {
            if (!present[target] || component.Contains(target))
            {
                continue;
            }

            bool seesFirstColor = false;
            bool seesSecondColor = false;
            foreach (int node in component)
            {
                if (!AreWeaklyLinked(target, node))
                {
                    continue;
                }

                if (colors[node] == 0)
                {
                    seesFirstColor = true;
                }
                else
                {
                    seesSecondColor = true;
                }

                if (seesFirstColor && seesSecondColor)
                {
                    int digit = (target % 9) + 1;
                    int cell = target / 9;
                    return CreateResult(
                        component,
                        colors,
                        [new Elimination(cell, digit)],
                        $"3D Medusa: {CandidateName(target)} sees both colors; remove {digit}",
                        $"The strong links color this component in two alternatives. {CandidateName(target)} conflicts with candidates in both color groups, so it is false whichever color is true.");
                }
            }
        }

        return null;
    }

    private TechniqueResult CreateResult(
        List<int> component,
        int[] colors,
        IReadOnlyList<Elimination> eliminations,
        string summary,
        string explanation)
    {
        return new TechniqueResult
        {
            Technique = this,
            Summary = summary,
            Explanation = explanation,
            Eliminations = eliminations,
            HighlightCells = [.. component.Select(node => node / 9).Distinct()],
            HighlightCandidates = [.. component.Select(node => new CandidateRef(node / 9, (node % 9) + 1))],
            CandidateHighlightGroups = [
                new("Color A", [.. component.Where(node => colors[node] == 0).Select(node => new CandidateRef(node / 9, (node % 9) + 1))]),
                new("Color B", [.. component.Where(node => colors[node] == 1).Select(node => new CandidateRef(node / 9, (node % 9) + 1))]),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private static bool[] BuildPresent(Board board)
    {
        var present = new bool[NodeCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            foreach (int digit in board.CandidatesAt(cell).Digits)
            {
                present[Node(cell, digit)] = true;
            }
        }

        return present;
    }

    private static List<int>[] BuildStrongLinks(Board board, bool[] present)
    {
        var strong = Enumerable.Range(0, NodeCount).Select(_ => new List<int>()).ToArray();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            int[] candidates = [.. board.CandidatesAt(cell).Digits];
            if (candidates.Length == 2)
            {
                AddStrongEdge(strong, Node(cell, candidates[0]), Node(cell, candidates[1]));
            }
        }

        for (int digit = 1; digit <= 9; digit++)
        {
            foreach (House house in Units.All)
            {
                int[] positions =
                [
                    .. house.Cells.Where(cell => present[Node(cell, digit)]),
                ];
                if (positions.Length == 2)
                {
                    AddStrongEdge(strong, Node(positions[0], digit), Node(positions[1], digit));
                }
            }
        }

        return strong;
    }

    private static bool AreWeaklyLinked(int first, int second)
    {
        int firstCell = first / 9;
        int firstDigit = (first % 9) + 1;
        int secondCell = second / 9;
        int secondDigit = (second % 9) + 1;
        if (firstCell == secondCell)
        {
            return firstDigit != secondDigit;
        }

        return firstDigit == secondDigit &&
            UniqueRectangleSupport.IsPeer(firstCell, secondCell);
    }

    private static int Node(int cell, int digit) => (cell * 9) + digit - 1;

    private static string CandidateName(int node) =>
        $"{Board.CellName(node / 9)}({(node % 9) + 1})";

    private static void AddStrongEdge(List<int>[] graph, int first, int second)
    {
        if (!graph[first].Contains(second))
        {
            graph[first].Add(second);
            graph[second].Add(first);
        }
    }
}
