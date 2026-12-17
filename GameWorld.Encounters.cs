namespace ArchersAdventure;

internal enum EncounterKind { Survival, Prisoner, Shrine, Treasure }

internal sealed record Encounter
{
    public EncounterKind Kind { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public bool Active { get; init; }
    public bool Complete { get; init; }
    public double Progress { get; init; }
    public bool IsValid() => Enum.IsDefined(Kind) && double.IsFinite(X) && double.IsFinite(Y) &&
        X >= 0 && X <= GameWorld.FieldSize && Y >= 0 && Y <= GameWorld.ProjectedHeight &&
        double.IsFinite(Progress) && Progress is >= 0 and <= 30;
    public string Name => Kind switch
    {
        EncounterKind.Survival => "Hold the watchpost",
        EncounterKind.Prisoner => "Rescue the prisoner",
        EncounterKind.Shrine => "Cleanse the cursed shrine",
        _ => "Excavate the treasure"
    };
    internal bool IsTimed => Kind != EncounterKind.Prisoner;
    internal double RequiredTime => Kind switch
    {
        EncounterKind.Survival => 20, EncounterKind.Shrine => 15,
        EncounterKind.Treasure => 4, _ => 30
    };
    internal string Instructions => Kind switch
    {
        EncounterKind.Survival => "Defend the watchpost for 20 seconds.",
        EncounterKind.Prisoner => "Lead the prisoner to the blue home. Stay close so they follow.",
        EncounterKind.Shrine => "Survive 15 seconds. The curse slows you and seals defenses.",
        _ => "Stay in the area for 4 seconds to excavate the cache."
    };
}

internal sealed partial class GameWorld
{
    internal List<Encounter> Encounters { get; } = [];
    internal const double EncounterInteractionRadius = 160;
    internal const double EncounterDefenseRadius = 900;
    private readonly Enemy _prisonerNavigator = new();
    internal bool Cursed => Encounters.Exists(e => e.Kind == EncounterKind.Shrine && e.Active && !e.Complete);

    private void CreateEncounters()
    {
        foreach (var kind in Enum.GetValues<EncounterKind>())
        {
            var (x, y) = FindOpenPosition(500, PlayerCollisionRadius + 80, 900, 0);
            Encounters.Add(new Encounter { Kind = kind, X = x, Y = y });
        }
    }

    internal bool InteractEncounter()
    {
        if (HasWon || IsShop || IsCave || IsCastle) return false;
        for (var i = 0; i < Encounters.Count; i++)
        {
            var encounter = Encounters[i];
            if (encounter.Complete || encounter.Active ||
                Distance(PlayerX, PlayerY, encounter.X, encounter.Y) > EncounterInteractionRadius) continue;
            Encounters[i] = encounter with { Active = true };
            foreach (var enemy in Enemies)
                if (!enemy.Defeated && Distance(enemy.X, enemy.Y, encounter.X, encounter.Y) < 1400)
                    enemy.Chasing = true;
            ArmorNotice?.Invoke(encounter.Instructions);
            ProgressChanged?.Invoke();
            return true;
        }
        return false;
    }

    private void UpdateEncounters(double elapsed)
    {
        for (var i = 0; i < Encounters.Count; i++)
        {
            var encounter = Encounters[i];
            if (!encounter.Active || encounter.Complete) continue;
            var near = Distance(PlayerX, PlayerY, encounter.X, encounter.Y) <= EncounterDefenseRadius;
            if (encounter.IsTimed && !near && encounter.Progress > 0)
                ArmorNotice?.Invoke($"{encounter.Name}: timer reset. Return inside the marked area.");
            var progress = near ? encounter.Progress + elapsed : 0;
            if (encounter.Kind == EncounterKind.Prisoner)
            {
                var distance = Distance(PlayerX, PlayerY, encounter.X, encounter.Y);
                var step = Math.Min(Math.Max(0, distance - 70), Speed * MovementSpeedMultiplier * elapsed * 1.15);
                if (distance > 70 && distance < 600)
                {
                    if (FindTerrainHit(encounter.X, encounter.Y, PlayerX - encounter.X, PlayerY - encounter.Y) >= 1)
                    {
                        encounter = encounter with
                        {
                            X = encounter.X + (PlayerX - encounter.X) / distance * step,
                            Y = encounter.Y + (PlayerY - encounter.Y) / distance * step
                        };
                    }
                    else
                    {
                        RefreshNavigation();
                        _prisonerNavigator.X = encounter.X;
                        _prisonerNavigator.Y = encounter.Y;
                        AimAlongNavigation(_prisonerNavigator);
                        var x = MoveAxis(encounter.X, encounter.X + Math.Cos(_prisonerNavigator.Heading) * step,
                            encounter.Y / DepthScale, horizontalAxis: true);
                        var y = MoveAxis(encounter.Y / DepthScale,
                            encounter.Y / DepthScale + Math.Sin(_prisonerNavigator.Heading) * step,
                            x, horizontalAxis: false) * DepthScale;
                        encounter = encounter with { X = x, Y = y };
                    }
                }
                progress = Distance(encounter.X, encounter.Y, BaseX, BaseY) <= BaseRadius ? 30 : 0;
            }
            var required = encounter.RequiredTime;
            var complete = progress >= required;
            Encounters[i] = encounter with { Progress = Math.Min(required, progress), Complete = complete };
            if (complete)
            {
                AwardGold((int)Math.Min(int.MaxValue, 80L + 10L * Level));
                if (encounter.Kind == EncounterKind.Shrine && ArmorDrops.Count < MaxArmorDrops)
                    ArmorDrops.Add(new ArmorDrop(encounter.X, encounter.Y,
                        ArmorItem.Create(_random, Level) with { Quality = 3 }));
                ArmorNotice?.Invoke($"{encounter.Name} complete! Bonus gold awarded.");
                ProgressChanged?.Invoke();
            }
        }
    }

    private void ResetEncountersOnHit()
    {
        for (var i = 0; i < Encounters.Count; i++)
            if (!Encounters[i].Complete)
                Encounters[i] = Encounters[i] with { Active = false, Progress = 0 };
    }
}
