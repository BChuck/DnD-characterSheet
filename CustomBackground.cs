namespace DndCharacterSheet;

public sealed record CustomBackground(string Name, string Description, string Feature, int ToolChoices,
    string Equipment, decimal Gold)
{
    internal const string Option = "Custom Background";
    internal string[] Items => Equipment.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    internal ChoiceInfo Info => new(Name, Description, string.IsNullOrWhiteSpace(Feature) ? [] : [Feature], "Custom background");
}
