using ArchersAdventure;

internal static class NewFeaturesChecks
{
    public static void Run()
    {
        CheckDifficultyAndBoss();
        CheckBossFlightAndBlast();
        CheckProjectileAttacks();
        CheckHazardsAndTrail();
        CheckRoundSave();
        CheckSessionUpgradeReset();
        CheckFlagResumeAndTrailReset();
    }

    private static void CheckBossFlightAndBlast()
    {
        var wall = new Wall(GameWorld.BaseX + 250, GameWorld.BaseY / GameWorld.DepthScale - 50,
            GameWorld.BaseX + 270, GameWorld.BaseY / GameWorld.DepthScale + 50);
        var rock = new Rock(GameWorld.BaseX + 325, GameWorld.BaseY, 20);
        var flyingBoss = new Enemy
        {
            X = GameWorld.BaseX + 400, Y = GameWorld.BaseY, Kind = BatKind.Boss,
            Chasing = true, ShotCooldown = 100, SpecialCooldown = 100
        };
        var flight = new GameWorld([rock], [flyingBoss], new Random(11), [wall]) { Level = 5 };
        flight.UpdateEnemies(1, 100, 100);
        Near(flyingBoss.X, GameWorld.BaseX + 400 - GameWorld.EnemySpeed, "Boss flies through rocks and walls");

        var boss = new Enemy
        {
            X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0, Kind = BatKind.Boss,
            Chasing = true, ShotCooldown = 100, SpecialCooldown = 0.05
        };
        var blast = new GameWorld([], [boss], new Random(12), [wall]) { Level = 5 };
        blast.UpdateEnemies(0.1, 100, 100);
        if (boss.SpecialCharge != GameWorld.BossSpecialChargeTime || blast.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("The boss must visibly charge before its blast.");

        var state = blast.CaptureRound(new ExplorationMap().Snapshot());
        var resumed = new GameWorld(state, blast.Progress);
        resumed.UpdateEnemies(GameWorld.BossSpecialChargeTime - 0.1, 100, 100);
        if (resumed.EnemyProjectiles.Count != 0 || resumed.Enemies[0].SpecialCharge <= 0)
            throw new InvalidOperationException("A saved charge must resume before the blast fires.");
        resumed.UpdateEnemies(0.2, 100, 100);
        if (resumed.EnemyProjectiles.Count != GameWorld.BossBlastCount ||
            resumed.EnemyProjectiles.Any(p => !p.BossBlast) ||
            resumed.Enemies[0].SpecialCooldown != GameWorld.BossSpecialInterval)
            throw new InvalidOperationException("The charged boss blast must fire a radial volley and reset its cooldown.");

        var afterBlast = new GameWorld(resumed.CaptureRound(new ExplorationMap().Snapshot()), resumed.Progress);
        afterBlast.UpdateEnemies(1, 100, 100);
        if (!afterBlast.EnemyProjectiles.Any(p => p.BossBlast && p.X < wall.Left && Math.Abs(p.Y - GameWorld.BaseY) < 1))
            throw new InvalidOperationException("A saved boss blast must travel through walls.");
        afterBlast.UpdateEnemies(1, 100, 100);
        if (afterBlast.TimesCaught != 1)
            throw new InvalidOperationException("The boss blast should hit the player beyond a wall.");
    }

    private static void CheckSessionUpgradeReset()
    {
        var progress = new GameProgress
        {
            Gold = 250, UnlockedLevel = 8, Difficulty = Difficulty.Hard,
            DamageLevel = 2, MovementLevel = 3, FireRateLevel = 4, ShieldLevel = 2
        };
        var world = new GameWorld([], [], new Random(13), progress: progress);
        world.PowerUps.Add(new PowerUp { X = world.PlayerX, Y = world.PlayerY, Kind = PowerUpKind.Shield });
        world.Move(1, 0, 0.001);
        progress.Round = world.CaptureRound(new ExplorationMap().Snapshot());
        if (progress.Round.ShieldCharges != 3)
            throw new InvalidOperationException("The shield upgrade should apply during the session.");

        progress.ResetUpgrades();
        if (progress.DamageLevel != 0 || progress.MovementLevel != 0 || progress.FireRateLevel != 0 ||
            progress.ShieldLevel != 0 || progress.Round.ShieldCharges != 1 ||             progress.Gold != 0 ||
            progress.UnlockedLevel != 8 || progress.Difficulty != Difficulty.Hard)
                        throw new InvalidOperationException("Session reset must clear gold and upgrades while retaining progress.");

        var path = Path.Combine(Path.GetTempPath(), $"capture-flag-session-{Guid.NewGuid():N}.txt");
        try
        {
            var store = new CheckpointStore(path);
            store.Save(progress);
            var loaded = store.Load();
            if (loaded.ShieldLevel != 0 || loaded.DamageLevel != 0 || loaded.Round?.ShieldCharges != 1 ||
                loaded.Gold != 0 || new GameWorld(loaded.Round, loaded).ShieldCharges != 1)
                throw new InvalidOperationException("The reset session and capped shield must persist across a restart.");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void CheckFlagResumeAndTrailReset()
    {
        var enemy = new Enemy { X = 100, Y = 100, Speed = 0, Timer = 100 };
        var world = new GameWorld([], [enemy], new Random(9));
        world.Move(0, -1, 400.0 / GameWorld.DepthScale / GameWorld.Speed);
        world.Move(1, 0, 1000.0 / GameWorld.Speed);
        if (!world.HasFlag || world.Breadcrumbs.Count < 2)
            throw new InvalidOperationException("The outward journey should collect the flag and record breadcrumbs.");

        var state = world.CaptureRound(new ExplorationMap().Snapshot());
        var restored = new GameWorld(state, world.Progress);
        if (!restored.HasFlag || restored.DirectionToBase is null ||
            !restored.Breadcrumbs.SequenceEqual(world.Breadcrumbs))
            throw new InvalidOperationException("A flag carrier and its breadcrumbs must survive a resume.");

        restored.Enemies[0].X = restored.PlayerX + 20;
        restored.Enemies[0].Y = restored.PlayerY;
        restored.UpdateEnemies(0.001);
        if (restored.HasFlag || restored.TimesCaught != 1 || restored.Breadcrumbs.Count != 1 ||
            restored.Breadcrumbs[0] != new Breadcrumb(GameWorld.BaseX, GameWorld.BaseY))
            throw new InvalidOperationException("Being tagged must drop the flag and reset the trail.");
    }

    private static void CheckDifficultyAndBoss()
    {
        var easy = new GameWorld(new Random(5), progress: new GameProgress { Difficulty = Difficulty.Easy });
        var normal = new GameWorld(new Random(5));
        var hard = new GameWorld(new Random(5), progress: new GameProgress { Difficulty = Difficulty.Hard });
        if (!(easy.Enemies.Count < normal.Enemies.Count && hard.Enemies.Count > normal.Enemies.Count) ||
            easy.Enemies.Any(e => e.Speed > GameWorld.EnemyMaxSpeed * 1.2 * 0.8) ||
            hard.Enemies.Any(e => e.Speed < GameWorld.EnemySpeed * 0.8 * 1.2))
            throw new InvalidOperationException("Difficulty must adjust enemy density and speed.");

        foreach (var level in new[] { 5, 10, 20 })
        {
            var bossLevel = new GameWorld(new Random(3), level: level);
            if (bossLevel.Enemies.Count(e => e.Kind == BatKind.Boss) != 1)
                throw new InvalidOperationException($"Level {level} should contain exactly one boss.");
            var generatedBoss = bossLevel.Enemies.Single(e => e.Kind == BatKind.Boss);
            if (generatedBoss.X != bossLevel.FlagStartX || generatedBoss.Y != bossLevel.FlagStartY)
                throw new InvalidOperationException("The boss should begin at the flag.");
        }
        var noBossLevel = new GameWorld(new Random(2), level: 6);
        if (noBossLevel.Enemies.Any(e => e.Kind == BatKind.Boss))
            throw new InvalidOperationException("Bosses should only appear every fifth level.");
        var boss = new Enemy { X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Kind = BatKind.Boss, Speed = 0 };
        var world = new GameWorld([], [boss], new Random(2), progress: new GameProgress { DamageLevel = 4 });
        var hits = 0;
        var defeats = 0;
        world.EnemyHit += (_, _, damage, defeated) => { if (damage == 5) hits++; if (defeated) defeats++; };
        for (var i = 0; i < 4; i++)
        {
            world.Arrows.Add(new Arrow { X = boss.X + 80, Y = boss.Y - 60, Dy = 1 });
            world.UpdateEnemies(0.01, 100, 100);
            if (i == 0 && (boss.StunTimer <= 0 || boss.StunTimer >= 1))
                throw new InvalidOperationException("The boss should recover from an arrow stun much faster than ordinary bats.");
        }
        if (!boss.Defeated || world.Progress.Gold != 100 || hits != 4 || defeats != 1)
            throw new InvalidOperationException("Boss hits, feedback, defeat and reward should work.");
    }

    private static void CheckProjectileAttacks()
    {
        var enemy = new Enemy
        {
            X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0,
            Chasing = true, Timer = 100
        };
        var world = new GameWorld([], [enemy], new Random(4));
        world.UpdateEnemies(0.01, 100, 100);
        if (world.EnemyProjectiles.Count != 1)
            throw new InvalidOperationException("A chasing bat with line of sight should shoot at the player.");
        world.EnemyProjectiles.Clear();
        world.UpdateEnemies(0.01, 100, 100);
        if (world.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("A bat must wait for its ranged attack cooldown.");
        enemy.ShotCooldown = 0;
        enemy.StunTimer = 1;
        world.UpdateEnemies(0.01, 100, 100);
        if (world.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("A stunned bat must not shoot.");
        var bossShooter = new Enemy
        {
            X = GameWorld.BaseX + 500, Y = GameWorld.BaseY, Speed = 0,
            Chasing = true, Timer = 100, Kind = BatKind.Boss
        };
        var bossWorld = new GameWorld([], [bossShooter], new Random(4)) { Level = 5 };
        bossWorld.UpdateEnemies(0.01, 100, 100);
        if (bossWorld.EnemyProjectiles.Count != 3)
            throw new InvalidOperationException("The boss should fire a three-shot spread.");

        var hardLevel = new GameWorld([], [], new Random(5), progress: new GameProgress { Difficulty = Difficulty.Hard })
        {
            Level = 20
        };
        if (hardLevel.RangedAttackInterval(BatKind.Normal) >= world.RangedAttackInterval(BatKind.Normal) ||
            hardLevel.RangedProjectileSpeed(BatKind.Normal) <= world.RangedProjectileSpeed(BatKind.Normal))
            throw new InvalidOperationException("Enemy projectiles should become faster and more frequent at higher levels.");

        var shooter = new Enemy { X = GameWorld.BaseX + 2500, Y = GameWorld.BaseY, Speed = 0, Timer = 100 };
        var hitWorld = new GameWorld([], [shooter], new Random(6));
        hitWorld.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = hitWorld.PlayerX - 80, Y = hitWorld.PlayerY, Dx = 1, Speed = 1000
        });
        hitWorld.UpdateEnemies(0.1, 100, 100);
        if (hitWorld.TimesCaught != 1 || hitWorld.EnemyProjectiles.Count != 0 ||
            hitWorld.PlayerX != GameWorld.BaseX || hitWorld.PlayerY != GameWorld.BaseY)
            throw new InvalidOperationException("An enemy projectile hit should tag and respawn the player.");

        var shieldedWorld = new GameWorld([], [new Enemy
        {
            X = GameWorld.BaseX + 2500, Y = GameWorld.BaseY, Speed = 0, Timer = 100
        }], new Random(7), progress: new GameProgress { ShieldLevel = 1 });
        shieldedWorld.PowerUps.Add(new PowerUp
        {
            X = shieldedWorld.PlayerX, Y = shieldedWorld.PlayerY, Kind = PowerUpKind.Shield
        });
        shieldedWorld.Move(1, 0, 0.001);
        var shieldEffects = 0;
        shieldedWorld.ShieldTriggered += () => shieldEffects++;
        shieldedWorld.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = shieldedWorld.PlayerX - 80, Y = shieldedWorld.PlayerY, Dx = 1, Speed = 1000,
            BossBlast = true
        });
        shieldedWorld.UpdateEnemies(0.1, 100, 100);
        if (shieldedWorld.TimesCaught != 0 || shieldedWorld.ShieldCharges != 1 || shieldEffects != 1)
            throw new InvalidOperationException("A shield should absorb an enemy projectile and trigger its pushback.");

        var wall = new Wall(GameWorld.BaseX - 50, GameWorld.BaseY / GameWorld.DepthScale - 20,
            GameWorld.BaseX - 40, GameWorld.BaseY / GameWorld.DepthScale + 20);
        var blockedWorld = new GameWorld([], [shooter], new Random(8), [wall]);
        blockedWorld.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = blockedWorld.PlayerX - 100, Y = blockedWorld.PlayerY, Dx = 1, Speed = 1000
        });
        blockedWorld.UpdateEnemies(0.1, 100, 100);
        if (blockedWorld.TimesCaught != 0 || blockedWorld.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("Walls should block enemy projectiles.");

        var rock = new Rock(GameWorld.BaseX - 60, GameWorld.BaseY, 20);
        var rockWorld = new GameWorld([rock], [], new Random(8));
        rockWorld.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = rockWorld.PlayerX - 120, Y = rockWorld.PlayerY, Dx = 1, Speed = 1000
        });
        rockWorld.UpdateEnemies(0.15, 100, 100);
        if (rockWorld.TimesCaught != 0 || rockWorld.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("Rocks should block enemy projectiles.");

        var obscuredShooter = new Enemy
        {
            X = GameWorld.BaseX - 150, Y = GameWorld.BaseY, Speed = 0,
            Chasing = true, Timer = 100
        };
        var obscured = new GameWorld([], [obscuredShooter], new Random(8), [wall]);
        obscured.UpdateEnemies(0.01, 100, 100);
        if (obscured.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("Bats must not shoot through a wall.");

        var outOfRange = new GameWorld([], [], new Random(8));
        outOfRange.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = outOfRange.PlayerX - 100, Y = outOfRange.PlayerY, Dx = 1, Speed = 1000,
            Travelled = GameWorld.EnemyProjectileRange - 10
        });
        outOfRange.UpdateEnemies(0.2, 100, 100);
        if (outOfRange.TimesCaught != 0 || outOfRange.EnemyProjectiles.Count != 0)
            throw new InvalidOperationException("Projectiles must expire before hitting beyond their maximum range.");

        var progress = new GameProgress { Difficulty = Difficulty.Easy };
        var fixedDifficulty = new GameWorld([], [], new Random(1), progress: progress);
        var interval = fixedDifficulty.RangedAttackInterval(BatKind.Normal);
        progress.Difficulty = Difficulty.Hard;
        var snapshot = fixedDifficulty.CaptureRound(new ExplorationMap().Snapshot());
        var resumed = new GameWorld(snapshot, progress);
        if (fixedDifficulty.RangedAttackInterval(BatKind.Normal) != interval ||
            resumed.RangedAttackInterval(BatKind.Normal) != interval)
            throw new InvalidOperationException("Changing next-field difficulty must not alter a current or resumed field.");

        var guard = new Enemy { X = 100, Y = 100, Speed = 0, Kind = BatKind.Boss };
        var encounter = new GameWorld([], [guard], new Random(10)) { Level = 5 };
        var scale = GameWorld.Speed * encounter.PlayerBonus;
        encounter.Move(0, -1, 400.0 / GameWorld.DepthScale / scale);
        encounter.Move(1, 0, 1000.0 / scale);
        encounter.Move(-1, 0, 1000.0 / scale);
        encounter.Move(0, 1, 400.0 / GameWorld.DepthScale / scale);
        if (!encounter.HasFlag || encounter.HasWon || encounter.DirectionToBoss is null)
            throw new InvalidOperationException("A live boss must prevent level completion and be tracked after flag pickup.");
        guard.DamageTaken = guard.MaxHealth;
        encounter.Move(1, 0, 0.001);
        if (!encounter.HasWon)
            throw new InvalidOperationException("Returning the flag after defeating the boss should win.");
    }

    private static void CheckHazardsAndTrail()
    {
        var world = new GameWorld(Array.Empty<Rock>());
        world.Hazards.Add(new Hazard(world.PlayerX, world.PlayerY));
        world.Move(1, 0, 0.1);
        Near(world.PlayerX, GameWorld.BaseX + GameWorld.Speed * 0.6 * 0.1, "Hazard slows movement");
        world.Hazards.Clear();
        var before = world.PlayerX;
        world.Move(1, 0, 0.5);
        Near(world.PlayerX, before + GameWorld.Speed * 0.5, "Movement recovers outside a hazard");
        if (world.Breadcrumbs.Count < 2)
            throw new InvalidOperationException("Movement toward the flag should record a trail.");
        var generated = new GameWorld(new Random(2), level: 2);
        if (generated.Hazards.Count == 0)
            throw new InvalidOperationException("Later fields should contain hazards.");
        if (generated.Landmarks.Count != GameWorld.LandmarkCount ||
            generated.Landmarks.Select(l => l.Kind).Distinct().Count() != Enum.GetValues<LandmarkKind>().Length)
            throw new InvalidOperationException("Fields should contain every kind of landmark.");
        if (generated.Rocks.Select(r => r.Kind).Distinct().Count() != Enum.GetValues<RockKind>().Length - 2)
            throw new InvalidOperationException("Fields should mix rocks, trees, stumps and bushes.");
        var restoredLandmarks = new GameWorld(generated.CaptureRound(new ExplorationMap().Snapshot()), new GameProgress());
        if (!restoredLandmarks.Landmarks.SequenceEqual(generated.Landmarks))
            throw new InvalidOperationException("Landmarks must survive a saved round.");
    }

    private static void CheckRoundSave()
    {
        var progress = new GameProgress { Difficulty = Difficulty.Hard };
        var enemy = new Enemy { X = GameWorld.BaseX + 3000, Y = GameWorld.BaseY, Speed = 0, Kind = BatKind.Boss };
        var rocks = new[] { new Rock(GameWorld.BaseX - 1000, GameWorld.BaseY, 40) };
        var walls = new[] { new Wall(GameWorld.BaseX + 2200, 2000, GameWorld.BaseX + 2300, 2040) };
        var world = new GameWorld(rocks, [enemy], new Random(7), walls, progress) { Level = 3 };
        world.PowerUps.Add(new PowerUp { X = world.PlayerX + 2, Y = world.PlayerY, Kind = PowerUpKind.Shield });
        world.PowerUps.Add(new PowerUp { X = world.PlayerX + 2000, Y = world.PlayerY, Kind = PowerUpKind.Frost });
        world.Treasure.Add(new Treasure(world.PlayerX + 2, world.PlayerY, false));
        world.Treasure.Add(new Treasure(world.PlayerX + 2100, world.PlayerY, true));
        world.Hazards.Add(new Hazard(world.PlayerX + 2000, world.PlayerY));
        world.Move(1, 0, 0.001);
        world.Move(1, 0, 0.3);
        world.Arrows.Add(new Arrow { X = enemy.X, Y = enemy.Y - 60, Dy = 1 });
        world.EnemyProjectiles.Add(new EnemyProjectile
        {
            X = world.PlayerX - 100, Y = world.PlayerY, Dx = 1, Speed = 320, Travelled = 12,
            BossBlast = true
        });
        world.UpdateEnemies(0.01, 100, 100);
        enemy.ShotCooldown = 1.25;
        enemy.SpecialCooldown = 3.5;
        enemy.SpecialCharge = 0.8;
        world.Fire(1, 0);
        var exploration = new ExplorationMap();
        exploration.Reveal(world.PlayerX, world.PlayerY);
        var state = world.CaptureRound(exploration.Snapshot());
        progress.Round = state;
        enemy.DamageTaken = 19;
        world.EnemyProjectiles[0].X += 100;
        if (state.Enemies[0].DamageTaken != 1)
            throw new InvalidOperationException("A save snapshot must not change with the live world.");
        var path = Path.Combine(Path.GetTempPath(), $"capture-flag-round-{Guid.NewGuid():N}.txt");
        try
        {
            var store = new CheckpointStore(path);
            store.Save(progress);
            var loaded = store.Load();
            var saved = loaded.Round ?? throw new InvalidOperationException("The saved round is missing.");
            var restored = new GameWorld(saved, loaded);
            if (loaded.Gold != 5 || loaded.Difficulty != Difficulty.Hard || restored.Level != 3 ||
                restored.PlayerX != state.PlayerX || restored.PlayerY != state.PlayerY ||
                !restored.Rocks.SequenceEqual(rocks) || !restored.Walls.SequenceEqual(walls) ||
                restored.Enemies[0].DamageTaken != 1 || restored.Enemies[0].Kind != BatKind.Boss ||
                restored.Enemies[0].ShotCooldown != 1.25 ||
                restored.Enemies[0].SpecialCooldown != 3.5 || restored.Enemies[0].SpecialCharge != 0.8 ||
                restored.ShieldCharges != 1 || restored.PowerUps.Count != 1 || restored.Treasure.Count != 1 ||
                restored.Hazards.Count != 1 || !restored.Breadcrumbs.SequenceEqual(state.Breadcrumbs) ||
                restored.EnemyProjectiles.Count != 1 ||
                !restored.EnemyProjectiles[0].BossBlast ||
                restored.EnemyProjectiles[0].X != state.EnemyProjectiles[0].X ||
                restored.EnemyProjectiles[0].Travelled != state.EnemyProjectiles[0].Travelled ||
                !saved.Explored.SequenceEqual(exploration.Snapshot()) || restored.BowCooldown <= 0)
                throw new InvalidOperationException($"Round-trip mismatch: gold={loaded.Gold}, difficulty={loaded.Difficulty}, level={restored.Level}, " +
                    $"position={restored.PlayerX},{restored.PlayerY} expected={state.PlayerX},{state.PlayerY}, " +
                    $"rocks={restored.Rocks.SequenceEqual(rocks)}, walls={restored.Walls.SequenceEqual(walls)}, " +
                    $"damage={restored.Enemies[0].DamageTaken}, kind={restored.Enemies[0].Kind}, shield={restored.ShieldCharges}, " +
                    $"powerups={restored.PowerUps.Count}, treasure={restored.Treasure.Count}, hazards={restored.Hazards.Count}, " +
                    $"trail={restored.Breadcrumbs.SequenceEqual(state.Breadcrumbs)}, explored={saved.Explored.SequenceEqual(exploration.Snapshot())}, cooldown={restored.BowCooldown}.");
            restored.UpdateEnemies(restored.DrawTime + 0.001, 100, 100);
            if (restored.Arrows.Count != 1)
                throw new InvalidOperationException("A bow draw in progress should resume after loading.");

            var oldSave = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            var oldRound = oldSave["Round"]!.AsObject();
            oldRound.Remove("RoundDifficulty");
            oldRound.Remove("EnemyProjectiles");
            foreach (var oldEnemy in oldRound["Enemies"]!.AsArray())
            {
                oldEnemy!.AsObject().Remove("ShotCooldown");
                oldEnemy.AsObject().Remove("SpecialCooldown");
                oldEnemy.AsObject().Remove("SpecialCharge");
            }
            File.WriteAllText(path, oldSave.ToJsonString());
            var legacy = store.Load();
            if (legacy.Round is null || legacy.Round.EnemyProjectiles.Length != 0 ||
                new GameWorld(legacy.Round, legacy).RoundDifficulty != legacy.Difficulty)
                throw new InvalidOperationException("Old round saves must load without projectile fields.");

            File.WriteAllText(path, "{\"Version\":1,\"UnlockedLevel\":1,\"Gold\":0,\"DamageLevel\":0,\"MovementLevel\":0,\"FireRateLevel\":0,\"ShieldLevel\":0,\"Round\":{}}");
            try
            {
                store.Load();
                throw new InvalidOperationException("Incomplete round saves must be rejected.");
            }
            catch (InvalidDataException) { }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void Near(double actual, double expected, string message)
    {
        if (Math.Abs(actual - expected) > 0.0001)
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}");
    }
}
