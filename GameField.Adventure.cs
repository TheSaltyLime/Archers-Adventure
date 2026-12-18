using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static readonly Typeface AdventureTypeface = new("Segoe UI");
    private readonly FrameDiagnostics _diagnostics = new();
    private string _diagnosticText = "";
    private double _diagnosticRefresh;
    private readonly SimulationClock _simulationClock = new();
    private static readonly Brush EncounterAreaFill = CreateBrush(56, 205, 198, 22);
    private static readonly Pen EncounterAreaPen = CreatePen(CreateBrush(111, 240, 218, 180), 5);
    private static readonly Brush EncounterOutOfBoundsFill = CreateBrush(226, 116, 73, 20);
    private static readonly Pen EncounterOutOfBoundsPen = CreatePen(CreateBrush(255, 167, 107, 200), 5);
    private static readonly Brush EncounterPanelBrush = CreateBrush(11, 25, 30, 235);
    private static readonly Brush EncounterProgressBrush = CreateBrush(85, 219, 190);
    private static readonly Pen EncounterIronPen = CreateRoundPen(CreateBrush(56, 65, 69), 4);
    private static readonly Pen EncounterIronLightPen = CreateRoundPen(CreateBrush(188, 195, 183, 190), 1);
    private static readonly Pen EncounterRunePen = CreateRoundPen(CreateBrush(223, 186, 255), 2);
    private static readonly Pen PrisonerSleevePen = CreateRoundPen(CreateBrush(130, 109, 81), 6);
    private static readonly Brush PrisonerTunicBrush = CreateCreatureGradient(
        Color.FromRgb(188, 157, 111), Color.FromRgb(83, 75, 62));
    private static readonly Brush PrisonerHairBrush = CreateCreatureGradient(
        Color.FromRgb(114, 80, 52), Color.FromRgb(48, 34, 28));
    private static readonly Brush EncounterFlagBrush = CreateCreatureGradient(
        Color.FromRgb(211, 110, 75), Color.FromRgb(106, 34, 38));
    private static readonly Lazy<Drawing[]> EncounterArt = new(() => Enum.GetValues<EncounterKind>()
        .Select(kind => CreateEncounterArt(kind, false)).ToArray());
    private static readonly Lazy<Drawing> RescuedPrisonerArt = new(() => CreateEncounterArt(EncounterKind.Prisoner, true));

    private void AdventureText(DrawingContext dc, string text, Point position, Brush brush, double size = 16) =>
        dc.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            AdventureTypeface, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip), position);

    private void DrawEncounters(DrawingContext dc, double left, double top, double right, double bottom)
    {
        foreach (var encounter in _world.Encounters)
        {
            if (encounter.Complete || encounter.X < left || encounter.X > right ||
                encounter.Y < top || encounter.Y > bottom) continue;
            var point = new Point(encounter.X, encounter.Y);
            dc.PushTransform(new TranslateTransform(point.X, point.Y));
            dc.DrawDrawing(encounter.Kind == EncounterKind.Prisoner && encounter.Active
                ? RescuedPrisonerArt.Value : EncounterArt.Value[(int)encounter.Kind]);
            dc.Pop();
        }
    }

    private void DrawEncounterAreas(DrawingContext dc, double left, double top, double right, double bottom)
    {
        const double radius = GameWorld.EncounterDefenseRadius;
        foreach (var encounter in _world.Encounters)
        {
            if (!encounter.Active || encounter.Complete || !encounter.IsTimed ||
                encounter.X + radius < left || encounter.X - radius > right ||
                encounter.Y + radius < top || encounter.Y - radius > bottom) continue;
            var dx = _world.PlayerX - encounter.X;
            var dy = _world.PlayerY - encounter.Y;
            var inside = dx * dx + dy * dy <= radius * radius;
            dc.DrawEllipse(inside ? EncounterAreaFill : EncounterOutOfBoundsFill,
                inside ? EncounterAreaPen : EncounterOutOfBoundsPen,
                new Point(encounter.X, encounter.Y), radius, radius);
        }
    }

    private Rect DrawEncounterStatus(DrawingContext dc, double width, double height)
    {
        Encounter? selected = null;
        var best = double.PositiveInfinity;
        var activeCount = 0;
        foreach (var encounter in _world.Encounters)
        {
            if (encounter.Complete) continue;
            var dx = _world.PlayerX - encounter.X;
            var dy = _world.PlayerY - encounter.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (encounter.Active)
            {
                activeCount++;
                if (selected is not { Active: true } || distance < best)
                {
                    selected = encounter;
                    best = distance;
                }
            }
            else if (selected is not { Active: true } && distance <= 400 && distance < best)
            {
                selected = encounter;
                best = distance;
            }
        }
        if (selected is null) return Rect.Empty;

        var inside = best <= GameWorld.EncounterDefenseRadius;
        var heading = selected.Active ? $"{selected.Name}  -  IN PROGRESS" : selected.Name;
        var instructions = selected.Active && selected.IsTimed && !inside
            ? "OUTSIDE THE AREA - return inside the glowing boundary to restart the timer."
            : selected.Instructions;
        var prompt = selected.Active
            ? selected.IsTimed
                ? inside
                    ? $"Stay inside the glowing boundary. {Math.Max(0, selected.RequiredTime - selected.Progress):0.0}s remaining."
                    : "The timer restarts when you return."
                : best >= 600 ? "The prisoner is waiting. Return closer to lead them home." :
                    "Keep the prisoner nearby and lead them to the blue home."
            : (best <= GameWorld.EncounterInteractionRadius
                ? $"Press {_world.Progress.Settings.Binding(InputAction.Interact)} to begin."
                : $"Move closer, then press {_world.Progress.Settings.Binding(InputAction.Interact)} to begin.") +
                (selected.IsTimed ? " Leaving resets the timer; being caught cancels it." : "");
        if (activeCount > 1) prompt += $"  ({activeCount - 1} other active)";
        var text = new FormattedText($"{heading}\n{instructions}\n{prompt}", CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, HudTypeface, 13, Brushes.White,
            VisualTreeHelper.GetDpi(this).PixelsPerDip)
        {
            MaxTextWidth = selected.Active
                ? Math.Max(1, Math.Min(340, width - 44))
                : Math.Max(150, Math.Min(460, width - 48))
        };
        var x = selected.Active ? Math.Max(10, width - text.MaxTextWidth - 22) :
            (width - text.MaxTextWidth) / 2;
        var top = _alertTimer > 0 && _world.Level % 5 == 0 ? 105 : 70;
        var y = selected.Active ? Math.Max(7, height - text.Height - 24) :
            Math.Min(top, Math.Max(8, height - text.Height - 34));
        var bounds = new Rect(x - 10, y - 7, text.MaxTextWidth + 20, text.Height + 19);
        dc.DrawRoundedRectangle(EncounterPanelBrush, MarkerBorderPen,
            bounds, 7, 7);
        dc.DrawText(text, new Point(x, y));
        if (selected.Active && selected.IsTimed && inside)
        {
            var barWidth = text.MaxTextWidth * Math.Clamp(selected.Progress / selected.RequiredTime, 0, 1);
            if (barWidth > 0)
                dc.DrawRectangle(EncounterProgressBrush, null, new Rect(x, y + text.Height + 3, barWidth, 3));
        }
        return selected.Active ? bounds : Rect.Empty;
    }

    private static Drawing CreateEncounterArt(EncounterKind kind, bool rescued)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            switch (kind)
            {
                case EncounterKind.Survival:
                    var random = new Random(137);
                    dc.PushTransform(new ScaleTransform(.8, .8));
                    DrawStoneTower(dc, 0, 0, random.NextDouble);
                    dc.Pop();
                    dc.DrawLine(ArrowShaftPen, new Point(4, -168), new Point(4, -219));
                    dc.DrawEllipse(GoldBrush, CoinRimPen, new Point(4, -220), 3, 3);
                    dc.DrawGeometry(EncounterFlagBrush, LeatherEdgePen, CreatePolygon(
                        new Point(5, -216), new Point(38, -211), new Point(31, -200),
                        new Point(39, -190), new Point(5, -195)));
                    dc.DrawLine(HeroSeamPen, new Point(8, -212), new Point(30, -208));
                    dc.DrawGeometry(GoldBrush, null, CreatePolygon(
                        new Point(15, -208), new Point(20, -202), new Point(15, -197), new Point(10, -202)));
                    break;
                case EncounterKind.Prisoner:
                    if (!rescued)
                    {
                        dc.DrawEllipse(SoftShadowBrush, null, new Point(9, 4), 52, 17);
                        dc.DrawRoundedRectangle(StoneSideBrush, PlayerOutlinePen, new Rect(-39, -13, 78, 15), 4, 4);
                        dc.DrawRoundedRectangle(StoneFaceBrush, null, new Rect(-35, -13, 70, 6), 2, 2);
                        dc.DrawRoundedRectangle(StoneShadowBrush, PlayerOutlinePen, new Rect(-35, -111, 70, 102), 12, 12);
                    }
                    DrawEncounterPrisoner(dc);
                    if (!rescued)
                    {
                        for (var i = -2; i <= 2; i++)
                        {
                            var x = i * 15;
                            dc.DrawLine(EncounterIronPen, new Point(x, -103), new Point(x, -12));
                            dc.DrawLine(EncounterIronLightPen, new Point(x - 1, -101), new Point(x - 1, -14));
                        }
                        foreach (var y in new[] { -101, -68, -16 })
                        {
                            dc.DrawLine(EncounterIronPen, new Point(-34, y), new Point(34, y));
                            for (var i = -2; i <= 2; i++)
                                dc.DrawEllipse(GoldBrush, CoinRimPen, new Point(i * 15, y), 1.8, 1.8);
                        }
                        dc.DrawRoundedRectangle(HeroLeatherBrush, LeatherEdgePen, new Rect(8, -61, 13, 16), 3, 3);
                        dc.DrawEllipse(GoldBrush, CoinRimPen, new Point(14.5, -54), 2, 2.5);
                    }
                    break;
                case EncounterKind.Shrine:
                    DrawEncounterShrine(dc);
                    break;
                case EncounterKind.Treasure:
                    DrawEncounterTreasure(dc);
                    break;
            }
        }
        group.Freeze();
        return group;
    }

    private static void DrawEncounterPrisoner(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(1.55, 1.55));
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), 18, 6);
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawLine(LegPen, new Point(side * 5, -23), new Point(side * 7, -4));
            DrawHeroBoot(dc, new Point(side * 7, -4), side, false);
            dc.DrawLine(PrisonerSleevePen, new Point(side * 8, -39), new Point(side * 13, -25));
            dc.DrawLine(HeroSeamPen, new Point(side * 9, -38), new Point(side * 12, -28));
            dc.DrawEllipse(CharacterSkinBrush, HeroContourPen, new Point(side * 13, -24), 2.8, 3);
        }
        dc.DrawGeometry(PrisonerTunicBrush, HeroContourPen, ArcherTunic);
        dc.DrawGeometry(ClothShadeBrush, null, KnightBreastplateFacet);
        dc.DrawLine(HeroSeamPen, new Point(-7, -39), new Point(0, -32));
        dc.DrawLine(HeroSeamPen, new Point(7, -39), new Point(0, -32));
        for (var i = -1; i <= 1; i++)
            dc.DrawLine(HeroFoldPen, new Point(i * 4, -31), new Point(i * 6, -23));
        dc.DrawLine(BeltPen, new Point(-9, -22), new Point(9, -22));
        dc.DrawRectangle(BuckleBrush, null, new Rect(-2, -24, 4, 4));
        dc.DrawEllipse(PrisonerHairBrush, HeroContourPen, new Point(0, -52), 9, 11);
        dc.DrawEllipse(CharacterSkinBrush, HeroContourPen, new Point(0, -51), 6, 7);
        DrawHeroFaceDetail(dc, 0);
        dc.DrawEllipse(PrisonerHairBrush, null, new Point(-2, -57), 6, 3);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(-2, -51), .7, .8);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(2, -51), .7, .8);
        dc.DrawLine(FaceDetailPen, new Point(-1, -47), new Point(1, -47));
        dc.Pop();
    }

    private static void DrawEncounterShrine(DrawingContext dc)
    {
        dc.DrawEllipse(CrystalGroundGlowBrush, null, new Point(0, 0), 90, 30);
        dc.DrawEllipse(SoftShadowBrush, null, new Point(10, 4), 64, 19);
        dc.DrawGeometry(StoneShadowBrush, PlayerOutlinePen, CreatePolygon(
            new Point(-48, -12), new Point(-38, -25), new Point(35, -25),
            new Point(50, -12), new Point(41, 0), new Point(-40, 0)));
        dc.DrawGeometry(StoneFaceBrush, StoneJointPen, CreatePolygon(
            new Point(-42, -14), new Point(-33, -22), new Point(31, -22),
            new Point(42, -14), new Point(34, -8), new Point(-34, -8)));
        dc.DrawGeometry(StoneSideBrush, PlayerOutlinePen, CreatePolygon(
            new Point(-24, -23), new Point(-22, -113), new Point(0, -139),
            new Point(23, -113), new Point(26, -23)));
        dc.DrawGeometry(StoneFaceBrush, null, CreatePolygon(
            new Point(-20, -25), new Point(-18, -111), new Point(0, -132),
            new Point(1, -27)));
        dc.DrawGeometry(StoneWeatherBrush, null, CreatePolygon(
            new Point(3, -126), new Point(19, -109), new Point(21, -28), new Point(9, -24)));
        dc.DrawLine(StoneLightPen, new Point(-18, -105), new Point(-18, -34));
        dc.DrawLine(StoneJointPen, new Point(9, -40), new Point(16, -51));
        dc.DrawLine(StoneJointPen, new Point(16, -51), new Point(12, -60));
        dc.DrawLine(StoneJointPen, new Point(-20, -39), new Point(-14, -45));
        dc.DrawLine(StoneJointPen, new Point(-14, -45), new Point(-16, -51));
        dc.DrawEllipse(CrystalGroundGlowBrush, null, new Point(0, -82), 37, 46);
        dc.DrawGeometry(CrystalPurpleDarkBrush, PlayerOutlinePen, CreatePolygon(
            new Point(0, -120), new Point(17, -84), new Point(0, -48), new Point(-17, -84)));
        dc.DrawGeometry(CrystalPurpleLightBrush, null, CreatePolygon(
            new Point(0, -115), new Point(-13, -84), new Point(0, -55), new Point(-2, -85)));
        dc.DrawGeometry(CrystalPurpleMidBrush, null, CreatePolygon(
            new Point(0, -115), new Point(13, -84), new Point(0, -55), new Point(-2, -85)));
        dc.DrawLine(CrystalPurpleEdgePen, new Point(0, -114), new Point(-2, -85));
        dc.DrawLine(EncounterRunePen, new Point(-6, -84), new Point(0, -94));
        dc.DrawLine(EncounterRunePen, new Point(0, -94), new Point(6, -84));
        dc.DrawLine(EncounterRunePen, new Point(6, -84), new Point(0, -73));
        dc.DrawLine(EncounterRunePen, new Point(0, -73), new Point(-6, -84));
        for (var side = -1; side <= 1; side += 2)
        {
            dc.DrawEllipse(StoneShadowBrush, PlayerOutlinePen, new Point(side * 37, -11), 9, 5);
            dc.DrawEllipse(CrystalPurpleLightBrush, null, new Point(side * 37, -15), 3, 5);
        }
    }

    private static void DrawEncounterTreasure(DrawingContext dc)
    {
        dc.DrawEllipse(SoftShadowBrush, null, new Point(5, 5), 67, 22);
        dc.DrawEllipse(ChestDarkBrush, null, new Point(0, 0), 49, 18);
        dc.DrawEllipse(ChestBrush, null, new Point(-4, -3), 43, 13);
        for (var i = 0; i < 8; i++)
        {
            var x = -44 + i * 12;
            var y = 4 + (i % 3 - 1) * 3;
            dc.DrawEllipse(StoneSideBrush, StoneJointPen, new Point(x, y), 5 + i % 3, 3);
            dc.DrawLine(StoneLightPen, new Point(x - 3, y - 1), new Point(x + 2, y - 2));
        }
        dc.PushTransform(new TranslateTransform(0, -4));
        dc.PushTransform(new ScaleTransform(2.2, 2.2));
        DrawDetailedChest(dc, 0, 0);
        dc.Pop();
        dc.Pop();
        dc.DrawLine(ArrowShaftPen, new Point(37, -7), new Point(54, -67));
        dc.DrawLine(HeroSeamPen, new Point(38, -8), new Point(55, -65));
        dc.DrawEllipse(null, EncounterIronPen, new Point(55, -71), 7, 7);
        dc.DrawGeometry(GuardSteelBrush, LeatherEdgePen, CreatePolygon(
            new Point(33, -12), new Point(41, -9), new Point(40, 0),
            new Point(34, 6), new Point(28, -1)));
        dc.DrawLine(SteelGlintPen, new Point(33, -8), new Point(32, 0));
        dc.DrawEllipse(GoldBrush, CoinRimPen, new Point(-40, -7), 5, 3);
        dc.DrawEllipse(CoinHighlightBrush, null, new Point(-42, -8), 1.5, .8);
    }

    private void DrawAdventureStatus(DrawingContext dc, double height)
    {
        AdventureText(dc, $"{_world.Progress.Settings.Binding(InputAction.Defense)}: {_world.DefenseName} " +
            (_world.DefenseCooldown > 0 ? $"{_world.DefenseCooldown:0.0}s" : "READY"),
            new Point(14, height - 64), Brushes.LightCyan, 12);
        if (_world.DefenseRemaining > 0)
        {
            AdventureText(dc, _world.DefenseName.ToUpperInvariant(), new Point(14, height - 84), Brushes.Gold);
        }
    }

    private void DrawBossWarnings(DrawingContext dc)
    {
        foreach (var boss in _world.Enemies)
        {
            if (boss.Defeated || !boss.HasStomp || boss.SpecialCharge <= 0) continue;
            var origin = new Point(boss.X, boss.Y);
            var target = new Point(boss.SpecialAimX, boss.SpecialAimY);
            dc.DrawEllipse(null, BossChargePen, origin, 320, 320 * GameWorld.DepthScale);
            dc.DrawLine(BossChargePen, origin, target);
            dc.DrawEllipse(null, BossChargePen, target, 140, 140 * GameWorld.DepthScale);
            AdventureText(dc, "MOVE OUT OF THE MARKER", target + new Vector(-120, -100), Brushes.OrangeRed);
        }
    }
}
