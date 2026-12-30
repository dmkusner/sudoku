namespace Sudoku.Core.Techniques;

/// <summary>Four digits that appear as candidates only in the same four cells of one house.</summary>
public sealed class HiddenQuad : HiddenSubsetTechnique
{
    public static HiddenQuad Instance { get; } = new();

    private HiddenQuad()
    {
    }

    public override string Id => "hidden-quad";

    public override string Name => "Hidden Quad";

    public override int Rank => 650;

    protected override int Size => 4;

    protected override string SizeName => "quad";
}
