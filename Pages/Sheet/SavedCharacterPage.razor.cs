using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Sheet;

public partial class SavedCharacterPage
{
    private Dictionary<string, Play.CastingStatus>? castingStatuses;
    [Parameter] public Guid Id { get; set; }

    private async Task ReloadRestored()
    {
        activeView = View.Sheet;
        await OnParametersSetAsync();
    }

    private async Task SavePlay(SavedCharacter updated)
    {
        if (saving)
            throw new JSException("Another sheet change is being saved.");
        saving = true;
        try
        {
            if (updated.Play is { } play && PlayRules.HasSelfEffect(play, SubclassFeatureRules.Bladesong) &&
                !SubclassFeatureRules.AllowsBladesong(updated))
                updated = updated with { Play = play with
                {
                    Effects = play.Effects.Where(effect => effect.Name != SubclassFeatureRules.Bladesong).ToArray()
                } };
            var current = character ?? throw new JSException("This character is no longer open.");
            if (current.Id != Id || updated.Id != current.Id)
                throw new JSException("This character is no longer open.");
            if (ItemCurseRules.BlockedChange(current, updated) is { } blocked)
                throw new JSException(blocked);
            updated = ItemCurseRules.Reconcile(current, updated);
            updated = GearRules.ReconcileEquipmentHp(current, updated) with { SavedAt = DateTimeOffset.UtcNow };
            // Equipment edits can also end effects or push HP across a threshold.
            if (ReferenceEquals(updated.Reminders, current.Reminders) && current.Play is { } before && updated.Play is { } after)
                updated = updated with { Reminders = ReminderRules.Evaluate(current.Reminders, before, after, updated.SavedAt) };
            if (await CharacterStore.UpdateAsync(updated, current) is { } saved)
            {
                if (Id == current.Id) character = ApplyGrants(saved);
            }
            else
            {
                var latest = await CharacterStore.LoadAsync(current.Id);
                if (latest is not null && Id == current.Id)
                    character = ApplyGrants(latest);
                throw new JSException("The character sheet changed in another tab.");
            }
        }
        finally
        {
            saving = false;
        }
    }

    private Task<string?> MoveToGroupAsync(string name, int quantity) => MoveInventoryAsync(true, null,
        (record, group) => InventoryTransfer.Move(ItemCurseRules.Initialize(record), group, name, quantity, true));

    private Task<string?> MoveToPersonalAsync(string name, int quantity, string? snapshot) =>
        MoveInventoryAsync(false, snapshot,
            (record, group) => InventoryTransfer.Move(ItemCurseRules.Initialize(record), group, name, quantity, false));

    private Task<string?> DepositCoins(CoinDenomination coin, long amount) =>
        MoveInventoryAsync(true, null, (record, group) => InventoryTransfer.MoveCoins(record, group, coin, amount, true));

    private Task<string?> WithdrawCoins(CoinDenomination coin, long amount, string? snapshot) =>
        MoveInventoryAsync(false, snapshot, (record, group) => InventoryTransfer.MoveCoins(record, group, coin, amount, false));

    private async Task<string?> MoveInventoryAsync(bool toGroup, string? snapshot,
        Func<SavedCharacter, GroupInventoryState, (SavedCharacter, GroupInventoryState)> move)
    {
        if (saving || character is not { } current)
            return "Another sheet change is being saved. Try again.";

        saving = true;
        try
        {
            var updated = await CharacterStore.TransferInventoryAsync(current.Id, toGroup, snapshot, current.Sheet.Party, move);
            if (Id == current.Id)
                character = ApplyGrants(updated);
            return null;
        }
        catch (InvalidOperationException error)
        {
            return error.Message;
        }
        catch (Exception error) when (error is JSException or System.Text.Json.JsonException)
        {
            return "Couldn’t complete the transfer. Check browser storage and try again.";
        }
        finally
        {
            saving = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task<GroupInventoryState> PurchaseAsync(StorePurchase purchase)
    {
        if (saving || character is not { } current)
            throw new InvalidOperationException("Another sheet change is being saved. Try again.");

        saving = true;
        try
        {
            var (updated, group) = await CharacterStore.PurchaseAsync(current.Id, purchase, current.Sheet.Party);
            if (Id == current.Id)
                character = ApplyGrants(updated);
            return group;
        }
        finally
        {
            saving = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void OpenRestPreparation()
    {
        activeView = View.Spells;
        preparationRequest++;
    }

    private string partyName = "", newPartyName = "", partyStatus = "";
    private bool showNewParty;
    private string[] parties = [];
    private SavedCharacter[] partyCharacters = [];

    private string[] PartyMemberNames(SavedCharacter saved) => partyCharacters
        .Where(entry => entry.Id != saved.Id && CharacterStore.SameParty(entry.Sheet.Party, saved.Sheet.Party))
        .Select(entry => entry.Sheet.Name).Order(StringComparer.OrdinalIgnoreCase).ToArray();

    private async Task SyncParty()
    {
        var before = character;
        await RefreshPartyChoices();
        if (saving || !ReferenceEquals(before, character)) return;
        var latest = partyCharacters.FirstOrDefault(member => member.Id == Id);
        if (latest is null)
        {
            if (!notesDirty) character = null;
            return;
        }
        if (before?.SavedAt == latest.SavedAt) return;
        character = ApplyGrants(latest);
        loadFailed = false;
        if (!showNewParty) SetPartySelection();
    }

    private async Task RefreshPartyChoices()
    {
        var id = Id;
        var (names, characters) = await CharacterStore.ListPartiesAsync();
        if (Id == id)
            (parties, partyCharacters) = (names, characters);
    }

    private void OpenNewParty()
    {
        newPartyName = "";
        partyStatus = "";
        showNewParty = true;
    }

    private void CloseNewParty()
    {
        showNewParty = false;
        partyStatus = "";
    }

    private Task ChangeParty() => SaveParty(partyName);

    private async Task CreateParty()
    {
        if (saving || character is not { } current)
            return;
        var name = newPartyName.Trim();
        if (name.Length is 0 or > 60 || name.Equals("Default party", StringComparison.OrdinalIgnoreCase))
        {
            partyStatus = "Enter a unique party name up to 60 characters.";
            return;
        }

        saving = true;
        try
        {
            await RefreshPartyChoices();
            if (parties.Contains(name, StringComparer.OrdinalIgnoreCase) || await CharacterStore.CreatePartyAsync(name) is null)
            {
                await RefreshPartyChoices();
                partyStatus = "That party already exists. Select it from the dropdown.";
                return;
            }
            parties = parties.Append(name).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception error) when (error is JSException or System.Text.Json.JsonException)
        {
            partyStatus = "Couldn’t create the party. Try again.";
            return;
        }
        finally
        {
            saving = false;
        }

        if (Id == current.Id)
        {
            showNewParty = false;
            await SaveParty(name);
        }
    }

    private async Task SaveParty(string party)
    {
        if (character is not { } current || saving)
            return;
        try
        {
            await SavePlay(current with
            {
                Sheet = current.Sheet with { Party = party.Length == 0 ? null : party },
                SavedAt = DateTimeOffset.UtcNow
            });
            partyName = party;
            partyStatus = $"Party set to {(party.Length == 0 ? "Default party" : party)}.";
        }
        catch (Exception error) when (error is JSException or System.Text.Json.JsonException)
        {
            SetPartySelection();
            partyStatus = "The party could not be changed. Verify the latest sheet and try again.";
        }
    }

    private void SetPartySelection()
    {
        var current = character?.Sheet.Party?.Trim() ?? "";
        partyName = parties.FirstOrDefault(name => name.Equals(current, StringComparison.OrdinalIgnoreCase)) ?? current;
        if (partyName.Length > 0 && !parties.Contains(partyName))
            parties = parties.Append(partyName).Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private int preparationRequest;
    private enum View { Sheet, Spells, GroupItems, Strongholds, Store, Notes }
    private bool notesDirty;
    private View activeView;
    private bool loading, saving;
    private bool loadFailed;
    private SavedCharacter? character;

    internal static SavedCharacter ApplyGrants(SavedCharacter record) => ItemCurseRules.Initialize(record with
    {
        Sheet = SubclassFeatureRules.ApplyGrants(
            ClericRules.ApplyGrants(record.Sheet, ClericRules.Level(record.Sheet, record.Play)), record.Play)
    });

    protected override async Task OnParametersSetAsync()
    {
        var id = Id;
        notesDirty = false;
        loading = true;
        loadFailed = false;
        try
        {
            var record = await CharacterStore.LoadAsync(id);
            if (Id == id)
            {
                character = record is null ? null : ApplyGrants(record);
                showNewParty = false;
                partyStatus = "";
                await RefreshPartyChoices();
                SetPartySelection();
            }
        }
        catch (Exception error) when (error is JSException or System.Text.Json.JsonException)
        {
            if (Id == id)
                loadFailed = true;
        }
        finally
        {
            if (Id == id)
                loading = false;
        }
    }
}
