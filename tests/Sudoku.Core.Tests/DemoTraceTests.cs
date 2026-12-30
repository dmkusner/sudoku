using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;
using Xunit.Abstractions;

namespace Sudoku.Core.Tests;

public class DemoTraceTests(ITestOutputHelper output)
{
    [Fact]
    public void DemoTrace_Prints_simplest_first_solving_trace()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.Classic);
        LogicalSolveResult result = new LogicalSolver().Solve(puzzle);

        output.WriteLine("Puzzle:");
        output.WriteLine(PuzzleText.ToDisplay(puzzle));
        output.WriteLine($"Solved: {result.Solved} in {result.Steps.Count} steps");
        for (int i = 0; i < result.Steps.Count; i++)
        {
            TechniqueResult step = result.Steps[i];
            output.WriteLine($"{i + 1,2}. [{step.Technique.Name}] {step.Summary}");
            output.WriteLine($"      {step.Explanation}");
        }

        output.WriteLine("Final board:");
        output.WriteLine(PuzzleText.ToDisplay(result.Board));

        Assert.True(result.Solved, result.StopReason);
        Assert.Equal(TestPuzzles.ClassicSolution, PuzzleText.Format(result.Board));
        Assert.NotEmpty(result.Steps);
    }
}
