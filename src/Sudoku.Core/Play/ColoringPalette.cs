namespace Sudoku.Core.Play;

/// <summary>Whether a set of cells is painted in one color or alternating between two.</summary>
public enum ColoringPattern
{
    /// <summary>Every cell gets the same color.</summary>
    Solid,

    /// <summary>Cells alternate between the two colors of a palette pair.</summary>
    Alternating,
}

/// <summary>The two background colors of one coloring scheme (e.g. a chain's A/B parities).</summary>
public sealed record ColorPair(string FirstName, uint FirstArgb, string SecondName, uint SecondArgb);

/// <summary>
/// The fixed palette used for the player's scratch coloring. Colors are light enough
/// for the board's dark digits to remain readable on top of them. Related colors are
/// grouped into pairs so a two-color inference chain has a natural A/B alternation.
/// </summary>
public static class ColoringPalette
{
    public static IReadOnlyList<ColorPair> Pairs { get; } =
    [
        new("Amber", 0xFFFDE68A, "Blue", 0xFFBFDBFE),
        new("Green", 0xFFBBF7D0, "Pink", 0xFFFBCFE8),
        new("Lavender", 0xFFDDD6FE, "Peach", 0xFFFED7AA),
        new("Teal", 0xFF99F6E4, "Rose", 0xFFFECDD3),
    ];

    /// <summary>Total number of individually selectable colors (two per pair).</summary>
    public static int ColorCount => Pairs.Count * 2;

    public static bool IsValidColorIndex(int colorIndex) =>
        colorIndex >= 0 && colorIndex < ColorCount;

    public static int ColorIndex(int pairIndex, int sideIndex)
    {
        ValidatePairIndex(pairIndex);
        if (sideIndex is not (0 or 1))
        {
            throw new ArgumentOutOfRangeException(nameof(sideIndex), sideIndex, "A color pair has two sides: 0 or 1.");
        }

        return (pairIndex * 2) + sideIndex;
    }

    public static uint ArgbAt(int colorIndex)
    {
        ValidateColorIndex(colorIndex);
        int pairIndex = colorIndex / 2;
        ColorPair pair = Pairs[pairIndex];
        return colorIndex % 2 == 0 ? pair.FirstArgb : pair.SecondArgb;
    }

    public static string NameAt(int colorIndex)
    {
        ValidateColorIndex(colorIndex);
        int pairIndex = colorIndex / 2;
        ColorPair pair = Pairs[pairIndex];
        return colorIndex % 2 == 0 ? pair.FirstName : pair.SecondName;
    }

    public static void ValidateColorIndex(int colorIndex)
    {
        if (!IsValidColorIndex(colorIndex))
        {
            throw new ArgumentOutOfRangeException(
                nameof(colorIndex),
                colorIndex,
                $"A color index must be between 0 and {ColorCount - 1}.");
        }
    }

    public static void ValidatePairIndex(int pairIndex)
    {
        if (pairIndex < 0 || pairIndex >= Pairs.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pairIndex),
                pairIndex,
                $"A color pair index must be between 0 and {Pairs.Count - 1}.");
        }
    }
}
