namespace ArchersAdventure;

internal sealed class ExplorationMap
{
    internal const int Size = 60;
    private const double RevealRadius = 700;
    private const double CellSize = GameWorld.FieldSize / Size;
    private readonly bool[] _explored = new bool[Size * Size];

    public ExplorationMap() { }

    public ExplorationMap(bool[] explored)
    {
        if (explored.Length != _explored.Length) throw new ArgumentException("Invalid exploration map.", nameof(explored));
        Array.Copy(explored, _explored, explored.Length);
    }

    public bool[] Snapshot() => (bool[])_explored.Clone();

    public bool IsExplored(int x, int y) => _explored[y * Size + x];

    public bool IsExploredAt(double x, double projectedY) =>
        IsExplored(Math.Clamp((int)(x / CellSize), 0, Size - 1),
            Math.Clamp((int)(projectedY / GameWorld.DepthScale / CellSize), 0, Size - 1));

    public bool Reveal(double x, double projectedY)
    {
        var y = projectedY / GameWorld.DepthScale;
        var firstX = Math.Max(0, (int)Math.Floor((x - RevealRadius) / CellSize));
        var lastX = Math.Min(Size - 1, (int)Math.Floor((x + RevealRadius) / CellSize));
        var firstY = Math.Max(0, (int)Math.Floor((y - RevealRadius) / CellSize));
        var lastY = Math.Min(Size - 1, (int)Math.Floor((y + RevealRadius) / CellSize));
        var changed = false;
        for (var cy = firstY; cy <= lastY; cy++)
        {
            for (var cx = firstX; cx <= lastX; cx++)
            {
                var dx = (cx + 0.5) * CellSize - x;
                var dy = (cy + 0.5) * CellSize - y;
                var index = cy * Size + cx;
                if (!_explored[index] && dx * dx + dy * dy <= RevealRadius * RevealRadius)
                {
                    _explored[index] = true;
                    changed = true;
                }
            }
        }

        return changed;
    }
}
