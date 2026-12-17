namespace ArchersAdventure;

internal enum SwordAttackKind { Overhead, Diagonal, Crosswise, Backhand }

internal sealed partial class GameWorld
{
    internal event Action? BossWarning;
    public CharacterClass Character { get; private set; }
    internal const double SwordAnimationDurationFactor = 3.25;
    private int _swordComboStep = -1;
    internal SwordAttackKind SwordAttack => _swordComboStep switch
    {
        1 or 4 => SwordAttackKind.Diagonal,
        2 or 5 => SwordAttackKind.Crosswise,
        3 => SwordAttackKind.Backhand,
        _ => SwordAttackKind.Overhead
    };
    internal bool SwordReverse => _swordComboStep >= 3;

    private void BeginSwordAttack()
    {
        _swordComboStep = ShotAge > DrawTime * SwordAnimationDurationFactor + 0.45
            ? 0 : (_swordComboStep + 1) % 6;
        SwordWhirlwind = false;
    }

    internal void ApplyShopClassChange(GameWorld shop)
    {
        if (!shop.IsShop || !ReferenceEquals(Progress, shop.Progress))
            throw new InvalidOperationException("Class changes require the player's shop session.");
        Character = Progress.Character;
        Arrows.Clear();
        _drawing = false;
        ShotAge = 100;
        BowCooldown = 0;
        SwordWhirlwind = false;
        _skillAge = double.PositiveInfinity;
        DefenseRemaining = 0;
        ShieldCharges = Math.Min(ShieldCharges, 1);
    }
    public bool SwordWhirlwind { get; private set; }
    internal const double SkillCooldownSeconds = 15;
    internal const double FireballTravelTime = 0.45;
    internal const double FireballExpandTime = 0.75;
    internal const double FireballRadius = 600;
    private double _skillAge = double.PositiveInfinity;
    private double _skillStartX, _skillStartY, _skillEndX, _skillEndY;
    internal double SkillTravelDuration { get; private set; } = FireballTravelTime;
    internal double SkillAge => _skillAge;
    internal (double X, double Y) SkillStart => (_skillStartX, _skillStartY);
    internal (double X, double Y) SkillEnd => (_skillEndX, _skillEndY);
    internal (double X, double Y) SkillDirection { get; private set; }

    internal static string SkillName(CharacterClass character) => character switch
    {
        CharacterClass.Swordsman => "Earthshatter",
        CharacterClass.Wizard => "Inferno",
        _ => "Piercing Volley"
    };

    internal static string SkillDescription(CharacterClass character) => character switch
    {
        CharacterClass.Swordsman => "Strike all nearby enemies for heavy damage.",
        CharacterClass.Wizard => "Toss an expanding fireball that defeats enemies in a large area.",
        _ => "Fire a wide, long-range volley that damages enemies ahead."
    };

    internal bool UseSkill()
    {
        if (!Progress.SkillUnlocked || Progress.SkillCooldown > 0 || HasWon || IsShop)
            return false;

        Progress.SkillCooldown = SkillCooldownSeconds / ArmorSkillMultiplier;
        _skillAge = 0;
        _chainTriggered = false;
        _burnTick = 0;
        _infernoExpanded = false;
        SkillTravelDuration = FireballTravelTime / MovementSpeedMultiplier;
        _skillStartX = PlayerX;
        _skillStartY = PlayerY;
        var dx = FacingX;
        var dy = FacingY * DepthScale;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.0001) { dx = 0; dy = 1; length = 1; }
        dx /= length;
        dy /= length;
        SkillDirection = (dx, dy);
        var travel = Character == CharacterClass.Wizard ? 400 : Character == CharacterClass.Archer
            ? Progress.Specialization == SkillPath.First ? 1500 : 900 : 0;
        var hit = travel > 0 ? FindTerrainHit(PlayerX, PlayerY, dx * travel, dy * travel) : 1;
        var fraction = Math.Clamp(hit - 0.001, 0, 1);
        _skillEndX = Math.Clamp(PlayerX + dx * travel * fraction, 0, FieldSize);
        _skillEndY = Math.Clamp(PlayerY + dy * travel * fraction, 0, ProjectedHeight);

        if (Character != CharacterClass.Wizard)
        {
            foreach (var enemy in Enemies)
            {
                if (enemy.Defeated) continue;
                var ex = enemy.X - PlayerX;
                var ey = enemy.Y - PlayerY;
                var distanceSquared = ex * ex + ey * ey;
                var path = Progress.Specialization;
                var range = Character == CharacterClass.Swordsman
                    ? path == SkillPath.First ? 800 : path == SkillPath.Second ? 440 : 320
                    : path == SkillPath.First ? 1500 : 900;
                var cone = Character == CharacterClass.Swordsman
                    ? path == SkillPath.First ? 0.92 : -1
                    : path == SkillPath.First ? 0.98 : path == SkillPath.Second ? 0.65 : 0.9;
                var inRange = distanceSquared <= range * range &&
                    ex * dx + ey * dy >= Math.Sqrt(distanceSquared) * cone;
                if (inRange && FindTerrainHit(PlayerX, PlayerY, ex, ey) >= 1)
                    DamageEnemy(enemy, (long)Math.Ceiling(((Character == CharacterClass.Swordsman
                        ? path == SkillPath.First ? 14L : path == SkillPath.Second ? 6L : 10L
                        : path == SkillPath.First ? 12L : path == SkillPath.Second ? 4L : 6L) +
                        Progress.DamageLevel) * ArmorSkillMultiplier), path == SkillPath.Second);
            }
        }
        return true;
    }

    private void UpdateSkill(double elapsedSeconds)
    {
        Progress.SkillCooldown = Math.Max(0, Progress.SkillCooldown - elapsedSeconds);
        if (double.IsPositiveInfinity(_skillAge)) return;
        _skillAge += elapsedSeconds;
        var duration = Character == CharacterClass.Wizard ? SkillTravelDuration + FireballExpandTime +
            (Progress.Specialization == SkillPath.First ? 3 :
                Progress.Specialization == SkillPath.Second ? 0.4 : 0) : 0.45;
        if (Character == CharacterClass.Wizard && _skillAge >= SkillTravelDuration && !_infernoExpanded)
        {
            var radius = InfernoRadius * Math.Min(1, (_skillAge - SkillTravelDuration) / FireballExpandTime);
            var radiusSquared = radius * radius;
            foreach (var enemy in Enemies)
            {
                var dx = enemy.X - _skillEndX;
                var dy = enemy.Y - _skillEndY;
                if (!enemy.Defeated && dx * dx + dy * dy <= radiusSquared &&
                    (!IsCastle || !enemy.CastleGuard || enemy.CastleRoom == CurrentCastleRoom))
                {
                    DamageEnemy(enemy, enemy.MaxHealth - enemy.DamageTaken, false, armorDamage: false);
                }
            }
            if (_skillAge >= SkillTravelDuration + FireballExpandTime) _infernoExpanded = true;
        }
        UpdateSkillBranch(elapsedSeconds);
        if (_skillAge >= duration) _skillAge = double.PositiveInfinity;
    }
    private double AttackWindup => Character switch
    {
        CharacterClass.Swordsman => 0.16,
        CharacterClass.Wizard => 0.24,
        _ => ArrowDrawTime
    };
    private double AttackCooldown => Character switch
    {
        CharacterClass.Swordsman => 0.65,
        CharacterClass.Wizard => 0.85,
        _ => ArrowCooldown
    };
    private double CharacterMoveFactor => Character switch
    {
        CharacterClass.Swordsman => 0.95,
        CharacterClass.Wizard => 0.92,
        _ => 1
    };

    internal static string AttackName(CharacterClass character) => character switch
    {
        CharacterClass.Swordsman => "Sword damage (+1)",
        CharacterClass.Wizard => "Spell damage (+1)",
        _ => "Arrow damage (+1)"
    };

    internal static string PowerUpName(CharacterClass character, PowerUpKind kind) => kind switch
    {
        PowerUpKind.MoveSpeed => "HASTE",
        PowerUpKind.Shield => character == CharacterClass.Wizard ? "ARCANE WARD" : "SHIELD",
        PowerUpKind.ShotSpeed => character switch
        {
            CharacterClass.Swordsman => "FLURRY",
            CharacterClass.Wizard => "QUICK CAST",
            _ => "RAPID FIRE"
        },
        PowerUpKind.Burst => character switch
        {
            CharacterClass.Swordsman => "WHIRLWIND",
            CharacterClass.Wizard => "ARCANE NOVA",
            _ => "BURST SHOT"
        },
        PowerUpKind.Frost => character switch
        {
            CharacterClass.Swordsman => "FROST BLADE",
            CharacterClass.Wizard => "FROST MAGIC",
            _ => "FROST ARROWS"
        },
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private bool CanDamageCastleEnemy(Enemy enemy) => !IsCastle || (enemy.CastleGuard
        ? CurrentCastleRoom == enemy.CastleRoom
        : enemy.Kind != BatKind.Boss || CurrentCastleRoom == 2 && CastleGuardsRemaining == 0);

    private void DamageEnemy(Enemy target, long damage, bool frost, bool armorDamage = true)
    {
        if (target.Defeated || !CanDamageCastleEnemy(target)) return;
        var multiplier = armorDamage ? ArmorEffects.Multiplier(Progress.ArmorBonuses.Damage) *
            (RunePowerRemaining > 0 ? 1.25 : 1) : 1;
        var appliedDamage = (int)Math.Min(Math.Ceiling(damage * multiplier),
            int.MaxValue - target.DamageTaken);
        var previousPhase = target.Phase;
        target.DamageTaken += appliedDamage;
        if (!target.Defeated && target.Phase != previousPhase)
        {
            BossWarning?.Invoke();
            ArmorNotice?.Invoke($"Boss phase {target.Phase}: wider volleys and faster special attacks!");
        }
        EnemyHit?.Invoke(target.X, target.Y, appliedDamage, target.Defeated);
        if (target.Defeated)
        {
            DropArmor(target);
            AwardGold(IsCastle && target.Kind == BatKind.Boss
                ? (int)Math.Min(int.MaxValue, 300L + 25L * Level) : target.GoldReward);
        }
        else if (target.Kind == BatKind.Armored && target.ArmorHitsRemaining > 1)
            target.ArmorHitsRemaining--;
        else
            target.StunTimer = StunDuration * (frost ? FrostStunFactor : 1) *
                (target.Kind == BatKind.Scout ? 1.5 : target.Kind == BatKind.Boss ? 0.1 : 1);
    }

    private void SwingSword(bool whirlwind)
    {
        SwordWhirlwind = whirlwind;
        foreach (var enemy in Enemies)
        {
            if (enemy.Defeated || !CanDamageCastleEnemy(enemy)) continue;
            var dx = enemy.X - PlayerX;
            var dy = enemy.Y - PlayerY;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var reach = (whirlwind ? 240 : 160) + (enemy.Kind == BatKind.Boss ? 80 : 0);
            if (distance > reach || !whirlwind && distance > 0 &&
                (dx * AimX + dy * AimY) / distance < 0.45)
                continue;
            if (FindTerrainHit(PlayerX, PlayerY, dx, dy) < 1) continue;
            DamageEnemy(enemy, (whirlwind ? 3L : 2L) + Progress.DamageLevel, FrostBoostTimer > 0);
        }
    }

    private void SplashSpell(Enemy target, bool frost)
    {
        foreach (var enemy in Enemies)
        {
            if (enemy == target || enemy.Defeated || !CanDamageCastleEnemy(enemy)) continue;
            var dx = enemy.X - target.X;
            var dy = enemy.Y - target.Y;
            if (dx * dx + dy * dy <= 100 * 100 && FindTerrainHit(target.X, target.Y, dx, dy) >= 1)
                DamageEnemy(enemy, 1L + Progress.DamageLevel, frost);
        }
    }
}
