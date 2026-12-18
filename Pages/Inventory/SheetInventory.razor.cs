using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Inventory;

public partial class SheetInventory
{
    [Parameter] public RenderFragment? Proficiencies { get; set; }
    [Parameter] public RenderFragment? EquipmentWarning { get; set; }
    [Parameter, EditorRequired] public SavedCharacter Character { get; set; } = default!;
    [Parameter] public EventCallback<SavedCharacter> OnChange { get; set; }
    [Parameter] public Func<CoinDenomination, long, Task<string?>>? DepositCoins { get; set; }
    [Parameter] public Func<string, int, Task<string?>>? MoveToGroup { get; set; }

    private string? movingItem, moveError;
    private int? moveQuantity = 1;

    private CharacterReviewData Sheet => Character.Sheet;
    private GearState Gear => GearState.From(Character);
    private string inventorySearch = "", inventoryCategory = "";
    private bool MatchesFilter(string name) =>
        name.Contains(inventorySearch.Trim(), StringComparison.OrdinalIgnoreCase) &&
        (inventoryCategory == "" || InventoryFilter.Matches(inventoryCategory, name, Item(name), IsConsumable(name),
            RequiresAttunement(name), Equipped(name).Length > 0, Gear.Attuned.Contains(name)));

    private IGrouping<string, string>[] Items => Sheet.Equipment.Items.GroupBy(item => item).OrderBy(group => group.Key).ToArray();
    private string? openItem, dismissedItem, selectedInfo, sellItem, discardItem;
    private ElementReference inventoryList;
    private IJSObjectReference? inventoryWatch;
    private DotNetObjectReference<SheetInventory>? inventoryReference;
    private bool disposed;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            inventoryReference = DotNetObjectReference.Create(this);
            var watch = await JS.InvokeAsync<IJSObjectReference>("watchInventoryClickAway", inventoryList, inventoryReference);
            if (disposed)
                await DisposeWatch(watch);
            else
                inventoryWatch = watch;
        }
        catch (JSException error)
        {
            Console.Error.WriteLine($"Inventory click-away could not start: {error.Message}");
        }
    }

    [JSInvokable]
    public Task ClearItemSelection(string name) => InvokeAsync(() =>
    {
        if (disposed || openItem != name) return;
        openItem = null;
        StateHasChanged();
    });

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        try
        {
            if (inventoryWatch is not null)
                await DisposeWatch(inventoryWatch);
        }
        catch (JSException error)
        {
            Console.Error.WriteLine($"Inventory click-away cleanup failed: {error.Message}");
        }
        finally
        {
            inventoryReference?.Dispose();
        }
    }

    private static async ValueTask DisposeWatch(IJSObjectReference watch)
    {
        try { await watch.InvokeVoidAsync("dispose"); }
        finally { await watch.DisposeAsync(); }
    }

    private string status = "", itemNotes = "";
    private decimal? salePrice;
    private bool busy;
    private ActiveItemCurse? confirmCurse;

    private Task RecordCurse(string item, ItemCurse curse) =>
        Save(ItemCurseRules.Apply(Character, item, curse), $"Curse recorded for {item}.");

    private async Task LiftCurse(ActiveItemCurse entry)
    {
        if (confirmCurse == entry && ItemCurseRules.Active(Character.Play).Contains(entry) &&
            await Save(ItemCurseRules.Lift(Character, entry), $"Curse lifted for {entry.Item}."))
            confirmCurse = null;
    }
    private static string Value(ChangeEventArgs e) => e.Value?.ToString() ?? "";
    private static string[] SetFlag(string[] names, string name, bool enabled) => enabled
        ? names.Append(name).Distinct().ToArray() : names.Where(item => item != name).ToArray();

    private async Task<bool> Save(SavedCharacter update, string message)
    {
        if (busy) return false;
        if (ItemCurseRules.BlockedChange(Character, update) is { } blocked)
        {
            status = blocked;
            return false;
        }
        busy = true;
        try
        {
            await OnChange.InvokeAsync(update with { SavedAt = DateTimeOffset.UtcNow, WieldedShield = GearRules.Shield(update) });
            status = message;
            return true;
        }
        catch (Microsoft.JSInterop.JSException error)
        {
            status = error.Message == "The character sheet changed in another tab."
                ? "The inventory changed in another tab. Review the current inventory and try again."
                : "This change could not be saved. Try again.";
            return false;
        }
        finally { busy = false; }
    }

    private Task SaveCoins(CoinPurse coins) => Save(Character with
    {
        Sheet = Sheet with { Equipment = Sheet.Equipment.WithWallet(coins) }
    }, "Personal coins updated.");

    private Task SaveGear(GearState gear) => Save(Character with { Gear = gear }, "Equipment updated.");
    private ItemDefinition? Item(string name) => EquipmentItems.Find(Sheet, name);
    private string Worn(EquipmentSlot slot) => Gear.WornItems?.GetValueOrDefault(slot) ?? "";
    private bool CanHold(string name) => CharacterStats.IsWeapon(Sheet, name) || CharacterStats.IsShield(Sheet, name) ||
        Item(name) is { Kind: ItemKind.Focus or ItemKind.MagicItem, Slot: null, Consumable: false }
        || name.Contains("focus", StringComparison.OrdinalIgnoreCase) || name is "Torch" or "Lantern" or "Holy symbol (emblem)";
    private bool IsArmor(string name) => CharacterStats.OwnedArmor(Sheet).Any(armor => armor.Name == name);
    private bool IsConsumable(string name) => GearRules.IsConsumable(Character, name);
    private bool RequiresAttunement(string name) => EquipmentItems.RequiresAttunement(Character, name);
    private string Equipped(string name) => name == Character.WornArmor ? "Worn"
        : name == Gear.Right ? (Gear.TwoHanded ? "Both hands" : Gear.Left == name ? "Both hands (two items)" : "Right hand")
        : name == Gear.Left ? "Left hand"
        : Gear.WornItems?.FirstOrDefault(entry => entry.Value == name) is { Value: not null } worn
            ? EquipmentItems.SlotLabel(worn.Key) : "";
    private void ToggleItem(string name)
    {
        dismissedItem = openItem == name ? name : null;
        openItem = dismissedItem is null ? name : null;
    }

    private void ResetDismissed(string name)
    {
        if (dismissedItem == name) dismissedItem = null;
    }
    private void ToggleInfo(string name)
    {
        selectedInfo = selectedInfo == name ? null : name;
        itemNotes = Gear.ItemNotes?.GetValueOrDefault(name) ?? "";
    }

    private Task SaveNotes(string name)
    {
        var entries = new Dictionary<string, string>(Gear.ItemNotes ?? []);
        if (string.IsNullOrWhiteSpace(itemNotes))
            entries.Remove(name);
        else
            entries[name] = itemNotes.Trim();
        return SaveGear(Gear with { ItemNotes = entries });
    }

    private void BeginMove(string name)
    {
        movingItem = name;
        moveQuantity = 1;
        moveError = null;
        sellItem = discardItem = null;
    }

    private async Task ConfirmMoveAsync()
    {
        if (busy || movingItem is not { } name || moveQuantity is not > 0 || MoveToGroup is null)
            return;
        var available = Sheet.Equipment.Items.Count(item => item == name);
        if (moveQuantity > available)
            return;

        busy = true;
        try
        {
            moveError = await MoveToGroup(name, moveQuantity.Value);
            if (moveError is null)
            {
                status = $"Moved {moveQuantity.Value} × {name} to group inventory.";
                movingItem = null;
                if (moveQuantity == available && selectedInfo == name)
                    selectedInfo = null;
            }
        }
        finally
        {
            busy = false;
        }
    }

    private void OfferSale(string name)
    {
        sellItem = name;
        discardItem = null;
        // Seed only when opening the sale. Party refreshes must not reset a negotiated price.
        salePrice = EncounterRewards.UnitValue(name, Sheet.Advanced, Sheet.Equipment.Appraisals?.GetValueOrDefault(name));
    }

    private bool ValidSalePrice => salePrice is >= 0 and <= 999999999 &&
        decimal.Round(salePrice.Value, 2) == salePrice.Value;
    private Task SetGrip(bool both) => SaveGear(Gear with { TwoHanded = both, Left = both ? "" : Gear.Left });
    private Task GripLeft() => SaveGear(Gear with { Right = Gear.Left, Left = "", TwoHanded = true });
    private Task EquipArmor(string item) => Save(Character with { WornArmor = item }, item.Length == 0 ? "Armor removed." : $"{item} equipped.");
    private Task EquipHand(string item, bool right) => SaveGear(GearRules.Equip(Character, Gear, item, right));
    private string? attunementErrorItem;

    private Task ToggleEquipment(string name)
    {
        if (Equipped(name).Length > 0)
        {
            var gear = Gear;
            return Save(Character with
            {
                WornArmor = Character.WornArmor == name ? "" : Character.WornArmor,
                Gear = gear with
                {
                    Right = gear.Right == name ? "" : gear.Right,
                    Left = gear.Left == name ? "" : gear.Left,
                    TwoHanded = gear.Right != name && gear.TwoHanded,
                    WornItems = gear.WornItems?.Where(entry => entry.Value != name).ToDictionary()
                }
            }, $"{name} unequipped.");
        }
        if (IsArmor(name)) return EquipArmor(name);
        if (Item(name)?.Slot is not { } slot) return EquipHand(name, !CharacterStats.IsShield(Sheet, name));
        if (slot == EquipmentSlot.RingOne && Worn(slot).Length > 0 && Worn(slot) != name && Worn(EquipmentSlot.RingTwo).Length == 0)
            slot = EquipmentSlot.RingTwo;
        return EquipAccessory(slot, name);
    }

    private Task EquipAccessory(EquipmentSlot slot, string name)
    {
        var worn = new Dictionary<EquipmentSlot, string>(Gear.WornItems ?? []);
        if (name.Length == 0)
            worn.Remove(slot);
        else
        {
            if (!Sheet.Equipment.Items.Contains(name) || !EquipmentItems.Fits(Item(name)?.Slot, slot))
                return Task.CompletedTask;
            foreach (var previous in worn.Where(entry => entry.Value == name).Select(entry => entry.Key).ToArray())
                worn.Remove(previous);
            worn[slot] = name;
        }
        return SaveGear(Gear with { WornItems = worn });
    }
    private Task SetAttunementRequirement(string name, bool enabled) => SaveGear(Gear with
    {
        RequiresAttunement = SetFlag(Gear.RequiresAttunement, name, enabled),
        Attuned = enabled ? Gear.Attuned : SetFlag(Gear.Attuned, name, false)
    });
    private Task SetOneHandException(string name, bool enabled)
    {
        var gear = Gear with { OneHandedExceptions = SetFlag(Gear.OneHandedExceptions, name, enabled) };
        if (!enabled && (gear.Right == name || gear.Left == name))
            gear = GearRules.Equip(Character, gear, name, true);
        else if (enabled && gear.Right == name)
            gear = gear with { TwoHanded = false };
        return SaveGear(gear);
    }

    private Task ToggleAttunement(string name)
    {
        attunementErrorItem = null;
        var attuned = Gear.Attuned.Contains(name);
        if (!attuned && (!Sheet.Equipment.Items.Contains(name) || !RequiresAttunement(name)))
            return Task.CompletedTask;
        if (!attuned && Gear.Attuned.Length >= GearRules.AttunementLimit(Character))
        {
            attunementErrorItem = name;
            return Task.CompletedTask;
        }
        return SaveGear(Gear with { Attuned = SetFlag(Gear.Attuned, name, !attuned) });
    }

    private Task SetAttunementLimit(string value)
    {
        if (!int.TryParse(value, out var bonus) || bonus is < 0 or > 5)
            return Task.CompletedTask;
        var gear = Gear with { AttunementBonus = bonus };
        if (Gear.Attuned.Length > GearRules.AttunementLimit(Character with { Gear = gear }))
        {
            status = "End enough attunements before reducing the limit.";
            return Task.CompletedTask;
        }
        return SaveGear(gear);
    }

    private string ItemDetails(string name)
    {
        var details = new List<string> { ItemSummary(name) };
        if (Item(name) is { } item)
        {
            if (item.Weight is { } weight) details.Add($"{weight:0.##} lb.");
            if (item.Slot is { } slot) details.Add(EquipmentItems.SlotLabel(slot));
            if (item.Effects is { } effect) details.AddRange(EquipmentItems.EffectDescriptions(effect));
            if (item.Activation is { } activation)
            {
                var timing = activation.Timing == ItemActivationTiming.BonusAction ? "Bonus action" : activation.Timing.ToString();
                var used = Character.Play?.Uses.GetValueOrDefault(EquipmentItems.ChargeKey(name)) ?? 0;
                details.Add(activation.Charges > 0 ? $"{timing} · {Math.Max(0, activation.Charges - used)}/{activation.Charges} charges · {activation.Recharge}" : timing);
                details.Add(activation.Effect);
            }
            if (item.Description.Length > 0) details.Add(item.Description);
        }
        if (RequiresAttunement(name)) details.Add(Gear.Attuned.Contains(name) ? "Attuned" : "Requires attunement");
        if (Gear.ItemNotes?.GetValueOrDefault(name) is { } notes) details.Add(notes);
        return string.Join(" · ", details);
    }

    private string ItemSummary(string name)
    {
        var bonus = EquipmentItems.IsAttuned(Character, name) ? EquipmentItems.ProtectionBonus(Item(name)) : 0;
        if (CharacterStats.OwnedArmor(Sheet).FirstOrDefault(armor => armor.Name == name) is { } armor)
        {
            var dex = armor.Category == "Heavy" ? "" : armor.DexterityCap is { } cap ? $" + Dexterity modifier (max {cap})" : " + Dexterity modifier";
            var strength = armor.Strength > 0 ? $" · Strength {armor.Strength} to avoid a speed penalty" : "";
            return $"{armor.Category} armor · AC {armor.Base + bonus}{dex}{strength}{(CharacterStats.ArmorStealthDisadvantage(Sheet, armor) ? " · Stealth disadvantage" : "")}";
        }
        if (CharacterStats.IsShield(Sheet, name))
            return $"Shield · {CharacterStats.Signed(CharacterStats.SuppressesShieldAc(Sheet, name) ? 0 : CharacterStats.BaseShieldBonus(CharacterStats.ItemBase(Sheet, name)) + bonus)} AC when wielded";
        if (CharacterStats.WeaponAttack(Sheet, name, false, EquipmentItems.IsAttuned(Character, name)) is { } attack)
        {
            var grip = CharacterStats.IsTwoHanded(Sheet, name) ? " · Two-handed" : "";
            if (CharacterStats.VersatileDie(Sheet, name) is { } && CharacterStats.WeaponAttack(Sheet, name, true, EquipmentItems.IsAttuned(Character, name)) is { } both)
                grip = $" · Versatile: {both.Damage} in two hands";
            var properties = EquipmentItems.WeaponProperties(Sheet, name);
            return $"Weapon · {CharacterStats.Signed(attack.Bonus)} to hit · {attack.Damage}{grip}{(properties.Length > 0 ? $" · {properties}" : "")}";
        }
        if (GearRules.HealingDice(name) is { } potion)
            return $"Consumable · restores {potion.Dice}d4 + {potion.Bonus} HP";
        if (IsConsumable(name)) return "Consumable · using it removes one from inventory.";
        return Item(name) is { } item ? EquipmentItems.KindLabel(item.Kind) : "Equipment";
    }

    private async Task Remove(string name, string operation)
    {
        SavedCharacter? update;
        string message;
        if (operation == "use")
        {
            (update, message) = GearRules.Consume(Character, name);
        }
        else
        {
            if (operation == "sell" && !ValidSalePrice)
                return;
            update = GearRules.RemoveOne(Character, name, operation == "sell" ? salePrice!.Value : 0);
            message = operation == "sell" ? $"Sold one {name} for {salePrice:0.##} gp." : $"Discarded one {name}.";
        }

        if (update is null)
        {
            status = operation == "use" ? message : "That item is no longer available.";
            return;
        }
        if (await Save(update, message))
        {
            sellItem = discardItem = null;
            if (!update.Sheet.Equipment.Items.Contains(name) && selectedInfo == name)
                selectedInfo = null;
        }
    }

    private (string Name, ItemDefinition? Definition)? FindExistingItem(string name) =>
        Sheet.Equipment.Items.FirstOrDefault(item => item.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } owned
            ? (owned, Item(owned))
            : null;

    private Task<bool> AddItem(string name, int quantity, ItemDefinition definition)
    {
        name = Sheet.Equipment.Items.FirstOrDefault(item => item.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? EquipmentItems.PresetNames(Sheet.Advanced).FirstOrDefault(item => item.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? name;
        var equipment = Sheet.Equipment;
        var owned = equipment.Items.Contains(name);
        if (!owned)
        {
            var preset = EquipmentItems.Preset(Sheet.Advanced, name);
            if (definition == new ItemDefinition(ItemKind.Gear) && preset is not null)
                definition = preset;
            var definitions = new Dictionary<string, ItemDefinition>(equipment.Definitions ?? []) { [name] = definition };
            equipment = equipment with { Definitions = definitions };
        }
        equipment = equipment with { Items = [.. equipment.Items, .. Enumerable.Repeat(name, quantity)] };
        var gear = Gear with
        {
            Consumables = definition.Consumable ? SetFlag(Gear.Consumables, name, true) : Gear.Consumables,
            RequiresAttunement = definition.Attunement ? SetFlag(Gear.RequiresAttunement, name, true) : Gear.RequiresAttunement
        };
        return Save(Character with { Sheet = Sheet with { Equipment = equipment }, Gear = gear },
            owned ? $"Added {quantity} × {name} using its existing item properties." : $"Added {quantity} × {name}.");
    }
}
