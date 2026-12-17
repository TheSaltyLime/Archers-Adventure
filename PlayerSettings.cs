namespace ArchersAdventure;

internal enum InputAction { MoveUp, MoveLeft, MoveDown, MoveRight, Attack, Skill, Interact, Defense, Equipment, Map, Trail, Sound }
internal enum EffectQuality { Low, Medium, High }

internal sealed class PlayerSettings
{
    public EffectQuality Effects { get; set; } = EffectQuality.High;
    public bool ReducedMotion { get; set; }
    public double MenuScale { get; set; } = 1;
    public Dictionary<InputAction, string> Bindings { get; set; } = new()
    {
        [InputAction.MoveUp] = "W", [InputAction.MoveLeft] = "A",
        [InputAction.MoveDown] = "S", [InputAction.MoveRight] = "D",
        [InputAction.Attack] = "Space", [InputAction.Skill] = "Q",
        [InputAction.Interact] = "E", [InputAction.Defense] = "LeftShift",
        [InputAction.Equipment] = "I", [InputAction.Map] = "Tab",
        [InputAction.Trail] = "B", [InputAction.Sound] = "M"
    };

    public string Binding(InputAction action) => Bindings[action];
    internal bool Matches(InputAction action, string key) => Binding(action) == key ||
        action == InputAction.Defense && Binding(action) == "LeftShift" && key == "RightShift";
    private static bool Supported(string? key) => key is not null &&
        (key.Length == 1 && key[0] is >= 'A' and <= 'Z' ||
         key is "Space" or "Tab" or "LeftShift" or "RightShift" or "Up" or "Down" or "Left" or "Right" or "Return");

    public bool TryBind(InputAction action, string key, out string error)
    {
        if (!Enum.IsDefined(action) || !Supported(key))
        {
            error = "Use a letter, arrow, Space, Tab, Enter, or Shift. Esc and F3 are reserved.";
            return false;
        }
        if (Bindings.Any(pair => pair.Key != action && (pair.Value == key ||
            pair.Key == InputAction.Defense && pair.Value == "LeftShift" && key == "RightShift" ||
            action == InputAction.Defense && key == "LeftShift" && pair.Value == "RightShift")))
        {
            error = "That key is already assigned. Rebind the other action first.";
            return false;
        }
        Bindings[action] = key;
        error = "";
        return true;
    }

    public PlayerSettings Copy() => new()
    {
        Effects = Effects, ReducedMotion = ReducedMotion, MenuScale = MenuScale,
        Bindings = new Dictionary<InputAction, string>(Bindings)
    };

    public bool IsValid() => Enum.IsDefined(Effects) && double.IsFinite(MenuScale) &&
        MenuScale is >= .85 and <= 1.35 && Bindings is not null &&
        Bindings.Count == Enum.GetValues<InputAction>().Length &&
        Enum.GetValues<InputAction>().All(action => Bindings.TryGetValue(action, out var key) && Supported(key)) &&
        Bindings.Values.Distinct().Count() == Bindings.Count &&
        !(Binding(InputAction.Defense) == "LeftShift" &&
            Bindings.Any(pair => pair.Key != InputAction.Defense && pair.Value == "RightShift"));
}
