using System.Windows;
using System.Windows.Media;

namespace ArchersAdventure;

public sealed partial class GameField
{
    private static readonly Brush KnightSteelBrush = CreateCreatureGradient(
        Color.FromRgb(219, 226, 221), Color.FromRgb(64, 77, 89));
    private static readonly Brush KnightTabardBrush = CreateCreatureGradient(
        Color.FromRgb(167, 81, 72), Color.FromRgb(73, 28, 38));
    private static readonly Brush WizardClothBrush = CreateCreatureGradient(
        Color.FromRgb(140, 140, 198), Color.FromRgb(43, 37, 89));
    private static readonly Brush WizardBeardBrush = CreateCreatureGradient(
        Color.FromRgb(238, 231, 212), Color.FromRgb(140, 145, 159));
    private static readonly Brush SpellBrush = CreateCreatureGradient(
        Color.FromRgb(255, 248, 179), Color.FromRgb(226, 75, 42));
    private static readonly Brush SpellGlowBrush = CreateTint(255, 149, 61, 130);
    private static readonly Brush HeroLeatherBrush = CreateCreatureGradient(
        Color.FromRgb(133, 95, 63), Color.FromRgb(42, 30, 25));
    private static readonly Brush HeroBootBrush = CreateCreatureGradient(
        Color.FromRgb(103, 78, 57), Color.FromRgb(28, 27, 26));
    private static readonly Brush SteelFacetBrush = CreateBrush(38, 49, 62, 170);
    private static readonly Brush ClothShadeBrush = CreateBrush(12, 19, 32, 65);
    private static readonly Brush SkinShadeBrush = CreateBrush(105, 61, 43, 85);
    private static readonly Pen HeroSeamPen = CreateRoundPen(CreateBrush(202, 180, 133, 150), 0.45);
    private static readonly Pen HeroFoldPen = CreateRoundPen(CreateBrush(15, 23, 35, 125), 0.65);
    private static readonly Pen SteelGlintPen = CreateRoundPen(CreateBrush(244, 250, 244, 220), 0.55);
    private static readonly Pen LeatherEdgePen = CreateRoundPen(CreateBrush(35, 25, 21), 0.7);
    private static readonly Pen HeroContourPen = CreatePen(CreateBrush(29, 34, 36), 0.65);
    private static readonly Brush InfernoGlowBrush = CreateEffectGlow(
        Color.FromArgb(180, 255, 194, 75), Color.FromArgb(0, 245, 60, 16));
    private static readonly Brush InfernoCoreBrush = CreateEffectGlow(
        Color.FromRgb(255, 255, 216), Color.FromArgb(0, 255, 101, 22));
    private static readonly Brush InfernoSmokeBrush = CreateEffectGlow(
        Color.FromArgb(90, 57, 48, 43), Color.FromArgb(0, 42, 38, 36));
    private static readonly Brush DustBrush = CreateEffectGlow(
        Color.FromArgb(120, 171, 146, 111), Color.FromArgb(0, 118, 102, 80));
    private static readonly Pen SkillFirePen = CreatePen(CreateBrush(255, 185, 71, 190), 3);
    private static readonly Pen SkillBladePen = CreatePen(CreateBrush(205, 232, 255, 190), 3);
    private static readonly Pen SkillVolleyPen = CreateRoundPen(CreateBrush(255, 225, 125, 130), 2);
    private static readonly Pen GroundCrackPen = CreateRoundPen(CreateBrush(48, 38, 31, 220), 3);

    private static Brush CreateEffectGlow(Color center, Color edge)
    {
        var brush = new RadialGradientBrush(center, edge);
        brush.Freeze();
        return brush;
    }

    private void DrawSkillEffect(DrawingContext dc)
    {
        var age = _world.SkillAge;
        if (!double.IsFinite(age)) return;
        var (startX, startY) = _world.SkillStart;
        var (endX, endY) = _world.SkillEnd;
        if (_world.Character == CharacterClass.Wizard)
        {
            if (age < _world.SkillTravelDuration)
            {
                var t = age / _world.SkillTravelDuration;
                var center = new Point(startX + (endX - startX) * t,
                    startY + (endY - startY) * t - Math.Sin(t * Math.PI) * 95);
                dc.DrawEllipse(InfernoGlowBrush, null,
                    new Point(center.X, startY + (endY - startY) * t), 70, 24);
                for (var i = ParticleBudget(9); i >= 1; i--)
                {
                    var trailT = Math.Max(0, t - i * 0.025);
                    var trail = new Point(startX + (endX - startX) * trailT,
                        startY + (endY - startY) * trailT - Math.Sin(trailT * Math.PI) * 95);
                    dc.DrawEllipse(InfernoGlowBrush, null, trail, 30 - i * 2, 30 - i * 2);
                }
                dc.DrawEllipse(InfernoGlowBrush, null, center, 64, 64);
                dc.DrawEllipse(SpellBrush, null, center, 25, 25);
                dc.DrawEllipse(InfernoCoreBrush, null, new Point(center.X - 5, center.Y - 6), 24, 24);
                DrawSkillParticles(dc, center, 38, age * 10);
            }
            else
            {
                var t = Math.Min(1, (age - _world.SkillTravelDuration) / GameWorld.FireballExpandTime);
                var radius = _world.InfernoRadius * t;
                var center = new Point(endX, endY);
                dc.PushOpacity(_world.Progress.Specialization == SkillPath.First && t >= 1 ? 0.3 : 1 - t * t);
                dc.DrawEllipse(InfernoGlowBrush, null, center, radius, radius);
                dc.DrawEllipse(InfernoCoreBrush, null, center, radius * 0.5, radius * 0.5);
                dc.DrawEllipse(null, SkillFirePen, center, radius, radius);
                DrawSkillParticles(dc, center, radius * 0.9, t * 5);
                for (var i = 0; i < ParticleBudget(18); i++)
                {
                    var angle = i * Math.Tau / 18 + Math.Sin(i * 3.7) * 0.08;
                    var spread = 0.55 + (i % 4) * 0.1;
                    var plume = new Point(endX + Math.Cos(angle) * radius * spread,
                        endY + Math.Sin(angle) * radius * spread - t * (35 + i % 3 * 20));
                    dc.DrawEllipse(InfernoSmokeBrush, null, plume, 25 + t * 55, 35 + t * 70);
                    dc.DrawEllipse(InfernoGlowBrush, null, new Point(plume.X, plume.Y + 20), 30 + t * 25, 40);
                    dc.PushTransform(new TranslateTransform(plume.X, plume.Y + 35));
                    dc.PushTransform(new RotateTransform(Math.Sin(i * 2.3 + t * 8) * 18));
                    dc.PushTransform(new ScaleTransform(13 + t * 18 + i % 3 * 4, 20 + t * 35 + i % 4 * 8));
                    dc.DrawGeometry(SpellBrush, null, SkillFlameShape);
                    dc.Pop();
                    dc.Pop();
                    dc.Pop();
                }
                dc.Pop();
                if (_world.Progress.Specialization == SkillPath.Second && t >= 1)
                {
                    var chainRadius = 220 * Math.Clamp(
                        (age - _world.SkillTravelDuration - GameWorld.FireballExpandTime) / .3, 0, 1);
                    var count = 0;
                    foreach (var source in _world.Enemies)
                    {
                        var dx = source.X - endX;
                        var dy = source.Y - endY;
                        if (!source.Defeated || dx * dx + dy * dy > _world.InfernoRadius * _world.InfernoRadius ||
                            ++count > 8) continue;
                        dc.DrawEllipse(null, SkillFirePen, new Point(source.X, source.Y), chainRadius, chainRadius);
                    }
                }
            }
        }
        else
        {
            var t = Math.Clamp(age / 0.45, 0, 1);
            dc.PushOpacity(1 - t);
            if (_world.Character == CharacterClass.Swordsman)
            {
                var radius = (_world.Progress.Specialization == SkillPath.Second ? 440 : 320) * Math.Sqrt(t);
                if (_world.Progress.Specialization == SkillPath.First)
                {
                    var end = new Point(startX + _world.SkillDirection.X * 800, startY + _world.SkillDirection.Y * 800);
                    dc.DrawLine(SkillBladePen, new Point(startX, startY), end);
                    dc.DrawEllipse(DustBrush, null, end, 65, 50);
                    dc.Pop();
                    return;
                }
                dc.DrawEllipse(DustBrush, null, new Point(startX, startY), radius, radius);
                dc.DrawEllipse(null, SkillBladePen, new Point(startX, startY), radius, radius);
                for (var i = 0; i < 14; i++)
                {
                    var angle = i * Math.Tau / 14;
                    var p1 = new Point(startX + Math.Cos(angle) * radius * 0.18,
                        startY + Math.Sin(angle) * radius * 0.18);
                    var p2 = new Point(startX + Math.Cos(angle + 0.07) * radius * 0.6,
                        startY + Math.Sin(angle + 0.07) * radius * 0.6);
                    var p3 = new Point(startX + Math.Cos(angle) * radius * 0.95,
                        startY + Math.Sin(angle) * radius * 0.95);
                    dc.DrawLine(GroundCrackPen, p1, p2);
                    dc.DrawLine(GroundCrackPen, p2, p3);
                    dc.DrawLine(GroundCrackPen, p2,
                        new Point(p2.X + Math.Cos(angle + 0.6) * radius * 0.2,
                            p2.Y + Math.Sin(angle + 0.6) * radius * 0.2));
                    var lift = Math.Sin(t * Math.PI) * (22 + i % 3 * 10);
                    dc.DrawEllipse(PlayerShadowBrush, null, p3, 10, 4);
                    dc.DrawEllipse(RockBrush, RockOutlinePen, new Point(p3.X, p3.Y - lift), 5 + i % 3, 4);
                    dc.DrawEllipse(DustBrush, null, p3, 28, 18);
                }
            }
            else
            {
                var dx = endX - startX;
                var dy = endY - startY;
                var length = Math.Sqrt(dx * dx + dy * dy);
                if (length > 0.001)
                    for (var i = -4; i <= 4; i++)
                    {
                        var angle = Math.Atan2(dy, dx) + i *
                            (_world.Progress.Specialization == SkillPath.First ? .04 :
                            _world.Progress.Specialization == SkillPath.Second ? .2 : .1);
                        var dir = new Vector(Math.Cos(angle), Math.Sin(angle));
                        var side = new Vector(-dir.Y, dir.X);
                        var head = new Point(startX, startY - 35) + dir * (length * Math.Min(1, t * 3));
                        var tail = head - dir * 32;
                        dc.DrawLine(SkillVolleyPen, head - dir * 125, tail);
                        dc.DrawLine(ArrowShaftPen, tail, head);
                        dc.DrawLine(SwordEdgePen, head - dir * 7 + side * 4, head);
                        dc.DrawLine(SwordEdgePen, head - dir * 7 - side * 4, head);
                        dc.DrawLine(HeroSeamPen, tail + side * 4, tail + dir * 9);
                        dc.DrawLine(HeroSeamPen, tail - side * 4, tail + dir * 9);
                    }
            }

            dc.Pop();
        }
    }

    private int ParticleBudget(int full) => _world.Progress.Settings.ReducedMotion ? 0 :
        _world.Progress.Settings.Effects == EffectQuality.High ? full :
        _world.Progress.Settings.Effects == EffectQuality.Medium ? full / 2 : 0;

    private void DrawSkillParticles(DrawingContext dc, Point center, double radius, double phase)
    {
        for (var i = 0; i < ParticleBudget(24); i++)
        {
            var angle = i * 2.399963 + phase * 0.35;
            var distance = radius * (0.65 + i % 5 * 0.07);
            var point = new Point(center.X + Math.Cos(angle) * distance,
                center.Y + Math.Sin(angle) * distance - Math.Sin(phase + i) * 8);
            dc.DrawEllipse(InfernoGlowBrush, null, point, 9, 9);
            dc.DrawEllipse(CoinHighlightBrush, null, point, 1.5 + i % 3, 2 + i % 2);
        }
    }
    private static readonly Brush StaffCrystalBrush = CreateCreatureGradient(
        Color.FromRgb(221, 245, 255), Color.FromRgb(112, 73, 202));
    private static readonly Pen SwordEdgePen = CreateRoundPen(CreateBrush(245, 248, 239), 0.8);
    private static readonly Pen SwordTrailPen = CreateRoundPen(CreateBrush(223, 238, 247, 110), 3);
    private static readonly Geometry SwordBlade = CreatePolygon(
        new Point(-2, -7), new Point(-2, -40), new Point(0, -47), new Point(2, -40), new Point(2, -7));
    private static readonly Geometry WizardHat = CreatePolygon(
        new Point(-14, -57), new Point(-7, -62), new Point(-3, -81),
        new Point(5, -76), new Point(9, -60), new Point(15, -57));
    private static readonly Geometry WizardRobe = CreatePolygon(
        new Point(-9, -42), new Point(9, -42), new Point(14, -7),
        new Point(3, -5), new Point(0, -9), new Point(-11, -5), new Point(-14, -8));
    private static readonly Geometry WizardBeard = CreatePolygon(
        new Point(-5, -49), new Point(-4, -38), new Point(0, -31),
        new Point(5, -41), new Point(5, -49), new Point(0, -46));
    private static readonly Geometry StaffCrystal = CreatePolygon(
        new Point(0, -48), new Point(5, -41), new Point(0, -33), new Point(-5, -41));
    private static readonly Geometry SkillFlameShape = CreateSkillFlame();

    private static Geometry CreateSkillFlame()
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(0, 0), true, true);
            context.BezierTo(new Point(-1.3, -0.3), new Point(-0.9, -1.1), new Point(-0.65, -1.5), true, false);
            context.QuadraticBezierTo(new Point(-0.6, -0.9), new Point(-0.2, -1.1), true, false);
            context.QuadraticBezierTo(new Point(0.25, -1.7), new Point(0.1, -2.1), true, false);
            context.BezierTo(new Point(1.2, -1.3), new Point(0.25, -1), new Point(0.7, -0.9), true, false);
            context.BezierTo(new Point(1.1, -0.6), new Point(1, -0.1), new Point(0, 0), true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    internal static ImageSource RenderCharacterIcon(CharacterClass character, GameProgress? progress = null)
    {
        var world = new GameWorld([], [], new Random(0), progress: progress ?? new GameProgress { Character = character });
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 100, 160));
            DrawHero(dc, new Point(50, 148), 1.7, world);
        }
        group.Freeze();
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static void DrawClassHero(DrawingContext dc, Point feet, double scale, GameWorld world)
    {
        var wizard = world.Character == CharacterClass.Wizard;
        var swing = world.Moving ? Math.Sin(world.WalkPhase) : 0;
        var bob = !world.Moving ? 0 : wizard ? -Math.Abs(Math.Sin(world.WalkPhase * 2)) * 1.5 :
            -0.9 * (1 - Math.Cos(world.WalkPhase * 2));
        var strideX = world.FacingX * (wizard ? 5 : 8);
        var strideY = world.FacingY * (wizard ? 3 : 5);
        SwordAnimationPose swordPose = wizard ? default : SwordPose(world, world.ShotAge, swing);
        var leadSide = world.AimX < 0 ? -1 : 1;
        if (!wizard) bob += swordPose.Weight * 1.2;
        dc.PushTransform(new TranslateTransform(feet.X, feet.Y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawEllipse(PlayerShadowBrush, null, new Point(0, 1), wizard ? 19 : 20, 6);
        dc.DrawEllipse(null, PlayerRingPen, new Point(0, -1), 12, 4);
        if (!wizard && world.SwordWhirlwind && world.ShotAge < world.DrawTime * 3)
            dc.DrawEllipse(null, SwordTrailPen, new Point(0, -5), 125, 70);
        if (world.ShieldReady) dc.DrawEllipse(null, ShieldPen, new Point(0, -32), 25, 40);
        for (var side = -1; side <= 1; side += 2)
        {
            var leg = side * swing;
            var lift = wizard ? Math.Max(0, leg) * 4 : world.Moving
                ? Math.Max(0, Math.Cos(world.WalkPhase + (side < 0 ? Math.PI : 0))) * 3.5 : 0;
            var hip = new Point(side * 5, -21 + bob);
            var foot = new Point(side * 6 + strideX * leg, -3 + strideY * leg - lift);
            if (!wizard)
            {
                var step = swordPose.Lunge * (side == leadSide ? 1 : -0.25);
                foot += new Vector(world.AimX * step, world.AimY * step * 0.6);
            }
            var knee = new Point((hip.X + foot.X) / 2 + (wizard ? 0 : world.FacingX * lift * 0.6),
                (hip.Y + foot.Y) / 2 - (wizard ? 0 : lift * 0.4));
            dc.DrawLine(LegPen, hip, knee);
            dc.DrawLine(wizard ? LegPen : KnightLegPen, knee, foot);
            dc.DrawLine(BootPen, foot, new Point(foot.X + (wizard ? side * 3 : world.FacingX * 3 + side * 0.8),
                foot.Y + (wizard ? 1.5 : 1 + world.FacingY * 1.5)));
            DrawHeroBoot(dc, foot, side, !wizard, world.Progress);
        }
        dc.PushTransform(new TranslateTransform(wizard ? 0 : swing * 0.7 + world.AimX * swordPose.Lunge * 0.45,
            bob + (wizard ? 0 : world.AimY * swordPose.Lunge * 0.25)));
        if (!wizard)
            dc.PushTransform(new RotateTransform(world.FacingX * swing * 1.2 + swordPose.Lean, 0, -21));
        dc.DrawGeometry(wizard ? WizardClothBrush : KnightTabardBrush, HeroContourPen, WizardRobe);
        for (var i = -2; i <= 2; i++)
        {
            var hem = new Point(i * 5 + swing * (wizard ? 0.55 : 0.25), -8 - Math.Abs(i) * 0.3);
            dc.DrawLine(HeroFoldPen, new Point(i * 2.5, -31), hem);
            dc.DrawLine(HeroSeamPen, new Point(hem.X - 0.8, -16), new Point(hem.X - 0.8, hem.Y));
        }
        dc.DrawLine(HeroSeamPen, new Point(-12, -9), new Point(-3, -7));
        dc.DrawLine(HeroSeamPen, new Point(3, -7), new Point(12, -9));
        dc.DrawLine(CreatureHighlightPen, new Point(-8, -30), new Point(-10, -10));
        dc.DrawLine(CreatureFinePen, new Point(6, -29), new Point(9, -9));
        if (!wizard)
        {
            dc.DrawGeometry(KnightSteelBrush, HeroContourPen, ArcherTunic);
            dc.DrawGeometry(SteelFacetBrush, null, KnightBreastplateFacet);
            dc.DrawLine(SteelGlintPen, new Point(-7, -39), new Point(0, -35));
            dc.DrawLine(SteelGlintPen, new Point(0, -35), new Point(7, -39));
            dc.DrawLine(SteelGlintPen, new Point(0, -35), new Point(0, -23));
            dc.DrawLine(CreatureHighlightPen, new Point(-6, -39), new Point(-7, -24));
            dc.DrawLine(CreatureFinePen, new Point(-8, -29), new Point(8, -29));
            dc.DrawEllipse(KnightSteelBrush, HeroContourPen, new Point(-10, -39), 5, 4);
            dc.DrawEllipse(KnightSteelBrush, HeroContourPen, new Point(10, -39), 5, 4);
            for (var side = -1; side <= 1; side += 2)
            {
                for (var plate = 0; plate < 3; plate++)
                    dc.DrawLine(SteelGlintPen, new Point(side * 7, -39 + plate * 1.7),
                        new Point(side * 13, -38 + plate * 1.7));
                for (var row = 0; row < 3; row++)
                    for (var link = 0; link < 3; link++)
                        dc.DrawEllipse(null, HeroFoldPen, new Point(side * (6 + link * 1.4), -24 + row * 1.5), 0.7, 0.6);
            }
        }
        else
        {
            dc.DrawGeometry(ClothShadeBrush, null, WizardMantleShade);
            dc.DrawLine(HeroSeamPen, new Point(-8, -40), new Point(0, -32));
            dc.DrawLine(HeroSeamPen, new Point(8, -40), new Point(0, -32));
            for (var i = 0; i < 4; i++)
                dc.DrawEllipse(BuckleBrush, null, new Point(0, -30 + i * 4), 0.65, 0.8);
            dc.DrawRoundedRectangle(HeroLeatherBrush, LeatherEdgePen, new Rect(6, -22, 5, 7), 1, 1);
        }
        DrawArmorChest(dc, world.Progress);
        dc.DrawLine(BeltPen, new Point(-10, -21), new Point(10, -21));
        dc.DrawRectangle(BuckleBrush, null, new Rect(-2, -23, 4, 4));
        dc.PushTransform(new ScaleTransform(0.88, 0.9, 0, -52));
        dc.DrawEllipse(wizard ? WizardClothBrush : KnightSteelBrush, HeroContourPen, new Point(0, -52), 9, 11);
        dc.DrawEllipse(CharacterSkinBrush, null, new Point(0, -51), 5.5, 7);
        DrawHeroFaceDetail(dc, world.FacingX);
        var look = world.FacingX * 0.6;
        dc.DrawEllipse(FaceDetailBrush, null, new Point(-2 + look, -52), 0.7, 0.9);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(2 + look, -52), 0.7, 0.9);
        dc.DrawLine(FaceDetailPen, new Point(look, -50), new Point(look - 0.2, -48.5));
        if (wizard)
        {
            dc.DrawGeometry(WizardBeardBrush, CreatureFinePen, WizardBeard);
            dc.DrawLine(CreatureHighlightPen, new Point(-2, -44), new Point(0, -36));
            for (var i = -2; i <= 2; i++)
                dc.DrawLine(HeroFoldPen, new Point(i * 1.5, -45), new Point(i * 0.6, -35 - Math.Abs(i)));
            dc.DrawGeometry(WizardClothBrush, HeroContourPen, WizardHat);
            dc.DrawGeometry(ClothShadeBrush, null, WizardHatShade);
            dc.DrawLine(HeroSeamPen, new Point(-4, -76), new Point(-7, -64));
            dc.DrawLine(CastleTrimPen, new Point(-8, -61), new Point(8, -61));
            dc.DrawEllipse(StaffCrystalBrush, null, new Point(0, -63), 1.8, 2);
            dc.DrawEllipse(null, SteelGlintPen, new Point(0, -63), 2.3, 2.5);
        }
        else
        {
            dc.DrawLine(CreatureHighlightPen, new Point(-5, -59), new Point(0, -62));
            dc.DrawLine(CreatureFinePen, new Point(-7, -47), new Point(-6, -42));
            dc.DrawLine(CreatureFinePen, new Point(7, -47), new Point(6, -42));
            dc.DrawLine(SteelGlintPen, new Point(-7, -56), new Point(-3, -60));
            dc.DrawLine(HeroFoldPen, new Point(0, -62), new Point(0, -58));
            for (var side = -1; side <= 1; side += 2)
                for (var i = 0; i < 3; i++)
                    dc.DrawEllipse(FaceDetailBrush, null, new Point(side * 7, -50 + i * 2.1), 0.4, 0.5);
        }
        DrawArmorHelmet(dc, world.Progress);
        dc.Pop();
        if (!wizard) DrawSwordTrail(dc, world, swing);
        var attacking = world.ShotAge < world.DrawTime + 0.3;
        var aim = attacking ? new Vector(world.AimX, world.AimY) : new Vector(0.35, -0.94);
        var shoulder = new Point(9, -37);
        var hand = !wizard ? swordPose.Hand : attacking ? new Point(14 + aim.X * 16, -37 + aim.Y * 16) :
            new Point(15 + swing, -24);
        var elbow = new Point((shoulder.X + hand.X) / 2 + (wizard ? 0 : -3 * swordPose.Weight),
            (shoulder.Y + hand.Y) / 2 + (wizard ? 0 : 3 * swordPose.Weight));
        dc.DrawLine(wizard ? WizardSleevePen : KnightArmPen, shoulder, elbow);
        dc.DrawLine(ArmPen, elbow, hand);
        dc.DrawEllipse(wizard ? WizardClothBrush : KnightSteelBrush, LeatherEdgePen, elbow, 3.2, 3.2);
        dc.DrawLine(wizard ? HeroSeamPen : SteelGlintPen,
            Lerp(elbow, hand, 0.3), Lerp(elbow, hand, 0.7));
        if (wizard)
        {
            dc.DrawEllipse(CharacterSkinBrush, null, hand, 2.7, 2.7);
            DrawArmorGlove(dc, world.Progress, hand);
        }
        dc.PushTransform(new TranslateTransform(hand.X, hand.Y));
        if (wizard)
        {
            dc.PushTransform(new RotateTransform(attacking ? Math.Atan2(aim.Y, aim.X) * 180 / Math.PI + 90 : 10));
            dc.DrawLine(BowPen, new Point(0, 12), new Point(0, -40));
            dc.DrawLine(HeroSeamPen, new Point(-0.7, 10), new Point(-0.7, -35));
            for (var i = 0; i < 5; i++)
                dc.DrawLine(LeatherEdgePen, new Point(-2, -5 - i * 2), new Point(2, -6 - i * 2));
            dc.DrawEllipse(null, CastleTrimPen, new Point(0, -40), 6, 8);
            dc.DrawGeometry(StaffCrystalBrush, HeroContourPen, StaffCrystal);
            dc.DrawGeometry(SteelFacetBrush, null, StaffCrystalFacet);
            dc.DrawLine(CreatureHighlightPen, new Point(-1, -44), new Point(-2, -39));
            if (attacking)
                dc.DrawEllipse(world.FrostBoostTimer > 0 ? FrostGlowBrush : SpellGlowBrush, null, new Point(0, -41), 11, 11);
        }
        else
        {
            dc.PushTransform(new RotateTransform(swordPose.Angle));
            dc.PushTransform(new ScaleTransform(1, swordPose.BladeScale));
            dc.PushTransform(new TranslateTransform(0, -SwordGripY));
            dc.DrawGeometry(world.FrostBoostTimer > 0 ? FrostPowerBrush : KnightSteelBrush, SwordEdgePen, SwordBlade);
            dc.DrawLine(SteelGlintPen, new Point(0, -10), new Point(0, -44));
            dc.DrawLine(HeroFoldPen, new Point(1, -12), new Point(1, -38));
            dc.DrawLine(BeltPen, new Point(0, 0), new Point(0, -8));
            for (var i = 0; i < 3; i++)
                dc.DrawLine(HeroSeamPen, new Point(-1.5, -i * 2), new Point(1.5, -1 - i * 2));
            dc.DrawLine(CastleTrimPen, new Point(-6, -7), new Point(6, -7));
            dc.DrawEllipse(GoldBrush, null, new Point(0, 1), 2, 2);
            dc.DrawEllipse(CharacterSkinBrush, LeatherEdgePen, new Point(0, SwordGripY), 2.7, 2.7);
            dc.DrawLine(HeroFoldPen, new Point(-1.5, SwordGripY), new Point(1.5, SwordGripY));
            DrawArmorGlove(dc, world.Progress, new Point(0, SwordGripY));
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
        if (wizard)
            dc.DrawLine(WizardSleevePen, new Point(-9, -36), new Point(-13 - swing, -23));
        else
        {
            dc.PushTransform(new TranslateTransform(swordPose.Weight * 2, -swordPose.Weight * 3));
            dc.PushTransform(new RotateTransform(-swordPose.Lean * 0.6, -18, -24));
            dc.DrawLine(KnightArmPen, new Point(-9, -36), new Point(-13 - swing, -23));
            dc.DrawRoundedRectangle(KnightSteelBrush, HeroContourPen, new Rect(-26 - swing, -36, 16, 26), 4, 4);
            dc.DrawRoundedRectangle(KnightTabardBrush, SteelGlintPen, new Rect(-24 - swing, -34, 12, 22), 3, 3);
            dc.DrawLine(CastleTrimPen, new Point(-23 - swing, -26), new Point(-13 - swing, -26));
            dc.DrawLine(CastleTrimPen, new Point(-18 - swing, -32), new Point(-18 - swing, -16));
            for (var i = 0; i < 3; i++)
                dc.DrawLine(SteelGlintPen, new Point(-24 - swing, -31 + i * 6),
                    new Point(-22 - swing, -33 + i * 6));
            dc.Pop();
            dc.Pop();
        }

        if (!wizard) dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static readonly Geometry KnightBreastplateFacet = CreatePolygon(
        new Point(0, -35), new Point(8, -40), new Point(10, -25), new Point(0, -22));
    private static readonly Geometry WizardMantleShade = CreatePolygon(
        new Point(0, -39), new Point(9, -42), new Point(12, -30), new Point(6, -33), new Point(0, -30));
    private static readonly Geometry WizardHatShade = CreatePolygon(
        new Point(-3, -81), new Point(5, -76), new Point(9, -60), new Point(2, -60));
    private static readonly Geometry StaffCrystalFacet = CreatePolygon(
        new Point(0, -48), new Point(5, -41), new Point(0, -33), new Point(1, -41));
    private static readonly Geometry ArcherCloak = CreatePolygon(
        new Point(-8, -43), new Point(5, -43), new Point(13, -13),
        new Point(4, -15), new Point(-5, -10), new Point(-13, -14));
    private static readonly Geometry ArcherTunicShade = CreatePolygon(
        new Point(2, -38), new Point(9, -42), new Point(11, -15), new Point(5, -18));

    private static void DrawHeroBoot(DrawingContext dc, Point foot, int side, bool armored, GameProgress? progress = null)
    {
        dc.DrawRoundedRectangle(HeroBootBrush, LeatherEdgePen,
            new Rect(foot.X - 3, foot.Y - 7, 6, 8), 1.6, 1.6);
        dc.DrawEllipse(HeroBootBrush, LeatherEdgePen, new Point(foot.X + side, foot.Y), 4, 2);
        dc.DrawLine(HeroSeamPen, new Point(foot.X - 2, foot.Y - 5), new Point(foot.X + 2, foot.Y - 5));
        if (armored)
        {
            dc.DrawEllipse(KnightSteelBrush, LeatherEdgePen, new Point(foot.X, foot.Y - 7), 3.3, 3);
            dc.DrawLine(SteelGlintPen, new Point(foot.X - 2, foot.Y - 8), new Point(foot.X, foot.Y - 9));
        }
        DrawArmorBoot(dc, progress, foot, side);
    }

    private static void DrawHeroFaceDetail(DrawingContext dc, double facingX)
    {
        var look = facingX * 0.6;
        dc.DrawEllipse(SkinShadeBrush, null, new Point(3.2, -50), 2, 4.5);
        dc.DrawLine(HeroFoldPen, new Point(-3 + look, -54), new Point(-1 + look, -54.4));
        dc.DrawLine(HeroFoldPen, new Point(1 + look, -54.4), new Point(3 + look, -54));
        dc.DrawLine(HeroSeamPen, new Point(-3, -49), new Point(-1.8, -48));
        dc.DrawLine(FaceDetailPen, new Point(-1.3 + look, -46.6), new Point(1.3 + look, -46.6));
    }

    private static readonly Pen KnightLegPen = CreateRoundPen(KnightSteelBrush, 6);
    private static readonly Pen KnightArmPen = CreateRoundPen(KnightSteelBrush, 6);
    private static readonly Pen WizardSleevePen = CreateRoundPen(WizardClothBrush, 6);

    private readonly record struct SwordAnimationPose(
        Point Hand, double Angle, double Weight, double Lean, double Lunge, double BladeScale);
    private const double SwordGripY = -4;

    private static SwordAnimationPose SwordPose(GameWorld world, double age, double walkSwing)
    {
        var rest = new SwordAnimationPose(new Point(15 + walkSwing, -24), 18, 0, 0, 0, 1);
        var windup = Math.Max(0.000001, world.DrawTime);
        if (age >= windup * GameWorld.SwordAnimationDurationFactor) return rest;
        var (aimX, aimY) = (world.AimX, world.AimY);
        var direction = (aimX < 0 ? -1 : 1) * (world.SwordReverse ? -1 : 1);
        var centerAngle = Math.Atan2(aimY, aimX) * 180 / Math.PI + 90;
        SwordAnimationPose raised, impact, follow;
        switch (world.SwordAttack)
        {
            case SwordAttackKind.Crosswise:
                raised = new(new Point(10 - direction * 16, -34 + aimY * 4),
                    centerAngle - direction * 100, 1, -direction * 8, -1, 0.65);
                impact = new(new Point(14 + aimX * 17, -34 + aimY * 10),
                    centerAngle, 1, direction * 4, 5, 1);
                follow = new(new Point(12 + direction * 22, -32 + aimY * 10),
                    centerAngle + direction * 95, 0.85, direction * 9, 3, 0.6);
                break;
            case SwordAttackKind.Diagonal:
                raised = new(new Point(12 - direction * 7, -49 + aimY * 4),
                    centerAngle - direction * 80, 1, -direction * 6, -1, 0.9);
                impact = new(new Point(14 + aimX * 17, -32 + aimY * 10),
                    centerAngle, 1, direction * 4, 5, 1);
                follow = new(new Point(14 + direction * 17, -19 + aimY * 12),
                    centerAngle + direction * 75, 0.85, direction * 8, 3.5, 1);
                break;
            case SwordAttackKind.Backhand:
                raised = new(new Point(6 + direction * 13, -28 + aimY * 5),
                    centerAngle - direction * 85, 1, -direction * 7, -0.5, 0.7);
                impact = new(new Point(13 + aimX * 17, -34 + aimY * 10),
                    centerAngle, 1, direction * 5, 4, 1);
                follow = new(new Point(14 - direction * 14, -43 + aimY * 8),
                    centerAngle + direction * 65, 0.8, direction * 7, 2.5, 0.85);
                break;
            default:
                raised = new(new Point(12 + aimX * 6, -52 + aimY * 3),
                    -direction * 8, 1, -aimX * 4, -1, 1);
                impact = new(new Point(14 + aimX * 16, -31 + aimY * 11),
                    centerAngle, 1, aimX * 5, 5, 1);
                follow = new(new Point(12 + aimX * 18, -15 + aimY * 13),
                    centerAngle + direction * 65, 0.85, aimX * 7, 3.5, 1);
                break;
        }
        var liftTime = windup * 0.45;
        if (age < liftTime)
            return BlendSwordPose(rest, raised, SmoothSwordPhase(age / liftTime));
        if (age < windup)
        {
            var t = (age - liftTime) / (windup - liftTime);
            return BlendSwordPose(raised, impact, t * t);
        }
        if (age < windup * 1.85)
        {
            var t = (age - windup) / (windup * 0.85);
            return BlendSwordPose(impact, follow, 1 - (1 - t) * (1 - t));
        }
        return BlendSwordPose(follow, rest, SmoothSwordPhase((age - windup * 1.85) / (windup * 1.4)));
    }

    private static SwordAnimationPose BlendSwordPose(SwordAnimationPose from, SwordAnimationPose to, double t) =>
        new(Lerp(from.Hand, to.Hand, t), from.Angle + SwordAngleDelta(to.Angle - from.Angle) * t,
            from.Weight + (to.Weight - from.Weight) * t, from.Lean + (to.Lean - from.Lean) * t,
            from.Lunge + (to.Lunge - from.Lunge) * t, from.BladeScale + (to.BladeScale - from.BladeScale) * t);

    private static void DrawSwordTrail(DrawingContext dc, GameWorld world, double walkSwing)
    {
        if (world.Progress.Settings.ReducedMotion || world.Progress.Settings.Effects == EffectQuality.Low) return;
        if (world.ShotAge < world.DrawTime * 0.45 || world.ShotAge >= world.DrawTime * 1.85) return;
        for (var sample = 1; sample <= 2; sample++)
        {
            var pose = SwordPose(world, world.ShotAge - world.DrawTime * 0.12 * sample, walkSwing);
            var (sin, cos) = Math.SinCos(pose.Angle * Math.PI / 180);
            var axis = new Vector(sin, -cos) * pose.BladeScale;
            dc.PushOpacity(0.3 / sample);
            dc.DrawLine(world.FrostBoostTimer > 0 ? FrostArrowPen : SwordTrailPen,
                pose.Hand + axis * (10 + SwordGripY), pose.Hand + axis * (44 + SwordGripY));
            dc.Pop();
        }
    }

    private static double SmoothSwordPhase(double value)
    {
        var t = Math.Clamp(value, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static double SwordAngleDelta(double angle) => (angle % 360 + 540) % 360 - 180;

    private static void DrawSpell(DrawingContext dc, Arrow spell)
    {
        var center = new Point(spell.X, spell.Y);
        dc.DrawLine(spell.Frost ? FrostArrowPen : SwordTrailPen,
            new Point(center.X - spell.Dx * 26, center.Y - spell.Dy * 26), center);
        for (var i = 3; i >= 1; i--)
            dc.DrawEllipse(spell.Frost ? FrostGlowBrush : InfernoGlowBrush, null,
                new Point(center.X - spell.Dx * i * 8, center.Y - spell.Dy * i * 8), 11 - i * 2, 11 - i * 2);
        dc.DrawEllipse(spell.Frost ? FrostGlowBrush : InfernoGlowBrush, null, center, 24, 24);
        dc.DrawEllipse(spell.Frost ? FrostPowerBrush : SpellBrush, null, center, 9, 9);
        dc.DrawEllipse(CoinHighlightBrush, null, new Point(center.X - 2, center.Y - 3), 3, 3);
    }

    private static bool DrawClassPowerGlyph(DrawingContext dc, Point center, PowerUpKind kind, CharacterClass character)
    {
        if (character == CharacterClass.Archer || kind is PowerUpKind.MoveSpeed or PowerUpKind.Shield) return false;
        if (character == CharacterClass.Swordsman)
        {
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 5, center.Y + 6), new Point(center.X + 6, center.Y - 6));
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 6, center.Y), new Point(center.X, center.Y + 6));
            if (kind == PowerUpKind.Burst) dc.DrawEllipse(null, PowerUpIconPen, center, 9, 9);
        }
        else
        {
            dc.DrawEllipse(null, PowerUpIconPen, center, 6, 6);
            dc.DrawLine(PowerUpIconPen, new Point(center.X, center.Y - 9), new Point(center.X, center.Y + 9));
            dc.DrawLine(PowerUpIconPen, new Point(center.X - 9, center.Y), new Point(center.X + 9, center.Y));
        }
        return true;
    }
}
