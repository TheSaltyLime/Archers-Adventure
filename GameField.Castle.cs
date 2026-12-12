using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private GameWorld? _castleWorld;
    internal bool InCastle => _world.IsCastle;
    internal bool CastleBossAlive => _world.IsCastle && _world.LivingBoss is not null;
    internal int CastleGuardsRemaining => _world.IsCastle ? _world.CastleGuardsRemaining : 0;

    private static readonly Brush CastleMarkerBrush = CreateBrush(237, 193, 108);
    private static readonly Brush CastleStoneBrush = CreateBrush(121, 119, 111);
    private static readonly Brush CastleStoneLightBrush = CreateBrush(165, 160, 145);
    private static readonly Brush CastleStoneDarkBrush = CreateBrush(65, 64, 62);
    private static readonly Brush CastleFloorBrush = CreateBrush(84, 79, 74);
    private static readonly Brush CastleRugBrush = CreateBrush(119, 38, 42);
    private static readonly Brush CastleGoldBrush = CreateBrush(205, 166, 82);
    private static readonly Brush CastleDoorBrush = CreateBrush(56, 35, 29);
    private static readonly Brush CastleLightBrush = CreateBrush(255, 183, 76, 80);
    private static readonly Brush CastleMortarBrush = CreateBrush(69, 68, 65);
    private static readonly Brush CastleWoodLightBrush = CreateBrush(105, 69, 48);
    private static readonly Brush CastleIronBrush = CreateBrush(44, 43, 42);
    private static readonly Brush CastleDustBrush = CreateBrush(193, 176, 142, 35);
    private static readonly Brush CastleMossBrush = CreateBrush(68, 91, 60, 130);
    private static readonly Brush CastleTorchGlowBrush = CreateTint(255, 166, 68, 100);
    private static readonly Brush CastleFloorShadeBrush = CreateBrush(29, 27, 28, 32);
    private static readonly Brush CastleFloorLightBrush = CreateBrush(194, 183, 160, 30);
    private static readonly Brush[] CastleBlockBrushes =
    [
        CreateBrush(132, 130, 120), CreateBrush(145, 142, 130),
        CreateBrush(122, 123, 115), CreateBrush(153, 149, 135),
        CreateBrush(111, 115, 109)
    ];
    private static readonly Pen CastleWoodGrainPen = CreatePen(CreateBrush(40, 26, 22, 160), 1.2);
    private static readonly Pen CastleStoneGlintPen = CreatePen(CreateBrush(220, 210, 183, 95), 1);
    private static readonly Pen CastleCrackPen = CreatePen(CreateBrush(52, 52, 49, 150), 1.3);
    private static readonly Pen CastleMasonryPen = CreatePen(CreateBrush(54, 51, 49), 2);
    private static readonly Pen CastleTrimPen = CreatePen(CastleGoldBrush, 3);
    private static readonly Dictionary<(CastleGate Gate, bool Cleared), Drawing> CastleGateCache = [];
    private static Drawing? _castleRoomDrawing;
    private static readonly Dictionary<Wall, Drawing> CastleWallDrawings = [];

    private static void DrawCastleWall(DrawingContext dc, Wall wall)
    {
        if (!CastleWallDrawings.TryGetValue(wall, out var drawing))
        {
            var group = new DrawingGroup();
            using (var context = group.Open())
            {
                var y = wall.Bottom * GameWorld.DepthScale;
                DrawCastleMasonry(context, new Rect(wall.Left, y - 90, wall.Right - wall.Left, 90), 65, 25);
                context.DrawRectangle(CastleStoneDarkBrush, CastleMasonryPen,
                    new Rect(wall.Left, y - 100, wall.Right - wall.Left, 10));
                context.DrawLine(CastleStoneGlintPen, new Point(wall.Left, y - 98), new Point(wall.Right, y - 98));
            }
            group.Freeze();
            CastleWallDrawings[wall] = drawing = group;
        }
        dc.DrawDrawing(drawing);
    }

    private void DrawCastleBossDoor(DrawingContext dc)
    {
        var x = GameWorld.CastlePartitionDoorX(1);
        var y = GameWorld.CastlePartitionY(1);
        if (_world.CastleGuardsRemaining > 0)
        {
            dc.DrawRectangle(CastleIronBrush, CastleMasonryPen, new Rect(x - 120, y - 76, 240, 96));
            for (var i = -5; i <= 5; i++)
                dc.DrawLine(CastleTrimPen, new Point(x + i * 21, y - 75), new Point(x + i * 21, y + 18));
        }
        else
            dc.DrawEllipse(CastleTorchGlowBrush, null, new Point(x, y), 130, 22);
    }

    private void EnterCastle()
    {
        _transitioning = true;
        try
        {
            if (_castleWorld is null)
            {
                _castleWorld = GameWorld.CreateCastle(_surface.Level, _surface.Progress,
                    _surface.CastleBossDamage, _surface.CastleCleared, _surface.CastleGuardDamage);
                BindWorld(_castleWorld);
            }
            _castleWorld.EnterCastleFrom(_surface);
            _surfaceExploration = _exploration;
            _surfaceExploration.Reveal(_surface.PlayerX, _surface.PlayerY);
            _world = _castleWorld;
            _exploration = new ExplorationMap();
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

    private void ExitCastle()
    {
        _transitioning = true;
        try
        {
            _world.ClearExitRequest();
            _surface.ReturnFromCastle(_world);
            _world = _surface;
            _exploration = _surfaceExploration;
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

    private static void DrawCastleGate(DrawingContext dc, CastleGate gate, bool cleared)
    {
        if (!CastleGateCache.TryGetValue((gate, cleared), out var drawing))
        {
            if (CastleGateCache.Count >= 128) CastleGateCache.Clear();
            var group = new DrawingGroup();
            using (var context = group.Open()) RenderCastleGate(context, gate, cleared);
            group.Freeze();
            CastleGateCache[(gate, cleared)] = drawing = group;
        }
        dc.DrawDrawing(drawing);
    }

    private static void RenderCastleGate(DrawingContext dc, CastleGate gate, bool cleared)
    {
        var (x, y) = (gate.X, gate.Y);
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + 25, y + 10), 215, 54);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y + 2), 188, 28);
        dc.DrawGeometry(CastleStoneDarkBrush, CastleMasonryPen, CreatePolygon(
            new Point(x - 145, y - 180), new Point(x - 120, y - 196),
            new Point(x + 166, y - 196), new Point(x + 145, y - 180)));
        DrawCastleMasonry(dc, new Rect(x - 145, y - 180, 290, 180), 44, 20);
        dc.DrawRectangle(CastleStoneDarkBrush, null, new Rect(x + 110, y - 180, 35, 180));
        dc.DrawRectangle(CastleStoneDarkBrush, CastleMasonryPen, new Rect(x - 145, y - 15, 290, 15));
        dc.DrawLine(CastleStoneGlintPen, new Point(x - 145, y - 14), new Point(x + 145, y - 14));
        dc.DrawRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(x - 145, y - 188, 290, 10));
        for (var i = 0; i < 9; i++)
        {
            var sx = x - 139 + i * 32;
            dc.DrawRectangle(CastleStoneBrush, CastleMasonryPen, new Rect(sx, y - 204, 21, 17));
            dc.DrawLine(CastleStoneGlintPen, new Point(sx + 2, y - 202), new Point(sx + 18, y - 202));
        }
        for (var side = -1; side <= 1; side += 2)
        {
            var tx = x + side * 150;
            dc.DrawRectangle(CastleStoneDarkBrush, CastleMasonryPen, new Rect(tx - 40, y - 240, 80, 240));
            DrawCastleMasonry(dc, new Rect(tx - 35, y - 236, 58, 232), 29, 20);
            dc.DrawRectangle(CastleStoneDarkBrush, null, new Rect(tx + 23, y - 236, 13, 232));
            dc.DrawGeometry(CastleStoneBrush, CastleMasonryPen, CreatePolygon(
                new Point(tx - 40, y - 46), new Point(tx - 35, y - 54),
                new Point(tx - 27, y - 54), new Point(tx - 25, y),
                new Point(tx - 45, y)));
            dc.DrawLine(CastleStoneGlintPen, new Point(tx - 38, y - 43), new Point(tx - 43, y - 3));
            dc.DrawRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(tx - 45, y - 251, 90, 14));
            for (var merlon = 0; merlon < 4; merlon++)
                dc.DrawRectangle(CastleStoneLightBrush, CastleMasonryPen,
                    new Rect(tx - 44 + merlon * 23, y - 265, 16, 15));
            dc.DrawRoundedRectangle(CastleStoneDarkBrush, CastleMasonryPen, new Rect(tx - 10, y - 181, 20, 54), 9, 9);
            dc.DrawRoundedRectangle(TowerWindowBrush, null, new Rect(tx - 5, y - 174, 10, 39), 5, 5);
            dc.DrawLine(CastleStoneGlintPen, new Point(tx - 7, y - 170), new Point(tx - 7, y - 139));
            dc.DrawEllipse(CastleMossBrush, null, new Point(tx - 20, y - 8), 13, 4);
        }
        dc.DrawRoundedRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(x - 55, y - 115, 110, 115), 45, 28);
        dc.DrawRoundedRectangle(CastleStoneDarkBrush, null, new Rect(x - 47, y - 108, 94, 108), 39, 25);
        dc.DrawRoundedRectangle(CastleDoorBrush, CastleMasonryPen, new Rect(x - 41, y - 101, 82, 101), 35, 25);
        dc.DrawRoundedRectangle(CastleWoodLightBrush, null, new Rect(x - 38, y - 97, 76, 94), 33, 23);
        for (var i = -2; i <= 2; i++)
            dc.DrawLine(CastleWoodGrainPen, new Point(x + i * 14, y - 78), new Point(x + i * 14, y - 3));
        for (var i = -1; i <= 1; i++)
        {
            var sy = y - 20 - i * 20;
            dc.DrawRectangle(CastleIronBrush, null, new Rect(x - 38, sy, 76, 4));
            for (var rivet = -2; rivet <= 2; rivet++)
                dc.DrawEllipse(CastleStoneLightBrush, null, new Point(x + rivet * 15, sy + 2), 1.3, 1.3);
        }
        dc.DrawLine(CastleWoodGrainPen, new Point(x, y - 88), new Point(x, y - 3));
        dc.DrawEllipse(CastleGoldBrush, null, new Point(x - 5, y - 47), 2, 2);
        dc.DrawEllipse(CastleGoldBrush, null, new Point(x + 5, y - 47), 2, 2);
        dc.DrawEllipse(cleared ? CastleGoldBrush : CastleLightBrush, null, new Point(x, y - 125), 15, 15);
        dc.DrawRectangle(CastleRugBrush, CastleTrimPen, new Rect(x - 17, y - 210, 34, 48));
        dc.DrawGeometry(CastleGoldBrush, null, CreatePolygon(new Point(x, y - 202),
            new Point(x + 8, y - 187), new Point(x, y - 173), new Point(x - 8, y - 187)));
        for (var side = -1; side <= 1; side += 2)
        {
            var tx = x + side * 88;
            dc.DrawEllipse(CastleTorchGlowBrush, null, new Point(tx, y - 85), 45, 54);
            dc.DrawLine(CastleMasonryPen, new Point(tx, y - 79), new Point(tx, y - 62));
            dc.DrawEllipse(FireOuterBrush, null, new Point(tx, y - 87), 5, 10);
            dc.DrawEllipse(FireCoreBrush, null, new Point(tx, y - 86), 2.5, 5);
        }
    }

    private static void DrawCastleMasonry(DrawingContext dc, Rect bounds, double blockWidth, double blockHeight)
    {
        dc.DrawRectangle(CastleMortarBrush, CastleMasonryPen, bounds);
        dc.PushClip(new RectangleGeometry(bounds));
        var rows = (int)Math.Ceiling(bounds.Height / blockHeight);
        var columns = (int)Math.Ceiling(bounds.Width / blockWidth) + 1;
        for (var row = 0; row < rows; row++)
        {
            for (var col = -1; col < columns; col++)
            {
                var bx = bounds.Left + col * blockWidth + (row % 2) * blockWidth / 2;
                var by = bounds.Top + row * blockHeight;
                var index = (row * 13 + (col + 1) * 7) % CastleBlockBrushes.Length;
                dc.DrawRectangle(CastleBlockBrushes[index], null,
                    new Rect(bx + 1, by + 1, blockWidth - 2, blockHeight - 2));
                dc.DrawLine(CastleStoneGlintPen, new Point(bx + 2, by + 2), new Point(bx + blockWidth - 3, by + 2));
                if ((row * 3 + col + 1) % 7 == 0)
                {
                    dc.DrawLine(CastleCrackPen, new Point(bx + blockWidth * 0.6, by + 4),
                        new Point(bx + blockWidth * 0.52, by + blockHeight * 0.55));
                    dc.DrawLine(CastleCrackPen, new Point(bx + blockWidth * 0.52, by + blockHeight * 0.55),
                        new Point(bx + blockWidth * 0.64, by + blockHeight - 3));
                }
            }
        }
        dc.Pop();
    }

    private static void DrawCastleRoom(DrawingContext dc)
    {
        if (_castleRoomDrawing is null)
        {
            var group = new DrawingGroup();
            using (var context = group.Open()) RenderCastleRoom(context);
            group.Freeze();
            _castleRoomDrawing = group;
        }
        dc.DrawDrawing(_castleRoomDrawing);
    }

    private static void RenderCastleRoom(DrawingContext dc)
    {
        var x = GameWorld.BaseX;
        var y = GameWorld.BaseY;
        var left = x - GameWorld.CastleHalfWidth;
        var top = y - GameWorld.CastleHalfHeight;
        var width = GameWorld.CastleHalfWidth * 2;
        var height = GameWorld.CastleHalfHeight * 2;
        dc.DrawRectangle(CastleDoorBrush, null, new Rect(0, 0, GameWorld.FieldSize, GameWorld.ProjectedHeight));
        dc.DrawRectangle(CastleFloorBrush, CastleMasonryPen, new Rect(left, top, width, height));
        for (var row = 0; row < (int)Math.Ceiling(height / 80); row++)
        {
            var sy = top + row * 80;
            dc.DrawLine(StoneJointPen, new Point(left, sy), new Point(left + width, sy));
            for (var col = -1; col < 11; col++)
            {
                var sx = left + col * 150 + (row % 2) * 75;
                var tileLeft = Math.Max(sx, left);
                var tileRight = Math.Min(sx + 150, left + width);
                if (tileRight <= tileLeft) continue;
                if ((row + col + 11) % 4 == 0)
                    dc.DrawRectangle(CastleFloorLightBrush, null,
                        new Rect(tileLeft + 1, sy + 1, tileRight - tileLeft - 1, 78));
                else if ((row * 3 + col + 11) % 5 == 0)
                    dc.DrawRectangle(CastleFloorShadeBrush, null,
                        new Rect(tileLeft + 1, sy + 1, tileRight - tileLeft - 1, 78));
                if (sx >= left)
                    dc.DrawLine(StoneJointPen, new Point(sx, sy), new Point(sx, sy + 80));
                dc.DrawLine(CastleStoneGlintPen, new Point(tileLeft + 2, sy + 3),
                    new Point(Math.Max(tileLeft + 2, tileRight - 3), sy + 3));
                if ((row * 7 + col * 3) % 8 == 0)
                {
                    dc.DrawLine(CastleCrackPen, new Point(tileLeft + 14, sy + 18), new Point(tileLeft + 27, sy + 30));
                    dc.DrawLine(CastleCrackPen, new Point(tileLeft + 27, sy + 30), new Point(tileLeft + 23, sy + 43));
                    dc.DrawEllipse(CastleDustBrush, null, new Point((tileLeft + tileRight) / 2, sy + 54), 25, 8);
                }
            }
        }
        dc.DrawRectangle(CastleRugBrush, CastleTrimPen, new Rect(x - 140, top + 175, 280, height - 250));
        dc.DrawRectangle(null, CastleStoneGlintPen, new Rect(x - 126, top + 188, 252, height - 276));
        dc.DrawLine(CastleCrackPen, new Point(x - 107, top + 190), new Point(x - 107, top + height - 89));
        dc.DrawLine(CastleCrackPen, new Point(x + 107, top + 190), new Point(x + 107, top + height - 89));
        for (var i = 0; i < 7; i++)
        {
            var sy = top + 240 + i * 125;
            dc.DrawGeometry(CastleGoldBrush, null, CreatePolygon(new Point(x, sy - 20),
                new Point(x + 16, sy), new Point(x, sy + 20), new Point(x - 16, sy)));
        }
        DrawCastleMasonry(dc, new Rect(left, top, width, 145), 150, 70);
        dc.DrawRectangle(CastleStoneDarkBrush, CastleMasonryPen, new Rect(left, top + 130, width, 15));
        dc.DrawLine(CastleStoneGlintPen, new Point(left, top + 132), new Point(left + width, top + 132));
        for (var i = -1; i <= 1; i++)
        {
            var sx = x + i * 600;
            dc.DrawRoundedRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(sx - 37, top + 8, 74, 117), 32, 25);
            dc.DrawRoundedRectangle(CastleStoneDarkBrush, null, new Rect(sx - 29, top + 16, 58, 103), 25, 20);
            dc.DrawRoundedRectangle(TowerWindowBrush, null, new Rect(sx - 24, top + 22, 48, 93), 21, 17);
            dc.DrawLine(CastleStoneGlintPen, new Point(sx, top + 28), new Point(sx, top + 111));
            dc.DrawLine(CastleStoneGlintPen, new Point(sx - 21, top + 68), new Point(sx + 21, top + 68));
        }
        for (var side = -1; side <= 1; side += 2)
        {
            var sx = x + side * 430;
            dc.DrawRectangle(CastleRugBrush, CastleTrimPen, new Rect(sx - 40, top + 25, 80, 105));
            dc.DrawGeometry(CastleGoldBrush, null, CreatePolygon(new Point(sx, top + 43),
                new Point(sx + 17, top + 62), new Point(sx, top + 94), new Point(sx - 17, top + 62)));
            dc.DrawLine(CastleStoneGlintPen, new Point(sx - 34, top + 31), new Point(sx - 34, top + 121));
            dc.DrawEllipse(CastleTorchGlowBrush, null, new Point(sx, top + 170), 120, 100);
            dc.DrawEllipse(CastleIronBrush, null, new Point(sx, top + 156), 12, 4);
            dc.DrawLine(CastleMasonryPen, new Point(sx, top + 158), new Point(sx, top + 171));
            dc.DrawEllipse(FireOuterBrush, null, new Point(sx, top + 145), 8, 15);
            dc.DrawEllipse(FireCoreBrush, null, new Point(sx, top + 145), 4, 8);
            for (var i = 0; i < 3; i++)
            {
                var sy = top + 250 + i * 270;
                dc.DrawEllipse(SoftShadowBrush, null, new Point(sx + 15, sy + 8), 60, 20);
                dc.DrawRoundedRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(sx - 25, sy - 90, 50, 90), 7, 7);
                dc.DrawRectangle(CastleStoneDarkBrush, null, new Rect(sx + 10, sy - 88, 12, 86));
                dc.DrawLine(CastleStoneGlintPen, new Point(sx - 18, sy - 84), new Point(sx - 18, sy - 5));
                dc.DrawLine(CastleCrackPen, new Point(sx - 2, sy - 73), new Point(sx - 8, sy - 52));
                dc.DrawLine(CastleCrackPen, new Point(sx - 8, sy - 52), new Point(sx + 1, sy - 42));
                dc.DrawRectangle(CastleStoneBrush, CastleMasonryPen, new Rect(sx - 30, sy - 8, 60, 10));
                dc.DrawRectangle(CastleStoneLightBrush, CastleMasonryPen, new Rect(sx - 32, sy - 98, 64, 12));
            }
        }
        for (var room = 0; room < 2; room++)
            {
                var doorX = GameWorld.CastlePartitionDoorX(room);
                var doorY = GameWorld.CastlePartitionY(room);
                dc.DrawRectangle(CastleRugBrush, CastleTrimPen, new Rect(doorX - 100, doorY - 110, 200, 220));
                for (var side = -1; side <= 1; side += 2)
                {
                    var sx = doorX + side * 130;
                    dc.DrawEllipse(CastleTorchGlowBrush, null, new Point(sx, doorY - 60), 80, 100);
                    dc.DrawEllipse(FireOuterBrush, null, new Point(sx, doorY - 60), 7, 14);
                    dc.DrawEllipse(FireCoreBrush, null, new Point(sx, doorY - 58), 3, 7);
                }
            }
        dc.DrawRoundedRectangle(CastleDoorBrush, CastleTrimPen,
            new Rect(x - 70, GameWorld.CastleDoorY - 5, 140, 65), 15, 15);
        for (var i = -3; i <= 3; i++)
            dc.DrawLine(CastleWoodGrainPen, new Point(x + i * 17, GameWorld.CastleDoorY + 2),
                new Point(x + i * 17, GameWorld.CastleDoorY + 50));
        dc.DrawLine(CastleTrimPen, new Point(x - 62, GameWorld.CastleDoorY + 18),
            new Point(x + 62, GameWorld.CastleDoorY + 18));
        dc.DrawRectangle(CastleLightBrush, null, new Rect(x - 54, GameWorld.CastleDoorY + 25, 108, 13));
    }
}
