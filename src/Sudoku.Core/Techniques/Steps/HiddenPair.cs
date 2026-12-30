namespace Sudoku.Core.Techniques;

/// <summary>Two digits that appear as candidates only in the same two cells of one house.</summary>
public sealed class HiddenPair : HiddenSubsetTechnique
{
    public static HiddenPair Instance { get; } = new();

    private HiddenPair()
    {
    }

    public override string Id => "hidden-pair";

    public override string Name => "Hidden Pair";

    public override int Rank => 450;

    protected override int Size => 2;

    protected override string SizeName => "pair";
}
