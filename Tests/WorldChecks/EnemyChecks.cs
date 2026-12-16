using ArchersAdventure;

internal static class EnemyChecks
{
    public static void Run()
    {
        CheckSpeedAndChase();
        CheckBatVarietyAndNavigation();
        CheckExplorationAndCheckpoint();
        CheckContactRespawn();
        CheckFlagTeleport();
        CheckBow();
        CheckFrameAndProjectileTiming();
        CheckPowerUps();
        CheckShieldAndFrost();
        CheckShieldKnockback();
        CheckLevels();
        CheckWalls();
        CheckMaze();
        CheckBurst();
        CheckEnemyHitbox();
        CheckGeneratedEnemies();
        CheckEconomyAndUpgrades();
        CheckCreatureUnlocks();
        CheckBossForms();
        CheckShops();
        CheckCastleEncounter();
    }

    internal static void CheckCastleEncounter()
    {
        var explored = new bool[ExplorationMap.Size * ExplorationMap.Size];
        foreach (var level in new[] { 1, 5, 20 })
        {
            var generated = new GameWorld(new Random(124 + level), level: level);
            var gate = generated.Castle ?? throw new InvalidOperationException("Every overworld needs a castle.");
            if (generated.Caves.Any(c => Distance(c.X, c.Y, gate.X, gate.Y) < 500) ||
                generated.Shop is { } hut && Distance(hut.X, hut.Y, gate.X, gate.Y) < 500)
                throw new InvalidOperationException("The castle must not overlap another entrance.");
            var state = generated.CaptureRound(explored);
            if (!state.IsValid() || new GameWorld(state, generated.Progress).Castle != gate)
                throw new InvalidOperationException("The castle position must survive a save round-trip.");
            state.Castle = null;
            if (new GameWorld(state, generated.Progress).Castle is null)
                throw new InvalidOperationException("Older saves need a castle when restored.");
        }

        var surfaceState = new GameWorld(new Random(42)).CaptureRound(explored);
        var entrance = surfaceState.Castle!.Value;
        surfaceState.PlayerX = entrance.X;
        surfaceState.PlayerY = entrance.Y + 300;
        surfaceState.Rocks = [];
        surfaceState.Walls = [];
        surfaceState.Enemies = [];
        var progress = new GameProgress();
        var surface = new GameWorld(surfaceState, progress);
        surface.Move(0, -1, 0.01);
        surface.Move(0, -1, 1.1);
        if (!surface.PendingCastle)
            throw new InvalidOperationException("Approaching the castle gate should enter the arena.");

        var arena = GameWorld.CreateCastle(1, progress, 0, false);
        arena.EnterCastleFrom(surface);
        var boss = arena.Enemies.Single(e => e.Kind == BatKind.Boss);
        if (!arena.IsCastle || boss.Kind != BatKind.Boss || boss.MaxHealth < 60 || arena.LivingBoss != boss)
            throw new InvalidOperationException("The castle needs one high-health boss on every level.");
        if (arena.CastleGuardsRemaining != 4 || arena.Walls.Count != 4 || arena.CurrentCastleRoom != 0)
            throw new InvalidOperationException("The castle needs two guarded rooms before its boss room.");
        arena.UpdateEnemies(0.01, 4000, 3000);
        if (boss.Chasing || boss.SpecialCharge > 0 || arena.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("The boss must wait in its own room.");
        if (arena.Enemies.Where(e => e.CastleGuard && e.CastleRoom == 0).Any(e => !e.Chasing) ||
            arena.Enemies.Where(e => e.CastleGuard && e.CastleRoom == 1).Any(e => e.Chasing))
            throw new InvalidOperationException("Only guards in the player's room should engage.");
        arena.Arrows.Add(new Arrow { X = boss.X, Y = boss.Y - 60, Dy = 1 });
        arena.UpdateEnemies(0.01, 4000, 3000);
        arena.Arrows.Clear();
        if (boss.DamageTaken != 0)
            throw new InvalidOperationException("The locked boss room must prevent sniping the boss early.");
        MoveTo(arena, GameWorld.CastlePartitionDoorX(0), arena.PlayerY);
        MoveTo(arena, arena.PlayerX, GameWorld.BaseY);
        if (arena.CurrentCastleRoom != 1)
            throw new InvalidOperationException("The first doorway must connect the guard rooms.");
        MoveTo(arena, GameWorld.CastlePartitionDoorX(1), arena.PlayerY);
        MoveTo(arena, arena.PlayerX, GameWorld.BaseY - 700);
        if (arena.CurrentCastleRoom == 2)
            throw new InvalidOperationException("The boss room stays locked until all guards are defeated.");
        arena.Enemies[1].DamageTaken = 3;
        surface.RecordCastleBoss(arena);
        var guardSave = surface.CaptureRound(explored);
        var guardReload = GameWorld.CreateCastle(1, progress, 0, false, guardSave.CastleGuardDamage);
        if (!guardSave.IsValid() || guardReload.Enemies[1].DamageTaken != 3)
            throw new InvalidOperationException("Guard damage must survive a checkpoint.");
        foreach (var guard in arena.Enemies.Where(e => e.CastleGuard)) guard.DamageTaken = guard.MaxHealth;
        MoveTo(arena, arena.PlayerX, GameWorld.BaseY - 700);
        if (arena.CurrentCastleRoom != 2)
            throw new InvalidOperationException("Defeating the guards must open the boss room.");
        MoveTo(arena, GameWorld.BaseX, arena.PlayerY);
        boss.Speed = 0;
        boss.ShotCooldown = 0;
        boss.SpecialCooldown = 100;
        arena.UpdateEnemies(0.01, 4000, 3000);
        if (arena.EnemyProjectiles.Count != 3)
            throw new InvalidOperationException("The castle boss must fire an aimed volley.");
        arena.EnemyProjectiles.Clear();
        boss.ShotCooldown = 100;
        boss.SpecialCooldown = 0;
        arena.UpdateEnemies(0.01, 4000, 3000);
        if (boss.SpecialCharge <= 0) throw new InvalidOperationException("The radial attack must be telegraphed.");
        arena.UpdateEnemies(boss.ChargeTime + 0.01, 4000, 3000);
        if (arena.EnemyProjectiles.Count != GameWorld.BossBlastCount)
            throw new InvalidOperationException("The castle boss must fire a radial blast.");

        boss.DamageTaken = 7;
        surface.RecordCastleBoss(arena);
        var partial = surface.CaptureRound(explored);
        if (!partial.IsValid() || GameWorld.CreateCastle(1, progress, partial.CastleBossDamage, partial.CastleCleared)
            .Enemies.Single(e => e.Kind == BatKind.Boss).DamageTaken != 7)
            throw new InvalidOperationException("Boss damage must persist across saves.");
        arena.EnemyProjectiles.Clear();
        progress.DamageLevel = boss.MaxHealth;
        arena.Arrows.Add(new Arrow { X = boss.X, Y = boss.Y - 60, Dy = 1 });
        arena.UpdateEnemies(0.01, 4000, 3000);
        if (!boss.Defeated || progress.Gold != 325)
            throw new InvalidOperationException("Defeating the castle boss must award the bonus once.");
        surface.RecordCastleBoss(arena);
        var cleared = surface.CaptureRound(explored);
        var saved = System.Text.Json.JsonSerializer.Serialize(new GameProgress { Gold = progress.Gold, Round = cleared });
        var loaded = System.Text.Json.JsonSerializer.Deserialize<GameProgress>(saved)
            ?? throw new InvalidOperationException("The castle checkpoint could not be read.");
        if (!loaded.IsValid() || loaded.Round?.Castle != entrance || !loaded.Round.CastleCleared)
            throw new InvalidOperationException("Castle state must survive checkpoint serialization.");
        var restored = new GameWorld(loaded.Round, progress);
        var revisited = GameWorld.CreateCastle(1, progress, restored.CastleBossDamage, restored.CastleCleared);
        revisited.UpdateEnemies(1);
        if (!cleared.IsValid() || !revisited.Enemies.All(e => e.Defeated) || progress.Gold != 325)
            throw new InvalidOperationException("A cleared castle must stay cleared without repeating its reward.");

        revisited.EnterCastleFrom(surface);
        revisited.Move(0, -1, 0.05);
        revisited.Move(0, 1, 2);
        if (!revisited.ExitRequested) throw new InvalidOperationException("The south door must lead out of the castle.");
        surface.ReturnFromCastle(revisited);
        if (surface.PendingCastle || surface.PlayerX != entrance.X || surface.PlayerY != entrance.Y)
            throw new InvalidOperationException("Leaving must return the player safely to the entrance.");

        surfaceState.HasFlag = true;
        var flagSurface = new GameWorld(surfaceState, new GameProgress());
        var flagArena = GameWorld.CreateCastle(1, flagSurface.Progress, 0, false);
        flagArena.EnterCastleFrom(flagSurface);
        if (!flagArena.HasFlag) throw new InvalidOperationException("The flag must follow the player into the castle.");
        flagArena.EnemyProjectiles.Add(new EnemyProjectile
            { X = flagArena.PlayerX, Y = flagArena.PlayerY, Dx = 1, Speed = 1 });
        flagArena.UpdateEnemies(0.01);
        var snapshot = flagSurface.CaptureRound(explored);
        flagArena.CopyCastlePlayerToRound(snapshot);
        flagSurface.ReturnFromCastle(flagArena);
        if (snapshot.HasFlag || flagSurface.HasFlag)
            throw new InvalidOperationException("Losing the flag in the castle must persist on exit and save.");
    }

    private static void MoveTo(GameWorld world, double x, double y)
    {
        world.Move(Math.Sign(x - world.PlayerX), 0, Math.Abs(x - world.PlayerX) / GameWorld.Speed);
        world.Move(0, Math.Sign(y - world.PlayerY), Math.Abs(y - world.PlayerY) / GameWorld.DepthScale / GameWorld.Speed);
    }

    private static void CheckShops()
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            if (new GameWorld(new Random(seed), null, null, 4).Shop is not null ||
                new GameWorld(new Random(seed), null, null, 6).ShopCaveIndex != -1)
                throw new InvalidOperationException("Shops only appear on every fifth level.");
            var surface = new GameWorld(new Random(seed), null, null, 10);
            var hutOnSurface = surface.Shop is not null;
            if (hutOnSurface == (surface.ShopCaveIndex >= 0) || surface.ShopCaveIndex >= surface.Caves.Count)
                throw new InvalidOperationException("The shop hut is on the surface or in exactly one cave.");
            var expected = hutOnSurface
                ? (surface.Shop!.Value.X, surface.Shop.Value.Y)
                : (surface.Caves[surface.ShopCaveIndex].X, surface.Caves[surface.ShopCaveIndex].Y);
            if (surface.ShopGuideTarget(surface) != expected || surface.ShopGuideDirection(surface) is null)
                throw new InvalidOperationException("The shop guide must point to the hut or its cave.");
            var restored = new GameWorld(surface.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]),
                surface.Progress);
            if (restored.Shop != surface.Shop || restored.ShopCaveIndex != surface.ShopCaveIndex ||
                restored.ShopGuideTarget(restored) != expected)
                throw new InvalidOperationException("The shop must survive a save round-trip.");
            var cave = GameWorld.CreateCave(new Random(seed), 10, surface.Progress, false, true);
            if (cave.Shop is not { } caveHut || cave.ShopGuideTarget(surface) != (caveHut.X, caveHut.Y))
                throw new InvalidOperationException("The shop guide must point to the hut inside its cave.");
            var otherCave = GameWorld.CreateCave(new Random(seed), 10, surface.Progress, false);
            if (otherCave.ShopGuideTarget(surface) != (GameWorld.BaseX, GameWorld.BaseY))
                throw new InvalidOperationException("The shop guide must lead out of another cave.");
            if (!hutOnSurface)
            {
                var state = surface.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
                state.HasFlag = true;
                state.PlayerX = expected.X;
                state.PlayerY = expected.Y + 300;
                state.Rocks = [];
                state.Walls = [];
                state.Enemies = [];
                var escort = new GameWorld(state, surface.Progress);
                for (var step = 0; step < 200 && escort.PendingCave is null; step++)
                    escort.Move(0, -1, 0.02);
                if (escort.PendingCave != surface.ShopCaveIndex)
                    throw new InvalidOperationException("The princess must be able to enter the shop cave.");
                var escortCave = GameWorld.CreateCave(new Random(seed), 10, surface.Progress, false, true);
                escortCave.TakePlayerState(escort);
                if (!escortCave.HasFlag)
                    throw new InvalidOperationException("The princess must accompany the player into the shop cave.");
            }
        }

        var room = GameWorld.CreateShop(10, new GameProgress());
        var shopSurface = new GameWorld(new Random(5), level: 10);
        var noShopSurface = new GameWorld(new Random(5), level: 4);
        var castle = GameWorld.CreateCastle(1, shopSurface.Progress, 0, true);
        if (room.ShopGuideTarget(shopSurface) is not null ||
            noShopSurface.ShopGuideTarget(noShopSurface) is not null ||
            castle.ShopGuideTarget(noShopSurface) is not null ||
            castle.ShopGuideTarget(shopSurface) != (GameWorld.BaseX, GameWorld.CastleDoorY + 40))
            throw new InvalidOperationException("Shop guidance must appear only outside a shop on shop levels.");
        MoveTo(castle, GameWorld.CastlePartitionDoorX(0), castle.PlayerY);
        MoveTo(castle, castle.PlayerX, GameWorld.BaseY);
        if (castle.ShopGuideTarget(shopSurface) !=
            (GameWorld.CastlePartitionDoorX(0), GameWorld.CastlePartitionY(0) + 100))
            throw new InvalidOperationException("Shop guidance must lead through the castle doorway.");
        MoveTo(castle, GameWorld.CastlePartitionDoorX(1), castle.PlayerY);
        MoveTo(castle, castle.PlayerX, GameWorld.BaseY - 700);
        if (castle.ShopGuideTarget(shopSurface) !=
            (GameWorld.CastlePartitionDoorX(1), GameWorld.CastlePartitionY(1) + 100))
            throw new InvalidOperationException("Shop guidance must lead out of the boss room.");
        if (!room.IsShop || room.Enemies.Count != 0 || room.Hazards.Count != 0 || room.NearShopkeeper)
            throw new InvalidOperationException("The shop is a safe room.");
        for (var i = 0; i < 200 && !room.ExitRequested; i++) room.Move(0, 1, 0.1);
        if (!room.ExitRequested) throw new InvalidOperationException("Walking out of the door leaves the shop.");
        room.ClearExitRequest();
        for (var i = 0; i < 200; i++) room.Move(0, -1, 0.1);
        if (!room.NearShopkeeper) throw new InvalidOperationException("The shopkeeper can be reached.");
    }

    private static void CheckBossForms()
    {
        for (var seed = 1; seed <= 12; seed++)
        {
            foreach (var level in new[] { 5, 10, 15 })
            {
                var boss = new GameWorld(new Random(seed), null, null, level).Enemies.Single(e => e.Kind == BatKind.Boss);
                if (boss.Form == BatKind.Slime && level < 3 || boss.Form == BatKind.Spider && level < 6 ||
                    boss.Form == BatKind.Wraith && level < 9 || boss.Form == BatKind.Golem && level < 12)
                {
                    throw new InvalidOperationException("Boss forms should follow the monster unlock levels.");
                }
            }
        }

        foreach (var form in new[] { BatKind.Slime, BatKind.Spider, BatKind.Wraith, BatKind.Golem })
        {
            var boss = new Enemy
            {
                X = GameWorld.BaseX + 400, Y = GameWorld.BaseY, Kind = BatKind.Boss, BossForm = form,
                Speed = 0, Chasing = true, Timer = 100, SpecialCooldown = 0
            };
            var world = CreateWorld(boss);
            world.UpdateEnemies(0.01);
            world.UpdateEnemies(boss.ChargeTime + 0.1);
            var ok = form switch
            {
                BatKind.Slime => world.Puddles.Count >= 12,
                BatKind.Spider => world.EnemyProjectiles.Count(p => p.Web) >= 9,
                BatKind.Wraith => world.EnemyProjectiles.Count(p => p.Phase) >= 14,
                _ => world.EnemyProjectiles.Count(p => p.Shock) >= 16
            };
            if (!ok) throw new InvalidOperationException($"Giant {form} boss should use its special attack.");
        }
    }

    private static void CheckCreatureUnlocks()
    {
        for (var seed = 1; seed <= 5; seed++)
        {
            foreach (var level in new[] { 1, 2, 5, 8, 11, 14 })
            {
                var kinds = new GameWorld(new Random(seed), null, null, level).Enemies.Select(e => e.Kind).ToList();
                if (level < 3 && kinds.Any(k => k >= BatKind.Slime) ||
                    level < 6 && kinds.Contains(BatKind.Spider) ||
                    level < 9 && kinds.Contains(BatKind.Wraith) ||
                    level < 12 && kinds.Contains(BatKind.Golem))
                {
                    throw new InvalidOperationException("New enemy types should only appear at their unlock level.");
                }
            }
        }

        var web = new GameWorld(Array.Empty<Rock>(), [new Enemy { X = 0, Y = 0, Speed = 0, Timer = 100 }], new Random(1));
        web.EnemyProjectiles.Add(new EnemyProjectile { X = web.PlayerX, Y = web.PlayerY, Dx = 1, Speed = 500, Web = true });
        web.UpdateEnemies(0.05);
        if (web.PlayerSlowTimer <= 0 || web.TimesCaught != 0)
        {
            throw new InvalidOperationException("A web should slow the player without catching them.");
        }
    }

    private static GameWorld CreateWorld(Enemy enemy, int seed = 1) =>
        new(Array.Empty<Rock>(), [enemy], new Random(seed));

    private static void CheckSpeedAndChase()
    {
        var enemy = new Enemy { X = GameWorld.BaseX + 1000, Y = GameWorld.BaseY, Heading = Math.PI, Timer = 100 };
        var world = CreateWorld(enemy);
        world.UpdateEnemies(1);
        Near(GameWorld.BaseX + 1000 - enemy.X, GameWorld.EnemySpeed, "Enemy moves at its set speed");
        if (GameWorld.EnemySpeed != 225)
        {
            throw new InvalidOperationException("Enemies must move at 75% of the player's 300 speed.");
        }

        var unseen = new Enemy { X = GameWorld.BaseX + 1500, Y = GameWorld.BaseY - 300, Timer = 100, Heading = 0 };
        var unseenWorld = CreateWorld(unseen, 3);
        unseenWorld.UpdateEnemies(0.05);
        if (unseen.Chasing)
        {
            throw new InvalidOperationException("Enemies off screen should keep roaming, not chase.");
        }

        var chaser = new Enemy { X = GameWorld.BaseX + 1500, Y = GameWorld.BaseY - 300 };
        var chaseWorld = CreateWorld(chaser, 3);
        var start = Distance(chaser.X, chaser.Y, chaseWorld.PlayerX, chaseWorld.PlayerY);
        chaseWorld.UpdateEnemies(0.05, 4000, 3000);
        if (!chaser.Chasing)
        {
            throw new InvalidOperationException("An enemy entering the screen should start chasing.");
        }

        for (var i = 0; i < 400; i++)
        {
            chaseWorld.UpdateEnemies(0.05, 100, 100);
            if (chaseWorld.TimesCaught > 0)
            {
                break;
            }
        }

        if (chaseWorld.TimesCaught == 0 &&
            Distance(chaser.X, chaser.Y, chaseWorld.PlayerX, chaseWorld.PlayerY) >= start)
        {
            throw new InvalidOperationException("A chasing enemy should keep closing in even off screen.");
        }

        var other = new Enemy { X = GameWorld.BaseX + 100, Y = GameWorld.BaseY, Chasing = true };
        var catcher = new Enemy { X = GameWorld.BaseX + 10, Y = GameWorld.BaseY };
        var caughtWorld = new GameWorld(Array.Empty<Rock>(), [catcher, other], new Random(2));
        caughtWorld.UpdateEnemies(0.001, 100, 100);
        if (caughtWorld.TimesCaught != 1 || other.Chasing)
        {
            throw new InvalidOperationException("Catching the player should end every chase.");
        }
    }

    private static void CheckContactRespawn()
    {
        var enemy = new Enemy { X = 4000, Y = 2000, Timer = 100 };
        var world = CreateWorld(enemy);
        world.Move(-1, 0, 1);
        var movedX = world.PlayerX;
        enemy.X = movedX - 30;
        enemy.Y = world.PlayerY;
        world.UpdateEnemies(0.001);
        Near(world.PlayerX, GameWorld.BaseX, "Touched player respawns at center horizontally");
        Near(world.PlayerY, GameWorld.BaseY, "Touched player respawns at center vertically");
        if (world.TimesCaught != 1 || Distance(enemy.X, enemy.Y, GameWorld.BaseX, GameWorld.BaseY) < 1000)
        {
            throw new InvalidOperationException("A touching enemy should be relocated away from the base.");
        }
    }

    private static void CheckFlagTeleport()
    {
        var enemy = new Enemy { X = 0, Y = 0, Timer = 100 };
        var world = CreateWorld(enemy);
        enemy.X = 100;
        enemy.Y = 100;
        world.Move(0, -1,         400.0 / GameWorld.DepthScale / 330);
                world.Move(1, 0, 1000.0 / 330);
        if (!world.HasFlag)
        {
            throw new InvalidOperationException("Test setup should have collected the flag.");
        }

        var oldX = world.FlagStartX;
        var oldY = world.FlagStartY;
        enemy.X = world.PlayerX + 20;
        enemy.Y = world.PlayerY;
        world.UpdateEnemies(0.001);
        if (world.HasFlag || world.DirectionToFlag is null)
        {
            throw new InvalidOperationException("A caught player should lose the flag.");
        }

        if (world.FlagStartX == oldX && world.FlagStartY == oldY)
        {
            throw new InvalidOperationException("The dropped flag should teleport to a new spot.");
        }

        if (Distance(world.FlagStartX, world.FlagStartY, GameWorld.BaseX, GameWorld.BaseY) < 800)
        {
            throw new InvalidOperationException("The teleported flag must not land at the base.");
        }
    }

    private static void CheckBow()
    {
        var enemy = new Enemy { X = GameWorld.BaseX + 400, Y = GameWorld.BaseY, Timer = 100, Heading = 0 };
        var world = CreateWorld(enemy);
        if (!world.Fire(1, 0) || world.Fire(1, 0))
        {
            throw new InvalidOperationException("The bow should fire once, then cool down.");
        }

        if (world.Arrows.Count != 0)
        {
            throw new InvalidOperationException("The arrow should only release after the draw animation.");
        }

        world.UpdateEnemies(GameWorld.ArrowDrawTime + 0.001, 100, 100);
        if (world.Arrows.Count != 1)
        {
            throw new InvalidOperationException("The arrow should release once the bow is drawn.");
        }

        var walker = new GameWorld(Array.Empty<Rock>());
        walker.Move(1, 0, 0.1);
        if (!walker.Moving || walker.WalkPhase <= 0)
        {
            throw new InvalidOperationException("Walking should advance the leg animation.");
        }

        var phase = walker.WalkPhase;
        walker.Move(0, 0, 0.1);
        if (walker.Moving || walker.WalkPhase != phase)
        {
            throw new InvalidOperationException("Standing still should pause the leg animation.");
        }

        for (var i = 0; i < 30 && enemy.StunTimer <= 0; i++)
        {
            world.UpdateEnemies(0.05, 100, 100);
        }

        if (enemy.StunTimer <= 0 || world.Arrows.Count != 0)
        {
            throw new InvalidOperationException("An arrow should stun the enemy it hits.");
        }

        var frozenX = enemy.X;
        world.UpdateEnemies(1, 100, 100);
        Near(enemy.X, frozenX, "A stunned enemy must not move");
        for (var i = 0; i < 100 && enemy.StunTimer > 0; i++)
        {
            world.UpdateEnemies(0.05, 100, 100);
        }

        if (enemy.StunTimer != 0)
        {
            throw new InvalidOperationException("The stun should wear off.");
        }

        var stunned = new Enemy { X = GameWorld.BaseX + 10, Y = GameWorld.BaseY, StunTimer = 4 };
        var touchWorld = CreateWorld(stunned);
        touchWorld.UpdateEnemies(0.01, 100, 100);
        if (touchWorld.TimesCaught != 0)
        {
            throw new InvalidOperationException("A stunned enemy must not catch the player.");
        }

        var rockWorld = new GameWorld([new Rock(GameWorld.BaseX + 200, GameWorld.BaseY + 30 * GameWorld.DepthScale, 50)],
            [new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Timer = 100 }], new Random(1));
        rockWorld.Fire(1, 0);
        for (var i = 0; i < 30; i++)
        {
            rockWorld.UpdateEnemies(0.05, 100, 100);
        }

        if (rockWorld.Enemies[0].StunTimer <= 0)
        {
            throw new InvalidOperationException("Arrows should fly over rocks.");
        }

        var caught = new GameWorld(Array.Empty<Rock>(), [new Enemy { X = 100, Y = 100, Timer = 100 }], new Random(1));
        caught.PowerUps.Add(new PowerUp { X = caught.PlayerX + 10, Y = caught.PlayerY, Kind = PowerUpKind.MoveSpeed });
        caught.PowerUps.Add(new PowerUp { X = caught.PlayerX + 10, Y = caught.PlayerY, Kind = PowerUpKind.ShotSpeed });
        caught.Move(1, 0, 0.05);
        if (caught.MoveBoostTimer <= 0 || caught.ShotBoostTimer <= 0)
        {
            throw new InvalidOperationException("Both boosts should be active before being tagged.");
        }

        caught.Enemies[0].X = caught.PlayerX;
        caught.Enemies[0].Y = caught.PlayerY;
        caught.Move(1, 0, 0.01);
        if (caught.TimesCaught != 1 || caught.MoveBoostTimer != 0 || caught.ShotBoostTimer != 0)
        {
            throw new InvalidOperationException("Being tagged should remove power-up boosts.");
        }
    }

    private static void CheckLevels()
    {
        var one = new GameWorld(new Random(1));
        var three = new GameWorld(new Random(1), null, null, 3);
        if (three.Level != 3 || three.Enemies.Count != one.Enemies.Count + 2)
        {
            throw new InvalidOperationException("Each level should add one enemy.");
        }

        var factor = 1.02 * 1.02;
        if (three.Enemies.Any(e => e.Speed < GameWorld.EnemySpeed * factor * BatSpeedFactor(e.Kind) - 0.001 ||
                                   e.Speed > GameWorld.EnemyMaxSpeed * factor * BatSpeedFactor(e.Kind) + 0.001))
        {
            throw new InvalidOperationException("Enemy speed should grow 2% per level.");
        }
        Near(three.PlayerBonus, 1.03 * 1.03, "Player bonus grows 3% per level");
        Near(three.DrawTime, one.DrawTime / three.PlayerBonus, "Level bonus speeds up drawing");
    }

    internal static void CheckFrameAndProjectileTiming()
    {
        var singleStep = new GameWorld([]);
        var splitStep = new GameWorld([]);
        singleStep.Fire(1, 0);
        splitStep.Fire(1, 0);
        singleStep.UpdateEnemies(0.25);
        splitStep.UpdateEnemies(0.1);
        splitStep.UpdateEnemies(0.15);
        var spawnX = GameWorld.BaseX + GameWorld.BowScale * (GameWorld.BowShoulderX + GameWorld.BowReach);
        Near(singleStep.Arrows.Single().X, spawnX + GameWorld.ArrowSpeed * (0.25 - GameWorld.ArrowDrawTime),
            "A newly released arrow moves only for its time in flight");
        Near(splitStep.Arrows.Single().X, singleStep.Arrows.Single().X,
            "Arrow flight is independent of frame partitioning");

        var groundY = GameWorld.BaseY / GameWorld.DepthScale;
        var wall = new Wall(8190, groundY - 100, 8230, groundY + 100);
        var world = new GameWorld([], [], new Random(1), [wall]) { Level = GameWorld.ArrowBounceLevel };
        world.Arrows.Add(new Arrow { X = 7900, Y = GameWorld.BaseY, Dx = 1 });
        world.UpdateEnemies(0.5);
        if (world.Arrows.Count != 1 || world.Arrows[0].Dx != -1)
            throw new InvalidOperationException("An arrow crossing terrain cells must bounce off the wall.");
        Near(world.Arrows[0].X, 8190 - (GameWorld.ArrowSpeed * world.PlayerBonus * 0.5 - 290),
            "A bounce preserves remaining travel at the level-scaled projectile speed");
    }

    private static void CheckWalls()
    {
        if (new GameWorld(new Random(1)).Walls.Count != 0)
        {
            throw new InvalidOperationException("Level 1 should have no walls.");
        }

        var level = new GameWorld(new Random(1), null, null, 2);
        if (level.Walls.Count < 10 || level.Walls.Any(w => Math.Max(w.Right - w.Left, w.Bottom - w.Top) < 200))
        {
            throw new InvalidOperationException("Level 2 should add walls roughly twice as long as rocks.");
        }

        foreach (var wall in level.Walls)
        {
            foreach (var rock in level.Rocks)
            {
                var dx = Math.Max(0, Math.Max(wall.Left - rock.X, rock.X - wall.Right));
                var dy = Math.Max(0, Math.Max(wall.Top - rock.Y / GameWorld.DepthScale,
                    rock.Y / GameWorld.DepthScale - wall.Bottom));
                if (Math.Sqrt(dx * dx + dy * dy) < rock.Radius + GameWorld.PlayerCollisionRadius * 2)
                {
                    throw new InvalidOperationException("A wall was placed too close to a rock.");
                }
            }
        }

        var manual = new GameWorld(Array.Empty<Rock>(), [], new Random(1),
            [new Wall(GameWorld.BaseX + 100, GameWorld.BaseY / GameWorld.DepthScale - 100,
                GameWorld.BaseX + 140, GameWorld.BaseY / GameWorld.DepthScale + 100)]);
        for (var i = 0; i < 20; i++)
        {
            manual.Move(1, 0, 0.05);
        }

        Near(manual.PlayerX, GameWorld.BaseX + 100 - GameWorld.PlayerCollisionRadius, "Walls block the player");
        manual.Fire(1, 0);
        for (var i = 0; i < 40; i++)
        {
            manual.UpdateEnemies(0.05, 100, 100);
        }

        if (manual.Arrows.Count != 0)
        {
            throw new InvalidOperationException("Walls should stop arrows.");
        }

        var bounce = new GameWorld(Array.Empty<Rock>(), [], new Random(1),
            [new Wall(GameWorld.BaseX + 500, GameWorld.BaseY / GameWorld.DepthScale - 100,
                GameWorld.BaseX + 540, GameWorld.BaseY / GameWorld.DepthScale + 100)])
        { Level = GameWorld.ArrowBounceLevel };
        bounce.Fire(1, 0);
        for (var i = 0; i < 30; i++)
        {
            bounce.UpdateEnemies(0.05, 100, 100);
        }

        if (bounce.Arrows.Count != 1 || bounce.Arrows[0].Dx >= 0 || bounce.Arrows[0].X >= GameWorld.BaseX + 500)
        {
            throw new InvalidOperationException("Arrows should bounce off walls from level 5.");
        }

        foreach (var levelNumber in new[] { 2, 5 })
        {
            var wall = new Wall(GameWorld.BaseX + 20, GameWorld.BaseY / GameWorld.DepthScale - 50,
                GameWorld.BaseX + 56, GameWorld.BaseY / GameWorld.DepthScale + 50);
            var fast = new GameWorld([], [], new Random(1), [wall]) { Level = levelNumber };
            fast.Arrows.Add(new Arrow { X = GameWorld.BaseX + 12, Y = GameWorld.BaseY, Dx = 1 });
            fast.UpdateEnemies(0.05, 100, 100);
            if (levelNumber < 5 ? fast.Arrows.Count != 0 :
                fast.Arrows.Count != 1 || fast.Arrows[0].Dx >= 0 || fast.Arrows[0].X >= wall.Left)
            {
                throw new InvalidOperationException("Fast arrows must hit or bounce off walls instead of tunneling through.");
            }

            var groundY = GameWorld.BaseY / GameWorld.DepthScale;
            var horizontal = new Wall(GameWorld.BaseX - 100, groundY + 10, GameWorld.BaseX + 100, groundY + 30);
            var verticalShot = new GameWorld([], [], new Random(1), [horizontal]) { Level = levelNumber };
            verticalShot.Arrows.Add(new Arrow { X = GameWorld.BaseX, Y = GameWorld.BaseY, Dy = 1 });
            verticalShot.UpdateEnemies(0.05, 100, 100);
            if (levelNumber < 5 ? verticalShot.Arrows.Count != 0 :
                verticalShot.Arrows.Count != 1 || verticalShot.Arrows[0].Dy >= 0 ||
                verticalShot.Arrows[0].Y >= horizontal.Top * GameWorld.DepthScale)
            {
                throw new InvalidOperationException("Fast arrows must also collide with horizontal walls.");
            }
        }

        var tangentWall = new Wall(GameWorld.BaseX + 20, GameWorld.BaseY / GameWorld.DepthScale - 50,
            GameWorld.BaseX + 56, GameWorld.BaseY / GameWorld.DepthScale + 50);
        var tangent = new GameWorld([], [], new Random(1), [tangentWall]) { Level = 5 };
        tangent.Arrows.Add(new Arrow { X = tangentWall.Left, Y = GameWorld.BaseY, Dy = 1 });
        tangent.UpdateEnemies(0.05, 100, 100);
        if (tangent.Arrows.Count != 1 || tangent.Arrows[0].Dy != 1)
            throw new InvalidOperationException("An arrow traveling along a wall edge must continue.");

        var behindWall = new Enemy { X = GameWorld.BaseX + 80, Y = GameWorld.BaseY + 40, Speed = 0 };
        var blockedShot = new GameWorld([], [behindWall], new Random(1),
            [new Wall(GameWorld.BaseX + 20, GameWorld.BaseY / GameWorld.DepthScale - 50,
                GameWorld.BaseX + 56, GameWorld.BaseY / GameWorld.DepthScale + 50)]);
        blockedShot.Arrows.Add(new Arrow { X = GameWorld.BaseX + 12, Y = GameWorld.BaseY, Dx = 1 });
        blockedShot.UpdateEnemies(0.05, 100, 100);
        if (behindWall.DamageTaken != 0)
        {
            throw new InvalidOperationException("A wall must block an enemy hit behind it.");
        }
    }

    private static void CheckMaze()
    {
        if (GameWorld.RocksForLevel(1) != GameWorld.RockCount || GameWorld.RocksForLevel(GameWorld.MazeLevel) != 0 ||
            GameWorld.RocksForLevel(10) >= GameWorld.RocksForLevel(5))
        {
            throw new InvalidOperationException("Rocks should fade out by the maze level.");
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();
        var mid = new GameWorld(new Random(3), null, null, 10);
        var maze = new GameWorld(new Random(3), null, null, GameWorld.MazeLevel);
        Console.WriteLine($"Maze generation: {watch.ElapsedMilliseconds} ms, level 10 {mid.Rocks.Count} rocks/{mid.Walls.Count} walls, level 20 {maze.Rocks.Count} rocks/{maze.Walls.Count} walls");
        if (maze.Rocks.Count != 0 || maze.Walls.Count <= mid.Walls.Count || mid.Rocks.Count == 0)
        {
            throw new InvalidOperationException("Higher levels should swap rocks for walls.");
        }
    }

    private static void CheckEnemyHitbox()
    {
        // Arrows fired from the player at (BaseX, BaseY) along +x; enemy placed so the arrow passes at various offsets.
        foreach (var offset in new[] { -100.0, -60.0, -10.0, 2.0 })
        {
            var enemy = new Enemy { X = GameWorld.BaseX + 500, Timer = 100 };
            var world = new GameWorld(Array.Empty<Rock>(), [enemy], new Random(1));
            var spawnY = world.PlayerY + GameWorld.BowScale * GameWorld.BowShoulderY;
            enemy.Y = spawnY - offset;
            world.Fire(1, 0);
            for (var i = 0; i < 60 && enemy.StunTimer <= 0; i++)
            {
                world.UpdateEnemies(0.05, 100, 100);
            }

            if (enemy.StunTimer <= 0)
            {
                throw new InvalidOperationException($"An arrow passing {offset} above the enemy's feet should hit.");
            }
        }

        foreach (var offset in new[] { -50.0, 50.0, 75.0 })
        {
            var winged = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0 };
            var wingWorld = new GameWorld(Array.Empty<Rock>(), [winged], new Random(1));
            wingWorld.Arrows.Add(new Arrow
            {
                X = winged.X + offset,
                Y = winged.Y - 75,
                Dy = 1
            });
            wingWorld.UpdateEnemies(0.01, 100, 100);
            if ((winged.StunTimer > 0) != (Math.Abs(offset) < 60))
            {
                throw new InvalidOperationException($"Unexpected bat wing hit result at horizontal offset {offset}.");
            }
        }

        var miss = new Enemy { X = GameWorld.BaseX + 500, Timer = 100 };
        var missWorld = new GameWorld(Array.Empty<Rock>(), [miss], new Random(1));
        miss.Y = missWorld.PlayerY + GameWorld.BowScale * GameWorld.BowShoulderY + 140;
        missWorld.Fire(1, 0);
        for (var i = 0; i < 60; i++)
        {
            missWorld.UpdateEnemies(0.05, 100, 100);
        }

        if (miss.StunTimer > 0)
        {
            throw new InvalidOperationException("An arrow passing far above the enemy's head should miss.");
        }
    }

    private static void CheckBurst()
    {
        if (new GameWorld(new Random(1), null, null, 2).PowerUps.Any(p => p.Kind == PowerUpKind.Burst) ||
            new GameWorld(new Random(1), null, null, 3).PowerUps.Count(p => p.Kind == PowerUpKind.Burst) !=
            GameWorld.BurstPowerUps)
        {
            throw new InvalidOperationException("Burst power-ups should appear from level 3 only.");
        }

        var world = new GameWorld(Array.Empty<Rock>());
        world.PowerUps.Add(new PowerUp { X = GameWorld.BaseX + 10, Y = GameWorld.BaseY, Kind = PowerUpKind.Burst });
        world.Move(1, 0, 0.05);
        if (!world.BurstReady || world.PowerUps.Count != 0)
        {
            throw new InvalidOperationException("Walking over a burst power-up should arm it.");
        }

        world.Fire(1, 0);
        world.UpdateEnemies(world.DrawTime + 0.001, 100, 100);
        if (world.Arrows.Count != GameWorld.BurstArrows || world.BurstReady ||
            world.Arrows.Select(a => Math.Round(a.Dx, 3)).Distinct().Count() < 8)
        {
            throw new InvalidOperationException("A burst should fire arrows in all directions, once.");
        }

        world.UpdateEnemies(2, 100, 100);
        world.UpdateEnemies(1, 100, 100);
        world.Fire(1, 0);
        world.UpdateEnemies(world.DrawTime + 0.001, 100, 100);
        if (world.Arrows.Count != 1)
        {
            throw new InvalidOperationException("The next shot should be a normal single arrow.");
        }
    }

    private static void CheckPowerUps()
    {
        var world = new GameWorld(Array.Empty<Rock>());
        world.PowerUps.Add(new PowerUp { X = GameWorld.BaseX + 100, Y = GameWorld.BaseY, Kind = PowerUpKind.MoveSpeed });
        world.PowerUps.Add(new PowerUp { X = GameWorld.BaseX + 300, Y = GameWorld.BaseY, Kind = PowerUpKind.ShotSpeed });
        for (var i = 0; i < 10; i++)
        {
            world.Move(1, 0, 0.05);
        }

        if (world.PowerUps.Count != 1 || world.MoveBoostTimer <= 0 || world.ShotBoostTimer != 0)
        {
            throw new InvalidOperationException("Walking over a movement power-up should collect only that one.");
        }

        var before = world.PlayerX;
        world.Move(1, 0, 0.1);
        Near(world.PlayerX - before, 330 * GameWorld.MoveBoostFactor * 0.1, "Movement boost speeds up the player");
        for (var i = 0; i < 20; i++)
        {
            world.Move(1, 0, 0.05);
        }

        if (world.PowerUps.Count != 0 || world.ShotBoostTimer <= 0)
        {
            throw new InvalidOperationException("Walking over a shot power-up should collect it.");
        }

        var enemy = new Enemy { X = 100, Y = 100, Timer = 100 };
        var boosted = new GameWorld(Array.Empty<Rock>(), [enemy], new Random(1));
        boosted.PowerUps.Add(new PowerUp { X = boosted.PlayerX + 10, Y = boosted.PlayerY, Kind = PowerUpKind.ShotSpeed });
        boosted.Move(1, 0, 0.1);
        boosted.Fire(1, 0);
        boosted.UpdateEnemies(GameWorld.ArrowCooldown * GameWorld.ShotBoostCooldown + 0.01, 100, 100);
        if (!boosted.Fire(1, 0))
        {
            throw new InvalidOperationException("Rapid fire should shorten the reload time.");
        }

        boosted.UpdateEnemies(boosted.DrawTime + 0.001, 100, 100);
        var arrow = boosted.Arrows[0];
        if (boosted.PlayerY - arrow.Y < 40 || arrow.Height < 40)
        {
            throw new InvalidOperationException("Arrows should leave from the bow, not from the player's feet.");
        }

        for (var seed = 0; seed < 3; seed++)
        {
            var generated = new GameWorld(new Random(seed));
            if (generated.PowerUps.Count != GameWorld.PowerUpsPerKind * 2 + GameWorld.ShieldPowerUps + GameWorld.FrostPowerUps ||
                generated.PowerUps.Count(p => p.Kind == PowerUpKind.MoveSpeed) != GameWorld.PowerUpsPerKind ||
                generated.PowerUps.Count(p => p.Kind == PowerUpKind.ShotSpeed) != GameWorld.PowerUpsPerKind ||
                generated.PowerUps.Count(p => p.Kind == PowerUpKind.Shield) != GameWorld.ShieldPowerUps ||
                generated.PowerUps.Count(p => p.Kind == PowerUpKind.Frost) != GameWorld.FrostPowerUps)
            {
                throw new InvalidOperationException("Each game should create the expected power-ups.");
            }

            foreach (var powerUp in generated.PowerUps)
            {
                foreach (var rock in generated.Rocks)
                {
                    var dx = rock.X - powerUp.X;
                    var dy = (rock.Y - powerUp.Y) / GameWorld.DepthScale;
                    if (Math.Sqrt(dx * dx + dy * dy) < rock.Radius + 36)
                    {
                        throw new InvalidOperationException("A power-up was placed on a rock.");
                    }
                }
            }
        }

        var first = new GameWorld(new Random(1)).PowerUps.Select(p => (p.X, p.Y)).ToArray();
        var second = new GameWorld(new Random(2)).PowerUps.Select(p => (p.X, p.Y)).ToArray();
        if (first.SequenceEqual(second))
        {
            throw new InvalidOperationException("Power-ups should land in different places each game.");
        }
    }

    private static void CheckShieldAndFrost()
    {
        var enemy = new Enemy { X = 100, Y = 100, Speed = 0 };
        var shielded = CreateWorld(enemy);
        foreach (var kind in new[] { PowerUpKind.Shield, PowerUpKind.Frost, PowerUpKind.MoveSpeed, PowerUpKind.Burst })
        {
            shielded.PowerUps.Add(new PowerUp { X = shielded.PlayerX + 10, Y = shielded.PlayerY, Kind = kind });
        }

        shielded.Move(1, 0, 0.05);
        if (!shielded.ShieldReady || shielded.FrostBoostTimer <= 0 ||
            shielded.MoveBoostTimer <= 0 || !shielded.BurstReady)
        {
            throw new InvalidOperationException("Shield and frost pickups should activate alongside existing boosts.");
        }

        shielded.Move(0, -1, 400.0 / GameWorld.DepthScale / (GameWorld.Speed * GameWorld.MoveBoostFactor));
        shielded.Move(1, 0, (shielded.FlagStartX - shielded.PlayerX) / (GameWorld.Speed * GameWorld.MoveBoostFactor));
        if (!shielded.HasFlag)
        {
            throw new InvalidOperationException("Test setup should have collected the flag.");
        }

        enemy.X = shielded.PlayerX;
        enemy.Y = shielded.PlayerY;
        shielded.UpdateEnemies(0.01, 100, 100);
        if (shielded.ShieldReady || shielded.TimesCaught != 0 || !shielded.HasFlag ||
            enemy.StunTimer <= 0 || Distance(enemy.X, enemy.Y, shielded.PlayerX, shielded.PlayerY) < GameWorld.ShieldKnockbackDistance - 0.01 ||
            shielded.FrostBoostTimer <= 0 || shielded.MoveBoostTimer <= 0 || !shielded.BurstReady)
        {
            throw new InvalidOperationException("A shield should absorb one contact, stun the bat, and preserve the flag and boosts.");
        }

        enemy.StunTimer = 0;
        enemy.X = shielded.PlayerX;
        enemy.Y = shielded.PlayerY;
        shielded.UpdateEnemies(0.01, 100, 100);
        if (shielded.TimesCaught != 1 || shielded.HasFlag || shielded.FrostBoostTimer != 0 ||
            shielded.MoveBoostTimer != 0 || shielded.BurstReady)
        {
            throw new InvalidOperationException("A later unshielded tag should remove the flag and all boosts.");
        }

        var target = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0 };
        var frost = CreateWorld(target);
        frost.PowerUps.Add(new PowerUp { X = frost.PlayerX + 10, Y = frost.PlayerY, Kind = PowerUpKind.Frost });
        frost.Move(1, 0, 0.01);
        frost.UpdateEnemies(3, 100, 100);
        frost.PowerUps.Add(new PowerUp { X = frost.PlayerX + 10, Y = frost.PlayerY, Kind = PowerUpKind.Frost });
        frost.Move(1, 0, 0.01);
        Near(frost.FrostBoostTimer, GameWorld.BoostDuration, "Frost pickup refreshes the timer");
        frost.UpdateEnemies(GameWorld.BoostDuration - 0.3, 100, 100);
        frost.Fire(1, 0);
        frost.UpdateEnemies(frost.DrawTime + 0.001, 100, 100);
        if (frost.Arrows.Count != 1 || !frost.Arrows[0].Frost)
        {
            throw new InvalidOperationException("A shot released during the frost boost should be a frost arrow.");
        }

        frost.UpdateEnemies(0.5, 100, 100);
        Near(target.StunTimer, GameWorld.StunDuration * GameWorld.FrostStunFactor - 0.5,
            "Frost arrows keep their doubled stun after the boost expires");
        if (frost.FrostBoostTimer != 0)
        {
            throw new InvalidOperationException("The frost boost should expire while the arrow is in flight.");
        }
        frost.UpdateEnemies(GameWorld.BoostDuration, 100, 100);
        if (frost.FrostBoostTimer != 0 || !frost.Fire(1, 0))
        {
            throw new InvalidOperationException("Frost should expire and allow a normal shot.");
        }

        frost.UpdateEnemies(frost.DrawTime + 0.001, 100, 100);
        if (frost.Arrows.Count != 1 || frost.Arrows[0].Frost)
        {
            throw new InvalidOperationException("Shots released after the frost boost expires should be normal.");
        }
    }

    private static void CheckShieldKnockback()
    {
        var first = new Enemy { X = 100, Y = 100, Speed = 0 };
        var second = new Enemy { X = 100, Y = 100, Speed = 0 };
        var preStunned = new Enemy { X = 100, Y = 100, Speed = 0 };
        var distant = new Enemy { X = 100, Y = 100, Speed = 0 };
        var world = new GameWorld(Array.Empty<Rock>(), [first, second, preStunned, distant], new Random(1));
        var waves = 0;
        world.ShieldTriggered += () => waves++;
        world.PowerUps.Add(new PowerUp { X = world.PlayerX + 10, Y = world.PlayerY, Kind = PowerUpKind.Shield });
        world.Move(1, 0, 0.01);
        first.X = world.PlayerX + 10;
        first.Y = world.PlayerY;
        second.X = world.PlayerX;
        second.Y = world.PlayerY - 30 * GameWorld.DepthScale;
        preStunned.X = world.PlayerX;
        preStunned.Y = world.PlayerY + 60 * GameWorld.DepthScale;
        preStunned.StunTimer = 7;
        distant.X = world.PlayerX + GameWorld.ShieldRepelRadius + 10;
        distant.Y = world.PlayerY;
        world.UpdateEnemies(0.01, 100, 100);
        Near(first.X - world.PlayerX, 10 + GameWorld.ShieldKnockbackDistance, "Shield pushes the touching bat away");
        Near((world.PlayerY - second.Y) / GameWorld.DepthScale, 30 + GameWorld.ShieldKnockbackDistance,
            "Shield pushes nearby bats away in ground coordinates");
        Near(distant.X - world.PlayerX, GameWorld.ShieldRepelRadius + 10, "Shield does not push distant bats");
        if (waves != 1 || world.TimesCaught != 0 || world.ShieldReady || first.StunTimer <= 0 ||
            second.StunTimer <= 0 || preStunned.StunTimer < 6.9 || distant.StunTimer != 0)
        {
            throw new InvalidOperationException("The shield should stun nearby bats without shortening existing stuns.");
        }

        foreach (var wall in new[] { false, true })
        {
            var bat = new Enemy { X = 100, Y = 100, Speed = 0 };
            var baseGroundY = GameWorld.BaseY / GameWorld.DepthScale;
            var rocks = wall ? Array.Empty<Rock>() : [new Rock(GameWorld.BaseX + 125, GameWorld.BaseY, 25)];
            Wall[] walls = wall ? [new Wall(GameWorld.BaseX + 100, baseGroundY - 100, GameWorld.BaseX + 140, baseGroundY + 100)] : [];
            var blocked = new GameWorld(rocks, [bat], new Random(1), walls);
            blocked.PowerUps.Add(new PowerUp { X = blocked.PlayerX + 10, Y = blocked.PlayerY, Kind = PowerUpKind.Shield });
            blocked.Move(1, 0, 0.01);
            bat.X = GameWorld.BaseX + 30;
            bat.Y = blocked.PlayerY;
            blocked.UpdateEnemies(0.01, 100, 100);
            Near(bat.X, GameWorld.BaseX + 78, "Shield knockback stops at obstacles");
            if (bat.StunTimer <= 0 || blocked.TimesCaught != 0)
            {
                throw new InvalidOperationException("A blocked bat should still be stunned by the shield.");
            }
        }

        var edgeBat = new Enemy { X = 100, Y = 100, Speed = 0 };
        var edge = CreateWorld(edgeBat);
        edge.Move(1, 0, (GameWorld.FieldSize - GameWorld.BaseX - 40) / GameWorld.Speed);
        edge.PowerUps.Add(new PowerUp { X = edge.PlayerX + 1, Y = edge.PlayerY, Kind = PowerUpKind.Shield });
        edge.Move(1, 0, 0.01);
        edgeBat.X = edge.PlayerX + 10;
        edgeBat.Y = edge.PlayerY;
        edge.UpdateEnemies(0.01, 100, 100);
        Near(edgeBat.X, GameWorld.FieldSize - 24, "Shield knockback stops at the field edge");
    }

    private static void CheckGeneratedEnemies()
    {
        for (var seed = 0; seed < 5; seed++)
        {
            var world = new GameWorld(new Random(seed));
            if (world.Enemies.Count != GameWorld.EnemyCount)
            {
                throw new InvalidOperationException("Every round should create all enemies.");
            }

            foreach (var enemy in world.Enemies)
            {
                if (enemy.Speed < GameWorld.EnemySpeed * BatSpeedFactor(enemy.Kind) ||
                    enemy.Speed > GameWorld.EnemyMaxSpeed * BatSpeedFactor(enemy.Kind))
                {
                    throw new InvalidOperationException("Enemy speed should match its type.");
                }

                if (Distance(enemy.X, enemy.Y, GameWorld.BaseX, GameWorld.BaseY) < 1500)
                {
                    throw new InvalidOperationException("Enemies must not start near the base.");
                }
            }

            for (var i = 0; i < 1200 && world.TimesCaught == 0; i++)
            {
                world.UpdateEnemies(0.05);
                foreach (var enemy in world.Enemies)
                {
                    foreach (var rock in world.Rocks)
                    {
                        if (Distance(enemy.X, enemy.Y, rock.X, rock.Y) + 0.0001 <
                            rock.Radius + GameWorld.PlayerCollisionRadius)
                        {
                            throw new InvalidOperationException("An enemy moved inside a rock.");
                        }
                    }
                }
            }
        }
    }

    private static double BatSpeedFactor(BatKind kind) =>
        kind == BatKind.Armored ? 0.8 : kind == BatKind.Scout ? 1.2 : kind == BatKind.Elite ? 0.9 :
        kind == BatKind.Slime ? 0.7 : kind == BatKind.Spider ? 1.25 : kind == BatKind.Wraith ? 0.9 :
        kind == BatKind.Golem ? 0.55 : 1;

    private static void CheckBatVarietyAndNavigation()
    {
        var armored = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0, Kind = BatKind.Armored };
        var world = CreateWorld(armored);
        for (var hit = 0; hit < 2; hit++)
        {
            world.Arrows.Add(new Arrow { X = armored.X, Y = armored.Y - 60, Dy = 1 });
            world.UpdateEnemies(0.01, 100, 100);
            if ((armored.StunTimer > 0) != (hit == 1))
            {
                throw new InvalidOperationException("Armored bats should require two arrows to stun.");
            }
        }

        world.UpdateEnemies(GameWorld.StunDuration, 100, 100);
        if (armored.ArmorHitsRemaining != 2)
        {
            throw new InvalidOperationException("Armor should recover after the stun expires.");
        }

        var scout = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0, Kind = BatKind.Scout };
        var scoutWorld = CreateWorld(scout);
        scoutWorld.Arrows.Add(new Arrow { X = scout.X, Y = scout.Y - 60, Dy = 1 });
        scoutWorld.UpdateEnemies(0.01, 100, 100);
        Near(scout.StunTimer, GameWorld.StunDuration * 1.5 - 0.01, "Scout stun duration");

        var bat = new Enemy { X = GameWorld.BaseX + 400, Y = GameWorld.BaseY, Chasing = true };
        var groundY = GameWorld.BaseY / GameWorld.DepthScale;
        var maze = new GameWorld(Array.Empty<Rock>(), [bat], new Random(1),
            [new Wall(GameWorld.BaseX + 180, groundY - 180, GameWorld.BaseX + 220, groundY + 180)]);
        for (var i = 0; i < 800 && maze.TimesCaught == 0; i++)
        {
            maze.UpdateEnemies(0.05, 100, 100);
        }

        if (maze.TimesCaught == 0)
        {
            throw new InvalidOperationException("A pursuing bat should navigate around a wall to reach the player.");
        }

        var spottingBat = new Enemy { X = GameWorld.BaseX + 200, Y = GameWorld.BaseY, Speed = 0 };
        var spottingWorld = CreateWorld(spottingBat);
        var spots = 0;
        spottingWorld.EnemySpotted += () => spots++;
        spottingWorld.UpdateEnemies(0.01, 2000, 2000);
        spottingWorld.UpdateEnemies(0.01, 2000, 2000);
        if (spots != 1)
        {
            throw new InvalidOperationException("The bat spotting warning should occur once when pursuit starts.");
        }
    }

    private static void CheckExplorationAndCheckpoint()
    {
        var map = new ExplorationMap();
        if (!map.Reveal(GameWorld.BaseX, GameWorld.BaseY) || !map.IsExplored(30, 30) ||
            map.IsExplored(0, 0) || map.Reveal(GameWorld.BaseX, GameWorld.BaseY))
        {
            throw new InvalidOperationException("The minimap should reveal nearby terrain only once.");
        }

        map.Reveal(100, 100 * GameWorld.DepthScale);
        if (!map.IsExplored(0, 0) || !map.IsExplored(30, 30) || new ExplorationMap().IsExplored(30, 30))
        {
            throw new InvalidOperationException("Exploration should persist within a round and reset for a new one.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"capture-flag-checkpoint-{Guid.NewGuid():N}.txt");
        try
        {
            var store = new CheckpointStore(path);
            if (store.Load().UnlockedLevel != 1)
            {
                throw new InvalidOperationException("A new game should start at level 1.");
            }
            File.WriteAllText(path, "5");
            var progress = store.Load();
            if (progress.UnlockedLevel != 5 || progress.Gold != 0)
            {
                throw new InvalidOperationException("Legacy level-only checkpoints should load.");
            }
            progress.Gold = 125;
            progress.DamageLevel = 2;
            store.Save(progress);
            store.Save(new GameProgress { UnlockedLevel = 3, Gold = 85, ShieldLevel = 1 });
            var loaded = new CheckpointStore(path).Load();
            if (loaded.UnlockedLevel != 5 || loaded.Gold != 85 || loaded.ShieldLevel != 1)
            {
                throw new InvalidOperationException("Progress should persist and the checkpoint should never decrease.");
            }
            foreach (var invalid in new[] { "invalid", "0", "{}", "{\"Version\":1}", "{\"Version\":1,\"UnlockedLevel\":1,\"Gold\":-1,\"DamageLevel\":0,\"MovementLevel\":0,\"FireRateLevel\":0,\"ShieldLevel\":0}" })
            {
                File.WriteAllText(path, invalid);
                try
                {
                    store.Load();
                    throw new InvalidOperationException("Corrupt checkpoints must be reported.");
                }
                catch (InvalidDataException)
                {
                }
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void CheckEconomyAndUpgrades()
    {
        var progress = new GameProgress { Gold = 39 };
        if (progress.TryPurchase(UpgradeKind.Damage) || progress.Gold != 39)
        {
            throw new InvalidOperationException("Unaffordable upgrades must not change progress.");
        }
        progress.Gold = 1000;
        foreach (var kind in Enum.GetValues<UpgradeKind>().Where(kind => kind != UpgradeKind.Skill))
        {
            var before = progress.Gold;
            if (!progress.TryPurchase(kind) || progress.UpgradeLevel(kind) != 1 || progress.Gold != before - 40 || progress.UpgradeCost(kind) != 60)
            {
                throw new InvalidOperationException("Upgrades must deduct the correct cost and increase in price.");
            }
        }
        progress.Gold = 100000;
        while (progress.DamageLevel < 30) progress.TryPurchase(UpgradeKind.Damage);
        var remaining = progress.Gold;
        if (progress.DamageLevel != 30 || !progress.TryPurchase(UpgradeKind.Damage) || progress.Gold >= remaining ||
            progress.UpgradeCost(UpgradeKind.Damage) != 40 + 20 * 31)
        {
            throw new InvalidOperationException("Upgrades should keep being purchasable past any fixed rank.");
        }

        var expensive = new GameProgress { Gold = int.MaxValue, DamageLevel = (int.MaxValue - 40) / 20 };
        if (!expensive.TryPurchase(UpgradeKind.Damage) || expensive.Gold != 7)
            throw new InvalidOperationException("An affordable high-rank upgrade must deduct its exact positive cost.");
        expensive.Gold = int.MaxValue;
        var rank = expensive.DamageLevel;
        if (expensive.TryPurchase(UpgradeKind.Damage) || expensive.Gold != int.MaxValue || expensive.DamageLevel != rank)
            throw new InvalidOperationException("Prices beyond the gold limit must remain unaffordable, not wrap into free upgrades.");
        expensive.DamageLevel = int.MaxValue;
        if (expensive.TryPurchase(UpgradeKind.Damage) || expensive.Gold != int.MaxValue)
            throw new InvalidOperationException("Maximum upgrade ranks must not overflow.");

        var early = new GameWorld(new Random(3), null, null, 2).Enemies.First(e => e.Kind == BatKind.Normal);
        var late = new GameWorld(new Random(3), null, null, 12).Enemies.First(e => e.Kind == BatKind.Normal);
        if (late.MaxHealth <= early.MaxHealth)
        {
            throw new InvalidOperationException("Enemy health should grow with level.");
        }

        foreach (var kind in Enum.GetValues<BatKind>())
        {
            var enemy = new Enemy { X = GameWorld.BaseX + 300, Y = GameWorld.BaseY, Speed = 0, Kind = kind };
            var world = CreateWorld(enemy);
            var events = 0;
            world.ProgressChanged += () => events++;
            for (var hit = 0; hit < enemy.MaxHealth; hit++)
            {
                world.Arrows.Add(new Arrow { X = enemy.X, Y = enemy.Y - 60, Dy = 1 });
                world.UpdateEnemies(0.01, 100, 100);
            }
            if (!enemy.Defeated || world.Progress.Gold != enemy.GoldReward || events != 1)
            {
                throw new InvalidOperationException("Defeating each bat type must grant its reward exactly once.");
            }
            world.Arrows.Add(new Arrow { X = enemy.X, Y = enemy.Y - 60, Dy = 1 });
            enemy.X = world.PlayerX;
            enemy.Y = world.PlayerY;
            world.UpdateEnemies(0.01, 100, 100);
            if (world.Progress.Gold != enemy.GoldReward || events != 1 || world.TimesCaught != 0)
            {
                throw new InvalidOperationException("Defeated bats cannot award gold again or catch the player.");
            }
        }

        var upgrade = new GameProgress { DamageLevel = 2, MovementLevel = 2, FireRateLevel = 2, ShieldLevel = 2 };
        var target = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0 };
        var upgraded = new GameWorld([], [target], new Random(4), progress: upgrade);
        upgraded.Move(1, 0, 1);
        Near(upgraded.PlayerX, GameWorld.BaseX + GameWorld.Speed * 1.1, "Movement upgrade");
        Near(upgraded.DrawTime, GameWorld.ArrowDrawTime / 1.1, "Fire rate upgrade");
        if (!upgraded.Fire(1, 0))
        {
            throw new InvalidOperationException("The upgraded bow should fire.");
        }
        Near(upgraded.BowCooldown, GameWorld.ArrowCooldown / 1.1, "Fire rate cooldown upgrade");
        upgraded.Arrows.Add(new Arrow { X = target.X, Y = target.Y - 60, Dy = 1 });
        upgraded.UpdateEnemies(0.01, 100, 100);
        if (!target.Defeated || upgrade.Gold != 6)
        {
            throw new InvalidOperationException("Damage upgrades should increase arrow damage and award gold.");
        }
        upgraded.PowerUps.Add(new PowerUp { X = upgraded.PlayerX + 2, Y = upgraded.PlayerY, Kind = PowerUpKind.Shield });
        upgraded.Move(1, 0, 0.01);
        if (upgraded.ShieldCharges != 3)
        {
            throw new InvalidOperationException("Shield upgrades should add charges to a shield pickup.");
        }
        var shieldBat = new Enemy { X = 100, Y = 100, Speed = 0 };
        var shielded = new GameWorld([], [shieldBat], new Random(2), progress: upgrade);
        shielded.PowerUps.Add(new PowerUp { X = shielded.PlayerX + 2, Y = shielded.PlayerY, Kind = PowerUpKind.Shield });
        shielded.Move(1, 0, 0.01);
        for (var charges = 2; charges >= 0; charges--)
        {
            shieldBat.X = shielded.PlayerX;
            shieldBat.Y = shielded.PlayerY;
            shieldBat.StunTimer = 0;
            shielded.UpdateEnemies(0.01, 100, 100);
            if (shielded.ShieldCharges != charges || shielded.TimesCaught != 0)
            {
                throw new InvalidOperationException("Each upgraded shield charge should absorb one contact.");
            }
        }
        var catcher = new Enemy { X = 100, Y = 100, Speed = 0 };
        var caught = new GameWorld([], [catcher], new Random(2), progress: upgrade);
        catcher.X = caught.PlayerX;
        catcher.Y = caught.PlayerY;
        caught.UpdateEnemies(0.01, 100, 100);
        if (caught.TimesCaught != 1 || upgrade.Gold != 6 || upgrade.DamageLevel != 2)
        {
            throw new InvalidOperationException("Tagging must not remove gold or permanent upgrades.");
        }

        var treasureWorld = new GameWorld(Array.Empty<Rock>());
        treasureWorld.Treasure.Add(new Treasure(treasureWorld.PlayerX + 100, treasureWorld.PlayerY, false));
        treasureWorld.Treasure.Add(new Treasure(treasureWorld.PlayerX + 200, treasureWorld.PlayerY, true));
        treasureWorld.Move(1, 0, 1);
        if (treasureWorld.Progress.Gold != 35 || treasureWorld.Treasure.Count != 0)
        {
            throw new InvalidOperationException("Movement must collect coins and chests along the entire path.");
        }
        treasureWorld.Move(-1, 0, 1);
        if (treasureWorld.Progress.Gold != 35)
        {
            throw new InvalidOperationException("Collected treasure must not pay twice.");
        }

        var victory = new GameWorld(Array.Empty<Rock>()) { Level = 3 };
        victory.Move(0, -1, 400.0 / GameWorld.DepthScale / (GameWorld.Speed * victory.PlayerBonus));
        victory.Move(1, 0, 1000.0 / (GameWorld.Speed * victory.PlayerBonus));
        victory.Move(-1, 0, 1000.0 / (GameWorld.Speed * victory.PlayerBonus));
        victory.Move(0, 1, 400.0 / GameWorld.DepthScale / (GameWorld.Speed * victory.PlayerBonus));
        if (!victory.HasWon || victory.Progress.Gold != 45 || victory.Progress.UnlockedLevel != 4)
        {
            throw new InvalidOperationException("Completing a level should award gold and unlock the next level.");
        }
        victory.Move(1, 0, 1);
        if (victory.Progress.Gold != 45)
        {
            throw new InvalidOperationException("The level reward must be paid only once.");
        }

        var generated = new GameWorld(new Random(5));
        if (generated.Treasure.Count(t => !t.IsChest) != GameWorld.CoinsPerRound ||
            generated.Treasure.Count(t => t.IsChest) != GameWorld.ChestsPerRound)
        {
            throw new InvalidOperationException("A new level should contain coins and chests.");
        }
    }

    private static double Distance(double x1, double y1, double x2, double y2)
    {
        var dx = x1 - x2;
        var dy = (y1 - y2) / GameWorld.DepthScale;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static void Near(double actual, double expected, string message)
    {
        if (Math.Abs(actual - expected) > 0.0001)
        {
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}");
        }
    }
}
