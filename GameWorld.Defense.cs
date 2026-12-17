namespace ArchersAdventure;

internal sealed partial class GameWorld
{
    internal double DefenseRemaining { get; private set; }
    internal double DefenseCooldown => Progress.DefenseCooldown;
    internal string DefenseName => Character switch
    {
        CharacterClass.Archer => "Dodge roll",
        CharacterClass.Swordsman => "Shield block",
        _ => "Blink"
    };

    internal bool UseDefense()
    {
        if (HasWon || IsShop || Cursed || Progress.DefenseCooldown > 0) return false;
        Progress.DefenseCooldown = Character == CharacterClass.Wizard ? 5 : 3;
        DefenseRemaining = Character == CharacterClass.Swordsman ? 0.9 : 0.3;
        if (Character == CharacterClass.Wizard)
        {
            // Use the ordinary swept movement path so blink cannot bypass walls or locked doors.
            Move(FacingX, FacingY, 0.65 / CharacterMoveFactor / MovementSpeedMultiplier);
        }
        return true;
    }

    private bool DefenseBlocks(double x, double y)
    {
        if (DefenseRemaining <= 0) return false;
        if (Character != CharacterClass.Swordsman) return true;
        var dx = x - PlayerX;
        var dy = (y - PlayerY) / DepthScale;
        return dx * FacingX + dy * FacingY >= -0.01;
    }

    private void UpdateDefense(double elapsed)
    {
        Progress.DefenseCooldown = Math.Max(0, Progress.DefenseCooldown - elapsed);
        DefenseRemaining = Math.Max(0, DefenseRemaining - elapsed);
    }
}
