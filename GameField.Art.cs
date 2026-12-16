using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static readonly Brush ArcherClothBrush = CreateCreatureGradient(
        Color.FromRgb(136, 159, 105), Color.FromRgb(37, 68, 48));
    private static readonly Brush ArcherHoodBrush = CreateCreatureGradient(
        Color.FromRgb(106, 132, 84), Color.FromRgb(28, 52, 39));
    private static readonly Brush CharacterSkinBrush = CreateCreatureGradient(
        Color.FromRgb(251, 214, 178), Color.FromRgb(164, 106, 79));
    private static readonly Brush PrincessDressBrush = CreateCreatureGradient(
        Color.FromRgb(215, 175, 232), Color.FromRgb(93, 60, 125));
    private static readonly Brush PrincessHairBrush = CreateCreatureGradient(
        Color.FromRgb(223, 182, 101), Color.FromRgb(104, 68, 39));
    private static readonly Brush GuardSteelBrush = CreateCreatureGradient(
        Color.FromRgb(204, 210, 208), Color.FromRgb(65, 74, 80));
    private static readonly Geometry PrincessSkirt = CreatePolygon(
        new Point(-7, -33), new Point(7, -33), new Point(16, -5),
        new Point(10, -2), new Point(0, -3), new Point(-12, -2), new Point(-16, -6));
    private static readonly Geometry PrincessCrown = CreatePolygon(
        new Point(-6, -58), new Point(-7, -64), new Point(-3, -61), new Point(0, -66),
        new Point(3, -61), new Point(7, -64), new Point(6, -58));
    private static readonly Geometry GuardSpear = CreatePolygon(
        new Point(17, -77), new Point(13, -65), new Point(21, -65));

    private static void DrawPrincess(DrawingContext dc, GameWorld world)
    {
        var phase = world.HasFlag ? world.PrincessWalkPhase : 0;
        var sway = Math.Sin(phase) * 1.2;
        dc.PushTransform(new TranslateTransform(world.FlagX, world.FlagY));
        dc.PushTransform(new ScaleTransform(1.8, 1.8));
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), 18, 6);
        dc.PushTransform(new TranslateTransform(0, -Math.Abs(sway) * 0.6));
        dc.DrawEllipse(PrincessHairBrush, PlayerOutlinePen, new Point(0, -47), 10, 17);
        dc.DrawGeometry(PrincessDressBrush, HeroContourPen, PrincessSkirt);
        dc.DrawRoundedRectangle(PrincessDressBrush, HeroContourPen, new Rect(-7, -41, 14, 15), 4, 4);
        for (var i = -1; i <= 1; i++)
        {
            dc.DrawLine(HeroFoldPen, new Point(i * 3 + 1, -27), new Point(i * 8 + sway + 2, -6));
            dc.DrawLine(CreatureHighlightPen, new Point(i * 3, -27), new Point(i * 8 + sway, -6));
        }
        dc.DrawLine(HeroSeamPen, new Point(-12, -6), new Point(0, -4));
        dc.DrawLine(HeroSeamPen, new Point(0, -4), new Point(12, -6));
        dc.DrawLine(BeltPen, new Point(-7, -29), new Point(7, -29));
        dc.DrawEllipse(GoldBrush, null, new Point(0, -29), 1.5, 1.5);
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawLine(ArmPen, new Point(side * 7, -38), new Point(side * 11 + sway, -24));
            dc.DrawEllipse(PrincessDressBrush, null, new Point(side * 8, -38), 3, 4);
            dc.DrawLine(CreatureHighlightPen, new Point(side * 6, -52), new Point(side * 8, -36));
        }
        dc.DrawEllipse(CharacterSkinBrush, HeroContourPen, new Point(0, -51), 6, 7);
        DrawHeroFaceDetail(dc, world.PrincessFacingX);
        dc.DrawEllipse(PrincessHairBrush, null, new Point(-3, -56), 5, 3);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(-2, -51), 0.7, 0.8);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(2, -51), 0.7, 0.8);
        dc.DrawLine(FaceDetailPen, new Point(-1, -47), new Point(1, -47));
        dc.DrawGeometry(GoldBrush, CreatureFinePen, PrincessCrown);
        dc.DrawEllipse(BurstPowerBrush, null, new Point(0, -61), 1, 1.5);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawCastleGuard(DrawingContext dc, Enemy enemy, double time)
    {
        var swing = enemy.StunTimer > 0 ? 0 : Math.Sin(time * 5 + enemy.X) * 3;
        dc.PushTransform(new TranslateTransform(enemy.X, enemy.Y));
        dc.PushTransform(new ScaleTransform(1.8, 1.8));
        if (enemy.StunTimer > 0) dc.PushOpacity(0.6);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), 18, 6);
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawLine(LegPen, new Point(side * 5, -22), new Point(side * 7, -4 + side * swing));
            dc.DrawLine(BootPen, new Point(side * 7, -4 + side * swing), new Point(side * 10, -3 + side * swing));
            dc.DrawLine(SleevePen, new Point(side * 9, -39), new Point(side * 13, -23));
        }
        dc.DrawGeometry(GuardSteelBrush, HeroContourPen, ArcherTunic);
        dc.DrawGeometry(SteelFacetBrush, null, KnightBreastplateFacet);
        dc.DrawLine(CreatureFinePen, new Point(-8, -31), new Point(8, -31));
        dc.DrawLine(CreatureHighlightPen, new Point(-5, -39), new Point(-5, -24));
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawEllipse(GuardSteelBrush, LeatherEdgePen, new Point(side * 10, -39), 5, 4);
            dc.DrawLine(SteelGlintPen, new Point(side * 7, -40), new Point(side * 12, -39));
            DrawHeroBoot(dc, new Point(side * 7, -4 + side * swing), side, true);
        }
        dc.DrawLine(BeltPen, new Point(-10, -22), new Point(10, -22));
        dc.DrawEllipse(GuardSteelBrush, HeroContourPen, new Point(0, -51), 9, 11);
        dc.DrawRectangle(EyeDarkBrush, null, new Rect(-6, -53, 12, 3));
        dc.DrawLine(CreatureHighlightPen, new Point(0, -59), new Point(0, -43));
        for (var side = -1; side <= 1; side += 2)
            for (var i = 0; i < 3; i++)
                dc.DrawEllipse(FaceDetailBrush, null, new Point(side * 5, -47 + i * 1.6), 0.45, 0.5);
        dc.DrawRoundedRectangle(GuardSteelBrush, HeroContourPen, new Rect(-23, -38, 14, 24), 4, 4);
        dc.DrawLine(CastleTrimPen, new Point(-20, -28), new Point(-12, -28));
        dc.DrawLine(ArrowShaftPen, new Point(17, -10), new Point(17, -68));
        dc.DrawGeometry(ArrowHeadBrush, PlayerOutlinePen, GuardSpear);
        if (enemy.StunTimer > 0) dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static double Clock => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    private static readonly Dictionary<(Landmark, TreeSeason), Drawing> LandmarkCache = [];
    private static readonly Brush StoneShadowBrush = CreateBrush(58, 61, 65);
    private static readonly Brush StoneMortarBrush = CreateBrush(76, 80, 82);
    private static readonly Brush StoneFaceBrush = CreateBrush(142, 145, 140);
    private static readonly Brush StoneSideBrush = CreateBrush(101, 105, 103);
    private static readonly Brush StoneLightBrush = CreateBrush(185, 184, 172);
    private static readonly Brush StoneWeatherBrush = CreateBrush(67, 76, 69, 100);
    private static readonly Brush[] LandmarkStoneBrushes =
    [
        CreateBrush(148, 150, 143), CreateBrush(132, 137, 133),
        CreateBrush(162, 162, 151), CreateBrush(121, 127, 124)
    ];
    private static readonly Pen StoneJointPen = CreatePen(CreateBrush(76, 80, 78, 180), 1);
    private static readonly Pen StoneLightPen = CreatePen(CreateBrush(215, 211, 191, 170), 1);
    private static readonly Brush TowerWindowBrush = CreateBrush(26, 28, 33);
    private static readonly Brush TowerWindowGlowBrush = CreateBrush(213, 162, 80, 170);
    private static readonly Brush CrystalGroundGlowBrush = CreateBrush(152, 100, 235, 35);
    private static readonly Brush CrystalPurpleLightBrush = CreateBrush(199, 157, 241);
    private static readonly Brush CrystalPurpleMidBrush = CreateBrush(146, 93, 195);
    private static readonly Brush CrystalPurpleDarkBrush = CreateBrush(74, 47, 119);
    private static readonly Brush CrystalPurpleCoreBrush = CreateBrush(233, 205, 255, 100);
    private static readonly Brush CrystalVeilBrush = CreateCrystalVeil();
    private static readonly Pen CrystalPurpleEdgePen = CreatePen(CreateBrush(234, 205, 255, 180), 1.3);
    private static readonly Brush PondBankBrush = CreateBrush(91, 98, 70);
    private static readonly Brush PondShallowBrush = CreateBrush(86, 145, 145);
    private static readonly Brush PondDeepBrush = CreateBrush(44, 104, 137);
    private static readonly Brush PondLilyBrush = CreateBrush(77, 132, 72);
    private static readonly Pen PondRipplePen = CreatePen(CreateBrush(172, 221, 214, 125), 1.4);
    private static readonly Brush CoinHighlightBrush = CreateBrush(255, 239, 167);
    private static readonly Pen CoinRimPen = CreatePen(CreateBrush(154, 102, 27), 1);
    private static readonly Brush OrbShadeBrush = CreateBrush(15, 20, 33, 55);
    private static readonly Brush OrbSheenBrush = CreateBrush(255, 255, 255, 80);
    private static readonly Brush ChestDarkBrush = CreateBrush(74, 42, 25);
    private static readonly Brush ChestLightBrush = CreateBrush(164, 105, 55);
    private static readonly Pen ChestGrainPen = CreatePen(CreateBrush(76, 42, 23, 170), 0.8);

    private static void RenderLandmark(DrawingContext dc, Landmark landmark, TreeSeason season)
    {
        var (x, y) = (landmark.X, landmark.Y);
        var seed = unchecked((uint)((long)x * 73856093L) ^ (uint)((long)y * 19349663L) ^
            (uint)landmark.Kind * 83492791u);
        double Next()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return (seed >> 8) / (double)(1 << 24);
        }

        switch (landmark.Kind)
        {
            case LandmarkKind.Tower: DrawStoneTower(dc, x, y, Next); break;
            case LandmarkKind.Obelisk: DrawOverworldCrystal(dc, x, y, Next); break;
            case LandmarkKind.Pond: DrawPond(dc, x, y, Next); break;
            case LandmarkKind.Ruins: DrawRuins(dc, x, y, Next); break;
            case LandmarkKind.Grove:
                for (var i = 0; i < 5; i++)
                {
                    DrawSeasonalTree(dc, GroveTree(landmark, i), season, Next);
                }
                break;
            default: throw new InvalidOperationException($"Unknown static landmark kind: {landmark.Kind}.");
        }
    }

    private static void DrawStoneTower(DrawingContext dc, double x, double y, Func<double> next)
    {
        var height = 184 + next() * 18;
        var top = y - height;
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + 24, y + 6), 70, 24);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y), 43, 18);
        dc.DrawGeometry(StoneSideBrush, PlayerOutlinePen, CreatePolygon(
            new Point(x + 20, top), new Point(x + 34, top - 7),
            new Point(x + 34, y - 10), new Point(x + 20, y)));
        dc.DrawRectangle(StoneMortarBrush, PlayerOutlinePen, new Rect(x - 28, top, 48, height));
        for (var row = 0; row < 12; row++)
        {
            var rowTop = top + row * height / 12;
            var rowHeight = height / 12;
            var offset = row % 2 == 0 ? 0 : 11;
            for (var col = -1; col < 3; col++)
            {
                var left = Math.Max(x - 28, x - 28 + col * 22 + offset);
                var right = Math.Min(x + 20, x - 28 + (col + 1) * 22 + offset);
                if (right - left < 2) continue;
                dc.DrawRectangle(LandmarkStoneBrushes[(int)(next() * LandmarkStoneBrushes.Length)], null,
                    new Rect(left + 0.6, rowTop + 0.7, right - left - 1.2, rowHeight - 1.4));
                if (next() < 0.25)
                    dc.DrawLine(StoneLightPen, new Point(left + 2, rowTop + 2), new Point(right - 2, rowTop + 2));
            }
        }
        dc.DrawGeometry(StoneWeatherBrush, null, CreatePolygon(new Point(x + 8, top),
            new Point(x + 20, top), new Point(x + 20, y), new Point(x + 8, y)));
        for (var i = 0; i < 12; i++)
        {
            var sx = x - 25 + next() * 40;
            var sy = top + 8 + next() * (height - 16);
            dc.DrawEllipse(StoneWeatherBrush, null, new Point(sx, sy), 1 + next() * 3, 1 + next() * 2);
        }
        dc.DrawLine(StoneJointPen, new Point(x - 17, top + 44), new Point(x - 12, top + 54));
        dc.DrawLine(StoneJointPen, new Point(x - 12, top + 54), new Point(x - 16, top + 66));
        dc.DrawRoundedRectangle(TowerWindowBrush, StoneJointPen, new Rect(x - 10, top + 54, 15, 28), 7, 7);
        dc.DrawRectangle(TowerWindowGlowBrush, null, new Rect(x - 5, top + 64, 3, 10));
        dc.DrawLine(StoneJointPen, new Point(x - 11, top + 83), new Point(x + 6, top + 83));
        dc.DrawRoundedRectangle(ChestDarkBrush, PlayerOutlinePen, new Rect(x - 12, y - 37, 19, 37), 9, 6);
        dc.DrawLine(ChestGrainPen, new Point(x - 3, y - 34), new Point(x - 3, y - 2));
        dc.DrawEllipse(GoldBrush, null, new Point(x + 2, y - 16), 1.4, 1.4);
        dc.DrawRectangle(StoneSideBrush, PlayerOutlinePen, new Rect(x - 34, top - 12, 68, 13));
        dc.DrawRectangle(StoneLightBrush, null, new Rect(x - 34, top - 12, 68, 3));
        for (var i = 0; i < 4; i++)
        {
            var bx = x - 34 + i * 18;
            dc.DrawRectangle(StoneFaceBrush, PlayerOutlinePen, new Rect(bx, top - 24, 13, 12));
            dc.DrawLine(StoneLightPen, new Point(bx + 1, top - 23), new Point(bx + 11, top - 23));
        }
        for (var i = 0; i < 6; i++)
        {
            var mx = x - 30 + next() * 60;
            var my = y - next() * 8;
            dc.DrawEllipse(MossBrush, null, new Point(mx, my), 3 + next() * 4, 2);
        }
    }

    private static void DrawOverworldCrystal(DrawingContext dc, double x, double y, Func<double> next)
    {
        dc.DrawEllipse(CrystalGroundGlowBrush, null, new Point(x, y), 100, 35);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x + 14, y + 5), 54, 18);
        for (var i = 0; i < 7; i++)
        {
            var bx = x - 38 + i * 12 + next() * 5;
            var size = 5 + next() * 6;
            dc.DrawEllipse(StoneShadowBrush, null, new Point(bx, y + next() * 5), size, size * 0.5);
            dc.DrawEllipse(StoneFaceBrush, null, new Point(bx - 1, y - 2), size * 0.7, size * 0.3);
        }
        for (var shard = 0; shard < 5; shard++)
        {
            var offset = shard switch { 0 => -30, 1 => 31, 2 => -18, 3 => 19, _ => 0 };
            var h = (shard == 4 ? 225 : 82 + next() * 82) * (0.9 + next() * 0.2);
            var width = shard == 4 ? 23 : 10 + next() * 7;
            var baseX = x + offset;
            var tipX = baseX + (next() - 0.5) * (shard == 4 ? 16 : 26);
            var tip = new Point(tipX, y - h);
            var shoulderLeft = new Point(baseX - width * 0.7, y - h * 0.78);
            var shoulderRight = new Point(baseX + width * 0.7, y - h * 0.78);
            var ridge = new Point(baseX + width * 0.1, y - h * 0.48);
            var foot = new Point(baseX + width * 0.08, y + 3);
            dc.DrawGeometry(CrystalPurpleMidBrush, CaveOutlinePen, CreatePolygon(
                new Point(baseX - width, y), shoulderLeft, tip, shoulderRight, new Point(baseX + width, y), foot));
            dc.DrawGeometry(CrystalPurpleLightBrush, null, CreatePolygon(
                new Point(baseX - width, y), shoulderLeft, tip, ridge, foot));
            dc.DrawGeometry(CrystalPurpleDarkBrush, null, CreatePolygon(
                foot, ridge, tip, shoulderRight, new Point(baseX + width, y)));
            dc.DrawGeometry(CrystalVeilBrush, null, CreatePolygon(
                new Point(baseX - width, y), shoulderLeft, tip, shoulderRight, new Point(baseX + width, y), foot));
            dc.DrawGeometry(CrystalPurpleCoreBrush, null, CreatePolygon(
                new Point(baseX - width * 0.55, y - h * 0.12),
                new Point(baseX - width * 0.35, y - h * 0.68),
                new Point(tipX - width * 0.08, y - h * 0.87),
                new Point(baseX - width * 0.05, y - h * 0.34)));
            dc.DrawLine(CrystalPurpleEdgePen, tip, ridge);
            dc.DrawLine(CrystalPurpleEdgePen, shoulderLeft, new Point(baseX - width * 0.85, y - h * 0.1));
            dc.DrawLine(StoneJointPen, new Point(baseX - width * 0.45, y - h * 0.22),
                new Point(baseX + width * 0.1, y - h * 0.3));
            dc.DrawLine(CrystalPurpleEdgePen, new Point(baseX - width * 0.7, y - h * 0.32),
                new Point(baseX - width * 0.1, y - h * 0.39));
        }
        for (var i = 0; i < 4; i++)
        {
            var sx = x - 32 + next() * 64;
            var sy = y - 25 - next() * 140;
            dc.DrawLine(CrystalPurpleEdgePen, new Point(sx, sy - 3), new Point(sx, sy + 3));
            dc.DrawLine(CrystalPurpleEdgePen, new Point(sx - 3, sy), new Point(sx + 3, sy));
        }
    }

    private static Brush CreateCrystalVeil()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(95, 250, 230, 255), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(5, 194, 146, 255), 0.45));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(70, 38, 17, 81), 1));
        brush.Freeze();
        return brush;
    }

    private static Geometry CreatePondOutline(double x, double y, double radiusX, double radiusY, double phase)
    {
        const int count = 12;
        var points = new Point[count];
        for (var i = 0; i < count; i++)
        {
            var angle = Math.Tau * i / count;
            var variation = 1 + 0.035 * Math.Sin(angle * 3 + phase) + 0.025 * Math.Cos(angle * 5 - phase);
            points[i] = new Point(x + Math.Cos(angle) * radiusX * variation,
                y + Math.Sin(angle) * radiusY * variation);
        }
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point((points[^1].X + points[0].X) / 2,
                (points[^1].Y + points[0].Y) / 2), true, true);
            for (var i = 0; i < count; i++)
            {
                var next = points[(i + 1) % count];
                context.QuadraticBezierTo(points[i],
                    new Point((points[i].X + next.X) / 2, (points[i].Y + next.Y) / 2), true, false);
            }
        }
        geometry.Freeze();
        return geometry;
    }

    private static void DrawPond(DrawingContext dc, double x, double y, Func<double> next)
    {
        var phase = next() * Math.Tau;
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + 6, y + 6), 162, 110);
        dc.DrawGeometry(PondBankBrush, null, CreatePondOutline(x, y, 158, 111, phase));
        dc.DrawGeometry(PondShallowBrush, null, CreatePondOutline(x, y, 149, 103, phase));
        dc.DrawGeometry(PondDeepBrush, null, CreatePondOutline(x + 8, y - 2, 128, 86, phase));
        for (var i = 0; i < 12; i++)
        {
            var angle = Math.Tau * (i + next() * 0.35) / 12;
            var px = x + Math.Cos(angle) * 151;
            var py = y + Math.Sin(angle) * 104;
            var size = 4 + next() * 6;
            dc.DrawEllipse(StoneSideBrush, null, new Point(px, py), size, size * 0.55);
            dc.DrawEllipse(StoneLightBrush, null, new Point(px - 1, py - 1), size * 0.6, size * 0.25);
        }
        for (var i = 0; i < 4; i++)
        {
            var px = x - 80 + next() * 160;
            var py = y - 45 + next() * 90;
            dc.DrawEllipse(null, PondRipplePen, new Point(px, py), 12 + next() * 17, 3 + next() * 3);
            if (i % 2 == 0)
                dc.DrawEllipse(PondLilyBrush, null, new Point(px + 7, py - 5), 7, 3.5);
        }
    }

    private static void DrawRuins(DrawingContext dc, double x, double y, Func<double> next)
    {
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + 12, y + 5), 125, 23);
        for (var i = 0; i < 4; i++)
        {
            var px = x - 90 + i * 60;
            var height = 62 + next() * 60;
            dc.DrawRectangle(StoneShadowBrush, null, new Rect(px - 18, y - 8, 39, 9));
            dc.DrawRectangle(StoneFaceBrush, PlayerOutlinePen, new Rect(px - 13, y - height, 26, height));
            dc.DrawRectangle(StoneSideBrush, null, new Rect(px + 5, y - height, 8, height));
            dc.DrawRectangle(StoneLightBrush, null, new Rect(px - 11, y - height + 1, 3, height - 2));
            for (var row = 1; row * 20 < height; row++)
                dc.DrawLine(StoneJointPen, new Point(px - 12, y - row * 20), new Point(px + 12, y - row * 20));
            dc.DrawGeometry(StoneMortarBrush, null, CreatePolygon(
                new Point(px - 13, y - height), new Point(px - 6, y - height - 4),
                new Point(px + 2, y - height + 2), new Point(px + 13, y - height - 3),
                new Point(px + 13, y - height + 3)));
            dc.DrawLine(StoneJointPen, new Point(px - 3, y - height + 13), new Point(px + 2, y - height + 24));
            dc.DrawLine(StoneJointPen, new Point(px + 2, y - height + 24), new Point(px - 1, y - height + 31));
            dc.DrawEllipse(MossBrush, null, new Point(px - 6, y - 4), 7, 3);
        }
        for (var i = 0; i < 8; i++)
            dc.DrawEllipse(StoneSideBrush, null, new Point(x - 110 + next() * 220, y + next() * 9), 3 + next() * 5, 2.5);
    }

    private static void DrawDetailedChest(DrawingContext dc, double x, double y)
    {
        dc.DrawRoundedRectangle(ChestDarkBrush, PlayerOutlinePen, new Rect(x - 13, y - 22, 26, 18), 3, 3);
        dc.DrawRoundedRectangle(ChestBrush, null, new Rect(x - 11, y - 20, 22, 15), 2, 2);
        dc.DrawRoundedRectangle(ChestLightBrush, null, new Rect(x - 11, y - 22, 22, 7), 3, 3);
        dc.DrawLine(ChestGrainPen, new Point(x - 10, y - 12), new Point(x + 10, y - 12));
        dc.DrawLine(ChestGrainPen, new Point(x - 10, y - 8), new Point(x + 10, y - 8));
        dc.DrawRectangle(GoldBrush, null, new Rect(x - 9, y - 22, 2, 17));
        dc.DrawRectangle(GoldBrush, null, new Rect(x + 7, y - 22, 2, 17));
        dc.DrawLine(BeltPen, new Point(x - 12, y - 15), new Point(x + 12, y - 15));
        dc.DrawRoundedRectangle(GoldBrush, CoinRimPen, new Rect(x - 3, y - 17, 6, 6), 1, 1);
        dc.DrawEllipse(ChestDarkBrush, null, new Point(x, y - 14), 0.8, 1);
    }

    private static readonly Brush FireOuterBrush = CreateBrush(214, 62, 24);
    private static readonly Brush FireMidBrush = CreateBrush(255, 128, 28);
    private static readonly Brush FireInnerBrush = CreateBrush(255, 205, 70);
    private static readonly Brush FireCoreBrush = CreateBrush(255, 247, 200);
    private static readonly Brush FireGlowBrush = CreateBrush(255, 150, 50);
    private static readonly Brush ScorchBrush = CreateBrush(26, 20, 16, 200);
    private static readonly Brush EmberBedBrush = CreateBrush(230, 80, 24, 230);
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
    private static readonly Brush EyeDarkBrush = CreateBrush(14, 14, 18);
    private static readonly Brush SpiderBodyBrush = CreateBrush(42, 30, 40);
    private static readonly Brush SpiderMarkBrush = CreateBrush(176, 40, 48);
    private static readonly Brush SpiderEyeBrush = CreateBrush(255, 70, 60);
    private static readonly Pen SpiderLegPen = CreatePen(CreateBrush(34, 24, 32), 3);
    private static readonly Pen SpiderLegLightPen = CreatePen(CreateBrush(96, 70, 90), 1);
    private static readonly Brush WraithRobeBrush = CreateBrush(120, 150, 210, 200);
    private static readonly Brush WraithDarkBrush = CreateBrush(54, 66, 126, 220);
    private static readonly Brush WraithGlowBrush = CreateTint(150, 190, 255, 90);
    private static readonly Brush WraithEyeBrush = CreateBrush(210, 255, 255);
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

    private static readonly Brush SlimeVolumeBrush = CreateCreatureGradient(
        Color.FromArgb(235, 182, 244, 129), Color.FromArgb(230, 29, 104, 49));
    private static readonly Brush SpiderVolumeBrush = CreateCreatureGradient(
        Color.FromRgb(113, 81, 85), Color.FromRgb(28, 21, 31));
    private static readonly Brush WraithVolumeBrush = CreateCreatureGradient(
        Color.FromArgb(220, 183, 210, 235), Color.FromArgb(190, 48, 65, 123));
    private static readonly Brush GolemVolumeBrush = CreateCreatureGradient(
        Color.FromRgb(177, 166, 145), Color.FromRgb(75, 70, 65));
    private static readonly Brush CreatureShadeBrush = CreateBrush(16, 20, 25, 80);
    private static readonly Brush CreatureHighlightBrush = CreateBrush(255, 242, 214, 75);
    private static readonly Pen CreatureFinePen = CreateRoundPen(CreateBrush(23, 24, 28, 150), 0.8);
    private static readonly Pen CreatureHighlightPen = CreateRoundPen(CreateBrush(244, 222, 200, 100), 0.7);
    private static readonly Pen SpiderHairPen = CreateRoundPen(CreateBrush(174, 136, 124, 150), 0.7);
    private static readonly Geometry SlimeDome = CreateSlimeDome();
    private static readonly Geometry SpiderMark = CreatePolygon(
        new Point(0, -52), new Point(7, -40), new Point(0, -24), new Point(-7, -40));
    private static readonly Geometry GolemTorso = CreatePolygon(
        new Point(-38, -92), new Point(-31, -108), new Point(-12, -112),
        new Point(13, -110), new Point(31, -113), new Point(39, -96),
        new Point(36, -52), new Point(25, -31), new Point(-22, -30), new Point(-39, -43));
    private static readonly Geometry GolemHead = CreatePolygon(
        new Point(-21, -126), new Point(-16, -138), new Point(5, -142),
        new Point(19, -135), new Point(22, -116), new Point(14, -103),
        new Point(-13, -103), new Point(-22, -113));
    private static readonly Geometry GolemArm = CreatePolygon(
        new Point(35, -86), new Point(45, -93), new Point(57, -86),
        new Point(59, -54), new Point(53, -33), new Point(37, -37));
    private static readonly Geometry GolemFist = CreatePolygon(
        new Point(35, -37), new Point(50, -42), new Point(61, -32),
        new Point(60, -21), new Point(50, -16), new Point(37, -20), new Point(32, -28));
    private static readonly Geometry GolemLeg = CreatePolygon(
        new Point(8, -38), new Point(25, -39), new Point(31, -27),
        new Point(30, -5), new Point(24, 0), new Point(6, -1), new Point(4, -14));
    private static readonly Geometry GolemShoulderFacet = CreatePolygon(
        new Point(-37, -91), new Point(-28, -105), new Point(-13, -108),
        new Point(-16, -91), new Point(-29, -80));
    private static readonly Geometry GolemTorsoFacet = CreatePolygon(
        new Point(18, -103), new Point(32, -106), new Point(37, -91),
        new Point(31, -69), new Point(20, -74));
    private static readonly Brush BatVolumeBrush = CreateCreatureGradient(
        Color.FromRgb(148, 105, 117), Color.FromRgb(49, 29, 49));
    private static readonly Brush ScoutVolumeBrush = CreateCreatureGradient(
        Color.FromRgb(127, 185, 171), Color.FromRgb(25, 69, 72));
    private static readonly Brush BatMembraneBrush = CreateCreatureGradient(
        Color.FromRgb(192, 127, 145), Color.FromRgb(81, 43, 69));
    private static readonly Brush ScoutMembraneBrush = CreateCreatureGradient(
        Color.FromRgb(165, 218, 198), Color.FromRgb(45, 106, 105));
    private static readonly Brush EliteMembraneBrush = CreateCreatureGradient(
        Color.FromRgb(231, 173, 101), Color.FromRgb(111, 58, 42));
    private static readonly Brush StunnedVolumeBrush = CreateCreatureGradient(
        Color.FromRgb(191, 205, 217), Color.FromRgb(80, 94, 114));
    private static readonly Brush BatEarBrush = CreateBrush(188, 132, 141);
    private static readonly Brush BatNoseBrush = CreateBrush(42, 27, 38);
    private static readonly Brush BatFangBrush = CreateBrush(232, 224, 201);
    private static readonly Brush ArmorShadowBrush = CreateBrush(71, 66, 72);
    private static readonly Brush ArmorHighlightBrush = CreateBrush(229, 220, 187);
    private static readonly Dictionary<(BatKind Kind, bool Stunned), Drawing> BatWingDrawings = [];
    private static readonly Dictionary<(BatKind Kind, bool Stunned), Drawing> BatBodyDrawings = [];

    private static Drawing BatWingDrawing(BatKind kind, bool stunned)
    {
        var key = (kind, stunned);
        if (BatWingDrawings.TryGetValue(key, out var drawing)) return drawing;
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            var membrane = stunned ? StunnedVolumeBrush : kind switch
            {
                BatKind.Scout => ScoutMembraneBrush,
                BatKind.Elite or BatKind.Boss => EliteMembraneBrush,
                _ => BatMembraneBrush
            };
            dc.DrawGeometry(membrane, PlayerOutlinePen, BatWing);
            dc.DrawGeometry(CreatureHighlightBrush, null, CreatePolygon(
                new Point(6, -40), new Point(24, -52), new Point(17, -39)));
            dc.DrawLine(BatWingBonePen, new Point(3, -40), new Point(27, -54));
            dc.DrawLine(BatWingBonePen, new Point(3, -40), new Point(19, -29));
            dc.DrawLine(BatWingBonePen, new Point(3, -40), new Point(11, -25));
            dc.DrawLine(CreatureHighlightPen, new Point(7, -40), new Point(22, -50));
            dc.DrawLine(CreatureFinePen, new Point(12, -38), new Point(17, -33));
            dc.DrawEllipse(BatFangBrush, null, new Point(27, -54), 1.2, 1);
        }
        group.Freeze();
        return BatWingDrawings[key] = group;
    }

    private static Drawing BatBodyDrawing(BatKind kind, bool stunned)
    {
        var key = (kind, stunned);
        if (BatBodyDrawings.TryGetValue(key, out var drawing)) return drawing;
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            var body = stunned ? StunnedVolumeBrush : kind == BatKind.Scout ? ScoutVolumeBrush : BatVolumeBrush;
            dc.DrawGeometry(body, PlayerOutlinePen, BatEars);
            dc.DrawGeometry(BatEarBrush, null, CreatePolygon(
                new Point(-5, -56), new Point(-2, -54), new Point(-4, -51)));
            dc.DrawGeometry(BatEarBrush, null, CreatePolygon(
                new Point(5, -56), new Point(2, -54), new Point(4, -51)));
            dc.DrawEllipse(body, PlayerOutlinePen, new Point(0, -33), 6, 13);
            dc.DrawEllipse(CreatureShadeBrush, null, new Point(2, -31), 3, 8);
            for (var i = 0; i < 5; i++)
                dc.DrawLine(CreatureHighlightPen, new Point(-3, -40 + i * 3), new Point(-1, -38 + i * 3));
            if (!stunned && kind is (BatKind.Armored or BatKind.Elite or BatKind.Boss))
            {
                dc.DrawRoundedRectangle(ArmorShadowBrush, PlayerOutlinePen, new Rect(-6, -43, 12, 17), 3, 3);
                dc.DrawRoundedRectangle(kind is BatKind.Elite or BatKind.Boss ? GoldBrush : ArmorBrush,
                    null, new Rect(-5, -42, 10, 13), 2, 2);
                dc.DrawLine(CreatureFinePen, new Point(-4, -37), new Point(4, -37));
                dc.DrawLine(CreatureFinePen, new Point(-4, -32), new Point(4, -32));
                dc.DrawLine(CreatureHighlightPen, new Point(-3, -41), new Point(-3, -30));
                dc.DrawEllipse(ArmorHighlightBrush, null, new Point(3, -40), 0.8, 0.8);
            }
            dc.DrawEllipse(body, PlayerOutlinePen, new Point(0, -49), 7, 7);
            if (kind == BatKind.Boss)
            {
                dc.DrawGeometry(BatFangBrush, CreatureFinePen, CreatePolygon(
                    new Point(-5, -54), new Point(-10, -63), new Point(-3, -57)));
                dc.DrawGeometry(BatFangBrush, CreatureFinePen, CreatePolygon(
                    new Point(5, -54), new Point(10, -63), new Point(3, -57)));
            }
            dc.DrawEllipse(BatNoseBrush, null, new Point(0, -46.5), 3, 2);
            dc.DrawEllipse(BatEyeBrush, null, new Point(-3, -50), 1.5, 1.3);
            dc.DrawEllipse(BatEyeBrush, null, new Point(3, -50), 1.5, 1.3);
            dc.DrawEllipse(BatNoseBrush, null, new Point(-3, -50), 0.5, 1);
            dc.DrawEllipse(BatNoseBrush, null, new Point(3, -50), 0.5, 1);
            dc.DrawLine(CreatureFinePen, new Point(-2, -44), new Point(2, -44));
            dc.DrawEllipse(BatFangBrush, null, new Point(-2, -43.5), 0.7, 1.2);
            dc.DrawEllipse(BatFangBrush, null, new Point(2, -43.5), 0.7, 1.2);
            dc.DrawLine(BatWingBonePen, new Point(-3, -21), new Point(-4, -17));
            dc.DrawLine(BatWingBonePen, new Point(3, -21), new Point(4, -17));
            dc.DrawLine(CreatureFinePen, new Point(-5, -17), new Point(-3, -16));
            dc.DrawLine(CreatureFinePen, new Point(5, -17), new Point(3, -16));
        }
        group.Freeze();
        return BatBodyDrawings[key] = group;
    }

    private static Brush CreateCreatureGradient(Color light, Color dark)
    {
        var brush = new RadialGradientBrush(light, dark)
        {
            GradientOrigin = new Point(0.3, 0.2),
            Center = new Point(0.5, 0.45),
            RadiusX = 0.8,
            RadiusY = 0.8
        };
        brush.Freeze();
        return brush;
    }

    private static Geometry CreateSlimeDome()
    {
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
        return dome;
    }

    internal IReadOnlyList<Enemy> EnemyKinds =>
        _surface.Enemies.GroupBy(e => (e.Kind, e.Form)).Select(g => g.First()).OrderBy(e => e.Kind == BatKind.Boss).ThenBy(e => e.Form).ToList();

    internal void Resume()
    {
        _paused = false;
        _lastFrameTimestamp = Stopwatch.GetTimestamp();
        if (IsLoaded && _windowActive)
        {
            StartFrames();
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
        dc.DrawGeometry(SlimeVolumeBrush, PlayerOutlinePen, SlimeDome);
        dc.DrawEllipse(SlimeDarkBrush, null, new Point(2, -17), 11, 8);
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(1, -19), 7, 5);
        for (var i = 0; i < 7; i++)
        {
            var bx = -18 + (i * 13 % 37);
            var by = -12 - (i * 17 % 35);
            dc.DrawEllipse(null, CreatureHighlightPen, new Point(bx, by), 2 + i % 2, 2 + i % 2);
        }
        dc.DrawEllipse(GlossBrush, null, new Point(-12, -44), 7, 3);
        dc.DrawEllipse(CreatureHighlightBrush, null, new Point(-18, -38), 3, 6);
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(-9, -34), 4, 3.5);
        dc.DrawEllipse(SlimeCoreBrush, null, new Point(9, -34), 4, 3.5);
        dc.DrawEllipse(EyeDarkBrush, null, new Point(-9, -34), 1.2, 3);
        dc.DrawEllipse(EyeDarkBrush, null, new Point(9, -34), 1.2, 3);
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
                dc.DrawEllipse(SpiderBodyBrush, null, knee, 2.5, 2.5);
                var middle = new Point((knee.X + foot.X) / 2, (knee.Y + foot.Y) / 2);
                dc.DrawLine(SpiderHairPen, middle, new Point(middle.X + side * 4, middle.Y - 4));
            }
        }
        dc.DrawEllipse(SpiderVolumeBrush, PlayerOutlinePen, new Point(0, -20), 15, 12);
        dc.DrawEllipse(SpiderVolumeBrush, PlayerOutlinePen, new Point(0, -36), 17, 20);
        dc.DrawGeometry(SpiderMarkBrush, CreatureFinePen, SpiderMark);
        for (var i = 0; i < 5; i++)
        {
            var yy = -49 + i * 5;
            dc.DrawLine(SpiderHairPen, new Point(-13, yy), new Point(-17, yy - 3));
            dc.DrawLine(SpiderHairPen, new Point(13, yy), new Point(17, yy - 3));
        }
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
        dc.DrawGeometry(WraithVolumeBrush, PlayerOutlinePen, robe);
        dc.DrawLine(CreatureHighlightPen, new Point(-18, -34), new Point(-24, 2));
        dc.DrawLine(CreatureFinePen, new Point(-12, -27), new Point(-16, 8));
        dc.DrawLine(CreatureHighlightPen, new Point(18, -34), new Point(24, 2));
        dc.DrawLine(CreatureFinePen, new Point(12, -27), new Point(16, 8));
        dc.DrawEllipse(WraithDarkBrush, null, new Point(0, -44), 13, 16);
        dc.DrawEllipse(CreatureShadeBrush, null, new Point(0, -42), 8, 11);
        dc.DrawEllipse(WraithEyeBrush, null, new Point(-5, -45), 2.6, 3.6);
        dc.DrawEllipse(WraithEyeBrush, null, new Point(5, -45), 2.6, 3.6);
        dc.DrawEllipse(WraithGlowBrush, null, new Point(-5, -45), 5, 5);
        dc.DrawEllipse(WraithGlowBrush, null, new Point(5, -45), 5, 5);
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
        for (var side = -1; side <= 1; side += 2)
        {
            dc.PushTransform(new ScaleTransform(side, 1));
            dc.PushTransform(new TranslateTransform(0, -side * walk));
            dc.DrawGeometry(GolemDarkBrush, PlayerOutlinePen, GolemLeg);
            dc.DrawLine(CreatureHighlightPen, new Point(9, -31), new Point(10, -7));
            dc.DrawLine(CreatureFinePen, new Point(9, -9), new Point(26, -8));
            dc.Pop();
            dc.PushTransform(new TranslateTransform(0, -rise));
            dc.DrawGeometry(GolemVolumeBrush, PlayerOutlinePen, GolemArm);
            dc.DrawGeometry(GolemDarkBrush, PlayerOutlinePen, GolemFist);
            dc.DrawLine(CreatureHighlightPen, new Point(39, -79), new Point(48, -85));
            dc.DrawLine(CreatureFinePen, new Point(42, -35), new Point(46, -23));
            dc.DrawLine(CreatureFinePen, new Point(51, -36), new Point(55, -25));
            dc.Pop();
            dc.Pop();
        }
        dc.DrawGeometry(GolemVolumeBrush, PlayerOutlinePen, GolemTorso);
        dc.DrawGeometry(CreatureHighlightBrush, null, GolemShoulderFacet);
        dc.DrawGeometry(CreatureShadeBrush, null, GolemTorsoFacet);
        dc.DrawEllipse(GolemLightBrush, null, new Point(-18, -92), 16, 11);
        dc.DrawEllipse(GolemDarkBrush, null, new Point(20, -52), 15, 11);
        dc.DrawEllipse(GolemMossBrush, null, new Point(-24, -108), 18, 5);
        dc.DrawEllipse(GolemMossBrush, null, new Point(26, -34), 9, 3.5);
        dc.DrawLine(CreatureFinePen, new Point(-33, -70), new Point(-22, -66));
        dc.DrawLine(CreatureFinePen, new Point(-22, -66), new Point(-26, -53));
        dc.DrawLine(CreatureHighlightPen, new Point(-35, -82), new Point(-29, -101));
        dc.DrawLine(CreatureFinePen, new Point(27, -102), new Point(19, -94));
        dc.DrawLine(CreatureFinePen, new Point(19, -94), new Point(29, -83));
        dc.DrawEllipse(CreatureShadeBrush, null, new Point(29, -60), 4, 2);
        dc.DrawEllipse(CreatureHighlightBrush, null, new Point(-28, -91), 3, 1.5);
        // Glowing fissures.
        var glow = 0.55 + 0.45 * Math.Max(Math.Sin(time * 2), charge);
        dc.PushOpacity(Math.Min(1, glow));
        dc.DrawLine(GolemCrackPen, new Point(-6, -100), new Point(-12, -78));
        dc.DrawLine(GolemCrackPen, new Point(-12, -78), new Point(2, -62));
        dc.DrawLine(GolemCrackPen, new Point(2, -62), new Point(-4, -42));
        dc.DrawLine(GolemCrackPen, new Point(20, -90), new Point(14, -72));
        dc.Pop();
        // Head.
        dc.DrawGeometry(GolemVolumeBrush, PlayerOutlinePen, GolemHead);
        dc.DrawEllipse(GolemLightBrush, null, new Point(-8, -132), 8, 4);
        dc.DrawEllipse(CreatureShadeBrush, null, new Point(-8, -122), 6, 5);
        dc.DrawEllipse(CreatureShadeBrush, null, new Point(8, -122), 6, 5);
        dc.DrawLine(CreatureFinePen, new Point(-18, -128), new Point(-3, -125));
        dc.DrawLine(CreatureFinePen, new Point(3, -125), new Point(18, -128));
        dc.DrawLine(CreatureFinePen, new Point(-11, -109), new Point(1, -113));
        dc.DrawLine(CreatureFinePen, new Point(1, -113), new Point(11, -108));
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
