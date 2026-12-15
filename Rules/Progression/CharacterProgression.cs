namespace DndCharacterSheet;

internal sealed class CharacterProgression
{
    internal const int StartingLevel = 1;

    internal CharacterProgression(bool advanced, params PlayedClass[] classes)
    {
        Classes = Array.AsReadOnly(classes.ToArray());
        // Pact Magic has its own pool. Some partial casters round differently when combined.
        var spellcasters = Classes.Where(entry => entry.Name != "Warlock" &&
            SpellcastingRules.For(advanced, entry.Name, entry.Archetype, entry.Level) is not null).ToArray();
        CasterLevel = spellcasters.Sum(entry => CasterContribution(entry, advanced, spellcasters.Length == 1));
    }

    internal IReadOnlyList<PlayedClass> Classes { get; }
    internal int CharacterLevel => Classes.Sum(entry => entry.Level);
    internal int CasterLevel { get; }
    internal int PactMagicLevel => Classes.Where(entry => entry.Name == "Warlock").Sum(entry => entry.Level);

    internal static CharacterProgression Start(string className, bool advanced, string archetype = "")
    {
        if (string.IsNullOrEmpty(className))
            return new(advanced);

        return new(advanced, new PlayedClass(className, StartingLevel, archetype));
    }

    private static int CasterContribution(PlayedClass entry, bool advanced, bool singleSpellcaster) =>
        entry.Name switch
        {
            "Artificer" => (entry.Level + 1) / 2,
            "Herald" => singleSpellcaster ? Math.Max(1, entry.Level / 2) : entry.Level / 2,
            "Paladin" or "Ranger" when !advanced => entry.Level / 2,
            "Ranger" when advanced && entry.Archetype == "Wildborn" => entry.Level / 3,
            "Fighter" or "Rogue" => SpellcastingRules.ThirdCasterLevel(advanced, entry.Name, entry.Archetype, entry.Level),
            _ => entry.Level
        };
}
