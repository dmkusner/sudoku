namespace Sudoku.Core.Techniques;

/// <summary>Four rows (or columns) whose candidates for a digit occupy only four columns (or rows).</summary>
public sealed class Jellyfish : BasicFishTechnique
{
    public static Jellyfish Instance { get; } = new();

    private Jellyfish()
    {
    }

    public override string Id => "jellyfish";

    public override string Name => "Jellyfish";

    public override int Rank => 840;

    protected override int Size => 4;
}
