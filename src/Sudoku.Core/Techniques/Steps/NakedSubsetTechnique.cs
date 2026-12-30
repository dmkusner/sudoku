using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Shared logic for naked subsets: k cells in one house whose combined candidates number
/// exactly k. Those digits can be eliminated from every other cell in the house.
/// </summary>
public abstract class NakedSubsetTechnique : ITechnique
{
    private protected NakedSubsetTechnique()
    {
    }

    public abstract string Id { get; }

    public abstract string Name { get; }

    public TechniqueTier Tier => TechniqueTier.Subsets;

    public abstract int Rank { get; }

    protected abstract int Size { get; }

    protected abstract string SizeName { get; }

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        foreach (House house in Units.All)
        {
            var eligible = new List<int>(9);
            foreach (int cell in house.Cells)
            {
                if (!board.IsEmpty(cell))
                {
                    continue;
                }

                int count = board.CandidatesAt(cell).Count;
                if (count >= 2 && count <= Size)
                {
                    eligible.Add(cell);
                }
            }

            if (eligible.Count < Size)
            {
                continue;
            }

            foreach (int[] cells in Combinations.Of(eligible, Size))
            {
                CandidateSet union = CandidateSet.None;
                foreach (int cell in cells)
                {
                    union = union.Union(board.CandidatesAt(cell));
                }

                if (union.Count != Size)
                {
                    continue;
                }

                var eliminations = new List<Elimination>();
                foreach (int cell in house.Cells)
                {
                    if (!board.IsEmpty(cell) || Array.IndexOf(cells, cell) >= 0)
                    {
                        continue;
                    }

                    foreach (int digit in board.CandidatesAt(cell).Intersect(union).Digits)
                    {
                        eliminations.Add(new Elimination(cell, digit));
                    }
                }

                if (eliminations.Count == 0)
                {
                    continue;
                }

                return BuildResult(board, house, cells, union, eliminations);
            }
        }

        return null;
    }

    private TechniqueResult BuildResult(
        Board board,
        House house,
        int[] cells,
        CandidateSet digits,
        List<Elimination> eliminations)
    {
        string cellsText = TechniqueText.JoinCells(cells);
        string digitsText = TechniqueText.FormatDigits(digits.Digits);
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"Naked {SizeName}: {cellsText} in {house.Name} can only hold {digitsText}",
            Explanation =
                $"In {house.Name}, the cells {cellsText} can only contain {digitsText} between them. " +
                $"Those {Size} digits must go in those {Size} cells, so they are eliminated from the rest of {house.Name}: " +
                $"{TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = cells,
            HighlightCandidates =
            [
                .. cells.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))),
            ],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }
}
