namespace ArchersAdventure;

internal sealed partial class GameWorld
{
    public CharacterClass Character { get; }
    public bool SwordWhirlwind { get; private set; }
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

    private bool CanDamageCastleEnemy(Enemy enemy) => !IsCastle || enemy.Kind != BatKind.Boss ||
        CurrentCastleRoom == 2 && CastleGuardsRemaining == 0;

    private void DamageEnemy(Enemy target, int damage, bool frost)
    {
        if (target.Defeated || !CanDamageCastleEnemy(target)) return;
        target.DamageTaken += damage;
        EnemyHit?.Invoke(target.X, target.Y, damage, target.Defeated);
        if (target.Defeated)
            AwardGold(IsCastle && target.Kind == BatKind.Boss
                ? (int)Math.Min(int.MaxValue, 300L + 25L * Level) : target.GoldReward);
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
            DamageEnemy(enemy, (whirlwind ? 3 : 2) + Progress.DamageLevel, FrostBoostTimer > 0);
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
                DamageEnemy(enemy, 1 + Progress.DamageLevel, frost);
        }
    }
}
