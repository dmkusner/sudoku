using Sudoku.Core.Techniques;

namespace Sudoku.Core.Learning;

/// <summary>One interactive lesson that teaches one Sudoku technique.</summary>
public sealed record TutorialLesson(
    string Id,
    string Title,
    TechniqueTier Tier,
    ITechnique Technique,
    string Introduction,
    string HowItWorks,
    string Goal,
    string PuzzleText);
