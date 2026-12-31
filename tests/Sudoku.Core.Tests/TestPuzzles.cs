namespace Sudoku.Core.Tests;

/// <summary>Curated puzzle strings and boards used across the tests.</summary>
internal static class TestPuzzles
{
    private static string Rows(params string[] rows) => string.Concat(rows);

    /// <summary>The well-known Project Euler Problem 96 example puzzle.</summary>
    public static readonly string Classic = Rows(
        "53..7....",
        "6..195...",
        ".98....6.",
        "8...6...3",
        "4..8.3..1",
        "7...2...6",
        ".6....28.",
        "...419..5",
        "....8..79");

    public static readonly string ClassicSolution = Rows(
        "534678912",
        "672195348",
        "198342567",
        "859761423",
        "426853791",
        "713924856",
        "961537284",
        "287419635",
        "345286179");

    /// <summary>The classic solution with all of row 1 blanked: every blank is a naked single.</summary>
    public static readonly string Row1Blanked = Rows(
        ".........",
        "672195348",
        "198342567",
        "859761423",
        "426853791",
        "713924856",
        "961537284",
        "287419635",
        "345286179");

    /// <summary>
    /// The 7s of the classic solution except the one in r3c9. The only house with a
    /// single spot for a digit is row 3, where 7 fits only in r3c9 (a hidden single;
    /// no cell has a single candidate).
    /// </summary>
    public static readonly string SevensHiddenSingle = Rows(
        "....7....",
        ".7.......",
        ".........",
        "...7.....",
        "......7..",
        "7........",
        ".....7...",
        "..7......",
        ".......7.");

    /// <summary>Only one given: hugely underconstrained, many solutions.</summary>
    public static readonly string SingleGiven = Rows(
        "5........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........");

    /// <summary>r1c1 and r1c2 are both 1: a row conflict and a box conflict, no column conflict.</summary>
    public static readonly string RowConflict = Rows(
        "11.......",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........");

    /// <summary>
    /// Row 1 can only be completed with 9 in r1c9, but column 9 already has 9 in r2c9.
    /// No digit is duplicated, so the board is consistent, yet it has no solution.
    /// </summary>
    public static readonly string UnsolvableConsistent = Rows(
        "12345678.",
        "........9",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........",
        ".........");

    /// <summary>Puzzle needing locked candidates (generated: seed 1, LockedCandidates band).</summary>
    public static readonly string LockedCandidatesSample =
        "3..48.2......5....4....76.973..4....2..86.3.7..97..5....1..8......5...........496";

    public static readonly string LockedCandidatesSampleSolution =
        "395486271167952843428317659736145982254869317819723564941638725672594138583271496";

    /// <summary>Puzzle needing a subset technique (generated: seed 1, Subsets band).</summary>
    public static readonly string SubsetsSample =
        "...89.7....8.6..15.....2.....13.....8.42....32....1..83..9....6....1..5...5...4..";

    public static readonly string SubsetsSampleSolution =
        "143895762928467315576132849761389524854276193239541678317954286482613957695728431";

    /// <summary>Puzzle needing a fish technique (generated: seed 1, Fish band).</summary>
    public static readonly string FishSample =
        "3..48.2...........4....76.973..4....2..86.3.7..97..5....1..8......5...........496";

    public static readonly string FishSampleSolution =
        "395486271167952843428317659736145982254869317819723564941638725672594138583271496";

    /// <summary>Puzzle needing a uniqueness technique (generated: seed 1, Uniqueness band).</summary>
    public static readonly string UniquenessSample =
        "...2....672......1.85..1..92......7.8...6.....147..26.1..4.5...........5.7..8.9..";

    /// <summary>Puzzle needing a wing technique (generated: seed 1, Wings band).</summary>
    public static readonly string WingsSample =
        ".1...4.9.5...86......2...472.8...........74....4.3..8........62..94.......1.6.3..";

    /// <summary>Puzzle needing single-digit coloring (generated: seed 1, Coloring band).</summary>
    public static readonly string ColoringSample =
        "..6.....8...7.6.2...2.31....7...91....8.....51...5.3......93.........8.78.52.7..1";

    /// <summary>Puzzle needing a chain technique (generated: seed 1, Chains band).</summary>
    public static readonly string ChainsSample =
        ".74.8....2...1....8..7..4.3...........2...59.713..2......876.2....5..7..15.......";

    /// <summary>Puzzle needing a forcing chain (generated: seed 1, Forcing band).</summary>
    public static readonly string ForcingSample =
        "......97..6.15......86.......578..1.......8......29.....3.1.2...5.3.2..9.9..75.3.";

    /// <summary>
    /// A hard puzzle with a unique solution that our catalogue cannot finish (it gets
    /// stuck after a few forcing-net steps), used to test the exhausted-catalogue path.
    /// </summary>
    public static readonly string BeyondCatalogueSample =
        "8..........36......7..9.2...5...7.......457.....1...3...1....68..85...1..9....4..";
}
