namespace ArchersAdventure;

internal enum BiomeKind { Forest, Swamp, Snow, Ruins, Volcanic }
internal sealed record BiomeFeature(double X, double Y, double Cooldown = 0)
{
    public bool IsValid() => double.IsFinite(X) && double.IsFinite(Y) &&
        X >= 0 && X <= GameWorld.FieldSize && Y >= 0 && Y <= GameWorld.ProjectedHeight &&
        double.IsFinite(Cooldown) && Cooldown is >= 0 and <= 30;
}

internal sealed partial class GameWorld
{
    internal BiomeKind Biome => (BiomeKind)(((Level - 1) / 3) % 5);
    internal List<BiomeFeature> BiomeFeatures { get; } = [];
    internal double BiomeTime { get; private set; }
    internal double RunePowerRemaining { get; private set; }
    private double _iceHorizontal, _iceVertical;
    internal string BiomeFeatureName => Biome switch
    {
        BiomeKind.Forest => "Ranger camp: E for a shield",
        BiomeKind.Swamp => "Bog: E to raise a temporary crossing",
        BiomeKind.Snow => "Ice: momentum persists when you release movement",
        BiomeKind.Ruins => "Rune: E for power, but alerts nearby enemies",
        _ => "Vent: E to seal for 20 seconds; avoid red eruptions"
    };

    private void CreateBiomeFeatures()
    {
        for (var i = 0; i < 8; i++)
        {
            var (x, y) = FindOpenPosition(400, PlayerCollisionRadius + 40, 1000, 0);
            BiomeFeatures.Add(new BiomeFeature(x, y));
        }
    }

    private bool InBiomeFeature(double x, double y, BiomeFeature feature) =>
        Distance(x, y / DepthScale, feature.X, feature.Y / DepthScale) <= 180;

    private double BiomeSpeedAt(double x, double y) => Biome == BiomeKind.Swamp &&
        BiomeFeatures.Exists(feature => feature.Cooldown <= 0 && InBiomeFeature(x, y, feature)) ? .65 : 1;

    private bool ApplyIceMovement(ref double horizontal, ref double vertical, double elapsed)
    {
        if (Biome != BiomeKind.Snow || !BiomeFeatures.Exists(feature => InBiomeFeature(PlayerX, PlayerY, feature)))
        {
            _iceHorizontal = horizontal;
            _iceVertical = vertical;
            return false;
        }
        var blend = 1 - Math.Exp(-Math.Max(0, elapsed) * (horizontal == 0 && vertical == 0 ? 1.8 : 4));
        _iceHorizontal += (horizontal - _iceHorizontal) * blend;
        _iceVertical += (vertical - _iceVertical) * blend;
        horizontal = _iceHorizontal;
        vertical = _iceVertical;
        return true;
    }

    internal bool InteractBiome()
    {
        if (HasWon || Biome == BiomeKind.Snow) return false;
        for (var i = 0; i < BiomeFeatures.Count; i++)
        {
            var feature = BiomeFeatures[i];
            if (feature.Cooldown > 0 || !InBiomeFeature(PlayerX, PlayerY, feature)) continue;
            if (Biome == BiomeKind.Forest && ShieldCharges >= 6)
            {
                ArmorNotice?.Invoke("Your shield charges are already full.");
                return true;
            }
            BiomeFeatures[i] = feature with { Cooldown = Biome == BiomeKind.Ruins ? 30 : 20 };
            if (Biome == BiomeKind.Forest) ShieldCharges++;
            if (Biome == BiomeKind.Ruins)
            {
                RunePowerRemaining = 10;
                foreach (var enemy in Enemies)
                    if (!enemy.Defeated && Distance(enemy.X, enemy.Y, PlayerX, PlayerY) < 1600)
                        enemy.Chasing = true;
            }
            ArmorNotice?.Invoke(Biome switch
            {
                BiomeKind.Forest => "Ranger shield granted. Camp recovers in 20 seconds.",
                BiomeKind.Swamp => "Stepping stones raised for 20 seconds; enemies can also cross.",
                BiomeKind.Ruins => "Rune power: +25% attack damage for 10 seconds. Enemies alerted!",
                _ => "Vent sealed for 20 seconds."
            });
            ProgressChanged?.Invoke();
            return true;
        }
        return false;
    }

    internal bool VentWarning(int index) => (BiomeTime + index * 1.3) % 8 >= 6;
    internal bool VentErupting(int index) => (BiomeTime + index * 1.3) % 8 >= 7;

    private void UpdateBiomes(double elapsed)
    {
        BiomeTime = (BiomeTime + elapsed) % 120;
        RunePowerRemaining = Math.Max(0, RunePowerRemaining - elapsed);
        for (var i = 0; i < BiomeFeatures.Count; i++)
        {
            var feature = BiomeFeatures[i];
            if (feature.Cooldown > 0)
            {
                BiomeFeatures[i] = feature with { Cooldown = Math.Max(0, feature.Cooldown - elapsed) };
                continue;
            }
            if (Biome == BiomeKind.Volcanic && VentErupting(i) && InBiomeFeature(PlayerX, PlayerY, feature))
            {
                HandlePlayerHit();
                break;
            }
        }
    }
}
