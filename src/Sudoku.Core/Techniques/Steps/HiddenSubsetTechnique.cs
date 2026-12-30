using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Shared logic for hidden subsets: k digits that appear as candidates in only the same
/// k cells of one house. The other candidates in those cells can be eliminated.
/// Digits confined to a single cell (hidden singles) are not considered part of a subset.
/// </summary>
public abstract class HiddenSubsetTechnique : ITechnique
{
    private protected HiddenSubsetTechnique()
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
            var positions = new int[10][];
            var eligibleDigits = new List<int>(9);
            for (int digit = 1; digit <= 9; digit++)
            {
                var cells = new List<int>(9);
                foreach (int cell in house.Cells)
                {
                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        cells.Add(cell);
                    }
                }

                positions[digit] = [.. cells];
                if (cells.Count >= 2 && cells.Count <= Size)
                {
                    eligibleDigits.Add(digit);
                }
            }

            if (eligibleDigits.Count < Size)
            {
                continue;
            }

            foreach (int[] digits in Combinations.Of(eligibleDigits, Size))
            {
                var inSubset = new bool[Board.CellCount];
                int cellCount = 0;
                foreach (int digit in digits)
                {
                    foreach (int cell in positions[digit])
                    {
                        if (!inSubset[cell])
                        {
                            inSubset[cell] = true;
                            cellCount++;
                        }
                    }
                }

                if (cellCount != Size)
                {
                    continue;
                }

                int[] cells = [.. house.Cells.Where(cell => inSubset[cell])];
                var eliminations = new List<Elimination>();
                foreach (int cell in cells)
                {
                    foreach (int digit in board.CandidatesAt(cell).Digits)
                    {
                        if (Array.IndexOf(digits, digit) < 0)
                        {
                            eliminations.Add(new Elimination(cell, digit));
                        }
                    }
                }

                if (eliminations.Count == 0)
                {
                    continue;
                }

                return BuildResult(house, cells, digits, eliminations);
            }
        }

        return null;
    }

    private TechniqueResult BuildResult(House house, int[] cells, int[] digits, List<Elimination> eliminations)
    {
        string cellsText = TechniqueText.JoinCells(cells);
        string digitsText = TechniqueText.FormatDigits(digits);
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"Hidden {SizeName}: {digitsText} in {house.Name} can only go in {cellsText}",
            Explanation =
                $"In {house.Name}, the digits {digitsText} only appear as candidates in {cellsText}. " +
                $"Those {Size} digits must occupy those {Size} cells, so the other candidates there are eliminated: " +
                $"{TechniqueText.JoinEliminations(eliminations)}.",
            Eliminations = eliminations,
            HighlightCells = cells,
            HighlightCandidates = [.. cells.SelectMany(cell => digits.Select(digit => new CandidateRef(cell, digit)))],
            FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
            FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
        };
    }
}
