using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// A cell with only one remaining candidate. The first such cell in row-major order is chosen.
/// </summary>
public sealed class NakedSingle : ITechnique
{
    public static NakedSingle Instance { get; } = new();

    private NakedSingle()
    {
    }

    public string Id => "naked-single";

    public string Name => "Naked Single";

    public TechniqueTier Tier => TechniqueTier.Singles;

    public int Rank => 100;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            CandidateSet candidates = board.CandidatesAt(cell);
            if (candidates.Count != 1)
            {
                continue;
            }

            int digit = candidates.SingleDigit;
            string cellName = Board.CellName(cell);

            // Filled peers are what rule out the other digits.
            var evidence = new List<int> { cell };
            foreach (int peer in Peers.Of(cell))
            {
                if (!board.IsEmpty(peer))
                {
                    evidence.Add(peer);
                }
            }

            return new TechniqueResult
            {
                Technique = this,
                Summary = $"Naked single: {cellName} = {digit}",
                Explanation =
                    $"{cellName} can only be {digit}: every other digit is already placed in its row, column, or box. " +
                    $"Therefore {cellName} = {digit}.",
                Placements = [new Placement(cell, digit)],
                HighlightCells = evidence,
                FocusCells = [cell],
                FocusCandidates = [new CandidateRef(cell, digit)],
            };
        }

        return null;
    }
}
