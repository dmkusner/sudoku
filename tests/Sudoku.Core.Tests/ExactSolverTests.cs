using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Tests;

public class ExactSolverTests
{
    [Fact]
    public void Classic_puzzle_has_a_unique_solution()
    {
        SolveResult result = ExactSolver.Solve(PuzzleText.Parse(TestPuzzles.Classic));

        Assert.Equal(SolutionCount.Unique, result.Count);
        Assert.True(result.HasUniqueSolution);
        Assert.NotNull(result.Solution);
        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(result.Solution));
        Assert.True(ConsistencyChecker.Check(result.Solution).IsSolved);
    }

    [Fact]
    public void Solution_preserves_every_given()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.Classic);
        Board solution = ExactSolver.Solve(puzzle).Solution!;

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (puzzle.IsGiven(cell))
            {
                Assert.Equal(puzzle.ValueAt(cell), solution.ValueAt(cell));
            }
        }
    }

    [Fact]
    public void Solved_board_is_its_own_unique_solution()
    {
        SolveResult result = ExactSolver.Solve(PuzzleText.Parse(TestPuzzles.ClassicSolution));

        Assert.Equal(SolutionCount.Unique, result.Count);
        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(result.Solution!));
    }

    [Fact]
    public void Conflicting_puzzle_has_no_solution()
    {
        SolveResult result = ExactSolver.Solve(PuzzleText.Parse(TestPuzzles.RowConflict));

        Assert.Equal(SolutionCount.None, result.Count);
        Assert.Null(result.Solution);
    }

    [Fact]
    public void Consistent_but_unsolvable_puzzle_has_no_solution()
    {
        Board board = PuzzleText.Parse(TestPuzzles.UnsolvableConsistent);
        Assert.True(ConsistencyChecker.Check(board).IsConsistent);

        SolveResult result = ExactSolver.Solve(board);

        Assert.Equal(SolutionCount.None, result.Count);
        Assert.Null(result.Solution);
    }

    [Fact]
    public void Underconstrained_puzzle_has_multiple_solutions()
    {
        SolveResult result = ExactSolver.Solve(PuzzleText.Parse(TestPuzzles.SingleGiven));

        Assert.Equal(SolutionCount.Multiple, result.Count);
        Assert.False(result.HasUniqueSolution);
        Assert.NotNull(result.Solution);
        Assert.True(ConsistencyChecker.Check(result.Solution).IsSolved);
        Assert.Equal(5, result.Solution.ValueAt(0));
    }

    [Fact]
    public void Solve_does_not_modify_the_input_board()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Classic);
        string valuesBefore = PuzzleText.Format(board);
        CandidateSet candidatesBefore = board.CandidatesAt(2);

        ExactSolver.Solve(board);

        Assert.Equal(valuesBefore, PuzzleText.Format(board));
        Assert.Equal(candidatesBefore, board.CandidatesAt(2));
    }
}
