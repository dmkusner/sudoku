using System.Numerics;
using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Finds Sue de Coq patterns at a line-box intersection.</summary>
public sealed class SueDeCoq : ITechnique
{
    public static SueDeCoq Instance { get; } = new();

    private SueDeCoq()
    {
    }

    public string Id => "sue-de-coq";

    public string Name => "Sue de Coq";

    public TechniqueTier Tier => TechniqueTier.Forcing;

    public int Rank => 1230;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        List<AlmostLockedSet> sets = AlmostLockedSetSupport.Find(board);
        foreach (House line in Units.Rows.Concat(Units.Columns))
        {
            foreach (House box in Units.Boxes)
            {
                int[] intersection =
                [
                    .. line.Cells.Intersect(box.Cells).Where(cell => board.IsEmpty(cell)),
                ];
                int[] lineSide = [.. line.Cells.Where(cell => !box.Cells.Contains(cell))];
                int[] boxSide = [.. box.Cells.Where(cell => !line.Cells.Contains(cell))];

                for (int coreMask = 1; coreMask < (1 << intersection.Length); coreMask++)
                {
                    int coreCount = BitOperations.PopCount((uint)coreMask);
                    if (coreCount is < 2 or > 3)
                    {
                        continue;
                    }

                    int[] coreCells =
                    [
                        .. Enumerable.Range(0, intersection.Length)
                            .Where(index => (coreMask & (1 << index)) != 0)
                            .Select(index => intersection[index]),
                    ];
                    ushort coreCandidates = CandidateMask(board, coreCells);
                    if (BitOperations.PopCount((uint)coreCandidates) < coreCount + 2)
                    {
                        continue;
                    }

                    AlmostLockedSet[] lineSets = [.. sets.Where(set =>
                        set.Cells.All(lineSide.Contains) &&
                        (set.CandidateMask & ~coreCandidates) == 0 &&
                        BitOperations.PopCount((uint)(set.CandidateMask & coreCandidates)) >= 2)];
                    AlmostLockedSet[] boxSets = [.. sets.Where(set =>
                        set.Cells.All(boxSide.Contains) &&
                        (set.CandidateMask & ~coreCandidates) == 0 &&
                        BitOperations.PopCount((uint)(set.CandidateMask & coreCandidates)) >= 2)];

                    foreach (AlmostLockedSet lineSet in lineSets)
                    {
                        foreach (AlmostLockedSet boxSet in boxSets)
                        {
                            ushort tripleCommon =
                                (ushort)(lineSet.CandidateMask & boxSet.CandidateMask & coreCandidates);
                            if (tripleCommon != 0)
                            {
                                continue;
                            }

                            ushort candidateUnion =
                                (ushort)(lineSet.CandidateMask | boxSet.CandidateMask | coreCandidates);
                            ushort doubleCommon =
                                (ushort)(lineSet.CandidateMask & boxSet.CandidateMask);
                            int cellCount = lineSet.Cells.Length + boxSet.Cells.Length + coreCells.Length;
                            if (cellCount !=
                                BitOperations.PopCount((uint)candidateUnion) +
                                BitOperations.PopCount((uint)doubleCommon))
                            {
                                continue;
                            }

                            TechniqueResult? result = TryEliminate(
                                board,
                                line,
                                box,
                                lineSet,
                                boxSet,
                                coreCells,
                                coreCandidates);
                            if (result is not null)
                            {
                                return result;
                            }
                        }
                    }
                }
            }
        }

        return null;
    }

    private TechniqueResult? TryEliminate(
        Board board,
        House line,
        House box,
        AlmostLockedSet lineSet,
        AlmostLockedSet boxSet,
        int[] coreCells,
        ushort coreCandidates)
    {
        var core = new AlmostLockedSet(coreCells, coreCandidates);
        int[] allCells = [.. lineSet.Cells, .. boxSet.Cells, .. coreCells];
        var lineEliminations = new List<Elimination>();
        foreach (int digit in new CandidateSet((ushort)(lineSet.CandidateMask & coreCandidates)).Digits)
        {
            lineEliminations.AddRange(AlmostLockedSetSupport.FindEliminations(
                board,
                digit,
                [lineSet, core],
                allCells));
        }

        var boxEliminations = new List<Elimination>();
        foreach (int digit in new CandidateSet((ushort)(boxSet.CandidateMask & coreCandidates)).Digits)
        {
            boxEliminations.AddRange(AlmostLockedSetSupport.FindEliminations(
                board,
                digit,
                [boxSet, core],
                allCells));
        }

        List<Elimination> eliminations = [.. lineEliminations.Concat(boxEliminations).Distinct()];
        if (eliminations.Count == 0)
        {
            return null;
        }

        string lineText = AlmostLockedSetSupport.Describe(lineSet);
        string boxText = AlmostLockedSetSupport.Describe(boxSet);
        string coreText = TechniqueText.JoinCells(coreCells);
        string targetText = TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct());
        var sets = new[] { lineSet, boxSet, core };
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"Sue de Coq at {line.Name} and {box.Name}: eliminate candidates from {targetText}",
            Explanation =
                $"The core {coreText} has candidates {TechniqueText.FormatDigits(new CandidateSet(coreCandidates).Digits)}; it combines with {lineText} along {line.Name} and {boxText} in {box.Name} to form a locked set. " +
                $"The listed candidates see all occurrences in their corresponding groups: {TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = [.. sets.SelectMany(set => set.Cells).Distinct()],
            HighlightCandidates = AlmostLockedSetSupport.CandidateRefs(board, sets),
            CandidateHighlightGroups = [
                new("Line group", AlmostLockedSetSupport.CandidateRefs(board, [lineSet])),
                new("Box group", AlmostLockedSetSupport.CandidateRefs(board, [boxSet])),
                new("Core", [.. coreCells.SelectMany(cell =>
                    board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit)))]),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }

    private static ushort CandidateMask(Board board, IEnumerable<int> cells)
    {
        ushort mask = 0;
        foreach (int cell in cells)
        {
            mask |= board.CandidatesAt(cell).Mask;
        }

        return mask;
    }
}
