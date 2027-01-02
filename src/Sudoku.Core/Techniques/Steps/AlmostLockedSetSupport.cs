using System.Numerics;
using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

internal sealed record AlmostLockedSet(int[] Cells, ushort CandidateMask);

internal static class AlmostLockedSetSupport
{
    public static List<AlmostLockedSet> Find(Board board)
    {
        var result = new List<AlmostLockedSet>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (House house in Units.All)
        {
            int[] cells =
            [
                .. house.Cells.Where(cell =>
                    board.IsEmpty(cell) && board.CandidatesAt(cell).Count >= 2),
            ];

            int subsetLimit = 1 << cells.Length;
            for (int subset = 1; subset < subsetLimit; subset++)
            {
                int cellCount = BitOperations.PopCount((uint)subset);
                if (cellCount >= Board.Size)
                {
                    continue;
                }

                ushort candidateMask = 0;
                var selectedCells = new List<int>(cellCount);
                for (int slot = 0; slot < cells.Length; slot++)
                {
                    if ((subset & (1 << slot)) == 0)
                    {
                        continue;
                    }

                    int cell = cells[slot];
                    selectedCells.Add(cell);
                    candidateMask |= board.CandidatesAt(cell).Mask;
                }

                if (BitOperations.PopCount((uint)candidateMask) != cellCount + 1)
                {
                    continue;
                }

                string key = $"{candidateMask:X3}:{string.Join(',', selectedCells)}";
                if (seen.Add(key))
                {
                    result.Add(new AlmostLockedSet([.. selectedCells], candidateMask));
                }
            }
        }

        return result;
    }

    public static bool AreDisjoint(AlmostLockedSet first, AlmostLockedSet second)
    {
        foreach (int cell in first.Cells)
        {
            if (second.Cells.Contains(cell))
            {
                return false;
            }
        }

        return true;
    }

    public static ushort RestrictedCommonCandidates(
        Board board,
        AlmostLockedSet first,
        AlmostLockedSet second,
        ushort commonCandidates)
    {
        ushort restricted = 0;
        foreach (int digit in new CandidateSet(commonCandidates).Digits)
        {
            bool allPeers = true;
            foreach (int firstCell in first.Cells)
            {
                if (!board.CandidatesAt(firstCell).Contains(digit))
                {
                    continue;
                }

                foreach (int secondCell in second.Cells)
                {
                    if (board.CandidatesAt(secondCell).Contains(digit) &&
                        !UniqueRectangleSupport.IsPeer(firstCell, secondCell))
                    {
                        allPeers = false;
                        break;
                    }
                }

                if (!allPeers)
                {
                    break;
                }
            }

            if (allPeers)
            {
                restricted |= CandidateSet.OfDigit(digit).Mask;
            }
        }

        return restricted;
    }

    public static List<Elimination> FindEliminations(
        Board board,
        int digit,
        IEnumerable<AlmostLockedSet> sources,
        IEnumerable<int> excludedCells)
    {
        int[] sourceCells =
        [
            .. sources.SelectMany(set => set.Cells)
                .Where(cell => board.CandidatesAt(cell).Contains(digit))
                .Distinct(),
        ];
        if (sourceCells.Length == 0)
        {
            return [];
        }

        var excluded = excludedCells.ToHashSet();
        var eliminations = new List<Elimination>();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell) ||
                excluded.Contains(cell) ||
                !board.CandidatesAt(cell).Contains(digit))
            {
                continue;
            }

            if (sourceCells.All(source => UniqueRectangleSupport.IsPeer(cell, source)))
            {
                eliminations.Add(new Elimination(cell, digit));
            }
        }

        return eliminations;
    }

    public static string Describe(AlmostLockedSet set) =>
        $"{TechniqueText.JoinCells(set.Cells)} with {TechniqueText.FormatDigits(new CandidateSet(set.CandidateMask).Digits)}";

    public static CandidateRef[] CandidateRefs(Board board, IEnumerable<AlmostLockedSet> sets) =>
    [
        .. sets.SelectMany(set => set.Cells.SelectMany(cell =>
            board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))))
            .Distinct(),
    ];
}
