namespace DndCharacterSheet;

internal static class SpellCatalog
{
    internal record Spell(string Name, int Level, string Source);

    internal static Spell[] For(string className, bool advanced, HashSet<string> books)
    {
        var spells = Entries(className, advanced ? "A5E" : "PHB");
        var supplementClass = className == "Herald" ? "Paladin" : className;
        if (books.Contains("tashas"))
            spells = spells.Concat(Entries(supplementClass, "TCE"));
        if (books.Contains("xanathars"))
            spells = spells.Concat(Entries(supplementClass, "XGE"));
        if (books.Contains("sword-coast"))
            spells = spells.Concat(Entries(className, "SCAG"));

        return spells.DistinctBy(spell => spell.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(spell => spell.Level).ThenBy(spell => spell.Name).ToArray();
    }

    private static IEnumerable<Spell> Entries(string className, string sourcebook) =>
        SpellDetails.ForClass(className, sourcebook)
            .Select(access => new Spell(access.Name, access.Level, SpellDetails.SourceName(sourcebook)));
}
