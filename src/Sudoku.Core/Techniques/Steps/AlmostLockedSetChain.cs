using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Finds eliminations along simple chains of almost-locked sets.</summary>
public sealed class AlmostLockedSetChain : ITechnique
{
    private const int MaxSets = 5;
    private const int SearchBudget = 150_000;

    private sealed record Link(int Target, ushort RestrictedCandidates);

    public static AlmostLockedSetChain Instance { get; } = new();

    private AlmostLockedSetChain()
    {
    }

    public string Id => "almost-locked-set-chain";

    public string Name => "Almost Locked Set Chain";

    public TechniqueTier Tier => TechniqueTier.Forcing;

    public int Rank => 1220;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        List<AlmostLockedSet> sets = AlmostLockedSetSupport.Find(board);
        if (sets.Count < 3)
        {
            return null;
        }

        List<Link>[] links = BuildLinks(board, sets);
        var path = new List<int>(MaxSets);
        var linkDigits = new List<int>(MaxSets - 1);
        var visited = new bool[sets.Count];
        int budget = SearchBudget;

        for (int start = 0; start < sets.Count && budget > 0; start++)
        {
            path.Clear();
            linkDigits.Clear();
            Array.Clear(visited);
            path.Add(start);
            visited[start] = true;
            TechniqueResult? result = Search(
                board,
                sets,
                links,
                start,
                path,
                linkDigits,
                visited,
                ref budget);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    private TechniqueResult? Search(
        Board board,
        List<AlmostLockedSet> sets,
        List<Link>[] links,
        int start,
        List<int> path,
        List<int> linkDigits,
        bool[] visited,
        ref int budget)
    {
        foreach (Link link in links[path[^1]])
        {
            if (--budget <= 0 || path.Count >= MaxSets)
            {
                return null;
            }

            int next = link.Target;
            if (visited[next] || path.Any(index => !AlmostLockedSetSupport.AreDisjoint(sets[index], sets[next])))
            {
                continue;
            }

            foreach (int linkDigit in new CandidateSet(link.RestrictedCandidates).Digits)
            {
                if (linkDigits.Any(digit => digit == linkDigit))
                {
                    continue;
                }

                path.Add(next);
                linkDigits.Add(linkDigit);
                visited[next] = true;

                if (path.Count >= 3)
                {
                    ushort endpointCandidates =
                        (ushort)(sets[start].CandidateMask & sets[next].CandidateMask);
                    ushort usedLinks = 0;
                    foreach (int usedDigit in linkDigits)
                    {
                        usedLinks |= CandidateSet.OfDigit(usedDigit).Mask;
                    }

                    ushort targets = (ushort)(endpointCandidates & ~usedLinks);
                    foreach (int digit in new CandidateSet(targets).Digits)
                    {
                        int[] pathCells = [.. path.SelectMany(index => sets[index].Cells)];
                        List<Elimination> eliminations = AlmostLockedSetSupport.FindEliminations(
                            board,
                            digit,
                            [sets[start], sets[next]],
                            pathCells);
                        if (eliminations.Count > 0)
                        {
                            return CreateResult(board, sets, path, linkDigits, digit, eliminations);
                        }
                    }
                }

                TechniqueResult? nested = Search(
                    board,
                    sets,
                    links,
                    start,
                    path,
                    linkDigits,
                    visited,
                    ref budget);
                if (nested is not null)
                {
                    return nested;
                }

                visited[next] = false;
                linkDigits.RemoveAt(linkDigits.Count - 1);
                path.RemoveAt(path.Count - 1);
            }
        }

        return null;
    }

    private TechniqueResult CreateResult(
        Board board,
        List<AlmostLockedSet> sets,
        List<int> path,
        List<int> linkDigits,
        int digit,
        List<Elimination> eliminations)
    {
        AlmostLockedSet[] chain = [.. path.Select(index => sets[index])];
        string chainText = string.Join(
            " - ",
            chain.Select((set, index) =>
                index == chain.Length - 1
                    ? AlmostLockedSetSupport.Describe(set)
                    : $"{AlmostLockedSetSupport.Describe(set)} via {linkDigits[index]}"));
        string targetText = TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct());
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"ALS Chain: {digit} can be removed from {targetText}",
            Explanation =
                $"The almost-locked sets form the chain {chainText}. Each restricted common candidate links adjacent sets, so at least one endpoint contains {digit}. " +
                $"Every listed target sees all {digit} candidates in both endpoint sets: {TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = [.. chain.SelectMany(set => set.Cells).Distinct()],
            HighlightCandidates = AlmostLockedSetSupport.CandidateRefs(board, chain),
            CandidateHighlightGroups = [
                .. chain.Select((set, index) =>
                    new CandidateHighlightGroup(
                        $"ALS {index + 1}",
                        AlmostLockedSetSupport.CandidateRefs(board, [set]))),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private static List<Link>[] BuildLinks(Board board, List<AlmostLockedSet> sets)
    {
        var links = Enumerable.Range(0, sets.Count).Select(_ => new List<Link>()).ToArray();
        for (int firstIndex = 0; firstIndex < sets.Count; firstIndex++)
        {
            AlmostLockedSet first = sets[firstIndex];
            for (int secondIndex = firstIndex + 1; secondIndex < sets.Count; secondIndex++)
            {
                AlmostLockedSet second = sets[secondIndex];
                if (!AlmostLockedSetSupport.AreDisjoint(first, second))
                {
                    continue;
                }

                ushort common = (ushort)(first.CandidateMask & second.CandidateMask);
                if (common == 0)
                {
                    continue;
                }

                ushort restricted = AlmostLockedSetSupport.RestrictedCommonCandidates(board, first, second, common);
                if (restricted == 0)
                {
                    continue;
                }

                links[firstIndex].Add(new Link(secondIndex, restricted));
                links[secondIndex].Add(new Link(firstIndex, restricted));
            }
        }

        return links;
    }
}
