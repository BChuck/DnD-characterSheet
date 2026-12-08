namespace DndCharacterSheet;

internal static class InventoryTransfer
{
    internal static (SavedCharacter Character, GroupInventoryState Group) Move(
        SavedCharacter character, GroupInventoryState group, string name, int quantity, bool toGroup)
    {
        if (quantity < 1)
            throw new InvalidOperationException("Choose a quantity to move.");

        var groupItem = group.Items.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        var personalItems = character.Sheet.Equipment.Items;
        var personalName = personalItems.FirstOrDefault(item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
        var personal = personalName is null ? null : Describe(character, personalName);

        var source = toGroup ? personal : groupItem;
        var target = toGroup ? groupItem : personal;
        if (source is null || source.Quantity < quantity)
            throw new InvalidOperationException("That quantity is no longer available.");
        if (source.SpentCharges > 0 && source.Quantity != quantity)
            throw new InvalidOperationException("Move the whole stack to keep its spent charges together.");

        if (target is not null && !Matches(source, target))
            throw new InvalidOperationException("The destination already has an item with this name and different properties or charges.");
        if (target is not null && quantity > int.MaxValue - target.Quantity)
            throw new InvalidOperationException("The destination quantity is too large.");

        if (toGroup)
        {
            var moved = GearRules.RemoveItems(character, source.Name, quantity)!;
            if (source.Quantity == quantity && moved.Gear is { } fromGear)
                moved = moved with { Gear = fromGear with
                {
                    Consumables = SetFlag(fromGear.Consumables, source.Name, false),
                    RequiresAttunement = SetFlag(fromGear.RequiresAttunement, source.Name, false),
                    OneHandedExceptions = SetFlag(fromGear.OneHandedExceptions, source.Name, false),
                    ItemNotes = fromGear.ItemNotes?.Where(entry => entry.Key != source.Name).ToDictionary()
                } };
            return (moved, SetGroupItem(group, groupItem, source with
            {
                Name = groupItem?.Name ?? source.Name, Quantity = (groupItem?.Quantity ?? 0) + quantity
            }));
        }

        // Personal inventory stores each copy separately.
        if (quantity > 9999)
            throw new InvalidOperationException("Move up to 9,999 items to a character at a time.");

        var destinationName = personalName ?? source.Name;
        var equipment = character.Sheet.Equipment;
        if (personal is null && source.Definition is not null)
            equipment = equipment with
            {
                Definitions = new Dictionary<string, ItemDefinition>(equipment.Definitions ?? []) { [destinationName] = source.Definition }
            };

        var gear = GearState.From(character);
        if (personal is null)
        {
            var notes = new Dictionary<string, string>(gear.ItemNotes ?? []);
            if (source.Notes is null)
                notes.Remove(destinationName);
            else
                notes[destinationName] = source.Notes;
            gear = gear with
            {
                ItemNotes = notes,
                RequiresAttunement = SetFlag(gear.RequiresAttunement, destinationName, source.RequiresAttunement),
                Consumables = SetFlag(gear.Consumables, destinationName, source.Consumable),
                OneHandedExceptions = SetFlag(gear.OneHandedExceptions, destinationName, false)
            };
        }
        var play = character.Play;
        if (source.SpentCharges > 0)
        {
            play ??= PlayState.Start(character.Sheet);
            play = play with { Uses = new(play.Uses) { [EquipmentItems.ChargeKey(destinationName)] = source.SpentCharges } };
        }

        equipment = equipment with { Items = [.. personalItems, .. Enumerable.Repeat(destinationName, quantity)] };
        return (character with { Sheet = character.Sheet with { Equipment = equipment }, Gear = gear, Play = play },
            SetGroupItem(group, groupItem, source with { Quantity = source.Quantity - quantity }));
    }

    internal static GroupInventoryState AddToGroup(GroupInventoryState group, GroupItem item)
    {
        var previous = group.Items.FirstOrDefault(candidate => candidate.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase));
        if (previous is null)
            return SetGroupItem(group, null, item);
        if (!Matches(item, previous))
            throw new InvalidOperationException("The group inventory already has an item with this name and different properties or charges.");
        if (item.Quantity > int.MaxValue - previous.Quantity)
            throw new InvalidOperationException("The destination quantity is too large.");
        return SetGroupItem(group, previous, previous with { Quantity = previous.Quantity + item.Quantity });
    }

    internal static GroupItem Describe(SavedCharacter character, string name)
    {
        var gear = GearState.From(character);
        var definition = character.Sheet.Equipment.Definitions?.GetValueOrDefault(name);
        var preset = EquipmentItems.Preset(character.Sheet.Advanced, name) ?? new ItemDefinition(ItemKind.Gear);
        var naturallyConsumable = preset.Consumable || GearRules.UsuallyConsumable(name) || GearRules.HealingDice(name) is not null;
        var naturallyAttunable = preset.Attunement || GearRules.UsuallyAttunable(name);
        definition = EquipmentItems.CustomDefinition(character.Sheet.Advanced, name, definition);
        return new(name, character.Sheet.Equipment.Items.Count(item => item == name),
            definition, gear.ItemNotes?.GetValueOrDefault(name),
            gear.Consumables.Contains(name) && !(definition?.Consumable == true || naturallyConsumable),
            gear.RequiresAttunement.Contains(name) && !(definition?.Attunement == true || naturallyAttunable),
            character.Play?.Uses.GetValueOrDefault(EquipmentItems.ChargeKey(name)) ?? 0);
    }

    private static bool Matches(GroupItem first, GroupItem second) =>
        first with { Name = second.Name, Quantity = second.Quantity } == second;

    private static string[] SetFlag(string[] names, string name, bool enabled) =>
        enabled ? names.Append(name).Distinct().ToArray() : names.Where(item => item != name).ToArray();

    private static GroupInventoryState SetGroupItem(GroupInventoryState group, GroupItem? previous, GroupItem next) =>
        group with
        {
            Items = previous is null ? [.. group.Items, next] : next.Quantity == 0
                ? group.Items.Where(item => item != previous).ToArray()
                : group.Items.Select(item => item == previous ? next : item).ToArray()
        };
}
