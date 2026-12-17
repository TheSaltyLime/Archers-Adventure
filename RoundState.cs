using System.Text.Json.Serialization;

namespace ArchersAdventure;

internal sealed class RoundState
{
    [JsonRequired] public int Level { get; set; }
    public Difficulty? RoundDifficulty { get; set; }
    public CharacterClass? Character { get; set; }
    [JsonRequired] public double PlayerX { get; set; }
    [JsonRequired] public double PlayerY { get; set; }
    [JsonRequired] public double FlagX { get; set; }
    [JsonRequired] public double FlagY { get; set; }
    [JsonRequired] public bool HasFlag { get; set; }
    [JsonRequired] public int TimesCaught { get; set; }
    [JsonRequired] public double BowCooldown { get; set; }
    [JsonRequired] public double FacingX { get; set; }
    [JsonRequired] public double FacingY { get; set; }
    [JsonRequired] public double WalkPhase { get; set; }
    [JsonRequired] public double ShotAge { get; set; }
    [JsonRequired] public double AimX { get; set; }
    [JsonRequired] public double AimY { get; set; }
    [JsonRequired] public bool Drawing { get; set; }
    [JsonRequired] public double MoveBoostTimer { get; set; }
    [JsonRequired] public double ShotBoostTimer { get; set; }
    [JsonRequired] public double FrostBoostTimer { get; set; }
    [JsonRequired] public bool BurstReady { get; set; }
    [JsonRequired] public int ShieldCharges { get; set; }
    [JsonRequired] public Rock[] Rocks { get; set; } = [];
    [JsonRequired] public Wall[] Walls { get; set; } = [];
    [JsonRequired] public Enemy[] Enemies { get; set; } = [];
    [JsonRequired] public Arrow[] Arrows { get; set; } = [];
    public EnemyProjectile[] EnemyProjectiles { get; set; } = [];
    [JsonRequired] public PowerUp[] PowerUps { get; set; } = [];
    [JsonRequired] public Treasure[] Treasure { get; set; } = [];
    public ArmorDrop[] ArmorDrops { get; set; } = [];
    public Encounter[] Encounters { get; set; } = [];
    public BiomeFeature[] BiomeFeatures { get; set; } = [];
    public double BiomeTime { get; set; }
    public double RunePowerRemaining { get; set; }
    [JsonRequired] public Hazard[] Hazards { get; set; } = [];
    public Landmark[] Landmarks { get; set; } = [];
    public Cave[] Caves { get; set; } = [];
    public int FlagCaveIndex { get; set; }
    public ShopHut? Shop { get; set; }
    public int ShopCaveIndex { get; set; } = -1;
    public CastleGate? Castle { get; set; }
    public int CastleBossDamage { get; set; }
    public bool CastleCleared { get; set; }
    public int[] CastleGuardDamage { get; set; } = [];
    [JsonRequired] public Breadcrumb[] Breadcrumbs { get; set; } = [];
    [JsonRequired] public bool[] Explored { get; set; } = [];

    public bool IsValid()
    {
        static bool Position(double x, double y) => double.IsFinite(x) && double.IsFinite(y) &&
            x >= 0 && x <= GameWorld.FieldSize && y >= 0 && y <= GameWorld.ProjectedHeight;
        static bool Nonnegative(double value) => double.IsFinite(value) && value >= 0;
        return Level >= 1 && (RoundDifficulty is null || Enum.IsDefined(RoundDifficulty.Value)) &&
            (Character is null || Enum.IsDefined(Character.Value)) &&
            Position(PlayerX, PlayerY) && Position(FlagX, FlagY) && TimesCaught >= 0 &&
            Nonnegative(BowCooldown) && double.IsFinite(FacingX) && double.IsFinite(FacingY) &&
            Nonnegative(WalkPhase) && Nonnegative(ShotAge) && double.IsFinite(AimX) && double.IsFinite(AimY) &&
            Nonnegative(MoveBoostTimer) && Nonnegative(ShotBoostTimer) && Nonnegative(FrostBoostTimer) &&
            ShieldCharges is >= 0 and <= 6 &&
            Rocks is not null && Rocks.Length <= 2000 && Rocks.All(r => Position(r.X, r.Y) && Nonnegative(r.Radius) && Enum.IsDefined(r.Kind)) &&
            Walls is not null && Walls.Length <= 5000 && Walls.All(w => double.IsFinite(w.Left) && double.IsFinite(w.Right) &&
                double.IsFinite(w.Top) && double.IsFinite(w.Bottom) && w.Left >= 0 && w.Right <= GameWorld.FieldSize &&
                w.Top >= 0 && w.Bottom <= GameWorld.FieldSize && w.Left <= w.Right && w.Top <= w.Bottom) &&
            Enemies is not null && Enemies.Length <= 5000 && Enemies.All(e => e is not null && Position(e.X, e.Y) &&
                Enum.IsDefined(e.Kind) && Nonnegative(e.Speed) && Nonnegative(e.StunTimer) && Nonnegative(e.ShotCooldown) &&
                (!e.CastleGuard || e.CastleRoom is 0 or 1) &&
                Nonnegative(e.SpecialCooldown) && Nonnegative(e.SpecialCharge) &&
                Position(e.SpecialAimX, e.SpecialAimY) &&
                e.SpecialCharge <= GameWorld.BossSpecialChargeTime &&
                double.IsFinite(e.Heading) && double.IsFinite(e.Timer) && e.ArmorHitsRemaining is >= 0 and <= 2 && e.DamageTaken >= 0) &&
            Arrows is not null && Arrows.Length <= 10000 && Arrows.All(a => a is not null && Position(a.X, a.Y) &&
                double.IsFinite(a.Dx) && double.IsFinite(a.Dy) && double.IsFinite(a.Height) && Nonnegative(a.Travelled)) &&
            EnemyProjectiles is not null && EnemyProjectiles.Length <= GameWorld.MaxEnemyProjectiles &&
                EnemyProjectiles.All(p => p is not null && Position(p.X, p.Y) &&
                    double.IsFinite(p.Dx) && double.IsFinite(p.Dy) &&
                    p.Dx * p.Dx + p.Dy * p.Dy is >= 0.99 and <= 1.01 && Nonnegative(p.Speed) && p.Speed > 0 &&
                    Nonnegative(p.Travelled) && p.Travelled <= GameWorld.EnemyProjectileRange) &&
            PowerUps is not null && PowerUps.Length <= 5000 && PowerUps.All(p => p is not null && Position(p.X, p.Y) && Enum.IsDefined(p.Kind)) &&
            Treasure is not null && Treasure.Length <= 5000 && Treasure.All(t => Position(t.X, t.Y)) &&
            ArmorDrops is not null && ArmorDrops.Length <= GameWorld.MaxArmorDrops &&
                ArmorDrops.All(drop => drop is not null && Position(drop.X, drop.Y) && drop.Item is not null && drop.Item.IsValid()) &&
            ArmorDrops.Select(drop => drop.Item.Id).Distinct().Count() == ArmorDrops.Length &&
            Encounters is not null && Encounters.Length <= 4 && Encounters.All(e => e is not null && e.IsValid()) &&
            Encounters.Select(e => e.Kind).Distinct().Count() == Encounters.Length &&
            BiomeFeatures is not null && BiomeFeatures.Length <= 8 && BiomeFeatures.All(f => f is not null && f.IsValid()) &&
            Nonnegative(BiomeTime) && BiomeTime < 120 && Nonnegative(RunePowerRemaining) && RunePowerRemaining <= 10 &&
            Hazards is not null && Hazards.Length <= 5000 && Hazards.All(h => Position(h.X, h.Y)) &&
            Landmarks is not null && Landmarks.Length <= 1000 &&
                Landmarks.All(l => Position(l.X, l.Y) && Enum.IsDefined(l.Kind)) &&
            Caves is not null && Caves.Length <= 100 && Caves.All(c => Position(c.X, c.Y)) &&
                (Caves.Length == 0 || FlagCaveIndex >= 0 && FlagCaveIndex < Caves.Length) &&
            (Shop is null || Position(Shop.Value.X, Shop.Value.Y)) &&
            ShopCaveIndex >= -1 && ShopCaveIndex < Caves.Length &&
            (Castle is null || Position(Castle.Value.X, Castle.Value.Y)) && CastleBossDamage >= 0 &&
            CastleGuardDamage is not null && CastleGuardDamage.Length <= GameWorld.CastleGuardCount &&
                CastleGuardDamage.All(d => d >= 0) &&
            Breadcrumbs is not null && Breadcrumbs.Length <= 100000 && Breadcrumbs.All(b => Position(b.X, b.Y)) &&
            Explored is not null && Explored.Length == ExplorationMap.Size * ExplorationMap.Size;
    }
}
