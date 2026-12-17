using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private enum TreeSpecies { Pine, Oak, Maple, Birch }
    private enum TreeSeason { Spring, Summer, Autumn, Winter }
    private sealed record TreePalette(Brush Shade, Brush Mid, Brush Light, Brush Accent);

    private static TreeSeason SeasonForLevel(int level) => (TreeSeason)((level - 1) % 4);

    private static TreeSpecies SpeciesForTree(Rock tree)
    {
        var seed = unchecked((uint)(long)tree.X * 73856093u ^ (uint)(long)tree.Y * 19349663u);
        seed ^= seed >> 16;
        return (TreeSpecies)(seed % 4);
    }

    private static readonly TreePalette[] SpringTreePalettes =
    [
        MakeTreePalette(0x355D32, 0x659449, 0x9CBE67, 0xCCE09A),
        MakeTreePalette(0x466731, 0x7AA44E, 0xAED477, 0xD5E6A3),
        MakeTreePalette(0x486736, 0x80A65A, 0xB2CC7B, 0xDCE8AD)
    ];
    private static readonly TreePalette[] SummerTreePalettes =
    [
        MakeTreePalette(0x1F492F, 0x39713C, 0x62944B, 0x94B968),
        MakeTreePalette(0x254E30, 0x467A3A, 0x76A34F, 0xA8C478),
        MakeTreePalette(0x35583A, 0x58864A, 0x87AD64, 0xB5CC86)
    ];
    private static readonly TreePalette[] AutumnTreePalettes =
    [
        MakeTreePalette(0x674225, 0x9F652C, 0xCC9141, 0xE2B36A),
        MakeTreePalette(0x702D28, 0xB3462E, 0xDC7837, 0xF5B456),
        MakeTreePalette(0x76602C, 0xB79839, 0xDFC25A, 0xF3DF8C)
    ];
    private static readonly Brush BirchBarkBrush = CreateCreatureGradient(
        Color.FromRgb(230, 224, 201), Color.FromRgb(137, 142, 128));
    private static readonly Brush SnowTreeBrush = CreateBrush(217, 229, 228, 230);
    private static readonly Pen BranchTreePen = CreateRoundPen(CreateBrush(83, 61, 43), 3);
    private static readonly Pen TwigTreePen = CreateRoundPen(CreateBrush(73, 56, 42), 1.1);
    private static readonly Pen BirchMarkPen = CreateRoundPen(CreateBrush(68, 67, 58), 1.2);
    private static readonly Pen LeafVeinPen = CreatePen(CreateBrush(83, 57, 28, 140), 0.1);
    private static readonly Geometry MapleLeafShape = CreatePolygon(
        new Point(0, -1), new Point(0.25, -0.5), new Point(0.65, -0.75),
        new Point(0.55, -0.25), new Point(1, -0.15), new Point(0.5, 0.2),
        new Point(0.65, 0.55), new Point(0.15, 0.4), new Point(0, 0.85),
        new Point(-0.15, 0.4), new Point(-0.65, 0.55), new Point(-0.5, 0.2),
        new Point(-1, -0.15), new Point(-0.55, -0.25), new Point(-0.65, -0.75),
        new Point(-0.25, -0.5));
    private static readonly Geometry BirchLeafShape = CreatePolygon(
        new Point(0, -1), new Point(0.7, -0.1), new Point(0.45, 0.55),
        new Point(0, 0.8), new Point(-0.45, 0.55), new Point(-0.7, -0.1));

    private static TreePalette MakeTreePalette(int shade, int mid, int light, int accent)
    {
        static Color ColorOf(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return new TreePalette(CreateBrush((byte)(shade >> 16), (byte)(shade >> 8), (byte)shade),
            CreateCreatureGradient(ColorOf(light), ColorOf(mid)),
            CreateCreatureGradient(ColorOf(accent), ColorOf(light)),
            CreateBrush((byte)(accent >> 16), (byte)(accent >> 8), (byte)accent));
    }

    private static TreePalette PaletteForTree(TreeSpecies species, TreeSeason season) =>
        (season == TreeSeason.Autumn ? AutumnTreePalettes :
            season == TreeSeason.Summer ? SummerTreePalettes : SpringTreePalettes)[(int)species - 1];

    private static Rock GroveTree(Landmark grove, int index) =>
        new(grove.X + (index - 2) * 46 + Math.Sin(grove.X + index * 17) * 5,
            grove.Y + index % 2 * 26, 15 + (Math.Sin(grove.Y + index * 13) + 1) * 2, RockKind.Tree);

    private static void DrawSeasonalTree(DrawingContext dc, Rock tree, TreeSeason season, Func<double> next)
    {
        var species = SpeciesForTree(tree);
        if (species == TreeSpecies.Pine)
        {
            DrawPine(dc, tree, next);
            if (season == TreeSeason.Winter)
                for (var tier = 0; tier < 4; tier++)
                {
                    var snowY = tree.Y - tree.Radius * (2 + tier * 1.2);
                    var snowWidth = tree.Radius * (1.1 - tier * 0.2);
                    dc.DrawEllipse(SnowTreeBrush, null, new Point(tree.X - snowWidth * 0.25, snowY), snowWidth, tree.Radius * 0.12);
                }
            return;
        }

        var (x, y, r) = (tree.X, tree.Y, tree.Radius);
        var birch = species == TreeSpecies.Birch;
        var maple = species == TreeSpecies.Maple;
        var height = birch ? 5.2 : maple ? 4.5 : 4.2;
        var width = birch ? 1.1 : maple ? 1.55 : 1.8;
        dc.DrawEllipse(SoftShadowBrush, null, new Point(x + r * 0.5, y + r * 0.1), r * width * 1.4, r * 0.7);
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(x, y), r, r * 0.4);
        DrawGrass(dc, x, y, r, 5, next);
        DrawTrunk(dc, x, y, r * (birch ? 0.16 : 0.3), r * 0.1, r * height, next);
        if (birch)
        {
            dc.DrawGeometry(BirchBarkBrush, null, CreatePolygon(
                new Point(x - r * 0.17, y), new Point(x - r * 0.08, y - r * height),
                new Point(x + r * 0.07, y - r * height), new Point(x + r * 0.15, y)));
            for (var mark = 0; mark < 14; mark++)
            {
                var by = y - r * height * mark / 14;
                var bx = x + (mark % 2 == 0 ? -1 : 0.1) * r * 0.12;
                dc.DrawLine(BirchMarkPen, new Point(bx, by), new Point(bx + r * (0.08 + next() * 0.1), by - 1));
            }
        }
        for (var branch = 0; branch < 7; branch++)
        {
            var side = branch % 2 == 0 ? -1 : 1;
            var start = new Point(x, y - r * (1.6 + branch * 0.32));
            var end = new Point(x + side * r * width * (0.7 + next() * 0.3), start.Y - r * (0.6 + next() * 0.8));
            dc.DrawLine(BranchTreePen, start, end);
            dc.DrawLine(TwigTreePen, end, new Point(end.X + side * r * 0.3, end.Y - r * 0.55));
            dc.DrawLine(TwigTreePen, Lerp(start, end, 0.65),
                new Point(end.X - side * r * 0.3, end.Y - r * 0.65));
            if (season == TreeSeason.Winter)
                dc.DrawEllipse(SnowTreeBrush, null, Lerp(start, end, 0.6), r * 0.2, r * 0.06);
        }
        if (season == TreeSeason.Winter) return;

        var palette = PaletteForTree(species, season);
        var cy = y - r * height;
        var tall = birch ? 1.7 : maple ? 1.45 : 1.2;
        DrawClumps(dc, palette.Shade, x, cy + r * 0.3, r * width, r * tall, r * 0.8, 11, next);
        DrawClumps(dc, palette.Mid, x - r * 0.1, cy, r * width * 0.85, r * tall * 0.9, r * 0.7, 12, next);
        DrawClumps(dc, palette.Light, x - r * 0.35, cy - r * 0.35, r * width * 0.7, r * tall * 0.75, r * 0.5, 9, next);
        for (var leaf = 0; leaf < 55; leaf++)
        {
            var angle = next() * Math.Tau;
            var distance = Math.Sqrt(next());
            var point = new Point(x + Math.Cos(angle) * r * width * distance,
                cy + Math.Sin(angle) * r * tall * distance);
            DrawTreeLeaf(dc, species, leaf % 3 == 0 ? palette.Accent : palette.Shade, point,
                r * (0.08 + next() * 0.07), next() * 360, 1);
        }
        if (season == TreeSeason.Autumn)
            for (var leaf = 0; leaf < 24; leaf++)
                DrawTreeLeaf(dc, species, leaf % 2 == 0 ? palette.Mid : palette.Light,
                    new Point(x + (next() - 0.5) * r * 5, y + (next() - 0.5) * r),
                    3 + next() * 3, next() * 360, 0.45);
    }

    private static void DrawTreeLeaf(DrawingContext dc, TreeSpecies species, Brush brush, Point center,
        double size, double angle, double flatten)
    {
        var (sin, cos) = Math.SinCos(angle * Math.PI / 180);
        dc.PushTransform(new MatrixTransform(size * cos, size * sin,
            -size * flatten * sin, size * flatten * cos, center.X, center.Y));
        if (species == TreeSpecies.Oak)
            dc.DrawEllipse(brush, null, new Point(), 0.55, 1);
        else dc.DrawGeometry(brush, null, species == TreeSpecies.Maple ? MapleLeafShape : BirchLeafShape);
        dc.DrawLine(LeafVeinPen, new Point(0, -0.7), new Point(0, 0.9));
        dc.Pop();
    }

    private static void DrawFallingLeaves(DrawingContext dc, Rock tree, TreeSeason season, double time, int budget)
    {
        var species = SpeciesForTree(tree);
        if (species == TreeSpecies.Pine || season == TreeSeason.Winter) return;
        var palette = PaletteForTree(species, season);
        var count = Math.Min(budget, season == TreeSeason.Autumn ? 6 : 2);
        var seed = tree.X * 0.017 + tree.Y * 0.031;
        var height = tree.Radius * (species == TreeSpecies.Birch ? 5.2 : species == TreeSpecies.Maple ? 4.5 : 4.2);
        for (var leaf = 0; leaf < count; leaf++)
        {
            var phase = (time / (7 + leaf * 0.6) + seed + leaf * 0.173) % 1;
            var sway = Math.Sin(phase * Math.Tau * 2 + seed + leaf);
            var center = new Point(tree.X + Math.Sin(seed + leaf * 7) * tree.Radius +
                phase * tree.Radius * 1.5 + sway * 16, tree.Y - height * (1 - phase));
            dc.PushOpacity(Math.Min(1, phase * 10) * Math.Min(1, (1 - phase) * 8));
            DrawTreeLeaf(dc, species, leaf % 2 == 0 ? palette.Light : palette.Mid, center,
                4 + leaf % 3, sway * 65 + phase * 240, 0.3 + Math.Abs(Math.Cos(phase * 17 + leaf)) * 0.7);
            dc.Pop();
        }
    }
}
