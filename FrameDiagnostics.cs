using System.Diagnostics;

namespace ArchersAdventure;

internal sealed class FrameDiagnostics
{
    private readonly double[] _updates = new double[240];
    private readonly double[] _draws = new double[240];
    private readonly double[] _frames = new double[240];
    private readonly long[] _allocations = new long[240];
    private readonly long[] _drawAllocations = new long[240];
    private readonly double[] _scratch = new double[240];
    private int _updateCount, _drawCount, _frameCount;
    internal bool Enabled { get; set; }

    internal readonly struct Measurement : IDisposable
    {
        private readonly FrameDiagnostics? _owner;
        private readonly bool _draw;
        private readonly long _start, _bytes;
        internal Measurement(FrameDiagnostics? owner, bool draw)
        {
            _owner = owner;
            _draw = draw;
            _start = owner is null ? 0 : Stopwatch.GetTimestamp();
            _bytes = owner is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        }
        public void Dispose()
        {
            if (_owner is null) return;
            var milliseconds = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
            var bytes = GC.GetAllocatedBytesForCurrentThread() - _bytes;
            if (_draw)
            {
                var index = _owner._drawCount++ % 240;
                _owner._draws[index] = milliseconds;
                _owner._drawAllocations[index] = bytes;
            }
            else
            {
                var index = _owner._updateCount++ % 240;
                _owner._updates[index] = milliseconds;
                _owner._allocations[index] = bytes;
            }
        }
    }

    internal Measurement Measure(bool draw = false) => new(Enabled ? this : null, draw);
    internal void RecordFrame(double seconds)
    {
        if (Enabled) _frames[_frameCount++ % 240] = seconds * 1000;
    }

    internal string Summary()
    {
        double Percentile(double[] values, int count, double fraction)
        {
            var length = Math.Min(240, count);
            if (length == 0) return 0;
            Array.Copy(values, _scratch, length);
            Array.Sort(_scratch, 0, length);
            return _scratch[(int)Math.Ceiling((length - 1) * fraction)];
        }
        var samples = Math.Min(240, _updateCount);
        long allocated = 0;
        for (var i = 0; i < samples; i++) allocated += _allocations[i];
        var drawSamples = Math.Min(240, _drawCount);
        long drawAllocated = 0;
        for (var i = 0; i < drawSamples; i++) drawAllocated += _drawAllocations[i];
        return $"CPU update p95 {Percentile(_updates, _updateCount, .95):0.00}ms | " +
            $"draw-submit p95 {Percentile(_draws, _drawCount, .95):0.00}ms\n" +
            $"Frame p95 {Percentile(_frames, _frameCount, .95):0.0}ms / max {Percentile(_frames, _frameCount, 1):0.0}ms | " +
            $"alloc update/draw {(samples == 0 ? 0 : allocated / samples):N0}/" +
            $"{(drawSamples == 0 ? 0 : drawAllocated / drawSamples):N0} B/frame\n" +
            "F3: diagnostics (CPU submission only; excludes GPU/compositor)";
    }
}
