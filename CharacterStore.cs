using System.Text.Json;
using Microsoft.JSInterop;

namespace DndCharacterSheet;

internal sealed class CharacterStore(IJSRuntime js) : IAsyncDisposable
{
    internal const int SchemaVersion = 1;
    private const string GroupInventoryKey = "dnd-character-sheet:group-inventory";
    private const string KeyPrefix = "dnd-character-sheet:character:";
    private const string CustomSpellPrefix = "dnd-character-sheet:custom-spell:";
    private Task<IJSObjectReference>? module;

    internal async Task<bool> AddCustomSpellAsync(CustomSpell spell)
    {
        var json = JsonSerializer.Serialize(spell, CustomSpellJsonContext.Default.CustomSpell);
        return await (await ModuleAsync()).InvokeAsync<bool>("tryWriteNew",
            CustomSpellPrefix + spell.Name.ToUpperInvariant(), json);
    }

    internal async Task<CustomSpell[]> ListCustomSpellsAsync()
    {
        var records = await (await ModuleAsync()).InvokeAsync<string[][]>("list", CustomSpellPrefix);
        var spells = new List<CustomSpell>();
        foreach (var record in records)
        {
            try
            {
                if (JsonSerializer.Deserialize(record[1], CustomSpellJsonContext.Default.CustomSpell) is { } spell)
                    spells.Add(spell);
            }
            catch (JsonException)
            {
                // Only this entry is unreadable. Other custom spells can still be used.
            }
        }
        return spells.ToArray();
    }

    internal async Task<(GroupInventoryState Inventory, string? Snapshot)> LoadGroupInventoryAsync(string? party = null)
    {
        var json = await (await ModuleAsync()).InvokeAsync<string?>("read", GroupKey(party));
        if (json is null)
            return (GroupInventoryState.Empty, null);
        return (DeserializeGroup(json), json);
    }

    internal async Task<string[]> ListPartiesAsync()
    {
        var (characters, _) = await ListAsync();
        var prefix = GroupInventoryKey + ":";
        var inventories = await (await ModuleAsync()).InvokeAsync<string[][]>("list", prefix);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var character in characters)
            if (character.Sheet.Party?.Trim() is { Length: > 0 } name)
                names.TryAdd(GroupKey(name), name);
        foreach (var (key, json) in inventories.Select(entry => (entry[0], entry[1])))
        {
            try
            {
                var inventory = DeserializeGroup(json);
                names.TryAdd(key, inventory.PartyName is { Length: > 0 } label && GroupKey(label) == key
                    ? label : key[prefix.Length..]);
            }
            catch (JsonException)
            {
                // A damaged inventory should not hide other parties.
            }
        }
        return names.Values.Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal Task<string?> CreatePartyAsync(string name) =>
        TrySaveGroupInventoryAsync(GroupInventoryState.Empty with { PartyName = name }, null, name);

    private static GroupInventoryState DeserializeGroup(string json)
    {
        var inventory = JsonSerializer.Deserialize(json, GroupInventoryJsonContext.Default.GroupInventoryState);
        if (inventory?.Items is null || inventory.Coins is null ||
            inventory.Items.Any(item => item is null || string.IsNullOrWhiteSpace(item.Name) || item.Quantity < 1))
            throw new JsonException("Invalid group inventory.");
        return inventory;
    }

    internal async Task<string?> TrySaveGroupInventoryAsync(GroupInventoryState inventory, string? snapshot, string? party)
    {
        var json = JsonSerializer.Serialize(inventory, GroupInventoryJsonContext.Default.GroupInventoryState);
        return await (await ModuleAsync()).InvokeAsync<bool>("tryReplace", GroupKey(party), snapshot, json)
            ? json
            : null;
    }

    internal async Task<SavedCharacter> TransferItemAsync(Guid id, string name, int quantity, bool toGroup, string? groupSnapshot, string? party)
    {
        var storage = await ModuleAsync();
        var key = Key(id);
        var rawCharacter = await storage.InvokeAsync<string?>("read", key)
            ?? throw new InvalidOperationException("This character is no longer saved.");
        var current = Deserialize(rawCharacter, id);
        if (GroupKey(current.Sheet.Party) != GroupKey(party))
            throw new InvalidOperationException("This character changed parties. Reload the sheet and try again.");
        var (group, snapshot) = await LoadGroupInventoryAsync(party);
        if (!toGroup && snapshot != groupSnapshot)
            throw new InvalidOperationException("The group inventory changed. Review it and try again.");

        var (character, nextGroup) = InventoryTransfer.Move(current, group, name, quantity, toGroup);
        character = character with
        {
            SavedAt = DateTimeOffset.UtcNow,
            Sheet = character.Sheet with { Equipment = character.Sheet.Equipment with { TransferRevision = Guid.NewGuid() } }
        };
        var updatedCharacter = JsonSerializer.Serialize(character, SavedCharacterJsonContext.Default.SavedCharacter);
        var updatedGroup = JsonSerializer.Serialize(nextGroup, GroupInventoryJsonContext.Default.GroupInventoryState);

        if (!await storage.InvokeAsync<bool>("tryTransferInventory", key, rawCharacter, updatedCharacter,
            GroupKey(party), snapshot, updatedGroup, toGroup))
            throw new InvalidOperationException("An inventory changed in another tab. Review it and try again.");

        return character;
    }

    internal async Task<(SavedCharacter Character, GroupInventoryState Group)> PurchaseAsync(Guid id, StorePurchase purchase, string? party)
    {
        var storage = await ModuleAsync();
        var key = Key(id);
        var rawCharacter = await storage.InvokeAsync<string?>("read", key)
            ?? throw new InvalidOperationException("This character is no longer saved.");
        var current = Deserialize(rawCharacter, id);
        if (GroupKey(current.Sheet.Party) != GroupKey(party))
            throw new InvalidOperationException("This character changed parties. Reload the sheet and try again.");
        var (group, snapshot) = await LoadGroupInventoryAsync(party);
        var character = current;
        var (nextCharacter, nextGroup) = purchase.Apply(character, group);
        string? updatedCharacter = null, updatedGroup = null;
        if (nextCharacter != character)
        {
            var equipment = nextCharacter.Sheet.Equipment with { TransferRevision = Guid.NewGuid() };
            nextCharacter = nextCharacter with
            {
                SavedAt = DateTimeOffset.UtcNow,
                Sheet = nextCharacter.Sheet with { Equipment = equipment }
            };
            updatedCharacter = JsonSerializer.Serialize(nextCharacter, SavedCharacterJsonContext.Default.SavedCharacter);
        }
        if (nextGroup != group)
            updatedGroup = JsonSerializer.Serialize(nextGroup, GroupInventoryJsonContext.Default.GroupInventoryState);
        if (!await storage.InvokeAsync<bool>("tryPurchaseInventory", key, rawCharacter, updatedCharacter,
            GroupKey(party), snapshot, updatedGroup))
            throw new InvalidOperationException("An inventory changed in another tab. Review the balances and try again.");

        return (nextCharacter, nextGroup);
    }

    internal async Task SaveAsync(SavedCharacter character)
    {
        var json = JsonSerializer.Serialize(character, SavedCharacterJsonContext.Default.SavedCharacter);
        await (await ModuleAsync()).InvokeVoidAsync("write", Key(character.Id), json);
    }

    internal async Task<SavedCharacter?> UpdateAsync(SavedCharacter character, SavedCharacter previousCharacter)
    {
        var json = JsonSerializer.Serialize(character, SavedCharacterJsonContext.Default.SavedCharacter);
        var previous = JsonSerializer.Serialize(previousCharacter.Sheet, SavedCharacterJsonContext.Default.CharacterReviewData);
        var saved = await (await ModuleAsync()).InvokeAsync<string?>("updateCharacter", Key(character.Id), json, previous, previousCharacter.SavedAt.ToString("O"));
        return saved is null ? null : Deserialize(saved, character.Id);
    }

    internal async Task RenameAsync(Guid id, string name) =>
        await (await ModuleAsync()).InvokeVoidAsync("renameCharacter", Key(id), name, DateTimeOffset.UtcNow.ToString("O"));

    internal async Task DeleteAsync(Guid id) =>
        await (await ModuleAsync()).InvokeVoidAsync("remove", Key(id));

    internal async Task<SavedCharacter?> LoadAsync(Guid id)
    {
        var json = await (await ModuleAsync()).InvokeAsync<string?>("read", Key(id));
        return json is null ? null : Deserialize(json, id);
    }

    internal async Task<(SavedCharacter[] Characters, int Unreadable)> ListAsync()
    {
        var records = await (await ModuleAsync()).InvokeAsync<string[][]>("list", KeyPrefix);
        var characters = new List<SavedCharacter>();
        var unreadable = 0;
        foreach (var (key, json) in records.Select(record => (record[0], record[1])))
        {
            try
            {
                if (!Guid.TryParseExact(key.AsSpan(KeyPrefix.Length), "D", out var id))
                    throw new JsonException("Invalid character storage key.");
                characters.Add(Deserialize(json, id));
            }
            catch (JsonException)
            {
                unreadable++;
            }
        }
        return (characters.OrderByDescending(character => character.SavedAt).ToArray(), unreadable);
    }

    internal async Task ExportBackupAsync()
    {
        var module = await ModuleAsync();
        await module.InvokeVoidAsync("downloadBackup", $"dnd-character-sheet-{DateTime.UtcNow:yyyy-MM-dd}.json",
            KeyPrefix, CustomSpellPrefix, GroupInventoryKey);
    }

    internal async Task ExportCharacterAsync(Guid id)
    {
        var module = await ModuleAsync();
        await module.InvokeVoidAsync("downloadCharacterBackup", Key(id), CustomSpellPrefix);
    }

    internal async Task<(int Restored, int Skipped)> ImportBackupAsync(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("format", out var format) || format.ValueKind != JsonValueKind.String ||
            format.GetString() != "dnd-character-sheet-backup-v1" ||
            !root.TryGetProperty("records", out var records) || records.ValueKind != JsonValueKind.Object)
            throw new JsonException("Choose a compatible D&D Character Sheet backup.");

        var backup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in records.EnumerateObject())
        {
            var value = entry.Value.GetRawText();
            if (entry.Name == GroupInventoryKey || entry.Name.StartsWith(GroupInventoryKey + ":", StringComparison.Ordinal))
                DeserializeGroup(value);
            else if (entry.Name.StartsWith(KeyPrefix, StringComparison.Ordinal) &&
                Guid.TryParseExact(entry.Name.AsSpan(KeyPrefix.Length), "D", out var id) && entry.Name == Key(id))
            {
                var data = Deserialize(value, id).Sheet;
                if (data.Magic is null || data.Equipment?.Items is null || data.Name is null)
                    throw new JsonException("A character is missing required sheet data.");
            }
            else if (entry.Name.StartsWith(CustomSpellPrefix, StringComparison.Ordinal) &&
                JsonSerializer.Deserialize(value, CustomSpellJsonContext.Default.CustomSpell) is { Name.Length: > 0 } spell &&
                entry.Name == CustomSpellPrefix + spell.Name.ToUpperInvariant())
            {
                if (spell.Classes is null)
                    throw new JsonException("A custom spell is missing required data.");
            }
            else
                throw new JsonException("The backup contains an unsupported record.");

            if (!backup.TryAdd(entry.Name, value))
                throw new JsonException("The backup contains duplicate records.");
        }

        var restored = await (await ModuleAsync()).InvokeAsync<int>("restoreBackup", backup);
        return (restored, backup.Count - restored);
    }

    private static SavedCharacter Deserialize(string json, Guid id)
    {
        var character = JsonSerializer.Deserialize(json, SavedCharacterJsonContext.Default.SavedCharacter);
        if (character is null || character.Version != SchemaVersion || character.Id != id ||
            character.Sheet is null || character.Sheet.Scores?.Length != 6 || character.Sheet.BaseScores?.Length != 6)
            throw new JsonException("Unsupported or incomplete character data.");
        return character;
    }

    internal async Task<int> LocalSaveCountAsync() =>
        await (await ModuleAsync()).InvokeAsync<int>("localSaveCount");

    internal async Task<int> CopyBrowserSavesAsync() =>
        await (await ModuleAsync()).InvokeAsync<int>("copyBrowserSaves");

    private static string GroupKey(string? party) => string.IsNullOrWhiteSpace(party)
        ? GroupInventoryKey : GroupInventoryKey + ":" + party.Trim().ToUpperInvariant();

    private static string Key(Guid id) => $"{KeyPrefix}{id:D}";

    private Task<IJSObjectReference> ModuleAsync()
    {
        if (module is null || module.IsFaulted || module.IsCanceled)
            module = js.InvokeAsync<IJSObjectReference>("import", "./characterStorage.js").AsTask();
        return module;
    }

    public async ValueTask DisposeAsync()
    {
        if (module is { IsCompletedSuccessfully: true })
            await module.Result.DisposeAsync();
    }
}
