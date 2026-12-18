namespace DndCharacterSheet;

public sealed record Participant(Guid Id, string Name, int Score, bool Guest = false,
    Guid? OwnerId = null, string? CompanionKey = null)
{
    // Kept on the encounter entry so identical creatures have independent state.
    public CompanionCreature? Enemy { get; init; }
    public string[]? EnemyConditions { get; init; }
    public bool Paper { get; init; }
    // Older orders recorded paper rolls only in their display text.
    internal bool IsNpc => Guest && OwnerId == null;
    internal bool IsPaper => Paper || RollDetail?.StartsWith("Paper total", StringComparison.Ordinal) == true;
    public string? RollDetail { get; init; }
}

public sealed record InitiativeOrder(Participant[] Entries, int Round = 0, Guid? Current = null)
{
    // A shared invitation exists before the first roll. A new id distinguishes
    // the next encounter from refreshes and later rounds of the current one.
    public Guid? LobbyId { get; init; }
    public Guid[]? Skipped { get; init; }
    // A repeated poll or a sheet reload must never refresh actions twice.
    internal string? TurnKey => Current is Guid id ? $"{LobbyId:N}/{Round}/{id:N}" : null;
    internal Participant? TableTurn => Entries.FirstOrDefault(p => p.Id == Current && (p.IsPaper || p.IsNpc));
    internal bool ShouldStart(Guid id, PlayState play) => play.InCombat && Current == id && play.SharedTurn != TurnKey;
    internal bool Gathering => LobbyId.HasValue && Round == 0;
    internal bool HasRoll(Guid id) => Entries.Any(p => p.Id == id);
    internal bool IsSkipped(Guid id) => Skipped?.Contains(id) == true;
    internal bool CanBegin(IEnumerable<Guid> members) => Gathering && members.Any(HasRoll) &&
        members.All(id => HasRoll(id) || IsSkipped(id));

    internal InitiativeOrder SetSkipped(Guid id, bool skip) => !Gathering || HasRoll(id) ? this :
        this with { Skipped = skip ? [.. (Skipped ?? []).Append(id).Distinct()] :
            (Skipped ?? []).Where(item => item != id).ToArray() };

    internal Participant? Next => Entries.Length == 0 ? null :
        Entries[(Array.FindIndex(Entries, p => p.Id == Current) + 1) % Entries.Length];

    // Only an explicit End Turn can trigger end-of-turn party benefits.
    public Guid? FinishedPlayer { get; init; }
    public Guid? FinishedTurnId { get; init; }
    internal InitiativeOrder Advance(bool completed = false) => Next is not { } next ? this :
        this with
        {
            Current = next.Id, Round = Round + (next == Entries[0] ? 1 : 0),
            FinishedPlayer = completed ? Current : null,
            FinishedTurnId = completed && Current.HasValue ? Guid.NewGuid() : null
        };

    internal InitiativeOrder Put(Participant entry) => this with
    {
        Skipped = Skipped?.Where(id => id != entry.Id).ToArray(),
        Entries = Entries.Where(p => p.Id != entry.Id).Append(entry).OrderByDescending(p => p.Score).ToArray()
    };

    internal InitiativeOrder Remove(Guid id)
    {
        var remaining = Entries.Where(p => p.Id != id).ToArray();
        if (remaining.Length == 0) return Gathering ? this with { Entries = [] } : new([]);
        return (Current == id ? Advance() : this) with { Entries = remaining };
    }
}
