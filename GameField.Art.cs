using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static double Clock => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    private static readonly Brush FireOuterBrush = CreateBrush(214, 62, 24);
    private static readonly Brush FireMidBrush = CreateBrush(255, 128, 28);
    private static readonly Brush FireInnerBrush = CreateBrush(255, 205, 70);
    private static readonly Brush FireCoreBrush = CreateBrush(255, 247, 200);
    private static readonly Brush FireGlowBrush = CreateBrush(255, 150, 50);
    private static readonly Brush ScorchBrush = CreateBrush(26, 20, 16, 200);
    private static readonly Brush EmberBedBrush = CreateBrush(230, 80, 24, 230);
    private static readonly Brush LogBrush = CreateBrush(92, 60, 36);
    private static readonly Brush LogDarkBrush = CreateBrush(58, 38, 24);
    private static readonly Brush LogEndBrush = CreateBrush(176, 130, 84);
    private static readonly Brush CharBrush = CreateBrush(24, 18, 16);
    private static readonly Brush FireStoneBrush = CreateBrush(118, 114, 108);
    private static readonly Brush FireStoneLightBrush = CreateBrush(170, 164, 152);
    private static readonly Brush FireStoneDarkBrush = CreateBrush(70, 66, 64);
    private static readonly Brush SmokeBrush = CreateBrush(150, 150, 156);
    private static readonly Pen LogPen = CreatePen(CreateBrush(88, 58, 34), 12);
    private static readonly Pen LogHighlightPen = CreatePen(CreateBrush(140, 98, 62, 200), 3);
    private static readonly Pen LogCharPen = CreatePen(CreateBrush(22, 16, 14, 190), 5);

    private static Geometry CreateFlame(double cx, double baseY, double halfWidth, double height, double sway)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(cx - halfWidth, baseY), true, true);
            context.QuadraticBezierTo(new Point(cx - halfWidth * 1.25 + sway * 0.3, baseY - height * 0.55),
                new Point(cx + sway, baseY - height), true, false);
            context.QuadraticBezierTo(new Point(cx + halfWidth * 1.25 + sway * 0.3, baseY - height * 0.55),
                new Point(cx + halfWidth, baseY), true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static void DrawCampfire(DrawingContext dc, double x, double y)
    {
        var t = Clock;
        var seed = unchecked((int)(x * 31 + y * 17));
        var flicker = 0.85 + 0.15 * Math.Sin(t * 9 + seed) * Math.Sin(t * 5.3 + seed * 0.3);
        const double ground = GameWorld.DepthScale;

        dc.DrawEllipse(ScorchBrush, null, new Point(x, y), 62, 62 * ground);
        // Warm light pool on the surrounding ground.
        for (var i = 0; i < 4; i++)
        {
            dc.PushOpacity(0.09 * flicker);
            dc.DrawEllipse(FireGlowBrush, null, new Point(x, y - 6), 190 - i * 38, (190 - i * 38) * ground);
            dc.Pop();
        }

        // Back half of the stone ring.
        DrawFireStones(dc, x, y, back: true);

        dc.DrawEllipse(EmberBedBrush, null, new Point(x, y - 4), 30, 30 * ground);
        dc.DrawEllipse(CharBrush, null, new Point(x, y - 3), 22, 22 * ground);

        // Three crossed logs with charred middles and lit end grain.
        for (var i = 0; i < 3; i++)
        {
            var angle = Math.PI * (0.15 + i * 0.35) + 0.4;
            var dx = Math.Cos(angle) * 36;
            var dy = Math.Sin(angle) * 36 * ground;
            var a = new Point(x - dx, y - 8 - dy);
            var b = new Point(x + dx, y - 8 + dy);
            dc.DrawLine(LogPen, a, b);
            dc.DrawLine(LogHighlightPen, new Point(a.X, a.Y - 3), new Point(b.X, b.Y - 3));
            dc.DrawLine(LogCharPen, new Point(x - dx * 0.4, y - 8 - dy * 0.4), new Point(x + dx * 0.4, y - 8 + dy * 0.4));
            dc.DrawEllipse(LogEndBrush, null, b, 6, 6);
            dc.DrawEllipse(LogDarkBrush, null, b, 2.5, 2.5);
        }

        // Layered flames, each with its own sway.
        var layers = new (Brush Brush, double Width, double Height, double Speed)[]
        {
            (FireOuterBrush, 26, 78, 6.5), (FireMidBrush, 20, 64, 8.2),
            (FireInnerBrush, 13, 46, 10.1), (FireCoreBrush, 7, 26, 12.3)
        };
        foreach (var (brush, width, height, speed) in layers)
        {
            for (var tongue = -1; tongue <= 1; tongue++)
            {
                var sway = Math.Sin(t * speed + tongue * 1.7 + seed) * 6;
                var h = height * (tongue == 0 ? 1 : 0.68) * flicker * (0.9 + 0.1 * Math.Sin(t * speed * 1.3 + tongue));
                dc.DrawGeometry(brush, null,
                    CreateFlame(x + tongue * width * 0.7, y - 10, width * (tongue == 0 ? 0.8 : 0.55), h, sway));
            }
        }

        // Rising sparks and drifting smoke.
        for (var i = 0; i < 7; i++)
        {
            var phase = (t * (0.45 + i * 0.05) + i * 0.37 + seed * 0.01) % 1.0;
            var sx = x + Math.Sin(i * 2.3 + t * 1.5) * (10 + phase * 26);
            var sy = y - 30 - phase * 110;
            dc.PushOpacity(1 - phase);
            dc.DrawEllipse(FireInnerBrush, null, new Point(sx, sy), 2.2 - phase, 2.2 - phase);
            dc.Pop();
        }
        for (var i = 0; i < 3; i++)
        {
            var phase = (t * 0.22 + i / 3.0 + seed * 0.003) % 1.0;
            dc.PushOpacity(0.28 * (1 - phase));
            dc.DrawEllipse(SmokeBrush, null,
                new Point(x + Math.Sin(t * 0.8 + i) * 14 * phase + phase * 12, y - 80 - phase * 150),
                12 + phase * 26, 9 + phase * 18);
            dc.Pop();
        }

        DrawFireStones(dc, x, y, back: false);
    }

    private static void DrawFireStones(DrawingContext dc, double x, double y, bool back)
    {
        const int stones = 12;
        for (var i = 0; i < stones; i++)
        {
            var angle = Math.Tau * i / stones + 0.2;
            var sin = Math.Sin(angle);
            if ((sin < 0) != back) continue;
            var px = x + Math.Cos(angle) * 44;
            var py = y + sin * 44 * GameWorld.DepthScale;
            var size = 8 + (i * 7 % 5);
            dc.DrawEllipse(PlayerShadowBrush, null, new Point(px + 2, py + 3), size, size * 0.45);
            dc.DrawEllipse(FireStoneDarkBrush, PlayerOutlinePen, new Point(px, py - 3), size, size * 0.8);
            dc.DrawEllipse(FireStoneBrush, null, new Point(px - 1, py - 5), size * 0.85, size * 0.6);
            dc.DrawEllipse(FireStoneLightBrush, null, new Point(px - size * 0.3, py - 7), size * 0.4, size * 0.22);
            if (sin > 0)
            {
                // Firelight catches the stones on the near side.
                dc.PushOpacity(0.3);
                dc.DrawEllipse(FireGlowBrush, null, new Point(px, py - 6), size * 0.7, size * 0.3);
                dc.Pop();
            }
        }
    }

    private static readonly Brush SlimeBrush = CreateBrush(86, 200, 74, 210);
    private static readonly Brush SlimeDarkBrush = CreateBrush(40, 132, 52, 230);
    private static readonly Brush SlimeCoreBrush = CreateBrush(190, 255, 120, 220);
    private static readonly Brush GlossBrush = CreateBrush(255, 255, 255, 150);
    private static readonly Brush EyeWhiteBrush = CreateBrush(250, 250, 240);
    private static readonly Brush EyeDarkBrush = CreateBrush(14, 14, 18);
    private static readonly Brush SpiderBodyBrush = CreateBrush(42, 30, 40);
    private static readonly Brush SpiderMarkBrush = CreateBrush(176, 40, 48);
    private static readonly Brush SpiderEyeBrush = CreateBrush(255, 70, 60);
    private static readonly Pen SpiderLegPen = CreatePen(CreateBrush(34, 24, 32), 3);
    private static readonly Pen SpiderLegLightPen = CreatePen(CreateBrush(96, 70, 90), 1);
    private static readonly Brush WraithRobeBrush = CreateBrush(120, 150, 210, 200);
    private static readonly Brush WraithDarkBrush = CreateBrush(54, 66, 126, 220);
    private static readonly Brush WraithGlowBrush = CreateBrush(150, 190, 255, 60);
    private static readonly Brush WraithEyeBrush = CreateBrush(210, 255, 255);
    private static readonly Brush GolemBrush = CreateBrush(120, 112, 100);
    private static readonly Brush GolemDarkBrush = CreateBrush(76, 70, 66);
    private static readonly Brush GolemLightBrush = CreateBrush(166, 156, 138);
    private static readonly Brush GolemMossBrush = CreateBrush(82, 120, 56);
    private static readonly Brush GolemLavaBrush = CreateBrush(255, 150, 40);
    private static readonly Pen GolemCrackPen = CreatePen(CreateBrush(255, 140, 30), 2);
    private static readonly Pen WispPen = CreatePen(CreateBrush(180, 210, 255, 150), 3);
    private static readonly Pen WebPen = CreatePen(CreateBrush(240, 240, 250, 230), 1.5);
    private static readonly Brush WebGlowBrush = CreateBrush(230, 230, 250, 70);
    private static readonly Brush PuddleBrush = CreateBrush(96, 200, 64, 120);
    private static readonly Brush PuddleRimBrush = CreateBrush(170, 255, 110, 130);
    private static readonly Brush ShockBrush = CreateBrush(255, 170, 60, 230);
    private static readonly Pen ShockPen = CreatePen(CreateBrush(255, 220, 130, 220), 3);

    internal IReadOnlyList<Enemy> EnemyKinds =>
        _surface.Enemies.GroupBy(e => (e.Kind, e.Form)).Select(g => g.First()).OrderBy(e => e.Kind == BatKind.Boss).ThenBy(e => e.Form).ToList();

    internal void Resume()
    {
        _paused = false;
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        if (IsLoaded && _windowActive)
        {
            _timer.Start();
            Focus();
            Keyboard.Focus(this);
        }
    }

    internal static string EnemyName(Enemy enemy) => (enemy.Kind == BatKind.Boss ? "Giant " : "") + enemy.Form switch
    {
        BatKind.Normal => "Bat", BatKind.Armored => "Armored bat", BatKind.Scout => "Scout bat",
        BatKind.Elite => "Elite bat", BatKind.Boss => "bat boss", BatKind.Slime => "Slime",
        BatKind.Spider => "Spider", BatKind.Wraith => "Wraith", _ => "Golem"
    } + (enemy.Kind == BatKind.Boss && enemy.Form != BatKind.Boss ? " boss" : "");

    internal static ImageSource RenderEnemyIcon(Enemy source)
    {
        var enemy = new Enemy { Kind = source.Kind, BossForm = source.BossForm };
        var kind = enemy.Form;
        var boss = enemy.Kind == BatKind.Boss;
        var bounds = boss ? new Rect(-280, -580, 560, 620) : new Rect(-80, -165, 160, 185);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new TranslateTransform(-bounds.X, -bounds.Y));
            if (kind >= BatKind.Slime) DrawCreature(dc, enemy, 0.4);
            else DrawBat(dc, enemy, boss ? 7 : 1.8, 0.4);
            dc.Pop();
        }
        var scale = 84 / bounds.Height;
        var width = (int)Math.Ceiling(bounds.Width * scale);
        var bitmap = new RenderTargetBitmap(width, 84, 96, 96, PixelFormats.Pbgra32);
        var scaled = new DrawingVisual();
        using (var dc = scaled.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.DrawRectangle(new VisualBrush(visual), null, new Rect(0, 0, bounds.Width, bounds.Height));
            dc.Pop();
        }
        bitmap.Render(scaled);
        bitmap.Freeze();
        return bitmap;
    }

    private static void DrawCreature(DrawingContext dc, Enemy enemy, double time)
    {
        var stunned = enemy.StunTimer > 0;
        dc.PushTransform(new TranslateTransform(enemy.X, enemy.Y));
        var giant = enemy.Kind == BatKind.Boss;
        if (giant) dc.PushTransform(new ScaleTransform(3.5, 3.5));
        if (stunned) dc.PushOpacity(0.6);
        switch (enemy.Form)
        {
            case BatKind.Slime: DrawSlime(dc, enemy, time); break;
            case BatKind.Spider: DrawSpider(dc, enemy, time); break;
            case BatKind.Wraith: DrawWraith(dc, enemy, time); break;
            default: DrawGolem(dc, enemy, time); break;
        }
        if (stunned) dc.Pop();
        if (giant) dc.Pop();
        dc.Pop();
    }

    private static void DrawSlime(DrawingContext dc, Enemy enemy, double time)
    {
        var bounce = Math.Sin(time * 5 + enemy.X * 0.01);
        var sx = 1 + 0.1 * bounce;
        var sy = 1 - 0.12 * bounce;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 2), 30, 9);
        dc.PushTransform(new ScaleTransform(sx, sy, 0, 0));
        var dome = new StreamGeometry();
        using (var context = dome.Open())
        {
            context.BeginFigure(new Point(-30, 0), true, true);
            context.BezierTo(new Point(-34, -34), new Point(-14, -58), new Point(0, -58), true, false);
            context.BezierTo(new Point(14, -58), new Point(34, -34), new Point(30, 0), true, false);
            context.QuadraticBezierTo(new Point(15, 6), new Point(0, 4), true, false);
            context.QuadraticBezierTo(new Point(-15, 6), new Point(-30, 0), true, false);
        }
        dome.Freeze();
        dc.DrawGeometry(SlimeDarkBrush, PlayerOutlinePen, dome);
        dc.DrawEllipse(SlimeBrush, null, new Point(0, -24), 24, 22);
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(2, -22), 9, 8);
        // Suspended bubbles and bits.
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(-14, -14), 3, 3);
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(12, -34), 2.4, 2.4);
        dc.DrawEllipse(GlossBrush, null, new Point(-12, -44), 8, 4);
        dc.DrawEllipse(EyeWhiteBrush, PlayerOutlinePen, new Point(-9, -34), 6, 7);
        dc.DrawEllipse(EyeWhiteBrush, PlayerOutlinePen, new Point(9, -34), 6, 7);
        dc.DrawEllipse(EyeDarkBrush, null, new Point(-8, -33), 2.5, 3.5);
        dc.DrawEllipse(EyeDarkBrush, null, new Point(10, -33), 2.5, 3.5);
        dc.Pop();
        // Dripping trail.
        dc.DrawEllipse(SlimeBrush, null, new Point(-22, 4), 5, 2.5);
        dc.DrawEllipse(SlimeBrush, null, new Point(26, 3), 4, 2);
    }

    private static void DrawSpider(DrawingContext dc, Enemy enemy, double time)
    {
        var scuttle = time * 14 + enemy.X * 0.02;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 2), 34, 9);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 4; i++)
            {
                var baseAngle = (-0.55 + i * 0.38) * side;
                var lift = Math.Sin(scuttle + i * 1.6 + (side > 0 ? 0 : Math.PI)) * 4;
                var start = new Point(side * 8, -22 + i * 2);
                var knee = new Point(side * (26 + i * 3), -44 + i * 4 + lift - Math.Abs(baseAngle) * 6);
                var foot = new Point(side * (40 + i * 6 + Math.Cos(scuttle + i) * 3), -1 - i * 0.5);
                dc.DrawLine(SpiderLegPen, start, knee);
                dc.DrawLine(SpiderLegPen, knee, foot);
                dc.DrawLine(SpiderLegLightPen, new Point(start.X, start.Y - 1), new Point(knee.X, knee.Y - 1));
            }
        }
        dc.DrawEllipse(SpiderBodyBrush, PlayerOutlinePen, new Point(0, -20), 15, 12);
        dc.DrawEllipse(SpiderBodyBrush, PlayerOutlinePen, new Point(0, -36), 17, 20);
        dc.DrawGeometry(SpiderMarkBrush, null, CreatePolygon(
            new Point(0, -52), new Point(7, -40), new Point(0, -24), new Point(-7, -40)));
        dc.DrawEllipse(GlossBrush, null, new Point(-6, -46), 4, 2.5);
        dc.DrawEllipse(SpiderBodyBrush, PlayerOutlinePen, new Point(0, -12), 9, 8);
        for (var i = 0; i < 4; i++)
        {
            var ex = (i % 2 == 0 ? -1 : 1) * (2 + (i / 2) * 3);
            dc.DrawEllipse(SpiderEyeBrush, null, new Point(ex, -15 - (i / 2) * 3), 1.5, 1.5);
        }
        dc.DrawLine(SpiderLegPen, new Point(-3, -6), new Point(-4, 0));
        dc.DrawLine(SpiderLegPen, new Point(3, -6), new Point(4, 0));
    }

    private static void DrawWraith(DrawingContext dc, Enemy enemy, double time)
    {
        var float_ = Math.Sin(time * 2.2 + enemy.X * 0.01) * 7;
        var pulse = 0.72 + 0.14 * Math.Sin(time * 3.1 + enemy.Y * 0.01);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 2), 22, 6);
        dc.PushTransform(new TranslateTransform(0, -30 + float_));
        dc.PushOpacity(pulse);
        dc.DrawEllipse(WraithGlowBrush, null, new Point(0, -24), 50, 58);
        var robe = new StreamGeometry();
        using (var context = robe.Open())
        {
            context.BeginFigure(new Point(0, -62), true, true);
            context.BezierTo(new Point(-22, -62), new Point(-26, -30), new Point(-30, 8), true, false);
            // Ragged, swaying hem.
            for (var i = 0; i < 5; i++)
            {
                var hx = -30 + (i + 1) * 12;
                var hy = 8 + (i % 2 == 0 ? 14 : -2) + Math.Sin(time * 4 + i) * 4;
                context.LineTo(new Point(hx, hy), true, false);
            }
            context.BezierTo(new Point(26, -30), new Point(22, -62), new Point(0, -62), true, false);
        }
        robe.Freeze();
        dc.DrawGeometry(WraithRobeBrush, PlayerOutlinePen, robe);
        dc.DrawEllipse(WraithDarkBrush, null, new Point(0, -44), 13, 16);
        dc.DrawEllipse(WraithEyeBrush, null, new Point(-5, -45), 2.6, 3.6);
        dc.DrawEllipse(WraithEyeBrush, null, new Point(5, -45), 2.6, 3.6);
        // Trailing wisps and reaching arms.
        for (var side = -1; side <= 1; side += 2)
        {
            var sway = Math.Sin(time * 3 + side) * 6;
            dc.DrawLine(WispPen, new Point(side * 14, -26), new Point(side * (34 + sway), -10 + sway));
            dc.DrawLine(WispPen, new Point(side * 8, 8), new Point(side * (14 + sway), 30));
        }
        dc.Pop();
        dc.Pop();
    }

    private static void DrawGolem(DrawingContext dc, Enemy enemy, double time)
    {
        var charge = enemy.SpecialCharge > 0 ? 1 - enemy.SpecialCharge / enemy.ChargeTime : 0;
        var walk = Math.Sin(time * 3.5 + enemy.X * 0.01) * 3 * (1 - charge);
        var rise = charge * 26;
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 3), 52, 15);
        // Legs.
        dc.DrawRoundedRectangle(GolemDarkBrush, PlayerOutlinePen, new Rect(-30, -34 + walk, 24, 34 - walk), 5, 5);
        dc.DrawRoundedRectangle(GolemDarkBrush, PlayerOutlinePen, new Rect(6, -34 - walk, 24, 34 + walk), 5, 5);
        // Arms, raised during the stomp wind-up.
        dc.DrawRoundedRectangle(GolemBrush, PlayerOutlinePen, new Rect(-58, -86 - rise, 22, 56), 8, 8);
        dc.DrawRoundedRectangle(GolemBrush, PlayerOutlinePen, new Rect(36, -86 - rise, 22, 56), 8, 8);
        dc.DrawEllipse(GolemDarkBrush, PlayerOutlinePen, new Point(-47, -28 - rise), 15, 13);
        dc.DrawEllipse(GolemDarkBrush, PlayerOutlinePen, new Point(47, -28 - rise), 15, 13);
        // Torso built from mossy boulders.
        dc.DrawRoundedRectangle(GolemBrush, PlayerOutlinePen, new Rect(-38, -108, 76, 78), 14, 14);
        dc.DrawEllipse(GolemLightBrush, null, new Point(-18, -92), 16, 11);
        dc.DrawEllipse(GolemDarkBrush, null, new Point(20, -52), 15, 11);
        dc.DrawEllipse(GolemMossBrush, null, new Point(-24, -108), 18, 5);
        dc.DrawEllipse(GolemMossBrush, null, new Point(26, -34), 9, 3.5);
        // Glowing fissures.
        var glow = 0.55 + 0.45 * Math.Max(Math.Sin(time * 2), charge);
        dc.PushOpacity(Math.Min(1, glow));
        dc.DrawLine(GolemCrackPen, new Point(-6, -100), new Point(-12, -78));
        dc.DrawLine(GolemCrackPen, new Point(-12, -78), new Point(2, -62));
        dc.DrawLine(GolemCrackPen, new Point(2, -62), new Point(-4, -42));
        dc.DrawLine(GolemCrackPen, new Point(20, -90), new Point(14, -72));
        dc.Pop();
        // Head.
        dc.DrawRoundedRectangle(GolemBrush, PlayerOutlinePen, new Rect(-20, -140, 40, 38), 10, 10);
        dc.DrawEllipse(GolemLightBrush, null, new Point(-8, -132), 8, 4);
        dc.PushOpacity(Math.Min(1, 0.7 + charge));
        dc.DrawEllipse(GolemLavaBrush, null, new Point(-8, -122), 4, 3);
        dc.DrawEllipse(GolemLavaBrush, null, new Point(8, -122), 4, 3);
        dc.Pop();
        if (charge > 0)
        {
            var radius = 40 + 160 * charge;
            dc.DrawEllipse(null, ShockPen, new Point(0, 0), radius, radius * GameWorld.DepthScale);
        }
    }

    private static void DrawSpecialProjectile(DrawingContext dc, EnemyProjectile projectile)
    {
        var head = new Point(projectile.X, projectile.Y - 40);
        if (projectile.Web)
        {
            dc.DrawEllipse(WebGlowBrush, null, head, 20, 20);
            for (var i = 0; i < 4; i++)
            {
                var angle = Math.PI * i / 4;
                dc.DrawLine(WebPen, new Point(head.X - Math.Cos(angle) * 15, head.Y - Math.Sin(angle) * 15),
                    new Point(head.X + Math.Cos(angle) * 15, head.Y + Math.Sin(angle) * 15));
            }
            dc.DrawEllipse(null, WebPen, head, 8, 8);
            dc.DrawEllipse(null, WebPen, head, 14, 14);
        }
        else if (projectile.Phase)
        {
            dc.DrawLine(WispPen, new Point(head.X - projectile.Dx * 34, head.Y - projectile.Dy * 34), head);
            dc.DrawEllipse(WraithGlowBrush, null, head, 20, 20);
            dc.DrawEllipse(WraithRobeBrush, null, head, 9, 9);
            dc.DrawEllipse(WraithEyeBrush, null, head, 4, 4);
        }
        else
        {
            dc.DrawEllipse(FireGlowBrush, null, head, 18, 18);
            dc.DrawEllipse(ShockBrush, ShockPen, head, 9, 9);
        }
    }

    private static void DrawPuddle(DrawingContext dc, Puddle puddle)
    {
        var fade = Math.Min(1, puddle.Remaining / 2);
        dc.PushOpacity(fade);
        dc.DrawEllipse(PuddleBrush, null, new Point(puddle.X, puddle.Y), 52, 52 * GameWorld.DepthScale);
        dc.DrawEllipse(PuddleRimBrush, null, new Point(puddle.X - 8, puddle.Y - 3), 18, 8);
        dc.DrawEllipse(PuddleRimBrush, null, new Point(puddle.X + 16, puddle.Y + 4), 7, 3);
        dc.Pop();
    }
}
