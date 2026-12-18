using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components;

namespace DndCharacterSheet.Pages;

public partial class DmDashboard
{
    private string[] names = [""];
    private string party = "", npc = "", warning = "";
    private int? score, customHp;
    private string preset = "";
    private CreaturePreset? Block => CreatureFormCatalog.Find(preset);
    private void ChooseBlock()
    {
        npc = Block?.Name ?? "";
        customHp = Block?.HitPoints;
    }

    private async Task UpdateEnemy(Participant entry)
    {
        var index = Array.FindIndex(order.Entries, e => e.Id == entry.Id && e.IsNpc);
        if (index < 0) return;
        // Editing HP must not reorder tied initiatives.
        var entries = order.Entries.ToArray();
        entries[index] = entry;
        await Save(order with { Entries = entries });
    }
    private SavedCharacter[] members = [];
    private GroupInventoryState group = GroupInventoryState.Empty;
    private InitiativeOrder order = new([]);
    private string? snapshot;
    private bool ready, stale, writing, disposed;
    private int revision;
    private readonly PeriodicTimer timer = new(TimeSpan.FromSeconds(3));
    private Guid[]? online;
    private IJSObjectReference? module, lease;
    private DotNetObjectReference<DmDashboard>? receiver;

    protected override async Task OnInitializedAsync()
    {
        await Refresh();
        if (!disposed) _ = Poll();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        try
        {
            module = await JS.InvokeAsync<IJSObjectReference>("import", "./partyPresence.js");
            // An empty id reads the roster without claiming a player's sheet.
            receiver = DotNetObjectReference.Create(this);
            lease = await module.InvokeAsync<IJSObjectReference>("watch", Guid.Empty, receiver);
            if (disposed) await DisposeAsync();
        }
        catch (JSException) { online = null; }
    }

    [JSInvokable]
    public void PresenceChanged(Guid[]? ids)
    {
        online = ids;
        if (!disposed) StateHasChanged();
    }

    private async Task Poll()
    {
        while (await timer.WaitForNextTickAsync())
        {
            if (writing || disposed) continue;
            await Refresh();
            if (!disposed) StateHasChanged();
        }
    }

    private async Task Switch(ChangeEventArgs args)
    {
        if (writing) return;
        party = args.Value?.ToString() ?? "";
        ready = false;
        npc = warning = preset = "";
        customHp = null;
        score = null;
        await Refresh();
    }

    private async Task Refresh()
    {
        var token = ++revision;
        try
        {
            var roster = await Store.ListPartiesAsync();
            var selected = roster.Names.FirstOrDefault(n => CharacterStore.SameParty(n, party)) ?? "";
            var result = await Store.LoadGroupInventoryAsync(selected);
            if (token != revision || disposed) return;
            if (!CharacterStore.SameParty(selected, party))
            {
                warning = "Party no longer available. Showing the default party.";
                npc = "";
                score = null;
            }
            party = selected;
            names = roster.Names;
            members = roster.Characters.Where(c => CharacterStore.SameParty(c.Sheet.Party, party))
                .OrderBy(c => c.Sheet.Name).ToArray();
            (group, snapshot) = result;
            order = CompanionTurns.AvailableOrder(group.Initiative ?? new([]), members);
            ready = true;
            stale = false;
        }
        catch (Exception) { if (token == revision) stale = true; }
    }

    private async Task Add()
    {
        if (score is not int total || string.IsNullOrWhiteSpace(npc)) return;
        var id = Guid.NewGuid();
        var name = npc.Trim();
        var hp = customHp ?? Block?.HitPoints;
        if (hp is <= 0) return;
        var entry = new Participant(id, name, total, Guest: true)
        {
            Enemy = hp is int max ? new(id, "npc", name, Block?.Name, max, max) : null
        };
        if (await Save(order.Put(entry)))
        {
            npc = Block?.Name ?? "";
            score = null;
        }
    }

    private async Task Remove(Participant entry)
    {
        var lobby = order.LobbyId;
        if (await JS.InvokeAsync<bool>("confirm", $"Remove {entry.Name} from initiative?") &&
            order.LobbyId == lobby && order.Entries.Contains(entry))
            await Save(order.Remove(entry.Id));
    }

    private async Task<bool> SaveTarget(SavedCharacter target, SavedCharacter update)
    {
        if (writing || stale || !ready || !CharacterStore.SameParty(target.Sheet.Party, party) ||
            !members.Any(c => c.Id == target.Id && c.SavedAt == target.SavedAt)) return false;
        writing = true;
        revision++;
        warning = "";
        StateHasChanged();
        try
        {
            // UpdateAsync compares the reviewed revision with the shared save, including offline players.
            if (await Store.UpdateAsync(update, target) is not {} saved)
            {
                warning = "The target changed on another device. Review the updated sheet before applying.";
                await Refresh();
                return false;
            }
            members = members.Select(c => c.Id == saved.Id ? saved : c).ToArray();
            return true;
        }
        catch (Exception)
        {
            warning = "Could not confirm the update. Check the target’s recent activity before retrying.";
            stale = true;
            return false;
        }
        finally { writing = false; StateHasChanged(); }
    }

    private Task<bool> Save(InitiativeOrder next) => SaveGroup(group with { Initiative = next });

    private async Task<bool> SaveGroup(GroupInventoryState change)
    {
        if (writing || stale || !ready) return false;
        writing = true;
        StateHasChanged();
        revision++;
        warning = "";
        try
        {
            // Never retry a turn automatically. Another device may have advanced it already.
            var updated = change with { PartyName = group.PartyName ?? party };
            if (await Store.TrySaveGroupInventoryAsync(updated, snapshot, party) is {} saved)
            {
                (group, snapshot) = (updated, saved);
                order = CompanionTurns.AvailableOrder(group.Initiative ?? new([]), members);
                return true;
            }
            warning = "The party changed on another device. Review the latest party data before trying again.";
            await Refresh();
        }
        catch (Exception)
        {
            stale = true;
            warning = "Could not confirm the change. Check the party after reconnecting.";
        }
        finally { writing = false; StateHasChanged(); }
        return false;
    }

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        timer.Dispose();
        try
        {
            if (lease != null)
            {
                await lease.InvokeVoidAsync("stop");
                await lease.DisposeAsync();
            }
            if (module != null) await module.DisposeAsync();
        }
        catch (JSException) { }
        finally { receiver?.Dispose(); }
    }
}

