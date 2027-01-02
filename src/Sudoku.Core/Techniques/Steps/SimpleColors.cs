using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Simple Colors (single-digit coloring): conjugate links for one digit form components
/// whose candidates alternate between two colors. A color with two candidates in a house
/// is false (color wrap); a candidate outside the component that sees both colors is
/// eliminated (color trap).
/// </summary>
public sealed class SimpleColors : ITechnique
{
    public static SimpleColors Instance { get; } = new();

    private SimpleColors()
    {
    }

    public string Id => "simple-colors";

    public string Name => "Simple Colors";

    public TechniqueTier Tier => TechniqueTier.Coloring;

    public int Rank => 1000;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int digit = 1; digit <= 9; digit++)
        {
            bool[] candidates = CandidateCells(board, digit);
            if (!candidates.Contains(true))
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
                    AddUniqueEdge(strong, positions[0], positions[1]);
                }
            }

            var color = new int[Board.CellCount];
            Array.Fill(color, -1);
            for (int start = 0; start < Board.CellCount; start++)
            {
                if (!candidates[start] || color[start] >= 0 || strong[start].Count == 0)
                {
                    continue;
                }

                var component = new List<int>();
                var queue = new Queue<int>();
                color[start] = 0;
                queue.Enqueue(start);
                bool bipartite = true;
                while (queue.Count > 0)
                {
                    int cell = queue.Dequeue();
                    component.Add(cell);
                    foreach (int neighbor in strong[cell])
                    {
                        if (color[neighbor] < 0)
                        {
                            color[neighbor] = 1 - color[cell];
                            queue.Enqueue(neighbor);
                        }
                        else if (color[neighbor] == color[cell])
                        {
                            bipartite = false;
                        }
                    }
                }

                if (!bipartite || component.Count < 2)
                {
                    continue;
                }

                component.Sort();

                // Color wrap: two same-colored candidates in a house make that color impossible.
                for (int falseColor = 0; falseColor < 2; falseColor++)
                {
                    var conflictHouse = default(House);
                    bool conflict = false;
                    foreach (House house in Units.All)
                    {
                        int count = 0;
                        foreach (int cell in component)
                        {
                            if (color[cell] == falseColor && house.Cells.Contains(cell))
                            {
                                count++;
                            }
                        }

                        if (count >= 2)
                        {
                            conflict = true;
                            conflictHouse = house;
                            break;
                        }
                    }

                    if (!conflict)
                    {
                        continue;
                    }

                    var eliminations = component
                        .Where(cell => color[cell] == falseColor)
                        .Select(cell => new Elimination(cell, digit))
                        .ToList();
                    string colorName = falseColor == 0 ? "first" : "second";
                    string cellsText = TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex));
                    return new TechniqueResult
                    {
                        Technique = this,
                        Summary =
                            $"Simple Colors: {colorName} color for {digit} repeats in {conflictHouse.Name}; removes {digit} from {cellsText}",
                        Explanation =
                            $"Treat the conjugate links for {digit} as alternating colors. Two candidates of the {colorName} color appear in {conflictHouse.Name}, so that color cannot be true. " +
                            $"The other color must be true, and every {colorName}-colored candidate for {digit} is eliminated: {TechniqueText.JoinEliminations(eliminations)}.",
                        Eliminations = eliminations,
                        HighlightCells = component,
                        HighlightCandidates = [.. component.Select(cell => new CandidateRef(cell, digit))],
                        CandidateHighlightGroups = [
                            new("Color A", [.. component.Where(cell => color[cell] == 0).Select(cell => new CandidateRef(cell, digit))]),
                            new("Color B", [.. component.Where(cell => color[cell] == 1).Select(cell => new CandidateRef(cell, digit))]),
                        ],
                        FocusCells = [.. eliminations.Select(e => e.CellIndex)],
                        FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                    };
                }

                // Color trap: an outside candidate seeing both colors cannot be true.
                var traps = new List<Elimination>();
                foreach (int cell in Enumerable.Range(0, Board.CellCount))
                {
                    if (!candidates[cell] || color[cell] >= 0)
                    {
                        continue;
                    }

                    bool seesZero = false;
                    bool seesOne = false;
                    foreach (int member in component)
                    {
                        if (!UniqueRectangleSupport.IsPeer(cell, member))
                        {
                            continue;
                        }

                        if (color[member] == 0)
                        {
                            seesZero = true;
                        }
                        else
                        {
                            seesOne = true;
                        }

                        if (seesZero && seesOne)
                        {
                            break;
                        }
                    }

                    if (seesZero && seesOne)
                    {
                        traps.Add(new Elimination(cell, digit));
                    }
                }

                if (traps.Count == 0)
                {
                    continue;
                }

                string trapCells = TechniqueText.JoinCells(traps.Select(e => e.CellIndex));
                return new TechniqueResult
                {
                    Technique = this,
                    Summary = $"Simple Colors: {trapCells} sees both colors for {digit}; removes {digit}",
                    Explanation =
                        $"The conjugate links for {digit} divide the candidates into two alternating colors; either one color is entirely true or the other is. " +
                        $"The cell(s) {trapCells} see candidates of both colors. Whichever color is true, {digit} would be eliminated from that cell, so {digit} cannot go there.",
                    Eliminations = traps,
                    HighlightCells = component,
                    HighlightCandidates = [.. component.Select(cell => new CandidateRef(cell, digit))],
                    CandidateHighlightGroups = [
                        new("Color A", [.. component.Where(cell => color[cell] == 0).Select(cell => new CandidateRef(cell, digit))]),
                        new("Color B", [.. component.Where(cell => color[cell] == 1).Select(cell => new CandidateRef(cell, digit))]),
                    ],
                    FocusCells = [.. traps.Select(e => e.CellIndex)],
                    FocusCandidates = [.. traps.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                };
            }
        }

        return null;
    }

    private static bool[] CandidateCells(Board board, int digit)
    {
        var result = new bool[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            result[cell] = board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit);
        }

        return result;
    }

    private static void AddUniqueEdge(List<int>[] graph, int first, int second)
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
