using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

internal static class CharacterNameSuggestions
{
    internal sealed record NameList(string[] FirstNames, string[] LastNames, string[]? AdditionalNames = null);

    private static readonly Lazy<Dictionary<string, NameList>> Names = new(() =>
    {
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("CharacterNames.json")
            ?? throw new InvalidOperationException("Character name pools are missing.");
        return JsonSerializer.Deserialize(resource, CharacterNamesJsonContext.Default.NameLists) ?? [];
    });

    public static bool CanSuggestName(string origin, string culture, bool advanced) =>
        OriginPool(origin) is { } pool && Names.Value.ContainsKey(pool);

    public static string SuggestName(string origin, string culture, bool advanced)
    {
        if (OriginPool(origin) is not { } personalKey || !Names.Value.TryGetValue(personalKey, out var personal))
            return "";

        // A culture can supply a family or clan name while the given name reflects the heritage.
        var familyKey = advanced ? CulturePool(culture) ?? personalKey : personalKey;
        var family = Names.Value.GetValueOrDefault(familyKey) ?? personal;
        var firstName = Pick(personal.FirstNames);
        var lastName = Pick(family.LastNames);
        var additional = personal.AdditionalNames is { Length: > 0 } names ? Pick(names) : "";
        return personalKey switch
        {
            "Dragonborn" when familyKey == "Dragonborn" => $"{lastName} {firstName} “{additional}”",
            "Dragonborn" => $"{firstName} {lastName} “{additional}”",
            "Gnome" => $"{firstName} {lastName} “{additional}”",
            "Drow" when familyKey == "Drow" => $"{firstName} of House {lastName}",
            "Tiefling" when Random.Shared.Next(2) == 0 => $"{firstName} “{additional}”",
            _ => $"{firstName} {lastName}"
        };
    }

    private static string Pick(string[] names) => names[Random.Shared.Next(names.Length)];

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

[JsonSerializable(typeof(Dictionary<string, CharacterNameSuggestions.NameList>), TypeInfoPropertyName = "NameLists")]
internal partial class CharacterNamesJsonContext : JsonSerializerContext;
