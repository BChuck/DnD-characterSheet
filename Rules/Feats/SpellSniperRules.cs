namespace DndCharacterSheet;

internal static class SpellSniperRules
{
    internal const string Feat = "Spell Sniper";
    internal static readonly string[] Classes = ["Bard", "Cleric", "Druid", "Sorcerer", "Warlock", "Wizard"];

    internal static string[] Cantrips(string source, HashSet<string> books) => !Classes.Contains(source) ? [] :
        SpellCatalog.For(source, false, books).Where(spell => spell.Level == 0)
            .Where(spell =>
            {
                var text = SpellDetails.For(spell.Name, spell, false, books).Description;
                return text.Contains("spell attack", StringComparison.OrdinalIgnoreCase);
            })
            .Select(spell => spell.Name).Distinct().Order().ToArray();
}
