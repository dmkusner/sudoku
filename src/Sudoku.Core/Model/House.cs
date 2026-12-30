namespace Sudoku.Core.Model;

public enum HouseKind
{
    Row,
    Column,
    Box,
}

/// <summary>One of the 27 groups of nine cells: a row, a column, or a box.</summary>
public readonly record struct House(HouseKind Kind, int Index, int[] Cells)
{
    public string Name => Kind switch
    {
        HouseKind.Row => $"row {Index + 1}",
        HouseKind.Column => $"column {Index + 1}",
        HouseKind.Box => $"box {Index + 1}",
        _ => throw new InvalidOperationException($"Unknown house kind {Kind}."),
    };
}

/// <summary>Precomputed rows, columns, and boxes. Boxes are numbered left-to-right, top-to-bottom.</summary>
public static class Units
{
    public static IReadOnlyList<House> Rows { get; } = CreateRows();

    public static IReadOnlyList<House> Columns { get; } = CreateColumns();

    public static IReadOnlyList<House> Boxes { get; } = CreateBoxes();

    public static IReadOnlyList<House> All { get; } = [.. Rows, .. Columns, .. Boxes];

    private static readonly House[][] HousesOfCell = BuildHousesOfCell();

    /// <summary>The three houses (row, column, box) that contain the cell.</summary>
    public static IReadOnlyList<House> Of(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return HousesOfCell[cellIndex];
    }

    public static int BoxOf(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return (cellIndex / 27 * 3) + ((cellIndex % 9) / 3);
    }

    private static House[] CreateRows() => CreateHouses(HouseKind.Row, (house, slot) => (house * 9) + slot);

    private static House[] CreateColumns() => CreateHouses(HouseKind.Column, (house, slot) => (slot * 9) + house);

    private static House[] CreateBoxes() => CreateHouses(HouseKind.Box, (house, slot) =>
    {
        int boxRow = house / 3;
        int boxCol = house % 3;
        int row = (boxRow * 3) + (slot / 3);
        int col = (boxCol * 3) + (slot % 3);
        return (row * 9) + col;
    });

    private static House[] CreateHouses(HouseKind kind, Func<int, int, int> cellAt)
    {
        var houses = new House[9];
        for (int house = 0; house < 9; house++)
        {
            var cells = new int[9];
            for (int slot = 0; slot < 9; slot++)
            {
                cells[slot] = cellAt(house, slot);
            }

            houses[house] = new House(kind, house, cells);
        }

        return houses;
    }

    private static House[][] BuildHousesOfCell()
    {
        var houses = new House[Board.CellCount][];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            houses[cell] =
            [
                Rows[cell / 9],
                Columns[cell % 9],
                Boxes[(cell / 27 * 3) + ((cell % 9) / 3)],
            ];
        }

        return houses;
    }

    private static void ValidateCellIndex(int cellIndex)
    {
        if (cellIndex is < 0 or >= Board.CellCount)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), cellIndex, "A cell index must be between 0 and 80.");
        }
    }
}
