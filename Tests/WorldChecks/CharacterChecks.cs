using System.Text.Json;
using ArchersAdventure;

internal static class CharacterChecks
{
    public static void Run()
    {
        CheckSword();
        CheckSwordPowerUps();
        CheckWizard();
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
