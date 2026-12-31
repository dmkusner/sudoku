using System.Globalization;

namespace Sudoku.Core.Generation;

/// <summary>Date helpers for the local daily-puzzle archive.</summary>
public static class DailyArchive
{
    /// <summary>How many recent days the archive offers, including today.</summary>
    public const int DefaultWindowDays = 14;

    /// <summary>Recent dates newest first, starting at <paramref name="today"/>.</summary>
    public static IReadOnlyList<DateOnly> RecentDates(DateOnly today, int count = DefaultWindowDays)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "An archive needs at least one day.");
        }

        var dates = new DateOnly[count];
        for (int i = 0; i < count; i++)
        {
            dates[i] = today.AddDays(-i);
        }

        return dates;
    }

    /// <summary>Friendly archive label: Today, Yesterday, or an invariant-culture date.</summary>
    public static string Label(DateOnly date, DateOnly today)
    {
        if (date == today)
        {
            return "Today";
        }

        if (date == today.AddDays(-1))
        {
            return "Yesterday";
        }

        return date.Year == today.Year
            ? date.ToString("MMM d", CultureInfo.InvariantCulture)
            : date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>A full date label for headings and messages.</summary>
    public static string DisplayDate(DateOnly date) =>
        date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
}
