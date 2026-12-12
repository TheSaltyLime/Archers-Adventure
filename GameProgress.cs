using System.Text.Json.Serialization;

namespace ArchersAdventure;

internal enum UpgradeKind { Damage, Movement, FireRate, Shield }
internal enum Difficulty { Easy, Normal, Hard }
internal enum CharacterClass { Archer, Swordsman, Wizard }

internal sealed class GameProgress
{
    internal const int MaxUpgradeLevel = int.MaxValue;

    [JsonRequired] public int Version { get; set; } = 1;
    [JsonRequired] public int UnlockedLevel { get; set; } = 1;
    [JsonRequired] public int Gold { get; set; }
    [JsonRequired] public int DamageLevel { get; set; }
    [JsonRequired] public int MovementLevel { get; set; }
    [JsonRequired] public int FireRateLevel { get; set; }
    [JsonRequired] public int ShieldLevel { get; set; }
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public CharacterClass Character { get; set; } = CharacterClass.Archer;
    public RoundState? Round { get; set; }

    public int UpgradeLevel(UpgradeKind kind) => kind switch
    {
        UpgradeKind.Damage => DamageLevel,
        UpgradeKind.Movement => MovementLevel,
        UpgradeKind.FireRate => FireRateLevel,
        UpgradeKind.Shield => ShieldLevel,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public int UpgradeCost(UpgradeKind kind) => 40 + 20 * UpgradeLevel(kind);

    // Linear for the first 20 levels, then a fifth as strong so speed and fire rate stay playable.
    internal static double SoftScaled(int level, double perLevel) =>
        Math.Min(level, 20) * perLevel + Math.Max(0, level - 20) * perLevel * 0.2;

    public bool TryPurchase(UpgradeKind kind)
    {
        var level = UpgradeLevel(kind);
        var cost = UpgradeCost(kind);
        if (level >= int.MaxValue - 1 || Gold < cost)
        {
            return false;
        }

        Gold -= cost;
        switch (kind)
        {
            case UpgradeKind.Damage: DamageLevel++; break;
            case UpgradeKind.Movement: MovementLevel++; break;
            case UpgradeKind.FireRate: FireRateLevel++; break;
            case UpgradeKind.Shield: ShieldLevel++; break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
        return true;
    }

    public void AddGold(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Gold = (int)Math.Min(int.MaxValue, (long)Gold + amount);
    }

    public void ResetUpgrades()
    {
        Gold = 0;
        DamageLevel = 0;
        MovementLevel = 0;
        FireRateLevel = 0;
        ShieldLevel = 0;
        if (Round is not null)
        {
            Round.ShieldCharges = Math.Min(Round.ShieldCharges, 1);
        }
    }

    public GameProgress Copy() => (GameProgress)MemberwiseClone();

    public void CopyFrom(GameProgress other)
    {
        Version = other.Version;
        UnlockedLevel = other.UnlockedLevel;
        Gold = other.Gold;
        DamageLevel = other.DamageLevel;
        MovementLevel = other.MovementLevel;
        FireRateLevel = other.FireRateLevel;
        ShieldLevel = other.ShieldLevel;
        Difficulty = other.Difficulty;
        Character = other.Character;
        Round = other.Round;
    }

    public bool IsValid() =>
        Version == 1 && UnlockedLevel >= 1 && Gold >= 0 && Enum.IsDefined(Difficulty) && Enum.IsDefined(Character) &&
        (Round is null || Round.IsValid()) &&
        DamageLevel >= 0 && MovementLevel >= 0 && FireRateLevel >= 0 && ShieldLevel >= 0;
}
