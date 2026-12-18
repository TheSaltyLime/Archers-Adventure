using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static readonly Brush[] ArmorBrushes =
    [
        CreateCreatureGradient(Color.FromRgb(194, 203, 218), Color.FromRgb(68, 81, 104)),
        CreateCreatureGradient(Color.FromRgb(146, 182, 109), Color.FromRgb(54, 83, 54)),
        CreateCreatureGradient(Color.FromRgb(205, 127, 93), Color.FromRgb(100, 44, 44)),
        CreateCreatureGradient(Color.FromRgb(178, 135, 223), Color.FromRgb(71, 43, 112))
    ];
    private static readonly Pen ArmorLootPen = CreatePen(CreateBrush(229, 203, 131), 2);
    private static readonly Geometry[] ArmorLootShapes =
    [
        CreatePolygon(new Point(-8, 6), new Point(-8, -3), new Point(-4, -8), new Point(4, -8),
            new Point(8, -3), new Point(8, 6), new Point(4, 6), new Point(4, -1), new Point(-4, -1), new Point(-4, 6)),
        CreatePolygon(new Point(-4, -8), new Point(-10, -5), new Point(-8, 0), new Point(-5, -2),
            new Point(-5, 8), new Point(5, 8), new Point(5, -2), new Point(8, 0), new Point(10, -5), new Point(4, -8)),
        CreatePolygon(new Point(-6, 8), new Point(-7, -1), new Point(-4, -1), new Point(-4, -8),
            new Point(3, -8), new Point(4, -1), new Point(7, -3), new Point(8, 0), new Point(4, 8)),
        CreatePolygon(new Point(-6, -8), new Point(3, -8), new Point(3, 2), new Point(9, 4),
            new Point(9, 8), new Point(-6, 8))
    ];
    private string? _armorNotice;
    private double _armorNoticeTime;

    private static void DrawArmorChest(DrawingContext dc, GameProgress progress)
    {
        if (progress.EquippedArmor(ArmorSlot.Chest) is not { } item) return;
        var brush = ArmorBrushes[(int)item.Style];
        dc.DrawGeometry(brush, HeroContourPen, ArcherTunic);
        dc.DrawEllipse(brush, LeatherEdgePen, new Point(-10, -38), 5, 4);
        dc.DrawEllipse(brush, LeatherEdgePen, new Point(10, -38), 5, 4);
        dc.DrawLine(SteelGlintPen, new Point(0, -37), new Point(0, -23));
        dc.DrawLine(HeroFoldPen, new Point(-7, -33), new Point(7, -33));
        for (var i = 0; i < item.Quality; i++)
            dc.DrawEllipse(GoldBrush, null, new Point(-4 + i * 4, -28), 1, 1);
    }

    private static void DrawArmorHelmet(DrawingContext dc, GameProgress progress)
    {
        if (progress.EquippedArmor(ArmorSlot.Head) is not { } item) return;
        var brush = ArmorBrushes[(int)item.Style];
        dc.DrawRoundedRectangle(brush, HeroContourPen, new Rect(-9, -64, 18, 8), 3, 3);
        dc.DrawLine(CreateArmorTrim(item), new Point(-7, -59), new Point(7, -59));
        dc.DrawRoundedRectangle(brush, HeroContourPen, new Rect(-9, -57, 3, 12), 1, 1);
        dc.DrawRoundedRectangle(brush, HeroContourPen, new Rect(6, -57, 3, 12), 1, 1);
        dc.DrawEllipse(GoldBrush, null, new Point(0, -61), 1.5, 1.5);
    }

    private static Pen CreateArmorTrim(ArmorItem item) => item.Quality == 3 ? CastleTrimPen : SteelGlintPen;

    private static void DrawArmorGlove(DrawingContext dc, GameProgress progress, Point hand)
    {
        if (progress.EquippedArmor(ArmorSlot.Hands) is not { } item) return;
        dc.DrawRoundedRectangle(ArmorBrushes[(int)item.Style], LeatherEdgePen,
            new Rect(hand.X - 3.2, hand.Y - 3, 6.4, 6), 1.5, 1.5);
        dc.DrawLine(CreateArmorTrim(item), new Point(hand.X - 2, hand.Y - 1), new Point(hand.X + 2, hand.Y - 1));
    }

    private static void DrawArmorBoot(DrawingContext dc, GameProgress? progress, Point foot, int side)
    {
        if (progress?.EquippedArmor(ArmorSlot.Feet) is not { } item) return;
        var brush = ArmorBrushes[(int)item.Style];
        dc.DrawRoundedRectangle(brush, LeatherEdgePen, new Rect(foot.X - 3.5, foot.Y - 10, 7, 11), 1.5, 1.5);
        dc.DrawEllipse(brush, LeatherEdgePen, new Point(foot.X + side, foot.Y), 4.5, 2.5);
        dc.DrawLine(CreateArmorTrim(item), new Point(foot.X - 2.5, foot.Y - 7), new Point(foot.X + 2.5, foot.Y - 7));
    }

    private static void DrawArmorDrop(DrawingContext dc, ArmorDrop drop)
    {
        var center = new Point(drop.X, drop.Y - 12);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(drop.X, drop.Y), 18, 7);
        dc.DrawRoundedRectangle(ArmorBrushes[(int)drop.Item.Style], ArmorLootPen,
            new Rect(center.X - 14, center.Y - 14, 28, 28), 5, 5);
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.DrawGeometry(Brushes.WhiteSmoke, null, ArmorLootShapes[(int)drop.Item.Slot]);
        dc.Pop();
    }

    private void DrawArmorNotice(DrawingContext dc, double width, double height, Rect encounterBounds)
    {
        if (_armorNoticeTime <= 0 || _armorNotice is null) return;
        var text = new FormattedText(_armorNotice, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, HudTypeface, 13, Brushes.White,
            VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxTextWidth = Math.Max(100, width - 48) };
        var x = (width - text.Width) / 2;
        var y = height - text.Height - 24;
        var bounds = new Rect(x - 10, y - 6, text.Width + 20, text.Height + 12);
        if (!encounterBounds.IsEmpty && bounds.IntersectsWith(encounterBounds))
            y = Math.Max(6, encounterBounds.Top - text.Height - 12);
        dc.DrawRoundedRectangle(MarkerBackgroundBrush, null, new Rect(x - 10, y - 6, text.Width + 20, text.Height + 12), 5, 5);
        dc.DrawText(text, new Point(x, y));
    }
}
