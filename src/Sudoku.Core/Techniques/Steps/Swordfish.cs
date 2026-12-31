namespace Sudoku.Core.Techniques;

/// <summary>Three rows (or columns) whose candidates for a digit occupy only three columns (or rows).</summary>
public sealed class Swordfish : BasicFishTechnique
{
    public static Swordfish Instance { get; } = new();

    private Swordfish()
    {
    }

    public override string Id => "swordfish";

    public override string Name => "Swordfish";

    public override int Rank => 820;

    protected override int Size => 3;
}
