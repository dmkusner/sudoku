namespace Sudoku.Core.Techniques;

/// <summary>Two cells in one house that together contain only two candidates.</summary>
public sealed class NakedPair : NakedSubsetTechnique
{
    public static NakedPair Instance { get; } = new();

    private NakedPair()
    {
    }

    public override string Id => "naked-pair";

    public override string Name => "Naked Pair";

    public override int Rank => 400;

    protected override int Size => 2;

    protected override string SizeName => "pair";
}
