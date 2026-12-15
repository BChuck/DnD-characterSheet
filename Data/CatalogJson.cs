using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace DndCharacterSheet;

// Bundled reference data only. Player saves and backups go through CharacterStore.
// Use generated type metadata so release builds can trim unused code safely.
internal static class CatalogJson
{
    internal static T Read<T>(string file, JsonTypeInfo<T> type)
    {
        using var stream = typeof(CatalogJson).Assembly.GetManifestResourceStream(file)
            ?? throw new InvalidOperationException($"Missing embedded catalog Data/{file}.");
        return JsonSerializer.Deserialize(stream, type)
            ?? throw new JsonException($"Data/{file} must contain a catalog, not null.");
    }
}

// These are the JSON shapes used by the reference books. Both level tables use LevelFeatures.
[JsonSerializable(typeof(CreaturePreset[]), TypeInfoPropertyName = "CreatureForms")]
[JsonSerializable(typeof(Dictionary<string, CharacterNameSuggestions.NameList>), TypeInfoPropertyName = "CharacterNames")]
[JsonSerializable(typeof(Dictionary<string, Dictionary<string, string>>), TypeInfoPropertyName = "ClassFeatures")]
[JsonSerializable(typeof(Dictionary<string, string[]>), TypeInfoPropertyName = "LevelFeatures")]
[JsonSerializable(typeof(FeatCatalog.Feat[]), TypeInfoPropertyName = "Feats")]
[JsonSerializable(typeof(SpellDetails.Entry), TypeInfoPropertyName = "SpellEntry")]
[JsonSerializable(typeof(SubclassProgression.Entry), TypeInfoPropertyName = "SubclassEntry")]
[JsonSerializable(typeof(SpellDetails.Entry[]), TypeInfoPropertyName = "Spells")]
[JsonSerializable(typeof(StoreItem[]), TypeInfoPropertyName = "StoreItems")]
[JsonSerializable(typeof(SubclassProgression.Entry[]), TypeInfoPropertyName = "Subclasses")]
internal sealed partial class CatalogContext : JsonSerializerContext;
