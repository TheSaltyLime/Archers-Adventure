using ArchersAdventure;

internal static class AdventureChecks
{
    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        CheckInventory();
        CheckBranches();
        CheckClock();
        CheckSettings();
        CheckSpatial();
        CheckBiomes();
        CheckBranchEffects();
        CheckLegacySave();
        CheckEncounterBoundaries();
        foreach (var character in Enum.GetValues<CharacterClass>())
        {
            var enemy = new Enemy { X = GameWorld.BaseX, Y = GameWorld.BaseY + 30, Speed = 0, ShotCooldown = 100 };
            var world = new GameWorld([], [enemy], new Random(1), progress: new GameProgress { Character = character });
            Require(world.UseDefense() && !world.UseDefense(), "Defense must activate only once per cooldown.");
            world.UpdateEnemies(0.01);
            Require(world.TimesCaught == 0, "Defense must prevent a forward contact hit.");
            world.UpdateEnemies(6);
            Require(world.DefenseCooldown == 0, "Defense cooldown must expire.");
        }

        var wall = new Wall(GameWorld.BaseX - 100, (GameWorld.BaseY + 90) / GameWorld.DepthScale,
            GameWorld.BaseX + 100, (GameWorld.BaseY + 110) / GameWorld.DepthScale);
        var blink = new GameWorld([], [], new Random(1), [wall],
            new GameProgress { Character = CharacterClass.Wizard });
        blink.UseDefense();
        Require(blink.PlayerY < GameWorld.BaseY + 90, "Blink must not pass through walls.");
        var quest = new GameWorld([]);
        quest.Encounters.Add(new Encounter { Kind = EncounterKind.Shrine, X = quest.PlayerX, Y = quest.PlayerY });
        Require(quest.InteractEncounter() && quest.Cursed && !quest.UseDefense(), "Shrine must impose its curse.");
        quest.UpdateEnemies(15);
        Require(quest.Encounters[0].Complete && !quest.Cursed && quest.Progress.Gold > 0, "Shrine must reward completion.");
        var gold = quest.Progress.Gold;
        quest.UpdateEnemies(15);
        Require(quest.Progress.Gold == gold, "Encounter reward must only be granted once.");
        var state = quest.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
        Require(state.IsValid() && new GameWorld(state, quest.Progress).Encounters[0].Complete,
            "Encounter completion must survive checkpoint restoration.");
        var boss = new Enemy { Kind = BatKind.Boss, DamageTaken = 0, X = GameWorld.BaseX + 400,
            Y = GameWorld.BaseY, Speed = 0, Chasing = true, SpecialCooldown = 0, ShotCooldown = 100 };
        var fight = new GameWorld([], [boss], new Random(1));
        int warnings = 0;
        fight.BossWarning += () => warnings++;
        fight.UpdateEnemies(0.01);
        Require(boss.SpecialCharge > 0 && warnings == 1 && boss.SpecialAimX == fight.PlayerX,
            "Boss special must announce and lock its target before firing.");
        boss.DamageTaken = 8;
        Require(boss.Phase == 2, "Boss must enter phase two.");
        boss.DamageTaken = 15;
        Require(boss.Phase == 3, "Boss must enter phase three.");
        fight.UpdateEnemies(boss.ChargeTime);
        Require(fight.EnemyProjectiles.Count == GameWorld.BossBlastCount - 1,
            "Late-phase ring must leave an escape lane.");
    }

    private static void CheckLegacySave()
    {
        var progress = new GameProgress
        {
            Round = new GameWorld([]).CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size])
        };
        var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(progress))!;
        foreach (var name in new[] { "Settings", "Specialization", "FavoriteArmorIds" }) node.AsObject().Remove(name);
        foreach (var name in new[] { "Encounters", "BiomeFeatures", "BiomeTime", "RunePowerRemaining" })
            node["Round"]!.AsObject().Remove(name);
        var loaded = System.Text.Json.JsonSerializer.Deserialize<GameProgress>(node.ToJsonString())!;
        Require(loaded.IsValid() && loaded.Settings.IsValid() && loaded.Round!.Encounters.Length == 0,
            "Pre-update saves must load with valid defaults without regenerating the saved field.");
    }

    private static GameWorld BiomeWorld(int level)
    {
        var source = new GameWorld([]);
        var state = source.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
        state.Level = level;
        var world = new GameWorld(state, new GameProgress());
        world.BiomeFeatures.Add(new BiomeFeature(world.PlayerX, world.PlayerY));
        return world;
    }

    private static void CheckBiomes()
    {
        var wall = new Wall(GameWorld.BaseX + 90, (GameWorld.BaseY - 180) / GameWorld.DepthScale,
            GameWorld.BaseX + 110, (GameWorld.BaseY + 180) / GameWorld.DepthScale);
        var rescue = new GameWorld([], [], new Random(1), [wall]);
        rescue.Encounters.Add(new Encounter { Kind = EncounterKind.Prisoner, Active = true,
            X = GameWorld.BaseX + 220, Y = GameWorld.BaseY });
        for (var i = 0; i < 600; i++) rescue.UpdateEnemies(1.0 / 60);
        Require(rescue.Encounters[0].Complete, "Prisoner must navigate around terrain to reach home.");
        var forest = BiomeWorld(1);
        Require(forest.InteractBiome() && forest.ShieldCharges == 1 && !forest.InteractBiome(),
            "Ranger camps must grant one shield per cooldown.");
        var swamp = BiomeWorld(4);
        swamp.Move(1, 0, .1);
        Require(Math.Abs(swamp.PlayerX - GameWorld.BaseX - 21.45 * swamp.PlayerBonus) < .001,
            "Bog must slow player movement.");
        Require(swamp.InteractBiome(), "Bog crossing must be usable.");
        var x = swamp.PlayerX;
        swamp.Move(1, 0, .1);
        Require(Math.Abs(swamp.PlayerX - x - 33 * swamp.PlayerBonus) < .001,
            "Raised crossing must remove bog slowdown.");
        var snow = BiomeWorld(7);
        snow.Move(1, 0, .2);
        x = snow.PlayerX;
        snow.Move(0, 0, .1);
        Require(snow.PlayerX > x, "Ice must preserve momentum after releasing movement.");
        var ruins = BiomeWorld(10);
        Require(ruins.InteractBiome() && ruins.RunePowerRemaining == 10, "Ruins rune must grant timed attack power.");
        var lava = BiomeWorld(13);
        lava.UpdateEnemies(7.1);
        Require(lava.TimesCaught == 1, "An erupting vent must damage an unprotected player.");
        var sealedVent = BiomeWorld(13);
        Require(sealedVent.InteractBiome(), "Vent must be sealable.");
        sealedVent.UpdateEnemies(7.1);
        Require(sealedVent.TimesCaught == 0, "A sealed vent must not erupt.");
        var state = sealedVent.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
        Require(state.IsValid() && new GameWorld(state, new GameProgress()).BiomeFeatures[0].Cooldown > 12,
            "Terrain interactions must persist without regenerating the saved field.");
    }

    private static void CheckEncounterBoundaries()
    {
        foreach (var kind in new[] { EncounterKind.Survival, EncounterKind.Shrine, EncounterKind.Treasure })
        {
            var world = new GameWorld([]);
            world.Encounters.Add(new Encounter { Kind = kind, X = world.PlayerX, Y = world.PlayerY });
            Require(world.InteractEncounter(), $"{kind} must activate nearby.");
            var original = world.Encounters[0];
            world.Encounters[0] = original with { X = world.PlayerX + 660 };
            world.UpdateEnemies(1);
            Require(world.Encounters[0].Progress == 1, $"{kind} must progress at the old outside distance.");
            world.Encounters[0] = world.Encounters[0] with { X = world.PlayerX + GameWorld.EncounterDefenseRadius };
            world.UpdateEnemies(1);
            Require(world.Encounters[0].Progress == 2, $"{kind} must progress exactly on the boundary.");
            var snapshot = world.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
            Require(snapshot.IsValid(), $"{kind} progress checkpoint must be valid.");
            world = new GameWorld(snapshot, world.Progress);
            Require(world.Encounters[0].Progress == 2 && world.Encounters[0].Active,
                $"{kind} progress must survive restoration.");
            var notices = new List<string>();
            world.ArmorNotice += notices.Add;
            world.Encounters[0] = world.Encounters[0] with { X = world.PlayerX + GameWorld.EncounterDefenseRadius + .01 };
            world.UpdateEnemies(.1);
            Require(world.Encounters[0].Progress == 0 && world.Encounters[0].Active,
                $"{kind} must reset outside the boundary without cancelling.");
            world.UpdateEnemies(.1);
            Require(notices.Count == 1 && notices[0].Contains("timer reset"),
                $"{kind} must announce the reset once, not every frame.");
            world.Encounters[0] = world.Encounters[0] with { X = world.PlayerX };
            world.UpdateEnemies(world.Encounters[0].RequiredTime);
            Require(world.Encounters[0].Complete && world.Progress.Gold > 0,
                $"{kind} must restart and award its completion reward.");
        }
        var escort = new GameWorld([]);
        escort.Encounters.Add(new Encounter { Kind = EncounterKind.Prisoner, Active = true,
            X = escort.PlayerX + 600, Y = escort.PlayerY });
        escort.UpdateEnemies(.1);
        Require(escort.Encounters[0].X == escort.PlayerX + 600, "Prisoner must wait at the follow limit.");
        escort.Encounters[0] = escort.Encounters[0] with { X = escort.PlayerX + 599 };
        escort.UpdateEnemies(.1);
        Require(escort.Encounters[0].X < escort.PlayerX + 599, "Prisoner must follow within the existing range.");
    }

    private static void CheckBranchEffects()
    {
        foreach (var path in new[] { SkillPath.First, SkillPath.Second })
        {
            var source = new Enemy { X = GameWorld.BaseX + 590, Y = GameWorld.BaseY + 400,
                Speed = 0, Timer = 100, ShotCooldown = 100 };
            var target = new Enemy { X = GameWorld.BaseX + 780, Y = GameWorld.BaseY + 400,
                Speed = 0, Timer = 100, ShotCooldown = 100, HealthScale = 100 };
            var progress = new GameProgress { Character = CharacterClass.Wizard,
                SkillUnlocked = true, Specialization = path };
            var world = new GameWorld([], [source, target], new Random(2), progress: progress);
            world.UseSkill();
            world.UpdateEnemies(1.3);
            if (path == SkillPath.Second)
                Require(source.Defeated && target.DamageTaken == 12,
                    "Chain detonation must damage survivors outside Inferno's initial radius.");
            else
            {
                Require(target.DamageTaken == 0, "Burning ground must not affect enemies outside the zone.");
                target.X = GameWorld.BaseX;
                world.UpdateEnemies(.3);
                Require(!target.Defeated && target.DamageTaken == 3,
                    "Lingering burning ground must deal damage, not repeat Inferno's instant defeat.");
            }
        }
        var archerTarget = new Enemy { X = GameWorld.BaseX, Y = GameWorld.BaseY + 1200, Speed = 0,
            ShotCooldown = 100, Timer = 100, HealthScale = 100 };
        var sniper = new GameWorld([], [archerTarget], new Random(1), progress: new GameProgress
            { SkillUnlocked = true, Specialization = SkillPath.First });
        sniper.UseSkill();
        Require(archerTarget.DamageTaken == 12, "Sniper branch must extend reach and double base damage.");
        var swordTarget = new Enemy { X = GameWorld.BaseX, Y = GameWorld.BaseY - 350, Speed = 0,
            ShotCooldown = 100, Timer = 100, HealthScale = 100 };
        var glacial = new GameWorld([], [swordTarget], new Random(1), progress: new GameProgress
            { Character = CharacterClass.Swordsman, SkillUnlocked = true, Specialization = SkillPath.Second });
        glacial.UseSkill();
        Require(swordTarget.DamageTaken == 6 && swordTarget.StunTimer == 8,
            "Glacial ring must reach behind the player and apply frost stun.");
    }

    private static void CheckClock()
    {
        foreach (var rate in new[] { 30, 60, 120, 144 })
        {
            var clock = new SimulationClock();
            var ticks = 0;
            for (var i = 0; i < rate * 10; i++) ticks += clock.Advance(1.0 / rate);
            Require(ticks == 600 && clock.DroppedSeconds == 0, "Simulation must run 60 ticks/second across refresh rates.");
        }
        var stalled = new SimulationClock();
        Require(stalled.Advance(1) == 8 && Math.Abs(stalled.DroppedSeconds - 52.0 / 60) < 1e-6,
            "Long stalls must have bounded catch-up and explicit dropped time.");
        Require(stalled.Advance(0) == 0, "Dropped backlog must not cause later catch-up spirals.");
        stalled.Advance(.005);
        stalled.Reset();
        Require(stalled.Advance(.012) == 0, "Pause/reset must clear partial steps.");
    }

    private static void CheckSettings()
        {
            var settings = new PlayerSettings();
            Require(settings.IsValid() && !settings.TryBind(InputAction.Attack, "Escape", out _) &&
                !settings.TryBind(InputAction.Attack, "W", out _), "Reserved and conflicting bindings must be rejected.");
            Require(settings.TryBind(InputAction.MoveUp, "Up", out _) && settings.Matches(InputAction.MoveUp, "Up") &&
                !settings.Matches(InputAction.MoveUp, "W"), "Remapping must replace the old control.");
            var progress = new GameProgress { Settings = settings };
            var snapshot = progress.Copy();
            snapshot.Settings.ReducedMotion = true;
            snapshot.Settings.TryBind(InputAction.Skill, "R", out _);
            Require(!progress.Settings.ReducedMotion && progress.Settings.Binding(InputAction.Skill) == "Q",
                "Settings edits must be isolated before saving.");
            var loaded = System.Text.Json.JsonSerializer.Deserialize<GameProgress>(
                System.Text.Json.JsonSerializer.Serialize(progress))!;
            Require(loaded.IsValid() && loaded.Settings.Binding(InputAction.MoveUp) == "Up",
                "Player settings must survive serialization.");
            loaded.Settings.MenuScale = double.NaN;
            Require(!loaded.IsValid(), "Invalid settings must be rejected explicitly.");
        }

        private static void CheckSpatial()
        {
            var random = new Random(555);
            var enemies = Enumerable.Range(0, 120).Select(i => new Enemy
            {
                X = GameWorld.BaseX + random.Next(-1500, 1500),
                Y = GameWorld.BaseY + random.Next(-1000, 1000), Speed = 0, Timer = 1000,
                ShotCooldown = 1000, Kind = i % 13 == 0 ? BatKind.Boss : BatKind.Normal, HealthScale = 1000
            }).ToArray();
            var source = new GameWorld([], enemies, new Random(0));
            for (var i = 0; i < 160; i++)
            {
                var angle = i * Math.Tau / 160;
                source.Arrows.Add(new Arrow { X = source.PlayerX, Y = source.PlayerY - 60, Height = 60,
                    Dx = Math.Cos(angle), Dy = Math.Sin(angle) });
            }
            var state = source.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]);
            var linear = new GameWorld(state, new GameProgress()) { UseEnemySpatialIndex = false };
            var indexed = new GameWorld(state, new GameProgress());
            for (var frame = 0; frame < 60; frame++)
            {
                linear.UpdateEnemies(1.0 / 60);
                indexed.UpdateEnemies(1.0 / 60);
                Require(linear.Enemies.Select(e => e.DamageTaken).SequenceEqual(indexed.Enemies.Select(e => e.DamageTaken)) &&
                    linear.Arrows.Select(a => (a.X, a.Y)).SequenceEqual(indexed.Arrows.Select(a => (a.X, a.Y))),
                    "Indexed collision must match ordered linear hits, including large boss hitboxes.");
            }
        }
    private static void CheckInventory()
    {
        var progress = new GameProgress();
        var worn = new ArmorItem { Slot = ArmorSlot.Chest, Style = ArmorStyle.Vanguard };
        var favorite = new ArmorItem { Slot = ArmorSlot.Head };
        var unwanted = new ArmorItem { Slot = ArmorSlot.Chest, Style = ArmorStyle.Swift };
        foreach (var item in new[] { worn, favorite, unwanted }) progress.TryCollectArmor(item);
        progress.TryEquipArmor(worn.Id);
        progress.TryToggleFavorite(favorite.Id);
        var snapshot = progress.Copy();
        Require(snapshot.TryToggleFavorite(favorite.Id) && progress.FavoriteArmorIds.Contains(favorite.Id),
            "Favorite state must be isolated during save transactions.");
        Require(!progress.TrySellArmor(favorite.Id) && progress.SellUnwantedArmor() == 1 &&
            progress.ArmorInventory.Count == 2 && progress.Gold == unwanted.SellPrice,
            "Bulk sell must protect worn and favorite items and pay exactly once.");
        Require(progress.ArmorComparison(unwanted).Contains("Movement: 0.96x -> 1.08x") &&
            progress.EquippedArmor(ArmorSlot.Chest) == worn, "Comparison must replace the slot without mutating equipment.");
        var json = System.Text.Json.JsonSerializer.Serialize(progress);
        var loaded = System.Text.Json.JsonSerializer.Deserialize<GameProgress>(json)!;
        Require(loaded.IsValid() && loaded.FavoriteArmorIds.Contains(favorite.Id), "Favorites must persist.");
    }

    private static void CheckBranches()
    {
        foreach (var character in Enum.GetValues<CharacterClass>())
        foreach (var path in new[] { SkillPath.First, SkillPath.Second })
        {
            var progress = new GameProgress { Gold = 1000, Character = character, SkillUnlocked = true };
            Require(progress.TrySpecialize(path) && !progress.TrySpecialize(path == SkillPath.First ?
                SkillPath.Second : SkillPath.First) && progress.Gold == 650, "Branches must be exclusive and charge once.");
            var target = new Enemy { X = GameWorld.BaseX, Y = GameWorld.BaseY + 200, Speed = 0,
                HealthScale = 100, ShotCooldown = 100, Timer = 100 };
            var world = new GameWorld([], [target], new Random(2), progress: progress);
            Require(world.UseSkill(), "Specialized skill must activate.");
            world.UpdateEnemies(0.5);
            world.UpdateEnemies(0.8);
            Require(target.DamageTaken > 0, "Every branch must apply skill damage.");
            Require(progress.ClassChangeRefund == 425, "Class change must refund half skill and branch spending.");
            progress.TryChangeClass(character == CharacterClass.Archer ? CharacterClass.Wizard : CharacterClass.Archer);
            Require(progress.Specialization == SkillPath.None, "Class changes must reset specialization.");
        }
        var blocked = new GameProgress { Gold = 1000 };
        Require(!blocked.TrySpecialize(SkillPath.First), "Branch must require the base skill.");
        var diagnostic = new FrameDiagnostics { Enabled = true };
        using (diagnostic.Measure()) { }
        diagnostic.RecordFrame(.05);
        Require(diagnostic.Summary().Contains("50.0ms") && diagnostic.Summary().Contains("CPU update p95"),
            "Diagnostics must report measured frame duration and update timing.");
    }
}
