using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;

namespace DndCharacterSheet;

internal sealed class CharacterStore(IJSRuntime js) : IAsyncDisposable
{
    internal const int SchemaVersion = 1;
    private const string GroupInventoryKey = "dnd-character-sheet:group-inventory";
    internal sealed record Revision(string Key, string Id, DateTimeOffset At, string Name, int Level, string Label, bool Linked, bool Locked);

    internal async Task<Revision[]> HistoryAsync(Guid? id) =>
        await (await ModuleAsync()).InvokeAsync<Revision[]>("historyList", id is Guid guid ? Key(guid) : (object?)null);

    internal async Task RestoreVersionAsync(Revision entry, string head) =>
        await (await ModuleAsync()).InvokeVoidAsync("restoreCharacter", entry.Key, entry.Id, head);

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

    internal async Task<Guid> JournalRoomAsync(string party)
    {
        var empty = GroupInventoryState.Empty with { PartyName = party.Length == 0 ? null : party };
        return await (await ModuleAsync()).InvokeAsync<Guid>("journalRoom", GroupKey(party),
            JsonSerializer.Serialize(empty, GroupInventoryJsonContext.Default.GroupInventoryState), Guid.NewGuid());
    }

    internal const string DefaultPartyLabel = "Default party";

    internal async Task<(string[] Names, SavedCharacter[] Characters)> ListPartiesAsync()
    {
        var snapshot = await ReadPartiesAsync();
        return (snapshot.Names, snapshot.Characters.Select(entry => entry.Character).ToArray());
    }

    private async Task<(string[][] Raw, string[] Names, (string Key, SavedCharacter Character)[] Characters)> ReadPartiesAsync()
    {
        var records = await (await ModuleAsync()).InvokeAsync<string[][]>("partyRecords", KeyPrefix, GroupInventoryKey);
        var prefix = GroupInventoryKey + ":";
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var characters = new List<(string Key, SavedCharacter Character)>();
        foreach (var (key, json) in records.OrderBy(entry => !entry[0].StartsWith(KeyPrefix, StringComparison.Ordinal))
            .Select(entry => (entry[0], entry[1])))
        {
            try
            {
                if (key.StartsWith(KeyPrefix, StringComparison.Ordinal))
                {
                    if (!Guid.TryParseExact(key.AsSpan(KeyPrefix.Length), "D", out var id)) continue;
                    var character = Deserialize(json, id);
                    characters.Add((key, character));
                    names.TryAdd(GroupKey(character.Sheet.Party), character.Sheet.Party?.Trim() ?? "");
                }
                else
                {
                    var inventory = DeserializeGroup(json);
                    var label = inventory.PartyName;
                    names[key] = key == GroupInventoryKey ? "" :
                        !string.IsNullOrWhiteSpace(label) && GroupKey(label) == key ? label : names.GetValueOrDefault(key, key[prefix.Length..]);
                }
            }
            catch (JsonException)
            {
                // A damaged inventory should not hide other parties.
            }
        }
        // The default party exists even before its first member or inventory entry.
        names[GroupInventoryKey] = "";
        return (records, names.Values.Order(StringComparer.OrdinalIgnoreCase).ToArray(), characters.ToArray());
    }

    internal Task RenamePartyAsync(string party, string newName) => ChangePartyAsync(party, newName.Trim(), delete: false);

    internal Task DeletePartyAsync(string party, string destination) => ChangePartyAsync(party, destination, delete: true);

    private async Task ChangePartyAsync(string party, string destination, bool delete)
    {
        var snapshot = await ReadPartiesAsync();
        var oldKey = GroupKey(party);
        if (oldKey == GroupInventoryKey)
            throw new InvalidOperationException("The default party cannot be renamed or deleted.");
        var newKey = GroupKey(destination);
        if (!snapshot.Names.Any(name => GroupKey(name) == oldKey))
            throw new InvalidOperationException("This party no longer exists.");
        if (delete && (oldKey == newKey || !snapshot.Names.Any(name => GroupKey(name) == newKey)))
            throw new InvalidOperationException("Keep at least one party and select a remaining party for its characters.");
        if (!delete && (destination.Length is 0 or > 60 || SameParty(destination, DefaultPartyLabel) ||
            (oldKey != newKey && (snapshot.Names.Any(name => GroupKey(name) == newKey) || snapshot.Raw.Any(entry => entry[0] == newKey)))))
            throw new InvalidOperationException("Enter a unique party name up to 60 characters.");

        var records = snapshot.Raw.ToDictionary(entry => entry[0], entry => entry[1], StringComparer.Ordinal);
        var updates = new List<string[]>();
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        foreach (var (key, _) in snapshot.Characters.Where(entry => SameParty(entry.Character.Sheet.Party, party)))
        {
            var saved = JsonNode.Parse(records[key])!.AsObject();
            saved["Sheet"]!["Party"] = string.IsNullOrEmpty(destination) ? null : JsonValue.Create(destination);
            if (delete) saved.Remove("PendingSave");
            saved["SavedAt"] = timestamp;
            updates.Add([key, saved.ToJsonString()]);
        }
        if (!delete)
        {
            var json = records.GetValueOrDefault(oldKey) ??
                JsonSerializer.Serialize(GroupInventoryState.Empty, GroupInventoryJsonContext.Default.GroupInventoryState);
            var inventory = JsonNode.Parse(json)!.AsObject();
            inventory["PartyName"] = destination;
            updates.Add([newKey, inventory.ToJsonString()]);
        }
        else if (!records.ContainsKey(newKey))
        {
            var inventory = GroupInventoryState.Empty with { PartyName = destination.Length == 0 ? null : destination };
            updates.Add([newKey, JsonSerializer.Serialize(inventory, GroupInventoryJsonContext.Default.GroupInventoryState)]);
        }

        string[] removals = delete || oldKey != newKey ? [oldKey] : [];
        var module = await ModuleAsync();
        if (!await module.InvokeAsync<bool>("applyPartyChange", KeyPrefix, GroupInventoryKey, snapshot.Raw, updates.ToArray(), removals))
            throw new InvalidOperationException("Party data changed in another window. Refresh and try again.");
    }

    internal async Task ExportPartyAsync(string name)
    {
        var empty = GroupInventoryState.Empty with { PartyName = name.Length > 0 ? name : null };
        await (await ModuleAsync()).InvokeVoidAsync("downloadPartyBackup", GroupKey(name),
            name.Length > 0 ? name : DefaultPartyLabel,
            JsonSerializer.Serialize(empty, GroupInventoryJsonContext.Default.GroupInventoryState));
    }

    internal Task<string?> CreatePartyAsync(string name) =>
        TrySaveGroupInventoryAsync(GroupInventoryState.Empty with { PartyName = name }, null, name);

    private static GroupInventoryState DeserializeGroup(string json)
    {
        var inventory = JsonSerializer.Deserialize(json, GroupInventoryJsonContext.Default.GroupInventoryState);
        if (inventory?.Items is null || inventory.Coins is null ||
            inventory.Items.Concat(inventory.PendingLoot ?? []).Any(item => item is null || string.IsNullOrWhiteSpace(item.Name) || item.Quantity < 1))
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

    internal async Task<SavedCharacter> TransferInventoryAsync(Guid id, bool toGroup, string? groupSnapshot, string? party,
        Func<SavedCharacter, GroupInventoryState, (SavedCharacter, GroupInventoryState)> move)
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

        var (character, nextGroup) = move(current, group);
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
        if (character.Id != previousCharacter.Id) return null;
        var json = JsonSerializer.Serialize(character, SavedCharacterJsonContext.Default.SavedCharacter);
        var previous = JsonSerializer.Serialize(previousCharacter.Sheet, SavedCharacterJsonContext.Default.CharacterReviewData);
        var saved = await (await ModuleAsync()).InvokeAsync<string?>("updateCharacter", Key(character.Id), json, previous, previousCharacter.SavedAt.ToString("O"));
        return saved is null ? null : Deserialize(saved, character.Id);
    }

    internal async Task<Guid> DuplicateAsync(Guid id, string name, bool keepParty)
    {
        // Read the latest save, including any changes made since the list opened.
        var (characters, _) = await ListAsync();
        var source = characters.FirstOrDefault(c => c.Id == id)
            ?? throw new InvalidOperationException("The original character is unavailable. Refresh the list and try again.");
        name = name.Trim();
        if (name.Length == 0 || characters.Any(c => string.Equals(c.Sheet.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Choose a different name so you can tell the saves apart.");

        var copy = source with
        {
            Id = Guid.NewGuid(),
            SavedAt = DateTimeOffset.UtcNow,
            RecentActivity = null,
            PendingSave = null,
            SharePartyStatus = false,
            // A build copy can keep its buffs without becoming a second sender or recipient.
            Play = source.Play is { } play ? play with
            {
                HandledOffers = [],
                PendingHealing = [],
                HealingReceipts = [],
                Effects = play.Effects.Select(e => e with { Offers = null, ReceivedOffer = null }).ToArray()
            } : null,
            Sheet = source.Sheet with
            {
                Name = name,
                Party = keepParty ? source.Sheet.Party : null,
                Equipment = source.Sheet.Equipment with { TransferRevision = null }
            }
        };
        await SaveAsync(copy);
        return copy.Id;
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
        if (character.Sheet is not { Name: not null, Equipment.Items: not null, Magic: not null })
            throw new JsonException("Missing character sheet data.");
        if (character.Play is { } state)
            character = character with { Play = state with
            {
                Classes = state.Classes ?? PlayState.Start(character.Sheet).Classes,
                Uses = state.Uses ?? [], Effects = state.Effects ?? [],
                ExtraResistances = state.ExtraResistances ?? [], LevelHistory = state.LevelHistory ?? []
            } };
        // A malformed optional request must not prevent access to an otherwise valid sheet.
        if (character.PendingSave is {} request && (request.Id == Guid.Empty || request.Dc < 1 ||
            request.Damage is < 1 or > 99999 || !Enum.IsDefined(request.Ability) || !PlayRules.DamageTypes.Contains(request.Type)))
            return character with { PendingSave = null };
        return character;
    }

    internal async Task<int> LocalSaveCountAsync() =>
        await (await ModuleAsync()).InvokeAsync<int>("localSaveCount");

    internal async Task<int> CopyBrowserSavesAsync() =>
        await (await ModuleAsync()).InvokeAsync<int>("copyBrowserSaves");

    private static string GroupKey(string? party) => string.IsNullOrWhiteSpace(party)
        ? GroupInventoryKey : GroupInventoryKey + ":" + party.Trim().ToUpperInvariant();

    internal static bool SameParty(string? first, string? second) => GroupKey(first) == GroupKey(second);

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
