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
    private static readonly Pen EncounterArtPen = CreatePen(CreateBrush(20, 33, 35), 3);
    private static readonly Pen EncounterArtGoldPen = CreatePen(CreateBrush(229, 203, 131), 3);
    private static readonly Drawing[] EncounterArt = Enum.GetValues<EncounterKind>()
        .Select(kind => CreateEncounterArt(kind, false)).ToArray();
    private static readonly Drawing RescuedPrisonerArt = CreateEncounterArt(EncounterKind.Prisoner, true);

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
                ? RescuedPrisonerArt : EncounterArt[(int)encounter.Kind]);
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

    private void DrawEncounterStatus(DrawingContext dc, double width, double height)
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
        if (selected is null) return;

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
            MaxTextWidth = Math.Max(150, Math.Min(460, width - 48))
        };
        var x = (width - text.MaxTextWidth) / 2;
        var top = _alertTimer > 0 && _world.Level % 5 == 0 ? 105 : 70;
        var y = Math.Min(top, Math.Max(8, height - text.Height - 34));
        dc.DrawRoundedRectangle(EncounterPanelBrush, MarkerBorderPen,
            new Rect(x - 10, y - 7, text.MaxTextWidth + 20, text.Height + 19), 7, 7);
        dc.DrawText(text, new Point(x, y));
        if (selected.Active && selected.IsTimed && inside)
        {
            var barWidth = text.MaxTextWidth * Math.Clamp(selected.Progress / selected.RequiredTime, 0, 1);
            if (barWidth > 0)
                dc.DrawRectangle(EncounterProgressBrush, null, new Rect(x, y + text.Height + 3, barWidth, 3));
        }
    }

    private static Drawing CreateEncounterArt(EncounterKind kind, bool rescued)
    {
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawEllipse(Brushes.Black, null, new Point(0, 5), 56, 18);
            dc.DrawEllipse(Brushes.DarkSlateGray, EncounterArtPen, new Point(0, 0), 52, 23);
            dc.DrawEllipse(Brushes.Teal, null, new Point(0, -2), 42, 16);
            switch (kind)
            {
                case EncounterKind.Survival:
                    dc.DrawRectangle(Brushes.SaddleBrown, EncounterArtPen, new Rect(-23, -100, 46, 90));
                    dc.DrawRectangle(Brushes.SlateGray, EncounterArtPen, new Rect(-35, -110, 70, 30));
                    for (var i = 0; i < 3; i++)
                        dc.DrawRectangle(Brushes.LightSlateGray, EncounterArtPen, new Rect(-33 + 24 * i, -122, 18, 15));
                    dc.DrawLine(EncounterArtGoldPen, new Point(4, -105), new Point(4, -156));
                    dc.DrawGeometry(Brushes.OrangeRed, null, CreatePolygon(new Point(5, -153),
                        new Point(41, -143), new Point(5, -132)));
                    dc.DrawRoundedRectangle(Brushes.Black, null, new Rect(-9, -64, 18, 42), 8, 8);
                    break;
                case EncounterKind.Prisoner:
                    if (!rescued)
                        dc.DrawRoundedRectangle(Brushes.SlateGray, EncounterArtPen, new Rect(-29, -85, 58, 76), 5, 5);
                    dc.DrawEllipse(Brushes.BurlyWood, null, new Point(0, -65), 10, 12);
                    dc.DrawRoundedRectangle(Brushes.SandyBrown, null, new Rect(-12, -51, 24, 35), 5, 5);
                    if (rescued)
                    {
                        dc.DrawLine(EncounterArtPen, new Point(-7, -16), new Point(-9, -4));
                        dc.DrawLine(EncounterArtPen, new Point(7, -16), new Point(9, -4));
                    }
                    else
                    {
                        for (var i = -1; i <= 1; i++)
                            dc.DrawLine(EncounterArtPen, new Point(i * 16, -80), new Point(i * 16, -12));
                        dc.DrawLine(EncounterArtPen, new Point(-28, -34), new Point(28, -34));
                    }
                    break;
                case EncounterKind.Shrine:
                    dc.DrawRoundedRectangle(Brushes.SlateGray, EncounterArtPen, new Rect(-35, -25, 70, 20), 4, 4);
                    dc.DrawGeometry(Brushes.DarkSlateBlue, EncounterArtPen, CreatePolygon(
                        new Point(-20, -25), new Point(-15, -90), new Point(0, -112),
                        new Point(15, -90), new Point(20, -25)));
                    dc.DrawGeometry(Brushes.MediumPurple, EncounterArtGoldPen, CreatePolygon(
                        new Point(0, -88), new Point(12, -67), new Point(0, -46), new Point(-12, -67)));
                    break;
                case EncounterKind.Treasure:
                    dc.DrawRoundedRectangle(Brushes.SaddleBrown, EncounterArtPen, new Rect(-32, -48, 64, 40), 6, 6);
                    dc.DrawRoundedRectangle(Brushes.Peru, EncounterArtPen, new Rect(-34, -60, 68, 23), 9, 9);
                    dc.DrawLine(EncounterArtGoldPen, new Point(-18, -57), new Point(-18, -10));
                    dc.DrawLine(EncounterArtGoldPen, new Point(18, -57), new Point(18, -10));
                    dc.DrawRoundedRectangle(Brushes.Gold, EncounterArtPen, new Rect(-5, -40, 10, 13), 2, 2);
                    break;
            }
        }
        group.Freeze();
        return group;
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
