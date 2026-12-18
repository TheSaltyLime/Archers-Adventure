using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField : FrameworkElement
{
    private static readonly Brush BackgroundBrush = CreateBrush(15, 27, 32);
    private static readonly Brush ShadowBrush = CreateBrush(5, 12, 14, 150);
    private static readonly Brush FrontSideBrush = CreateBrush(20, 45, 39);
    private static readonly Brush FieldBrush = CreateFieldBrush();
    private static readonly Brush SandFieldBrush = CreateBrush(145, 119, 73);
    private static readonly Brush NightFieldBrush = CreateBrush(38, 58, 76);
    private static readonly Brush HazardBrush = CreateBrush(172, 78, 76, 110);
    private static readonly Pen HazardPen = CreatePen(CreateBrush(235, 131, 98, 200), 3);
    private static readonly Brush PlayerShadowBrush = CreateBrush(3, 14, 18, 110);
    private static readonly Brush PlayerOutlineBrush = CreateBrush(10, 25, 30);
    private static readonly Brush ShirtBrush = CreateBrush(75, 120, 71);
    private static readonly Brush BatBodyBrush = CreateBrush(81, 48, 73);
    private static readonly Brush BatEyeBrush = CreateBrush(255, 195, 106);
    private static readonly Brush EnemyProjectileBrush = CreateBrush(255, 75, 93);
    private static readonly Brush EnemyProjectileGlowBrush = CreateBrush(255, 75, 93, 80);
    private static readonly Pen EnemyProjectilePen = CreateRoundPen(CreateBrush(255, 190, 160), 2);
    private static readonly Brush BossBlastBrush = CreateBrush(198, 104, 255);
    private static readonly Brush BossBlastGlowBrush = CreateBrush(198, 104, 255, 85);
    private static readonly Pen BossChargePen = CreatePen(CreateBrush(255, 150, 255, 220), 5);
    private static readonly Brush ArmorBrush = CreateBrush(165, 167, 177);
    private static readonly Brush GoldBrush = CreateBrush(246, 202, 76);
    private static readonly Brush ChestBrush = CreateBrush(120, 70, 37);
    private static readonly Brush HealthBrush = CreateBrush(233, 95, 78);
    private static readonly Brush FaceDetailBrush = CreateBrush(72, 43, 35);
    private static readonly Brush StunnedWingBrush = CreateBrush(160, 168, 180);
    private static readonly Brush ArrowHeadBrush = CreateBrush(230, 230, 220);
    private static readonly Pen ArrowShaftPen = CreateRoundPen(CreateBrush(214, 176, 112), 3);
    private static readonly Pen StunRingPen = CreatePen(CreateBrush(255, 232, 120), 2);
    private static readonly Pen BowPen = CreateRoundPen(CreateBrush(139, 94, 52), 3);
    private static readonly Pen BowStringPen = CreatePen(CreateBrush(236, 226, 195), 1);
    private static readonly Brush MovePowerBrush = CreateBrush(72, 214, 112);
    private static readonly Brush ShotPowerBrush = CreateBrush(255, 170, 51);
    private static readonly Brush MoveGlowBrush = CreateBrush(72, 214, 112, 70);
    private static readonly Brush BurstPowerBrush = CreateBrush(176, 110, 255);
    private static readonly Brush BurstGlowBrush = CreateBrush(176, 110, 255, 70);
    private static readonly Brush ShotGlowBrush = CreateBrush(255, 170, 51, 70);
    private static readonly Brush ShieldPowerBrush = CreateBrush(75, 141, 255);
    private static readonly Brush ShieldGlowBrush = CreateBrush(75, 141, 255, 70);
    private static readonly Brush FrostPowerBrush = CreateBrush(165, 239, 250);
    private static readonly Brush FrostGlowBrush = CreateBrush(165, 239, 250, 70);
    private static readonly Pen PowerUpRimPen = CreatePen(CreateBrush(255, 255, 255, 220), 2);
    private static readonly Pen PowerUpIconPen = CreateRoundPen(CreateBrush(20, 40, 30), 2.5);
    private static readonly Brush ShirtHighlightBrush = CreateBrush(164, 183, 109);
    private static readonly Brush SkinBrush = CreateBrush(235, 181, 139);
    private static readonly Brush TrousersBrush = CreateBrush(91, 77, 54);
    private static readonly Brush BootBrush = CreateBrush(80, 53, 37);
    private static readonly Brush BuckleBrush = CreateBrush(225, 190, 104);
    private static readonly Brush PrincessMarkerBrush = CreateBrush(223, 166, 238);
    private static readonly Brush MarkerBackgroundBrush = CreateBrush(14, 30, 32, 220);
    private static readonly Typeface HudTypeface = new("Segoe UI Semibold");
    private static readonly Brush MinimapFogBrush = CreateBrush(10, 20, 24);
    private static readonly Brush MarkerArrowBrush = CreateBrush(255, 220, 127);
    private static readonly Brush BaseMarkerArrowBrush = CreateBrush(129, 223, 247);
    private static readonly Brush BaseBrush = CreateBrush(41, 143, 166, 100);
    private static readonly Brush BaseIconBrush = CreateBrush(164, 232, 241, 220);
    private const double Zoom = 0.65;
    private static readonly Brush RockBrush = CreateBrush(117, 127, 122);
    private static readonly Brush WallTopBrush = CreateBrush(186, 136, 102);
    private static readonly Pen WallOutlinePen = CreatePen(CreateBrush(70, 46, 34), 2);
    private static readonly Brush RockLightBrush = CreateBrush(157, 167, 156);
    private static readonly Brush RockDarkBrush = CreateBrush(79, 91, 87);
    private static readonly Pen BoardEdgePen = CreatePen(CreateBrush(143, 185, 125), 2);
    private static readonly Pen PlayerOutlinePen = CreatePen(PlayerOutlineBrush, 1.5);
    private static readonly Pen ShirtPen = CreatePen(ShirtHighlightBrush, 2);
    private static readonly Pen ArmPen = CreateRoundPen(SkinBrush, 5);
    private static readonly Pen SleevePen = CreateRoundPen(ShirtBrush, 6);
    private static readonly Pen LegPen = CreateRoundPen(TrousersBrush, 7);
    private static readonly Pen BootPen = CreateRoundPen(BootBrush, 5);
    private static readonly Pen BeltPen = CreateRoundPen(BootBrush, 3);
    private static readonly Pen ShieldPen = CreatePen(CreateBrush(105, 177, 255, 190), 2);
    private static readonly Pen FrostArrowPen = CreateRoundPen(FrostPowerBrush, 3);
    private static readonly Pen FaceDetailPen = CreateRoundPen(FaceDetailBrush, 0.7);
    private static readonly Pen BatWingBonePen = CreateRoundPen(BatBodyBrush, 1);
    private static readonly Pen PlayerRingPen = CreatePen(CreateBrush(116, 209, 240, 150), 1.5);
    private static readonly Pen MarkerBorderPen = CreatePen(CreateBrush(255, 220, 127, 170), 1);
    private static readonly Pen BaseMarkerBorderPen = CreatePen(CreateBrush(129, 223, 247, 190), 1);
    private static readonly Pen BaseOutlinePen = CreatePen(CreateBrush(129, 223, 247, 220), 3);
    private static readonly Pen RockOutlinePen = CreatePen(CreateBrush(48, 65, 58), 0.045);
    private static readonly Geometry MarkerShape =
        CreatePolygon(new Point(9, 0), new Point(-6, -7), new Point(-3, 0), new Point(-6, 7));
    private static readonly Geometry BaseIcon =
        CreatePolygon(new Point(0, -17), new Point(20, -4), new Point(15, -4),
            new Point(15, 13), new Point(4, 13), new Point(4, 3), new Point(-4, 3),
            new Point(-4, 13), new Point(-15, 13), new Point(-15, -4), new Point(-20, -4));
    private static readonly Geometry RockShape =
        CreatePolygon(new Point(-1, 0), new Point(-0.88, -0.5), new Point(-0.38, -0.95),
            new Point(0.25, -1.02), new Point(0.75, -0.66), new Point(1, -0.06),
            new Point(0.74, 0.45), new Point(0.05, 0.62), new Point(-0.7, 0.45));
    private static readonly Geometry RockLightShape =
        CreatePolygon(new Point(-0.87, -0.48), new Point(-0.38, -0.95), new Point(0.25, -1.02),
            new Point(0.12, -0.62), new Point(-0.3, -0.34));
    private static readonly Geometry RockDarkShape =
        CreatePolygon(new Point(0.12, -0.62), new Point(0.75, -0.66), new Point(1, -0.06),
            new Point(0.74, 0.45), new Point(0.05, 0.62), new Point(0.38, 0.05));
    private static readonly Geometry BatWing = CreateBatWing();
    private static readonly Geometry BatEars =
        CreatePolygon(new Point(-6, -50), new Point(-6, -59), new Point(-1, -55),
            new Point(1, -55), new Point(6, -59), new Point(6, -50));
    private static readonly Geometry ArcherTunic =
        CreatePolygon(new Point(-9, -42), new Point(9, -42), new Point(11, -15),
            new Point(0, -18), new Point(-11, -15));
    private static readonly Geometry ArcherHood =
        CreatePolygon(new Point(-9, -56), new Point(0, -64), new Point(9, -56),
            new Point(5, -56), new Point(0, -60), new Point(-5, -56));

    private readonly HashSet<Key> _pressedKeys = [];
    private enum DrawableKind { Wall, Rock, Treasure, Enemy, Arrow, EnemyProjectile, Player, Princess, Cave, Hut, Shopkeeper, Castle }
    private readonly record struct Drawable(double Y, int Order, DrawableKind Kind, int Index);
    private readonly List<Drawable> _drawables = [];
    private sealed class DamageEffect(double x, double y, int damage, bool defeated)
    {
        public double X { get; } = x;
        public double Y { get; } = y;
        public int Damage { get; } = damage;
        public bool Defeated { get; } = defeated;
        public double Remaining { get; set; } = 1;
    }
    private readonly List<DamageEffect> _damageEffects = [];
    private bool _rendering;
    private TimeSpan? _lastRenderingTime;
    private GameWorld _world = new();
    private GameWorld _surface = null!;
    private ExplorationMap _exploration = new();
    private DrawingGroup? _minimapTerrain;
    private long _lastFrameTimestamp;
    private bool _paused;
    private bool _windowActive = true;
    private bool _mouseHeld;
    private Point _mouseTarget;
    private bool _mapExpanded;
    private bool _showBreadcrumbs;
    private bool _soundEnabled = true;
    private double _alertTimer;
    private double _shockwaveTimer;
    private double _autosaveElapsed;
    private bool _progressDirty;
    private Point _shockwaveCenter;
    private const double ShockwaveDuration = 0.55;
    private Brush CurrentFieldBrush => _world.IsCave ? CaveFloorBrush : ((_world.Level - 1) % 3) switch
    {
        1 => SandFieldBrush,
        2 => NightFieldBrush,
        _ => FieldBrush
    };

    public event EventHandler? FlagCollected;
    public event EventHandler? FlagLost;
    public event EventHandler? BossDefeated;
    public event EventHandler? RoundWon;
    public event EventHandler? ProgressChanged;
    public event EventHandler? AutosaveRequested;

    public GameField()
    {
        _surface = _world;
        BindWorld(_world);
        Focusable = true;

        Loaded += GameField_Loaded;
        Unloaded += GameField_Unloaded;
        SizeChanged += (_, _) => { _minimapTerrain = null; InvalidateVisual(); };
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        using var drawMeasurement = _diagnostics.Measure(draw: true);
        base.OnRender(drawingContext);

        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        drawingContext.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, width, height));

        var camera = _world.CameraOrigin(width / Zoom, height / Zoom);
        const double padding = 500;
        var left = camera.X - padding;
        var right = camera.X + width / Zoom + padding;
        var top = camera.Y - padding;
        var bottom = camera.Y + height / Zoom + padding;
        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
        drawingContext.PushTransform(new ScaleTransform(Zoom, Zoom));
        drawingContext.PushTransform(new TranslateTransform(-camera.X, -camera.Y));
        var season = SeasonForLevel(_world.Level);
        var animationTime = _world.Progress.Settings.ReducedMotion ? 0 : Clock;
        var leafBudget = _world.Progress.Settings.ReducedMotion ? 0 :
            _world.Progress.Settings.Effects == EffectQuality.High ? 6 :
            _world.Progress.Settings.Effects == EffectQuality.Medium ? 2 : 0;

        var field = new Rect(0, 0, GameWorld.FieldSize, GameWorld.ProjectedHeight);
        drawingContext.DrawRectangle(ShadowBrush, null,
            new Rect(0, 20, GameWorld.FieldSize, GameWorld.ProjectedHeight));
        drawingContext.DrawRectangle(FrontSideBrush, null,
            new Rect(0, GameWorld.ProjectedHeight, GameWorld.FieldSize, 16));
        drawingContext.DrawRectangle(CurrentFieldBrush, BoardEdgePen, field);
        if (_world.IsCastle)
        {
            DrawCastleRoom(drawingContext);
            DrawCastleBossDoor(drawingContext);
        }
        else if (_world.IsShop) DrawShopRoom(drawingContext);
        else if (_world.IsCave) DrawCaveGround(drawingContext, left, top, right, bottom);
        else DrawGroundTexture(drawingContext, left, top, right, bottom, _world.Level);
        DrawBiomeTerrain(drawingContext, left, top, right, bottom);
        DrawEncounterAreas(drawingContext, left, top, right, bottom);

        if (_world.IsShop || _world.IsCastle)
        {
        }
        else if (_world.IsCave)
        {
            DrawCaveExit(drawingContext);
        }
        else
        {
            drawingContext.DrawEllipse(BaseBrush, BaseOutlinePen, new Point(GameWorld.BaseX, GameWorld.BaseY),
                GameWorld.BaseRadius, GameWorld.BaseRadius * GameWorld.DepthScale);
            drawingContext.PushTransform(new TranslateTransform(GameWorld.BaseX, GameWorld.BaseY));
            drawingContext.DrawGeometry(BaseIconBrush, null, BaseIcon);
            drawingContext.Pop();
        }

        foreach (var puddle in _world.Puddles)
        {
            if (puddle.X >= left && puddle.X <= right && puddle.Y >= top && puddle.Y <= bottom)
                DrawPuddle(drawingContext, puddle);
        }

        foreach (var hazard in _world.Hazards)
        {
            if (hazard.X >= left && hazard.X <= right && hazard.Y >= top && hazard.Y <= bottom)
                drawingContext.DrawEllipse(HazardBrush, HazardPen, new Point(hazard.X, hazard.Y), 70, 70 * GameWorld.DepthScale);
        }
        foreach (var landmark in _world.Landmarks)
        {
            if (landmark.X >= left && landmark.X <= right && landmark.Y >= top && landmark.Y <= bottom)
                DrawLandmark(drawingContext, landmark, season, animationTime, leafBudget);
        }
        if (_showBreadcrumbs && _world.HasFlag)
        {
            foreach (var crumb in _world.Breadcrumbs)
                if (crumb.X >= left && crumb.X <= right && crumb.Y >= top && crumb.Y <= bottom)
                    drawingContext.DrawEllipse(BaseMarkerArrowBrush, null, new Point(crumb.X, crumb.Y), 5, 3);
        }

        foreach (var powerUp in _world.PowerUps)
        {
            if (powerUp.X >= left && powerUp.X <= right && powerUp.Y >= top && powerUp.Y <= bottom)
                DrawPowerUp(drawingContext, powerUp);
        }
        foreach (var drop in _world.ArmorDrops)
            if (drop.X >= left && drop.X <= right && drop.Y >= top && drop.Y <= bottom)
                DrawArmorDrop(drawingContext, drop);

        DrawEncounters(drawingContext, left, top, right, bottom);
        _drawables.Clear();
        for (var i = 0; i < _world.Walls.Count; i++)
        {
            var wall = _world.Walls[i];
            if (wall.Right >= left && wall.Left <= right &&
                wall.Bottom * GameWorld.DepthScale >= top && wall.Top * GameWorld.DepthScale <= bottom)
                _drawables.Add(new Drawable(wall.Bottom * GameWorld.DepthScale, _drawables.Count, DrawableKind.Wall, i));
        }
        for (var i = 0; i < _world.Rocks.Count; i++)
        {
            var rock = _world.Rocks[i];
            if (rock.X >= left && rock.X <= right && rock.Y >= top && rock.Y <= bottom)
                _drawables.Add(new Drawable(rock.Y, _drawables.Count, DrawableKind.Rock, i));
        }
        for (var i = 0; i < _world.Caves.Count; i++)
        {
            var cave = _world.Caves[i];
            if (cave.X >= left && cave.X <= right && cave.Y >= top && cave.Y <= bottom)
                _drawables.Add(new Drawable(cave.Y, _drawables.Count, DrawableKind.Cave, i));
        }
        if (_world.Shop is { } hut && hut.X >= left && hut.X <= right && hut.Y >= top && hut.Y <= bottom)
            _drawables.Add(new Drawable(hut.Y, _drawables.Count, DrawableKind.Hut, 0));
        if (_world.Castle is { } castle && castle.X >= left && castle.X <= right && castle.Y >= top && castle.Y <= bottom)
            _drawables.Add(new Drawable(castle.Y, _drawables.Count, DrawableKind.Castle, 0));
        if (_world.IsShop)
            _drawables.Add(new Drawable(GameWorld.ShopkeeperY, _drawables.Count, DrawableKind.Shopkeeper, 0));
        for (var i = 0; i < _world.Treasure.Count; i++)
        {
            var treasure = _world.Treasure[i];
            if (treasure.X >= left && treasure.X <= right && treasure.Y >= top && treasure.Y <= bottom)
                _drawables.Add(new Drawable(treasure.Y, _drawables.Count, DrawableKind.Treasure, i));
        }

        for (var i = 0; i < _world.Enemies.Count; i++)
        {
            var enemy = _world.Enemies[i];
            if (!enemy.Defeated && enemy.X >= left && enemy.X <= right && enemy.Y >= top && enemy.Y <= bottom)
                _drawables.Add(new Drawable(enemy.Kind == BatKind.Boss ? double.MaxValue : enemy.Y,
                    _drawables.Count, DrawableKind.Enemy, i));
        }

        for (var i = 0; i < _world.Arrows.Count; i++)
        {
            var arrow = _world.Arrows[i];
            if (arrow.X >= left && arrow.X <= right && arrow.Y >= top && arrow.Y <= bottom)
                _drawables.Add(new Drawable(arrow.Y + arrow.Height, _drawables.Count, DrawableKind.Arrow, i));
        }

        for (var i = 0; i < _world.EnemyProjectiles.Count; i++)
        {
            var projectile = _world.EnemyProjectiles[i];
            if (projectile.X >= left && projectile.X <= right && projectile.Y >= top && projectile.Y <= bottom)
                _drawables.Add(new Drawable(projectile.Y, _drawables.Count, DrawableKind.EnemyProjectile, i));
        }

        _drawables.Add(new Drawable(_world.PlayerY, _drawables.Count, DrawableKind.Player, 0));
        if (_world.HasFlag || _world.FlagPresent && (_world.IsCave || _world.Caves.Count == 0))
            _drawables.Add(new Drawable(_world.FlagY, _drawables.Count, DrawableKind.Princess, 0));
        _drawables.Sort(static (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Order.CompareTo(b.Order));
        foreach (var drawable in _drawables)
        {
            switch (drawable.Kind)
            {
                case DrawableKind.Wall:
                    if (_world.IsCastle) DrawCastleWall(drawingContext, _world.Walls[drawable.Index]);
                    else if (_world.IsCave) DrawCaveWall(drawingContext, _world.Walls[drawable.Index]);
                    else DrawWall(drawingContext, _world.Walls[drawable.Index]);
                    break;
                case DrawableKind.Rock:
                    var rock = _world.Rocks[drawable.Index];
                    DrawRock(drawingContext, rock, season);
                    if (rock.Kind == RockKind.Tree) DrawFallingLeaves(drawingContext, rock, season, animationTime, leafBudget);
                    break;
                case DrawableKind.Cave: DrawCaveEntrance(drawingContext, _world.Caves[drawable.Index]); break;
                case DrawableKind.Hut: DrawHut(drawingContext, _world.Shop!.Value); break;
                case DrawableKind.Castle: DrawCastleGate(drawingContext, _world.Castle!.Value, _world.CastleCleared); break;
                case DrawableKind.Shopkeeper: DrawShopkeeper(drawingContext, animationTime); break;
                case DrawableKind.Treasure: DrawTreasure(drawingContext, _world.Treasure[drawable.Index]); break;
                case DrawableKind.Arrow: DrawArrow(drawingContext, _world.Arrows[drawable.Index]); break;
                case DrawableKind.EnemyProjectile:
                    DrawEnemyProjectile(drawingContext, _world.EnemyProjectiles[drawable.Index]);
                    break;
                case DrawableKind.Player:
                    DrawHero(drawingContext, new Point(_world.PlayerX, _world.PlayerY), 1.8, _world);
                    if (_world.DefenseRemaining > 0)
                        drawingContext.DrawEllipse(null, ShieldPen,
                            new Point(_world.PlayerX, _world.PlayerY - 40), 45, 70);
                    break;
                case DrawableKind.Princess:
                    DrawPrincess(drawingContext, _world);
                    break;
                case DrawableKind.Enemy:
                    var enemy = _world.Enemies[drawable.Index];
                    var isBoss = enemy.Kind == BatKind.Boss;
                    var isCrawler = enemy.Form >= BatKind.Slime;
                    if (isBoss && enemy.SpecialCharge > 0)
                    {
                        var progress = 1 - enemy.SpecialCharge / enemy.ChargeTime;
                        drawingContext.DrawEllipse(null, BossChargePen, new Point(enemy.X, enemy.Y - 200),
                            100 + 50 * progress, 100 + 50 * progress);
                    }
                    if (enemy.CastleGuard) DrawCastleGuard(drawingContext, enemy, animationTime);
                    else if (isCrawler) DrawCreature(drawingContext, enemy, animationTime);
                    else DrawBat(drawingContext, enemy, isBoss ? 7 : 1.8, animationTime);
                    if (enemy.DamageTaken > 0)
                    {
                        var healthWidth = isBoss ? 84 : 44;
                        var bossTop = isCrawler ? 3.5 * (enemy.Form switch
                        {
                            BatKind.Slime => 70, BatKind.Spider => 60, BatKind.Wraith => 120, _ => 150
                        }) : 460;
                        var healthY = enemy.Y - (isBoss ? bossTop : isCrawler ? (enemy.Kind == BatKind.Golem ? 150 : 90) : 126);
                        drawingContext.DrawRectangle(MarkerBackgroundBrush, null,
                            new Rect(enemy.X - healthWidth / 2, healthY, healthWidth, 7));
                        drawingContext.DrawRectangle(HealthBrush, null, new Rect(enemy.X - healthWidth / 2, healthY,
                            healthWidth * (enemy.MaxHealth - enemy.DamageTaken) / enemy.MaxHealth, 7));
                    }
                    if (enemy.StunTimer > 0)
                        drawingContext.DrawEllipse(null, StunRingPen,
                            new Point(enemy.X, enemy.Y - (isBoss ? 390 : isCrawler ? 70 : 100)), isBoss ? 40 : 14, isBoss ? 14 : 5);
                    break;
            }
        }

        DrawBossWarnings(drawingContext);
        DrawSkillEffect(drawingContext);

        foreach (var effect in _damageEffects)
        {
            if (effect.X < left || effect.X > right || effect.Y < top || effect.Y > bottom) continue;
            drawingContext.PushOpacity(Math.Min(1, effect.Remaining * 2));
            if (effect.Defeated)
                drawingContext.DrawEllipse(null, StunRingPen, new Point(effect.X, effect.Y - 55),
                    30 + (1 - effect.Remaining) * 55, 20 + (1 - effect.Remaining) * 30);
            var text = new FormattedText($"-{effect.Damage}", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 24, effect.Defeated ? GoldBrush : Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            drawingContext.DrawText(text, new Point(effect.X - text.Width / 2, effect.Y - 140 - (1 - effect.Remaining) * 50));
            drawingContext.Pop();
        }

        if (_shockwaveTimer > 0)
        {
            var progress = 1 - _shockwaveTimer / ShockwaveDuration;
            drawingContext.PushOpacity(1 - progress);
            drawingContext.DrawEllipse(null, ShieldPen, _shockwaveCenter,
                GameWorld.ShieldRepelRadius * progress, GameWorld.ShieldRepelRadius * progress * GameWorld.DepthScale);
            drawingContext.Pop();
        }

        drawingContext.Pop();
        drawingContext.Pop();

        if (_world.IsCave) DrawCaveDarkness(drawingContext, width, height, camera);
        DrawGoldStatus(drawingContext);
        DrawBoostStatus(drawingContext);
        DrawBossStatus(drawingContext, width);
        if (!_world.IsShop && !_world.IsCastle) DrawMinimap(drawingContext, width, height);
        else if (_world.IsShop) DrawShopPrompt(drawingContext, width, height);
        DrawAlert(drawingContext, width);
        DrawAdventureStatus(drawingContext, height);
        var encounterBounds = DrawEncounterStatus(drawingContext, width, height);
        DrawArmorNotice(drawingContext, width, height, encounterBounds);
        if (_diagnostics.Enabled)
            AdventureText(drawingContext, _diagnosticText, new Point(14, height - 130), Brushes.White, 12);

        if (_world.DirectionToFlag is { } direction)
        {
            DrawDirectionMarker(drawingContext, width, height, camera, direction, false);
        }
        else if (_world.DirectionToBase is { } baseDirection)
        {
            DrawDirectionMarker(drawingContext, width, height, camera, baseDirection, true);
        }
        else if (_world.DirectionToBoss is { } bossDirection)
        {
            DrawDirectionMarker(drawingContext, width, height, camera, bossDirection, false);
        }

        if (_world.ShopGuideDirection(_surface) is { } shopDirection)
        {
            DrawDirectionMarker(drawingContext, width, height, camera, shopDirection, false, isShop: true);
        }

        drawingContext.Pop();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_paused || !_windowActive) return;
        if (e.Key == Key.F3 && !e.IsRepeat)
        {
            _diagnostics.Enabled = !_diagnostics.Enabled;
            e.Handled = true;
            return;
        }
        if (IsMovementKey(e.Key))
        {
            _pressedKeys.Add(e.Key);
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Attack, e.Key))
        {
            _pressedKeys.Add(e.Key);
            if (!e.IsRepeat && _world.Fire(_world.FacingX, _world.FacingY))
            {
                PlaySound(GameSound.Bow);
            }
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Skill, e.Key) && !e.IsRepeat)
        {
            if (_world.UseSkill()) PlayAttackSound();
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Defense, e.Key) && !e.IsRepeat)
        {
            if (_world.UseDefense()) PlaySound(GameSound.Pickup);
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Interact, e.Key) && !e.IsRepeat &&
            (_world.InteractEncounter() || _world.InteractBiome()))
        {
            PlaySound(GameSound.Pickup);
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Interact, e.Key) && !e.IsRepeat && _world.IsShop && _world.NearShopkeeper)
        {
            ClearInput();
            ShopRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Map, e.Key) && !e.IsRepeat)
        {
            _mapExpanded = !_mapExpanded;
            _minimapTerrain = null;
            e.Handled = true;
            return;
        }
        if (Matches(InputAction.Trail, e.Key) && !e.IsRepeat)
        {
            _showBreadcrumbs = !_showBreadcrumbs;
            e.Handled = true;
            return;
        }

        if (Matches(InputAction.Sound, e.Key) && !e.IsRepeat)
        {
            _soundEnabled = !_soundEnabled;
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (IsMovementKey(e.Key) || Matches(InputAction.Attack, e.Key))
        {
            _pressedKeys.Remove(e.Key);
            e.Handled = true;
            return;
        }

        base.OnKeyUp(e);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        if (_paused || !_windowActive) return;
        Focus();
        Keyboard.Focus(this);
        if (e.ChangedButton == MouseButton.Left && ActualWidth > 0 && ActualHeight > 0)
        {
            _mouseHeld = CaptureMouse();
            _mouseTarget = e.GetPosition(this);
            FireAtMouse();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_mouseHeld) _mouseTarget = e.GetPosition(this);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            _mouseHeld = false;
            ReleaseMouseCapture();
        }
        base.OnMouseUp(e);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        _mouseHeld = false;
        base.OnLostMouseCapture(e);
    }

    private void FireAtMouse()
    {
        var camera = _world.CameraOrigin(ActualWidth / Zoom, ActualHeight / Zoom);
        var shoulderX = _world.Character switch
        {
            CharacterClass.Swordsman => 0, CharacterClass.Wizard => 14, _ => GameWorld.BowShoulderX
        };
        var shoulderY = _world.Character == CharacterClass.Swordsman ? 0 : GameWorld.BowShoulderY;
        if (_world.Fire(_mouseTarget.X / Zoom + camera.X - (_world.PlayerX + GameWorld.BowScale * shoulderX),
            _mouseTarget.Y / Zoom + camera.Y - (_world.PlayerY + GameWorld.BowScale * shoulderY)))
            PlayAttackSound();
    }

    private void PlayAttackSound() => PlaySound(_world.Character switch
    {
        CharacterClass.Swordsman => GameSound.Sword,
        CharacterClass.Wizard => GameSound.Spell,
        _ => GameSound.Bow
    });

    private void ClearInput()
    {
        _simulationClock.Reset();
        _pressedKeys.Clear();
        _mouseHeld = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        ClearInput();
        base.OnLostKeyboardFocus(e);
    }

    private void GameField_Loaded(object sender, RoutedEventArgs e)
    {
        Focus();
        Keyboard.Focus(this);
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        if (!_paused && _windowActive)
        {
            StartFrames();
        }
    }

    private void GameField_Unloaded(object sender, RoutedEventArgs e)
    {
        StopFrames();
        ClearInput();
    }

    public int Level => _world.Level;
    internal GameProgress Progress => _world.Progress;
    internal bool IsPaused => _paused;
    internal bool HasWon => _world.HasWon;
    internal bool HasFlag => _world.HasFlag;
    internal bool BossAlive => _surface.LivingBoss is not null;

    internal void SetProgress(GameProgress progress)
    {
        _surface.Progress = progress;
        foreach (var site in _caveSites.Values) site.World.Progress = progress;
    }

    internal RoundState? CaptureRound()
    {
        if (_surface.HasWon) return null;
        if (!_world.IsCave && !_world.IsShop && !_world.IsCastle) _exploration.Reveal(_world.PlayerX, _world.PlayerY);
        if (_world.IsCastle) _surface.RecordCastleBoss(_world);
        var state = _surface.CaptureRound((_world.IsCave || _world.IsCastle || _shopParent is not null
            ? _surfaceExploration : _exploration).Snapshot());
        if (_world.IsCastle) _world.CopyCastlePlayerToRound(state);
        return state;
    }

    internal async Task ResumeRoundAsync(RoundState state)
    {
        Pause();
        var progress = _surface.Progress;
        var world = await Task.Run(() => new GameWorld(state, progress));
        SetSurface(world);
        ResetRound();
        _exploration = new ExplorationMap(state.Explored);
        _minimapTerrain = null;
        InvalidateVisual();
    }

    public async Task StartNewRoundAsync(bool restart = false)
    {
        Pause();
        var old = _surface;
        var world = await Task.Run(() => new GameWorld(old.FlagStartX, old.FlagStartY,
            restart ? 1 : old.Level + 1, old.Progress));
        SetSurface(world);
        ResetRound();
    }

    public async Task StartAtLevelAsync(int level)
    {
        Pause();
        var progress = _surface.Progress;
        var world = await Task.Run(() => new GameWorld(Random.Shared, level: level, progress: progress));
        SetSurface(world);
        ResetRound();
    }

    private void SetSurface(GameWorld world)
    {
        _surface = _world = world;
        _caveSites.Clear();
        _surfaceExploration = new ExplorationMap();
        _inCave = -1;
        _shopParent = null;
        _castleWorld = null;
    }

    public void SetWindowActive(bool active)
    {
        _windowActive = active;
        ClearInput();
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        if (active && !_paused && IsLoaded)
        {
            StartFrames();
            Focus();
            Keyboard.Focus(this);
        }
        else
        {
            StopFrames();
        }
    }

    public void Pause()
    {
        _paused = true;
        StopFrames();
        ClearInput();
    }

    private void ResetRound()
    {
        _paused = false;
        _exploration = new ExplorationMap();
        _minimapTerrain = null;
        _alertTimer = 0;
        _shockwaveTimer = 0;
        _autosaveElapsed = 0;
        _progressDirty = false;
        _damageEffects.Clear();
        BindWorld(_world);
        ClearInput();
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        InvalidateVisual();
        if (IsLoaded && _windowActive)
        {
            StartFrames();
            Focus();
            Keyboard.Focus(this);
        }
    }

    private void StartFrames()
    {
        if (_rendering) return;
        _rendering = true;
        _lastRenderingTime = null;
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += OnFrameRendering;
    }

    private void StopFrames()
    {
        if (!_rendering) return;
        CompositionTarget.Rendering -= OnFrameRendering;
        _rendering = false;
        _lastRenderingTime = null;
    }

    private void OnFrameRendering(object? sender, EventArgs e)
    {
        var renderingTime = ((RenderingEventArgs)e).RenderingTime;
        if (_lastRenderingTime == renderingTime) return;
        _lastRenderingTime = renderingTime;
        AdvanceFrame();
    }

    private void AdvanceFrame()
    {
        using var updateMeasurement = _diagnostics.Measure();
        var now = Stopwatch.GetTimestamp();
        _diagnostics.RecordFrame((now - _lastFrameTimestamp) / (double)Stopwatch.Frequency);
        var elapsedSeconds = (now - _lastFrameTimestamp) / (double)Stopwatch.Frequency;
        _lastFrameTimestamp = now;
        _diagnosticRefresh -= elapsedSeconds;
        if (_diagnostics.Enabled && _diagnosticRefresh <= 0)
        {
            _diagnosticRefresh = 0.5;
            _diagnosticText = _diagnostics.Summary() +
                $"\nCatch-up time dropped: {_simulationClock.DroppedSeconds:0.000}s";
        }
        var steps = _simulationClock.Advance(elapsedSeconds);
        for (var i = 0; i < steps && !_paused && _windowActive; i++)
            AdvanceSimulation(SimulationClock.Step);
        InvalidateVisual();
    }

    private void AdvanceSimulation(double elapsedSeconds)
    {
        _alertTimer = Math.Max(0, _alertTimer - elapsedSeconds);
        _armorNoticeTime = Math.Max(0, _armorNoticeTime - elapsedSeconds);
        _shockwaveTimer = Math.Max(0, _shockwaveTimer - elapsedSeconds);
        for (var i = _damageEffects.Count - 1; i >= 0; i--)
        {
            _damageEffects[i].Remaining -= elapsedSeconds;
            if (_damageEffects[i].Remaining <= 0) _damageEffects.RemoveAt(i);
        }
        if (_mouseHeld) FireAtMouse();
        else if (Held(InputAction.Attack) && _world.Fire(_world.FacingX, _world.FacingY))
            PlayAttackSound();

        double horizontal = (Held(InputAction.MoveRight) ? 1 : 0) - (Held(InputAction.MoveLeft) ? 1 : 0);
        double vertical = (Held(InputAction.MoveDown) ? 1 : 0) - (Held(InputAction.MoveUp) ? 1 : 0);

        var hadFlag = _world.HasFlag;
        var guardCount = _world.IsCastle ? _world.CastleGuardsRemaining : 0;
        var pickupCount = _world.PowerUps.Count;
        var treasureCount = _world.Treasure.Count;
        _world.Move(horizontal, vertical, elapsedSeconds);
        if (_world.PowerUps.Count < pickupCount || _world.Treasure.Count < treasureCount)
        {
            PlaySound(GameSound.Pickup);
        }
        _world.UpdateEnemies(elapsedSeconds, ActualWidth / Zoom, ActualHeight / Zoom);
        if (_progressDirty)
        {
            _progressDirty = false;
            ProgressChanged?.Invoke(this, EventArgs.Empty);
        }
        if (!hadFlag && _world.HasFlag)
        {
            FlagCollected?.Invoke(this, EventArgs.Empty);
        }

        else if (hadFlag && !_world.HasFlag)
        {
            FlagLost?.Invoke(this, EventArgs.Empty);
        }

        if (_world.HasWon)
        {
            Pause();
            RoundWon?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            CheckCaveTransition();
            if (_world.IsCastle && guardCount != _world.CastleGuardsRemaining)
                LocationChanged?.Invoke(this, EventArgs.Empty);
            _autosaveElapsed += elapsedSeconds;
            if (_autosaveElapsed >= 10)
            {
                _autosaveElapsed = 0;
                AutosaveRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private void BindWorld(GameWorld world)
    {
        world.BossWarning += () => PlaySound(GameSound.Bat);
        world.ArmorNotice += message =>
        {
            _armorNotice = message;
            _armorNoticeTime = 5;
        };
        world.EnemySpotted += () =>
        {
            if (_alertTimer <= 0)
            {
                _alertTimer = 2;
                PlaySound(GameSound.Bat);
            }
        };
        world.ShieldTriggered += () =>
        {
            _shockwaveCenter = new Point(world.PlayerX, world.PlayerY);
            _shockwaveTimer = ShockwaveDuration;
        };
        world.EnemyHit += (x, y, damage, defeated) =>
        {
            if (world.IsCastle) _surface.RecordCastleBoss(world);
            _damageEffects.Add(new DamageEffect(x, y, damage, defeated));
            if (defeated && world.Enemies.Any(e => e.Kind == BatKind.Boss && e.X == x && e.Y == y &&
                e.DamageTaken >= e.MaxHealth && e.DamageTaken - damage < e.MaxHealth))
                BossDefeated?.Invoke(this, EventArgs.Empty);
        };
        world.ProgressChanged += () => _progressDirty = true;
    }

    private void PlaySound(GameSound sound)
    {
        if (_soundEnabled)
        {
            GameSounds.Play(sound);
        }
    }

    private static void DrawArrow(DrawingContext drawingContext, Arrow arrow)
    {
        if (arrow.Spell)
        {
            DrawSpell(drawingContext, arrow);
            return;
        }
        var tail = new Point(arrow.X - arrow.Dx * 28, arrow.Y - arrow.Dy * 28);
        var head = new Point(arrow.X, arrow.Y);
        drawingContext.DrawLine(arrow.Frost ? FrostArrowPen : ArrowShaftPen, tail, head);
        var side = new Vector(-arrow.Dy, arrow.Dx) * 4;
        var back = new Vector(arrow.Dx, arrow.Dy) * 8;
        drawingContext.DrawGeometry(arrow.Frost ? FrostPowerBrush : ArrowHeadBrush, null,
            CreatePolygon(new Point(head.X + arrow.Dx * 4, head.Y + arrow.Dy * 4),
                head - back + side, head - back - side));
    }

    private static void DrawEnemyProjectile(DrawingContext dc, EnemyProjectile projectile)
    {
        if (projectile.Web || projectile.Phase || projectile.Shock)
        {
            DrawSpecialProjectile(dc, projectile);
            return;
        }

        var head = new Point(projectile.X, projectile.Y - 40);
        var tail = new Point(projectile.X - projectile.Dx * 24, projectile.Y - 40 - projectile.Dy * 24);
        dc.DrawLine(EnemyProjectilePen, tail, head);
        dc.DrawEllipse(projectile.BossBlast ? BossBlastGlowBrush : EnemyProjectileGlowBrush, null, head, 14, 14);
        dc.DrawEllipse(projectile.BossBlast ? BossBlastBrush : EnemyProjectileBrush, null, head,
            GameWorld.EnemyProjectileRadius, GameWorld.EnemyProjectileRadius);
    }

    private void DrawPowerUp(DrawingContext dc, PowerUp powerUp)
    {
        var kind = powerUp.Kind;
        var center = new Point(powerUp.X, powerUp.Y - 12);
        var radius = GameWorld.PowerUpRadius;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(powerUp.X, powerUp.Y), radius, radius * GameWorld.DepthScale);
        var (color, glow) = kind switch
        {
            PowerUpKind.MoveSpeed => (MovePowerBrush, MoveGlowBrush),
            PowerUpKind.ShotSpeed => (ShotPowerBrush, ShotGlowBrush),
            PowerUpKind.Burst => (BurstPowerBrush, BurstGlowBrush),
            PowerUpKind.Shield => (ShieldPowerBrush, ShieldGlowBrush),
            PowerUpKind.Frost => (FrostPowerBrush, FrostGlowBrush),
            _ => throw new InvalidOperationException($"Unknown power-up kind: {kind}.")
        };
        dc.DrawEllipse(glow, null, center, radius + 6, radius + 6);
        dc.DrawEllipse(color, PowerUpRimPen, center, radius, radius);
        dc.DrawEllipse(OrbShadeBrush, null, new Point(center.X, center.Y + radius * 0.3), radius * 0.82, radius * 0.55);
        dc.DrawEllipse(OrbSheenBrush, null, new Point(center.X - radius * 0.3, center.Y - radius * 0.55),
            radius * 0.38, radius * 0.14);
        if (DrawClassPowerGlyph(dc, center, kind, _world.Character)) return;
        if (kind == PowerUpKind.MoveSpeed)
        {
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 5, center.Y - 5), new Point(center.X + 1, center.Y));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 1, center.Y), new Point(center.X - 5, center.Y + 5));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 2, center.Y - 5), new Point(center.X + 8, center.Y));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 8, center.Y), new Point(center.X + 2, center.Y + 5));
        }
        else if (kind == PowerUpKind.ShotSpeed)
        {
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 7, center.Y), new Point(center.X + 7, center.Y));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 2, center.Y - 5), new Point(center.X + 7, center.Y));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 2, center.Y + 5), new Point(center.X + 7, center.Y));
        }
        else if (kind == PowerUpKind.Shield)
        {
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 6, center.Y - 6), new Point(center.X + 6, center.Y - 6));
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 6, center.Y - 6), new Point(center.X - 5, center.Y + 2));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 6, center.Y - 6), new Point(center.X + 5, center.Y + 2));
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 5, center.Y + 2), new Point(center.X, center.Y + 7));
            dc.DrawLine(PowerUpIconPen, new Point(center.X + 5, center.Y + 2), new Point(center.X, center.Y + 7));
        }
        else
        {
            var lines = kind == PowerUpKind.Frost ? 3 : 4;
            for (var i = 0; i < lines; i++)
            {
                var angle = Math.PI / lines * i;
                var dx = Math.Cos(angle) * 8;
                var dy = Math.Sin(angle) * 8;
                dc.DrawLine(PowerUpIconPen, new Point(center.X - dx, center.Y - dy), new Point(center.X + dx, center.Y + dy));
            }
        }
    }

    private void DrawGoldStatus(DrawingContext dc)
    {
        var text = new FormattedText($"{_world.Character.ToString().ToUpperInvariant()}  /  GOLD  {_world.Progress.Gold}", System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, HudTypeface, 13, Brushes.White,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawRoundedRectangle(MarkerBackgroundBrush, null, new Rect(12, 12, text.Width + 38, 26), 6, 6);
        dc.DrawEllipse(GoldBrush, PowerUpRimPen, new Point(26, 25), 7, 7);
        dc.DrawText(text, new Point(40, 16));
    }

    private void DrawBoostStatus(DrawingContext dc)
    {
        var y = 46.0;
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (_world.MoveBoostTimer > 0)
            DrawStatus(GameWorld.PowerUpName(_world.Character, PowerUpKind.MoveSpeed), $"{_world.MoveBoostTimer:0.0}s", MovePowerBrush);
        if (_world.ShotBoostTimer > 0)
            DrawStatus(GameWorld.PowerUpName(_world.Character, PowerUpKind.ShotSpeed), $"{_world.ShotBoostTimer:0.0}s", ShotPowerBrush);
        if (_world.BurstReady)
            DrawStatus(GameWorld.PowerUpName(_world.Character, PowerUpKind.Burst), "ready", BurstPowerBrush);
        if (_world.ShieldReady)
            DrawStatus(GameWorld.PowerUpName(_world.Character, PowerUpKind.Shield), $"{_world.ShieldCharges} ready", ShieldPowerBrush);
        if (_world.FrostBoostTimer > 0)
            DrawStatus(GameWorld.PowerUpName(_world.Character, PowerUpKind.Frost), $"{_world.FrostBoostTimer:0.0}s", FrostPowerBrush);
        if (_world.Progress.SkillUnlocked)
            DrawStatus($"Q: {GameWorld.SkillName(_world.Character).ToUpperInvariant()}",
                _world.Progress.SkillCooldown > 0 ? $"{_world.Progress.SkillCooldown:0.0}s" : "ready", SpellGlowBrush);
        if (!_soundEnabled)
            DrawStatus("SOUND", "off", StunnedWingBrush);

        void DrawStatus(string label, string value, Brush brush)
        {
            var text = new FormattedText($"{label}  {value}", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, HudTypeface, 13, Brushes.White, pixelsPerDip);
            dc.DrawRoundedRectangle(MarkerBackgroundBrush, null, new Rect(12, y, text.Width + 38, 26), 6, 6);
            dc.DrawEllipse(brush, PowerUpRimPen, new Point(26, y + 13), 7, 7);
            dc.DrawText(text, new Point(40, y + 4));
            y += 32;
        }
    }

    private void DrawBossStatus(DrawingContext dc, double width)
    {
        if (!_world.IsCastle && _world.Level % 5 != 0)
        {
            return;
        }

        Enemy? boss = null;
        foreach (var enemy in _world.Enemies)
        {
            if (enemy.Kind == BatKind.Boss)
            {
                boss = enemy;
                break;
            }
        }
        if (boss is null)
        {
            return;
        }

        var remaining = Math.Max(0, boss.MaxHealth - boss.DamageTaken);
        var label = boss.Defeated ? "BOSS DEFEATED" :
            boss.SpecialCharge > 0 ? $"PHASE {boss.Phase}: BOSS CHARGING!" :
            $"BOSS PHASE {boss.Phase}  {remaining} / {boss.MaxHealth}";
        var text = new FormattedText(label, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 14, GoldBrush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        const double barWidth = 250;
        var left = (width - barWidth) / 2;
        dc.DrawRoundedRectangle(MarkerBackgroundBrush, MarkerBorderPen,
            new Rect(left - 12, 12, barWidth + 24, 44), 6, 6);
        dc.DrawText(text, new Point((width - text.Width) / 2, 15));
        dc.DrawRectangle(HealthBrush, null,
            new Rect(left, 39, barWidth * remaining / boss.MaxHealth, 7));
    }

    private static void DrawTreasure(DrawingContext dc, Treasure treasure)
    {
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(treasure.X, treasure.Y), 15, 7);
        if (treasure.IsChest)
        {
            DrawDetailedChest(dc, treasure.X, treasure.Y);
        }
        else
        {
            dc.DrawEllipse(GoldBrush, PlayerOutlinePen, new Point(treasure.X, treasure.Y - 12), 8, 10);
            dc.DrawEllipse(null, CoinRimPen, new Point(treasure.X, treasure.Y - 12), 5, 7);
            dc.DrawLine(CoinRimPen, new Point(treasure.X, treasure.Y - 17), new Point(treasure.X, treasure.Y - 7));
            dc.DrawEllipse(CoinHighlightBrush, null, new Point(treasure.X - 3, treasure.Y - 17), 1.6, 2.2);
        }
    }

    private static readonly Brush[] LandmarkBrushes =
    [
        CreateBrush(150, 150, 165), CreateBrush(60, 130, 200, 200), CreateBrush(120, 110, 95),
        CreateBrush(240, 140, 40), CreateBrush(150, 90, 210), CreateBrush(40, 130, 60)
    ];
    private static void DrawLandmark(DrawingContext dc, Landmark landmark, TreeSeason season, double time, int leafBudget)
    {
        if (landmark.Kind == LandmarkKind.Campfire)
        {
            DrawCampfire(dc, landmark.X, landmark.Y);
            return;
        }
        var key = (landmark, landmark.Kind == LandmarkKind.Grove ? season : TreeSeason.Spring);
        if (!LandmarkCache.TryGetValue(key, out var drawing))
        {
            if (LandmarkCache.Count >= 512) LandmarkCache.Clear();
            var group = new DrawingGroup();
            using (var context = group.Open()) RenderLandmark(context, landmark, season);
            group.Freeze();
            LandmarkCache[key] = drawing = group;
        }
        dc.DrawDrawing(drawing);
        if (landmark.Kind == LandmarkKind.Grove)
            for (var i = 0; i < 5; i++)
                DrawFallingLeaves(dc, GroveTree(landmark, i), season, time, leafBudget);
    }

    private void DrawMinimap(DrawingContext dc, double width, double height)
    {
        var size = _mapExpanded ? Math.Max(160, Math.Min(500, Math.Min(width - 24, height - 24))) : 160;
        var scale = size / GameWorld.FieldSize;
        if (_exploration.Reveal(_world.PlayerX, _world.PlayerY))
        {
            _minimapTerrain = null;
        }

        if (_minimapTerrain is null)
        {
            var revealed = new StreamGeometry();
            using (var context = revealed.Open())
            {
                var cellSize = size / ExplorationMap.Size;
                for (var y = 0; y < ExplorationMap.Size; y++)
                {
                    for (var x = 0; x < ExplorationMap.Size; x++)
                    {
                        if (!_exploration.IsExplored(x, y))
                        {
                            continue;
                        }

                        var left = x * cellSize;
                        var top = y * cellSize;
                        context.BeginFigure(new Point(left, top), true, true);
                        context.LineTo(new Point(left + cellSize, top), true, false);
                        context.LineTo(new Point(left + cellSize, top + cellSize), true, false);
                        context.LineTo(new Point(left, top + cellSize), true, false);
                    }
                }
            }
            revealed.Freeze();
            var terrain = new DrawingGroup();
            using (var map = terrain.Open())
            {
                map.DrawRectangle(MinimapFogBrush, null, new Rect(0, 0, size, size));
                map.PushClip(revealed);
                map.DrawRectangle(CurrentFieldBrush, null, new Rect(0, 0, size, size));
                foreach (var wall in _world.Walls)
                {
                    map.DrawRectangle(WallTopBrush, null, new Rect(wall.Left * scale, wall.Top * scale,
                        Math.Max(1, (wall.Right - wall.Left) * scale), Math.Max(1, (wall.Bottom - wall.Top) * scale)));
                }
                foreach (var rock in _world.Rocks)
                {
                    map.DrawEllipse(rock.Kind is RockKind.Rock or RockKind.Stalagmite or RockKind.Crystal ? RockLightBrush : BushBrush, null,
                        new Point(rock.X * scale, rock.Y / GameWorld.DepthScale * scale),
                        Math.Max(0.7, rock.Radius * scale), Math.Max(0.7, rock.Radius * scale));
                }
                map.Pop();
            }
            terrain.Freeze();
            _minimapTerrain = terrain;
        }

        dc.PushTransform(new TranslateTransform(Math.Max(0, width - size - 12), 12));
        dc.DrawDrawing(_minimapTerrain);
        dc.DrawRectangle(null, MarkerBorderPen, new Rect(0, 0, size, size));
        foreach (var landmark in _world.Landmarks)
        {
            if (_exploration.IsExploredAt(landmark.X, landmark.Y))
                dc.DrawRectangle(LandmarkBrushes[(int)landmark.Kind], null,
                    new Rect(landmark.X * scale - 2, landmark.Y / GameWorld.DepthScale * scale - 2, 4, 4));
        }
        foreach (var cave in _world.Caves)
        {
            if (_exploration.IsExploredAt(cave.X, cave.Y))
                dc.DrawEllipse(CaveMouthBrush, MarkerBorderPen,
                    new Point(cave.X * scale, cave.Y / GameWorld.DepthScale * scale), 3.5, 3.5);
        }
        if (_world.Castle is { } castle)
            dc.DrawRectangle(CastleMarkerBrush, MarkerBorderPen,
                new Rect(castle.X * scale - 4, castle.Y / GameWorld.DepthScale * scale - 4, 8, 8));
        if (_showBreadcrumbs && _world.HasFlag)
            foreach (var crumb in _world.Breadcrumbs)
                dc.DrawEllipse(BaseMarkerArrowBrush, null, new Point(crumb.X * scale, crumb.Y / GameWorld.DepthScale * scale), 1.5, 1.5);
        dc.DrawEllipse(BaseMarkerArrowBrush, null,
            new Point(GameWorld.BaseX * scale, GameWorld.BaseY / GameWorld.DepthScale * scale), 3, 3);
        if (_world.ShopTarget is { } shop)
        {
            var center = new Point(shop.X * scale, shop.Y / GameWorld.DepthScale * scale);
            dc.DrawGeometry(ShopMarkerBrush, MarkerBorderPen, CreatePolygon(new Point(center.X, center.Y - 3.5),
                new Point(center.X + 3, center.Y), new Point(center.X, center.Y + 3.5), new Point(center.X - 3, center.Y)));
        }
        if (!_world.HasFlag && _world.FlagPresent)
        {
            dc.DrawEllipse(PrincessMarkerBrush, null,
                new Point(_world.FlagX * scale, _world.FlagY / GameWorld.DepthScale * scale), 3, 3);
        }
        if (_world.LivingBoss is { } boss)
        {
            dc.DrawEllipse(EnemyProjectileBrush, null,
                new Point(boss.X * scale, boss.Y / GameWorld.DepthScale * scale), 4, 4);
        }
        foreach (var encounter in _world.Encounters)
            if (!encounter.Complete)
                dc.DrawEllipse(Brushes.Cyan, null,
                    new Point(encounter.X * scale, encounter.Y / GameWorld.DepthScale * scale), 2.5, 2.5);
        dc.DrawEllipse(Brushes.White, null,
            new Point(_world.PlayerX * scale, _world.PlayerY / GameWorld.DepthScale * scale), 2.5, 2.5);
        dc.Pop();
    }

    private void DrawAlert(DrawingContext dc, double width)
    {
        if (_alertTimer <= 0)
        {
            return;
        }

        var text = new FormattedText("BATS HAVE SPOTTED YOU!", System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 16, Brushes.White,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var left = (width - text.Width - 24) / 2;
        var top = _world.Level % 5 == 0 ? 62 : 12;
        dc.DrawRoundedRectangle(MarkerBackgroundBrush, MarkerBorderPen, new Rect(left, top, text.Width + 24, 30), 6, 6);
        dc.DrawText(text, new Point(left + 12, top + 4));
    }

    private static Point Lerp(Point a, Point b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    private static void DrawHero(DrawingContext dc, Point feet, double scale, GameWorld world)
    {
        if (world.Character != CharacterClass.Archer)
        {
            DrawClassHero(dc, feet, scale, world);
            return;
        }
        var phase = world.WalkPhase;
        var swing = world.Moving ? Math.Sin(phase) : 0;
        var bob = world.Moving ? -Math.Abs(Math.Cos(phase)) * 1.8 : 0;
        var strideX = world.FacingX * 6;
        var strideY = world.FacingY * 3;

        // Aim pose weight: full while drawing and shortly after release, then eases back to the carry pose.
        var age = world.ShotAge;
        var holdUntil = world.DrawTime + 0.2;
        var weight = age < holdUntil ? 1 : Math.Clamp(1 - (age - holdUntil) / 0.25, 0, 1);
        var draw = age < world.DrawTime ? age / world.DrawTime : 0;
        var aim = new Vector(world.AimX, world.AimY);
        var carry = new Vector(-0.95, 0.3);
        var dir = carry + (aim - carry) * weight;
        dir.Normalize();
        var perp = new Vector(-dir.Y, dir.X);

        dc.PushTransform(new TranslateTransform(feet.X, feet.Y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), 17, 6);
        dc.DrawEllipse(null, PlayerRingPen, new Point(0, -1), 12, 4);
        if (world.ShieldReady)
        {
            dc.DrawEllipse(null, ShieldPen, new Point(0, -31), 23, 38);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            var leg = side * swing;
            var lift = Math.Max(0, leg) * 5;
            var hip = new Point(side * 4, -18 + bob);
            var foot = new Point(side * 6 + strideX * leg, -3 + strideY * leg - lift);
            var knee = new Point((hip.X + foot.X) / 2 + side * 1.5, (hip.Y + foot.Y) / 2 - Math.Max(0, leg) * 2);
            dc.DrawLine(LegPen, hip, knee);
            dc.DrawLine(LegPen, knee, foot);
            dc.DrawLine(BootPen, foot, new Point(foot.X + side * 3, foot.Y + 1.5));
            DrawHeroBoot(dc, foot, side, false, world.Progress);
        }

        dc.PushTransform(new TranslateTransform(0, bob));
        dc.DrawGeometry(ArcherHoodBrush, HeroContourPen, ArcherCloak);
        // Quiver on the back.
        dc.DrawRoundedRectangle(HeroLeatherBrush, HeroContourPen, new Rect(4, -47, 6, 20), 2, 2);
        for (var i = 0; i < 6; i++)
            dc.DrawLine(HeroSeamPen, new Point(8, -44 + i * 2.5), new Point(9, -43 + i * 2.5));
        dc.DrawLine(ArrowShaftPen, new Point(6, -47), new Point(6, -52));
        dc.DrawLine(ArrowShaftPen, new Point(8.5, -47), new Point(9.5, -51));
        dc.DrawGeometry(ArcherClothBrush, HeroContourPen, ArcherTunic);
        dc.DrawGeometry(ClothShadeBrush, null, ArcherTunicShade);
        dc.DrawLine(CreatureHighlightPen, new Point(-6, -34), new Point(-8, -19));
        dc.DrawLine(CreatureFinePen, new Point(5, -31), new Point(7, -21));
        dc.DrawLine(CreatureHighlightPen, new Point(-8, -17), new Point(-1, -20));
        dc.DrawLine(ShirtPen, new Point(-3, -40), new Point(0, -36));
        dc.DrawLine(ShirtPen, new Point(3, -40), new Point(0, -36));
        DrawArmorChest(dc, world.Progress);
        dc.DrawLine(BeltPen, new Point(-9, -42), new Point(8, -25));
        dc.DrawLine(HeroSeamPen, new Point(-8, -42), new Point(9, -25));
        dc.DrawLine(BeltPen, new Point(-9, -23), new Point(9, -23));
        dc.DrawRectangle(BuckleBrush, null, new Rect(-1.5, -24.5, 3, 3));
        dc.DrawRoundedRectangle(HeroLeatherBrush, LeatherEdgePen, new Rect(5, -24, 5, 7), 1, 1);
        dc.DrawLine(HeroSeamPen, new Point(5.5, -21), new Point(9.5, -21));
        for (var i = 0; i < 4; i++)
        {
            dc.DrawLine(HeroSeamPen, new Point(-2, -37 + i * 2), new Point(2, -35 + i * 2));
            dc.DrawLine(HeroFoldPen, new Point(2, -37 + i * 2), new Point(-2, -35 + i * 2));
        }
        dc.PushTransform(new ScaleTransform(0.88, 0.9, 0, -52));
        dc.DrawEllipse(ArcherHoodBrush, HeroContourPen, new Point(0, -52), 9, 10);
        dc.DrawEllipse(CharacterSkinBrush, null, new Point(0, -51), 5.2, 6.5);
        DrawHeroFaceDetail(dc, world.FacingX);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(-2, -52), 0.8, 0.9);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(2, -52), 0.8, 0.9);
        dc.DrawLine(FaceDetailPen, new Point(0, -50.5), new Point(-0.3, -49));
        dc.DrawLine(FaceDetailPen, new Point(-1.5, -47.5), new Point(1.5, -47.5));
        dc.DrawGeometry(ArcherHoodBrush, HeroContourPen, ArcherHood);
        dc.DrawLine(HeroSeamPen, new Point(-7, -55), new Point(-4, -58));
        dc.DrawLine(HeroFoldPen, new Point(4, -58), new Point(7, -55));
        dc.DrawLine(CreatureHighlightPen, new Point(-7, -56), new Point(-3, -59));
        dc.DrawLine(CreatureFinePen, new Point(-3, -54), new Point(-1, -54));
        dc.DrawLine(CreatureFinePen, new Point(1, -54), new Point(3, -54));
        DrawArmorHelmet(dc, world.Progress);
        dc.Pop();

        // Bow arm (left) and draw arm (right).
        var bowShoulder = new Point(-8, -37);
        var drawShoulder = new Point(8, -37);
        var carryCenter = new Point(-17, -23);
        var aimCenter = new Point(bowShoulder.X + dir.X * 12, bowShoulder.Y + dir.Y * 12);
        var center = Lerp(carryCenter, aimCenter, weight);
        var grip = new Point(center.X + dir.X * 7, center.Y + dir.Y * 7);
        var stringPull = 12 * draw;
        var stringPoint = new Point(center.X - dir.X * stringPull, center.Y - dir.Y * stringPull);
        var drawHand = Lerp(new Point(14, -21), stringPoint, weight);

        var tipA = new Point(center.X + perp.X * 20, center.Y + perp.Y * 20);
        var tipB = new Point(center.X - perp.X * 20, center.Y - perp.Y * 20);
        var limb = new PathGeometry();
        var figure = new PathFigure { StartPoint = tipA, IsClosed = false };
        figure.Segments.Add(new QuadraticBezierSegment(
            new Point(center.X + dir.X * 14, center.Y + dir.Y * 14), tipB, true));
        limb.Figures.Add(figure);

        dc.DrawLine(SleevePen, drawShoulder, Lerp(drawShoulder, drawHand, 0.5));
        dc.DrawLine(ArmPen, Lerp(drawShoulder, drawHand, 0.5), drawHand);
        dc.DrawGeometry(null, BowPen, limb);
        dc.DrawGeometry(null, HeroSeamPen, limb);
        dc.DrawLine(BowStringPen, tipA, age < world.DrawTime ? stringPoint : center);
        dc.DrawLine(BowStringPen, age < world.DrawTime ? stringPoint : center, tipB);
        if (age < world.DrawTime)
        {
            var nockTip = new Point(grip.X + dir.X * 6, grip.Y + dir.Y * 6);
            var nockTail = stringPoint;
            dc.DrawLine(ArrowShaftPen, nockTail, nockTip);
        }

        dc.DrawLine(SleevePen, bowShoulder, Lerp(bowShoulder, grip, 0.5));
        dc.DrawLine(ArmPen, Lerp(bowShoulder, grip, 0.5), grip);
        var bracer = Lerp(Lerp(bowShoulder, grip, 0.5), grip, 0.45);
        dc.DrawEllipse(HeroLeatherBrush, LeatherEdgePen, bracer, 3, 3.5);
        dc.DrawLine(HeroSeamPen, new Point(bracer.X - 2, bracer.Y), new Point(bracer.X + 2, bracer.Y));
        dc.DrawEllipse(SkinBrush, null, grip, 2.8, 2.8);
        dc.DrawEllipse(SkinBrush, null, drawHand, 2.8, 2.8);
        DrawArmorGlove(dc, world.Progress, grip);
        DrawArmorGlove(dc, world.Progress, drawHand);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawBat(DrawingContext dc, Enemy enemy, double scale, double animationTime)
    {
        var stunned = enemy.StunTimer > 0;
        var flapAngle = stunned ? 0 : 26 * Math.Sin(animationTime * 8 + enemy.X);
        dc.PushTransform(new TranslateTransform(enemy.X, enemy.Y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), 13, 5);
        for (var side = -1; side <= 1; side += 2)
        {
            dc.PushTransform(new ScaleTransform(side, 1));
            dc.PushTransform(new RotateTransform(flapAngle, 3, -37));
            dc.DrawDrawing(BatWingDrawing(enemy.Kind, stunned));
            dc.Pop();
            dc.Pop();
        }
        dc.DrawDrawing(BatBodyDrawing(enemy.Kind, stunned));
        dc.Pop();
        dc.Pop();
    }

    private static readonly Dictionary<Wall, Drawing> WallCache = [];

    private static readonly Pen[] BladePens =
    [
        CreatePen(CreateBrush(28, 84, 44, 150), 1.2), CreatePen(CreateBrush(52, 116, 56, 150), 1.2),
        CreatePen(CreateBrush(86, 148, 70, 140), 1.2), CreatePen(CreateBrush(120, 168, 82, 120), 1.2)
    ];
    private static readonly Pen TallBladePen = CreatePen(CreateBrush(70, 138, 62, 210), 1.5);
    private static readonly Pen TallBladeDarkPen = CreatePen(CreateBrush(34, 94, 48, 220), 1.5);
    private static readonly Pen StemPen = CreatePen(CreateBrush(60, 120, 54, 230), 1.1);
    private static readonly Brush[] DirtBrushes =
    [
        CreateBrush(104, 84, 56, 120), CreateBrush(128, 104, 70, 110), CreateBrush(86, 68, 46, 120)
    ];
    private static readonly Brush[] PebbleBrushes =
    [
        CreateBrush(128, 128, 124), CreateBrush(104, 102, 98), CreateBrush(156, 148, 134), CreateBrush(86, 88, 90)
    ];
    private static readonly Brush[] FlowerBrushes =
    [
        CreateBrush(246, 240, 224), CreateBrush(244, 208, 82), CreateBrush(176, 120, 214), CreateBrush(232, 120, 140)
    ];
    private static readonly Brush DarkMottleBrush = CreateBrush(12, 40, 24, 14);
    private static readonly Brush LightMottleBrush = CreateBrush(170, 210, 110, 10);
    private static readonly Brush[] RegionTints =
    [
        CreateTint(40, 120, 50, 60), CreateTint(20, 70, 40, 70), CreateTint(176, 168, 80, 55),
        CreateTint(150, 120, 70, 48), CreateTint(70, 150, 120, 40), CreateTint(10, 30, 30, 64)
    ];

    private static Brush CreateTint(byte r, byte g, byte b, byte a)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(a, r, g, b), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(a / 2), r, g, b), 0.55));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, r, g, b), 1));
        brush.Freeze();
        return brush;
    }
    private static readonly Brush SoilSpeckBrush = CreateBrush(92, 70, 44, 120);
    private static readonly Brush PebbleLightBrush = CreateBrush(214, 210, 196, 200);
    private static readonly Brush[] GroundTiles = [CreateGroundTile(480, 11, 1), CreateGroundTile(773, 29, 0.45), CreateGroundTile(1213, 47, 0.3)];
    private static readonly Dictionary<(int Level, int X, int Y), Drawing> GroundPatchCache = [];
    private const int GroundPatchCell = 520;

    private static Brush CreateGroundTile(double size, uint seedValue, double density)
    {
        var seed = seedValue * 2654435761;
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            const double margin = 14;
            double Pos() => margin + Next() * (size - 2 * margin);
            for (var i = 0; i < 16 * density + 4; i++)
            {
                var rx = 30 + Next() * 40;
                var ry = 20 + Next() * 26;
                dc.DrawEllipse(i % 2 == 0 ? DarkMottleBrush : LightMottleBrush, null,
                    new Point(rx + Next() * (size - 2 * rx), ry + Next() * (size - 2 * ry)), rx, ry);
            }

            for (var i = 0; i < 300 * density; i++)
            {
                var x = Pos();
                var y = Pos();
                var lean = (Next() - 0.5) * 7;
                dc.DrawLine(BladePens[(int)(Next() * BladePens.Length)], new Point(x, y),
                    new Point(x + lean, y - 5 - Next() * 7));
            }

            for (var i = 0; i < 60 * density; i++)
            {
                dc.DrawEllipse(SoilSpeckBrush, null, new Point(Pos(), Pos()), 1 + Next() * 2, 0.7 + Next() * 1.2);
            }

            for (var i = 0; i < 22 * density; i++)
            {
                var x = Pos();
                var y = Pos();
                var r = 1.4 + Next() * 2.6;
                dc.DrawEllipse(PebbleBrushes[(int)(Next() * PebbleBrushes.Length)], null, new Point(x, y), r, r * 0.7);
                dc.DrawEllipse(PebbleLightBrush, null, new Point(x - r * 0.3, y - r * 0.25), r * 0.35, r * 0.2);
            }

            for (var i = 0; i < 9 * density; i++)
            {
                var x = Pos();
                var y = Pos();
                dc.DrawEllipse(FlowerBrushes[(int)(Next() * FlowerBrushes.Length)], null, new Point(x, y), 1.8, 1.4);
            }
        }

        group.Freeze();
        var brush = new DrawingBrush(group)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, size, size),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, size, size),
            ViewboxUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        return brush;
    }

    private static void DrawGroundTexture(DrawingContext dc, double left, double top, double right, double bottom, int level)
    {
        var area = new Rect(Math.Max(0, left), Math.Max(0, top),
            Math.Max(0, Math.Min(GameWorld.FieldSize, right) - Math.Max(0, left)),
            Math.Max(0, Math.Min(GameWorld.ProjectedHeight, bottom) - Math.Max(0, top)));
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        foreach (var tile in GroundTiles)
        {
            dc.DrawRectangle(tile, null, area);
        }

        var firstX = (int)(area.Left / GroundPatchCell);
        var lastX = (int)(area.Right / GroundPatchCell);
        var firstY = (int)(area.Top / GroundPatchCell);
        var lastY = (int)(area.Bottom / GroundPatchCell);
        if (GroundPatchCache.Count > 800)
        {
            foreach (var key in GroundPatchCache.Keys.Where(key => key.Level != level ||
                key.X < firstX - 1 || key.X > lastX + 1 || key.Y < firstY - 1 || key.Y > lastY + 1).ToArray())
                GroundPatchCache.Remove(key);
        }
        for (var cy = firstY; cy <= lastY; cy++)
        {
            for (var cx = firstX; cx <= lastX; cx++)
            {
                if (!GroundPatchCache.TryGetValue((level, cx, cy), out var drawing))
                {
                    var group = new DrawingGroup();
                    using (var context = group.Open())
                    {
                        RenderGroundPatch(context, cx, cy, level);
                    }

                    group.Freeze();
                    GroundPatchCache[(level, cx, cy)] = drawing = group;
                }

                dc.DrawDrawing(drawing);
            }
        }
    }

    private static void RenderGroundPatch(DrawingContext dc, int cx, int cy, int level)
    {
        var seed = unchecked((uint)(cx * 73856093) ^ (uint)(cy * 19349663) ^ (uint)(level * 83492791));
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        var x0 = cx * (double)GroundPatchCell;
        var y0 = cy * (double)GroundPatchCell;
        // Large soft tints give each region its own character (lush, dry, damp, sandy).
        for (var t = 0; t < 2; t++)
        {
            dc.DrawEllipse(RegionTints[(int)(Next() * RegionTints.Length)], null,
                new Point(x0 + Next() * GroundPatchCell, y0 + Next() * GroundPatchCell),
                120 + Next() * 260, 70 + Next() * 160);
        }

        var features = 1 + (int)(Next() * 4);
        for (var feature = 0; feature < features; feature++)
        {
        var roll = Next() * 0.85;
        var px = x0 + 40 + Next() * (GroundPatchCell - 80);
        var py = y0 + 40 + Next() * (GroundPatchCell - 80);
        if (roll < 0.24)
        {
            // Bare dirt patch with scattered gravel.
            var count = 5 + (int)(Next() * 4);
            for (var i = 0; i < count; i++)
            {
                dc.DrawEllipse(DirtBrushes[i % DirtBrushes.Length], null,
                    new Point(px + (Next() - 0.5) * 70, py + (Next() - 0.5) * 36), 28 + Next() * 40, 14 + Next() * 22);
            }

            for (var i = 0; i < 40; i++)
            {
                var gx = px + (Next() - 0.5) * 150;
                var gy = py + (Next() - 0.5) * 70;
                var r = 1.2 + Next() * 2.8;
                dc.DrawEllipse(PebbleBrushes[(int)(Next() * PebbleBrushes.Length)], null, new Point(gx, gy), r, r * 0.7);
                if (r > 2.4) dc.DrawEllipse(PebbleLightBrush, null, new Point(gx - r * 0.3, gy - r * 0.25), r * 0.35, r * 0.2);
            }

            for (var i = 0; i < 6; i++)
            {
                dc.DrawLine(StemPen, new Point(px + (Next() - 0.5) * 140, py + (Next() - 0.5) * 60),
                    new Point(px + (Next() - 0.5) * 150, py + (Next() - 0.5) * 66));
            }
        }
        else if (roll < 0.58)
        {
            // Tall grass clump with wildflowers.
            var blades = 14 + (int)(Next() * 12);
            for (var i = 0; i < blades; i++)
            {
                var bx = px + (Next() - 0.5) * 34;
                var by = py + (Next() - 0.5) * 10;
                var lean = (bx - px) * 0.5 + (Next() - 0.5) * 6;
                dc.DrawLine(i % 3 == 0 ? TallBladeDarkPen : TallBladePen, new Point(bx, by),
                    new Point(bx + lean, by - 12 - Next() * 12));
            }

            var flowers = (int)(Next() * 6);
            var color = FlowerBrushes[(int)(Next() * FlowerBrushes.Length)];
            for (var i = 0; i < flowers; i++)
            {
                var fx = px + (Next() - 0.5) * 40;
                var fy = py + (Next() - 0.5) * 8;
                dc.DrawLine(StemPen, new Point(fx, fy), new Point(fx, fy - 11 - Next() * 6));
                dc.DrawEllipse(color, null, new Point(fx, fy - 13 - Next() * 6), 2.6, 2.2);
            }
        }
        else if (roll < 0.72)
        {
            // Scattered stones.
            for (var i = 0; i < 8 + (int)(Next() * 8); i++)
            {
                var sx = px + (Next() - 0.5) * 90;
                var sy = py + (Next() - 0.5) * 44;
                var r = 2 + Next() * 5;
                dc.DrawEllipse(SoftShadowBrush, null, new Point(sx + 1, sy + r * 0.4), r * 1.1, r * 0.5);
                dc.DrawEllipse(PebbleBrushes[(int)(Next() * PebbleBrushes.Length)], null, new Point(sx, sy), r, r * 0.7);
                dc.DrawEllipse(PebbleLightBrush, null, new Point(sx - r * 0.3, sy - r * 0.25), r * 0.4, r * 0.22);
            }
        }
        }
    }
    private static readonly Brush[] BrickBrushes =
    [
        CreateBrush(150, 104, 78), CreateBrush(134, 92, 70), CreateBrush(160, 114, 86),
        CreateBrush(124, 86, 68), CreateBrush(146, 108, 84), CreateBrush(138, 98, 76)
    ];
    private static readonly Brush[] SlabBrushes =
    [
        CreateBrush(188, 138, 104), CreateBrush(176, 128, 98), CreateBrush(196, 148, 112), CreateBrush(182, 134, 106)
    ];
    private static readonly Brush MortarBrush = CreateBrush(84, 58, 44);
    private static readonly Brush WallNotchBrush = CreateBrush(52, 36, 28);
    private static readonly Brush WallStainBrush = CreateBrush(70, 50, 38, 60);
    private static readonly Brush WallHighlightBrush = CreateBrush(226, 184, 146, 150);
    private static readonly Brush DeepMossBrush = CreateBrush(60, 106, 46, 235);
    private static readonly Brush LightMossBrush = CreateBrush(122, 168, 70, 210);
    private static readonly Pen CrackPen = CreatePen(CreateBrush(46, 30, 22, 230), 1.3);
    private static readonly Pen VinePen = CreatePen(CreateBrush(44, 96, 44, 240), 1.6);
    private static readonly Pen MossDripPen = CreatePen(CreateBrush(80, 128, 54, 170), 1.8);

    private static void DrawWall(DrawingContext drawingContext, Wall wall)
    {
        if (!WallCache.TryGetValue(wall, out var drawing))
        {
            if (WallCache.Count > 4000) WallCache.Clear();
            var group = new DrawingGroup();
            using (var context = group.Open())
            {
                RenderWall(context, wall);
            }

            group.Freeze();
            WallCache[wall] = drawing = group;
        }

        drawingContext.DrawDrawing(drawing);
    }

    private static void RenderWall(DrawingContext dc, Wall wall)
    {
        const double height = 56;
        const double rowHeight = 14;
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
        var topY = top - height;
        var topDepth = bottom - top;
        dc.DrawRectangle(PlayerShadowBrush, null, new Rect(wall.Left - 8, top - 2, width + 16, topDepth + 10));
        dc.DrawRectangle(SoftShadowBrush, null, new Rect(wall.Left - 3, bottom, width + 14, 9));

        // Front face: staggered brick courses with some bricks missing or chipped.
        dc.DrawRectangle(MortarBrush, WallOutlinePen, new Rect(wall.Left, frontTop, width, height));
        for (var row = 0; row < 4; row++)
        {
            var y = frontTop + row * rowHeight;
            var x = wall.Left - (row % 2 == 0 ? 0 : 14 + Next() * 8);
            while (x < wall.Right)
            {
                var length = 30 + Next() * 16;
                var left = Math.Max(x, wall.Left);
                var right = Math.Min(x + length, wall.Right);
                if (right - left > 3)
                {
                    var rect = new Rect(left + 0.8, y + 0.8, right - left - 1.6, rowHeight - 1.6);
                    var roll = Next();
                    if (roll < 0.05)
                    {
                        dc.DrawRectangle(WallNotchBrush, null, rect);
                        dc.DrawRectangle(WallStainBrush, null, new Rect(rect.Left, rect.Top, rect.Width, 3));
                    }
                    else
                    {
                        dc.DrawRectangle(BrickBrushes[(int)(Next() * BrickBrushes.Length)], null, rect);
                        dc.DrawRectangle(WallHighlightBrush, null, new Rect(rect.Left, rect.Top, rect.Width, 1.2));
                        if (roll > 0.88)
                        {
                            var chipX = Next() < 0.5 ? rect.Left : rect.Right;
                            var dir = chipX == rect.Left ? 1 : -1;
                            dc.DrawGeometry(WallNotchBrush, null, CreatePolygon(
                                new Point(chipX, rect.Top), new Point(chipX + dir * (3 + Next() * 5), rect.Top),
                                new Point(chipX, rect.Top + 3 + Next() * 5)));
                        }
                    }
                }
                x += length;
            }
        }

        // Cracks.
        var cracks = Math.Max(1, (int)(width / 90));
        for (var i = 0; i < cracks; i++)
        {
            var cx = wall.Left + 8 + Next() * Math.Max(1, width - 16);
            var cy = frontTop + 2;
            var figure = new StreamGeometry();
            using (var context = figure.Open())
            {
                context.BeginFigure(new Point(cx, cy), false, false);
                for (var step = 0; step < 4; step++)
                {
                    cx += (Next() - 0.5) * 9;
                    cy += 8 + Next() * 6;
                    context.LineTo(new Point(Math.Clamp(cx, wall.Left + 1, wall.Right - 1), Math.Min(cy, bottom - 1)), true, false);
                }
            }

            figure.Freeze();
            dc.DrawGeometry(null, CrackPen, figure);
        }

        // Top face: capstone slabs, weathering and a broken, chipped rim.
        dc.DrawRectangle(WallTopBrush, WallOutlinePen, new Rect(wall.Left, topY, width, topDepth));
        var alongX = width >= topDepth;
        var length2 = alongX ? width : topDepth;
        for (double offset = 0; offset < length2; offset += 36 + Next() * 14)
        {
            var span = Math.Min(36 + Next() * 14, length2 - offset);
            var slab = alongX
                ? new Rect(wall.Left + offset + 1, topY + 1, Math.Max(1, span - 2), topDepth - 2)
                : new Rect(wall.Left + 1, topY + offset + 1, width - 2, Math.Max(1, span - 2));
            dc.DrawRectangle(SlabBrushes[(int)(Next() * SlabBrushes.Length)], null, slab);
        }
        for (var i = 0; i < Math.Max(2, (int)(length2 / 40)); i++)
        {
            var sx = wall.Left + Next() * width;
            var sy = topY + Next() * topDepth;
            dc.DrawEllipse(WallStainBrush, null, new Point(sx, sy), 4 + Next() * 10, 3 + Next() * 5);
        }

        var notches = Math.Max(1, (int)(width / 60));
        for (var i = 0; i < notches; i++)
        {
            var nx = wall.Left + 6 + Next() * Math.Max(1, width - 24);
            var nw = 6 + Next() * 12;
            dc.DrawGeometry(WallNotchBrush, null, CreatePolygon(
                new Point(nx, topY), new Point(nx + nw, topY),
                new Point(nx + nw * (0.3 + Next() * 0.4), topY + 3 + Next() * Math.Min(7, topDepth * 0.4))));
            dc.DrawRectangle(WallHighlightBrush, null, new Rect(nx - 2, topY - 1, 2, 2));
        }
        dc.DrawRectangle(WallHighlightBrush, null, new Rect(wall.Left, topY, width, 1.4));

        // Moss on the cap, creeping along the front and dripping down the bricks.
        var mossCount = Math.Max(2, (int)(length2 / 35));
        for (var i = 0; i < mossCount; i++)
        {
            var mx = wall.Left + Next() * width;
            var my = topY + Next() * topDepth;
            var size = 4 + Next() * 8;
            dc.DrawEllipse(DeepMossBrush, null, new Point(mx, my), size, size * 0.6);
            dc.DrawEllipse(LightMossBrush, null, new Point(mx - size * 0.25, my - size * 0.15), size * 0.55, size * 0.3);
        }
        for (var i = 0; i < Math.Max(2, (int)(width / 28)); i++)
        {
            var mx = wall.Left + Next() * width;
            var size = 5 + Next() * 9;
            dc.DrawEllipse(DeepMossBrush, null, new Point(mx, bottom - 3), size, 4 + Next() * 4);
            dc.DrawEllipse(LightMossBrush, null, new Point(mx - size * 0.2, bottom - 6), size * 0.5, 2.5);
            if (Next() < 0.5)
            {
                dc.DrawLine(MossDripPen, new Point(mx, bottom - 8), new Point(mx + (Next() - 0.5) * 3, bottom - 16 - Next() * 14));
            }
        }

        // Hanging vines with leaves.
        for (var i = 0; i < Math.Max(1, (int)(width / 100)); i++)
        {
            var vx = wall.Left + 6 + Next() * Math.Max(1, width - 12);
            var vy = frontTop;
            var vineLength = 14 + Next() * 30;
            var vine = new StreamGeometry();
            using (var context = vine.Open())
            {
                context.BeginFigure(new Point(vx, vy), false, false);
                context.QuadraticBezierTo(new Point(vx + 6, vy + vineLength * 0.5),
                    new Point(vx - 2 + Next() * 4, vy + vineLength), true, false);
            }

            vine.Freeze();
            dc.DrawGeometry(null, VinePen, vine);
            for (var leaf = 0; leaf < 4; leaf++)
            {
                dc.DrawEllipse(leaf % 2 == 0 ? DeepMossBrush : LightMossBrush, null,
                    new Point(vx + (leaf % 2 == 0 ? -3.5 : 3.5), vy + vineLength * (leaf + 1) / 5.0), 3, 1.8);
            }
        }

        // Fallen rubble and grass along the foot of the wall, plus weeds growing through the cap.
        for (var i = 0; i < Math.Max(2, (int)(width / 55)); i++)
        {
            var rx = wall.Left - 6 + Next() * (width + 12);
            var ry = bottom + 2 + Next() * 5;
            var size = 2.5 + Next() * 4;
            dc.DrawEllipse(BrickBrushes[(int)(Next() * BrickBrushes.Length)], WallOutlinePen, new Point(rx, ry), size, size * 0.65);
        }
        for (var i = 0; i < Math.Max(3, (int)(width / 14)); i++)
        {
            var gx = wall.Left - 4 + Next() * (width + 8);
            var gy = bottom + 1 + Next() * 4;
            dc.DrawLine(GrassPen, new Point(gx, gy), new Point(gx + (Next() - 0.5) * 6, gy - 5 - Next() * 6));
        }
        for (var i = 0; i < Math.Max(1, (int)(length2 / 80)); i++)
        {
            var gx = wall.Left + Next() * width;
            var gy = topY + Next() * topDepth;
            dc.DrawLine(GrassPen, new Point(gx, gy), new Point(gx + (Next() - 0.5) * 5, gy - 6 - Next() * 4));
            dc.DrawLine(GrassPen, new Point(gx + 2, gy), new Point(gx + 5, gy - 5));
        }
    }

    private static readonly Brush TreeCanopyMidBrush = CreateBrush(42, 120, 52);
    private static readonly Brush TreeCanopyLightBrush = CreateBrush(88, 162, 74);
    private static readonly Brush TreeCanopyGlowBrush = CreateBrush(140, 192, 90, 200);
    private static readonly Brush TrunkBrush = CreateBrush(104, 68, 38);
    private static readonly Brush TrunkShadeBrush = CreateBrush(66, 42, 26);
    private static readonly Brush TrunkLightBrush = CreateBrush(140, 98, 58);
    private static readonly Brush BushBrush = CreateBrush(36, 104, 48);
    private static readonly Brush SoftShadowBrush = CreateBrush(5, 12, 14, 70);
    private static readonly Brush RingBrush = CreateBrush(196, 152, 98);
    private static readonly Brush MossBrush = CreateBrush(86, 132, 56, 220);
    private static readonly Brush BerryBrush = CreateBrush(206, 44, 54);
    private static readonly Brush FlowerBrush = CreateBrush(240, 226, 120);
    private static readonly Brush[] PineBrushes =
        [CreateBrush(20, 70, 46), CreateBrush(28, 92, 54), CreateBrush(44, 118, 64), CreateBrush(70, 144, 78)];
    private static readonly Pen BarkPen = CreatePen(CreateBrush(54, 34, 20, 200), 1.4);
    private static readonly Pen RingPen = CreatePen(CreateBrush(140, 98, 58), 1.2);
    private static readonly Pen GrassPen = CreatePen(CreateBrush(70, 140, 70, 220), 1.4);
    private static readonly Pen LeafOutlinePen = CreatePen(CreateBrush(16, 52, 30, 140), 1);

    private static readonly Dictionary<(Rock, TreeSeason), Drawing> ObstacleCache = [];

    private static void DrawRock(DrawingContext dc, Rock rock, TreeSeason season)
    {
        var key = (rock, rock.Kind == RockKind.Tree ? season : TreeSeason.Spring);
        if (!ObstacleCache.TryGetValue(key, out var drawing))
        {
            if (ObstacleCache.Count > 3000) ObstacleCache.Clear();
            var group = new DrawingGroup();
            using (var context = group.Open())
            {
                RenderObstacle(context, rock, season);
            }

            group.Freeze();
            ObstacleCache[key] = drawing = group;
        }

        dc.DrawDrawing(drawing);
    }

    private static void RenderObstacle(DrawingContext dc, Rock rock, TreeSeason season)
    {
        var seed = unchecked((uint)(rock.X * 73856093) ^ (uint)(rock.Y * 19349663));
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        switch (rock.Kind)
        {
            case RockKind.Tree:
                DrawSeasonalTree(dc, rock, season, Next);
                break;
            case RockKind.Stump:
                DrawStump(dc, rock, Next);
                break;
            case RockKind.Bush:
                DrawBush(dc, rock, Next);
                break;
            case RockKind.Stalagmite:
                DrawStalagmite(dc, rock, Next);
                break;
            case RockKind.Crystal:
                DrawCrystal(dc, rock, Next);
                break;
            default:
                DrawStone(dc, rock);
                DrawMoss(dc, rock, Next);
                break;
        }
    }

    private static void DrawGrass(DrawingContext dc, double x, double y, double spread, int count, Func<double> next)
    {
        for (var i = 0; i < count; i++)
        {
            var gx = x + (next() * 2 - 1) * spread;
            var gy = y + (next() * 2 - 1) * spread * 0.35;
            var lean = (next() - 0.5) * 6;
            dc.DrawLine(GrassPen, new Point(gx, gy), new Point(gx + lean, gy - 6 - next() * 6));
        }
    }

    private static void DrawTrunk(DrawingContext dc, double x, double y, double baseHalf, double topHalf, double height,
        Func<double> next)
    {
        dc.DrawGeometry(TrunkBrush, null, CreatePolygon(
            new Point(x - baseHalf * 1.5, y), new Point(x - baseHalf, y - height * 0.12),
            new Point(x - topHalf, y - height), new Point(x + topHalf, y - height),
            new Point(x + baseHalf, y - height * 0.12), new Point(x + baseHalf * 1.5, y)));
        dc.DrawGeometry(TrunkShadeBrush, null, CreatePolygon(
            new Point(x + baseHalf * 0.1, y), new Point(x + baseHalf * 0.15, y - height),
            new Point(x + topHalf, y - height), new Point(x + baseHalf, y - height * 0.12),
            new Point(x + baseHalf * 1.5, y)));
        dc.DrawGeometry(TrunkLightBrush, null, CreatePolygon(
            new Point(x - baseHalf * 0.9, y - height * 0.1), new Point(x - topHalf * 0.9, y - height),
            new Point(x - topHalf * 0.35, y - height), new Point(x - baseHalf * 0.45, y - height * 0.1)));
        for (var i = 0; i < 4; i++)
        {
            var bx = x + (next() * 2 - 1) * baseHalf * 0.7;
            var y0 = y - height * (0.1 + next() * 0.3);
            dc.DrawLine(BarkPen, new Point(bx, y0), new Point(bx + (next() - 0.5) * 3, y0 - height * (0.25 + next() * 0.3)));
        }
    }

    private static void DrawClumps(DrawingContext dc, Brush brush, double cx, double cy, double spreadX, double spreadY,
        double size, int count, Func<double> next, Pen? outline = null)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (i + next() * 0.6) / count * Math.PI * 2;
            var dist = 0.55 + next() * 0.45;
            dc.DrawEllipse(brush, outline,
                new Point(cx + Math.Cos(angle) * spreadX * dist, cy + Math.Sin(angle) * spreadY * dist),
                size * (0.8 + next() * 0.4), size * (0.7 + next() * 0.4));
        }
    }

    private static void DrawPine(DrawingContext dc, Rock rock, Func<double> next)
    {
        var (x, y, r) = (rock.X, rock.Y, rock.Radius);
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + r * 0.5, y + r * 0.1), r * 2.2, r * 0.8);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y), r * 1.2, r * 0.45);
        DrawGrass(dc, x, y, r * 1.1, 6, next);
        DrawTrunk(dc, x, y, r * 0.28, r * 0.2, r * 1.6, next);
        const int tiers = 5;
        for (var i = 0; i < tiers; i++)
        {
            var t = i / (double)(tiers - 1);
            var baseY = y - r * (1.3 + t * 4.4);
            var halfWidth = r * (1.75 - t * 1.0);
            var height = r * (2.3 - t * 0.5);
            var shade = PineBrushes[Math.Min(PineBrushes.Length - 1, i * PineBrushes.Length / tiers)];
            dc.DrawGeometry(PineBrushes[0], LeafOutlinePen, CreatePolygon(
                new Point(x - halfWidth, baseY), new Point(x, baseY - height), new Point(x + halfWidth, baseY),
                new Point(x + halfWidth * 0.5, baseY + r * 0.25), new Point(x - halfWidth * 0.5, baseY + r * 0.25)));
            dc.DrawGeometry(shade, null, CreatePolygon(
                new Point(x - halfWidth * 0.95, baseY - r * 0.05), new Point(x, baseY - height),
                new Point(x + halfWidth * 0.1, baseY - height * 0.1), new Point(x - halfWidth * 0.3, baseY + r * 0.1)));
            for (var j = 0; j < 3; j++)
            {
                var fx = x + (next() * 2 - 1) * halfWidth * 0.6;
                dc.DrawLine(LeafOutlinePen, new Point(fx, baseY), new Point(fx + (next() - 0.5) * r * 0.4, baseY - height * 0.4));
            }
        }
    }

    private static void DrawStump(DrawingContext dc, Rock rock, Func<double> next)
    {
        var (x, y, r) = (rock.X, rock.Y, rock.Radius);
        var height = r * 1.2;
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + r * 0.3, y + r * 0.1), r * 1.7, r * 0.6);
        DrawGrass(dc, x, y, r * 1.3, 8, next);
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawGeometry(TrunkShadeBrush, null, CreatePolygon(
                new Point(x + side * r * 0.7, y - r * 0.1), new Point(x + side * r * 1.35, y + r * 0.08),
                new Point(x + side * r * 0.9, y + r * 0.15), new Point(x + side * r * 0.5, y)));
        }
        DrawTrunk(dc, x, y, r * 0.85, r * 0.72, height, next);
        var topY = y - height;
        dc.DrawEllipse(TrunkShadeBrush, null, new Point(x, topY), r * 0.76, r * 0.38);
        dc.DrawEllipse(RingBrush, null, new Point(x, topY - 1), r * 0.68, r * 0.32);
        for (var ring = 1; ring <= 3; ring++)
        {
            dc.DrawEllipse(null, RingPen, new Point(x, topY - 1), r * 0.68 * ring / 4.0, r * 0.32 * ring / 4.0);
        }
        dc.DrawEllipse(TrunkShadeBrush, null, new Point(x, topY - 1), r * 0.05, r * 0.03);
        dc.DrawEllipse(MossBrush, null, new Point(x - r * 0.55, y - r * 0.15), r * 0.3, r * 0.14);
        if (next() < 0.4)
        {
            var mx = x + r * 1.1;
            dc.DrawRectangle(RingBrush, null, new Rect(mx - 1.5, y - r * 0.35, 3, r * 0.3));
            dc.DrawEllipse(BerryBrush, null, new Point(mx, y - r * 0.36), r * 0.2, r * 0.12);
        }
    }

    private static void DrawBush(DrawingContext dc, Rock rock, Func<double> next)
    {
        var (x, y, r) = (rock.X, rock.Y, rock.Radius);
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + r * 0.3, y + r * 0.1), r * 1.9, r * 0.65);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y), r * 1.2, r * 0.45);
        var cy = y - r * 0.8;
        DrawClumps(dc, BushBrush, x, cy + r * 0.15, r * 0.85, r * 0.4, r * 0.62, 7, next, LeafOutlinePen);
        DrawClumps(dc, TreeCanopyMidBrush, x, cy, r * 0.7, r * 0.35, r * 0.55, 6, next);
        DrawClumps(dc, TreeCanopyLightBrush, x - r * 0.15, cy - r * 0.2, r * 0.5, r * 0.25, r * 0.35, 5, next);
        DrawClumps(dc, TreeCanopyGlowBrush, x - r * 0.25, cy - r * 0.35, r * 0.3, r * 0.15, r * 0.15, 3, next);
        var fruit = next() < 0.5 ? BerryBrush : FlowerBrush;
        for (var i = 0; i < 6; i++)
        {
            dc.DrawEllipse(fruit, null, new Point(x + (next() * 2 - 1) * r * 0.9, cy + (next() * 2 - 1) * r * 0.45),
                r * 0.09, r * 0.09);
        }
        DrawGrass(dc, x, y, r * 1.1, 5, next);
    }

    private static void DrawMoss(DrawingContext dc, Rock rock, Func<double> next)
    {
        var r = rock.Radius;
        if (next() < 0.5)
        {
            dc.DrawEllipse(MossBrush, null, new Point(rock.X - r * 0.35, rock.Y - r * 0.55), r * 0.4, r * 0.15);
        }
        dc.DrawEllipse(RockBrush, RockOutlinePen, new Point(rock.X + r * 1.05, rock.Y + r * 0.05), r * 0.22, r * 0.13);
        DrawGrass(dc, rock.X, rock.Y, r * 1.2, 5, next);
    }

    private static void DrawStone(DrawingContext drawingContext, Rock rock)
    {
        drawingContext.PushTransform(new TranslateTransform(rock.X, rock.Y));
        drawingContext.PushTransform(new ScaleTransform(rock.Radius, rock.Radius));
        drawingContext.DrawEllipse(PlayerShadowBrush, null, new Point(0, 0.08), 1.06, 0.7);
        drawingContext.DrawGeometry(RockBrush, RockOutlinePen, RockShape);
        drawingContext.DrawGeometry(RockLightBrush, null, RockLightShape);
        drawingContext.DrawGeometry(RockDarkBrush, null, RockDarkShape);
        drawingContext.Pop();
        drawingContext.Pop();
    }

    private void DrawDirectionMarker(
        DrawingContext drawingContext,
        double width,
        double height,
        (double X, double Y) camera,
        (double X, double Y) direction,
        bool pointsToBase,
        bool isShop = false)
    {
        var radius = isShop ? 135 : 90;
        var scale = isShop ? 0.9 : 1;
        const double margin = 16;
        var x = Math.Clamp((_world.PlayerX - camera.X) * Zoom + direction.X * radius, margin, Math.Max(margin, width - margin));
        var y = Math.Clamp((_world.PlayerY - camera.Y - 55) * Zoom + direction.Y * radius, margin, Math.Max(margin, height - margin));
        var angle = Math.Atan2(direction.Y, direction.X) * 180 / Math.PI;

        drawingContext.PushTransform(new TranslateTransform(x, y));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        drawingContext.DrawEllipse(MarkerBackgroundBrush,
            isShop ? ShopMarkerBorderPen : pointsToBase ? BaseMarkerBorderPen : MarkerBorderPen, new Point(0, 0), 14, 14);
        drawingContext.PushTransform(new RotateTransform(angle));
        drawingContext.DrawGeometry(isShop ? ShopMarkerBrush : pointsToBase ? BaseMarkerArrowBrush : MarkerArrowBrush,
            null, MarkerShape);
        drawingContext.Pop();
        drawingContext.Pop();
        drawingContext.Pop();
    }

    private static Geometry CreateBatWing()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(3, -40), true, true);
            context.QuadraticBezierTo(new Point(13, -51), new Point(27, -54), true, false);
            context.QuadraticBezierTo(new Point(22, -42), new Point(19, -29), true, false);
            context.QuadraticBezierTo(new Point(16, -37), new Point(11, -25), true, false);
            context.QuadraticBezierTo(new Point(8, -32), new Point(3, -22), true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreatePolygon(params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], true, true);
            context.PolyLineTo(points.Skip(1).ToArray(), true, true);
        }

        geometry.Freeze();
        return geometry;
    }

    private bool Matches(InputAction action, Key key) => _world.Progress.Settings.Matches(action, key.ToString());
    private bool Held(InputAction action) => _pressedKeys.Contains(Enum.Parse<Key>(_world.Progress.Settings.Binding(action)));
    private bool IsMovementKey(Key key) => Matches(InputAction.MoveUp, key) || Matches(InputAction.MoveDown, key) ||
        Matches(InputAction.MoveLeft, key) || Matches(InputAction.MoveRight, key);

    private static Brush CreateFieldBrush()
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(64, 112, 72),
            Color.FromRgb(37, 78, 57),
            new Point(0.2, 0),
            new Point(0.8, 1));
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush CreateBrush(byte red, byte green, byte blue, byte alpha = 255)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze();
        return brush;
    }

    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private static Pen CreateRoundPen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        pen.Freeze();
        return pen;
    }
}
