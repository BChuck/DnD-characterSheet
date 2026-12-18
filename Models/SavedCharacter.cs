using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record SavedCharacter(int Version, Guid Id, DateTimeOffset SavedAt,
    CharacterReviewData Sheet, string WornArmor, string WieldedShield, PlayState? Play = null, GearState? Gear = null,
    PlayNote[]? Notes = null, string? Portrait = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AreaSave? PendingSave { get; init; }
    public bool SharePartyStatus { get; init; }
    public CustomReminder[]? Reminders { get; init; }
    public PlayEvent[]? RecentActivity { get; init; }
    public string[]? PinnedFeatures { get; init; }
}

public sealed record PlayEvent(DateTimeOffset At, string Message, int HpChange)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FromDm { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AreaResult { get; init; }
}

public sealed record PlayNote(string Kind, string Title, string Text, string[][] Rows);

[JsonSerializable(typeof(SavedCharacter))]
internal sealed partial class SavedCharacterJsonContext : JsonSerializerContext;
