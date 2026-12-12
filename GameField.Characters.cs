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

    internal static ImageSource RenderCharacterIcon(CharacterClass character)
    {
        var world = new GameWorld([], [], new Random(0), progress: new GameProgress { Character = character });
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
        var swordPose = SwordPose(world.ShotAge, world.DrawTime, world.AimX, world.AimY, swing);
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
            var knee = new Point((hip.X + foot.X) / 2 + (wizard ? 0 : world.FacingX * lift * 0.6),
                (hip.Y + foot.Y) / 2 - (wizard ? 0 : lift * 0.4));
            dc.DrawLine(LegPen, hip, knee);
            dc.DrawLine(wizard ? LegPen : KnightLegPen, knee, foot);
            dc.DrawLine(BootPen, foot, new Point(foot.X + (wizard ? side * 3 : world.FacingX * 3 + side * 0.8),
                foot.Y + (wizard ? 1.5 : 1 + world.FacingY * 1.5)));
        }
        dc.PushTransform(new TranslateTransform(wizard ? 0 : swing * 0.7, bob));
        if (!wizard)
            dc.PushTransform(new RotateTransform(world.FacingX * swing * 1.2 + world.AimX * swordPose.Weight * 3, 0, -21));
        dc.DrawGeometry(wizard ? WizardClothBrush : KnightTabardBrush, PlayerOutlinePen, WizardRobe);
        dc.DrawLine(CreatureHighlightPen, new Point(-8, -30), new Point(-10, -10));
        dc.DrawLine(CreatureFinePen, new Point(6, -29), new Point(9, -9));
        if (!wizard)
        {
            dc.DrawGeometry(KnightSteelBrush, PlayerOutlinePen, ArcherTunic);
            dc.DrawLine(CreatureHighlightPen, new Point(-6, -39), new Point(-7, -24));
            dc.DrawLine(CreatureFinePen, new Point(-8, -29), new Point(8, -29));
            dc.DrawEllipse(KnightSteelBrush, PlayerOutlinePen, new Point(-10, -39), 5, 4);
            dc.DrawEllipse(KnightSteelBrush, PlayerOutlinePen, new Point(10, -39), 5, 4);
        }
        dc.DrawLine(BeltPen, new Point(-10, -21), new Point(10, -21));
        dc.DrawRectangle(BuckleBrush, null, new Rect(-2, -23, 4, 4));
        dc.DrawEllipse(wizard ? WizardClothBrush : KnightSteelBrush, PlayerOutlinePen, new Point(0, -52), 9, 11);
        dc.DrawEllipse(CharacterSkinBrush, null, new Point(0, -51), 5.5, 7);
        var look = world.FacingX * 0.6;
        dc.DrawEllipse(FaceDetailBrush, null, new Point(-2 + look, -52), 0.7, 0.9);
        dc.DrawEllipse(FaceDetailBrush, null, new Point(2 + look, -52), 0.7, 0.9);
        dc.DrawLine(FaceDetailPen, new Point(look, -50), new Point(look - 0.2, -48.5));
        if (wizard)
        {
            dc.DrawGeometry(WizardBeardBrush, CreatureFinePen, WizardBeard);
            dc.DrawLine(CreatureHighlightPen, new Point(-2, -44), new Point(0, -36));
            dc.DrawGeometry(WizardClothBrush, PlayerOutlinePen, WizardHat);
            dc.DrawLine(CastleTrimPen, new Point(-8, -61), new Point(8, -61));
            dc.DrawEllipse(StaffCrystalBrush, null, new Point(0, -63), 1.8, 2);
        }
        else
        {
            dc.DrawLine(CreatureHighlightPen, new Point(-5, -59), new Point(0, -62));
            dc.DrawLine(CreatureFinePen, new Point(-7, -47), new Point(-6, -42));
            dc.DrawLine(CreatureFinePen, new Point(7, -47), new Point(6, -42));
        }
        var attacking = world.ShotAge < world.DrawTime + 0.3;
        var aim = attacking ? new Vector(world.AimX, world.AimY) : new Vector(0.35, -0.94);
        var shoulder = new Point(9, -37);
        var hand = !wizard ? swordPose.Hand : attacking ? new Point(14 + aim.X * 16, -37 + aim.Y * 16) :
            new Point(15 + swing, -24);
        var elbow = new Point((shoulder.X + hand.X) / 2 + (wizard ? 0 : -3 * swordPose.Weight),
            (shoulder.Y + hand.Y) / 2 + (wizard ? 0 : 3 * swordPose.Weight));
        dc.DrawLine(wizard ? WizardSleevePen : KnightArmPen, shoulder, elbow);
        dc.DrawLine(ArmPen, elbow, hand);
        dc.DrawEllipse(CharacterSkinBrush, null, hand, 2.7, 2.7);
        dc.PushTransform(new TranslateTransform(hand.X, hand.Y));
        if (wizard)
        {
            dc.PushTransform(new RotateTransform(attacking ? Math.Atan2(aim.Y, aim.X) * 180 / Math.PI + 90 : 10));
            dc.DrawLine(BowPen, new Point(0, 12), new Point(0, -40));
            dc.DrawGeometry(StaffCrystalBrush, PlayerOutlinePen, StaffCrystal);
            dc.DrawLine(CreatureHighlightPen, new Point(-1, -44), new Point(-2, -39));
            if (attacking)
                dc.DrawEllipse(world.FrostBoostTimer > 0 ? FrostGlowBrush : SpellGlowBrush, null, new Point(0, -41), 11, 11);
        }
        else
        {
            dc.PushTransform(new RotateTransform(swordPose.Angle));
            if (world.ShotAge >= world.DrawTime * 0.35 && world.ShotAge < world.DrawTime * 1.75)
            {
                var trailSide = world.AimX < 0 ? 1 : -1;
                dc.PushOpacity(swordPose.Weight * 0.6);
                dc.DrawLine(SwordTrailPen, new Point(trailSide * 7, -13), new Point(trailSide * 7, -43));
                dc.DrawLine(SwordTrailPen, new Point(trailSide * 12, -21), new Point(trailSide * 12, -37));
                dc.Pop();
            }
            dc.DrawGeometry(world.FrostBoostTimer > 0 ? FrostPowerBrush : KnightSteelBrush, SwordEdgePen, SwordBlade);
            dc.DrawLine(BeltPen, new Point(0, 0), new Point(0, -8));
            dc.DrawLine(CastleTrimPen, new Point(-6, -7), new Point(6, -7));
            dc.DrawEllipse(GoldBrush, null, new Point(0, 1), 2, 2);
        }
        dc.Pop();
        dc.Pop();
        dc.DrawLine(wizard ? WizardSleevePen : KnightArmPen, new Point(-9, -36), new Point(-13 - swing, -23));
        if (!wizard)
        {
            dc.DrawRoundedRectangle(KnightSteelBrush, PlayerOutlinePen, new Rect(-26 - swing, -36, 16, 26), 4, 4);
            dc.DrawLine(CastleTrimPen, new Point(-23 - swing, -26), new Point(-13 - swing, -26));
        }
        if (!wizard) dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static readonly Pen KnightLegPen = CreateRoundPen(KnightSteelBrush, 6);
    private static readonly Pen KnightArmPen = CreateRoundPen(KnightSteelBrush, 6);
    private static readonly Pen WizardSleevePen = CreateRoundPen(WizardClothBrush, 6);

    private static (Point Hand, double Angle, double Weight) SwordPose(
        double age, double windup, double aimX, double aimY, double walkSwing)
    {
        var rest = new Point(15 + walkSwing, -24);
        windup = Math.Max(0.000001, windup);
        if (age >= windup * 3) return (rest, 18, 0);
        var liftTime = windup * 0.35;
        var direction = aimX < 0 ? -1 : 1;
        var centerAngle = Math.Atan2(aimY, aimX) * 180 / Math.PI + 90;
        var raisedAngle = centerAngle - direction * 70;
        var endAngle = centerAngle + direction * 65;
        var raised = new Point(13 + aimX * 10, -44 + aimY * 6);
        var lowered = new Point(14 + aimX * 16, -24 + aimY * 10);
        if (age < liftTime)
        {
            var t = SmoothSwordPhase(age / liftTime);
            return (Lerp(rest, raised, t), 18 + SwordAngleDelta(raisedAngle - 18) * t, t);
        }
        if (age < windup)
        {
            var t = Math.Clamp((age - liftTime) / (windup - liftTime), 0, 1);
            t *= t;
            return (Lerp(raised, lowered, t * 0.65), raisedAngle + direction * 70 * t, 1);
        }
        if (age < windup * 1.75)
        {
            var t = Math.Clamp((age - windup) / (windup * 0.75), 0, 1);
            t = 1 - (1 - t) * (1 - t);
            return (Lerp(raised, lowered, 0.65 + 0.35 * t), centerAngle + direction * 65 * t, 1);
        }
        var recovery = SmoothSwordPhase((age - windup * 1.75) / (windup * 1.25));
        return (Lerp(lowered, rest, recovery), endAngle + SwordAngleDelta(18 - endAngle) * recovery, 1 - recovery);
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
        dc.DrawEllipse(spell.Frost ? FrostGlowBrush : SpellGlowBrush, null, center, 22, 22);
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
