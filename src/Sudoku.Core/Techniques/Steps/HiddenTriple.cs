namespace Sudoku.Core.Techniques;

/// <summary>Three digits that appear as candidates only in the same three cells of one house.</summary>
public sealed class HiddenTriple : HiddenSubsetTechnique
{
    public static HiddenTriple Instance { get; } = new();

    private HiddenTriple()
    {
    }

    public override string Id => "hidden-triple";

    public override string Name => "Hidden Triple";

    public override int Rank => 550;

    protected override int Size => 3;

    protected override string SizeName => "triple";
}
