using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private sealed record CaveSite(GameWorld World, ExplorationMap Exploration);

    private readonly Dictionary<int, CaveSite> _caveSites = [];
    private ExplorationMap _surfaceExploration = new();
    private int _inCave = -1;
    private bool _transitioning;

    public event EventHandler? LocationChanged;

    internal bool InCave => _world.IsCave;

    private static readonly Brush CaveFloorBrush = CreateBrush(46, 42, 44);
    private static readonly Brush CaveMouthBrush = CreateBrush(28, 22, 24);
    private static readonly Brush CaveRimBrush = CreateBrush(104, 98, 92);
    private static readonly Brush CaveRimLightBrush = CreateBrush(146, 138, 126);
    private static readonly Brush CaveInnerBrush = CreateBrush(8, 6, 10);
    private static readonly Brush CaveGlowBrush = CreateBrush(255, 190, 90, 60);
    private static readonly Brush CaveRubbleBrush = CreateBrush(78, 72, 70, 200);
    private static readonly Brush CaveDarkRubbleBrush = CreateBrush(24, 22, 24, 200);
    private static readonly Brush CaveWetBrush = CreateBrush(70, 100, 120, 70);
    private static readonly Brush CaveExitBrush = CreateBrush(190, 215, 255, 70);
    private static readonly Pen CaveOutlinePen = CreatePen(CreateBrush(20, 16, 18), 1.4);
    private static readonly Brush StalagmiteBrush = CreateBrush(112, 104, 96);
    private static readonly Brush StalagmiteShadeBrush = CreateBrush(70, 64, 62);
    private static readonly Brush StalagmiteLightBrush = CreateBrush(168, 158, 142);
    private static readonly Brush[] CrystalBrushes =
    [
        CreateBrush(110, 220, 235), CreateBrush(150, 130, 240), CreateBrush(90, 190, 255)
    ];
    private static readonly Brush CrystalHighlightBrush = CreateBrush(235, 252, 255, 200);

    private static readonly Dictionary<Wall, Drawing> CaveWallCache = [];
    private static readonly Dictionary<(int X, int Y), Drawing> CaveGroundCache = [];

    private void CheckCaveTransition()
    {
        if (_transitioning) return;
        if (_world.IsCastle)
        {
            if (_world.ExitRequested) ExitCastle();
        }
        else if (_world.PendingCastle)
        {
            EnterCastle();
        }
        else if (_world.IsShop || _world.PendingShop)
        {
            CheckShopTransition();
        }
        else if (_world.IsCave)
        {
            if (_world.ExitRequested) ExitCave();
        }
        else if (_world.PendingCave is int index)
        {
            _ = EnterCaveAsync(index);
        }
    }

    private async Task EnterCaveAsync(int index)
    {
        _transitioning = true;
        StopFrames();
        try
        {
            var surface = _world;
            if (!_caveSites.TryGetValue(index, out var site))
            {
                var hasFlag = index == surface.FlagCaveIndex;
                var hasShop = index == surface.ShopCaveIndex;
                var progress = surface.Progress;
                var level = surface.Level;
                var cave = await Task.Run(() => GameWorld.CreateCave(Random.Shared, level, progress, hasFlag, hasShop));
                BindWorld(cave);
                site = new CaveSite(cave, new ExplorationMap());
                _caveSites[index] = site;
            }

            site.World.TakePlayerState(surface);
            surface.ClearPendingCave();
            _surfaceExploration = _exploration;
            _surfaceExploration.Reveal(surface.PlayerX, surface.PlayerY);
            _inCave = index;
            _world = site.World;
            _exploration = site.Exploration;
            _minimapTerrain = null;
            _damageEffects.Clear();
            LocationChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _transitioning = false;
            RestartAfterTransition();
        }
    }

    private void ExitCave()
    {
        var cave = _world;
        var index = _inCave;
        _transitioning = true;
        try
        {
            cave.ClearExitRequest();
            _surface.ReturnFromCave(cave, index);
            _world = _surface;
            _exploration = _surfaceExploration;
            _inCave = -1;
            _minimapTerrain = null;
            _damageEffects.Clear();
            LocationChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _transitioning = false;
            RestartAfterTransition();
        }
    }

    private void RestartAfterTransition()
    {
        ClearInput();
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        InvalidateVisual();
        if (!_paused && _windowActive && IsLoaded) StartFrames();
    }

    private static void DrawCaveGround(DrawingContext dc, double left, double top, double right, double bottom)
    {
        const double cell = 160;
        const int cellsPerPatch = 4;
        const double patch = cell * cellsPerPatch;
        var startX = Math.Max(0, (int)(left / patch));
        var startY = Math.Max(0, (int)(top / patch));
        var endX = Math.Min((int)Math.Ceiling(GameWorld.FieldSize / patch), (int)Math.Ceiling(right / patch));
        var endY = Math.Min((int)Math.Ceiling(GameWorld.ProjectedHeight / patch), (int)Math.Ceiling(bottom / patch));
        if (CaveGroundCache.Count > 800)
        {
            foreach (var key in CaveGroundCache.Keys.Where(key =>
                key.X < startX - 1 || key.X > endX || key.Y < startY - 1 || key.Y > endY).ToArray())
                CaveGroundCache.Remove(key);
        }
        for (var py = startY; py < endY; py++)
        {
            for (var px = startX; px < endX; px++)
            {
                if (!CaveGroundCache.TryGetValue((px, py), out var drawing))
                {
                    var group = new DrawingGroup();
                    using (var context = group.Open())
                        RenderCaveGroundPatch(context, px * cellsPerPatch, py * cellsPerPatch, cellsPerPatch, cell);
                    group.Freeze();
                    CaveGroundCache[(px, py)] = drawing = group;
                }
                dc.DrawDrawing(drawing);
            }
        }
    }

    private static void RenderCaveGroundPatch(DrawingContext dc, int startX, int startY, int cellsPerPatch, double cell)
    {
        for (var cy = startY; cy < startY + cellsPerPatch && cy < GameWorld.ProjectedHeight / cell; cy++)
        {
            for (var cx = startX; cx < startX + cellsPerPatch && cx < GameWorld.FieldSize / cell; cx++)
            {
                var seed = unchecked((uint)(cx * 73856093) ^ (uint)(cy * 19349663) ^ 0x9E3779B9u);
                double Next()
                {
                    seed = unchecked(seed * 1664525 + 1013904223);
                    return (seed >> 8) / (double)(1 << 24);
                }

                var count = 3 + (int)(Next() * 5);
                for (var i = 0; i < count; i++)
                {
                    var x = (cx + Next()) * cell;
                    var y = (cy + Next()) * cell;
                    var roll = Next();
                    var size = 4 + Next() * 22;
                    if (roll < 0.35)
                        dc.DrawEllipse(CaveDarkRubbleBrush, null, new Point(x, y), size * 1.6, size * 0.6);
                    else if (roll < 0.75)
                        dc.DrawEllipse(CaveRubbleBrush, null, new Point(x, y), size * 0.6, size * 0.3);
                    else if (roll < 0.9)
                        dc.DrawEllipse(CaveWetBrush, null, new Point(x, y), size * 2, size * 0.8);
                    else
                    {
                        dc.DrawEllipse(StalagmiteShadeBrush, null, new Point(x, y), 5, 3);
                        dc.DrawEllipse(StalagmiteBrush, null, new Point(x - 1, y - 1.5), 3.5, 2);
                    }
                }
            }
        }
    }

    private static void DrawCaveExit(DrawingContext dc)
    {
        var center = new Point(GameWorld.BaseX, GameWorld.BaseY);
        var rx = GameWorld.BaseRadius;
        var ry = rx * GameWorld.DepthScale;
        dc.DrawEllipse(CaveExitBrush, null, center, rx * 1.8, ry * 1.8);
        dc.DrawEllipse(CaveRimBrush, CaveOutlinePen, center, rx * 1.1, ry * 1.1);
        dc.DrawEllipse(CreateBrush(215, 232, 255), null, center, rx * 0.85, ry * 0.85);
        dc.DrawEllipse(CreateBrush(245, 250, 255), null, center, rx * 0.5, ry * 0.5);
    }

    private sealed record CavePalette(Brush Rock, Brush Light, Brush Dark);

    private static readonly CavePalette[] CavePalettes =
    [
        new(CreateBrush(104, 98, 92), CreateBrush(146, 138, 126), CreateBrush(62, 58, 56)),
        new(CreateBrush(120, 96, 76), CreateBrush(168, 138, 106), CreateBrush(70, 54, 42)),
        new(CreateBrush(84, 92, 104), CreateBrush(130, 142, 158), CreateBrush(46, 52, 62)),
        new(CreateBrush(140, 104, 88), CreateBrush(188, 146, 120), CreateBrush(88, 60, 50)),
        new(CreateBrush(92, 100, 84), CreateBrush(132, 142, 118), CreateBrush(52, 60, 46))
    ];

    private static readonly Brush[] MossBrushes =
    [
        CreateBrush(72, 120, 54, 230), CreateBrush(96, 142, 62, 220), CreateBrush(50, 92, 48, 230)
    ];
    private static readonly Brush BrickBrush = CreateBrush(132, 100, 84);
    private static readonly Brush BrickDarkBrush = CreateBrush(86, 62, 52);
    private static readonly Brush TorchFlameBrush = CreateBrush(255, 170, 50);
    private static readonly Brush TorchCoreBrush = CreateBrush(255, 238, 160);
    private static readonly Brush TorchGlowBrush = CreateBrush(255, 160, 60, 55);
    private static readonly Brush BoneBrush = CreateBrush(222, 214, 190);
    private static readonly Brush MushroomGlowBrush = CreateBrush(120, 230, 210, 90);
    private static readonly Brush MushroomBrush = CreateBrush(150, 240, 220);
    private static readonly Brush VineBrush = CreateBrush(58, 110, 50);

    // Every cave derives its own look (palette, size, features) from its position, so no two match.
    private static void DrawCaveEntrance(DrawingContext dc, Cave cave)
    {
        var (x, y) = (cave.X, cave.Y);
        var seed = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663));
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        var palette = CavePalettes[(int)(Next() * CavePalettes.Length)];
        var radius = 66 + Next() * 30;
        var mouthWidth = 0.45 + Next() * 0.35;
        var mouthHeight = 0.38 + Next() * 0.3;
        var lean = (Next() - 0.5) * 0.3;
        var hasBricks = Next() < 0.4;
        var hasMoss = Next() < 0.7;
        var torchCount = Next() < 0.45 ? (Next() < 0.5 ? 1 : 2) : 0;
        var hasVines = hasMoss && Next() < 0.5;
        var hasBones = Next() < 0.25;
        var hasMushrooms = Next() < 0.3;
        var time = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

        dc.DrawEllipse(CaveGlowBrush, null, new Point(x, y), radius * 1.5, radius * 0.6);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x + 10, y + 6), radius * 1.15, radius * 0.45);

        // Rock mound surrounding the mouth, with a variable number of boulders.
        var boulders = 10 + (int)(Next() * 8);
        for (var i = 0; i < boulders; i++)
        {
            var angle = Math.PI * (i / (boulders - 1.0)) + Math.PI;
            var px = x + Math.Cos(angle) * radius * (0.85 + Next() * 0.3) + lean * radius * 0.3;
            var py = y - 8 + Math.Sin(angle) * radius * (0.9 + Next() * 0.3) - Next() * 16;
            var rr = 14 + Next() * 18;
            dc.DrawEllipse(Next() < 0.25 ? palette.Dark : palette.Rock, CaveOutlinePen, new Point(px, py), rr, rr * 0.8);
            dc.DrawEllipse(palette.Light, null, new Point(px - rr * 0.25, py - rr * 0.3), rr * 0.45, rr * 0.3);
            if (hasMoss && Next() < 0.6)
                dc.DrawEllipse(MossBrushes[(int)(Next() * 3)], null, new Point(px, py - rr * 0.55), rr * 0.75, rr * 0.28);
        }

        dc.DrawEllipse(palette.Rock, CaveOutlinePen, new Point(x, y - 6), radius * 0.95, radius * 0.75);
        if (hasBricks)
        {
            // Stacked brick arch framing the opening.
            dc.DrawEllipse(BrickDarkBrush, CaveOutlinePen, new Point(x, y - 4), radius * (mouthWidth + 0.2), radius * (mouthHeight + 0.16));
            for (var i = 0; i < 11; i++)
            {
                var angle = Math.PI + Math.PI * (i / 10.0);
                var bx = x + Math.Cos(angle) * radius * (mouthWidth + 0.16);
                var by = y - 2 + Math.Sin(angle) * radius * (mouthHeight + 0.12);
                dc.DrawRectangle(Next() < 0.2 ? BrickDarkBrush : BrickBrush, CaveOutlinePen,
                    new Rect(bx - 8, by - 5, 16, 10));
            }

            dc.DrawRectangle(BrickBrush, CaveOutlinePen, new Rect(x - radius * (mouthWidth + 0.26), y - 6, 12, 16));
            dc.DrawRectangle(BrickBrush, CaveOutlinePen, new Rect(x + radius * (mouthWidth + 0.26) - 12, y - 6, 12, 16));
        }

        dc.DrawEllipse(CaveInnerBrush, null, new Point(x, y), radius * mouthWidth, radius * mouthHeight);
        dc.DrawEllipse(CaveMouthBrush, null, new Point(x + lean * 20, y + 4), radius * mouthWidth * 0.65, radius * mouthHeight * 0.6);

        // Teeth of stalactites hanging inside the mouth.
        var teeth = 3 + (int)(Next() * 4);
        for (var i = 0; i < teeth; i++)
        {
            var tx = x - radius * mouthWidth * 0.8 + i * radius * mouthWidth * 1.6 / Math.Max(1, teeth - 1) + Next() * 6;
            var top = y - radius * mouthHeight * 0.85;
            dc.DrawGeometry(palette.Light, null, CreatePolygon(
                new Point(tx - 5, top), new Point(tx + 5, top), new Point(tx + Next() * 3, top + 8 + Next() * 16)));
        }

        if (hasMoss)
        {
            for (var i = 0; i < 6; i++)
            {
                var mx = x + (Next() - 0.5) * radius * 1.6;
                dc.DrawEllipse(MossBrushes[(int)(Next() * 3)], null, new Point(mx, y + radius * 0.35 + Next() * 8),
                    8 + Next() * 14, 3 + Next() * 4);
            }
        }

        if (hasVines)
        {
            for (var i = 0; i < 4; i++)
            {
                var vx = x - radius * mouthWidth + i * radius * mouthWidth * 0.65 + Next() * 8;
                var length = 14 + Next() * 26;
                var top = y - radius * mouthHeight * 0.9;
                dc.DrawLine(CreatePen(VineBrush, 2.2), new Point(vx, top), new Point(vx + Math.Sin(time + i) * 2, top + length));
                dc.DrawEllipse(MossBrushes[1], null, new Point(vx, top + length), 3, 2.4);
            }
        }

        if (hasMushrooms)
        {
            for (var i = 0; i < 3; i++)
            {
                var mx = x + radius * (0.55 + Next() * 0.4) * (i % 2 == 0 ? 1 : -1);
                var my = y + radius * 0.3 + Next() * 10;
                dc.DrawEllipse(MushroomGlowBrush, null, new Point(mx, my - 4), 12, 7);
                dc.DrawEllipse(MushroomBrush, CaveOutlinePen, new Point(mx, my - 5), 5, 3);
                dc.DrawRectangle(palette.Light, null, new Rect(mx - 1, my - 5, 2, 6));
            }
        }

        if (hasBones)
        {
            var bx = x + (Next() - 0.5) * radius * 0.7;
            var by = y + radius * 0.5;
            dc.DrawEllipse(BoneBrush, CaveOutlinePen, new Point(bx, by), 7, 5);
            dc.DrawEllipse(CaveInnerBrush, null, new Point(bx - 2.5, by - 0.5), 1.6, 1.6);
            dc.DrawEllipse(CaveInnerBrush, null, new Point(bx + 2.5, by - 0.5), 1.6, 1.6);
            dc.DrawLine(CreatePen(BoneBrush, 2.4), new Point(bx + 10, by + 2), new Point(bx + 26, by + 6));
        }

        // Torches on posts either side of the opening.
        for (var i = 0; i < torchCount; i++)
        {
            var side = torchCount == 1 ? (Next() < 0.5 ? -1 : 1) : (i == 0 ? -1 : 1);
            var tx = x + side * radius * (mouthWidth + 0.32);
            var ty = y + 8;
            var flicker = 0.85 + 0.15 * Math.Sin(time * 11 + tx);
            dc.DrawEllipse(TorchGlowBrush, null, new Point(tx, ty - 42), 52 * flicker, 34 * flicker);
            dc.DrawRectangle(WoodDarkBrush, CaveOutlinePen, new Rect(tx - 3, ty - 40, 6, 42));
            dc.DrawRectangle(CaveOutlinePen.Brush, null, new Rect(tx - 6, ty - 44, 12, 5));
            dc.DrawGeometry(TorchFlameBrush, null, CreatePolygon(new Point(tx - 6, ty - 44),
                new Point(tx + 6, ty - 44), new Point(tx + Math.Sin(time * 9 + tx) * 3, ty - 62 * flicker - 4)));
            dc.DrawEllipse(TorchCoreBrush, null, new Point(tx, ty - 49), 3, 5 * flicker);
        }
    }
    private static void DrawStalagmite(DrawingContext dc, Rock rock, Func<double> next)
    {
        var (x, y, r) = (rock.X, rock.Y, rock.Radius);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x + r * 0.2, y + r * 0.1), r * 1.2, r * 0.45);
        var h = r * (2.2 + next() * 1.4);
        dc.DrawGeometry(StalagmiteBrush, CaveOutlinePen, CreatePolygon(
            new Point(x - r, y), new Point(x - r * 0.45, y - h * 0.55), new Point(x + r * 0.05, y - h),
            new Point(x + r * 0.5, y - h * 0.5), new Point(x + r, y)));
        dc.DrawGeometry(StalagmiteShadeBrush, null, CreatePolygon(
            new Point(x + r * 0.1, y - h * 0.9), new Point(x + r * 0.5, y - h * 0.5),
            new Point(x + r, y), new Point(x + r * 0.15, y)));
        dc.DrawGeometry(StalagmiteLightBrush, null, CreatePolygon(
            new Point(x - r * 0.7, y - h * 0.1), new Point(x - r * 0.4, y - h * 0.5),
            new Point(x - r * 0.1, y - h * 0.8), new Point(x - r * 0.3, y - h * 0.1)));
        dc.DrawEllipse(CaveWetBrush, null, new Point(x, y + 2), r * 1.1, r * 0.3);
    }

    private static void DrawCrystal(DrawingContext dc, Rock rock, Func<double> next)
    {
        var (x, y, r) = (rock.X, rock.Y, rock.Radius);
        var palette = CrystalPalettes[(int)(next() * CrystalPalettes.Length)];
        // Light pool cast onto the cave floor.
        for (var i = 0; i < 3; i++)
            dc.DrawEllipse(palette.Glow, null, new Point(x, y), r * (3.4 - i * 0.9), r * (3.4 - i * 0.9) * 0.45);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x + r * 0.2, y + r * 0.1), r * 1.2, r * 0.4);
        // Rubble base.
        for (var i = 0; i < 5; i++)
        {
            var bx = x + (next() - 0.5) * r * 2.1;
            var by = y + (next() - 0.3) * r * 0.35;
            var size = r * (0.16 + next() * 0.18);
            dc.DrawEllipse(StalagmiteShadeBrush, CaveOutlinePen, new Point(bx, by), size * 1.3, size);
            dc.DrawEllipse(StalagmiteBrush, null, new Point(bx - size * 0.2, by - size * 0.3), size * 0.8, size * 0.5);
        }

        var shards = 5 + (int)(next() * 4);
        var order = Enumerable.Range(0, shards).OrderBy(i => Math.Abs(i - (shards - 1) / 2.0)).Reverse().ToArray();
        foreach (var i in order)
        {
            var offset = (i / (shards - 1.0) - 0.5) * r * 1.7;
            var h = r * (1.4 + next() * 2.0) * (1 - Math.Abs(offset) / (r * 2.2));
            var w = r * (0.2 + next() * 0.16);
            var lean = (next() - 0.5) * r * 0.9;
            var bx = x + offset;
            var tip = new Point(bx + lean, y - h);
            var shoulderY = y - h * 0.78;
            var leftTop = new Point(bx - w * 0.75 + lean * 0.3, shoulderY);
            var rightTop = new Point(bx + w * 0.75 + lean * 0.3, shoulderY);
            var mid = new Point(bx + lean * 0.12, y + w * 0.35);
            dc.DrawGeometry(palette.Light, CaveOutlinePen, CreatePolygon(
                new Point(bx - w, y), leftTop, tip, new Point(bx + lean * 0.2, y - h * 0.45), mid));
            dc.DrawGeometry(palette.Dark, null, CreatePolygon(
                mid, new Point(bx + lean * 0.2, y - h * 0.45), tip, rightTop, new Point(bx + w, y)));
            dc.DrawGeometry(palette.Mid, null, CreatePolygon(leftTop, tip, rightTop, new Point(bx + lean * 0.2, shoulderY + h * 0.06)));
            // Bright inner core and edge glints.
            dc.DrawGeometry(CrystalHighlightBrush, null, CreatePolygon(
                new Point(bx - w * 0.45, y - h * 0.1), new Point(bx - w * 0.3 + lean * 0.3, y - h * 0.7),
                new Point(bx - w * 0.05 + lean * 0.5, y - h * 0.45)));
            dc.DrawLine(CrystalEdgePen, tip, new Point(bx + lean * 0.2, y - h * 0.45));
            dc.DrawLine(CrystalEdgePen, new Point(bx - w * 0.8, y - h * 0.1), leftTop);
        }

        // Sparkles.
        for (var i = 0; i < 4; i++)
        {
            var sx = x + (next() - 0.5) * r * 2.2;
            var sy = y - r * (0.5 + next() * 2.2);
            var s = 2 + next() * 3;
            dc.DrawGeometry(CrystalSparkleBrush, null, CreatePolygon(
                new Point(sx, sy - s * 2), new Point(sx + s * 0.4, sy - s * 0.4), new Point(sx + s * 2, sy),
                new Point(sx + s * 0.4, sy + s * 0.4), new Point(sx, sy + s * 2), new Point(sx - s * 0.4, sy + s * 0.4),
                new Point(sx - s * 2, sy), new Point(sx - s * 0.4, sy - s * 0.4)));
        }
    }

    private sealed record CrystalPalette(Brush Light, Brush Mid, Brush Dark, Brush Glow);

    private static readonly CrystalPalette[] CrystalPalettes =
    [
        new(CreateBrush(150, 238, 248), CreateBrush(104, 206, 232), CreateBrush(46, 128, 176), CreateBrush(90, 220, 255, 34)),
        new(CreateBrush(196, 172, 255), CreateBrush(150, 124, 236), CreateBrush(84, 62, 168), CreateBrush(160, 120, 255, 34)),
        new(CreateBrush(168, 255, 200), CreateBrush(100, 220, 160), CreateBrush(40, 134, 100), CreateBrush(90, 255, 170, 34)),
        new(CreateBrush(255, 190, 220), CreateBrush(236, 128, 190), CreateBrush(158, 62, 120), CreateBrush(255, 120, 190, 34))
    ];
    private static readonly Pen CrystalEdgePen = CreatePen(CreateBrush(240, 252, 255, 190), 1);
    private static readonly Brush CrystalSparkleBrush = CreateBrush(255, 255, 255, 230);

    private static void DrawCaveWall(DrawingContext dc, Wall wall)
    {
        if (!CaveWallCache.TryGetValue(wall, out var drawing))
        {
            if (CaveWallCache.Count > 4000) CaveWallCache.Clear();
            var group = new DrawingGroup();
            using (var context = group.Open())
            {
                RenderCaveWall(context, wall);
            }

            group.Freeze();
            CaveWallCache[wall] = drawing = group;
        }

        dc.DrawDrawing(drawing);
    }

    private static void RenderCaveWall(DrawingContext dc, Wall wall)
    {
        const double height = 60;
        var top = wall.Top * GameWorld.DepthScale;
        var bottom = wall.Bottom * GameWorld.DepthScale;
        var width = wall.Right - wall.Left;
        var seed = unchecked((uint)(wall.Left * 73856093) ^ (uint)(wall.Top * 19349663) ^ (uint)(wall.Right * 83492791));
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        var frontTop = bottom - height;
        dc.DrawRectangle(PlayerShadowBrush, null, new Rect(wall.Left - 8, top - 2, width + 16, bottom - top + 12));
        dc.DrawRectangle(StalagmiteShadeBrush, CaveOutlinePen, new Rect(wall.Left, frontTop, width, height));
        // Jagged rock face: overlapping angular slabs of varying tone.
        var x = wall.Left;
        while (x < wall.Right)
        {
            var w = Math.Min(wall.Right - x, 18 + Next() * 30);
            var tone = Next();
            var brush = tone < 0.4 ? StalagmiteBrush : tone < 0.8 ? StalagmiteShadeBrush : CaveRimBrush;
            var y1 = frontTop + Next() * 14;
            var y2 = bottom - Next() * 10;
            dc.DrawGeometry(brush, null, CreatePolygon(
                new Point(x, y1), new Point(x + w, y1 + Next() * 8), new Point(x + w, y2), new Point(x, y2 - Next() * 8)));
            if (Next() < 0.35)
                dc.DrawLine(CrackPen, new Point(x + w * 0.5, y1 + 3), new Point(x + w * 0.5 + (Next() - 0.5) * 10, y2 - 4));
            x += w;
        }

        // Top surface with a rough lit edge.
        dc.DrawRectangle(CaveRimBrush, CaveOutlinePen, new Rect(wall.Left, top - height, width, bottom - top));
        dc.DrawRectangle(CaveRimLightBrush, null, new Rect(wall.Left, top - height, width, 3));
        for (var i = 0; i < Math.Max(2, (int)(width / 50)); i++)
        {
            var px = wall.Left + Next() * width;
            dc.DrawEllipse(CaveRubbleBrush, null, new Point(px, top - height + Next() * (bottom - top)), 3 + Next() * 4, 2 + Next() * 2);
        }

        // Stalactite-like drips and damp patches.
        for (var i = 0; i < Math.Max(1, (int)(width / 80)); i++)
        {
            var px = wall.Left + Next() * width;
            dc.DrawEllipse(CaveWetBrush, null, new Point(px, frontTop + 8 + Next() * 20), 6 + Next() * 8, 4 + Next() * 4);
        }
    }

    private void DrawCaveDarkness(DrawingContext dc, double width, double height, (double X, double Y) camera)
    {
        var px = (_world.PlayerX - camera.X) * Zoom;
        var py = (_world.PlayerY - camera.Y) * Zoom;
        var radius = Math.Max(width, height) * 0.55;
        var brush = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.5, 0.5),
            Center = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 4, 4, 10), 0.0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(70, 4, 4, 10), 0.45));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(215, 4, 4, 10), 1.0));
        brush.Freeze();
        var area = new Rect(px - radius, py - radius, radius * 2, radius * 2);
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
        dc.DrawRectangle(CreateBrush(4, 4, 10, 215), null, new Rect(0, 0, width, Math.Max(0, area.Top)));
        dc.DrawRectangle(CreateBrush(4, 4, 10, 215), null,
            new Rect(0, Math.Min(height, area.Bottom), width, Math.Max(0, height - area.Bottom)));
        dc.DrawRectangle(CreateBrush(4, 4, 10, 215), null, new Rect(0, area.Top, Math.Max(0, area.Left), area.Height));
        dc.DrawRectangle(CreateBrush(4, 4, 10, 215), null,
            new Rect(Math.Min(width, area.Right), area.Top, Math.Max(0, width - area.Right), area.Height));
        dc.DrawRectangle(brush, null, area);
        dc.Pop();
    }
}
