using System.Text.Json.Serialization;

namespace ArchersAdventure;

internal enum UpgradeKind { Damage, Movement, FireRate, Shield, Skill }
internal enum Difficulty { Easy, Normal, Hard }
internal enum CharacterClass { Archer, Swordsman, Wizard }

internal sealed partial class GameProgress
{
    internal const int MaxUpgradeLevel = int.MaxValue;

    [JsonRequired] public int Version { get; set; } = 1;
    [JsonRequired] public int UnlockedLevel { get; set; } = 1;
    [JsonRequired] public int Gold { get; set; }
    [JsonRequired] public int DamageLevel { get; set; }
    [JsonRequired] public int MovementLevel { get; set; }
    [JsonRequired] public int FireRateLevel { get; set; }
    [JsonRequired] public int ShieldLevel { get; set; }
    public bool SkillUnlocked { get; set; }
    [JsonIgnore] public double SkillCooldown { get; set; }
    [JsonIgnore] public double DefenseCooldown { get; set; }
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;
    public CharacterClass Character { get; set; } = CharacterClass.Archer;
    public RoundState? Round { get; set; }
    public PlayerSettings Settings { get; set; } = new();

    public int UpgradeLevel(UpgradeKind kind) => kind switch
    {
        UpgradeKind.Damage => DamageLevel,
        UpgradeKind.Movement => MovementLevel,
        UpgradeKind.FireRate => FireRateLevel,
        UpgradeKind.Shield => ShieldLevel,
        UpgradeKind.Skill => SkillUnlocked ? 1 : 0,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public long UpgradeCost(UpgradeKind kind) => kind == UpgradeKind.Skill ? 500 : 40L + 20L * UpgradeLevel(kind);

    [JsonIgnore]
    public int ClassChangeRefund
    {
        get
        {
            static decimal Spent(int ranks) => 10m * ranks * (ranks + 3m);
            var spent = Spent(DamageLevel) + Spent(MovementLevel) + Spent(FireRateLevel) +
                Spent(ShieldLevel) + (SkillUnlocked ? 500 : 0) +
                (Specialization != SkillPath.None ? SpecializationCost : 0);
            return (int)Math.Min(int.MaxValue, spent / 2);
        }
    }

    public bool TryChangeClass(CharacterClass character)
    {
        if (!Enum.IsDefined(character) || character == Character) return false;
        var refund = ClassChangeRefund;
        var gold = Gold;
        ResetUpgrades();
        Gold = gold;
        AddGold(refund);
        Character = character;
        if (Round is { } round)
        {
            round.Character = character;
            round.Arrows = [];
            round.Drawing = false;
            round.BowCooldown = 0;
            round.ShotAge = 100;
        }
        return true;
    }

    // Linear for the first 20 levels, then a fifth as strong so speed and fire rate stay playable.
    internal static double SoftScaled(int level, double perLevel) =>
        Math.Min(level, 20) * perLevel + Math.Max(0, level - 20) * perLevel * 0.2;

    public bool TryPurchase(UpgradeKind kind)
    {
        var level = UpgradeLevel(kind);
        var cost = UpgradeCost(kind);
        if (level == MaxUpgradeLevel || kind == UpgradeKind.Skill && SkillUnlocked || Gold < cost)
        {
            return false;
        }

        Gold -= (int)cost;
        switch (kind)
        {
            case UpgradeKind.Damage: DamageLevel++; break;
            case UpgradeKind.Movement: MovementLevel++; break;
            case UpgradeKind.FireRate: FireRateLevel++; break;
            case UpgradeKind.Shield: ShieldLevel++; break;
            case UpgradeKind.Skill: SkillUnlocked = true; break;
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
        SkillUnlocked = false;
        SkillCooldown = 0;
        DefenseCooldown = 0;
        Specialization = SkillPath.None;
        if (Round is not null)
        {
            Round.ShieldCharges = Math.Min(Round.ShieldCharges, 1);
        }
    }

    public GameProgress Copy()
    {
        var copy = (GameProgress)MemberwiseClone();
        copy.ArmorInventory = [.. ArmorInventory];
        copy.EquippedArmorIds = (Guid?[])EquippedArmorIds.Clone();
        copy.ArmorStock = [.. ArmorStock];
        copy.FavoriteArmorIds = [.. FavoriteArmorIds];
        copy.Settings = Settings.Copy();
        return copy;
    }

    public void CopyFrom(GameProgress other)
    {
        Version = other.Version;
        UnlockedLevel = other.UnlockedLevel;
        Gold = other.Gold;
        DamageLevel = other.DamageLevel;
        MovementLevel = other.MovementLevel;
        FireRateLevel = other.FireRateLevel;
        ShieldLevel = other.ShieldLevel;
        SkillUnlocked = other.SkillUnlocked;
        SkillCooldown = other.SkillCooldown;
        DefenseCooldown = other.DefenseCooldown;
        Specialization = other.Specialization;
        Difficulty = other.Difficulty;
        Character = other.Character;
        Round = other.Round;
        ArmorInventory = [.. other.ArmorInventory];
        EquippedArmorIds = (Guid?[])other.EquippedArmorIds.Clone();
        ArmorStockLevel = other.ArmorStockLevel;
        ArmorStock = [.. other.ArmorStock];
        FavoriteArmorIds = [.. other.FavoriteArmorIds];
        Settings = other.Settings.Copy();
    }

    public bool IsValid() =>
        Version == 1 && UnlockedLevel >= 1 && Gold >= 0 && Enum.IsDefined(Difficulty) && Enum.IsDefined(Character) &&
        Enum.IsDefined(Specialization) && (SkillUnlocked || Specialization == SkillPath.None) && IsArmorValid() &&
        Settings is not null && Settings.IsValid() &&
        (Round is null || Round.IsValid()) &&
        DamageLevel >= 0 && MovementLevel >= 0 && FireRateLevel >= 0 && ShieldLevel >= 0;
}
