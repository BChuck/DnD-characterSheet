using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

internal static class SpellDetails
{
    internal sealed record Entry(string Name, string Book, int Page, string[] Facts, string Description, ClassAccess[]? ClassAccess = null);
    internal sealed record ClassAccess(string Sourcebook, int Level, string[] Classes);
    private static readonly Lazy<ILookup<string, Entry>> Entries = new(Load);

    private static readonly Lazy<ILookup<(string Class, string Sourcebook), (string Name, int Level)>> ClassLists =
        new(() => Entries.Value.SelectMany(group => group)
            .SelectMany(entry => (entry.ClassAccess ?? []).SelectMany(access =>
                access.Classes.Select(className => (Class: className, access.Sourcebook, entry.Name, access.Level))))
            .ToLookup(access => (access.Class, access.Sourcebook), access => (access.Name, access.Level)));

    internal static IEnumerable<(string Name, int Level)> ForClass(string className, string sourcebook) =>
        ClassLists.Value[(className, sourcebook)];

    internal static string SourceName(string sourcebook) => sourcebook switch
    {
        "A5E" => "Adventurer’s Guide",
        "TCE" => "Tasha’s",
        "XGE" => "Xanathar’s",
        "SCAG" => "Sword Coast",
        _ => "2014 Player’s Handbook"
    };

    private static readonly (string Legacy, string Advanced)[] RenamedSpells =
    [
        ("Bigby's Hand", "Arcane Hand"),
        ("Drawmij's Instant Summons", "Instant Summons"),
        ("Leomund's Secret Chest", "Secret Chest"),
        ("Leomund's Tiny Hut", "Tiny Hut"),
        ("Mordenkainen's Faithful Hound", "Faithful Hound"),
        ("Mordenkainen's Magnificent Mansion", "Magnificent Mansion"),
        ("Mordenkainen's Private Sanctum", "Private Sanctum"),
        ("Mordenkainen's Sword", "Arcane Sword"),
        ("Nystul's Magic Aura", "Arcanist's Magic Aura"),
        ("Otiluke's Freezing Sphere", "Freezing Sphere"),
        ("Otiluke's Resilient Sphere", "Resilient Sphere"),
        ("Otto's Irresistible Dance", "Irresistible Dance"),
        ("Rary's Telepathic Bond", "Telepathic Bond"),
        ("Tasha's Hideous Laughter", "Hideous Laughter"),
        ("Tenser's Floating Disk", "Floating Disk")
    ];

    internal static ChoiceInfo For(string name, SpellCatalog.Spell? spell, bool advanced, HashSet<string> books)
    {
        var renamed = RenamedSpells.FirstOrDefault(pair =>
            string.Equals(pair.Legacy, name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(pair.Advanced, name, StringComparison.OrdinalIgnoreCase));
        var advancedEntry = Find(renamed.Advanced ?? name, "A5E");
        var legacyName = renamed.Legacy ?? name;
        var legacyEntry = (spell?.Source switch
        {
            "Tasha’s" => Find(legacyName, "TCE"),
            "Xanathar’s" => Find(legacyName, "XGE"),
            "Sword Coast" => Find(legacyName, "SCAG"),
            _ => null
        }) ?? Find(legacyName, "PHB")
            ?? (books.Contains("tashas") ? Find(legacyName, "TCE") : null)
            ?? (books.Contains("xanathars") ? Find(legacyName, "XGE") : null)
            ?? (books.Contains("sword-coast") ? Find(legacyName, "SCAG") : null);

        if (legacyEntry is not null && advancedEntry is not null)
        {
            var versions = new SpellVersions(Describe(legacyEntry), Describe(advancedEntry), advanced);
            return (advanced ? versions.Advanced : versions.Legacy) with { Versions = versions };
        }

        if ((advancedEntry ?? legacyEntry) is { } available)
            return Describe(available);

        var source = spell?.Source ?? (advanced ? "Adventurer’s Guide" : "2014 Player’s Handbook");
        return new(name, "A detailed spell entry is unavailable for this version.",
            spell is null ? [] : [spell.Level == 0 ? "Cantrip" : $"Level {spell.Level}"], source,
            source == "Adventurer’s Guide" ? "https://a5e.tools/rules/adventurers-guide" : null);
    }

    internal static int? LevelFor(string name, bool advanced, HashSet<string> books) =>
        CharacterOptions.AvailableClasses(advanced, books).SelectMany(option => SpellCatalog.For(option.DisplayName(advanced), advanced, books))
            .FirstOrDefault(spell => spell.Name == name)?.Level;

    internal static IEnumerable<string> NamesFor(bool advanced, HashSet<string> books) => Entries.Value
        .Where(group => group.Any(entry => entry.Book == (advanced ? "A5E" : "PHB") || entry.Book switch
        {
            "TCE" => books.Contains("tashas"),
            "XGE" => books.Contains("xanathars"),
            "SCAG" => books.Contains("sword-coast"),
            _ => false
        })).Select(group => group.Key);

    internal static bool HasName(string name) => Entries.Value.Contains(name);

    private static Entry? Find(string name, string book) =>
        Entries.Value[name].FirstOrDefault(candidate => candidate.Book == book);

    private static ChoiceInfo Describe(Entry entry)
    {
        var title = entry.Book switch
        {
            "A5E" => "Level Up: Advanced 5e Adventurer’s Guide",
            "TCE" => "Tasha’s Cauldron of Everything",
            "XGE" => "Xanathar’s Guide to Everything",
            "SCAG" => "Sword Coast Adventurer’s Guide",
            _ => "Player’s Handbook (2014)"
        };
        var access = (entry.ClassAccess ?? [])
            .Select(rule => $"Base class access ({SourceName(rule.Sourcebook)}): {string.Join(", ", rule.Classes)}");
        return new(entry.Name, entry.Description, entry.Facts.Concat(access).ToArray(), $"{title} · PDF page {entry.Page}");
    }

    private static ILookup<string, Entry> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SpellDetails.json");
        var entries = stream is null ? [] : JsonSerializer.Deserialize(stream, SpellDetailsJsonContext.Default.Entries) ?? [];
        return entries.ToLookup(entry => entry.Name, StringComparer.OrdinalIgnoreCase);
    }
}

[JsonSerializable(typeof(SpellDetails.Entry[]), TypeInfoPropertyName = "Entries")]
internal partial class SpellDetailsJsonContext : JsonSerializerContext;