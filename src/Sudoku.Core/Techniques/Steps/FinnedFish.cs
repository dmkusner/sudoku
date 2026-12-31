namespace Sudoku.Core.Techniques;

/// <summary>A fish with at least one extra fin candidate in a box, with all base corners present.</summary>
public sealed class FinnedFish : FinnedFishTechnique
{
    public static FinnedFish Instance { get; } = new();

    private FinnedFish()
    {
    }

    public override string Id => "finned-fish";

    public override string Name => "Finned Fish";

    public override int Rank => 860;

    protected override bool Sashimi => false;
}
