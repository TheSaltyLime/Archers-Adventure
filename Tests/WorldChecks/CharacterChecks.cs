using System.Text.Json;
using ArchersAdventure;

internal static class CharacterChecks
{
    public static void Run()
    {
        CheckSword();
        CheckSwordCombinations();
        CheckSwordPowerUps();
        CheckWizard();
        CheckProjectileMovementScaling();
        CheckSkills();
        CheckSkillCancellation();
        CheckHighRankDamage();
        CheckShopClassChanges();
        CheckCharacterPersistence();
    }

    private static Enemy EnemyAt(double x, double y) => new()
    {
        X = GameWorld.BaseX + x, Y = GameWorld.BaseY + y, Speed = 0,
        ShotCooldown = 100, Timer = 100, Kind = BatKind.Normal
    };

    private static GameWorld World(CharacterClass character, IEnumerable<Enemy> enemies,
        IEnumerable<Wall>? walls = null) => new([], enemies, new Random(12), walls,
            new GameProgress { Character = character });

    private static void CheckSword()
    {
        var front = EnemyAt(120, 0);
        var adjacent = EnemyAt(110, 50);
        var behind = EnemyAt(-100, 0);
        var distant = EnemyAt(260, 0);
        var sword = World(CharacterClass.Swordsman, [front, adjacent, behind, distant]);
        if (!sword.Fire(1, 0) || sword.Fire(1, 0))
            throw new InvalidOperationException("Sword attacks must respect the attack cooldown.");
        sword.UpdateEnemies(sword.DrawTime / 2);
        if (front.DamageTaken != 0)
            throw new InvalidOperationException("The sword must not hit before its wind-up finishes.");
        sword.UpdateEnemies(sword.DrawTime / 2 + 0.001);
        if (front.DamageTaken != 2 || adjacent.DamageTaken != 2 || behind.DamageTaken != 0 ||
            distant.DamageTaken != 0 || sword.Arrows.Count != 0)
            throw new InvalidOperationException("The sword must cleave its forward arc without firing arrows.");
        sword.UpdateEnemies(0.01);
        if (front.DamageTaken != 2)
            throw new InvalidOperationException("An attack must not repeatedly damage its targets.");

        var protectedEnemy = EnemyAt(120, 0);
        var wall = new Wall(GameWorld.BaseX + 50, (GameWorld.BaseY - 100) / GameWorld.DepthScale,
            GameWorld.BaseX + 70, (GameWorld.BaseY + 100) / GameWorld.DepthScale);
        var blocked = World(CharacterClass.Swordsman, [protectedEnemy], [wall]);
        blocked.Fire(1, 0);
        blocked.UpdateEnemies(blocked.DrawTime + 0.001);
        if (protectedEnemy.DamageTaken != 0)
            throw new InvalidOperationException("Sword attacks must not pass through walls.");
    }

    private static void CheckSwordCombinations()
    {
        var target = new Enemy
        {
            X = GameWorld.BaseX + 120, Y = GameWorld.BaseY,
            Speed = 0, ShotCooldown = 100, Timer = 100, HealthScale = 100
        };
        var sword = World(CharacterClass.Swordsman, [target]);
        var cuts = new HashSet<SwordAttackKind>();
        var reverseCuts = new HashSet<SwordAttackKind>();
        for (var attack = 0; attack < 12; attack++)
        {
            if (!sword.Fire(1, 0)) throw new InvalidOperationException("The next combo attack should be ready.");
            var cut = sword.SwordAttack;
            var reverse = sword.SwordReverse;
            cuts.Add(cut);
            if (reverse) reverseCuts.Add(cut);
            if (sword.Fire(1, 0) || sword.SwordAttack != cut || sword.SwordReverse != reverse)
                throw new InvalidOperationException("Holding attack during cooldown must not skip combo steps.");
            var cooldown = sword.BowCooldown;
            sword.UpdateEnemies(sword.DrawTime - 0.001);
            if (target.DamageTaken != attack * 2)
                throw new InvalidOperationException("Every sword variation must wait for its normal hit time.");
            sword.UpdateEnemies(cooldown - sword.ShotAge + 0.001);
            if (target.DamageTaken != (attack + 1) * 2 || sword.Arrows.Count != 0)
                throw new InvalidOperationException("Combo variations must preserve sword damage, reach, and cooldown.");
        }
        if (cuts.Count != 4 || !reverseCuts.Contains(SwordAttackKind.Diagonal) ||
            !reverseCuts.Contains(SwordAttackKind.Crosswise))
            throw new InvalidOperationException("Continuous attacks must mix overhead, diagonal, crosswise, and reverse-side cuts.");
        sword.UpdateEnemies(1);
        if (sword.Fire(0, 0) || !sword.Fire(1, 0) ||
            sword.SwordAttack != SwordAttackKind.Overhead || sword.SwordReverse)
            throw new InvalidOperationException("An idle pause must return to the opening guard without invalid input advancing the combo.");

        var flurry = World(CharacterClass.Swordsman, []);
        flurry.Progress.FireRateLevel = 20;
        flurry.PowerUps.Add(new PowerUp { X = flurry.PlayerX, Y = flurry.PlayerY, Kind = PowerUpKind.ShotSpeed });
        flurry.Move(1, 0, 0.001);
        foreach (var expected in new[] { SwordAttackKind.Overhead, SwordAttackKind.Diagonal,
            SwordAttackKind.Crosswise, SwordAttackKind.Backhand })
        {
            if (!flurry.Fire(1, 0) || flurry.SwordAttack != expected)
                throw new InvalidOperationException("Attack-speed boosts must preserve the combo sequence.");
            flurry.UpdateEnemies(flurry.BowCooldown + 0.00001);
        }
    }

    private static void CheckSwordPowerUps()
    {
        var front = EnemyAt(120, 0);
        var behind = EnemyAt(-180, 0);
        var sword = World(CharacterClass.Swordsman, [front, behind]);
        sword.PowerUps.Add(new PowerUp { X = sword.PlayerX, Y = sword.PlayerY, Kind = PowerUpKind.Burst });
        sword.Move(1, 0, 0.001);
        sword.Fire(1, 0);
        sword.UpdateEnemies(sword.DrawTime + 0.001);
        if (!front.Defeated || !behind.Defeated || sword.BurstReady || !sword.SwordWhirlwind || sword.Arrows.Count != 0)
            throw new InvalidOperationException("Whirlwind must damage nearby enemies in every direction once.");
        var frozen = EnemyAt(120, 0);
        var frost = World(CharacterClass.Swordsman, [frozen]);
        frost.PowerUps.Add(new PowerUp { X = frost.PlayerX, Y = frost.PlayerY, Kind = PowerUpKind.Frost });
        frost.Move(1, 0, 0.001);
        frost.Fire(1, 0);
        frost.UpdateEnemies(frost.DrawTime + 0.001);
        if (frozen.StunTimer < GameWorld.StunDuration * GameWorld.FrostStunFactor - 0.2)
            throw new InvalidOperationException("Frost blade must apply the extended freeze.");
        var fast = World(CharacterClass.Swordsman, []);
        var normal = World(CharacterClass.Swordsman, []);
        fast.PowerUps.Add(new PowerUp { X = fast.PlayerX, Y = fast.PlayerY, Kind = PowerUpKind.ShotSpeed });
        fast.Move(1, 0, 0.001);
        fast.Fire(1, 0);
        normal.Fire(1, 0);
        if (fast.DrawTime >= normal.DrawTime || fast.BowCooldown >= normal.BowCooldown)
            throw new InvalidOperationException("Flurry must accelerate both wind-up and recovery.");
    }

    private static void CheckWizard()
    {
        var primary = EnemyAt(230, 0);
        var nearby = EnemyAt(235, 65);
        var distant = EnemyAt(230, 200);
        var wizard = World(CharacterClass.Wizard, [primary, nearby, distant]);
        wizard.Fire(1, 0);
        wizard.UpdateEnemies(wizard.DrawTime + 0.001);
        if (wizard.Arrows.Count != 1 || !wizard.Arrows[0].Spell)
            throw new InvalidOperationException("The wizard must release a spell rather than an arrow.");
        wizard.UpdateEnemies(0.2);
        if (primary.DamageTaken != 2 || nearby.DamageTaken != 1 || distant.DamageTaken != 0)
            throw new InvalidOperationException("Fireballs need direct damage and limited splash damage.");
        var wall = new Wall(GameWorld.BaseX + 60, (GameWorld.BaseY - 100) / GameWorld.DepthScale,
            GameWorld.BaseX + 80, (GameWorld.BaseY + 100) / GameWorld.DepthScale);
        var blockedEnemy = EnemyAt(230, 0);
        var blocked = World(CharacterClass.Wizard, [blockedEnemy], [wall]);
        blocked.Fire(1, 0);
        blocked.UpdateEnemies(blocked.DrawTime + 0.3);
        if (blockedEnemy.DamageTaken != 0 || blocked.Arrows.Count != 0)
            throw new InvalidOperationException("A staff tip must not spawn a fireball through a nearby wall.");
        var nova = World(CharacterClass.Wizard, []);
        nova.PowerUps.Add(new PowerUp { X = nova.PlayerX, Y = nova.PlayerY, Kind = PowerUpKind.Burst });
        nova.PowerUps.Add(new PowerUp { X = nova.PlayerX, Y = nova.PlayerY, Kind = PowerUpKind.Frost });
        nova.Move(1, 0, 0.001);
        nova.Fire(1, 0);
        nova.UpdateEnemies(nova.DrawTime + 0.001);
        if (nova.Arrows.Count != GameWorld.BurstArrows || nova.Arrows.Any(a => !a.Spell || !a.Frost) || nova.BurstReady)
            throw new InvalidOperationException("Arcane Nova must release a ring of class-appropriate frost spells.");
        var saved = nova.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
        var restored = new GameWorld(JsonSerializer.Deserialize<RoundState>(JsonSerializer.Serialize(saved))!, nova.Progress);
        if (restored.Arrows.Count != GameWorld.BurstArrows || restored.Arrows.Any(a => !a.Spell || !a.Frost))
            throw new InvalidOperationException("In-flight class spells must retain their form and power-ups after reload.");
    }

    private static void CheckProjectileMovementScaling()
    {
        foreach (var character in new[] { CharacterClass.Archer, CharacterClass.Wizard })
        foreach (var level in new[] { 1, 25, 100 })
        foreach (var upgrades in new[] { 0, 20, 250, 10000 })
        foreach (var haste in new[] { false, true })
        foreach (var rapid in new[] { false, true })
        for (var direction = 0; direction < 8; direction++)
        {
            var world = World(character, []);
            world.Level = level;
            world.Progress.MovementLevel = upgrades;
            if (haste)
                world.PowerUps.Add(new PowerUp { X = world.PlayerX, Y = world.PlayerY, Kind = PowerUpKind.MoveSpeed });
            if (rapid)
                world.PowerUps.Add(new PowerUp { X = world.PlayerX, Y = world.PlayerY, Kind = PowerUpKind.ShotSpeed });
            world.Move(1, 0, 0.000001);
            var angle = direction * Math.Tau / 8;
            var x = Math.Cos(angle);
            var y = Math.Sin(angle);
            var projectedLength = Math.Sqrt(x * x + y * y * GameWorld.DepthScale * GameWorld.DepthScale);
            world.Fire(x / projectedLength, y * GameWorld.DepthScale / projectedLength);
            world.UpdateEnemies(world.DrawTime);
            var arrow = world.Arrows.Single();
            var startX = arrow.X;
            var startY = arrow.Y;
            var playerX = world.PlayerX;
            var playerY = world.PlayerY;
            var multiplier = Math.Pow(GameWorld.PlayerBonusPerLevel, level - 1) *
                (1 + GameProgress.SoftScaled(upgrades, 0.05)) * (haste ? GameWorld.MoveBoostFactor : 1);
            var step = 0.02 / multiplier;
            world.Move(x, y, step);
            world.UpdateEnemies(step);
            var projectileDistance = Math.Sqrt(Math.Pow(arrow.X - startX, 2) + Math.Pow(arrow.Y - startY, 2));
            var playerDistance = Math.Sqrt(Math.Pow(world.PlayerX - playerX, 2) + Math.Pow(world.PlayerY - playerY, 2));
            var expected = (character == CharacterClass.Wizard ? 650 : GameWorld.ArrowSpeed) *
                multiplier * (rapid ? GameWorld.ShotBoostArrowSpeed : 1) * step;
            if (Math.Abs(projectileDistance - expected) > 0.00001 || projectileDistance <= playerDistance)
                throw new InvalidOperationException("Player projectiles must scale with movement bonuses and stay ahead in every direction.");
        }

        foreach (var character in new[] { CharacterClass.Archer, CharacterClass.Wizard })
        {
            var world = World(character, []);
            world.Fire(1, 0);
            world.UpdateEnemies(world.DrawTime);
            var arrow = world.Arrows.Single();
            var startX = arrow.X;
            world.UpdateEnemies(0.01);
            var normalDistance = arrow.X - startX;
            world.Progress.MovementLevel = 250;
            startX = arrow.X;
            world.UpdateEnemies(0.01);
            if (arrow.X - startX <= normalDistance * 4)
                throw new InvalidOperationException("Already-flying projectiles must respond to movement upgrades.");
        }

        var target = EnemyAt(400, 0);
        var wizard = World(CharacterClass.Wizard, [target]);
        wizard.Progress.SkillUnlocked = true;
        wizard.Progress.MovementLevel = 250;
        wizard.Move(1, 0, 0.000001);
        wizard.UseSkill();
        var expectedTravelTime = GameWorld.FireballTravelTime / (1 + GameProgress.SoftScaled(250, 0.05));
        if (Math.Abs(wizard.SkillTravelDuration - expectedTravelTime) > 0.000001)
            throw new InvalidOperationException("Inferno's toss must accelerate with movement upgrades.");
        wizard.UpdateEnemies(wizard.SkillTravelDuration * 0.5);
        if (target.Defeated) throw new InvalidOperationException("Inferno must still travel before exploding.");
        wizard.UpdateEnemies(wizard.SkillTravelDuration * 0.5 + GameWorld.FireballExpandTime);
        if (!target.Defeated)
            throw new InvalidOperationException("The accelerated Inferno must still expand and defeat enemies.");
    }

    private static void CheckSkills()
    {
        var progress = new GameProgress { Gold = 1000, Character = CharacterClass.Wizard };
        var wizard = new GameWorld([], [], new Random(12), progress: progress);
        if (wizard.UseSkill() || !progress.TryPurchase(UpgradeKind.Skill) || progress.Gold != 500 ||
            progress.TryPurchase(UpgradeKind.Skill) || progress.Gold != 500)
            throw new InvalidOperationException("The class skill must be purchased once before use.");
        var saved = JsonSerializer.Deserialize<GameProgress>(JsonSerializer.Serialize(progress))!;
        if (!saved.SkillUnlocked || !saved.IsValid() || new GameProgress().SkillUnlocked)
            throw new InvalidOperationException("Skill purchases must round-trip and legacy saves must default to locked.");

        var near = EnemyAt(400, 0);
        var far = new Enemy { X = GameWorld.BaseX + 900, Y = GameWorld.BaseY,
            Kind = BatKind.Armored, Speed = 0, ShotCooldown = 100, Timer = 100 };
        var outside = EnemyAt(-300, 0);
        var blast = World(CharacterClass.Wizard, [near, far, outside]);
        blast.Progress.SkillUnlocked = true;
        blast.Move(1, 0, 0.001);
        blast.Fire(-1, 0);
        if (!blast.UseSkill() || blast.UseSkill() || blast.SkillEnd.X <= blast.PlayerX)
            throw new InvalidOperationException("Inferno must follow the last movement, not the aim, and enforce cooldown.");
        blast.UpdateEnemies(GameWorld.FireballTravelTime / 2);
        if (near.Defeated || far.Defeated)
            throw new InvalidOperationException("Inferno must travel before expanding.");
        blast.UpdateEnemies(GameWorld.FireballTravelTime / 2 + GameWorld.FireballExpandTime);
        if (!near.Defeated || !far.Defeated || outside.Defeated)
            throw new InvalidOperationException("Inferno must defeat every enemy within its large radius.");
        var gold = blast.Progress.Gold;
        blast.UpdateEnemies(0.1);
        if (blast.Progress.Gold != gold)
            throw new InvalidOperationException("An Inferno must not award gold more than once per enemy.");
        var cave = GameWorld.CreateCave(new Random(5), 5, blast.Progress, false);
        if (cave.UseSkill())
            throw new InvalidOperationException("Skill cooldown must carry between maps.");
        cave.UpdateEnemies(GameWorld.SkillCooldownSeconds);
        if (!cave.UseSkill())
            throw new InvalidOperationException("Skills must become available again after their cooldown.");

        var wall = new Wall(GameWorld.BaseX + 200, (GameWorld.BaseY - 500) / GameWorld.DepthScale,
            GameWorld.BaseX + 220, (GameWorld.BaseY + 500) / GameWorld.DepthScale);
        var sheltered = EnemyAt(260, 0);
        var blocked = World(CharacterClass.Wizard, [sheltered], [wall]);
        blocked.Progress.SkillUnlocked = true;
        blocked.Move(1, 0, 0.001);
        blocked.UseSkill();
        blocked.UpdateEnemies(GameWorld.FireballTravelTime + GameWorld.FireballExpandTime);
        if (!sheltered.Defeated || blocked.SkillEnd.X >= wall.Left)
            throw new InvalidOperationException("Inferno must stop at walls but its blast must reach enemies in its radius.");

        var front = EnemyAt(500, 0);
        var rear = EnemyAt(-200, 0);
        var archer = World(CharacterClass.Archer, [front, rear]);
        archer.Progress.SkillUnlocked = true;
        archer.Move(1, 0, 0.001);
        if (!archer.UseSkill() || front.DamageTaken != 6 || rear.DamageTaken != 0)
            throw new InvalidOperationException("Piercing Volley must damage enemies in its forward cone.");
        var close = EnemyAt(-200, 0);
        var distant = EnemyAt(400, 0);
        var sword = World(CharacterClass.Swordsman, [close, distant]);
        sword.Progress.SkillUnlocked = true;
        if (!sword.UseSkill() || close.DamageTaken != 10 || distant.DamageTaken != 0)
            throw new InvalidOperationException("Earthshatter must damage nearby enemies in every direction.");
        var room = GameWorld.CreateShop(5, sword.Progress);
        sword.Progress.SkillCooldown = 0;
        if (room.UseSkill())
            throw new InvalidOperationException("Skills must not be used in the safe shop.");
        sword.Progress.ResetUpgrades();
        if (sword.Progress.SkillUnlocked || sword.Progress.SkillCooldown != 0)
            throw new InvalidOperationException("Class skills must reset alongside other session upgrades.");

        var castleProgress = new GameProgress { Character = CharacterClass.Wizard, SkillUnlocked = true };
        var castle = GameWorld.CreateCastle(5, castleProgress, 0, false);
        castle.Enemies[0].X = castle.PlayerX;
        castle.Enemies[0].Y = castle.PlayerY - 200;
        if (!castle.UseSkill()) throw new InvalidOperationException("A purchased skill should be usable in a castle.");
        castle.UpdateEnemies(GameWorld.FireballTravelTime + GameWorld.FireballExpandTime);
        if (castle.Enemies[0].DamageTaken != 0)
            throw new InvalidOperationException("The castle boss must remain protected until its room is unlocked.");
    }

    private static void CheckSkillCancellation()
    {
        var target = EnemyAt(400, 0);
        var wizard = World(CharacterClass.Wizard, [target]);
        wizard.Progress.SkillUnlocked = true;
        wizard.Move(1, 0, 0.001);
        wizard.UseSkill();
        var shop = GameWorld.CreateShop(5, wizard.Progress);
        shop.TakePlayerState(wizard);
        wizard.TakePlayerState(shop);
        wizard.UpdateEnemies(GameWorld.FireballTravelTime + GameWorld.FireballExpandTime);
        if (target.Defeated || !double.IsPositiveInfinity(wizard.SkillAge) || wizard.Progress.SkillCooldown <= 0)
            throw new InvalidOperationException("Returning to a map must cancel its old skill without resetting cooldown.");

        var caught = World(CharacterClass.Wizard, [EnemyAt(0, 0)]);
        caught.Progress.SkillUnlocked = true;
        caught.UseSkill();
        caught.UpdateEnemies(0.01);
        if (caught.TimesCaught != 1 || !double.IsPositiveInfinity(caught.SkillAge) || caught.Progress.SkillCooldown <= 0)
            throw new InvalidOperationException("Being tagged must cancel the active skill without resetting cooldown.");
    }

    private static void CheckHighRankDamage()
    {
        foreach (var character in Enum.GetValues<CharacterClass>())
        foreach (var skill in new[] { false, true })
        {
            var target = EnemyAt(120, 0);
            target.DamageTaken = 1;
            var world = World(character, [target]);
            world.Progress.DamageLevel = int.MaxValue;
            world.Progress.SkillUnlocked = true;
            world.Move(1, 0, 0.001);
            if (skill) world.UseSkill();
            else world.Fire(1, 0);
            world.UpdateEnemies(skill
                ? GameWorld.FireballTravelTime + GameWorld.FireballExpandTime
                : world.DrawTime + 0.3);
            world.UpdateEnemies(0.1);
            if (!target.Defeated || target.DamageTaken < 0 || world.Progress.Gold != target.GoldReward)
                throw new InvalidOperationException("High-rank attacks and skills must not overflow damage or repeat rewards.");
        }
    }

    private static void CheckShopClassChanges()
    {
        foreach (var character in Enum.GetValues<CharacterClass>())
        {
            var progress = new GameProgress
            {
                Character = character == CharacterClass.Archer ? CharacterClass.Wizard : CharacterClass.Archer,
                Gold = 2000, UnlockedLevel = 10
            };
            foreach (var kind in new[] { UpgradeKind.Damage, UpgradeKind.Damage,
                UpgradeKind.Movement, UpgradeKind.Movement, UpgradeKind.Movement,
                UpgradeKind.FireRate, UpgradeKind.Shield, UpgradeKind.Skill })
                if (!progress.TryPurchase(kind)) throw new InvalidOperationException("Could not prepare purchased upgrades.");
            var surface = new GameWorld([], [], new Random(2), progress: progress) { Level = 5 };
            var cave = GameWorld.CreateCave(new Random(5), 5, progress, false);
            var castle = GameWorld.CreateCastle(5, progress, 0, false);
            var shop = GameWorld.CreateShop(5, progress);
            surface.PowerUps.Add(new PowerUp { X = surface.PlayerX, Y = surface.PlayerY, Kind = PowerUpKind.Shield });
            surface.Move(1, 0, 0.001);
            surface.Arrows.Add(new Arrow { X = surface.PlayerX, Y = surface.PlayerY, Dx = 1 });
            surface.Fire(1, 0);
            shop.TakePlayerState(surface);
            progress.Round = surface.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
            if (progress.ClassChangeRefund != 430 || !progress.TryChangeClass(character) ||
                progress.Gold != 1570 || progress.Character != character ||
                progress.DamageLevel != 0 || progress.MovementLevel != 0 || progress.FireRateLevel != 0 ||
                progress.ShieldLevel != 0 || progress.SkillUnlocked || progress.SkillCooldown != 0 ||
                progress.UnlockedLevel != 10)
                throw new InvalidOperationException("Switching class must reset purchases and refund half of actual cumulative costs.");
            foreach (var world in new[] { surface, cave, castle, shop })
            {
                world.ApplyShopClassChange(shop);
                if (world.Character != character || world.Arrows.Count != 0 || world.BowCooldown != 0 ||
                    world.ShieldCharges > 1)
                    throw new InvalidOperationException("The class change must clear old weapons and purchased shield charges in every map.");
            }
            if (progress.TryChangeClass(character) || progress.TryChangeClass((CharacterClass)99) ||
                progress.Gold != 1570 || progress.ClassChangeRefund != 0)
                throw new InvalidOperationException("Repeated or invalid class changes must not grant a second refund.");
            var saved = JsonSerializer.Deserialize<GameProgress>(JsonSerializer.Serialize(progress))!;
            var restored = new GameWorld(saved.Round!, saved);
            restored.UpdateEnemies(0.5);
            if (!saved.IsValid() || restored.Character != character || restored.Arrows.Count != 0 ||
                saved.Round!.ShieldCharges > 1 || restored.Level != 5)
                throw new InvalidOperationException("The new class and reset combat state must survive checkpoint reload.");
            surface.ReturnFromShop(shop);
            if (surface.Character != character)
                throw new InvalidOperationException("Leaving the shop must retain the new class.");
            if (!progress.TryChangeClass(character == CharacterClass.Wizard ? CharacterClass.Archer : CharacterClass.Wizard) ||
                progress.Gold != 1570)
                throw new InvalidOperationException("Switching without purchases must preserve unspent gold.");
        }

        var rich = new GameProgress { Gold = int.MaxValue - 10, SkillUnlocked = true };
        if (!rich.TryChangeClass(CharacterClass.Wizard) || rich.Gold != int.MaxValue)
            throw new InvalidOperationException("Class refunds must saturate instead of overflowing gold.");
        var large = new GameProgress
        {
            DamageLevel = int.MaxValue, MovementLevel = int.MaxValue,
            FireRateLevel = int.MaxValue, ShieldLevel = int.MaxValue
        };
        if (large.ClassChangeRefund != int.MaxValue || !large.TryChangeClass(CharacterClass.Swordsman) ||
            large.Gold != int.MaxValue)
            throw new InvalidOperationException("Cumulative upgrade refunds must not overflow at large ranks.");
    }

    private static void CheckCharacterPersistence()
    {
        foreach (var character in Enum.GetValues<CharacterClass>())
        {
            var progress = new GameProgress { Character = character };
            var world = new GameWorld(new Random(22), level: 1, progress: progress);
            world.Move(1, 1, 0.1);
            if (!world.Moving || world.WalkPhase <= 0 || !double.IsFinite(world.PlayerX))
                throw new InvalidOperationException("Each class needs normal diagonal movement and an advancing walk cycle.");
            var castle = GameWorld.CreateCastle(1, progress, 0, false);
            var cave = GameWorld.CreateCave(new Random(15), 1, progress, true);
            var shop = GameWorld.CreateShop(5, progress);
            if (castle.Character != character || cave.Character != character || shop.Character != character ||
                new GameWorld(new Random(23), level: 2, progress: progress).Character != character)
                throw new InvalidOperationException("The chosen class must carry into later levels and all interior maps.");
            progress.Round = world.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
            var saved = JsonSerializer.Deserialize<GameProgress>(JsonSerializer.Serialize(progress))!;
            if (!saved.IsValid() || saved.Character != character ||
                new GameWorld(saved.Round!, saved).Character != character)
                throw new InvalidOperationException("Character choice must survive a checkpoint round-trip.");
            progress.Character = CharacterClass.Archer;
            if (world.Character != character)
                throw new InvalidOperationException("An active world's class must not change midway through a level.");
        }
        var legacy = new GameProgress();
        if (legacy.Character != CharacterClass.Archer || !legacy.IsValid())
            throw new InvalidOperationException("Legacy saves must default to the existing archer.");
        legacy.Character = (CharacterClass)99;
        if (legacy.IsValid()) throw new InvalidOperationException("Invalid character values must be rejected.");
    }
}
