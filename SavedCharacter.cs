using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record SavedCharacter(int Version, Guid Id, DateTimeOffset SavedAt,
    CharacterReviewData Sheet, string WornArmor, string WieldedShield, PlayState? Play = null, GearState? Gear = null);

[JsonSerializable(typeof(SavedCharacter))]
internal sealed partial class SavedCharacterJsonContext : JsonSerializerContext;
