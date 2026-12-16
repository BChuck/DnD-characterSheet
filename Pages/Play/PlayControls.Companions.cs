namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private string companionName = "", companionNote = "";
    private bool? pendingEndTurn;
    private InitiativeOrder sharedOrder = new([]);
    private Participant? SeparateEntry(string key) => sharedOrder.Entries.FirstOrDefault(p =>
        p.OwnerId == Character.Id && p.CompanionKey == key);

    // Start the independent creature’s next turn only when initiative reaches it.
    // The first change on that turn saves the new marker along with the roll.
    private CompanionCreature[] Roster(CompanionTurn turn)
    {
        var entry = SeparateEntry(turn.Key);
        var marker = entry != null && sharedOrder.Current == entry.Id ? $"{entry.Id}:{sharedOrder.Round}" : null;
        return (State.Creatures ?? []).Where(c => c.TurnKey == turn.Key).Select(c => c.ForTurn(marker)).ToArray();
    }
    private IEnumerable<CompanionTurn> Companions => CompanionTurns.For(State);
    private bool Separate(CompanionTurn turn) => SeparateEntry(turn.Key) != null;
    private bool Completed(CompanionTurn turn) => State.CompletedCompanions?.Contains(turn.Key) == true;
    private IEnumerable<CompanionTurn> Pending => Companions.Where(c => !Separate(c) && !Completed(c) && CompanionCreature.CanAct(State, c.Key));

    private Task SaveCreatures(CompanionTurn companion, CompanionCreature[] members)
    {
        var others = (State.Creatures ?? []).Where(c => c.TurnKey != companion.Key);
        return Commit(State with { Creatures = [.. others, .. members] }, $"{companion.Name} · creature roster updated.");
    }

    private async Task AddCompanion()
    {
        if (string.IsNullOrWhiteSpace(companionName)) return;
        var companion = new CompanionTurn(Guid.NewGuid().ToString(), companionName.Trim(), companionNote.Trim(), true);
        if (await Commit(State with { Companions = [.. State.Companions ?? [], companion] }, $"{companion.Name} joined."))
            companionName = companionNote = "";
    }

    private Task Dismiss(CompanionTurn turn) => Commit(State with
    {
        Companions = State.Companions?.Where(c => c.Key != turn.Key).ToArray(),
        CompletedCompanions = State.CompletedCompanions?.Where(k => k != turn.Key).ToArray()
    }, $"{turn.Name} dismissed.");

    private Task ToggleCompanion(CompanionTurn turn)
    {
        var done = Completed(turn);
        var resolved = State.CompletedCompanions ?? [];
        return Commit(State with
        {
            CompletedCompanions = done ? resolved.Where(k => k != turn.Key).ToArray() : [.. resolved, turn.Key]
        }, $"{turn.Name} · {(done ? "turn reopened" : "turn resolved")}.");
    }
}
