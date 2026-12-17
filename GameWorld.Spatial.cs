namespace ArchersAdventure;

internal sealed partial class GameWorld
{
    private const int EnemyCellSize = 512;
    private const int EnemyGridSize = 32;
    private readonly List<int>?[] _enemyBuckets = new List<int>?[EnemyGridSize * EnemyGridSize];
    private readonly List<int> _usedEnemyBuckets = [];
    private readonly List<int> _projectileCandidates = [];
    internal bool UseEnemySpatialIndex { get; set; } = true;
    internal bool ProfileUpdates { get; set; }
    internal double ProjectileUpdateMilliseconds { get; private set; }
    internal long ProjectileCandidateChecks { get; private set; }

    private static int EnemyCell(double coordinate) =>
        Math.Clamp((int)(coordinate / EnemyCellSize), 0, EnemyGridSize - 1);

    private void RebuildEnemyIndex()
    {
        foreach (var cell in _usedEnemyBuckets) _enemyBuckets[cell]!.Clear();
        _usedEnemyBuckets.Clear();
        for (var i = 0; i < Enemies.Count; i++)
        {
            var enemy = Enemies[i];
            if (enemy.Defeated) continue;
            var cell = EnemyCell(enemy.Y) * EnemyGridSize + EnemyCell(enemy.X);
            var bucket = _enemyBuckets[cell] ??= [];
            if (bucket.Count == 0) _usedEnemyBuckets.Add(cell);
            bucket.Add(i);
        }
    }

    private void GatherProjectileCandidates(double x, double y, double dx, double dy)
    {
        _projectileCandidates.Clear();
        if (!UseEnemySpatialIndex || Enemies.Count < 32)
        {
            for (var i = 0; i < Enemies.Count; i++) _projectileCandidates.Add(i);
        }
        else
        {
            var left = EnemyCell(Math.Min(x, x + dx) - EnemyHitHalfWidth * 3.5);
            var right = EnemyCell(Math.Max(x, x + dx) + EnemyHitHalfWidth * 3.5);
            var top = EnemyCell(Math.Min(y, y + dy) - EnemyHitFootDepth * 3.5);
            var bottom = EnemyCell(Math.Max(y, y + dy) + EnemyHitHeight * 3.5);
            for (var cy = top; cy <= bottom; cy++)
            for (var cx = left; cx <= right; cx++)
                if (_enemyBuckets[cy * EnemyGridSize + cx] is { } bucket)
                    _projectileCandidates.AddRange(bucket);
            // Preserve original enemy ordering when two hitboxes have the same entry time.
            _projectileCandidates.Sort();
        }
        if (ProfileUpdates) ProjectileCandidateChecks += _projectileCandidates.Count;
    }
}
