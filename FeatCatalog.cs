using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

internal static class FeatCatalog
{
    internal sealed record Feat(string Name, string Book, int Page, string Text, string? Requirement = null);
    private static readonly Lazy<Feat[]> Entries = new(Load);

    internal static IEnumerable<Feat> For(bool advanced, HashSet<string> books) =>
        Entries.Value.Where(feat => feat.Book switch
        {
            "PHB" => !advanced,
            "A5E" => advanced,
            "TCE" => books.Contains("tashas"),
            "XGE" => books.Contains("xanathars"),
            "SCAG" => books.Contains("sword-coast"),
            "MTF" => books.Contains("mordenkainens"),
            _ => false
        }).DistinctBy(feat => feat.Name).OrderBy(feat => feat.Name);

    internal static ChoiceInfo Describe(Feat feat)
    {
        var source = feat.Book switch
        {
            "A5E" => "Level Up: Advanced 5e Adventurer’s Guide",
            "TCE" => "Tasha’s Cauldron of Everything",
            "XGE" => "Xanathar’s Guide to Everything",
            "SCAG" => "Sword Coast Adventurer’s Guide",
            "MTF" => "Mordenkainen’s Tome of Foes",
            _ => "Player’s Handbook (2014)"
        };
        var paragraphs = feat.Text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        var benefits = paragraphs.Where(p => p.StartsWith("•")).Select(p => p.TrimStart('•', ' ')).ToList();
        if (feat.Requirement is { } requirement)
            benefits.Insert(0, $"Prerequisite: {requirement}");
        var description = string.Join("\n\n", paragraphs.Where(p => !p.StartsWith("•")));
        var pageLabel = feat.Book == "MTF" ? "PDF page" : "p.";
        return new(feat.Name, description, benefits.ToArray(), $"{source} · {pageLabel} {feat.Page}");
    }

    private static Feat[] Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FeatDetails.json");
        return stream is null ? [] : JsonSerializer.Deserialize(stream, FeatJsonContext.Default.Feats) ?? [];
    }
}

[JsonSerializable(typeof(FeatCatalog.Feat[]), TypeInfoPropertyName = "Feats")]
internal partial class FeatJsonContext : JsonSerializerContext;
