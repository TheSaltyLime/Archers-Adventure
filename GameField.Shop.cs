using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private GameWorld? _shopParent;
    private ExplorationMap? _shopParentExploration;

    public event EventHandler? ShopRequested;

    internal bool InShop => _world.IsShop;
    internal bool NearShopkeeper => _world.IsShop && _world.NearShopkeeper;

    internal void ApplyShopClassChange()
    {
        if (!_world.IsShop) throw new InvalidOperationException("Classes can only change inside a shop.");
        _world.ApplyShopClassChange(_world);
        _surface.ApplyShopClassChange(_world);
        foreach (var site in _caveSites.Values) site.World.ApplyShopClassChange(_world);
        _castleWorld?.ApplyShopClassChange(_world);
        ClearInput();
        InvalidateVisual();
    }

    private static readonly Brush ShopOutsideBrush = CreateBrush(14, 10, 8);
    private static readonly Brush ShopFloorBrush = CreateBrush(124, 86, 52);
    private static readonly Brush ShopPlankBrush = CreateBrush(98, 66, 38, 150);
    private static readonly Brush ShopWallBrush = CreateBrush(82, 56, 36);
    private static readonly Brush ShopWallTopBrush = CreateBrush(58, 38, 24);
    private static readonly Brush ShopRugBrush = CreateBrush(150, 40, 44);
    private static readonly Brush ShopRugTrimBrush = CreateBrush(226, 186, 82);
    private static readonly Brush ShopDoorLightBrush = CreateBrush(255, 236, 170, 120);
    private static readonly Brush WoodDarkBrush = CreateBrush(66, 42, 24);
    private static readonly Brush WoodMidBrush = CreateBrush(120, 80, 46);
    private static readonly Brush WoodLightBrush = CreateBrush(164, 116, 70);
    private static readonly Brush ThatchBrush = CreateBrush(190, 150, 70);
    private static readonly Brush ThatchDarkBrush = CreateBrush(140, 104, 46);
    private static readonly Brush RobeBrush = CreateBrush(96, 52, 120);
    private static readonly Brush RobeTrimBrush = CreateBrush(224, 184, 80);
    private static readonly Brush KeeperSkinBrush = CreateBrush(228, 184, 148);
    private static readonly Brush BeardBrush = CreateBrush(220, 220, 224);
    private static readonly Brush ShopMarkerBrush = CreateBrush(230, 90, 255);
    private static readonly Pen ShopMarkerBorderPen = CreatePen(ShopMarkerBrush, 2);
    private static readonly Pen ShopOutlinePen = CreatePen(CreateBrush(30, 18, 10), 1.6);
    private static readonly Geometry ShopkeeperHat = CreatePolygon(
        new Point(-24, -118), new Point(0, -160), new Point(24, -118));
    private static Drawing? _shopRoomDrawing;

    private void CheckShopTransition()
    {
        if (_transitioning) return;
        if (_world.IsShop)
        {
            if (_world.ExitRequested) ExitShop();
        }
        else if (_world.PendingShop)
        {
            EnterShop();
        }
    }

    private void EnterShop()
    {
        _transitioning = true;
        try
        {
            var parent = _world;
            var shop = GameWorld.CreateShop(parent.Level, parent.Progress);
            BindWorld(shop);
            shop.TakePlayerState(parent);
            parent.ClearPendingShop();
            _surfaceExploration = _inCave < 0 ? _exploration : _surfaceExploration;
            if (_inCave < 0) _surfaceExploration.Reveal(parent.PlayerX, parent.PlayerY);
            _shopParent = parent;
            _shopParentExploration = _exploration;
            _world = shop;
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

    private void ExitShop()
    {
        var shop = _world;
        var parent = _shopParent!;
        _transitioning = true;
        try
        {
            shop.ClearExitRequest();
            parent.ReturnFromShop(shop);
            _world = parent;
            _exploration = _shopParentExploration!;
            _shopParent = null;
            _shopParentExploration = null;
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

    private static void DrawShopRoom(DrawingContext dc)
    {
        if (_shopRoomDrawing is null)
        {
            var group = new DrawingGroup();
            using (var context = group.Open()) RenderShopRoom(context);
            group.Freeze();
            _shopRoomDrawing = group;
        }
        dc.DrawDrawing(_shopRoomDrawing);
    }

    private static void RenderShopRoom(DrawingContext dc)
    {
        const double hw = GameWorld.ShopRoomHalfWidth;
        const double hh = GameWorld.ShopRoomHalfHeight;
        var cx = GameWorld.BaseX;
        var cy = GameWorld.BaseY;
        var room = new Rect(cx - hw, cy - hh, hw * 2, hh * 2);
        dc.DrawRectangle(ShopOutsideBrush, null, new Rect(0, 0, GameWorld.FieldSize, GameWorld.ProjectedHeight));
        dc.DrawRectangle(ShopFloorBrush, ShopOutlinePen, room);
        for (var x = room.Left; x < room.Right; x += 70)
            dc.DrawLine(CreatePen(ShopPlankBrush, 2), new Point(x, room.Top), new Point(x, room.Bottom));
        for (var y = room.Top + 150; y < room.Bottom; y += 140)
            for (var x = room.Left + ((int)(y / 140) % 2) * 35; x < room.Right; x += 70)
                dc.DrawLine(CreatePen(ShopPlankBrush, 2), new Point(x, y), new Point(x + 20, y));

        dc.DrawRectangle(ShopWallBrush, ShopOutlinePen, new Rect(room.Left, room.Top, room.Width, 150));
        dc.DrawRectangle(ShopWallTopBrush, null, new Rect(room.Left, room.Top, room.Width, 22));
        // Shelves with goods along the back wall.
        for (var s = 0; s < 2; s++)
        {
            var sy = room.Top + 62 + s * 48;
            dc.DrawRectangle(WoodDarkBrush, ShopOutlinePen, new Rect(room.Left + 60, sy, room.Width - 120, 8));
            for (var i = 0; i < 16; i++)
            {
                var gx = room.Left + 90 + i * 76 + (s * 30);
                if (gx > room.Right - 90) continue;
                var brush = ((i + s) % 4) switch
                {
                    0 => CrystalBrushes[0], 1 => ShopRugTrimBrush, 2 => ShopRugBrush, _ => CrystalBrushes[1]
                };
                if ((i + s) % 3 == 0)
                    dc.DrawRoundedRectangle(brush, ShopOutlinePen, new Rect(gx, sy - 24, 20, 24), 6, 6);
                else
                    dc.DrawRectangle(brush, ShopOutlinePen, new Rect(gx, sy - 18, 28, 18));
            }
        }

        // Rug leading from the door to the counter.
        dc.DrawRectangle(ShopRugBrush, null, new Rect(cx - 90, room.Top + 190, 180, room.Height - 190));
        dc.DrawRectangle(null, CreatePen(ShopRugTrimBrush, 4), new Rect(cx - 82, room.Top + 198, 164, room.Height - 206));
        // Door opening and daylight.
        var doorY = room.Bottom;
        dc.DrawEllipse(ShopDoorLightBrush, null, new Point(cx, doorY), 150, 60);
        dc.DrawRectangle(CreateBrush(240, 226, 170), ShopOutlinePen, new Rect(cx - 60, doorY - 14, 120, 14));
        dc.DrawRectangle(WoodDarkBrush, null, new Rect(room.Left - 14, room.Top, 14, room.Height + 14));
        dc.DrawRectangle(WoodDarkBrush, null, new Rect(room.Right, room.Top, 14, room.Height + 14));
        dc.DrawRectangle(WoodDarkBrush, null, new Rect(room.Left - 14, room.Bottom, room.Width / 2 - 46, 14));
        dc.DrawRectangle(WoodDarkBrush, null, new Rect(cx + 60, room.Bottom, room.Width / 2 - 46, 14));
    }

    private void DrawShopkeeper(DrawingContext dc, double time)
    {
        var x = GameWorld.ShopkeeperX;
        var y = GameWorld.ShopkeeperY;
        var bob = Math.Sin(time * 2) * 1.5;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y + 4), 44, 13);
        // Robe, head, beard and hat.
        dc.DrawRoundedRectangle(RobeBrush, ShopOutlinePen, new Rect(x - 30, y - 92 + bob, 60, 92), 18, 14);
        for (var fold = -2; fold <= 2; fold++)
        {
            dc.DrawLine(HeroFoldPen, new Point(x + fold * 7, y - 65 + bob),
                new Point(x + fold * 11, y - 5 + bob));
            dc.DrawLine(HeroSeamPen, new Point(x + fold * 7 - 1, y - 60 + bob),
                new Point(x + fold * 11 - 1, y - 8 + bob));
        }
        dc.DrawRectangle(RobeTrimBrush, null, new Rect(x - 30, y - 50 + bob, 60, 6));
        dc.DrawEllipse(KeeperSkinBrush, ShopOutlinePen, new Point(x, y - 104 + bob), 17, 18);
        dc.DrawEllipse(BeardBrush, ShopOutlinePen, new Point(x, y - 92 + bob), 14, 12);
        for (var strand = -3; strand <= 3; strand++)
            dc.DrawLine(HeroFoldPen, new Point(x + strand * 3, y - 100 + bob),
                new Point(x + strand * 2, y - 83 - Math.Abs(strand) + bob));
        dc.DrawEllipse(Brushes.Black, null, new Point(x - 6, y - 108 + bob), 2, 2);
        dc.DrawEllipse(Brushes.Black, null, new Point(x + 6, y - 108 + bob), 2, 2);
        dc.PushTransform(new TranslateTransform(x, y + bob));
        dc.DrawGeometry(RobeBrush, ShopOutlinePen, ShopkeeperHat);
        dc.Pop();
        // Counter in front of the shopkeeper.
        var counter = new Rect(x - 150, y + 36, 300, 46);
        dc.DrawRectangle(WoodMidBrush, ShopOutlinePen, counter);
        dc.DrawRectangle(WoodLightBrush, ShopOutlinePen, new Rect(counter.Left - 6, counter.Top - 8, counter.Width + 12, 12));
        dc.DrawEllipse(GoldBrush, ShopOutlinePen, new Point(x - 70, counter.Top - 12), 9, 4);
        dc.DrawEllipse(GoldBrush, ShopOutlinePen, new Point(x - 58, counter.Top - 15), 9, 4);
        dc.DrawRoundedRectangle(CrystalBrushes[0], ShopOutlinePen, new Rect(x + 60, counter.Top - 26, 18, 20), 6, 6);
    }

    private void DrawHut(DrawingContext dc, ShopHut hut)
    {
        var (x, y) = (hut.X, hut.Y);
        var time = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x + 12, y + 6), 120, 28);
        dc.DrawEllipse(ShopDoorLightBrush, null, new Point(x, y + 4), 90 + Math.Sin(time * 3) * 4, 26);
        // Log walls.
        dc.DrawRectangle(WoodMidBrush, ShopOutlinePen, new Rect(x - 90, y - 120, 180, 120));
        for (var i = 1; i < 6; i++)
            dc.DrawLine(CreatePen(WoodDarkBrush, 1.5), new Point(x - 90, y - i * 20), new Point(x + 90, y - i * 20));
        // Thatched roof.
        dc.DrawGeometry(ThatchBrush, ShopOutlinePen, Geometry.Parse(
            string.Create(CultureInfo.InvariantCulture, $"M {x - 112},{y - 108} L {x},{y - 208} L {x + 112},{y - 108} Z")));
        for (var i = 0; i < 6; i++)
        {
            var ry = y - 112 - i * 15;
            var half = 108 - i * 17;
            dc.DrawLine(CreatePen(ThatchDarkBrush, 2), new Point(x - half, ry), new Point(x + half, ry));
        }

        // Door with a coin sign, a window and a lantern.
        dc.DrawRoundedRectangle(WoodDarkBrush, ShopOutlinePen, new Rect(x - 24, y - 68, 48, 68), 14, 4);
        dc.DrawEllipse(GoldBrush, ShopOutlinePen, new Point(x + 14, y - 34), 3, 3);
        dc.DrawRectangle(ShopDoorLightBrush, ShopOutlinePen, new Rect(x + 40, y - 88, 30, 28));
        dc.DrawRectangle(WoodLightBrush, ShopOutlinePen, new Rect(x - 70, y - 100, 36, 22));
        dc.DrawEllipse(GoldBrush, ShopOutlinePen, new Point(x - 52, y - 89), 7, 7);
        dc.DrawLine(CreatePen(WoodDarkBrush, 2), new Point(x - 90, y - 90), new Point(x - 90, y - 70));
        dc.DrawEllipse(ShopDoorLightBrush, null, new Point(x - 90, y - 62), 16, 16);
        dc.DrawEllipse(GoldBrush, null, new Point(x - 90, y - 62), 5, 6);
    }

    private void DrawShopPrompt(DrawingContext dc, double width, double height)
    {
        var near = _world.NearShopkeeper;
        var text = new FormattedText(
            near ? "Press E to trade with the shopkeeper" : "Walk up to the shopkeeper - leave through the door",
            CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 22,
            near ? GoldBrush : Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var box = new Rect((width - text.Width) / 2 - 16, height - 70, text.Width + 32, text.Height + 14);
        dc.DrawRoundedRectangle(MarkerBackgroundBrush, null, box, 8, 8);
        dc.DrawText(text, new Point(box.Left + 16, box.Top + 7));
    }
}
