namespace ArchersAdventure;

internal sealed class SimulationClock
{
    internal const double Step = 1.0 / 60;
    internal const int MaxSteps = 8;
    private double _accumulator;
    internal double DroppedSeconds { get; private set; }

    internal int Advance(double elapsed)
    {
        if (!double.IsFinite(elapsed) || elapsed < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        _accumulator += elapsed;
        var due = Math.Floor((_accumulator + 1e-10) / Step);
        var steps = (int)Math.Min(MaxSteps, due);
        _accumulator -= steps * Step;
        if (due > MaxSteps)
        {
            var dropped = (due - MaxSteps) * Step;
            DroppedSeconds += dropped;
            _accumulator -= dropped;
        }
        _accumulator = Math.Max(0, _accumulator);
        return steps;
    }

    internal void Reset() => _accumulator = 0;
}
