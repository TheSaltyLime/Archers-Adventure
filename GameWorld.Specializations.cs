namespace ArchersAdventure;

internal enum SkillPath { None, First, Second }

internal sealed partial class GameProgress
{
    public SkillPath Specialization { get; set; }
    internal const int SpecializationCost = 350;

    public bool TrySpecialize(SkillPath path)
    {
        if (!SkillUnlocked || Specialization != SkillPath.None || path == SkillPath.None ||
            !Enum.IsDefined(path) || Gold < SpecializationCost) return false;
        Gold -= SpecializationCost;
        Specialization = path;
        return true;
    }
}

internal sealed partial class GameWorld
{
    private bool _chainTriggered;
    private double _burnTick;
    private bool _infernoExpanded;
    internal static string PathName(CharacterClass character, SkillPath path) => (character, path) switch
    {
        (_, SkillPath.None) => "Base skill",
        (CharacterClass.Wizard, SkillPath.First) => "Burning ground",
        (CharacterClass.Wizard, _) => "Chain detonation",
        (CharacterClass.Swordsman, SkillPath.First) => "Fault line",
        (CharacterClass.Swordsman, _) => "Glacial ring",
        (_, SkillPath.First) => "Sniper volley",
        _ => "Frost fan"
    };

    internal static string PathDescription(CharacterClass character, SkillPath path) => (character, path) switch
    {
        (CharacterClass.Wizard, SkillPath.First) => "Leave a 3-second burning zone after Inferno; damages enemies entering it.",
        (CharacterClass.Wizard, _) => "Detonate up to 8 defeated enemies near Inferno, damaging nearby survivors.",
        (CharacterClass.Swordsman, SkillPath.First) => "Heavy damage in a narrow 800-unit forward fissure.",
        (CharacterClass.Swordsman, _) => "A wider 440-unit ring with lower damage and double-duration stun.",
        (_, SkillPath.First) => "Double base damage over 1500 units in a tighter forward cone.",
        _ => "A wider cone with lower damage and double-duration frost stun."
    };

    private void UpdateSkillBranch(double elapsed)
    {
        if (Character != CharacterClass.Wizard || !double.IsFinite(_skillAge) ||
            _skillAge < SkillTravelDuration + FireballExpandTime) return;
        if (Progress.Specialization == SkillPath.First)
        {
            _burnTick -= elapsed;
            if (_burnTick > 0) return;
            _burnTick = 0.25;
            foreach (var enemy in Enemies)
                if (!enemy.Defeated && CanDamageCastleEnemy(enemy) &&
                    Distance(enemy.X, enemy.Y, _skillEndX, _skillEndY) <= InfernoRadius)
                    DamageEnemy(enemy, (long)Math.Ceiling(3 * ArmorSkillMultiplier), false);
        }
        else if (Progress.Specialization == SkillPath.Second && !_chainTriggered)
        {
            _chainTriggered = true;
            var count = 0;
            foreach (var source in Enemies)
            {
                if (!source.Defeated || Distance(source.X, source.Y, _skillEndX, _skillEndY) > InfernoRadius ||
                    ++count > 8) continue;
                foreach (var enemy in Enemies)
                    if (!enemy.Defeated && CanDamageCastleEnemy(enemy) &&
                        Distance(source.X, source.Y, enemy.X, enemy.Y) <= 220 &&
                        FindTerrainHit(source.X, source.Y, enemy.X - source.X, enemy.Y - source.Y) >= 1)
                        DamageEnemy(enemy, (long)Math.Ceiling(12 * ArmorSkillMultiplier), false);
            }
        }
    }
}
