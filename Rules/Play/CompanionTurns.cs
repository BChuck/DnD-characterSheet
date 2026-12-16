namespace DndCharacterSheet;

public sealed record CompanionTurn(string Key, string Name, string Reminder, bool Custom = false);

// Keep only per-creature changes on the save. Look up the shared stat block by name.
public sealed record CompanionCreature(Guid Id, string TurnKey, string Name, string? Preset, int MaximumHp, int Hp)
{
    public string? InitiativeTurn { get; init; }
    internal CompanionCreature ForTurn(string? turn) => turn != null && turn != InitiativeTurn
        ? NewTurn() with { InitiativeTurn = turn } : this;
    public string[]? Moves { get; init; }
    public Dictionary<string, int>? Spent { get; init; }
    public string[]? Waiting { get; init; }
    public string[]? RechargeAttempts { get; init; }
    public string? RechargeResult { get; init; }
    internal CompanionCreature NewTurn() => this with { Moves = null, RechargeAttempts = null, RechargeResult = null };

    internal CompanionCreature Adjust(int delta) =>
        this with { Hp = (int)Math.Clamp((long)Hp + delta, 0, MaximumHp) };

    internal static bool CanAct(PlayState state, string key)
    {
        var members = state.Creatures?.Where(c => c.TurnKey == key).ToArray();
        return members is not { Length: > 0 } || members.Any(c => c.Hp > 0);
    }
}

// Derive summons from their source so dispelling or losing concentration also retires the turn.
internal static class CompanionTurns
{
    internal static IEnumerable<CompanionTurn> For(PlayState state)
    {
        foreach (var effect in state.Effects.DistinctBy(e => e.Name))
        {
            if (effect.ControlledByOther || effect.ReceivedOffer != null) continue;
            var hint = Reminder(effect.Name, effect.AdvancedVersion == true);
            if (hint != null) yield return new("spell:" + (effect.CompanionId?.ToString() ?? effect.Name), effect.Name, hint);
        }
        if (state.ActiveInfusions?.ContainsKey("Homunculus Servant") == true)
            yield return new("servant", "Homunculus Servant", "Command with a bonus action. Resolve its turn immediately after yours. Normally it Dodges without a command.");
        if (state.Classes.Any(c => c is { Name: "Artificer", Archetype: "Battle Smith", Level: >= 3 }))
            yield return new("defender", "Steel Defender", "Command with a bonus action. Resolve its turn immediately after yours. Normally it Dodges without a command.");
        if (state.Classes.Any(c => c is { Name: "Ranger", Archetype: "Beast Master", Level: >= 3 }))
            yield return new("beast", "Beast companion", "Check your companion’s command cost before moving it and resolving its action.");
        foreach (var companion in state.Companions ?? []) yield return companion;
    }

    internal static string? Reminder(string name, bool advanced) => name.ToLowerInvariant() switch
    {
        "wild companion" or "nature’s bond" or "nature's bond" or "find familiar" or "flock of familiars" =>
            "Use separate initiative for a familiar. Consider Help, scouting or delivering a touch spell. Normally it cannot attack.",
        "wildfire spirit" => "Command with a bonus action. Resolve its turn immediately after yours. Normally it Dodges without a command.",
        "animate dead" or "create undead" or "animate objects" or "danse macabre" or "tiny servant" =>
            "Use a bonus action to issue new orders. Resolve each creature’s movement and action under its current orders.",
        "conjure animals" or "giant insect" when advanced => "Use a bonus action to command the creatures. Resolve each creature’s turn.",
        "conjure animals" or "conjure woodland beings" or "conjure minor elementals" or "conjure celestial" or
        "conjure elemental" or "conjure fey" or "giant insect" or "summon lesser demons" or "summon greater demon" or
        "infernal calling" or "planar ally" => "Check initiative and who controls the creatures. Resolve movement and actions for the entire group.",
        "find steed" or "find greater steed" or "phantom steed" => "Resolve mount movement and any eligible action. Check whether the mount is controlled or independent.",
        "summon beast" or "summon fey" or "summon undead" or "summon shadowspawn" or "summon aberration" or
        "summon construct" or "summon elemental" or "summon celestial" or "summon fiend" or "summon draconic spirit" =>
            "Give verbal orders. Resolve the spirit’s movement and action immediately after your turn. Check the spell slot for scaling.",
        "create homunculus" or "unseen servant" or "simulacrum" or "faithful hound" or "mordenkainen’s faithful hound" or "mordenkainen's faithful hound" =>
            "Check your instructions and resolve the creature’s permitted activity.",
        _ => null
    };

    internal static InitiativeOrder AvailableOrder(InitiativeOrder order, IEnumerable<SavedCharacter> members)
    {
        foreach (var entry in order.Entries.Where(p => p.OwnerId.HasValue))
        {
            var owner = members.FirstOrDefault(m => m.Id == entry.OwnerId);
            if (owner?.Play is not { } play || !For(play).Any(c => c.Key == entry.CompanionKey && CompanionCreature.CanAct(play, c.Key)))
                order = order.Remove(entry.Id);
        }
        return order;
    }
}
