namespace ArchersAdventure;

internal enum RockKind { Rock, Tree, Stump, Bush, Stalagmite, Crystal }

internal readonly record struct Cave(double X, double Y);
internal readonly record struct ShopHut(double X, double Y);
internal readonly record struct CastleGate(double X, double Y);

internal readonly record struct Rock(double X, double Y, double Radius, RockKind Kind = RockKind.Rock);

// Walls are axis-aligned boxes in ground coordinates (Top and Bottom are unprojected).
internal readonly record struct Wall(double Left, double Top, double Right, double Bottom);

internal enum PowerUpKind { MoveSpeed, ShotSpeed, Burst, Shield, Frost }
internal enum BatKind { Normal, Armored, Scout, Elite, Boss, Slime, Spider, Wraith, Golem }

internal readonly record struct Breadcrumb(double X, double Y);
internal readonly record struct Hazard(double X, double Y);

internal enum LandmarkKind { Tower, Pond, Ruins, Campfire, Obelisk, Grove }

internal readonly record struct Landmark(double X, double Y, LandmarkKind Kind);

internal readonly record struct Treasure(double X, double Y, bool IsChest)
{
    public int Value => IsChest ? 30 : 5;
}

internal sealed class PowerUp
{
    public double X { get; init; }
    public double Y { get; init; }
    public PowerUpKind Kind { get; init; }
}

internal sealed class Arrow
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Dx { get; set; }
    public double Dy { get; set; }
    public double Height { get; init; }
    public double Travelled { get; set; }
    public bool Frost { get; init; }
    public bool Spell { get; init; }
}

internal sealed class EnemyProjectile
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Dx { get; set; }
    public double Dy { get; set; }
    public double Speed { get; set; }
    public double Travelled { get; set; }
    public bool BossBlast { get; init; }
    public bool Web { get; init; }
    public bool Phase { get; init; }
    public bool Shock { get; init; }
}

internal sealed class Puddle
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Remaining { get; set; } = GameWorld.PuddleDuration;
}

internal sealed class Enemy
{
    public double StunTimer { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Heading { get; set; }
    public double Timer { get; set; }
    public double ShotCooldown { get; set; }
    public double SpecialCooldown { get; set; } = GameWorld.BossSpecialInterval;
    public double SpecialCharge { get; set; }
    public double SpecialAimX { get; set; }
    public double SpecialAimY { get; set; }
    public int Phase => Kind != BatKind.Boss ? 1 :
        DamageTaken >= MaxHealth * 0.67 ? 3 : DamageTaken >= MaxHealth * 0.34 ? 2 : 1;
    public bool Chasing { get; set; }
    public double Speed { get; set; } = GameWorld.EnemySpeed;
    public double PuddleTimer { get; set; }
    public BatKind Kind { get; init; }
    public bool CastleGuard { get; init; }
    public int CastleRoom { get; init; }
    // Which monster a boss is a giant version of; anything but the four crawler kinds means a bat.
    public BatKind BossForm { get; init; }
    public BatKind Form => Kind != BatKind.Boss ? Kind :
        BossForm is BatKind.Slime or BatKind.Spider or BatKind.Wraith or BatKind.Golem ? BossForm : BatKind.Boss;
    public double ChargeTime => Form == BatKind.Golem ? GameWorld.GolemSpecialChargeTime : GameWorld.BossSpecialChargeTime;
    public double SpecialInterval => Form == BatKind.Golem ? GameWorld.GolemSpecialInterval : GameWorld.BossSpecialInterval;
    public int ArmorHitsRemaining { get; set; } = 2;
    public int DamageTaken { get; set; }
    public double HealthScale { get; init; } = 1;
    public int MaxHealth => (int)Math.Ceiling(BaseHealth * Math.Clamp(HealthScale, 1, 1000));
    private int BaseHealth => Kind switch
    {
        BatKind.Scout => 2, BatKind.Armored => 5, BatKind.Elite => 8, BatKind.Boss => 20,
        BatKind.Slime => 4, BatKind.Spider => 3, BatKind.Wraith => 5, BatKind.Golem => 12, _ => 3
    };
    public bool Defeated => DamageTaken >= MaxHealth;
    public int GoldReward => Kind switch
    {
        BatKind.Scout => 8, BatKind.Armored => 12, BatKind.Elite => 30, BatKind.Boss => 100,
        BatKind.Slime => 10, BatKind.Spider => 14, BatKind.Wraith => 18, BatKind.Golem => 35, _ => 6
    };
    public bool PassesThroughTerrain => Kind is BatKind.Boss or BatKind.Wraith;
    public bool HasStomp => Kind is BatKind.Boss or BatKind.Golem;
}

internal sealed partial class GameWorld
{
    public const double FieldSize = 16000;
    public const double DepthScale = 0.7071067811865476;
    public const double ProjectedHeight = FieldSize * DepthScale;
    private const double DefaultFlagX = BaseX + 1000;
    private const double DefaultFlagY = ProjectedHeight / 2 - 400;
    private const double FlagEdgeMargin = 300;
    private const double FlagMinBaseDistance = 800;
    private const double FlagMinPreviousDistance = 800;
    public const double BaseX = FieldSize / 2;
    public const double BaseY = ProjectedHeight / 2;
    public const double BaseRadius = 90;
    internal const double PlayerCollisionRadius = 22;
    internal const int RockCount = 900;
    internal const int EnemyCount = 72;
    internal const int LandmarkCount = 24;
    internal const int CaveCount = 6;
    internal const int CaveRockCount = 650;
    internal const int CaveEnemyCount = 48;
    internal const double CaveEntryRadius = 70;
    private const double CaveMinSpacing = 1500;
    internal const double EnemySpeedPerLevel = 1.02;
    internal const double EnemyProjectileRadius = 9;
    internal const double EnemyProjectileRange = 1800;
    internal const int MaxEnemyProjectiles = 2000;
    internal const double BossSpecialInterval = 7;
    internal const double BossSpecialChargeTime = 1.5;
    internal const int BossBlastCount = 12;
    internal const int GolemShockCount = 10;
    internal const double GolemSpecialInterval = 5;
    internal const double GolemSpecialChargeTime = 1.2;
    internal const double PuddleDuration = 9;
    internal const double WebSlowDuration = 2.5;
    internal const int SlimeMinLevel = 3;
    internal const int SpiderMinLevel = 6;
    internal const int WraithMinLevel = 9;
    internal const int GolemMinLevel = 12;
    internal const int MaxPuddles = 80;
    public List<Puddle> Puddles { get; } = [];
    public double PlayerSlowTimer { get; private set; }
    private const double PlayerProjectileHitRadius = PlayerCollisionRadius + EnemyProjectileRadius;
    internal const double PlayerBonusPerLevel = 1.03;
    internal const double ArrowSpeed = 900;
    internal const double ArrowRange = 1100;
    internal const double ArrowCooldown = 0.6;
    internal const double ArrowDrawTime = 0.18;
    internal const double StunDuration = 4;
    private const double EnemyHitHalfWidth = 60;
    private const double EnemyHitHeight = 120;
    private const double EnemyHitFootDepth = 4;
    internal const double BowScale = 1.8;
    internal const double BowShoulderX = -8;
    internal const double BowShoulderY = -37;
    internal const double BowReach = 25;
    internal const int PowerUpsPerKind = 12;
    internal const int BurstPowerUps = 6;
    internal const int ShieldPowerUps = 6;
    internal const int FrostPowerUps = 6;
    internal const int CoinsPerRound = 100;
    internal const int ChestsPerRound = 10;
    internal const int BurstMinLevel = 3;
    internal const int BurstArrows = 16;
    internal const double PowerUpRadius = 14;
    internal const double BoostDuration = 8;
    internal const double FrostStunFactor = 2;
    internal const double ShieldRepelRadius = 150;
    internal const double ShieldKnockbackDistance = 180;
    internal const double MoveBoostFactor = 1.5;
    internal const double ShotBoostCooldown = 0.4;
    internal const double ShotBoostArrowSpeed = 1.4;
    private const double PowerUpPickupDistance = PowerUpRadius + PlayerCollisionRadius;
    internal const double EnemySpeed = 225;
    internal const double EnemyMaxSpeed = 360;
    private const double EnemyMinBaseDistance = 1500;
    private const double EnemyTouchDistance = 2 * PlayerCollisionRadius;
    private const double PlayerMargin = 24;
    internal const double Speed = 330;
    internal const int ArrowBounceLevel = 5;
    private const double FlagPickupRadius = 36;
    private const double RockClearance = 80;
    private const double WallLength = 220;
    private const double WallThickness = 36;
    private const double WallGap = 110;
    private const double WallRockGap = 60;
    private const int WallChainsPerLevel = 15;
    private const int MaxWallChains = 1000;
    internal const int MazeLevel = 20;
    private const int GridCell = 40;
    private const double GridInflate = 42;
    private static readonly int GridSize = (int)Math.Ceiling(FieldSize / GridCell);
    private const int TerrainCell = 256;
    private static readonly int TerrainGridSize = (int)Math.Ceiling(FieldSize / TerrainCell);
    private readonly List<int>?[] _rockBuckets = new List<int>?[TerrainGridSize * TerrainGridSize];
    private readonly List<int>?[] _wallBuckets = new List<int>?[TerrainGridSize * TerrainGridSize];

    private bool[]? _reachable;
    private readonly bool[] _navigationBlocked;
    private readonly int[] _navigationDistance = new int[GridSize * GridSize];
    private readonly int[] _navigationQueue = new int[GridSize * GridSize];
    private int _navigationTarget = -1;
    private double _navigationRefresh;
    private const double PointClearance = 140;
    private const double HorizontalPadding = 48;
    private const double TopPadding = 120;
    private const double BottomPadding = 48;

    private readonly Random _random;

    public GameWorld() : this(Random.Shared)
    {
    }

    public GameWorld(double previousFlagX, double previousFlagY, int level = 1, GameProgress? progress = null)
        : this(Random.Shared, previousFlagX, previousFlagY, level, progress)
    {
    }

    internal GameWorld(Random random, double? previousFlagX = null, double? previousFlagY = null, int level = 1,
        GameProgress? progress = null)
    {
        _random = random;
        Progress = progress ?? new GameProgress();
        RoundDifficulty = Progress.Difficulty;
        Character = Progress.Character;
        Level = Math.Max(1, level);
        var enemyCount = Math.Max(1, (int)Math.Round((EnemyCount + Level - 1) *
            (Progress.Difficulty == Difficulty.Easy ? 0.7 : Progress.Difficulty == Difficulty.Hard ? 1.3 : 1)));
        var enemySpeedFactor = Math.Pow(EnemySpeedPerLevel, Level - 1) *
            (Progress.Difficulty == Difficulty.Easy ? 0.8 : Progress.Difficulty == Difficulty.Hard ? 1.2 : 1);
        (FlagStartX, FlagStartY) = ChooseFlagPosition(random, previousFlagX, previousFlagY);
        Rocks = Array.AsReadOnly(CreateRocks(random, FlagStartX, FlagStartY).Take(RocksForLevel(Level)).ToArray());
        Walls = CreateWalls(random, Level);
        IndexTerrain();
        _navigationBlocked = CreateNavigationGrid();
        Enemies = BuildEnemies(random, enemyCount, enemySpeedFactor, Level % 5 == 0);
        CreatePowerUps();
        CreateTreasure(random);
        for (var i = 0; Level >= 2 && i < 12; i++)
        {
            var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + 40, 500, 0);
            Hazards.Add(new Hazard(x, y));
        }

        var kinds = Enum.GetValues<LandmarkKind>();
        for (var i = 0; i < LandmarkCount; i++)
        {
            var (x, y) = FindOpenPosition(300, PlayerCollisionRadius + 80, 600, 0);
            Landmarks.Add(new Landmark(x, y, kinds[i % kinds.Length]));
        }

        CreateCaves(random);
        if (Level % ShopInterval == 0)
        {
            if (random.Next(2) == 0) PlaceShopHut();
            else ShopCaveIndex = random.Next(Caves.Count);
        }
        PlaceCastle();
        CreateEncounters();
        CreateBiomeFeatures();
    }

    private void PlaceCastle()
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var (x, y) = FindOpenPosition(500, PlayerCollisionRadius + 15, 1200, 0);
            if (Caves.Any(c => Distance(c.X, c.Y, x, y) < 500) ||
                Landmarks.Any(l => Distance(l.X, l.Y, x, y) < 400) ||
                Shop is { } hut && Distance(hut.X, hut.Y, x, y) < 500)
                continue;
            Castle = new CastleGate(x, y);
            return;
        }
        throw new InvalidOperationException("Could not place a castle away from other entrances.");
    }

    private void PlaceShopHut()
    {
        var (x, y) = FindOpenPosition(500, PlayerCollisionRadius + 150, 900, 0);
        Shop = new ShopHut(x, y);
    }

    // A small safe room with a shopkeeper; it has no enemies and is entered through a hut door.
    private GameWorld(int level, GameProgress progress, bool shopRoom)
    {
        _random = Random.Shared;
        Progress = progress;
        RoundDifficulty = progress.Difficulty;
        Character = progress.Character;
        Level = Math.Max(1, level);
        IsShop = shopRoom;
        _flagPresent = false;
        FlagStartX = DefaultFlagX;
        FlagStartY = DefaultFlagY;
        Rocks = Array.AsReadOnly(Array.Empty<Rock>());
        Walls = Array.AsReadOnly(Array.Empty<Wall>());
        IndexTerrain();
        _navigationBlocked = CreateNavigationGrid();
        Enemies = Array.AsReadOnly(Array.Empty<Enemy>());
        PlayerX = BaseX;
        PlayerY = ShopDoorY - 130;
        FacingX = 0;
        FacingY = -1;
    }

    internal static GameWorld CreateShop(int level, GameProgress progress) => new(level, progress, true);

    private GameWorld(int level, GameProgress progress, int bossDamage, bool cleared, int[]? guardDamage)
    {
        _random = Random.Shared;
        Progress = progress;
        RoundDifficulty = progress.Difficulty;
        Character = progress.Character;
        Level = Math.Max(1, level);
        IsCastle = true;
        _flagPresent = false;
        FlagStartX = DefaultFlagX;
        FlagStartY = DefaultFlagY;
        Rocks = Array.AsReadOnly(Array.Empty<Rock>());
        Walls = Array.AsReadOnly(CreateCastleWalls());
        IndexTerrain();
        _navigationBlocked = CreateNavigationGrid();
        var boss = new Enemy
        {
            X = BaseX, Y = CastleBossY, Kind = BatKind.Boss,
            HealthScale = Math.Min(1000, 3 * (1 + 0.2 * (Level - 1))),
            Speed = Math.Min(EnemyMaxSpeed, 210 * Math.Pow(EnemySpeedPerLevel, Level - 1)),
            Chasing = false, ShotCooldown = 1.5, SpecialCooldown = 4
        };
        boss.DamageTaken = cleared ? boss.MaxHealth : Math.Min(bossDamage, boss.MaxHealth - 1);
        var enemies = new List<Enemy> { boss };
        for (var i = 0; i < CastleGuardCount; i++)
        {
            var guard = new Enemy
            {
                Kind = BatKind.Armored, CastleGuard = true, CastleRoom = i / 2,
                HealthScale = 1 + 0.15 * (Level - 1),
                Speed = Math.Min(EnemyMaxSpeed, 130 * Math.Pow(EnemySpeedPerLevel, Level - 1)),
                ShotCooldown = 1.8
            };
            guard.DamageTaken = cleared ? guard.MaxHealth : guardDamage is not null && i < guardDamage.Length
                ? Math.Min(guardDamage[i], guard.MaxHealth) : 0;
            ResetCastleEnemy(guard, i + 1);
            enemies.Add(guard);
        }
        Enemies = enemies.AsReadOnly();
        PlayerX = BaseX;
        PlayerY = CastleSpawnY;
        FacingX = 0;
        FacingY = -1;
    }

    internal static GameWorld CreateCastle(int level, GameProgress progress, int bossDamage, bool cleared,
        int[]? guardDamage = null) => new(level, progress, bossDamage, cleared, guardDamage);

    internal static Wall[] CreateCastleWalls()
    {
        var walls = new List<Wall>();
        for (var room = 0; room < 2; room++)
        {
            var y = CastlePartitionY(room);
            var doorX = CastlePartitionDoorX(room);
            walls.Add(new Wall(BaseX - CastleHalfWidth, (y - 18) / DepthScale,
                doorX - 120, (y + 18) / DepthScale));
            walls.Add(new Wall(doorX + 120, (y - 18) / DepthScale,
                BaseX + CastleHalfWidth, (y + 18) / DepthScale));
        }
        return walls.ToArray();
    }

    internal static double CastlePartitionY(int room) => BaseY + (room == 0 ? 500 : -500);
    internal static double CastlePartitionDoorX(int room) => BaseX + (room == 0 ? -300 : 300);
    internal int CurrentCastleRoom => PlayerY > CastlePartitionY(0) ? 0 :
        PlayerY > CastlePartitionY(1) ? 1 : 2;
    internal int CastleGuardsRemaining => Enemies.Count(e => e.CastleGuard && !e.Defeated);

    private static void ResetCastleEnemy(Enemy enemy, int index)
    {
        enemy.X = BaseX + (index == 0 ? 0 : index % 2 == 0 ? 250 : -250);
        enemy.Y = index == 0 ? CastleBossY : BaseY + (enemy.CastleRoom == 0 ? 850 : -100);
        enemy.Chasing = false;
        enemy.Timer = 0;
        enemy.SpecialCharge = 0;
        enemy.SpecialCooldown = 4;
        enemy.ShotCooldown = 1.5;
    }

    // The flag always lies inside one cave; the other caves are decoys with their own enemies and loot.
    private void CreateCaves(Random random)
    {
        FlagCaveIndex = random.Next(CaveCount);
        for (var i = 0; i < CaveCount; i++)
        {
            if (i == FlagCaveIndex)
            {
                Caves.Add(new Cave(FlagStartX, FlagStartY));
                continue;
            }

            for (var attempt = 0; ; attempt++)
            {
                var (x, y) = FindOpenPosition(400, PlayerCollisionRadius + 110, 1500, 0);
                if (attempt >= 60 || Caves.All(c => Distance(c.X, c.Y, x, y) >= CaveMinSpacing))
                {
                    Caves.Add(new Cave(x, y));
                    break;
                }
            }
        }
    }

    // Builds an underground map. The base position doubles as the exit back to the surface.
    private GameWorld(Random random, int level, GameProgress progress, bool hasFlag, bool hasShop)
    {
        _random = random;
        Progress = progress;
        RoundDifficulty = progress.Difficulty;
        Character = progress.Character;
        Level = Math.Max(1, level);
        IsCave = true;
        _flagPresent = hasFlag;
        (FlagStartX, FlagStartY) = ChooseFlagPosition(random, null, null);
        Rocks = Array.AsReadOnly(CreateRocks(random, FlagStartX, FlagStartY, CaveRockCount, cave: true).ToArray());
        Walls = CreateWalls(random, Math.Min(Level + 2, 8));
        IndexTerrain();
        _navigationBlocked = CreateNavigationGrid();
        var difficultyFactor = Progress.Difficulty == Difficulty.Easy ? 0.7 : Progress.Difficulty == Difficulty.Hard ? 1.3 : 1;
        var enemySpeedFactor = Math.Pow(EnemySpeedPerLevel, Level - 1) * (difficultyFactor + 0.1);
        Enemies = BuildEnemies(random, Math.Max(1, (int)Math.Round((CaveEnemyCount + Level) * difficultyFactor)),
            enemySpeedFactor, false);
        CreatePowerUps();
        CreateTreasure(random);
        for (var i = 0; i < 16; i++)
        {
            var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + 40, 500, 0);
            Hazards.Add(new Hazard(x, y));
        }
        if (hasShop) PlaceShopHut();
    }

    internal static GameWorld CreateCave(Random random, int level, GameProgress progress, bool hasFlag,
        bool hasShop = false) => new(random, level, progress, hasFlag, hasShop);

    private IReadOnlyList<Enemy> BuildEnemies(Random random, int enemyCount, double enemySpeedFactor, bool withBoss)
    {
        var enemies = new List<Enemy>(enemyCount);
        for (var i = 0; i < enemyCount; i++)
        {
            var (x, y) = FindOpenPosition(200, PlayerCollisionRadius + 4, EnemyMinBaseDistance, 0);
            var kind = withBoss && i == 0 ? BatKind.Boss : random.Next(20) switch
            {
                0 => BatKind.Elite,
                >= 1 and <= 4 => BatKind.Armored,
                >= 5 and <= 8 => BatKind.Scout,
                _ => BatKind.Normal
            };
            if (kind != BatKind.Boss && Level >= SlimeMinLevel)
            {
                var unlocked = 1 + (Level >= SpiderMinLevel ? 1 : 0) + (Level >= WraithMinLevel ? 1 : 0) +
                    (Level >= GolemMinLevel ? 1 : 0);
                if (random.NextDouble() < Math.Min(0.15 + 0.02 * (Level - SlimeMinLevel), 0.45))
                {
                    kind = (BatKind.Slime + random.Next(unlocked));
                    // Slime..Golem are consecutive enum values, so index maps directly.
                }
            }
            var bossForm = BatKind.Normal;
            if (kind != BatKind.Boss && i % 4 == 0)
                kind = Biome switch
                {
                    BiomeKind.Swamp when Level >= SlimeMinLevel => BatKind.Slime,
                    BiomeKind.Snow => BatKind.Scout,
                    BiomeKind.Ruins when Level >= WraithMinLevel => BatKind.Wraith,
                    BiomeKind.Volcanic when Level >= GolemMinLevel => BatKind.Golem,
                    _ => kind
                };
            if (kind == BatKind.Boss)
            {
                (x, y) = (FlagStartX, FlagStartY);
                // Bat plus every crawler unlocked at this level.
                var forms = new List<BatKind> { BatKind.Normal };
                if (Level >= SlimeMinLevel) forms.Add(BatKind.Slime);
                if (Level >= SpiderMinLevel) forms.Add(BatKind.Spider);
                if (Level >= WraithMinLevel) forms.Add(BatKind.Wraith);
                if (Level >= GolemMinLevel) forms.Add(BatKind.Golem);
                bossForm = forms[random.Next(forms.Count)];
            }
            enemies.Add(new Enemy
            {
                X = x,
                Y = y,
                Kind = kind,
                BossForm = bossForm,
                HealthScale = 1 + 0.2 * (Level - 1),
                ShotCooldown = 0.75,
                Speed = (EnemySpeed + random.NextDouble() * (EnemyMaxSpeed - EnemySpeed)) * enemySpeedFactor *
                    (kind switch
                    {
                        BatKind.Armored => 0.8, BatKind.Scout => 1.2, BatKind.Elite => 0.9, BatKind.Boss => 0.85,
                        BatKind.Slime => 0.7, BatKind.Spider => 1.25, BatKind.Wraith => 0.9, BatKind.Golem => 0.55,
                        _ => 1
                    })
            });
        }

        return enemies.AsReadOnly();
    }

    private void CreatePowerUps()
    {
        for (var i = 0; i < PowerUpsPerKind * 2; i++)
        {
            var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + PowerUpRadius + 20, 400, 0);
            PowerUps.Add(new PowerUp { X = x, Y = y, Kind = i % 2 == 0 ? PowerUpKind.MoveSpeed : PowerUpKind.ShotSpeed });
        }

        for (var i = 0; Level >= BurstMinLevel && i < BurstPowerUps; i++)
        {
            var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + PowerUpRadius + 20, 400, 0);
            PowerUps.Add(new PowerUp { X = x, Y = y, Kind = PowerUpKind.Burst });
        }

        foreach (var (kind, count) in new[]
        {
            (PowerUpKind.Shield, ShieldPowerUps),
            (PowerUpKind.Frost, FrostPowerUps)
        })
        {
            for (var i = 0; i < count; i++)
            {
                var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + PowerUpRadius + 20, 400, 0);
                PowerUps.Add(new PowerUp { X = x, Y = y, Kind = kind });
            }
        }
    }

    internal GameWorld(IReadOnlyList<Rock> rocks) : this(rocks, [], new Random())
    {
    }

    internal GameWorld(IReadOnlyList<Rock> rocks, IEnumerable<Enemy> enemies, Random random,
        IEnumerable<Wall>? walls = null, GameProgress? progress = null)
    {
        _random = random;
        Progress = progress ?? new GameProgress();
        RoundDifficulty = Progress.Difficulty;
        Character = Progress.Character;
        Level = 1;
        FlagStartX = DefaultFlagX;
        FlagStartY = DefaultFlagY;
        Rocks = Array.AsReadOnly(rocks.ToArray());
        Walls = Array.AsReadOnly((walls ?? []).ToArray());
        IndexTerrain();
        _navigationBlocked = CreateNavigationGrid();
        Enemies = Array.AsReadOnly(enemies.ToArray());
    }

    internal GameWorld(RoundState state, GameProgress progress)
        : this(state.Rocks, state.Enemies.Select(CloneEnemy), Random.Shared, state.Walls, progress)
    {
        if (!state.IsValid()) throw new ArgumentException("Invalid saved round.", nameof(state));
        Level = state.Level;
        RoundDifficulty = state.RoundDifficulty ?? progress.Difficulty;
        Character = state.Character ?? progress.Character;
        progress.Character = Character;
        PlayerX = state.PlayerX;
        PlayerY = state.PlayerY;
        FlagStartX = state.FlagX;
        FlagStartY = state.FlagY;
        HasFlag = state.HasFlag;
        TimesCaught = state.TimesCaught;
        BowCooldown = state.BowCooldown;
        FacingX = state.FacingX;
        FacingY = state.FacingY;
        WalkPhase = state.WalkPhase;
        ShotAge = state.ShotAge;
        AimX = state.AimX;
        AimY = state.AimY;
        _drawing = state.Drawing;
        MoveBoostTimer = state.MoveBoostTimer;
        ShotBoostTimer = state.ShotBoostTimer;
        FrostBoostTimer = state.FrostBoostTimer;
        BurstReady = state.BurstReady;
        ShieldCharges = state.ShieldCharges;
        Arrows.AddRange(state.Arrows.Select(CloneArrow));
        EnemyProjectiles.AddRange(state.EnemyProjectiles.Select(CloneEnemyProjectile));
        PowerUps.AddRange(state.PowerUps.Select(ClonePowerUp));
        Treasure.AddRange(state.Treasure);
        ArmorDrops.AddRange(state.ArmorDrops);
        Encounters.AddRange(state.Encounters);
        BiomeFeatures.AddRange(state.BiomeFeatures);
        BiomeTime = state.BiomeTime;
        RunePowerRemaining = state.RunePowerRemaining;
        Hazards.AddRange(state.Hazards);
        Landmarks.AddRange(state.Landmarks);
        Caves.AddRange(state.Caves);
        FlagCaveIndex = state.FlagCaveIndex;
        Shop = state.Shop;
        ShopCaveIndex = state.ShopCaveIndex;
        Castle = state.Castle;
        CastleBossDamage = state.CastleBossDamage;
        CastleCleared = state.CastleCleared;
        CastleGuardDamage = (int[])state.CastleGuardDamage.Clone();
        Breadcrumbs.Clear();
        Breadcrumbs.AddRange(state.Breadcrumbs);
        if (Walls.Count > 0)
        {
            _reachable = new bool[GridSize * GridSize];
            CountUnreached(_navigationBlocked, _reachable, _navigationQueue, CellIndex(BaseX, BaseY / DepthScale));
        }
        if (Castle is null && Caves.Count > 0) PlaceCastle();
        ResetPrincessTrail();
    }

    internal RoundState CaptureRound(bool[] explored) => new()
    {
        Level = Level, RoundDifficulty = RoundDifficulty, Character = Character,
        PlayerX = PlayerX, PlayerY = PlayerY, FlagX = FlagStartX, FlagY = FlagStartY,
        HasFlag = HasFlag, TimesCaught = TimesCaught, BowCooldown = BowCooldown, FacingX = FacingX,
        FacingY = FacingY, WalkPhase = WalkPhase, ShotAge = ShotAge, AimX = AimX, AimY = AimY,
        Drawing = _drawing, MoveBoostTimer = MoveBoostTimer, ShotBoostTimer = ShotBoostTimer,
        FrostBoostTimer = FrostBoostTimer, BurstReady = BurstReady, ShieldCharges = ShieldCharges,
        Rocks = Rocks.ToArray(), Walls = Walls.ToArray(), Enemies = Enemies.Select(CloneEnemy).ToArray(),
        Arrows = Arrows.Select(CloneArrow).ToArray(),
        EnemyProjectiles = EnemyProjectiles.Select(CloneEnemyProjectile).ToArray(),
        PowerUps = PowerUps.Select(ClonePowerUp).ToArray(),
        Treasure = Treasure.ToArray(), Hazards = Hazards.ToArray(), Landmarks = Landmarks.ToArray(),
        ArmorDrops = ArmorDrops.ToArray(),
        Encounters = Encounters.ToArray(),
        BiomeFeatures = BiomeFeatures.ToArray(), BiomeTime = BiomeTime, RunePowerRemaining = RunePowerRemaining,
        Caves = Caves.ToArray(), FlagCaveIndex = FlagCaveIndex, Shop = Shop, ShopCaveIndex = ShopCaveIndex,
        Castle = Castle, CastleBossDamage = CastleBossDamage, CastleCleared = CastleCleared,
        CastleGuardDamage = (int[])CastleGuardDamage.Clone(),
        Breadcrumbs = Breadcrumbs.ToArray(),
        Explored = (bool[])explored.Clone()
    };

    private static EnemyProjectile CloneEnemyProjectile(EnemyProjectile p) => new()
    {
        X = p.X, Y = p.Y, Dx = p.Dx, Dy = p.Dy, Speed = p.Speed, Travelled = p.Travelled,
        BossBlast = p.BossBlast, Web = p.Web, Phase = p.Phase, Shock = p.Shock
    };

    private static Enemy CloneEnemy(Enemy e) => new()
    {
        X = e.X, Y = e.Y, Heading = e.Heading, Timer = e.Timer, Chasing = e.Chasing, Speed = e.Speed,
        Kind = e.Kind, CastleGuard = e.CastleGuard, CastleRoom = e.CastleRoom,
        BossForm = e.BossForm, HealthScale = e.HealthScale, StunTimer = e.StunTimer, ShotCooldown = e.ShotCooldown,
        SpecialCooldown = e.SpecialCooldown, SpecialCharge = e.SpecialCharge,
        SpecialAimX = e.SpecialAimX, SpecialAimY = e.SpecialAimY,
        ArmorHitsRemaining = e.ArmorHitsRemaining, DamageTaken = e.DamageTaken
    };

    private static Arrow CloneArrow(Arrow a) => new()
    {
        X = a.X, Y = a.Y, Dx = a.Dx, Dy = a.Dy, Height = a.Height, Travelled = a.Travelled, Frost = a.Frost, Spell = a.Spell
    };

    private static PowerUp ClonePowerUp(PowerUp p) => new() { X = p.X, Y = p.Y, Kind = p.Kind };

    public double FlagStartX { get; private set; }
    public double FlagStartY { get; private set; }
    public IReadOnlyList<Rock> Rocks { get; }
    public IReadOnlyList<Wall> Walls { get; }
    public IReadOnlyList<Enemy> Enemies { get; }
    public int TimesCaught { get; private set; }
    public double BowCooldown { get; private set; }
    public double FacingX { get; private set; }
    public double FacingY { get; private set; } = 1;
    public double WalkPhase { get; private set; }
    public bool Moving { get; private set; }
    public double ShotAge { get; private set; } = 100;
    public double AimX { get; private set; }
    public double AimY { get; private set; } = 1;
    public List<Arrow> Arrows { get; } = [];
    public List<EnemyProjectile> EnemyProjectiles { get; } = [];
    public List<PowerUp> PowerUps { get; } = [];
    public List<Treasure> Treasure { get; } = [];
    public List<Hazard> Hazards { get; } = [];
    public List<Landmark> Landmarks { get; } = [];
    public List<Cave> Caves { get; } = [];
    public int FlagCaveIndex { get; private set; }
    public bool IsCave { get; }
    public bool IsShop { get; }
    public bool IsCastle { get; }
    public CastleGate? Castle { get; private set; }
    public int CastleBossDamage { get; private set; }
    public bool CastleCleared { get; private set; }
    public int[] CastleGuardDamage { get; private set; } = [];
    public bool PendingCastle { get; private set; }
    private bool _castleArmed;
    internal const double CastleEntryRadius = 85;
    internal const int CastleGuardCount = 4;
    internal const double CastleHalfWidth = 750;
    internal const double CastleHalfHeight = 1500;
    internal const double CastleDoorY = BaseY + CastleHalfHeight - 80;
    internal const double CastleSpawnY = CastleDoorY - 200;
    internal const double CastleBossY = BaseY - 900;
    public ShopHut? Shop { get; private set; }
    // On the surface: which cave holds the shop hut, or -1 when the hut is on the surface (or there is no shop).
    public int ShopCaveIndex { get; private set; } = -1;
    public bool PendingShop { get; private set; }
    private bool _shopArmed;
    internal const int ShopInterval = 5;
    internal const double ShopRoomHalfWidth = 700;
    internal const double ShopRoomHalfHeight = 330;
    internal const double ShopDoorY = BaseY + ShopRoomHalfHeight - 30;
    internal const double ShopHutEntryRadius = 60;
    internal const double ShopkeeperX = BaseX;
    internal const double ShopkeeperY = BaseY - ShopRoomHalfHeight + 190;
    public bool NearShopkeeper => IsShop && Distance(PlayerX, PlayerY, ShopkeeperX, ShopkeeperY) < 260;
    public int? PendingCave { get; private set; }
    public bool ExitRequested { get; private set; }
    public bool FlagPresent => _flagPresent;
    private bool _flagPresent = true;
    private bool _caveArmed;
    private bool _exitArmed;
    public List<Breadcrumb> Breadcrumbs { get; } = [new Breadcrumb(BaseX, BaseY)];
    public bool InHazard => Hazards.Any(h => Distance(h.X, h.Y, PlayerX, PlayerY) < 70) ||
        Puddles.Any(p => Distance(p.X, p.Y, PlayerX, PlayerY) < 55);
    public GameProgress Progress { get; set; }
    public Difficulty RoundDifficulty { get; private set; }
    public double MoveBoostTimer { get; private set; }
    public double ShotBoostTimer { get; private set; }
    public double FrostBoostTimer { get; private set; }
    public bool BurstReady { get; private set; }
    public int ShieldCharges { get; private set; }
    public bool ShieldReady => ShieldCharges > 0;
    public event Action? EnemySpotted;
    public event Action? ShieldTriggered;
    public event Action? ProgressChanged;
    public event Action<double, double, int, bool>? EnemyHit;
    public int Level { get; internal set; }
    public double PlayerBonus => Math.Pow(PlayerBonusPerLevel, Level - 1);
    private double MovementSpeedMultiplier => PlayerBonus *
        (1 + GameProgress.SoftScaled(Progress.MovementLevel, 0.05)) *
        (MoveBoostTimer > 0 ? MoveBoostFactor : 1) * ArmorEffects.Multiplier(Progress.ArmorBonuses.Movement);
    private double FireBonus => (1 + GameProgress.SoftScaled(Progress.FireRateLevel, 0.05)) *
        ArmorEffects.Multiplier(Progress.ArmorBonuses.AttackRate);
    public double DrawTime => AttackWindup * (ShotBoostTimer > 0 ? ShotBoostCooldown : 1) / (PlayerBonus * FireBonus);
    private bool _drawing;

    // Direction is in screen space (projected Y), so it matches where the player aims on screen.
    // The arrow is released after the draw animation finishes.
    public bool Fire(double dirX, double dirY)
    {
        var length = Math.Sqrt(dirX * dirX + dirY * dirY);
        if (HasWon || BowCooldown > 0 || length < 0.0001)
        {
            return false;
        }

        BowCooldown = AttackCooldown * (ShotBoostTimer > 0 ? ShotBoostCooldown : 1) / (PlayerBonus * FireBonus);
        if (Character == CharacterClass.Swordsman) BeginSwordAttack();
        ShotAge = 0;
        AimX = dirX / length;
        AimY = dirY / length;
        _drawing = true;
        return true;
    }

    private void UpdateArrows(double elapsedSeconds)
    {
        if (UseEnemySpatialIndex && Enemies.Count >= 32 && (Arrows.Count > 0 || _drawing))
            RebuildEnemyIndex();
        BowCooldown = Math.Max(0, BowCooldown - elapsedSeconds);
        MoveBoostTimer = Math.Max(0, MoveBoostTimer - elapsedSeconds);
        PlayerSlowTimer = Math.Max(0, PlayerSlowTimer - elapsedSeconds);
        for (var i = Puddles.Count - 1; i >= 0; i--)
        {
            Puddles[i].Remaining -= elapsedSeconds;
            if (Puddles[i].Remaining <= 0) Puddles.RemoveAt(i);
        }
        ShotBoostTimer = Math.Max(0, ShotBoostTimer - elapsedSeconds);
        FrostBoostTimer = Math.Max(0, FrostBoostTimer - elapsedSeconds);
        ShotAge += elapsedSeconds;
        var existingArrowCount = Arrows.Count;
        var releasedElapsed = elapsedSeconds;
        if (_drawing && ShotAge >= DrawTime)
        {
            _drawing = false;
            releasedElapsed = Math.Min(elapsedSeconds, ShotAge - DrawTime);
            var directions = BurstReady ? BurstArrows : 1;
            var burst = BurstReady;
            BurstReady = false;
            if (Character == CharacterClass.Swordsman) SwingSword(burst);
            for (var i = 0; Character != CharacterClass.Swordsman && i < directions; i++)
            {
                var angle = directions == 1 ? 0 : Math.Tau * i / directions;
                var dirX = directions == 1 ? AimX : Math.Cos(Math.Atan2(AimY, AimX) + angle);
                var dirY = directions == 1 ? AimY : Math.Sin(Math.Atan2(AimY, AimX) + angle);
                var reach = Character == CharacterClass.Wizard ? 57 : BowReach;
                var spawnX = PlayerX + BowScale * ((Character == CharacterClass.Wizard ? 14 : BowShoulderX) + reach * dirX);
                var spawnY = PlayerY + BowScale * (BowShoulderY + reach * dirY);
                if (Character == CharacterClass.Wizard &&
                    FindTerrainHit(PlayerX, PlayerY, spawnX - PlayerX, 0) < 1)
                    continue;
                Arrows.Add(new Arrow
                {
                    X = spawnX,
                    Y = spawnY,
                    Dx = dirX,
                    Dy = dirY,
                    Height = PlayerY - spawnY,
                    Frost = FrostBoostTimer > 0,
                    Spell = Character == CharacterClass.Wizard
                });
            }
        }

        var projectileSpeedMultiplier = MovementSpeedMultiplier * (ShotBoostTimer > 0 ? ShotBoostArrowSpeed : 1);
        for (var i = Arrows.Count - 1; i >= 0; i--)
        {
            var arrow = Arrows[i];
            var arrowSpeed = (arrow.Spell ? 650 : ArrowSpeed) * projectileSpeedMultiplier;
            var remaining = arrowSpeed * (i >= existingArrowCount ? releasedElapsed : elapsedSeconds);
            var bounces = !arrow.Spell && Level >= ArrowBounceLevel;
            var hit = false;
            for (var bounce = 0; remaining > 0.000001 && bounce < 16; bounce++)
            {
                var dx = arrow.Dx * remaining;
                var dy = arrow.Dy * remaining;
                var wallTime = double.PositiveInfinity;
                var flipX = false;
                var flipY = false;
                var groundY = (arrow.Y + arrow.Height) / DepthScale;
                var groundDy = dy / DepthScale;
                var firstX = TerrainCoordinate(Math.Min(arrow.X, arrow.X + dx));
                var lastX = TerrainCoordinate(Math.Max(arrow.X, arrow.X + dx));
                var firstY = TerrainCoordinate(Math.Min(groundY, groundY + groundDy));
                var lastY = TerrainCoordinate(Math.Max(groundY, groundY + groundDy));
                for (var cellY = firstY; cellY <= lastY; cellY++)
                {
                    for (var cellX = firstX; cellX <= lastX; cellX++)
                    {
                        if (_wallBuckets[cellY * TerrainGridSize + cellX] is not { } walls) continue;
                        foreach (var index in walls)
                        {
                            var wall = Walls[index];
                            if (SegmentBoxEntry(arrow.X, groundY, dx, groundDy,
                                wall.Left, wall.Top, wall.Right, wall.Bottom,
                                out var time, out var hitX, out var hitY, ignoreTangents: true))
                            {
                                if (time < wallTime - 0.000000001)
                                {
                                    wallTime = time;
                                    flipX = hitX;
                                    flipY = hitY;
                                }
                                else if (Math.Abs(time - wallTime) < 0.000000001)
                                {
                                    flipX |= hitX;
                                    flipY |= hitY;
                                }
                            }
                        }
                    }
                }

                Enemy? target = null;
                var enemyTime = double.PositiveInfinity;
                GatherProjectileCandidates(arrow.X, arrow.Y, dx, dy);
                foreach (var enemyIndex in _projectileCandidates)
                {
                    var enemy = Enemies[enemyIndex];
                    if (IsCastle && enemy.Kind == BatKind.Boss &&
                        (CurrentCastleRoom != 2 || CastleGuardsRemaining > 0))
                        continue;
                    var bossHitbox = enemy.Kind == BatKind.Boss ? 3.5 : 1;
                    if (!enemy.Defeated && SegmentBoxEntry(arrow.X, arrow.Y, dx, dy,
                        enemy.X - EnemyHitHalfWidth * bossHitbox,
                        enemy.Y - EnemyHitHeight * bossHitbox,
                        enemy.X + EnemyHitHalfWidth * bossHitbox, enemy.Y + EnemyHitFootDepth * bossHitbox,
                        out var time, out _, out _) && time < enemyTime)
                    {
                        target = enemy;
                        enemyTime = time;
                    }
                }

                var fraction = Math.Min(1, Math.Min(wallTime, enemyTime));
                arrow.X += dx * fraction;
                arrow.Y += dy * fraction;
                arrow.Travelled += remaining * fraction;
                remaining *= 1 - fraction;
                if ((!bounces && arrow.Travelled > (arrow.Spell ? 1300 : ArrowRange)) ||
                    arrow.X < 0 || arrow.X > FieldSize || arrow.Y < 0 || arrow.Y > ProjectedHeight)
                {
                    hit = true;
                    break;
                }

                if (target is not null && enemyTime < wallTime)
                {
                    DamageEnemy(target, (arrow.Spell ? 2L : 1L) + Progress.DamageLevel, arrow.Frost);
                    if (arrow.Spell) SplashSpell(target, arrow.Frost);
                    hit = true;
                    break;
                }

                if (wallTime <= 1)
                {
                    if (!bounces || (!flipX && !flipY))
                    {
                        hit = true;
                        break;
                    }
                    if (flipX) arrow.Dx = -arrow.Dx;
                    if (flipY) arrow.Dy = -arrow.Dy;
                }
                else
                {
                    break;
                }
            }

            if (hit)
            {
                Arrows.RemoveAt(i);
            }
        }
    }
    public double PlayerX { get; private set; } = BaseX;
    public double PlayerY { get; private set; } = BaseY;
    public bool HasFlag { get; private set; }
    public bool HasWon { get; private set; }
    public double FlagX => HasFlag ? PrincessX : FlagStartX;
    public double FlagY => HasFlag ? PrincessY : FlagStartY;
    private readonly Queue<Breadcrumb> _princessTrail = new();
    private double _princessTrailLength;
    private bool _princessFollowing;
    public double PrincessX { get; private set; }
    public double PrincessY { get; private set; }
    public double PrincessFacingX { get; private set; }
    public double PrincessFacingY { get; private set; } = 1;
    public double PrincessWalkPhase { get; private set; }

    private void ResetPrincessTrail()
    {
        _princessTrail.Clear();
        _princessTrailLength = 0;
        _princessFollowing = false;
        PrincessX = PlayerX;
        PrincessY = PlayerY;
    }

    private void TrackPrincess(double startX, double startY, double endX, double endY)
    {
        if (!HasFlag) return;
        if (!_princessFollowing)
        {
            PrincessX = startX;
            PrincessY = startY;
            _princessFollowing = true;
        }
        var distance = Math.Sqrt((endX - startX) * (endX - startX) + (endY - startY) * (endY - startY));
        if (distance <= 0) return;
        _princessTrail.Enqueue(new Breadcrumb(endX, endY));
        _princessTrailLength += distance;
        while (_princessTrailLength > 60.000001 && _princessTrail.TryPeek(out var next))
        {
            var dx = next.X - PrincessX;
            var dy = next.Y - PrincessY;
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.000001)
            {
                _princessTrail.Dequeue();
                continue;
            }
            var step = Math.Min(length, _princessTrailLength - 60);
            PrincessFacingX = dx / length;
            PrincessFacingY = dy / length;
            PrincessX += PrincessFacingX * step;
            PrincessY += PrincessFacingY * step;
            PrincessWalkPhase += step * 0.06;
            _princessTrailLength -= step;
            if (step >= length) _princessTrail.Dequeue();
        }
    }

    public (double X, double Y)? DirectionToFlag
    {
        get
        {
            if (HasFlag || !_flagPresent)
            {
                return null;
            }

            return DirectionTo(FlagX, FlagY);
        }
    }

    public (double X, double Y)? DirectionToBase =>
        !IsCastle && !HasWon && LivingBoss is null && (HasFlag || (IsCave && !_flagPresent)) ? DirectionTo(BaseX, BaseY) : null;

    public Enemy? LivingBoss => IsCastle || Level % 5 == 0 ? Enemies.FirstOrDefault(e => e.Kind == BatKind.Boss && !e.Defeated) : null;

    // The hut itself when it is in this world, otherwise the cave that holds it.
    public (double X, double Y)? ShopTarget =>
        HasWon || IsShop ? null :
        Shop is { } hut ? (hut.X, hut.Y) :
        !IsCave && ShopCaveIndex >= 0 && ShopCaveIndex < Caves.Count ? (Caves[ShopCaveIndex].X, Caves[ShopCaveIndex].Y) : null;

    internal (double X, double Y)? ShopGuideTarget(GameWorld surface)
    {
        if (IsShop || surface.ShopTarget is null) return null;
        if (IsCastle)
        {
            var room = CurrentCastleRoom;
            return room == 0
                ? (BaseX, CastleDoorY + 40)
                : (CastlePartitionDoorX(room - 1), CastlePartitionY(room - 1) + 100);
        }
        if (IsCave && Shop is null) return (BaseX, BaseY);
        return ShopTarget;
    }

    internal (double X, double Y)? ShopGuideDirection(GameWorld surface)
    {
        if (ShopGuideTarget(surface) is not { } target ||
            Math.Abs(target.X - PlayerX) + Math.Abs(target.Y - PlayerY) < 1)
            return null;
        return DirectionTo(target.X, target.Y);
    }

    public (double X, double Y)? DirectionToBoss =>
        !IsCastle && HasFlag && LivingBoss is { } boss ? DirectionTo(boss.X, boss.Y) : null;

    public void Move(double horizontal, double vertical, double elapsedSeconds)
    {
        if (Character == CharacterClass.Archer && DefenseRemaining > 0 && horizontal == 0 && vertical == 0)
        {
            horizontal = FacingX;
            vertical = FacingY;
        }
        var onIce = ApplyIceMovement(ref horizontal, ref vertical, elapsedSeconds);
        var length = Math.Sqrt(horizontal * horizontal + vertical * vertical);
        if (HasWon || length < 0.001 || elapsedSeconds <= 0)
        {
            Moving = false;
            return;
        }

        var oldX = PlayerX;
        var oldY = PlayerY;
        var hadFlag = HasFlag;
        FacingX = horizontal / length;
        FacingY = vertical / length;
        var distance = Speed * CharacterMoveFactor * MovementSpeedMultiplier *
            (InHazard ? 0.6 : 1) * (PlayerSlowTimer > 0 ? 0.5 : 1) * (Cursed ? 0.75 : 1) *
            (Character == CharacterClass.Archer && DefenseRemaining > 0 ? 2.4 : 1) *
            BiomeSpeedAt(PlayerX, PlayerY) * (onIce ? Math.Min(1, length) : 1) *
            elapsedSeconds / length;
        var targetX = Math.Clamp(PlayerX + horizontal * distance, PlayerMargin, FieldSize - PlayerMargin);
        var targetY = Math.Clamp(PlayerY + vertical * distance * DepthScale, PlayerMargin, ProjectedHeight - PlayerMargin);
        if (IsCastle && CastleGuardsRemaining > 0 && PlayerY >= CastlePartitionY(1))
            targetY = Math.Max(targetY, CastlePartitionY(1) + 18 + PlayerCollisionRadius * DepthScale);
        PlayerX = MoveAxis(PlayerX, targetX, PlayerY / DepthScale, horizontalAxis: true);
        ProcessSegment(oldX, oldY, PlayerX, oldY);
        CollectTreasure(oldX, oldY, PlayerX, PlayerY);
        CollectArmor(oldX, oldY, PlayerX, PlayerY);
        if (!HasWon)
        {
            var verticalStartY = PlayerY;
            PlayerY = MoveAxis(PlayerY / DepthScale, targetY / DepthScale, PlayerX, horizontalAxis: false) * DepthScale;
            ProcessSegment(PlayerX, verticalStartY, PlayerX, PlayerY);
            CollectTreasure(PlayerX, verticalStartY, PlayerX, PlayerY);
            CollectArmor(PlayerX, verticalStartY, PlayerX, PlayerY);
        }

        var moved = Distance(oldX, oldY, PlayerX, PlayerY);
        if (!hadFlag && moved > 0 && (HasFlag || Breadcrumbs.Count == 0 ||
            Distance(Breadcrumbs[^1].X, Breadcrumbs[^1].Y, PlayerX, PlayerY) >= 80))
            Breadcrumbs.Add(new Breadcrumb(PlayerX, PlayerY));
        Moving = moved > 0.01;
        WalkPhase += moved * 0.06;
        CollectPowerUps();
        UpdateCaveTransitions();
        CheckEnemyContacts();
    }

    private void UpdateCaveTransitions()
    {
        if (HasWon)
        {
            return;
        }

        if (IsShop)
        {
            PlayerX = Math.Clamp(PlayerX, BaseX - ShopRoomHalfWidth + 60, BaseX + ShopRoomHalfWidth - 60);
            PlayerY = Math.Clamp(PlayerY, BaseY - ShopRoomHalfHeight + 150, ShopDoorY + 50);
            if (PlayerY < ShopDoorY - 60) _exitArmed = true;
            else if (_exitArmed && PlayerY > ShopDoorY) ExitRequested = true;
            return;
        }

        if (IsCastle)
        {
            PlayerX = Math.Clamp(PlayerX, BaseX - CastleHalfWidth + 50, BaseX + CastleHalfWidth - 50);
            PlayerY = Math.Clamp(PlayerY, BaseY - CastleHalfHeight + 130, CastleDoorY + 45);
            if (PlayerY < CastleDoorY - 60) _exitArmed = true;
            else if (_exitArmed && PlayerY > CastleDoorY && Math.Abs(PlayerX - BaseX) < 100) ExitRequested = true;
            return;
        }

        if (Shop is { } hut)
        {
            var d = Distance(hut.X, hut.Y, PlayerX, PlayerY);
            if (d > ShopHutEntryRadius + 200) _shopArmed = true;
            else if (_shopArmed && d < ShopHutEntryRadius) PendingShop = true;
        }

        if (IsCave)
        {
            _exitArmed |= Distance(PlayerX, PlayerY, BaseX, BaseY) > BaseRadius + 200;
            return;
        }

        if (Castle is { } castle)
        {
            var distance = Distance(castle.X, castle.Y, PlayerX, PlayerY);
            if (distance > CastleEntryRadius + 200) _castleArmed = true;
            else if (_castleArmed && distance < CastleEntryRadius) PendingCastle = true;
        }

        if (Caves.Count == 0 || (HasFlag && ShopCaveIndex < 0))
        {
            return;
        }

        var nearest = -1;
        var nearestDistance = double.MaxValue;
        for (var i = 0; i < Caves.Count; i++)
        {
            if (HasFlag && i != ShopCaveIndex) continue;
            var distance = Distance(Caves[i].X, Caves[i].Y, PlayerX, PlayerY);
            if (distance < nearestDistance)
            {
                (nearest, nearestDistance) = (i, distance);
            }
        }

        if (nearestDistance > CaveEntryRadius + 200)
        {
            _caveArmed = true;
        }
        else if (_caveArmed && nearestDistance < CaveEntryRadius)
        {
            PendingCave = nearest;
        }
    }

    internal void ClearPendingCave()
    {
        PendingCave = null;
        _caveArmed = false;
    }

    internal void ClearPendingShop()
    {
        PendingShop = false;
        _shopArmed = false;
    }

    internal void EnterCastleFrom(GameWorld surface)
    {
        TakePlayerState(surface);
        HasFlag = surface.HasFlag;
        PlayerX = BaseX;
        PlayerY = CastleSpawnY;
        ResetPrincessTrail();
        _exitArmed = false;
        ExitRequested = false;
        EnemyProjectiles.Clear();
        Puddles.Clear();
        for (var i = 0; i < Enemies.Count; i++) ResetCastleEnemy(Enemies[i], i);
    }

    internal void RecordCastleBoss(GameWorld castle)
    {
        var boss = castle.Enemies[0];
        CastleBossDamage = boss.DamageTaken;
        CastleCleared = boss.Defeated;
        CastleGuardDamage = castle.Enemies.Where(e => e.CastleGuard).Select(e => e.DamageTaken).ToArray();
    }

    internal void ReturnFromCastle(GameWorld castle)
    {
        TakePlayerState(castle);
        HasFlag = castle.HasFlag;
        RecordCastleBoss(castle);
        if (Castle is { } gate)
        {
            PlayerX = gate.X;
            PlayerY = gate.Y;
        }
        PendingCastle = false;
        _castleArmed = false;
        ResetPrincessTrail();
    }

    internal void CopyCastlePlayerToRound(RoundState state)
    {
        state.HasFlag = HasFlag;
        state.TimesCaught = TimesCaught;
        state.FacingX = FacingX;
        state.FacingY = FacingY;
        state.MoveBoostTimer = MoveBoostTimer;
        state.ShotBoostTimer = ShotBoostTimer;
        state.FrostBoostTimer = FrostBoostTimer;
        state.BurstReady = BurstReady;
        state.ShieldCharges = ShieldCharges;
        state.Drawing = false;
        state.ShotAge = 100;
        state.BowCooldown = 0;
    }

    internal void ReturnFromShop(GameWorld shop)
    {
        TakePlayerState(shop);
        if (Shop is { } hut)
        {
            PlayerX = hut.X;
            PlayerY = hut.Y + 120;
        }

        ClearPendingShop();
    }

    internal void ClearExitRequest() => ExitRequested = false;

    // Boosts and shields travel with the player between the surface and caves.
    internal void TakePlayerState(GameWorld from)
    {
        HasFlag = from.HasFlag;
        MoveBoostTimer = from.MoveBoostTimer;
        ShotBoostTimer = from.ShotBoostTimer;
        FrostBoostTimer = from.FrostBoostTimer;
        BurstReady = from.BurstReady;
        ShieldCharges = from.ShieldCharges;
        TimesCaught = from.TimesCaught;
        FacingX = from.FacingX;
        FacingY = from.FacingY;
        _drawing = false;
        ShotAge = 100;
        Arrows.Clear();
        _skillAge = double.PositiveInfinity;
        ResetPrincessTrail();
    }

    internal void ReturnFromCave(GameWorld cave, int caveIndex)
    {
        TakePlayerState(cave);
        var entrance = Caves[caveIndex];
        PlayerX = entrance.X;
        PlayerY = entrance.Y;
        PendingCave = null;
        _caveArmed = false;
        if (cave.HasFlag)
        {
            HasFlag = true;
            cave.DropFlag();
        }
        ResetPrincessTrail();
    }

    private void DropFlag()
    {
        HasFlag = false;
        ResetPrincessTrail();
        _flagPresent = true;
        (FlagStartX, FlagStartY) = FindOpenPosition(
            FlagEdgeMargin, PlayerCollisionRadius + PointClearance, FlagMinBaseDistance, 0);
    }

    private void CollectPowerUps()
    {
        for (var i = PowerUps.Count - 1; i >= 0; i--)
        {
            var powerUp = PowerUps[i];
            if (Distance(powerUp.X, powerUp.Y, PlayerX, PlayerY) >= PowerUpPickupDistance)
            {
                continue;
            }

            switch (powerUp.Kind)
            {
                case PowerUpKind.MoveSpeed:
                    MoveBoostTimer = BoostDuration;
                    break;
                case PowerUpKind.ShotSpeed:
                    ShotBoostTimer = BoostDuration;
                    break;
                case PowerUpKind.Burst:
                    BurstReady = true;
                    break;
                case PowerUpKind.Shield:
                    ShieldCharges = 1 + Progress.ShieldLevel;
                    break;
                case PowerUpKind.Frost:
                    FrostBoostTimer = BoostDuration;
                    break;
                default:
                    throw new InvalidOperationException($"Unknown power-up kind: {powerUp.Kind}.");
            }

            PowerUps.RemoveAt(i);
        }
    }

    private void CreateTreasure(Random random)
    {
        for (var i = 0; i < CoinsPerRound; i++)
        {
            var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + 34, 400, 0);
            Treasure.Add(new Treasure(x, y, false));
        }

        var deadEnds = new List<int>();
        for (var y = 1; y < GridSize - 1; y++)
        {
            for (var x = 1; x < GridSize - 1; x++)
            {
                var cell = y * GridSize + x;
                if (_navigationBlocked[cell] || (_reachable is not null && !_reachable[cell]))
                {
                    continue;
                }

                var exits = (_navigationBlocked[cell - 1] ? 0 : 1) + (_navigationBlocked[cell + 1] ? 0 : 1) +
                    (_navigationBlocked[cell - GridSize] ? 0 : 1) + (_navigationBlocked[cell + GridSize] ? 0 : 1);
                var px = (x + 0.5) * GridCell;
                var py = (y + 0.5) * GridCell;
                if (exits <= 1 && Distance(px, py * DepthScale, BaseX, BaseY) >= 400 &&
                    Rocks.All(rock => Distance(rock.X, rock.Y, px, py * DepthScale) >= rock.Radius + PlayerCollisionRadius + 34) &&
                    Walls.All(wall => PointWallDistance(wall, px, py) >= PlayerCollisionRadius + 34))
                {
                    deadEnds.Add(cell);
                }
            }
        }

        for (var i = 0; i < ChestsPerRound; i++)
        {
            if (deadEnds.Count > 0)
            {
                var index = random.Next(deadEnds.Count);
                var cell = deadEnds[index];
                deadEnds.RemoveAt(index);
                Treasure.Add(new Treasure((cell % GridSize + 0.5) * GridCell,
                    (cell / GridSize + 0.5) * GridCell * DepthScale, true));
            }
            else
            {
                var (x, y) = FindOpenPosition(250, PlayerCollisionRadius + 34, 400, 0);
                Treasure.Add(new Treasure(x, y, true));
            }
        }
    }

    private void CollectTreasure(double startX, double startY, double endX, double endY)
    {
        const double radius = PlayerCollisionRadius + 18;
        for (var i = Treasure.Count - 1; i >= 0; i--)
        {
            var treasure = Treasure[i];
            if (!SegmentEntry(startX, startY, endX, endY, treasure.X, treasure.Y,
                radius, radius * DepthScale).HasValue)
            {
                continue;
            }

            Treasure.RemoveAt(i);
            AwardGold(treasure.Value);
        }
    }

    private void AwardGold(int amount)
    {
        Progress.AddGold(amount);
        ProgressChanged?.Invoke();
    }

    public void UpdateEnemies(double elapsedSeconds, double viewportWidth = 1200, double viewportHeight = 700)
    {
        if (HasWon || elapsedSeconds <= 0)
        {
            return;
        }

        var projectileStart = ProfileUpdates ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        UpdateDefense(elapsedSeconds);
        UpdateArrows(elapsedSeconds);
        if (ProfileUpdates)
            ProjectileUpdateMilliseconds += System.Diagnostics.Stopwatch.GetElapsedTime(projectileStart).TotalMilliseconds;
        UpdateSkill(elapsedSeconds);
        UpdateEncounters(elapsedSeconds);
        UpdateBiomes(elapsedSeconds);
        CollectArmor(PlayerX, PlayerY, PlayerX, PlayerY);
        if (UpdateEnemyProjectiles(elapsedSeconds))
        {
            return;
        }

        _navigationRefresh -= elapsedSeconds;
        if (Enemies.Any(e => !e.Defeated && e.Chasing && e.StunTimer <= 0))
        {
            RefreshNavigation();
        }
        var camera = CameraOrigin(viewportWidth, viewportHeight);
        foreach (var enemy in Enemies)
        {
            if (enemy.Defeated)
            {
                continue;
            }
            if (IsCastle && (enemy.CastleGuard ? CurrentCastleRoom != enemy.CastleRoom :
                CurrentCastleRoom != 2 || CastleGuardsRemaining > 0))
            {
                enemy.Chasing = false;
                continue;
            }
            if (enemy.StunTimer > 0)
            {
                enemy.StunTimer = Math.Max(0, enemy.StunTimer - elapsedSeconds);
                if (enemy.StunTimer == 0)
                {
                    enemy.ArmorHitsRemaining = 2;
                }
                continue;
            }

            var step = enemy.SpecialCharge > 0 ? 0 :
                enemy.Speed * BiomeSpeedAt(enemy.X, enemy.Y) * elapsedSeconds;
            if (!enemy.Chasing &&
                enemy.X >= camera.X && enemy.X <= camera.X + viewportWidth &&
                enemy.Y >= camera.Y && enemy.Y <= camera.Y + viewportHeight)
            {
                enemy.Chasing = true;
                enemy.Timer = 0;
                EnemySpotted?.Invoke();
                RefreshNavigation();
            }

            enemy.Timer -= elapsedSeconds;
            if (enemy.Timer <= 0)
            {
                if (enemy.Chasing && !enemy.PassesThroughTerrain)
                {
                    AimAlongNavigation(enemy);
                }
                else
                {
                    PickHeading(enemy, blocked: false);
                }
            }

            var oldX = enemy.X;
            var oldY = enemy.Y;
            var targetX = Math.Clamp(oldX + Math.Cos(enemy.Heading) * step, PlayerMargin, FieldSize - PlayerMargin);
            var targetY = Math.Clamp(oldY + Math.Sin(enemy.Heading) * step * DepthScale,
                PlayerMargin, ProjectedHeight - PlayerMargin);
            if (enemy.PassesThroughTerrain)
            {
                enemy.X = targetX;
                enemy.Y = targetY;
            }
            else
            {
                enemy.X = MoveAxis(oldX, targetX, oldY / DepthScale, horizontalAxis: true);
                enemy.Y = MoveAxis(oldY / DepthScale, targetY / DepthScale, enemy.X, horizontalAxis: false) * DepthScale;
            }
            if (IsCastle)
            {
                enemy.X = Math.Clamp(enemy.X, BaseX - CastleHalfWidth + 100, BaseX + CastleHalfWidth - 100);
                var room = enemy.CastleGuard ? enemy.CastleRoom : 2;
                var minimumY = room == 2 ? BaseY - CastleHalfHeight + 160 : CastlePartitionY(room) + 60;
                var maximumY = room == 0 ? CastleDoorY - 100 : CastlePartitionY(room - 1) - 60;
                enemy.Y = Math.Clamp(enemy.Y, minimumY, maximumY);
            }
            if (!enemy.PassesThroughTerrain && Distance(oldX, oldY, enemy.X, enemy.Y) < step * 0.3)
            {
                PickHeading(enemy, blocked: true);
            }

            if (enemy.Form == BatKind.Slime && enemy.Chasing)
            {
                enemy.PuddleTimer -= elapsedSeconds;
                if (enemy.PuddleTimer <= 0)
                {
                    enemy.PuddleTimer = enemy.Kind == BatKind.Boss ? 0.35 : 0.9;
                    AddPuddle(enemy.X, enemy.Y);
                }
            }

            if (enemy.HasStomp && enemy.Chasing)
            {
                var chargeTime = enemy.ChargeTime;
                if (enemy.SpecialCharge > 0)
                {
                    enemy.SpecialCharge = Math.Max(0, enemy.SpecialCharge - elapsedSeconds);
                    if (enemy.SpecialCharge == 0)
                    {
                        FireBossBlast(enemy);
                        enemy.SpecialCooldown = enemy.SpecialInterval / (1 + (enemy.Phase - 1) * 0.2);
                    }
                    continue;
                }
                enemy.SpecialCooldown = Math.Max(0, enemy.SpecialCooldown - elapsedSeconds);
                if (enemy.SpecialCooldown == 0 && Distance(enemy.X, enemy.Y, PlayerX, PlayerY) <= EnemyProjectileRange)
                {
                    enemy.SpecialCharge = chargeTime;
                    enemy.SpecialAimX = PlayerX;
                    enemy.SpecialAimY = PlayerY;
                    BossWarning?.Invoke();
                    continue;
                }
            }

            enemy.ShotCooldown = Math.Max(0, enemy.ShotCooldown - elapsedSeconds);
            if (enemy.Chasing && enemy.ShotCooldown <= 0 && enemy.Form != BatKind.Golem)
            {
                enemy.ShotCooldown = RangedAttackInterval(enemy.Kind);
                if (HasClearShot(enemy))
                {
                    FireEnemyProjectile(enemy);
                }
            }
        }

        CheckEnemyContacts();
    }

    internal double RangedAttackInterval(BatKind kind)
    {
        var difficultyFactor = RoundDifficulty switch
        {
            Difficulty.Easy => 1.25,
            Difficulty.Hard => 0.8,
            _ => 1
        };
        var kindFactor = kind switch
        {
            BatKind.Boss => 0.8,
            BatKind.Elite => 0.9,
            BatKind.Scout => 0.95,
            _ => 1
        };
        return Math.Max(0.8, 3.2 - (Level - 1) * 0.08) * difficultyFactor * kindFactor;
    }

    internal double RangedProjectileSpeed(BatKind kind)
    {
        var difficultyFactor = RoundDifficulty switch
        {
            Difficulty.Easy => 0.85,
            Difficulty.Hard => 1.15,
            _ => 1
        };
        var kindFactor = kind == BatKind.Boss ? 1.2 : kind == BatKind.Elite ? 1.1 : 1;
        return (250 + Math.Min(Level - 1, 30) * 9) * difficultyFactor * kindFactor;
    }

    private bool HasClearShot(Enemy enemy)
    {
        var startY = enemy.Y;
        var targetY = PlayerY;
        var dx = PlayerX - enemy.X;
        var dy = targetY - startY;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        return distance > PlayerProjectileHitRadius && distance <= EnemyProjectileRange &&
            (enemy.Form == BatKind.Wraith || FindTerrainHit(enemy.X, startY, dx, dy) >= 1);
    }

    private void FireEnemyProjectile(Enemy enemy)
    {
        var startY = enemy.Y;
        var targetY = PlayerY;
        var dx = PlayerX - enemy.X;
        var dy = targetY - startY;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length <= PlayerProjectileHitRadius)
        {
            return;
        }

        var direction = Math.Atan2(dy, dx);
        var count = enemy.Kind == BatKind.Boss ? 3 + (enemy.Phase - 1) * 2 : 1;
        if (EnemyProjectiles.Count + count > MaxEnemyProjectiles)
        {
            return;
        }
        for (var i = 0; i < count; i++)
        {
            var offset = count == 1 ? 0 : (i - (count - 1) / 2.0) * 0.22;
            EnemyProjectiles.Add(new EnemyProjectile
            {
                X = enemy.X,
                Y = startY,
                Dx = Math.Cos(direction + offset),
                Dy = Math.Sin(direction + offset),
                Speed = RangedProjectileSpeed(enemy.Kind),
                Web = enemy.Form == BatKind.Spider,
                Phase = enemy.Form == BatKind.Wraith
            });
        }
    }

    private void FireBossBlast(Enemy boss)
    {
        var form = boss.Form;
        if (form == BatKind.Slime)
        {
            // Splatter: a ring of puddles around the boss and a cluster around the player.
            for (var i = 0; i < 12; i++)
            {
                var a = Math.Tau * i / 12;
                AddPuddle(boss.X + Math.Cos(a) * 320, boss.Y + Math.Sin(a) * 320 * DepthScale);
            }
            for (var i = 0; i < 6; i++)
            {
                var a = Math.Tau * i / 6 + 0.4;
                AddPuddle(boss.SpecialAimX + Math.Cos(a) * 140, boss.SpecialAimY + Math.Sin(a) * 140 * DepthScale);
            }
            return;
        }

        var fan = form == BatKind.Spider;
        var count = form switch
        {
            BatKind.Golem when boss.Kind == BatKind.Boss => GolemShockCount + 8,
            BatKind.Golem => GolemShockCount,
            BatKind.Spider => 9,
            BatKind.Wraith => 14,
            _ => BossBlastCount
        };
        if (EnemyProjectiles.Count + count > MaxEnemyProjectiles)
        {
            return;
        }

        var aim = Math.Atan2(boss.SpecialAimY - boss.Y, boss.SpecialAimX - boss.X);
        for (var i = 0; i < count; i++)
        {
            // Later phases rotate the ring but leave a readable escape lane toward the marked target.
            if (!fan && boss.Phase >= 2 && i == 0) continue;
            var angle = fan ? aim + (i - (count - 1) / 2.0) * (boss.Phase == 3 ? 0.22 : 0.16)
                : aim + Math.Tau * i / count + (boss.Phase == 3 ? Math.PI / count : 0);
            EnemyProjectiles.Add(new EnemyProjectile
            {
                X = boss.X,
                Y = boss.Y,
                Dx = Math.Cos(angle),
                Dy = Math.Sin(angle),
                Speed = RangedProjectileSpeed(form is BatKind.Boss ? BatKind.Boss : BatKind.Normal),
                BossBlast = form == BatKind.Boss,
                Shock = form == BatKind.Golem,
                Web = fan,
                Phase = form == BatKind.Wraith
            });
        }
    }

    private void AddPuddle(double x, double y)
    {
        if (Puddles.Count >= MaxPuddles) Puddles.RemoveAt(0);
        Puddles.Add(new Puddle { X = Math.Clamp(x, PlayerMargin, FieldSize - PlayerMargin),
            Y = Math.Clamp(y, PlayerMargin, ProjectedHeight - PlayerMargin) });
    }

    private bool UpdateEnemyProjectiles(double elapsedSeconds)
    {
        for (var i = EnemyProjectiles.Count - 1; i >= 0; i--)
        {
            var projectile = EnemyProjectiles[i];
            var distance = Math.Min(projectile.Speed * elapsedSeconds, EnemyProjectileRange - projectile.Travelled);
            var dx = projectile.Dx * distance;
            var dy = projectile.Dy * distance;
            var terrainTime = projectile.BossBlast || projectile.Phase ? double.PositiveInfinity :
                FindTerrainHit(projectile.X, projectile.Y, dx, dy);
            if (SegmentCircleEntry(projectile.X, projectile.Y / DepthScale, dx, dy / DepthScale,
                PlayerX, PlayerY / DepthScale,
                PlayerProjectileHitRadius, out var playerTime) && playerTime <= terrainTime)
            {
                EnemyProjectiles.RemoveAt(i);
                if (DefenseBlocks(projectile.X, projectile.Y)) continue;
                if (projectile.Web)
                {
                    PlayerSlowTimer = WebSlowDuration;
                    continue;
                }
                HandlePlayerHit();
                return true;
            }

            if (terrainTime <= 1)
            {
                EnemyProjectiles.RemoveAt(i);
                continue;
            }

            projectile.X += dx;
            projectile.Y += dy;
            projectile.Travelled += distance;
            if (projectile.Travelled >= EnemyProjectileRange || projectile.X < 0 ||
                projectile.X > FieldSize || projectile.Y < 0 || projectile.Y > ProjectedHeight)
            {
                EnemyProjectiles.RemoveAt(i);
            }
        }

        return false;
    }

    private double FindTerrainHit(double x, double y, double dx, double dy)
    {
        var groundY = y / DepthScale;
        var groundDy = dy / DepthScale;
        var firstX = TerrainCoordinate(Math.Min(x, x + dx) - EnemyProjectileRadius);
        var lastX = TerrainCoordinate(Math.Max(x, x + dx) + EnemyProjectileRadius);
        var firstY = TerrainCoordinate(Math.Min(groundY, groundY + groundDy) - EnemyProjectileRadius);
        var lastY = TerrainCoordinate(Math.Max(groundY, groundY + groundDy) + EnemyProjectileRadius);
        var earliest = double.PositiveInfinity;
        for (var cellY = firstY; cellY <= lastY; cellY++)
        {
            for (var cellX = firstX; cellX <= lastX; cellX++)
            {
                var cell = cellY * TerrainGridSize + cellX;
                if (_rockBuckets[cell] is { } rocks)
                {
                    foreach (var index in rocks)
                    {
                        var rock = Rocks[index];
                        if (SegmentCircleEntry(x, groundY, dx, groundDy, rock.X, rock.Y / DepthScale,
                            rock.Radius + EnemyProjectileRadius, out var time))
                            earliest = Math.Min(earliest, time);
                    }
                }
                if (_wallBuckets[cell] is { } walls)
                {
                    foreach (var index in walls)
                    {
                        var wall = Walls[index];
                        if (SegmentBoxEntry(x, groundY, dx, groundDy,
                            wall.Left - EnemyProjectileRadius, wall.Top - EnemyProjectileRadius,
                            wall.Right + EnemyProjectileRadius, wall.Bottom + EnemyProjectileRadius,
                            out var time, out _, out _))
                            earliest = Math.Min(earliest, time);
                    }
                }
            }
        }

        return earliest;
    }

    private static bool SegmentCircleEntry(double x, double y, double dx, double dy,
        double centerX, double centerY, double radius, out double time)
    {
        var offsetX = x - centerX;
        var offsetY = y - centerY;
        var c = offsetX * offsetX + offsetY * offsetY - radius * radius;
        if (c <= 0)
        {
            time = 0;
            return true;
        }

        var a = dx * dx + dy * dy;
        if (a == 0)
        {
            time = 0;
            return false;
        }

        var b = 2 * (offsetX * dx + offsetY * dy);
        var discriminant = b * b - 4 * a * c;
        if (discriminant < 0)
        {
            time = 0;
            return false;
        }

        time = (-b - Math.Sqrt(discriminant)) / (2 * a);
        return time is >= 0 and <= 1;
    }

    private void PickHeading(Enemy enemy, bool blocked)
    {
        if (enemy.Chasing)
        {
            var toPlayer = Math.Atan2((PlayerY - enemy.Y) / DepthScale, PlayerX - enemy.X);
            if (blocked)
            {
                // Sidestep around an obstacle, then resume the chase.
                enemy.Heading = toPlayer + (_random.Next(2) == 0 ? 1 : -1) * (Math.PI / 2 + _random.NextDouble() * 0.6);
                enemy.Timer = 0.4 + _random.NextDouble() * 0.4;
            }
            else
            {
                enemy.Heading = toPlayer;
                enemy.Timer = 0.15;
            }
        }
        else
        {
            enemy.Heading = _random.NextDouble() * 2 * Math.PI;
            enemy.Timer = 0.6 + _random.NextDouble() * 1.5;
        }
    }

    private void CheckEnemyContacts()
    {
        if (HasWon)
        {
            return;
        }

        foreach (var enemy in Enemies)
        {
            if (enemy.Defeated || enemy.StunTimer > 0 ||
                DefenseBlocks(enemy.X, enemy.Y) ||
                Distance(enemy.X, enemy.Y, PlayerX, PlayerY) >=
                    EnemyTouchDistance * (enemy.Kind == BatKind.Boss ? 2 : 1))
            {
                continue;
            }

            HandlePlayerHit(enemy);
            break;
        }
    }

    private void HandlePlayerHit(Enemy? attacker = null)
    {
        if (attacker is not null && DefenseBlocks(attacker.X, attacker.Y)) return;
        if (attacker is null && Character != CharacterClass.Swordsman && DefenseRemaining > 0) return;
        if (ShieldReady)
        {
            ShieldCharges--;
            RepelEnemies();
            RepelEnemyProjectiles();
            ShieldTriggered?.Invoke();
            return;
        }

        TimesCaught++;
        DefenseRemaining = 0;
        RunePowerRemaining = 0;
        _iceHorizontal = _iceVertical = 0;
        ResetEncountersOnHit();
        _skillAge = double.PositiveInfinity;
        MoveBoostTimer = 0;
        ShotBoostTimer = 0;
        FrostBoostTimer = 0;
        BurstReady = false;
        PlayerX = BaseX;
        PlayerY = IsCastle ? CastleSpawnY : BaseY;
        _exitArmed = false;
        Breadcrumbs.Clear();
        Breadcrumbs.Add(new Breadcrumb(BaseX, BaseY));
        _drawing = false;
        ShotAge = 100;
        EnemyProjectiles.Clear();
        for (var i = 0; i < Enemies.Count; i++)
        {
            var other = Enemies[i];
            other.Chasing = false;
            other.Timer = 0;
            if (IsCastle)
            {
                ResetCastleEnemy(other, i);
            }
            if (other.HasStomp)
            {
                other.SpecialCharge = 0;
                other.SpecialCooldown = other.Kind == BatKind.Golem ? GolemSpecialInterval : BossSpecialInterval;
            }
        }
        Puddles.Clear();
        PlayerSlowTimer = 0;

        if (attacker is not null && !IsCastle)
        {
            (attacker.X, attacker.Y) = FindOpenPosition(200, PlayerCollisionRadius + 4, EnemyMinBaseDistance, 0);
        }
        if (HasFlag)
        {
            HasFlag = false;
            if (IsCave)
            {
                DropFlag();
            }
            else if (!IsCastle && Caves.Count == 0)
            {
                (FlagStartX, FlagStartY) = FindOpenPosition(
                    FlagEdgeMargin, PlayerCollisionRadius + PointClearance, FlagMinBaseDistance, 0);
            }
        }
        ResetPrincessTrail();
    }

    private void RepelEnemyProjectiles()
    {
        for (var i = EnemyProjectiles.Count - 1; i >= 0; i--)
        {
            var projectile = EnemyProjectiles[i];
            if (Distance(projectile.X, projectile.Y, PlayerX, PlayerY) <= ShieldRepelRadius)
            {
                EnemyProjectiles.RemoveAt(i);
            }
        }
    }

    private void RepelEnemies()
    {
        foreach (var enemy in Enemies)
        {
            if (enemy.Defeated)
            {
                continue;
            }
            var dx = enemy.X - PlayerX;
            var dy = (enemy.Y - PlayerY) / DepthScale;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance > ShieldRepelRadius)
            {
                continue;
            }

            if (distance < 0.0001)
            {
                dx = -Math.Cos(enemy.Heading);
                dy = -Math.Sin(enemy.Heading);
                distance = 1;
            }

            var targetX = Math.Clamp(enemy.X + dx / distance * ShieldKnockbackDistance,
                PlayerMargin, FieldSize - PlayerMargin);
            var targetY = Math.Clamp(enemy.Y + dy / distance * ShieldKnockbackDistance * DepthScale,
                PlayerMargin, ProjectedHeight - PlayerMargin);
            if (enemy.PassesThroughTerrain)
            {
                enemy.X = targetX;
                enemy.Y = targetY;
            }
            else
            {
                enemy.X = MoveAxis(enemy.X, targetX, enemy.Y / DepthScale, horizontalAxis: true);
                enemy.Y = MoveAxis(enemy.Y / DepthScale, targetY / DepthScale, enemy.X, horizontalAxis: false) * DepthScale;
            }
            enemy.StunTimer = Math.Max(enemy.StunTimer, StunDuration * (enemy.Kind == BatKind.Boss ? 0.25 : enemy.Kind == BatKind.Golem ? 0.5 : 1));
        }
    }

    private (double X, double Y) FindOpenPosition(
        double margin, double rockClearance, double minBaseDistance, double minPlayerDistance)
    {
        var span = FieldSize - 2 * margin;
        for (var attempt = 0; attempt < 100000; attempt++)
        {
            var x = margin + _random.NextDouble() * span;
            var y = (margin + _random.NextDouble() * span) * DepthScale;
            if (Distance(x, y, BaseX, BaseY) < minBaseDistance ||
                Distance(x, y, PlayerX, PlayerY) < minPlayerDistance)
            {
                continue;
            }

            var blocked = false;
            foreach (var rock in Rocks)
            {
                var limit = rock.Radius + rockClearance;
                if (DistanceSquared(rock, x, y) < limit * limit)
                {
                    blocked = true;
                    break;
                }
            }

            if (blocked)
            {
                continue;
            }

            foreach (var wall in Walls)
            {
                var limit = rockClearance;
                if (PointWallDistance(wall, x, y / DepthScale) < limit)
                {
                    blocked = true;
                    break;
                }
            }

            if (!blocked && (_reachable is null || _reachable[CellIndex(x, y / DepthScale)]))
            {
                return (x, y);
            }
        }

        throw new InvalidOperationException("Could not find an open position.");
    }

    private static bool SegmentBoxEntry(double x, double y, double dx, double dy,
        double left, double top, double right, double bottom, out double time, out bool hitX, out bool hitY,
        bool ignoreTangents = false)
    {
        const double epsilon = 0.000000001;
        var nearX = double.NegativeInfinity;
        var farX = double.PositiveInfinity;
        var nearY = double.NegativeInfinity;
        var farY = double.PositiveInfinity;
        if (dx == 0)
        {
            if (x < left || x > right || (ignoreTangents && (x == left || x == right)))
            { time = 0; hitX = hitY = false; return false; }
        }
        else
        {
            nearX = Math.Min((left - x) / dx, (right - x) / dx);
            farX = Math.Max((left - x) / dx, (right - x) / dx);
        }
        if (dy == 0)
        {
            if (y < top || y > bottom || (ignoreTangents && (y == top || y == bottom)))
            { time = 0; hitX = hitY = false; return false; }
        }
        else
        {
            nearY = Math.Min((top - y) / dy, (bottom - y) / dy);
            farY = Math.Max((top - y) / dy, (bottom - y) / dy);
        }
        var entry = Math.Max(nearX, nearY);
        var exit = Math.Min(farX, farY);
        time = Math.Max(0, entry);
        hitX = entry >= -epsilon && Math.Abs(nearX - entry) < epsilon;
        hitY = entry >= -epsilon && Math.Abs(nearY - entry) < epsilon;
        return exit > epsilon && entry <= exit && entry <= 1 && exit >= 0;
    }

    private static double PointWallDistance(Wall wall, double x, double y)
    {
        var dx = Math.Max(0, Math.Max(wall.Left - x, x - wall.Right));
        var dy = Math.Max(0, Math.Max(wall.Top - y, y - wall.Bottom));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double WallGapDistance(Wall a, Wall b)
    {
        var dx = Math.Max(0, Math.Max(a.Left - b.Right, b.Left - a.Right));
        var dy = Math.Max(0, Math.Max(a.Top - b.Bottom, b.Top - a.Bottom));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static int CellIndex(double x, double groundY) =>
        Math.Clamp((int)(groundY / GridCell), 0, GridSize - 1) * GridSize +
        Math.Clamp((int)(x / GridCell), 0, GridSize - 1);

    private bool[] CreateNavigationGrid()
    {
        var blocked = new bool[GridSize * GridSize];
        const double clearance = PlayerCollisionRadius + 10;
        foreach (var rock in Rocks)
        {
            var y = rock.Y / DepthScale;
            var radius = rock.Radius + clearance;
            MarkCells(blocked, rock.X - radius, y - radius, rock.X + radius, y + radius,
                (x, cy) => (x - rock.X) * (x - rock.X) + (cy - y) * (cy - y) < radius * radius);
        }

        foreach (var wall in Walls)
        {
            MarkCells(blocked, wall.Left - clearance, wall.Top - clearance,
                wall.Right + clearance, wall.Bottom + clearance, (_, _) => true);
        }

        return blocked;
    }

    private void RefreshNavigation()
    {
        if (_navigationRefresh > 0)
        {
            return;
        }

        _navigationRefresh = 0.35;
        var target = CellIndex(PlayerX, PlayerY / DepthScale);
        if (_navigationBlocked[target])
        {
            var cx = target % GridSize;
            var cy = target / GridSize;
            var found = false;
            for (var radius = 1; radius <= 4 && !found; radius++)
            {
                for (var y = Math.Max(0, cy - radius); y <= Math.Min(GridSize - 1, cy + radius) && !found; y++)
                {
                    for (var x = Math.Max(0, cx - radius); x <= Math.Min(GridSize - 1, cx + radius); x++)
                    {
                        var candidate = y * GridSize + x;
                        if (!_navigationBlocked[candidate])
                        {
                            target = candidate;
                            found = true;
                            break;
                        }
                    }
                }
            }

            if (!found)
            {
                return;
            }
        }

        if (target == _navigationTarget)
        {
            return;
        }

        _navigationTarget = target;
        Array.Fill(_navigationDistance, -1);
        var head = 0;
        var tail = 0;
        _navigationQueue[tail++] = target;
        _navigationDistance[target] = 0;
        while (head < tail)
        {
            var current = _navigationQueue[head++];
            var x = current % GridSize;
            var y = current / GridSize;
            if (x > 0) Visit(current - 1, current);
            if (x < GridSize - 1) Visit(current + 1, current);
            if (y > 0) Visit(current - GridSize, current);
            if (y < GridSize - 1) Visit(current + GridSize, current);
        }

        void Visit(int next, int current)
        {
            if (!_navigationBlocked[next] && _navigationDistance[next] < 0)
            {
                _navigationDistance[next] = _navigationDistance[current] + 1;
                _navigationQueue[tail++] = next;
            }
        }
    }

    private void AimAlongNavigation(Enemy enemy)
    {
        var cell = CellIndex(enemy.X, enemy.Y / DepthScale);
        var best = cell;
        var bestDistance = _navigationDistance[cell] < 0 ? int.MaxValue : _navigationDistance[cell];
        var x = cell % GridSize;
        var y = cell / GridSize;
        if (x > 0) Consider(cell - 1);
        if (x < GridSize - 1) Consider(cell + 1);
        if (y > 0) Consider(cell - GridSize);
        if (y < GridSize - 1) Consider(cell + GridSize);

        var targetX = best == cell ? PlayerX : (best % GridSize + 0.5) * GridCell;
        var targetY = best == cell ? PlayerY / DepthScale : (best / GridSize + 0.5) * GridCell;
        enemy.Heading = Math.Atan2(targetY - enemy.Y / DepthScale, targetX - enemy.X);
        enemy.Timer = 0.12;

        void Consider(int next)
        {
            var distance = _navigationDistance[next];
            if (distance >= 0 && distance < bestDistance)
            {
                best = next;
                bestDistance = distance;
            }
        }
    }

    // Walls come in chains of connected legs. A chain is kept only if, on a coarse grid,
    // every free cell (including the flag) is still reachable from the base, so no pocket gets sealed off.
    private IReadOnlyList<Wall> CreateWalls(Random random, int wallLevel)
    {
        if (wallLevel < 2)
        {
            return [];
        }

        var chainLevel = wallLevel - 1;
        var chainCount = Math.Min((int)Math.Round(WallChainsPerLevel * chainLevel + 2.2 * chainLevel * chainLevel),
            MaxWallChains);
        var blocked = new bool[GridSize * GridSize];
        var reached = new bool[GridSize * GridSize];
        var queue = new int[GridSize * GridSize];
        foreach (var rock in Rocks)
        {
            MarkCells(blocked, rock.X - rock.Radius - GridInflate, rock.Y / DepthScale - rock.Radius - GridInflate,
                rock.X + rock.Radius + GridInflate, rock.Y / DepthScale + rock.Radius + GridInflate,
                (cx, cy) =>
                {
                    var dx = cx - rock.X;
                    var dy = cy - rock.Y / DepthScale;
                    var radius = rock.Radius + GridInflate;
                    return dx * dx + dy * dy < radius * radius;
                });
        }

        var baseCell = CellIndex(BaseX, BaseY / DepthScale);
        var flagCell = CellIndex(FlagStartX, FlagStartY / DepthScale);
        var allowedUnreached = CountUnreached(blocked, reached, queue, baseCell);
        var walls = new List<Wall>();
        for (var chain = 0; chain < chainCount; chain++)
        {
            for (var attempt = 0; attempt < 40; attempt++)
            {
                var legs = BuildWallChain(random, walls);
                if (legs is null)
                {
                    continue;
                }

                var changed = new List<int>();
                foreach (var leg in legs)
                {
                    MarkCells(blocked, leg.Left - GridInflate, leg.Top - GridInflate,
                        leg.Right + GridInflate, leg.Bottom + GridInflate, (_, _) => true, changed);
                }

                var unreached = CountUnreached(blocked, reached, queue, baseCell);
                if (unreached <= allowedUnreached && !blocked[flagCell] && reached[flagCell])
                {
                    walls.AddRange(legs);
                    allowedUnreached = unreached;
                    break;
                }

                foreach (var index in changed)
                {
                    blocked[index] = false;
                }
            }
        }

        CountUnreached(blocked, reached, queue, baseCell);
        _reachable = reached;
        return walls.AsReadOnly();
    }

    private static void MarkCells(bool[] blocked, double left, double top, double right, double bottom,
        Func<double, double, bool> inside, List<int>? changed = null)
    {
        var firstX = Math.Max(0, (int)Math.Floor(left / GridCell));
        var lastX = Math.Min(GridSize - 1, (int)Math.Floor(right / GridCell));
        var firstY = Math.Max(0, (int)Math.Floor(top / GridCell));
        var lastY = Math.Min(GridSize - 1, (int)Math.Floor(bottom / GridCell));
        for (var cy = firstY; cy <= lastY; cy++)
        {
            for (var cx = firstX; cx <= lastX; cx++)
            {
                var index = cy * GridSize + cx;
                if (!blocked[index] && inside((cx + 0.5) * GridCell, (cy + 0.5) * GridCell))
                {
                    blocked[index] = true;
                    changed?.Add(index);
                }
            }
        }
    }

    private static int CountUnreached(bool[] blocked, bool[] reached, int[] queue, int start)
    {
        Array.Clear(reached);
        var free = 0;
        foreach (var cell in blocked)
        {
            if (!cell)
            {
                free++;
            }
        }

        if (blocked[start])
        {
            return int.MaxValue;
        }

        var head = 0;
        var tail = 0;
        queue[tail++] = start;
        reached[start] = true;
        while (head < tail)
        {
            var current = queue[head++];
            var cx = current % GridSize;
            var cy = current / GridSize;
            if (cx > 0) Visit(current - 1);
            if (cx < GridSize - 1) Visit(current + 1);
            if (cy > 0) Visit(current - GridSize);
            if (cy < GridSize - 1) Visit(current + GridSize);
        }

        return free - tail;

        void Visit(int next)
        {
            if (!blocked[next] && !reached[next])
            {
                reached[next] = true;
                queue[tail++] = next;
            }
        }
    }

    private List<Wall>? BuildWallChain(Random random, List<Wall> existing)
    {
        const double edge = 200;
        var legs = new List<Wall>();
        var x = edge + random.NextDouble() * (FieldSize - 2 * edge);
        var y = edge + random.NextDouble() * (FieldSize - 2 * edge);
        var (dx, dy) = random.Next(2) == 0 ? (random.Next(2) * 2 - 1, 0) : (0, random.Next(2) * 2 - 1);
        var legCount = random.Next(1, 6);
        const double half = WallThickness / 2;
        for (var i = 0; i < legCount; i++)
        {
            if (i > 0 && random.Next(2) == 0)
            {
                (dx, dy) = random.Next(2) == 0 ? (dy, dx) : (-dy, -dx);
            }

            var length = WallLength * (0.9 + 0.2 * random.NextDouble());
            var nextX = x + dx * length;
            var nextY = y + dy * length;
            var leg = new Wall(Math.Min(x, nextX) - half, Math.Min(y, nextY) - half,
                Math.Max(x, nextX) + half, Math.Max(y, nextY) + half);
            if (leg.Left < edge || leg.Top < edge || leg.Right > FieldSize - edge || leg.Bottom > FieldSize - edge ||
                !WallPlacementIsClear(leg, legs, existing))
            {
                return null;
            }

            legs.Add(leg);
            (x, y) = (nextX, nextY);
        }

        return legs;
    }

    private bool WallPlacementIsClear(Wall leg, List<Wall> chain, List<Wall> existing)
    {
        const double pointClearance = PlayerCollisionRadius + PointClearance;
        if (PointWallDistance(leg, BaseX, BaseY / DepthScale) < pointClearance ||
            PointWallDistance(leg, FlagStartX, FlagStartY / DepthScale) < pointClearance)
        {
            return false;
        }

        foreach (var rock in Rocks)
        {
            if (PointWallDistance(leg, rock.X, rock.Y / DepthScale) < rock.Radius + WallRockGap)
            {
                return false;
            }
        }

        foreach (var wall in existing)
        {
            if (WallGapDistance(leg, wall) < WallGap)
            {
                return false;
            }
        }

        for (var i = 0; i < chain.Count - 1; i++)
        {
            if (WallGapDistance(leg, chain[i]) < WallGap / 2)
            {
                return false;
            }
        }

        return true;
    }

    public (double X, double Y) CameraOrigin(double viewportWidth, double viewportHeight) =>
        (CameraAxis(PlayerX, viewportWidth, FieldSize, HorizontalPadding, HorizontalPadding),
         CameraAxis(PlayerY - (IsCastle ? 180 : 0), viewportHeight, ProjectedHeight, TopPadding, BottomPadding));

    private void IndexTerrain()
    {
        for (var i = 0; i < Rocks.Count; i++)
        {
            var rock = Rocks[i];
            var radius = rock.Radius + PlayerCollisionRadius;
            AddTerrain(_rockBuckets, i, rock.X - radius, rock.Y / DepthScale - radius,
                rock.X + radius, rock.Y / DepthScale + radius);
        }
        for (var i = 0; i < Walls.Count; i++)
        {
            var wall = Walls[i];
            AddTerrain(_wallBuckets, i, wall.Left - PlayerCollisionRadius, wall.Top - PlayerCollisionRadius,
                wall.Right + PlayerCollisionRadius, wall.Bottom + PlayerCollisionRadius);
        }
    }

    private static int TerrainCoordinate(double value) =>
        Math.Clamp((int)Math.Floor(value / TerrainCell), 0, TerrainGridSize - 1);

    private static void AddTerrain(List<int>?[] buckets, int index, double left, double top, double right, double bottom)
    {
        for (var y = TerrainCoordinate(top); y <= TerrainCoordinate(bottom); y++)
        {
            for (var x = TerrainCoordinate(left); x <= TerrainCoordinate(right); x++)
            {
                var cell = y * TerrainGridSize + x;
                (buckets[cell] ??= []).Add(index);
            }
        }
    }

    private double MoveAxis(double start, double target, double fixedCoordinate, bool horizontalAxis)
    {
        var first = TerrainCoordinate(Math.Min(start, target));
        var last = TerrainCoordinate(Math.Max(start, target));
        var fixedCell = TerrainCoordinate(fixedCoordinate);
        for (var position = first; position <= last; position++)
        {
            var cell = horizontalAxis ? fixedCell * TerrainGridSize + position : position * TerrainGridSize + fixedCell;
            if (_rockBuckets[cell] is { } rocks)
            {
                foreach (var index in rocks)
                {
                    var rock = Rocks[index];
                    var center = horizontalAxis ? rock.X : rock.Y / DepthScale;
                    var otherCenter = horizontalAxis ? rock.Y / DepthScale : rock.X;
                    var radius = rock.Radius + PlayerCollisionRadius;
                    var perpendicular = fixedCoordinate - otherCenter;
                    if (Math.Abs(perpendicular) < radius)
                    {
                        var offset = Math.Sqrt(radius * radius - perpendicular * perpendicular);
                        target = ClampTravel(start, target, center - offset, center + offset);
                    }
                }
            }
            if (_wallBuckets[cell] is { } walls)
            {
                foreach (var index in walls)
                {
                    var wall = Walls[index];
                    var (otherMin, otherMax, low, high) = horizontalAxis
                        ? (wall.Top, wall.Bottom, wall.Left, wall.Right)
                        : (wall.Left, wall.Right, wall.Top, wall.Bottom);
                    if (fixedCoordinate > otherMin - PlayerCollisionRadius && fixedCoordinate < otherMax + PlayerCollisionRadius)
                    {
                        target = ClampTravel(start, target, low - PlayerCollisionRadius, high + PlayerCollisionRadius);
                    }
                }
            }
        }
        return target;
    }

    private static double ClampTravel(double start, double target, double low, double high)
    {
        const double tolerance = 0.000001;
        if (target > start && start <= low + tolerance && target > low)
        {
            return Math.Min(target, Math.Max(start, low));
        }

        if (target < start && start >= high - tolerance && target < high)
        {
            return Math.Max(target, Math.Min(start, high));
        }

        return target;
    }

    private static (double X, double Y) ChooseFlagPosition(Random random, double? previousX, double? previousY)
    {
        var span = FieldSize - 2 * FlagEdgeMargin;
        while (true)
        {
            var x = FlagEdgeMargin + random.NextDouble() * span;
            var y = (FlagEdgeMargin + random.NextDouble() * span) * DepthScale;
            if (Distance(x, y, BaseX, BaseY) < FlagMinBaseDistance)
            {
                continue;
            }

            if (previousX.HasValue && previousY.HasValue &&
                Distance(x, y, previousX.Value, previousY.Value) < FlagMinPreviousDistance)
            {
                continue;
            }

            return (x, y);
        }
    }

    private static double Distance(double x1, double y1, double x2, double y2)
    {
        var dx = x1 - x2;
        var dy = (y1 - y2) / DepthScale;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static IReadOnlyList<Rock> CreateRocks(Random random, double flagX, double flagY,
        int count = RockCount, bool cave = false)
    {
        // Keep collision footprints separated and away from the perimeter so they cannot enclose the flag.
        var rocks = new List<Rock>(count);
        for (var attempt = 0; rocks.Count < count && attempt < 200000; attempt++)
        {
            var kind = cave
                ? random.Next(20) switch { < 10 => RockKind.Stalagmite, < 16 => RockKind.Rock, _ => RockKind.Crystal }
                : random.Next(20) switch
                {
                    < 9 => RockKind.Tree,
                    < 14 => RockKind.Rock,
                    < 17 => RockKind.Bush,
                    _ => RockKind.Stump
                };
            var candidate = new Rock(
                200 + random.NextDouble() * (FieldSize - 400),
                (200 + random.NextDouble() * (FieldSize - 400)) * DepthScale,
                kind switch
                {
                    RockKind.Tree => 30 + random.NextDouble() * 12,
                    RockKind.Stump => 26 + random.NextDouble() * 10,
                    RockKind.Bush => 34 + random.NextDouble() * 14,
                    RockKind.Stalagmite => 28 + random.NextDouble() * 18,
                    RockKind.Crystal => 24 + random.NextDouble() * 12,
                    _ => 36 + random.NextDouble() * 30
                }, kind);
            var safeDistance = candidate.Radius + PlayerCollisionRadius + PointClearance;
            if (DistanceSquared(candidate, BaseX, BaseY) < safeDistance * safeDistance ||
                DistanceSquared(candidate, flagX, flagY) < safeDistance * safeDistance)
            {
                continue;
            }

            var overlaps = rocks.Any(rock =>
            {
                var separation = candidate.Radius + rock.Radius + 2 * PlayerCollisionRadius + RockClearance;
                return DistanceSquared(candidate, rock.X, rock.Y) < separation * separation;
            });
            if (!overlaps)
            {
                rocks.Add(candidate);
            }
        }

        if (rocks.Count != count)
        {
            throw new InvalidOperationException("Could not generate a playable rock layout.");
        }

        return rocks;
    }

    internal static int RocksForLevel(int level) =>
        (int)Math.Round(RockCount * Math.Max(0, 1 - (level - 1) / (double)(MazeLevel - 1)));

    private static double DistanceSquared(Rock rock, double x, double y)
    {
        var dx = rock.X - x;
        var dy = (rock.Y - y) / DepthScale;
        return dx * dx + dy * dy;
    }

    private (double X, double Y) DirectionTo(double x, double y)
    {
        var dx = x - PlayerX;
        var dy = y - PlayerY;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        return (dx / distance, dy / distance);
    }

    private void ProcessSegment(double startX, double startY, double endX, double endY)
    {
        if (IsShop || IsCastle)
        {
            TrackPrincess(startX, startY, endX, endY);
            return;
        }

        var flagEntry = HasFlag || !_flagPresent || (!IsCave && Caves.Count > 0) ? null :
            SegmentEntry(startX, startY, endX, endY, FlagStartX, FlagStartY, FlagPickupRadius, FlagPickupRadius);
        var hadFlag = HasFlag;
        if (flagEntry.HasValue)
        {
            HasFlag = true;
            ResetPrincessTrail();
        }
        TrackPrincess(startX, startY, endX, endY);

        if (IsCave)
        {
            if (_exitArmed && SegmentEntry(startX, startY, endX, endY, BaseX, BaseY, BaseRadius, BaseRadius * DepthScale).HasValue)
            {
                ExitRequested = true;
            }

            return;
        }

        var baseEntry = HasFlag
            ? SegmentEntry(startX, startY, endX, endY, BaseX, BaseY, BaseRadius, BaseRadius * DepthScale)
            : null;
        if (LivingBoss is null && baseEntry.HasValue &&
            Distance(PrincessX, PrincessY, BaseX, BaseY) <= BaseRadius &&
            (hadFlag || (flagEntry.HasValue && baseEntry.Value >= flagEntry.Value)))
        {
            HasWon = true;
            Progress.UnlockedLevel = Math.Max(Progress.UnlockedLevel, Level + 1);
            AwardGold((int)Math.Min(int.MaxValue, 30L + 5L * Level));
        }
    }

    private static double? SegmentEntry(
        double startX, double startY, double endX, double endY,
        double centerX, double centerY, double radiusX, double radiusY)
    {
        var x = (startX - centerX) / radiusX;
        var y = (startY - centerY) / radiusY;
        var dx = (endX - startX) / radiusX;
        var dy = (endY - startY) / radiusY;
        var c = x * x + y * y - 1;
        if (c <= 0)
        {
            return 0;
        }

        var a = dx * dx + dy * dy;
        if (a == 0)
        {
            return null;
        }

        var b = 2 * (x * dx + y * dy);
        var discriminant = b * b - 4 * a * c;
        if (discriminant < 0)
        {
            return null;
        }

        var entry = (-b - Math.Sqrt(discriminant)) / (2 * a);
        return entry >= 0 && entry <= 1 ? entry : null;
    }

    private static double CameraAxis(double player, double viewport, double extent, double before, double after)
    {
        var min = -before;
        var max = extent + after - viewport;
        return max < min ? (min + max) / 2 : Math.Clamp(player - viewport / 2, min, max);
    }
}
