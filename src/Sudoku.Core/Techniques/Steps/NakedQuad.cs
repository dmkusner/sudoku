namespace Sudoku.Core.Techniques;

/// <summary>Four cells in one house that together contain only four candidates.</summary>
public sealed class NakedQuad : NakedSubsetTechnique
{
    public static NakedQuad Instance { get; } = new();

    private NakedQuad()
    {
    }

    public override string Id => "naked-quad";

    public override string Name => "Naked Quad";

    public override int Rank => 600;

    protected override int Size => 4;

    protected override string SizeName => "quad";
}
