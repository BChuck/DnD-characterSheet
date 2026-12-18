namespace DndCharacterSheet;

internal static class EncounterRewards
{
    // The dashboard polls every few seconds. Index prices once, loading spells only for scrolls.
    private static readonly Lazy<Dictionary<string, decimal?>> Legacy = new(() => Prices(false));
    private static readonly Lazy<Dictionary<string, decimal?>> Advanced = new(() => Prices(true));
    private static readonly Lazy<Dictionary<string, decimal?>> LegacyScrolls = new(() => Prices(false, true));
    private static readonly Lazy<Dictionary<string, decimal?>> AdvancedScrolls = new(() => Prices(true, true));

    private static Dictionary<string, decimal?> Prices(bool advanced, bool scrolls = false)
    {
        var stock = scrolls
            ? SpellShopStock.Scrolls(advanced, ReferenceScope.Sourcebooks.Select(book => book.Id).ToHashSet())
            : StandardStoreStock.For(advanced).Concat(SpellShopStock.Reagents());
        return stock.ToDictionary(item => item.Name, item => item.Price, StringComparer.OrdinalIgnoreCase);
    }

    internal static decimal? UnitValue(string name, bool advanced, ItemAppraisal? appraisal) =>
        appraisal?.UnitValue ?? ListedValue(name, advanced);

    internal static decimal? ListedValue(string name, bool advanced)
    {
        if (name.StartsWith("Spell Scroll: ", StringComparison.OrdinalIgnoreCase))
            return (advanced ? AdvancedScrolls : LegacyScrolls).Value.GetValueOrDefault(name);
        if (StoreCatalog.FindMagicItem(name) is {} magic) return magic.Price;
        return (advanced ? Advanced : Legacy).Value.GetValueOrDefault(name)
            ?? (advanced ? Legacy : Advanced).Value.GetValueOrDefault(name);
    }

    // Build the entire replacement before committing. A conflict leaves both lists untouched.
    internal static GroupInventoryState Transfer(GroupInventoryState group, bool advanced = false)
    {
        var items = group.Items.ToList();
        foreach (var reward in group.PendingLoot ?? [])
        {
            var valued = reward with { ListedUnitValue = ListedValue(reward.Name, advanced) };
            var index = items.FindIndex(item => item.Name.Equals(reward.Name, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                items.Add(valued);
                continue;
            }

            var owned = items[index];
            if (!ItemEffectRules.SameDefinition(owned.Definition, reward.Definition) ||
                owned.Consumable != reward.Consumable || owned.RequiresAttunement != reward.RequiresAttunement ||
                owned.Notes != reward.Notes || owned.SpentCharges != 0 || owned.SpellUses?.Count > 0 ||
                owned.ChargeCapacity != reward.ChargeCapacity)
                throw new InvalidOperationException($"{reward.Name} already exists with different properties or spent charges. Queue it under a distinct name.");
            items[index] = InventoryTransfer.MergeAppraisal(owned, valued) with { Quantity = checked(owned.Quantity + reward.Quantity) };
        }
        var coins = group.Coins;
        if (group.PendingCoins is {} rewardCoins)
        {
            foreach (var denomination in Enum.GetValues<CoinDenomination>())
            {
                var amount = rewardCoins.Count(denomination);
                if (amount < 0 || amount != decimal.Truncate(amount))
                    throw new InvalidOperationException("Queue only whole, nonnegative coin amounts.");
                coins = coins.Adjust(denomination, checked((long)amount));
            }
        }
        return group with { Items = items.ToArray(), Coins = coins, PendingLoot = null, PendingCoins = null };
    }
}
