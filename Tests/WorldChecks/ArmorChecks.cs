using System.Text.Json;
using ArchersAdventure;

internal static class ArmorChecks
{
    public static void Run()
    {
        CheckInventoryAndTrading();
        CheckPersistence();
        CheckModifiers();
        CheckDropsAndPickup();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static ArmorItem Item(ArmorSlot slot, ArmorStyle style, int level = 30) =>
        new() { Slot = slot, Style = style, Level = level, Quality = 2 };

    private static GameProgress Wearing(ArmorStyle style, CharacterClass character = CharacterClass.Archer)
    {
        var progress = new GameProgress { Character = character, SkillUnlocked = true };
        foreach (var slot in Enum.GetValues<ArmorSlot>())
        {
            var item = Item(slot, style);
            Require(progress.TryCollectArmor(item) && progress.TryEquipArmor(item.Id), "Could not equip armor.");
        }
        return progress;
    }

    private static GameWorld World(GameProgress progress, params Enemy[] enemies) =>
        new([], enemies, new Random(17), progress: progress);

    private static Enemy Target(double offset = 120, BatKind kind = BatKind.Normal) => new()
    {
        Kind = kind, X = GameWorld.BaseX + offset, Y = GameWorld.BaseY,
        Speed = 0, ShotCooldown = 100, Timer = 100, HealthScale = 100
    };

    private static void CheckInventoryAndTrading()
    {
        var progress = new GameProgress { Gold = 10000 };
        var first = Item(ArmorSlot.Head, ArmorStyle.Swift);
        var replacement = Item(ArmorSlot.Head, ArmorStyle.Vanguard);
        Require(progress.TryCollectArmor(first) && !progress.TryCollectArmor(first), "Duplicate armor must not be collected.");
        Require(progress.TryCollectArmor(replacement) && progress.TryEquipArmor(first.Id) &&
            progress.TryEquipArmor(replacement.Id) && progress.EquippedArmor(ArmorSlot.Head) == replacement,
            "Equipping must replace only the matching slot.");
        Require(!progress.TrySellArmor(replacement.Id), "Worn items must not be sold.");
        var before = progress.Gold;
        Require(progress.TrySellArmor(first.Id) && progress.Gold == before + first.SellPrice &&
            !progress.TrySellArmor(first.Id), "Armor must sell exactly once.");
        Require(progress.TryUnequipArmor(replacement.Id) && !progress.TryUnequipArmor(replacement.Id), "Unequip must clear the slot.");
        while (progress.ArmorInventory.Count < GameProgress.InventoryCapacity)
            progress.TryCollectArmor(Item(ArmorSlot.Feet, ArmorStyle.Duelist));
        Require(!progress.TryCollectArmor(Item(ArmorSlot.Chest, ArmorStyle.Mystic)), "Inventory must enforce capacity.");
        progress.PrepareArmorStock(5);
        var stock = progress.ArmorStock[0];
        before = progress.Gold;
        Require(!progress.TryBuyArmor(stock.Id) && progress.Gold == before && progress.ArmorStock.Contains(stock),
            "A full inventory must not consume shop stock or gold.");
        var removable = progress.ArmorInventory[^1];
        progress.TrySellArmor(removable.Id);
        before = progress.Gold;
        Require(progress.TryBuyArmor(stock.Id) && progress.Gold == before - stock.BuyPrice &&
            !progress.TryBuyArmor(stock.Id), "Shop armor must charge once and remove purchased stock.");
        progress.PrepareArmorStock(5);
        Require(progress.ArmorStock.Count == 3, "Reopening a shop must not refill stock.");
        progress.PrepareArmorStock(10);
        Require(progress.ArmorStock.Count == 4 && progress.ArmorStock.All(item => item.Level == 10),
            "A new shop level must refresh level-appropriate stock.");
        var poor = new GameProgress();
        poor.PrepareArmorStock(5);
        Require(!poor.TryBuyArmor(poor.ArmorStock[0].Id) && poor.ArmorInventory.Count == 0,
            "Unaffordable armor must not be granted.");
        var low = Item(ArmorSlot.Chest, ArmorStyle.Mystic, 1);
        var high = low with { Id = Guid.NewGuid(), Level = 60 };
        Require(high.Effects.Skill > low.Effects.Skill && high.BuyPrice > low.BuyPrice &&
            high.Effects.AttackRate < 0 && low.Effects.AttackRate < 0, "Level must scale powers and preserve drawbacks.");
    }

    private static void CheckPersistence()
    {
        var progress = Wearing(ArmorStyle.Mystic);
        progress.PrepareArmorStock(10);
        var copy = progress.Copy();
        copy.TryUnequipArmor(copy.ArmorInventory[0].Id);
        copy.TrySellArmor(copy.ArmorInventory[0].Id);
        copy.ArmorStock.Clear();
        Require(progress.ArmorInventory.Count == 4 && progress.EquippedArmor(ArmorSlot.Head) is not null &&
            progress.ArmorStock.Count == 4, "Save and transaction snapshots must not share mutable armor state.");
        var path = Path.Combine(Path.GetTempPath(), $"armor-check-{Guid.NewGuid():N}.json");
        try
        {
            var store = new CheckpointStore(path);
            store.Save(progress);
            var loaded = store.Load();
            loaded.ResetUpgrades();
            loaded.TryChangeClass(CharacterClass.Swordsman);
            Require(loaded.ArmorInventory.Count == 4 && loaded.EquippedArmor(ArmorSlot.Feet) is not null &&
                loaded.ArmorBonuses == progress.ArmorBonuses, "Armor must survive disk reload, session reset and class switching.");
        }
        finally { File.Delete(path); }
        var legacy = JsonSerializer.Deserialize<GameProgress>(
            """{"Version":1,"UnlockedLevel":1,"Gold":0,"DamageLevel":0,"MovementLevel":0,"FireRateLevel":0,"ShieldLevel":0}""")!;
        Require(legacy.IsValid() && legacy.ArmorInventory.Count == 0, "Legacy saves must start with empty equipment.");
        copy = progress.Copy();
        copy.EquippedArmorIds[0] = Guid.NewGuid();
        Require(!copy.IsValid(), "Dangling equipped item IDs must be rejected.");
        copy = progress.Copy();
        copy.ArmorInventory.Add(copy.ArmorInventory[0]);
        Require(!copy.IsValid(), "Duplicate inventory IDs must be rejected.");
        copy = progress.Copy();
        copy.ArmorInventory[0] = copy.ArmorInventory[0] with { Level = -1 };
        Require(!copy.IsValid(), "Invalid armor powers must be rejected.");
    }

    private static void CheckModifiers()
    {
        var baseline = World(new GameProgress());
        var swift = World(Wearing(ArmorStyle.Swift));
        var heavy = World(Wearing(ArmorStyle.Vanguard));
        var x = baseline.PlayerX;
        baseline.Move(1, 0, 0.1);
        swift.Move(1, 0, 0.1);
        heavy.Move(1, 0, 0.1);
        Require(swift.PlayerX > baseline.PlayerX && heavy.PlayerX < baseline.PlayerX, "Armor movement bonuses and penalties must apply.");
        swift.Fire(1, 0);
        swift.UpdateEnemies(swift.DrawTime);
        var arrow = swift.Arrows.Single();
        var arrowX = arrow.X;
        swift.UpdateEnemies(0.01);
        Require(arrow.X - arrowX > (swift.PlayerX - x) / 10, "Armor movement bonuses must also accelerate projectiles.");
        var duelist = World(Wearing(ArmorStyle.Duelist));
        var mystic = World(Wearing(ArmorStyle.Mystic));
        Require(duelist.DrawTime < baseline.DrawTime && mystic.DrawTime > baseline.DrawTime,
            "Armor must modify attack wind-up in both directions.");
        duelist.UseSkill();
        mystic.UseSkill();
        Require(duelist.Progress.SkillCooldown > GameWorld.SkillCooldownSeconds &&
            mystic.Progress.SkillCooldown < GameWorld.SkillCooldownSeconds, "Armor must alter skill recovery.");
        foreach (var style in new[] { ArmorStyle.Swift, ArmorStyle.Vanguard })
        {
            var progress = Wearing(style, CharacterClass.Swordsman);
            progress.DamageLevel = 30;
            var target = Target();
            var sword = World(progress, target);
            sword.Fire(1, 0);
            sword.UpdateEnemies(sword.DrawTime);
            Require(style == ArmorStyle.Swift ? target.DamageTaken < 32 : target.DamageTaken > 32,
                "Armor attack-power tradeoffs must change weapon damage.");
        }
        var wizard = World(Wearing(ArmorStyle.Mystic, CharacterClass.Wizard));
        var weakerWizard = World(Wearing(ArmorStyle.Duelist, CharacterClass.Wizard));
        Require(wizard.InfernoRadius > GameWorld.FireballRadius && weakerWizard.InfernoRadius < GameWorld.FireballRadius,
            "Skill armor must scale Inferno's area in both directions.");
        foreach (var style in new[] { ArmorStyle.Duelist, ArmorStyle.Mystic })
        {
            var target = Target();
            var sword = World(Wearing(style, CharacterClass.Swordsman), target);
            sword.UseSkill();
            Require(style == ArmorStyle.Duelist ? target.DamageTaken < 10 : target.DamageTaken > 10,
                "Skill-power benefits and penalties must change Earthshatter damage.");
        }
    }

    private static void CheckDropsAndPickup()
    {
        var enemies = Enumerable.Range(0, 100).Select(_ => Target(200)).ToArray();
        var progress = new GameProgress { Character = CharacterClass.Wizard, SkillUnlocked = true };
        var world = World(progress, enemies);
        world.Level = 12;
        world.Move(1, 0, 0.00001);
        world.UseSkill();
        world.UpdateEnemies(GameWorld.FireballTravelTime + GameWorld.FireballExpandTime);
        Require(enemies.All(enemy => enemy.Defeated) && world.ArmorDrops.Count is > 0 and < 80 &&
            world.ArmorDrops.All(drop => drop.Item.Level == 12), "Enemy deaths must randomly drop source-level armor.");
        var drops = world.ArmorDrops.Count;
        world.UpdateEnemies(0.1);
        Require(world.ArmorDrops.Count == drops, "Dead enemies must not drop armor again.");
        var boss = Target(200, BatKind.Boss);
        var bossWorld = World(new GameProgress { Character = CharacterClass.Wizard, SkillUnlocked = true }, boss);
        bossWorld.Level = 30;
        bossWorld.Move(1, 0, 0.00001);
        bossWorld.UseSkill();
        bossWorld.UpdateEnemies(GameWorld.FireballTravelTime + GameWorld.FireballExpandTime);
        Require(bossWorld.ArmorDrops.Count == 1 && bossWorld.ArmorDrops[0].Item.Level == 35,
            "Bosses must guarantee stronger armor.");

        var collector = World(new GameProgress());
        var item = Item(ArmorSlot.Head, ArmorStyle.Swift);
        collector.ArmorDrops.Add(new ArmorDrop(collector.PlayerX + 80, collector.PlayerY, item));
        collector.Move(1, 0, 0.5);
        Require(collector.Progress.ArmorInventory.Contains(item) && collector.ArmorDrops.Count == 0,
            "Crossing a loot item must pick it up even when the frame ends past it.");
        while (collector.Progress.ArmorInventory.Count < GameProgress.InventoryCapacity)
            collector.Progress.TryCollectArmor(Item(ArmorSlot.Head, ArmorStyle.Mystic));
        collector.ArmorDrops.Add(new ArmorDrop(collector.PlayerX, collector.PlayerY, Item(ArmorSlot.Feet, ArmorStyle.Swift)));
        var notices = 0;
        collector.ArmorNotice += _ => notices++;
        collector.UpdateEnemies(0.01);
        collector.UpdateEnemies(0.01);
        Require(collector.ArmorDrops.Count == 1 && notices == 1, "Full inventory must leave loot and display one clear notice.");
        var state = collector.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
        var restored = new GameWorld(JsonSerializer.Deserialize<RoundState>(JsonSerializer.Serialize(state))!, collector.Progress);
        Require(restored.ArmorDrops.Count == 1 && restored.ArmorDrops[0].Item.Id == collector.ArmorDrops[0].Item.Id,
            "Ground armor must survive checkpoint reload.");
    }
}
