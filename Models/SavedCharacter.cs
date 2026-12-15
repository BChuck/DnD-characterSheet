using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record SavedCharacter(int Version, Guid Id, DateTimeOffset SavedAt,
    CharacterReviewData Sheet, string WornArmor, string WieldedShield, PlayState? Play = null, GearState? Gear = null,
    PlayNote[]? Notes = null, string? Portrait = null);

public sealed record PlayNote(string Kind, string Title, string Text, string[][] Rows);

[JsonSerializable(typeof(SavedCharacter))]
internal sealed partial class SavedCharacterJsonContext : JsonSerializerContext;
