namespace Sudoku.Core.Techniques;

/// <summary>An ordered, rank-validated collection of techniques.</summary>
public sealed class TechniqueCatalog
{
    private readonly ITechnique[] _techniques;

    public TechniqueCatalog(IEnumerable<ITechnique> techniques)
    {
        ArgumentNullException.ThrowIfNull(techniques);
        _techniques = [.. techniques.OrderBy(t => t.Rank)];

        for (int i = 1; i < _techniques.Length; i++)
        {
            if (_techniques[i].Rank == _techniques[i - 1].Rank)
            {
                throw new ArgumentException(
                    $"Techniques '{_techniques[i - 1].Name}' and '{_techniques[i].Name}' share rank {_techniques[i].Rank}; ranks must be unique.",
                    nameof(techniques));
            }
        }
    }

    /// <summary>All techniques, simplest (lowest rank) first.</summary>
    public IReadOnlyList<ITechnique> Techniques => _techniques;

    /// <summary>The techniques implemented so far, simplest first.</summary>
    public static TechniqueCatalog Default { get; } = new(
    [
        NakedSingle.Instance,
        HiddenSingle.Instance,
        LockedCandidates.Instance,
        NakedPair.Instance,
        HiddenPair.Instance,
        NakedTriple.Instance,
        HiddenTriple.Instance,
        NakedQuad.Instance,
        HiddenQuad.Instance,
        UniqueRectangleType1.Instance,
        UniqueRectangleType2.Instance,
        UniqueRectangleType3.Instance,
        UniqueRectangleType4.Instance,
        BugPlusOne.Instance,
        XWing.Instance,
        Swordfish.Instance,
        Jellyfish.Instance,
        FinnedFish.Instance,
        SashimiFish.Instance,
        XYWing.Instance,
        XYZWing.Instance,
        SimpleColors.Instance,
        FishyCycle.Instance,
        ThreeDMedusa.Instance,
        XChain.Instance,
        XYChain.Instance,
        AlternatingInferenceChain.Instance,
        AlmostLockedSetXz.Instance,
        AlmostLockedSetChain.Instance,
        SueDeCoq.Instance,
        ForcingChain.Instance,
        ForcingNet.Instance,
    ]);
}
