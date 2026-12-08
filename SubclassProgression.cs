using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

internal static class SubclassProgression
{
    internal sealed record Entry(string Class, string Archetype, string Source, Milestone[] Features);
    internal sealed record Milestone(int Level, string Name, string? Description = null, int? Page = null);

    private static readonly Lazy<Dictionary<string, Entry>> Entries = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SubclassProgression.json");
        return stream is null ? [] :
            (JsonSerializer.Deserialize(stream, SubclassProgressionContext.Default.Entries) ?? [])
            .ToDictionary(entry => entry.Archetype, StringComparer.Ordinal);
    });

    internal static IEnumerable<SubclassFeatureRules.Grant> For(bool advanced, PlayedClass characterClass)
    {
        if (!Entries.Value.TryGetValue(characterClass.Archetype, out var entry))
            yield break;

        var options = CharacterOptions.Classes.FirstOrDefault(option => option.Name == entry.Class || option.AdvancedName == entry.Class);
        if (options?.DisplayName(advanced) != characterClass.Name ||
            (!advanced && entry.Source == "Level Up Adventurer’s Guide"))
            yield break;

        foreach (var milestone in entry.Features.Where(feature => feature.Level <= characterClass.Level))
        {
            var source = milestone.Page is { } page ? $"{entry.Source} · p. {page}" : entry.Source;
            yield return new(new(milestone.Name, milestone.Level,
                milestone.Description ?? $"{entry.Archetype} grants this feature at class level {milestone.Level}. See the subclass rules in the sourcebook.",
                [$"{entry.Archetype} · class level {milestone.Level}"]), characterClass.Level, source, false);
        }
    }

    internal static bool IsPlaceholder(string name) => name is "Archetype Feature" or "Archetype feature" or
        "Path feature" or "Tradition Feature" or "Tradition feature" or "Way Feature" or "Way feature" or
        "Sacred Oath Feature" or "Sacred Oath feature" or "Monastic Tradition feature" or "Otherworldly Patron feature" ||
        name.EndsWith(" Archetype Feature", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(" College feature", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(" Tradition feature", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(" Circle feature", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(" Domain feature", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Roguish Archetype feature", StringComparison.OrdinalIgnoreCase);
}

[JsonSerializable(typeof(SubclassProgression.Entry[]), TypeInfoPropertyName = "Entries")]
internal partial class SubclassProgressionContext : JsonSerializerContext;
