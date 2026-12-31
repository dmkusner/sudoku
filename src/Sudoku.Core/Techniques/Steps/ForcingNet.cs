using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Forcing Net: assume a candidate is true and propagate singles, then branch on the
/// most constrained cells to show that every continuation contradicts. When the whole
/// assumption is impossible, the candidate is eliminated.
/// </summary>
public sealed class ForcingNet : ITechnique
{
    private const int MaxBranchDepth = 2;

    public static ForcingNet Instance { get; } = new();

    private ForcingNet()
    {
    }

    public string Id => "forcing-net";

    public string Name => "Forcing Net";

    public TechniqueTier Tier => TechniqueTier.Forcing;

    public int Rank => 1400;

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
                if (!IsRefutable(trial, placed, depth: MaxBranchDepth, out string contradiction))
                {
                    continue;
                }

                string cellName = Board.CellName(cell);
                var eliminations = new List<Elimination> { new(cell, digit) };
                return new TechniqueResult
                {
                    Technique = this,
                    Summary = $"Forcing Net: assuming {cellName} = {digit} contradicts under branching; eliminates {digit} from {cellName}",
                    Explanation =
                        $"Assume {cellName} = {digit}. Propagating the resulting commitments and branching on the most constrained cells gives a contradiction in every branch: {contradiction}. " +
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

    private static bool IsRefutable(Board board, List<int> placed, int depth, out string contradiction)
    {
        if (!ForcingSupport.Propagate(board, out contradiction, placed))
        {
            return true;
        }

        if (depth <= 0 || board.IsComplete())
        {
            return false;
        }

        int branchCell = ForcingSupport.ChooseBranchCell(board);
        if (branchCell < 0)
        {
            return false;
        }

        foreach (int digit in board.CandidatesAt(branchCell).Digits)
        {
            Board branch = board.Clone();
            ForcingSupport.AssumeCandidate(branch, branchCell, digit);
            var branchPlaced = new List<int>();
            if (!IsRefutable(branch, branchPlaced, depth - 1, out string branchReason))
            {
                contradiction = string.Empty;
                return false;
            }

            contradiction = branchReason;
        }

        return true;
    }
}
