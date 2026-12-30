namespace Sudoku.Core.Model;

/// <summary>Precomputed peer relationships: cells that share a row, column, or box.</summary>
public static class Peers
{
    private static readonly int[][] PeersOfCell = Build();

    /// <summary>The 20 cells that share a row, column, or box with <paramref name="cellIndex"/>, in ascending order.</summary>
    public static IReadOnlyList<int> Of(int cellIndex)
    {
        if (cellIndex is < 0 or >= Board.CellCount)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), cellIndex, "A cell index must be between 0 and 80.");
        }

        return PeersOfCell[cellIndex];
    }

    private static int[][] Build()
    {
        var result = new int[Board.CellCount][];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int row = cell / 9;
            int col = cell % 9;
            int boxRow = row / 3;
            int boxCol = col / 3;

            var peers = new List<int>(20);
            for (int other = 0; other < Board.CellCount; other++)
            {
                if (other == cell)
                {
                    continue;
                }

                int otherRow = other / 9;
                int otherCol = other % 9;
                bool sharesUnit = otherRow == row
                    || otherCol == col
                    || (otherRow / 3 == boxRow && otherCol / 3 == boxCol);
                if (sharesUnit)
                {
                    peers.Add(other);
                }
            }

            result[cell] = [.. peers];
        }

        return result;
    }
}
