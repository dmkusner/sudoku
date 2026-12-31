using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Forcing Chain (candidate forcing): assume a candidate is true and propagate naked
/// and hidden singles. If that assumption leads to a contradiction, the candidate is
/// eliminated.
/// </summary>
public sealed class ForcingChain : ITechnique
{
    public static ForcingChain Instance { get; } = new();

    private ForcingChain()
    {
    }

    public string Id => "forcing-chain";

    public string Name => "Forcing Chain";

    public TechniqueTier Tier => TechniqueTier.Forcing;

    public int Rank => 1300;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            foreach (int digit in board.CandidatesAt(cell).Digits)
            {
                Board trial = board.Clone();
                ForcingSupport.AssumeCandidate(trial, cell, digit);
                var placed = new List<int>();
                if (ForcingSupport.Propagate(trial, out string contradiction, placed))
                {
                    continue;
                }

                string cellName = Board.CellName(cell);
                var eliminations = new List<Elimination> { new(cell, digit) };
                return new TechniqueResult
                {
                    Technique = this,
                    Summary = $"Forcing Chain: assuming {cellName} = {digit} leads to contradiction; eliminates {digit} from {cellName}",
                    Explanation =
                        $"Assume {cellName} = {digit}. Following the resulting naked and hidden singles gives a contradiction: {contradiction}. " +
                        $"Therefore {cellName} cannot be {digit}.",
                    Eliminations = eliminations,
                    HighlightCells = [.. new[] { cell }.Concat(placed).Distinct()],
                    HighlightCandidates = [new CandidateRef(cell, digit)],
                    FocusCells = [cell],
                    FocusCandidates = [new CandidateRef(cell, digit)],
                };
            }
        }

        return null;
    }
}
