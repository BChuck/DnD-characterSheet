using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DndCharacterSheet.Pages.Play;

public partial class PartyInitiativePanel
{
    [CascadingParameter(Name = "ShowCombatSheet")] public EventCallback ShowCombatSheet { get; set; }
    [Parameter, EditorRequired] public Func<Task<bool>> LeaveCombat { get; set; } = default!;
    public Guid? CombatEndId => group.CombatEndId;
    private ElementReference endDialog;
    private Guid? confirmingLobby;
    private bool confirmingEnd, ending, loaded;

    public async Task ConfirmEndCombat()
    {
        if (!loaded || busy || Saving || ending || confirmingEnd || Character.Play?.InCombat != true) return;
        confirmingLobby = Order.LobbyId;
        confirmingEnd = true;
        dialogs ??= await JS.InvokeAsync<IJSObjectReference>("import", "./restDialog.js");
        await dialogs.InvokeVoidAsync("show", endDialog);
    }

    private async Task CancelEnd()
    {
        confirmingEnd = false;
        if (dialogs != null) await dialogs.InvokeVoidAsync("close", endDialog);
    }

    private async Task EndForParty()
    {
        if (!confirmingEnd || ending || busy || Saving) return;
        ending = true;
        try
        {
            await CancelEnd();
            if (Character.Play?.InCombat != true || confirmingLobby != Order.LobbyId) return;
            if (!NeedsExit && !await Write(new([]), endCombat: true) && !NeedsExit)
            {
                await JS.InvokeVoidAsync("alert", notice);
                return;
            }
            await ApplyCombatEnd();
        }
        finally { ending = false; }
    }

    private bool NeedsExit => Character.Play is { InCombat: true } play &&
        CombatEndId.HasValue && play.LastCombatEndId != CombatEndId;

    private async Task ApplyCombatEnd()
    {
        ResetNpc();
        if (confirmingEnd) await CancelEnd();
        turnNotice = attemptedTurn = null;
        if (NeedsExit && !Saving && !await LeaveCombat())
            notice = "Combat ended for the party. Refresh to retry saving this sheet.";
    }

    private Guid? invited, handled;
    private string? turnNotice, attemptedTurn, dismissedPaper;

    private async Task EndTableTurn(string key)
    {
        if (busy || Saving || Order.TableTurn == null || Order.TurnKey != key) return;
        // Another player may have ended the same turn. The repository rejects
        // stale writes. Never retry against a different participant or round.
        if (!await Write(Order.Advance(completed: true)) && Order.TurnKey != key)
            notice = "";
    }
    private bool syncing;
    private int Waiting => Party.Count(m => !Order.HasRoll(m.Id) && !Order.IsSkipped(m.Id));
    private bool CanBegin => Order.CanBegin(Party.Select(m => m.Id));
    private ElementReference dialog;
    private IJSObjectReference? presenceModule, lease, dialogs;
    private DotNetObjectReference<PartyInitiativePanel>? reference;
    private HashSet<Guid>? online;
    private bool showRolls, opening, physical, submitting, disposed;
    private int? first, second;
    private readonly Dictionary<Guid, int> paper = [];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                var module = await JS.InvokeAsync<IJSObjectReference>("import", "./partyPresence.js");
                if (disposed)
                {
                    await module.DisposeAsync();
                    return;
                }
                presenceModule = module;
                reference = DotNetObjectReference.Create(this);
                var subscription = await module.InvokeAsync<IJSObjectReference>("watch", Character.Id, reference);
                if (disposed)
                {
                    await subscription.InvokeVoidAsync("stop");
                    await subscription.DisposeAsync();
                    return;
                }
                lease = subscription;
            }
            catch (JSException) { online = null; }
        }
        if (!busy && !submitting && !syncing && !ending && !disposed)
        {
            syncing = true;
            try
            {
                if (NeedsExit)
                {
                    await ApplyCombatEnd();
                    if (NeedsExit || disposed) return;
                }
                await FollowLobby();
                if (!Saving && !disposed) await SyncTurn();
            }
            finally { syncing = false; }
        }
        if (opening && !disposed && showRolls)
        {
            opening = false;
            dialogs ??= await JS.InvokeAsync<IJSObjectReference>("import", "./restDialog.js");
            await dialogs.InvokeVoidAsync("show", dialog);
        }
    }

    [JSInvokable]
    public void PresenceChanged(Guid[]? ids)
    {
        online = ids?.ToHashSet();
        if (showRolls && !disposed) StateHasChanged();
    }

    private async Task SyncTurn()
    {
        var order = Order;
        if (Character.Play is not { InCombat: true } play || order.Current == null || !order.HasRoll(Character.Id))
        {
            attemptedTurn = null;
            return;
        }

        var starting = order.ShouldStart(Character.Id, play);
        var skipped = play.TurnActive && play.SharedTurn != null && order.Current != Character.Id;
        if ((!starting && !skipped) || attemptedTurn == order.TurnKey) return;
        attemptedTurn = order.TurnKey;
        if (await FollowTurn(order))
        {
            if (starting && Order.TurnKey == order.TurnKey)
            {
                turnNotice = order.TurnKey;
                await ShowCombatSheet.InvokeAsync();
            }
            else turnNotice = null;
        }
        else notice = "Turn sync failed. Refresh initiative to retry.";
        if (!disposed) StateHasChanged();
    }

    private async Task FollowLobby()
    {
        var order = Order;
        if (order.LobbyId is not Guid id)
        {
            if (invited != null && showRolls) await CloseRolls();
            invited = null;
            return;
        }
        if (order.Gathering)
        {
            if (invited != id && Character.Play?.InCombat != true)
                await ShowInvitation(id);
            return;
        }
        // Only sheets present for this invitation join automatically. Reopening
        // an old save must never start combat again simply because an order exists.
        if (invited != id || handled == id) return;
        handled = id;
        if (!order.HasRoll(Character.Id) || Character.Play?.InCombat == true)
        {
            await CloseRolls();
            return;
        }
        await Join();
    }

    private async Task ShowInvitation(Guid? id)
    {
        ResetNpc();
        invited = id;
        physical = false;
        first = second = null;
        paper.Clear();
        await ShowCombatSheet.InvokeAsync();
        if (disposed) return;
        if (!showRolls) opening = showRolls = true;
        StateHasChanged();
    }

    public async Task OpenRolls()
    {
        if (busy || submitting || showRolls || syncing) return;
        syncing = true;
        try
        {
            notice = "";
            await Load();
            if (disposed) return;
            if (!Order.Gathering && !Party.Any(m => m.Play?.InCombat == true && Order.HasRoll(m.Id)))
            {
                var next = Order.Current == null ? Order : new InitiativeOrder([]);
                if (!await Write(next with { LobbyId = Guid.NewGuid() }) && !Order.Gathering)
                {
                    StateHasChanged();
                    return;
                }
            }
            if (Order.LobbyId != null && !Order.Gathering) handled = Order.LobbyId;
            await ShowInvitation(Order.LobbyId);
        }
        finally { syncing = false; }
    }

    private async Task CloseRolls()
    {
        if (dialogs != null && showRolls) await dialogs.InvokeVoidAsync("close", dialog);
        opening = showRolls = false;
        if (!disposed) StateHasChanged();
    }

    private async Task SetSkipped(Guid id, bool skip)
    {
        if (busy || submitting || !Order.Gathering || Order.HasRoll(id)) return;
        await Write(Order.SetSkipped(id, skip));
    }

    private bool addingNpc;
    private string npcName = "";
    private int? npcScore;

    private void ResetNpc()
    {
        addingNpc = false;
        npcName = "";
        npcScore = null;
    }

    private async Task Defeat(Guid id, string? turnKey = null)
    {
        if (busy || Saving || (turnKey != null && Order.TurnKey != turnKey) ||
            !Order.Entries.Any(p => p.Id == id && p.IsNpc)) return;
        // Removing the active entry advances once. Never advance separately.
        await Write(Order.Remove(id));
    }

    private async Task AddNpc()
    {
        if (!addingNpc || busy || submitting || (!Order.Gathering && Character.Play?.InCombat != true) ||
            npcScore is not int total || string.IsNullOrWhiteSpace(npcName)) return;
        submitting = true;
        try
        {
            if (await Post(new(Guid.NewGuid(), npcName.Trim(), total, Guest: true), false))
                ResetNpc();
        }
        finally { submitting = false; }
    }

    private int? PaperValue(Guid id) => paper.TryGetValue(id, out var total) ? total : null;
    private void PaperInput(Guid id, object? value)
    {
        if (int.TryParse(value?.ToString(), out var total)) paper[id] = total;
        else paper.Remove(id);
    }

    // Retry an independent addition against a fresh snapshot. Never replace another player's roll.
    private async Task<bool> Post(Participant entry, bool offline)
    {
        var lobby = Order.LobbyId;
        var gathering = Order.Gathering;
        var endId = CombatEndId;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (entry.IsNpc && (Order.Gathering != gathering || endId != CombatEndId)) return false;
            if (Order.LobbyId != lobby || Order.IsSkipped(entry.Id) || Order.HasRoll(entry.Id) || offline && online?.Contains(entry.Id) == true)
            {
                notice = "The player connected or already submitted initiative. Check the updated order.";
                return false;
            }
            if (await Write(Order.Put(entry))) return true;
        }
        return false;
    }

    private async Task Submit(bool manual)
    {
        if (busy || submitting) return;
        var roll = InitiativeRoll.For(Character);
        if (manual && (first is not (>= 1 and <= 20) || roll.TwoDice && second is not (>= 1 and <= 20))) return;
        var entry = roll.Resolve(Character, manual ? first!.Value : Random.Shared.Next(1, 21),
            manual ? second : roll.TwoDice ? Random.Shared.Next(1, 21) : null, manual);
        submitting = true;
        try
        {
            if (await Post(entry, false) && roll.Blessing && !await ConsumeBlessing())
                notice = "Initiative saved. End Vigilant Blessing on your sheet before the next encounter.";
        }
        finally { submitting = false; }
    }

    private async Task SubmitPaper(SavedCharacter member)
    {
        if (busy || submitting || member.Id == Character.Id || !Party.Any(m => m.Id == member.Id) ||
            !paper.TryGetValue(member.Id, out var total)) return;
        submitting = true;
        try
        {
            if (await Post(new(member.Id, member.Sheet.Name, total) { Paper = true, RollDetail = $"Paper total · confirmed by {Character.Sheet.Name}" }, true))
                paper.Remove(member.Id);
        }
        finally { submitting = false; }
    }

    private async Task ClearOrder()
    {
        if (await Write(new InitiativeOrder([]) { LobbyId = Guid.NewGuid() }))
        {
            first = second = null;
            paper.Clear();
        }
    }

    private async Task Begin()
    {
        if (busy || submitting || !CanBegin) return;
        submitting = true;
        try
        {
            // A single compare-and-swap publishes the starting turn to every connected sheet.
            if (!await Write(Order.Advance())) return;
        }
        finally { submitting = false; }
        await FollowLobby();
    }

    private async Task Join()
    {
        if (busy || submitting || Character.Play?.InCombat == true || !Order.HasRoll(Character.Id)) return;
        submitting = true;
        try
        {
            await ShowCombatSheet.InvokeAsync();
            var order = Order;
            if (await EnterCombat(order))
            {
                if (order.Current == Character.Id) turnNotice = order.TurnKey;
                await CloseRolls();
            }
            else
            {
                notice = "Unable to save combat state. Refresh the sheet and try again.";
                if (!showRolls) await ShowInvitation(Order.LobbyId);
            }
        }
        finally { submitting = false; }
    }

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        reference?.Dispose();
        try
        {
            if (lease != null)
            {
                await lease.InvokeVoidAsync("stop");
                await lease.DisposeAsync();
            }
            if (dialogs != null) await dialogs.DisposeAsync();
            if (presenceModule != null) await presenceModule.DisposeAsync();
        }
        catch (JSException) { /* The tab may already be closed. */ }
    }
}
