namespace Sudoku.Core.Techniques;

/// <summary>Three cells in one house that together contain only three candidates.</summary>
public sealed class NakedTriple : NakedSubsetTechnique
{
    public static NakedTriple Instance { get; } = new();

    private NakedTriple()
    {
    }

    public override string Id => "naked-triple";

    public override string Name => "Naked Triple";

    public override int Rank => 500;

    protected override int Size => 3;

    protected override string SizeName => "triple";
}
