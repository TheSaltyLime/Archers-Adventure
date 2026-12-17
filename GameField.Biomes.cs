using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static readonly Brush[] BiomeGroundBrushes =
    [
        CreateBrush(38, 74, 40, 35), CreateBrush(36, 76, 63, 75),
        CreateBrush(211, 231, 240, 105), CreateBrush(91, 83, 106, 65), CreateBrush(65, 36, 29, 100)
    ];
    private static readonly Brush[] BiomeFeatureBrushes =
    [
        Brushes.DarkOliveGreen, Brushes.DarkSlateGray, Brushes.LightBlue, Brushes.MediumPurple, Brushes.DarkRed
    ];

    private void DrawBiomeTerrain(DrawingContext dc, double left, double top, double right, double bottom)
    {
        if (_world.IsCave || _world.IsShop || _world.IsCastle) return;
        dc.DrawRectangle(BiomeGroundBrushes[(int)_world.Biome], null,
            new Rect(Math.Max(0, left), Math.Max(0, top),
                Math.Max(0, Math.Min(right, GameWorld.FieldSize) - Math.Max(0, left)),
                Math.Max(0, Math.Min(bottom, GameWorld.ProjectedHeight) - Math.Max(0, top))));
        for (var i = 0; i < _world.BiomeFeatures.Count; i++)
        {
            var feature = _world.BiomeFeatures[i];
            if (feature.X < left - 200 || feature.X > right + 200 ||
                feature.Y < top - 200 || feature.Y > bottom + 200) continue;
            var center = new Point(feature.X, feature.Y);
            var brush = feature.Cooldown > 0 ? Brushes.Gray : BiomeFeatureBrushes[(int)_world.Biome];
            if (_world.Biome == BiomeKind.Volcanic && feature.Cooldown <= 0)
                brush = _world.VentErupting(i) ? Brushes.OrangeRed :
                    _world.VentWarning(i) ? Brushes.Orange : Brushes.DarkRed;
            dc.DrawEllipse(brush, MarkerBorderPen, center, 180, 180 * GameWorld.DepthScale);
            for (var detail = 0; detail < 5; detail++)
            {
                var p = center + new Vector((detail - 2) * 55, Math.Sin(detail * 3) * 60);
                if (_world.Biome is BiomeKind.Ruins or BiomeKind.Forest)
                    dc.DrawRectangle(StoneFaceBrush, RockOutlinePen, new Rect(p.X, p.Y - 26, 18, 30));
                else dc.DrawLine(_world.Biome == BiomeKind.Snow ? SwordTrailPen : GroundCrackPen,
                    p + new Vector(-20, -8), p + new Vector(22, 12));
            }
            var label = _world.BiomeFeatureName.Replace("E", _world.Progress.Settings.Binding(InputAction.Interact));
            if (feature.Cooldown > 0) label = $"Recovering / safe: {feature.Cooldown:0}s";
            AdventureText(dc, label, center + new Vector(-175, -150), Brushes.WhiteSmoke, 14);
        }
    }
}
