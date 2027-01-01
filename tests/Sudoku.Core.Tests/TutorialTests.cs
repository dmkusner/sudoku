using Sudoku.Core.Learning;
using Sudoku.Core.Persistence;
using Sudoku.Core.Techniques;
using Xunit;

namespace Sudoku.Core.Tests;

public sealed class TutorialTests
{
    [Fact]
    public void DefaultCatalogHasOneLessonForEveryTechnique()
    {
        TutorialCatalog catalog = TutorialCatalog.Default;

        Assert.Equal(TechniqueCatalog.Default.Techniques.Count, catalog.Lessons.Count);
        Assert.Equal(
            catalog.Lessons.Select(lesson => lesson.Technique.Id).Distinct().Count(),
            catalog.Lessons.Count);

        foreach (ITechnique technique in TechniqueCatalog.Default.Techniques)
        {
            Assert.NotNull(catalog.LessonFor(technique));
        }
    }

    [Fact]
    public void TutorialProgressTracksAndNormalizesLessonIds()
    {
        var progress = new TutorialProgress();

        Assert.True(progress.Complete("naked-single"));
        Assert.False(progress.Complete("naked-single"));
        Assert.True(progress.IsCompleted("Naked-Single"));

        progress.CompletedLessonIds.Add(string.Empty);
        progress.CompletedLessonIds.Add("hidden-single");
        progress.Normalize();

        Assert.Equal(2, progress.CompletedLessonIds.Count);
    }

    [Fact]
    public void TutorialSessionCanRestartASelectedLesson()
    {
        TutorialLesson lesson = TutorialCatalog.Default.Lessons[0];
        var session = new TutorialSession(lesson);

        Assert.Equal(lesson, session.Lesson);
        Assert.False(session.IsCompleted);

        Assert.True(session.Complete());
        Assert.True(session.IsCompleted);

        session.Restart();
        Assert.False(session.IsCompleted);
    }
}
