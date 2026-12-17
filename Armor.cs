using System.Text.Json.Serialization;

namespace ArchersAdventure;

internal enum ArmorSlot { Head, Chest, Hands, Feet }
internal enum ArmorStyle { Vanguard, Swift, Duelist, Mystic }

internal readonly record struct ArmorEffects(double Movement, double Damage, double AttackRate, double Skill)
{
    public static double Multiplier(double percent) => Math.Clamp(1 + percent / 100, 0.35, 3);
    public string Summary => $"Movement {Movement:+0;-0;0}%   Attack power {Damage:+0;-0;0}%\n" +
        $"Attack speed {AttackRate:+0;-0;0}%   Skill power / recovery {Skill:+0;-0;0}%";
}

internal sealed record ArmorItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public ArmorSlot Slot { get; init; }
    public ArmorStyle Style { get; init; }
    public int Level { get; init; } = 1;
    public int Quality { get; init; } = 1;
    [JsonIgnore] public string Name => $"{(Quality == 3 ? "Epic" : Quality == 2 ? "Fine" : "Common")} {Style} " +
        $"{Slot switch { ArmorSlot.Head => "Helm", ArmorSlot.Chest => "Cuirass", ArmorSlot.Hands => "Gauntlets", _ => "Boots" }}";
    [JsonIgnore] public int BuyPrice => 60 + Math.Min(Level, 1000) * 12 + Quality * 35;
    [JsonIgnore] public int SellPrice => BuyPrice / 3;
    [JsonIgnore] public ArmorEffects Effects
    {
        get
        {
            var power = 5 + Math.Min(Level, 100) / 3 + Quality * 3;
            var penalty = Math.Max(3, power / 2);
            return Style switch
            {
                ArmorStyle.Vanguard => new(-penalty, power, 0, 0),
                ArmorStyle.Swift => new(power, -penalty, 0, 0),
                ArmorStyle.Duelist => new(0, 0, power, -penalty),
                _ => new(0, 0, -penalty, power)
            };
        }
    }

    public bool IsValid() => Id != Guid.Empty && Enum.IsDefined(Slot) && Enum.IsDefined(Style) &&
        Level is >= 1 and <= 1000 && Quality is >= 1 and <= 3;

    public static ArmorItem Create(Random random, int level, ArmorSlot? slot = null) => new()
    {
        Slot = slot ?? (ArmorSlot)random.Next(4), Style = (ArmorStyle)random.Next(4),
        Level = Math.Clamp(level, 1, 1000), Quality = random.Next(100) switch { < 12 => 3, < 45 => 2, _ => 1 }
    };
}

internal sealed record ArmorDrop(double X, double Y, ArmorItem Item);

internal sealed partial class GameProgress
{
    internal const int InventoryCapacity = 16;
    public List<ArmorItem> ArmorInventory { get; set; } = [];
    public Guid?[] EquippedArmorIds { get; set; } = new Guid?[4];
    public int ArmorStockLevel { get; set; }
    public List<ArmorItem> ArmorStock { get; set; } = [];
    public List<Guid> FavoriteArmorIds { get; set; } = [];

    public bool TryToggleFavorite(Guid id)
    {
        if (!ArmorInventory.Exists(item => item.Id == id)) return false;
        if (!FavoriteArmorIds.Remove(id)) FavoriteArmorIds.Add(id);
        return true;
    }

    public int SellUnwantedArmor()
    {
        var sold = 0;
        for (var i = ArmorInventory.Count - 1; i >= 0; i--)
            if (TrySellArmor(ArmorInventory[i].Id)) sold++;
        return sold;
    }

    public string ArmorComparison(ArmorItem item)
    {
        var current = EquippedArmor(item.Slot);
        var proposed = Copy();
        if (!proposed.ArmorInventory.Exists(owned => owned.Id == item.Id))
            proposed.ArmorInventory.Add(item);
        proposed.EquippedArmorIds[(int)item.Slot] = item.Id;
        var before = ArmorBonuses;
        var after = proposed.ArmorBonuses;
        static string Compare(string label, double a, double b) =>
            $"{label}: {ArmorEffects.Multiplier(a):0.00}x -> {ArmorEffects.Multiplier(b):0.00}x";
        return $"Equipped: {current?.Name ?? "Empty"}\nResulting armor multipliers:\n" +
            Compare("Movement", before.Movement, after.Movement) + "\n" +
            Compare("Attack power", before.Damage, after.Damage) + "\n" +
            Compare("Attack speed", before.AttackRate, after.AttackRate) + "\n" +
            Compare("Skill power/recovery", before.Skill, after.Skill);
    }

    public ArmorItem? EquippedArmor(ArmorSlot slot)
    {
        var id = EquippedArmorIds[(int)slot];
        if (id is null) return null;
        foreach (var item in ArmorInventory)
            if (item.Id == id) return item;
        return null;
    }

    [JsonIgnore] public ArmorEffects ArmorBonuses
    {
        get
        {
            double movement = 0, damage = 0, rate = 0, skill = 0;
            foreach (var item in ArmorInventory)
            {
                if (EquippedArmorIds[(int)item.Slot] != item.Id) continue;
                var effect = item.Effects;
                movement += effect.Movement;
                damage += effect.Damage;
                rate += effect.AttackRate;
                skill += effect.Skill;
            }
            return new(movement, damage, rate, skill);
        }
    }

    public bool TryCollectArmor(ArmorItem item)
    {
        if (!item.IsValid() || ArmorInventory.Count >= InventoryCapacity ||
            ArmorInventory.Exists(owned => owned.Id == item.Id)) return false;
        ArmorInventory.Add(item);
        return true;
    }

    public bool TryEquipArmor(Guid id)
    {
        var item = ArmorInventory.Find(owned => owned.Id == id);
        if (item is null || EquippedArmorIds[(int)item.Slot] == id) return false;
        EquippedArmorIds[(int)item.Slot] = id;
        return true;
    }

    public bool TryUnequipArmor(Guid id)
    {
        var index = Array.IndexOf(EquippedArmorIds, (Guid?)id);
        if (index < 0) return false;
        EquippedArmorIds[index] = null;
        return true;
    }

    public void PrepareArmorStock(int level)
    {
        if (ArmorStockLevel == level) return;
        ArmorStockLevel = level;
        ArmorStock = [];
        var random = new Random(unchecked(level * 397 ^ 7193));
        foreach (var slot in Enum.GetValues<ArmorSlot>())
            ArmorStock.Add(ArmorItem.Create(random, level, slot));
    }

    public bool TryBuyArmor(Guid id)
    {
        var item = ArmorStock.Find(stock => stock.Id == id);
        if (item is null || Gold < item.BuyPrice || !TryCollectArmor(item)) return false;
        Gold -= item.BuyPrice;
        ArmorStock.Remove(item);
        return true;
    }

    public bool TrySellArmor(Guid id)
    {
        var item = ArmorInventory.Find(owned => owned.Id == id);
        if (item is null || EquippedArmorIds[(int)item.Slot] == id || FavoriteArmorIds.Contains(id)) return false;
        ArmorInventory.Remove(item);
        AddGold(item.SellPrice);
        return true;
    }

    private bool IsArmorValid()
    {
        if (ArmorInventory is null || ArmorInventory.Count > InventoryCapacity ||
            FavoriteArmorIds is null || FavoriteArmorIds.Count > InventoryCapacity ||
            FavoriteArmorIds.Distinct().Count() != FavoriteArmorIds.Count ||
            ArmorStock is null || ArmorStock.Count > 4 || ArmorStockLevel < 0 ||
            EquippedArmorIds is null || EquippedArmorIds.Length != 4) return false;
        var ids = new HashSet<Guid>();
        foreach (var item in ArmorInventory.Concat(ArmorStock))
            if (item is null || !item.IsValid() || !ids.Add(item.Id)) return false;
        for (var slot = 0; slot < 4; slot++)
            if (EquippedArmorIds[slot] is { } id &&
                !ArmorInventory.Exists(item => item.Id == id && (int)item.Slot == slot)) return false;
        if (FavoriteArmorIds.Any(id => !ArmorInventory.Exists(item => item.Id == id))) return false;
        return true;
    }
}
