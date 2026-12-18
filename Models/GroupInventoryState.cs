using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record GroupItem(string Name, int Quantity, ItemDefinition? Definition = null,
    string? Notes = null, bool Consumable = false, bool RequiresAttunement = false, int SpentCharges = 0)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int ChargeCapacity { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int>? SpellUses { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? RewardUnitValue { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? ListedUnitValue { get; init; }
}

public sealed record GroupInventoryState(GroupItem[] Items, CoinPurse Coins, string? PartyName = null)
{
    // Encounter rewards are staged separately from spendable party inventory.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GroupItem[]? PendingLoot { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CoinPurse? PendingCoins { get; init; }

    // Retain the last stop signal even after a new initiative lobby opens.
    public Guid? CombatEndId { get; init; }
    public Guid? JournalId { get; init; }
    public InitiativeOrder? Initiative { get; init; }
    internal static GroupInventoryState Empty => new([], new());
}

[JsonSerializable(typeof(GroupInventoryState))]
internal sealed partial class GroupInventoryJsonContext : JsonSerializerContext;
