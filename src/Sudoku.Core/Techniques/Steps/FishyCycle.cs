using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Fishy Cycle (X-Cycle): a closed loop of alternating strong and weak links for one
/// digit. Candidates of one parity in the loop are all true or all false, so a candidate
/// seeing both parities can be eliminated, and a same-parity clash in a house makes
/// that parity false.
/// </summary>
public sealed class FishyCycle : ITechnique
{
    public static FishyCycle Instance { get; } = new();

    private FishyCycle()
    {
    }

    public string Id => "fishy-cycle";

    public string Name => "Fishy Cycle";

    public TechniqueTier Tier => TechniqueTier.Coloring;

    public int Rank => 1050;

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

            int budget = 50000;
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

        IEnumerable<int> neighbors = nextStrong ? strong[path[^1]] : Enumerable.Range(0, Board.CellCount).Where(cell => candidates[cell] && UniqueRectangleSupport.IsPeer(cell, path[^1]));
        foreach (int neighbor in neighbors)
        {
            if (nextStrong)
            {
                if (neighbor == start || visited[neighbor])
                {
                    continue;
                }

                path.Add(neighbor);
                visited[neighbor] = true;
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
                if (neighbor == start)
                {
                    if (path.Count >= 4 && path.Count % 2 == 0)
                    {
                        TechniqueResult? closed = BuildClosedCycle(board, digit, path);
                        if (closed is not null)
                        {
                            return closed;
                        }
                    }

                    continue;
                }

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

    private TechniqueResult? BuildClosedCycle(Board board, int digit, List<int> path)
    {
        var eliminations = new List<Elimination>();
        for (int parity = 0; parity < 2; parity++)
        {
            var parityCells = path.Where((_, index) => index % 2 == parity).ToList();
            for (int i = 0; i < parityCells.Count; i++)
            {
                for (int j = i + 1; j < parityCells.Count; j++)
                {
                    if (UniqueRectangleSupport.IsPeer(parityCells[i], parityCells[j]))
                    {
                        return BuildResult(
                            digit,
                            path,
                            [.. parityCells.Select(cell => new Elimination(cell, digit))],
                            $"Fishy Cycle: {digit} repeats on one parity in a unit; removes {digit} from {TechniqueText.JoinCells(parityCells)}",
                            $"The alternating strong/weak loop for {digit} has two parity colors, one of which must be true. " +
                            $"Two candidates of the same parity share a unit, so that parity cannot be true; every candidate of that parity in the loop is eliminated.");
                    }
                }
            }
        }

        var traps = new List<Elimination>();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (path.Contains(cell) || !board.IsEmpty(cell) || !board.CandidatesAt(cell).Contains(digit))
            {
                continue;
            }

            bool seesEven = false;
            bool seesOdd = false;
            for (int index = 0; index < path.Count; index++)
            {
                if (!UniqueRectangleSupport.IsPeer(cell, path[index]))
                {
                    continue;
                }

                if (index % 2 == 0)
                {
                    seesEven = true;
                }
                else
                {
                    seesOdd = true;
                }
            }

            if (seesEven && seesOdd)
            {
                traps.Add(new Elimination(cell, digit));
            }
        }

        if (traps.Count == 0)
        {
            return null;
        }

        string targets = TechniqueText.JoinCells(traps.Select(e => e.CellIndex));
        return BuildResult(
            digit,
            path,
            traps,
            $"Fishy Cycle: {targets} sees both parities of the {digit} loop; removes {digit}",
            $"The closed strong/weak loop for {digit} alternates two parities; one parity is true and the other false. " +
            $"The cell(s) {targets} see candidates from both parities, so whichever parity is true rules out {digit} there.");
    }

    private TechniqueResult BuildResult(
        int digit,
        List<int> path,
        List<Elimination> eliminations,
        string summary,
        string explanation)
    {
        return new TechniqueResult
        {
            Technique = this,
            Summary = summary,
            Explanation = explanation,
            Eliminations = eliminations,
            HighlightCells = [.. path],
            HighlightCandidates = [.. path.Select(cell => new CandidateRef(cell, digit))],
            CandidateHighlightGroups = [
                new("Even path positions", [.. path.Where((_, index) => index % 2 == 0).Select(cell => new CandidateRef(cell, digit))]),
                new("Odd path positions", [.. path.Where((_, index) => index % 2 != 0).Select(cell => new CandidateRef(cell, digit))]),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }
}
