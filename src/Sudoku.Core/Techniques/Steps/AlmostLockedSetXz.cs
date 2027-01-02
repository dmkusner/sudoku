using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>ALS-XZ: two almost-locked sets linked by a restricted common candidate.</summary>
public sealed class AlmostLockedSetXz : ITechnique
{
    public static AlmostLockedSetXz Instance { get; } = new();

    private AlmostLockedSetXz()
    {
    }

    public string Id => "almost-locked-set-xz";

    public string Name => "Almost Locked Set XZ";

    public TechniqueTier Tier => TechniqueTier.Forcing;

    public int Rank => 1210;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        List<AlmostLockedSet> sets = AlmostLockedSetSupport.Find(board);
        for (int firstIndex = 0; firstIndex < sets.Count; firstIndex++)
        {
            AlmostLockedSet first = sets[firstIndex];
            for (int secondIndex = firstIndex + 1; secondIndex < sets.Count; secondIndex++)
            {
                AlmostLockedSet second = sets[secondIndex];
                ushort common = (ushort)(first.CandidateMask & second.CandidateMask);
                if (common == 0 || !AlmostLockedSetSupport.AreDisjoint(first, second))
                {
                    continue;
                }

                ushort restricted = AlmostLockedSetSupport.RestrictedCommonCandidates(board, first, second, common);
                if (restricted == 0)
                {
                    continue;
                }

                ushort eliminable = (ushort)(common & ~restricted);
                foreach (int digit in new CandidateSet(eliminable).Digits)
                {
                    List<Elimination> eliminations = AlmostLockedSetSupport.FindEliminations(
                        board,
                        digit,
                        [first, second],
                        [.. first.Cells, .. second.Cells]);
                    if (eliminations.Count == 0)
                    {
                        continue;
                    }

                    string firstText = AlmostLockedSetSupport.Describe(first);
                    string secondText = AlmostLockedSetSupport.Describe(second);
                    string cellsText = TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct());
                    return new TechniqueResult
                    {
                        Technique = this,
                        Summary = $"ALS-XZ: restricted common candidate(s) {TechniqueText.FormatDigits(new CandidateSet(restricted).Digits)} link {firstText} and {secondText}; remove {digit} from {cellsText}",
                        Explanation =
                            $"Each group is an almost-locked set. The restricted common candidate(s) {TechniqueText.FormatDigits(new CandidateSet(restricted).Digits)} cannot be true in both sets, so at least one set must contain the shared candidate {digit}. " +
                            $"Every listed target sees all {digit} candidates in both sets, so {digit} can be removed there: {TechniqueText.JoinEliminations(eliminations)}.",
                        Eliminations = eliminations,
                        HighlightCells = [.. first.Cells.Concat(second.Cells).Distinct()],
                        HighlightCandidates = AlmostLockedSetSupport.CandidateRefs(board, [first, second]),
                        CandidateHighlightGroups = [
                            new("ALS A", AlmostLockedSetSupport.CandidateRefs(board, [first])),
                            new("ALS B", AlmostLockedSetSupport.CandidateRefs(board, [second])),
                        ],
                        FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
                        FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                    };
                }
            }
        }

        return null;
    }
}
