namespace DndCharacterSheet;

internal static class ClassFeatureDetails
{
    private static readonly Lazy<Dictionary<string, Dictionary<string, string>>> Details = new(() =>
        CatalogJson.Read("ClassFeatureDetails.json", CatalogContext.Default.ClassFeatures));

    internal static ChoiceInfo? Find(bool advanced, string className, string name)
    {
        var useGuide = advanced && className != "Artificer";
        var key = useGuide ? "A5E " + className : className;
        if (!Details.Value.TryGetValue(key, out var entries) || !entries.TryGetValue(name, out var text))
            return null;

        var source = useGuide ? "Level Up: Adventurer’s Guide" :
            className == "Artificer" ? "Tasha’s Cauldron of Everything" : "Player’s Handbook (2014)";
        var parts = text.Split("\n\nAdventurer’s Guide · ", 2);
        return new(name, parts[0], [], parts.Length == 2 ? $"{source} · {parts[1]}" : source);
    }
}
