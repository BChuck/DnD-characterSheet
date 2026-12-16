using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record GroupItem(string Name, int Quantity, ItemDefinition? Definition = null,
    string? Notes = null, bool Consumable = false, bool RequiresAttunement = false, int SpentCharges = 0)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int ChargeCapacity { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int>? SpellUses { get; init; }
}

public sealed record GroupInventoryState(GroupItem[] Items, CoinPurse Coins, string? PartyName = null)
{
    // Retain the last stop signal even after a new initiative lobby opens.
    public Guid? CombatEndId { get; init; }
    public InitiativeOrder? Initiative { get; init; }
    internal static GroupInventoryState Empty => new([], new());
}

[JsonSerializable(typeof(GroupInventoryState))]
internal sealed partial class GroupInventoryJsonContext : JsonSerializerContext;
