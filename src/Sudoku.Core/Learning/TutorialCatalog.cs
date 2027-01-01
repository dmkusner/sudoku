using Sudoku.Core.Techniques;

namespace Sudoku.Core.Learning;

/// <summary>All tutorial lessons, one for every implemented technique.</summary>
public sealed class TutorialCatalog
{
    private readonly IReadOnlyList<TutorialLesson> _lessons;

    public TutorialCatalog(IEnumerable<TutorialLesson> lessons)
    {
        ArgumentNullException.ThrowIfNull(lessons);
        _lessons = [.. lessons];
    }

    public IReadOnlyList<TutorialLesson> Lessons => _lessons;

    public TutorialLesson? Find(string id) =>
        _lessons.FirstOrDefault(lesson =>
            string.Equals(lesson.Id, id, StringComparison.OrdinalIgnoreCase));

    public TutorialLesson? LessonFor(ITechnique technique)
    {
        ArgumentNullException.ThrowIfNull(technique);
        return _lessons.FirstOrDefault(lesson => lesson.Technique.Id == technique.Id);
    }

    public static TutorialCatalog Default { get; } = BuildDefault();

    private static TutorialCatalog BuildDefault()
    {
        string singles = "3..48.2......5....4....76.973..4....2..86.3.7..97..5....1..8......5...........496";
        string subsets = "...89.7....8.6..15.....2.....13.....8.42....32....1..83..9....6....1..5...5...4..";
        string uniqueness = "...2....672......1.85..1..92......7.8...6.....147..26.1..4.5...........5.7..8.9..";
        string fish = "3..48.2...........4....76.973..4....2..86.3.7..97..5....1..8......5...........496";
        string wings = ".1...4.9.5...86......2...472.8...........74....4.3..8........62..94.......1.6.3..";
        string coloring = "..6.....8...7.6.2...2.31....7...91....8.....51...5.3......93.........8.78.52.7..1";
        string chains = ".74.8....2...1....8..7..4.3...........2...59.713..2......876.2....5..7..15.......";
        string forcing = "......97..6.15......86.......578..1.......8......29.....3.1.2...5.3.2..9.9..75.3.";

        var lessons = new List<TutorialLesson>();
        foreach (ITechnique technique in TechniqueCatalog.Default.Techniques)
        {
            string puzzle = technique.Tier switch
            {
                TechniqueTier.Singles or TechniqueTier.Intersections => singles,
                TechniqueTier.Subsets => subsets,
                TechniqueTier.Uniqueness => uniqueness,
                TechniqueTier.Fish => fish,
                TechniqueTier.Wings => wings,
                TechniqueTier.Coloring => coloring,
                TechniqueTier.Chains => chains,
                TechniqueTier.Forcing => forcing,
                _ => singles,
            };

            lessons.Add(new TutorialLesson(
                technique.Id,
                technique.Name,
                technique.Tier,
                technique,
                $"Learn to recognize and apply {technique.Name}.",
                $"{technique.Name} narrows candidates or places a digit using the relationships in one or more Sudoku houses.",
                $"Find the highlighted evidence, identify the conclusion, and apply the step.",
                puzzle));
        }

        return new TutorialCatalog(lessons);
    }
}
