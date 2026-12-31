namespace Sudoku.Core.Techniques;

/// <summary>A finned fish with one or more missing corners in the base pattern.</summary>
public sealed class SashimiFish : FinnedFishTechnique
{
    public static SashimiFish Instance { get; } = new();

    private SashimiFish()
    {
    }

    public override string Id => "sashimi-fish";

    public override string Name => "Sashimi Fish";

    public override int Rank => 880;

    protected override bool Sashimi => true;
}
