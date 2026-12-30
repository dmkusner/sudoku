namespace Sudoku.Core.Techniques;

/// <summary>Enumerates fixed-size combinations of items in lexicographic order.</summary>
internal static class Combinations
{
    public static IEnumerable<int[]> Of(IReadOnlyList<int> items, int size)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (size < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        if (size == 0)
        {
            yield return [];
            yield break;
        }

        if (size > items.Count)
        {
            yield break;
        }

        var buffer = new int[size];
        foreach (int[] combination in Fill(items, 0, 0, buffer))
        {
            yield return combination;
        }
    }

    private static IEnumerable<int[]> Fill(IReadOnlyList<int> items, int start, int depth, int[] buffer)
    {
        if (depth == buffer.Length)
        {
            yield return (int[])buffer.Clone();
            yield break;
        }

        int last = items.Count - (buffer.Length - depth);
        for (int i = start; i <= last; i++)
        {
            buffer[depth] = items[i];
            foreach (int[] combination in Fill(items, i + 1, depth + 1, buffer))
            {
                yield return combination;
            }
        }
    }
}
