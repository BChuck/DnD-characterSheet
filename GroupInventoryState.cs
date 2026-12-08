using System.Text.Json.Serialization;

namespace DndCharacterSheet;

public sealed record GroupItem(string Name, int Quantity, ItemDefinition? Definition = null,
    string? Notes = null, bool Consumable = false, bool RequiresAttunement = false, int SpentCharges = 0);

public sealed record GroupInventoryState(GroupItem[] Items, CoinPurse Coins, string? PartyName = null)
{
    internal static GroupInventoryState Empty => new([], new());
}

[JsonSerializable(typeof(GroupInventoryState))]
internal sealed partial class GroupInventoryJsonContext : JsonSerializerContext;
