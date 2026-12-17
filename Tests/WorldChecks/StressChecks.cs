using System.Diagnostics;
using ArchersAdventure;

internal static class StressChecks
{
    public static void Run()
    {
        var baseline = Measure(false);
        var indexed = Measure(true);
        AdventureChecks.Require(baseline.Damage == indexed.Damage && baseline.Arrows == indexed.Arrows,
            "Spatial index must preserve stress combat results.");
        AdventureChecks.Require(indexed.Checks < baseline.Checks / 4,
            "Spatial index must reduce candidate checks by at least 75% in the stress scenario.");
        Console.WriteLine($"Candidate reduction: {1 - (double)indexed.Checks / baseline.Checks:P1}; identical damage/projectile results.");
    }

    private static (long Damage, int Arrows, long Checks) Measure(bool indexed)
    {
        var random = new Random(733);
        var enemies = Enumerable.Range(0, 400).Select(_ => new Enemy
        {
            X = GameWorld.BaseX + random.Next(-6000, 6000),
            Y = GameWorld.BaseY + random.Next(-3500, 3500),
            Speed = 0, Timer = 10000, ShotCooldown = 10000, HealthScale = 1000
        }).ToArray();
        var world = new GameWorld([], enemies, new Random(44));
        world.ProfileUpdates = true;
        world.UseEnemySpatialIndex = indexed;
        var samples = new double[360];
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < samples.Length; frame++)
        {
            if (frame % 30 == 0)
                for (var i = 0; i < 160; i++)
                {
                    var angle = i * Math.Tau / 160;
                    world.Arrows.Add(new Arrow
                    {
                        X = world.PlayerX, Y = world.PlayerY - 60, Height = 60,
                        Dx = Math.Cos(angle), Dy = Math.Sin(angle)
                    });
                }
            var start = Stopwatch.GetTimestamp();
            world.UpdateEnemies(1.0 / 60);
            samples[frame] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            AdventureChecks.Require(double.IsFinite(world.PlayerX) && world.Arrows.All(a =>
                double.IsFinite(a.X) && double.IsFinite(a.Y)), "Stress simulation produced invalid positions.");
        }
        var bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var total = samples.Sum();
        Array.Sort(samples);
        Console.WriteLine($"Stress ({(indexed ? "indexed" : "linear")}): 400 enemies / 1,920 projectiles / 360 ticks; " +
            $"update p50 {samples[180]:0.000}ms, p95 {samples[342]:0.000}ms, max {samples[^1]:0.000}ms; " +
            $"allocated {bytes:N0} B; projectile phase {world.ProjectileUpdateMilliseconds / total:P1} of update CPU. " +
            "Timing is diagnostic, not a pass/fail FPS claim.");
        return (enemies.Sum(e => (long)e.DamageTaken), world.Arrows.Count, world.ProjectileCandidateChecks);
    }
}
