namespace DndCharacterSheet;

internal static class CharacterNameSuggestions
{
    internal sealed record NameList(string[] FirstNames, string[] LastNames, string[]? AdditionalNames = null);

    private static readonly Lazy<Dictionary<string, NameList>> Names = new(() =>
        CatalogJson.Read("CharacterNames.json", CatalogContext.Default.CharacterNames));

    public static bool CanSuggestName(string origin, string culture, bool advanced) =>
        OriginPool(origin) is { } pool && Names.Value.ContainsKey(pool);

    internal sealed record Part(string Label, string Value, bool Locked = false)
    {
        public override string ToString() => Label switch
        {
            "Nickname" => $"“{Value}”",
            "House" => $"of House {Value}",
            _ => Value
        };
    }

    public static string SuggestName(string origin, string culture, bool advanced) =>
        string.Join(" ", SuggestParts(origin, culture, advanced, []).Select(p => p.ToString()));

    internal static Part[] SuggestParts(string origin, string culture, bool advanced, Part[] previous)
    {
        if (OriginPool(origin) is not { } personalKey || !Names.Value.TryGetValue(personalKey, out var personal))
            return [];

        // A culture can supply a family or clan name while the given name reflects the heritage.
        var familyKey = advanced ? CulturePool(culture) ?? personalKey : personalKey;
        var family = Names.Value.GetValueOrDefault(familyKey) ?? personal;
        // Keep multi-word names intact and lock by role, even when the clan comes first.
        Part Roll(string label, string[] pool)
        {
            var old = previous.FirstOrDefault(p => p.Label == label);
            if (old?.Locked == true) return old;
            var options = pool.Where(value => value != old?.Value).ToArray();
            return options.Length == 0 ? new(label, pool[0]) : new(label, options[Random.Shared.Next(options.Length)]);
        }

        var first = Roll("First name", personal.FirstNames);
        var last = Roll("Surname", family.LastNames);
        var nickname = personal.AdditionalNames is { Length: > 0 } names ? Roll("Nickname", names) : null;
        return personalKey switch
        {
            "Dragonborn" when familyKey == "Dragonborn" && nickname != null =>
                [Roll("Clan", family.LastNames), first, nickname],
            "Dragonborn" or "Gnome" when nickname != null => [first, last, nickname],
            "Drow" when familyKey == "Drow" => [first, Roll("House", family.LastNames)],
            "Tiefling" when nickname != null && (nickname.Locked || !last.Locked && Random.Shared.Next(2) == 0)
                => [first, nickname],
            _ => [first, last]
        };
    }

    private static string? OriginPool(string origin) => origin switch
    {
        "Dragonborn" => "Dragonborn",
        "Dwarf (Duergar)" => "Duergar",
        "Dwarf" or "Dwarf (Hill)" or "Dwarf (Mountain)" => "Dwarf",
        "Elf (Drow)" => "Drow",
        "Elf" or "Elf (High)" or "Elf (Wood)" or "Elf (Sea)" or "Elf (Eladrin)" or "Elf (Shadar-kai)"
            or "Half-Elf" or "Half-Elf (Variant)" => "Elf",
        "Gnome" or "Gnome (Forest)" or "Gnome (Rock)" or "Gnome (Deep)" => "Gnome",
        "Halfling" or "Halfling (Lightfoot)" or "Halfling (Stout)" or "Halfling (Ghostwise)" => "Halfling",
        "Orc" or "Half-Orc" => "Orc",
        "Human" or "Human (Variant)" or "Custom Lineage" => "Human",
        "Githyanki" or "Githzerai" or "Warforged" or "Planetouched" => origin,
        "Tiefling" => "Tiefling",
        _ when origin.StartsWith("Tiefling (", StringComparison.Ordinal) => "Tiefling",
        _ => null
    };

    private static string? CulturePool(string culture) => culture switch
    {
        "Dragonbound" or "Dragoncult" => "Dragonborn",
        "Deep Dwarf" => "Duergar",
        "Hill Dwarf" or "Mountain Dwarf" or "Stoneworthy" => "Dwarf",
        "High Elf" or "Wood Elf" or "Eladrin" => "Elf",
        "Shadow Elf" => "Drow",
        "Deep Gnome" or "Forest Gnome" or "Tinker Gnome" => "Gnome",
        "Kithbáin Halfling" or "Mustbairn Halfling" or "Stout Halfling" or "Tunnel Halfling" => "Halfling",
        "Stoic Orc" or "Warhordling" => "Orc",
        "Caravanner" or "Circusfolk" or "Itinerant" or "Nomad" => "Caravan",
        "Imperial" or "Collegiate" => "Court",
        "Steamforged" => "Workshop",
        "Wildling" or "Lone Wanderer" or "Settler" => "Wild",
        _ => null
    };
}
