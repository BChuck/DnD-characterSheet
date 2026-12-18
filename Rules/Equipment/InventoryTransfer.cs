namespace DndCharacterSheet;

internal static class InventoryTransfer
{
    internal static (SavedCharacter Character, GroupInventoryState Group) MoveCoins(
        SavedCharacter character, GroupInventoryState group, CoinDenomination coin, long amount, bool toGroup)
    {
        var equipment = character.Sheet.Equipment;
        var personal = equipment.Wallet;
        var source = toGroup ? personal : group.Coins;
        var destination = toGroup ? group.Coins : personal;
        if (!Enum.IsDefined(coin) || amount <= 0 || amount > source.Count(coin))
            throw new InvalidOperationException("Choose an available number of whole coins.");
        if (destination.Count(coin) > long.MaxValue - amount)
            throw new InvalidOperationException("The destination cannot hold that many coins.");

        var delta = toGroup ? -amount : amount;
        var updated = equipment.WithWallet(personal.Adjust(coin, delta));
        return (character with { Sheet = character.Sheet with { Equipment = updated } },
            group with { Coins = group.Coins.Adjust(coin, -delta) });
    }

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
        if ((source.SpentCharges > 0 || source.ChargeCapacity > 0 || source.SpellUses?.Count > 0) && source.Quantity != quantity)
            throw new InvalidOperationException("Move the whole stack to keep its charge history together.");

        if (target is not null && !Matches(source, target))
            throw new InvalidOperationException("The destination already has an item with this name and different properties or charges.");
        if (target is not null && quantity > int.MaxValue - target.Quantity)
            throw new InvalidOperationException("The destination quantity is too large.");

        var combined = target is null ? source : MergeAppraisal(target, source);
        if (toGroup)
        {
            var moved = GearRules.RemoveItems(character, source.Name, quantity) ??
                throw new InvalidOperationException($"Lift the curse on {source.Name} before moving it.");
            if (source.Quantity == quantity && moved.Gear is { } fromGear)
                moved = moved with { Gear = fromGear with
                {
                    Consumables = SetFlag(fromGear.Consumables, source.Name, false),
                    RequiresAttunement = SetFlag(fromGear.RequiresAttunement, source.Name, false),
                    OneHandedExceptions = SetFlag(fromGear.OneHandedExceptions, source.Name, false),
                    ItemNotes = fromGear.ItemNotes?.Where(entry => entry.Key != source.Name).ToDictionary()
                } };
            return (moved, SetGroupItem(group, groupItem, combined with
            {
                Name = groupItem?.Name ?? source.Name, Quantity = (groupItem?.Quantity ?? 0) + quantity
            }));
        }

        // Personal inventory stores each copy separately.
        if (quantity > 9999)
            throw new InvalidOperationException("Move up to 9,999 items to a character at a time.");

        var destinationName = personalName ?? source.Name;
        var equipment = character.Sheet.Equipment;
        var appraisal = Appraisal(combined);
        if (appraisal != null)
            equipment = equipment with
            {
                Appraisals = new Dictionary<string, ItemAppraisal>(equipment.Appraisals ?? []) { [destinationName] = appraisal }
            };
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
        if (source.SpentCharges > 0 || source.ChargeCapacity > 0 || source.SpellUses?.Count > 0)
        {
            play ??= PlayState.Start(character.Sheet);
            var uses = new Dictionary<string, int>(play.Uses) { [EquipmentItems.ChargeKey(destinationName)] = source.SpentCharges };
            if (source.ChargeCapacity > 0)
                uses[MagicItemCharges.CustomPoolKey(destinationName)] = source.ChargeCapacity;
            if (source.SpellUses is { } spellUses)
                foreach (var (pool, spent) in spellUses)
                    uses[ItemSpellRules.IndependentItemPrefix(destinationName) + pool] = spent;
            play = play with { Uses = uses };
        }

        equipment = equipment with { Items = [.. personalItems, .. Enumerable.Repeat(destinationName, quantity)] };
        return (character with { Sheet = character.Sheet with { Equipment = equipment }, Gear = gear, Play = play },
            SetGroupItem(group, groupItem, source with { Quantity = source.Quantity - quantity }));
    }

    // Return a single snapshot so a competing edit cannot credit coins without removing the items.
    internal static GroupInventoryState Sell(GroupInventoryState group, GroupItem item, int quantity, decimal unitPrice)
    {
        if (!group.Items.Contains(item) || quantity < 1 || quantity > item.Quantity)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitPrice is < 0 or > 999999999 || decimal.Round(unitPrice, 2) != unitPrice)
            throw new ArgumentOutOfRangeException(nameof(unitPrice));

        var remaining = SetGroupItem(group, item, item with { Quantity = item.Quantity - quantity });
        return remaining with { Coins = group.Coins.CreditGold(quantity * unitPrice) };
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
        return SetGroupItem(group, previous, MergeAppraisal(previous, item) with { Quantity = previous.Quantity + item.Quantity });
    }

    internal static GroupItem Describe(SavedCharacter character, string name)
    {
        var appraisal = character.Sheet.Equipment.Appraisals?.GetValueOrDefault(name);
        var gear = GearState.From(character);
        var definition = character.Sheet.Equipment.Definitions?.GetValueOrDefault(name);
        var preset = EquipmentItems.Preset(character.Sheet.Advanced, name) ?? new ItemDefinition(ItemKind.Gear);
        var naturallyConsumable = preset.Consumable || GearRules.UsuallyConsumable(name) || GearRules.HealingDice(name) is not null;
        var naturallyAttunable = preset.Attunement || GearRules.UsuallyAttunable(name);
        definition = EquipmentItems.CustomDefinition(character.Sheet.Advanced, name, definition);
        var prefix = ItemSpellRules.IndependentItemPrefix(name);
        var spellUses = character.Play?.Uses.Where(entry => entry.Value > 0 && entry.Key.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(entry => entry.Key[prefix.Length..], entry => entry.Value);
        return new GroupItem(name, character.Sheet.Equipment.Items.Count(item => item == name),
            definition, gear.ItemNotes?.GetValueOrDefault(name),
            gear.Consumables.Contains(name) && !(definition?.Consumable == true || naturallyConsumable),
            gear.RequiresAttunement.Contains(name) && !(definition?.Attunement == true || naturallyAttunable),
            character.Play?.Uses.GetValueOrDefault(EquipmentItems.ChargeKey(name)) ?? 0)
        {
            RewardUnitValue = appraisal is { FromDm: true } ? appraisal.UnitValue : null,
            ListedUnitValue = appraisal is { FromDm: false } ? appraisal.UnitValue : null,
            ChargeCapacity = character.Play?.Uses.GetValueOrDefault(MagicItemCharges.CustomPoolKey(name)) ?? 0,
            SpellUses = spellUses?.Count > 0 ? spellUses : null
        };
    }

    internal static ItemAppraisal? Appraisal(GroupItem item) =>
        item.RewardUnitValue is decimal dm ? new(dm, true) :
        item.ListedUnitValue is decimal listed ? new(listed, false) : null;

    // Inventories store one stack per name. Never silently discard a competing DM appraisal.
    internal static GroupItem MergeAppraisal(GroupItem owned, GroupItem incoming)
    {
        if (owned.RewardUnitValue is decimal current && incoming.RewardUnitValue is decimal next && current != next)
            throw new InvalidOperationException($"{owned.Name} has two different DM values ({CoinPurse.FormatPrice(current)} and {CoinPurse.FormatPrice(next)}). Keep the stacks separate or match the queued value.");
        return owned with
        {
            RewardUnitValue = owned.RewardUnitValue ?? incoming.RewardUnitValue,
            ListedUnitValue = owned.ListedUnitValue ?? incoming.ListedUnitValue
        };
    }

    private static bool Matches(GroupItem first, GroupItem second) =>
        first with { RewardUnitValue = second.RewardUnitValue, ListedUnitValue = second.ListedUnitValue, Name = second.Name, Quantity = second.Quantity, Definition = second.Definition, SpellUses = second.SpellUses } == second &&
        (first.SpellUses ?? []).OrderBy(entry => entry.Key).SequenceEqual((second.SpellUses ?? []).OrderBy(entry => entry.Key)) &&
        ItemEffectRules.SameDefinition(first.Definition, second.Definition);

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
