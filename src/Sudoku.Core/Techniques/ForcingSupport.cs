using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Constraint propagation used by forcing chain and forcing net searches.</summary>
internal static class ForcingSupport
{
    /// <summary>
    /// Propagates naked and hidden singles. Returns false with a contradiction description
    /// when the position cannot be completed; <paramref name="placedCells"/> records the
    /// cells filled by propagation (excluding the original assumption).
    /// </summary>
    public static bool Propagate(Board board, out string contradiction, List<int>? placedCells = null)
    {
        contradiction = string.Empty;
        while (true)
        {
            // Empty cell with no candidates.
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (board.IsEmpty(cell) && board.CandidatesAt(cell).IsEmpty)
                {
                    contradiction = $"{Board.CellName(cell)} has no candidate";
                    return false;
                }
            }

            // Naked single.
            bool progress = false;
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (!board.IsEmpty(cell))
                {
                    continue;
                }

                CandidateSet candidates = board.CandidatesAt(cell);
                if (candidates.Count == 1)
                {
                    board.PlaceDigit(cell, candidates.SingleDigit);
                    placedCells?.Add(cell);
                    progress = true;
                    break;
                }
            }

            if (progress)
            {
                continue;
            }

            // Hidden single.
            foreach (House house in Units.All)
            {
                bool digitPlaced = false;
                for (int digit = 1; digit <= 9; digit++)
                {
                    digitPlaced = false;
                    int positionCount = 0;
                    int target = -1;
                    foreach (int cell in house.Cells)
                    {
                        if (board.ValueAt(cell) == digit)
                        {
                            digitPlaced = true;
                            break;
                        }

                        if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                        {
                            positionCount++;
                            target = cell;
                        }
                    }

                    if (digitPlaced)
                    {
                        continue;
                    }

                    if (positionCount == 0)
                    {
                        contradiction = $"{digit} has no place in {house.Name}";
                        return false;
                    }

                    if (positionCount == 1)
                    {
                        board.PlaceDigit(target, digit);
                        placedCells?.Add(target);
                        progress = true;
                        break;
                    }
                }

                if (progress)
                {
                    break;
                }
            }

            if (!progress)
            {
                return true;
            }
        }
    }

    public static void AssumeCandidate(Board board, int cell, int digit)
    {
        CandidateSet candidates = board.CandidatesAt(cell);
        foreach (int other in candidates.Digits)
        {
            if (other != digit)
            {
                board.EliminateCandidate(cell, other);
            }
        }
    }

    public static int ChooseBranchCell(Board board)
    {
        int best = -1;
        int bestCount = 10;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!board.IsEmpty(cell))
            {
                continue;
            }

            int count = board.CandidatesAt(cell).Count;
            if (count >= 2 && count < bestCount)
            {
                best = cell;
                bestCount = count;
                if (count == 2)
                {
                    break;
                }
            }
        }

        return best;
    }
}
