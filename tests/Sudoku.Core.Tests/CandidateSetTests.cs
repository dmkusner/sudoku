using Sudoku.Core.Model;

namespace Sudoku.Core.Tests;

public class CandidateSetTests
{
    [Fact]
    public void All_contains_nine_digits_and_none_is_empty()
    {
        Assert.Equal(9, CandidateSet.All.Count);
        Assert.True(CandidateSet.None.IsEmpty);
        Assert.Equal(0, CandidateSet.None.Count);
        Assert.Equal("-", CandidateSet.None.ToString());
        Assert.Equal("123456789", CandidateSet.All.ToString());
    }

    [Fact]
    public void Of_builds_a_set_and_formats_digits_in_order()
    {
        CandidateSet set = CandidateSet.Of(9, 1, 3);
        Assert.Equal(3, set.Count);
        Assert.True(set.Contains(1));
        Assert.True(set.Contains(3));
        Assert.True(set.Contains(9));
        Assert.False(set.Contains(2));
        Assert.Equal("139", set.ToString());
        Assert.Equal(new[] { 1, 3, 9 }, set.Digits);
    }

    [Fact]
    public void Set_operations_combine_and_remove_digits()
    {
        CandidateSet a = CandidateSet.Of(1, 2, 3);
        CandidateSet b = CandidateSet.Of(3, 4);
        Assert.Equal(CandidateSet.Of(1, 2, 3, 4), a.Union(b));
        Assert.Equal(CandidateSet.Of(3), a.Intersect(b));
        Assert.Equal(CandidateSet.Of(1, 2), a.Except(b));
        Assert.Equal(CandidateSet.Of(1, 2, 3, 4), a.Add(4));
        Assert.Equal(CandidateSet.Of(4), b.Remove(3));
        Assert.Equal(a, a.Remove(5));
    }

    [Fact]
    public void SingleDigit_returns_the_only_digit_or_throws()
    {
        Assert.Equal(7, CandidateSet.OfDigit(7).SingleDigit);
        Assert.Throws<InvalidOperationException>(() => CandidateSet.None.SingleDigit);
        Assert.Throws<InvalidOperationException>(() => CandidateSet.All.SingleDigit);
    }

    [Fact]
    public void Invalid_digits_throw_and_Contains_rejects_them()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateSet.OfDigit(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateSet.OfDigit(10));
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateSet.Of(1, 10));
        Assert.False(CandidateSet.All.Contains(0));
        Assert.False(CandidateSet.All.Contains(10));
    }

    [Fact]
    public void Constructor_masks_to_nine_bits()
    {
        Assert.Equal(CandidateSet.All, new CandidateSet(0xFFFF));
    }
}
