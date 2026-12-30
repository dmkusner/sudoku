using Sudoku.Core.Model;
using Sudoku.Core.Parsing;

namespace Sudoku.Core.Tests;

public class BoardTests
{
    [Fact]
    public void Empty_board_has_all_candidates_and_is_not_complete()
    {
        Board board = Board.Empty();
        Assert.False(board.IsComplete());
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.True(board.IsEmpty(cell));
            Assert.False(board.IsGiven(cell));
            Assert.Equal(CandidateSet.All, board.CandidatesAt(cell));
        }
    }

    [Fact]
    public void Placing_a_digit_fills_the_cell_and_removes_it_from_all_peers()
    {
        Board board = Board.Empty();
        board.PlaceDigit(0, 5, asGiven: true);

        Assert.Equal(5, board.ValueAt(0));
        Assert.Equal(5, board.ValueAt(0, 0));
        Assert.True(board.IsGiven(0));
        Assert.True(board.CandidatesAt(0).IsEmpty);

        var peers = Peers.Of(0).ToHashSet();
        for (int cell = 1; cell < Board.CellCount; cell++)
        {
            Assert.Equal(!peers.Contains(cell), board.CandidatesAt(cell).Contains(5));
        }
    }

    [Fact]
    public void Placing_in_an_occupied_cell_throws()
    {
        Board board = Board.Empty();
        board.PlaceDigit(40, 3);
        Assert.Throws<InvalidOperationException>(() => board.PlaceDigit(40, 4));
    }

    [Fact]
    public void Invalid_arguments_throw()
    {
        Board board = Board.Empty();
        Assert.Throws<ArgumentOutOfRangeException>(() => board.ValueAt(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.ValueAt(81));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.PlaceDigit(81, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.PlaceDigit(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.PlaceDigit(0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => Board.CellIndex(9, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Board.CellIndex(0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Board.CellName(81));
        Assert.Throws<ArgumentOutOfRangeException>(() => Units.Of(81));
        Assert.Throws<ArgumentOutOfRangeException>(() => Peers.Of(-1));
    }

    [Fact]
    public void EliminateCandidate_removes_only_that_candidate_and_can_be_refreshed()
    {
        Board board = Board.Empty();
        Assert.True(board.EliminateCandidate(0, 5));
        Assert.False(board.EliminateCandidate(0, 5));
        Assert.Equal(CandidateSet.All.Remove(5), board.CandidatesAt(0));
        Assert.Equal(CandidateSet.All, board.CandidatesAt(1));

        board.RefreshCandidates();
        Assert.Equal(CandidateSet.All, board.CandidatesAt(0));
    }

    [Fact]
    public void EliminateCandidate_on_a_filled_cell_returns_false()
    {
        Board board = Board.Empty();
        board.PlaceDigit(0, 5);
        Assert.False(board.EliminateCandidate(0, 4));
        Assert.False(board.EliminateCandidate(1, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.EliminateCandidate(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => board.EliminateCandidate(81, 5));
    }

    [Fact]
    public void RefreshCandidates_restores_auto_candidates_after_eliminations()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Classic);
        Assert.Equal(CandidateSet.Of(1, 2, 4), board.CandidatesAt(2));
        Assert.True(board.EliminateCandidate(2, 1));
        Assert.Equal(CandidateSet.Of(2, 4), board.CandidatesAt(2));

        board.RefreshCandidates();
        Assert.Equal(CandidateSet.Of(1, 2, 4), board.CandidatesAt(2));
    }

    [Fact]
    public void Clone_is_independent()
    {
        Board original = PuzzleText.Parse(TestPuzzles.Classic);
        Board clone = original.Clone();

        clone.PlaceDigit(2, 1);
        Assert.True(clone.EliminateCandidate(3, 2));

        Assert.True(original.IsEmpty(2));
        Assert.NotEqual(original.CandidatesAt(3), clone.CandidatesAt(3));
        Assert.Equal(TestPuzzles.Classic, PuzzleText.Format(original));
    }

    [Theory]
    [InlineData(0, "r1c1")]
    [InlineData(8, "r1c9")]
    [InlineData(10, "r2c2")]
    [InlineData(26, "r3c9")]
    [InlineData(80, "r9c9")]
    public void CellName_uses_one_based_row_and_column(int cell, string expected)
    {
        Assert.Equal(expected, Board.CellName(cell));
    }

    [Fact]
    public void CellIndex_and_coordinates_round_trip()
    {
        for (int row = 0; row < Board.Size; row++)
        {
            for (int col = 0; col < Board.Size; col++)
            {
                int index = Board.CellIndex(row, col);
                Assert.Equal(row, Board.RowOf(index));
                Assert.Equal(col, Board.ColOf(index));
            }
        }
    }

    [Fact]
    public void Units_cover_every_cell_exactly_three_times()
    {
        Assert.Equal(27, Units.All.Count);
        var membership = new int[Board.CellCount];
        foreach (House house in Units.All)
        {
            Assert.Equal(9, house.Cells.Length);
            Assert.Equal(9, house.Cells.Distinct().Count());
            foreach (int cell in house.Cells)
            {
                membership[cell]++;
            }
        }

        Assert.All(membership, count => Assert.Equal(3, count));
        Assert.Equal(new[] { 0, 1, 2, 9, 10, 11, 18, 19, 20 }, Units.Boxes[0].Cells);
        Assert.Equal(new[] { 60, 61, 62, 69, 70, 71, 78, 79, 80 }, Units.Boxes[8].Cells);
    }

    [Theory]
    [InlineData(0, "row 1", "column 1", "box 1")]
    [InlineData(4, "row 1", "column 5", "box 2")]
    [InlineData(40, "row 5", "column 5", "box 5")]
    [InlineData(80, "row 9", "column 9", "box 9")]
    public void Units_of_a_cell_are_its_row_column_and_box(int cell, string row, string column, string box)
    {
        var houses = Units.Of(cell);
        Assert.Equal(new[] { row, column, box }, houses.Select(h => h.Name));
        Assert.Equal(new[] { HouseKind.Row, HouseKind.Column, HouseKind.Box }, houses.Select(h => h.Kind));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 1)]
    [InlineData(30, 4)]
    [InlineData(40, 4)]
    [InlineData(80, 8)]
    public void BoxOf_maps_cells_to_boxes(int cell, int expectedBox)
    {
        Assert.Equal(expectedBox, Units.BoxOf(cell));
    }

    [Fact]
    public void Peers_are_twenty_symmetric_cells_sharing_a_unit()
    {
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            IReadOnlyList<int> peers = Peers.Of(cell);
            Assert.Equal(20, peers.Count);
            Assert.DoesNotContain(cell, peers);
            Assert.Equal(20, peers.Distinct().Count());
            foreach (int peer in peers)
            {
                Assert.Contains(cell, Peers.Of(peer));
                Assert.Contains(Units.Of(cell), house => house.Cells.Contains(peer));
            }
        }
    }
}
