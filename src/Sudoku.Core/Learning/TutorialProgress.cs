namespace Sudoku.Core.Learning;

/// <summary>Persisted tutorial completion data.</summary>
public sealed class TutorialProgress
{
    public List<string> CompletedLessonIds { get; set; } = [];

    public bool IsCompleted(string lessonId) =>
        !string.IsNullOrEmpty(lessonId)
        && CompletedLessonIds.Any(id => string.Equals(id, lessonId, StringComparison.OrdinalIgnoreCase));

    public bool Complete(string lessonId)
    {
        if (string.IsNullOrWhiteSpace(lessonId) || IsCompleted(lessonId))
        {
            return false;
        }

        CompletedLessonIds.Add(lessonId);
        return true;
    }

    public void Normalize()
    {
        CompletedLessonIds = [.. CompletedLessonIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)];
    }
}
