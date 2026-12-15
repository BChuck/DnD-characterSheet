namespace DndCharacterSheet;

internal static class LevelFeatureCatalog
{
    private static readonly Lazy<Dictionary<string, string[][]>> Advanced = new(() => Load("AdvancedLevelFeatures.json"));
    private static readonly Lazy<Dictionary<string, string[][]>> Legacy = new(() => Load("LegacyLevelFeatures.json"));

    internal static string[] For(bool advanced, string name, int level)
    {
        var table = (advanced && name != "Artificer" ? Advanced : Legacy).Value;
        return table.TryGetValue(name, out var features) && level >= 1 && level <= features.Length
            ? features[level - 1]
            : [];
    }

    private static Dictionary<string, string[][]> Load(string file)
    {
        // Split once when the ruleset is first used. The sheet looks up earlier levels
        // repeatedly to identify which class granted each multiclass feature.
        return CatalogJson.Read(file, CatalogContext.Default.LevelFeatures)
            .ToDictionary(entry => entry.Key, entry => entry.Value
                .Select(level => level.Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .ToArray());
    }
}
