namespace Sudoku.Core.Techniques;

/// <summary>Two rows (or columns) whose candidates for a digit occupy only two columns (or rows).</summary>
public sealed class XWing : BasicFishTechnique
{
    public static XWing Instance { get; } = new();

    private XWing()
    {
    }

    public override string Id => "x-wing";

    public override string Name => "X-Wing";

    public override int Rank => 800;

    protected override int Size => 2;
}
