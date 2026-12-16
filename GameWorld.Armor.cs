namespace ArchersAdventure;

internal sealed partial class GameWorld
{
    internal const int MaxArmorDrops = 80;
    public List<ArmorDrop> ArmorDrops { get; } = [];
    public event Action<string>? ArmorNotice;
    private bool _inventoryFullNotice;
    internal double ArmorSkillMultiplier => ArmorEffects.Multiplier(Progress.ArmorBonuses.Skill);
    internal double InfernoRadius => FireballRadius * ArmorSkillMultiplier;

    private void DropArmor(Enemy enemy)
    {
        if (ArmorDrops.Count >= MaxArmorDrops) return;
        if (enemy.Kind != BatKind.Boss && _random.NextDouble() >= 0.23) return;
        var bonus = enemy.Kind switch { BatKind.Boss => 5, BatKind.Elite => 3, BatKind.Golem => 2, _ => 0 };
        var level = (int)Math.Min(1000L, (long)Level + bonus);
        ArmorDrops.Add(new ArmorDrop(enemy.X, enemy.Y, ArmorItem.Create(_random, level)));
    }

    private void CollectArmor(double startX, double startY, double endX, double endY)
    {
        if (Progress.ArmorInventory.Count < GameProgress.InventoryCapacity) _inventoryFullNotice = false;
        for (var i = ArmorDrops.Count - 1; i >= 0; i--)
        {
            var drop = ArmorDrops[i];
            if (!SegmentEntry(startX, startY, endX, endY, drop.X, drop.Y, 44, 44 * DepthScale).HasValue)
                continue;
            if (Progress.TryCollectArmor(drop.Item))
            {
                ArmorDrops.RemoveAt(i);
                ArmorNotice?.Invoke($"Picked up {drop.Item.Name}. Press I to equip.");
                ProgressChanged?.Invoke();
            }
            else if (!_inventoryFullNotice)
            {
                _inventoryFullNotice = true;
                ArmorNotice?.Invoke("Inventory full (16/16). Sell unused armor at a shop; this item stays on the ground.");
            }
        }
    }
}
