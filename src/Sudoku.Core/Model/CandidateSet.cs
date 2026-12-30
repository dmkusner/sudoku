using System.Numerics;

namespace Sudoku.Core.Model;

/// <summary>A set of Sudoku digits (1-9), stored as a 9-bit mask (bit 0 = digit 1).</summary>
public readonly record struct CandidateSet
{
    /// <summary>Mask with all nine digits present.</summary>
    public const ushort AllDigitsMask = 0x1FF;

    public CandidateSet(ushort mask) => Mask = (ushort)(mask & AllDigitsMask);

    public ushort Mask { get; }

    public static CandidateSet None => default;

    public static CandidateSet All => new(AllDigitsMask);

    public static CandidateSet Of(params int[] digits)
    {
        ArgumentNullException.ThrowIfNull(digits);
        CandidateSet result = None;
        foreach (int digit in digits)
        {
            result = result.Add(digit);
        }

        return result;
    }

    public static CandidateSet OfDigit(int digit) => new(Bit(digit));

    public int Count => BitOperations.PopCount(Mask);

    public bool IsEmpty => Mask == 0;

    public bool Contains(int digit) => digit is >= 1 and <= 9 && (Mask & Bit(digit)) != 0;

    public CandidateSet Add(int digit) => new((ushort)(Mask | Bit(digit)));

    public CandidateSet Remove(int digit) => new((ushort)(Mask & ~Bit(digit)));

    public CandidateSet Union(CandidateSet other) => new((ushort)(Mask | other.Mask));

    public CandidateSet Intersect(CandidateSet other) => new((ushort)(Mask & other.Mask));

    public CandidateSet Except(CandidateSet other) => new((ushort)(Mask & ~other.Mask));

    /// <summary>The only digit in the set; throws if the set does not contain exactly one digit.</summary>
    public int SingleDigit => Count == 1
        ? BitOperations.TrailingZeroCount(Mask) + 1
        : throw new InvalidOperationException($"The candidate set {{{this}}} does not contain exactly one digit.");

    public IEnumerable<int> Digits
    {
        get
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                if (Contains(digit))
                {
                    yield return digit;
                }
            }
        }
    }

    public override string ToString()
    {
        if (Mask == 0)
        {
            return "-";
        }

        return string.Concat(Digits);
    }

    private static ushort Bit(int digit)
    {
        if (digit is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "A digit must be between 1 and 9.");
        }

        return (ushort)(1 << (digit - 1));
    }
}
