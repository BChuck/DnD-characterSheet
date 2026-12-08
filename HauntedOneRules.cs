namespace DndCharacterSheet;

internal static class HauntedOneRules
{
    internal const string Name = "Haunted One";
    internal const string Source = "Curse of Strahd";
    internal const string Url = "https://www.dndbeyond.com/backgrounds/34-haunted-one";

    internal static readonly string[] RestrictedLanguages =
        ["Abyssal", "Celestial", "Deep Speech", "Draconic", "Infernal", "Primordial", "Sylvan", "Undercommon"];

    internal static ChoiceInfo Feature => new("Heart of Darkness",
        "Ordinary folk recognize that you’ve endured something terrible. They go out of their way to help and may take up arms beside you if you face an enemy alone and they have no reason to think you pose a danger to them.",
        [], Source, Url);
}
