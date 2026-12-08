using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DndCharacterSheet;

internal static class LevelFeatureCatalog
{
    private static readonly Lazy<Dictionary<string, string[]>> Advanced = new(() => Load("AdvancedLevelFeatures.json"));
    private static readonly Lazy<Dictionary<string, string[]>> Legacy = new(() => Load("LegacyLevelFeatures.json"));

    internal static string[] For(bool advanced, string name, int level)
    {
        var table = (advanced && name != "Artificer" ? Advanced : Legacy).Value;
        return table.TryGetValue(name, out var features) && level >= 1 && level <= features.Length
            ? features[level - 1].Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];
    }

    private static Dictionary<string, string[]> Load(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file);
        return stream is null ? [] : JsonSerializer.Deserialize(stream, LevelFeatureJsonContext.Default.Classes) ?? [];
    }
}

[JsonSerializable(typeof(Dictionary<string, string[]>), TypeInfoPropertyName = "Classes")]
internal partial class LevelFeatureJsonContext : JsonSerializerContext;
