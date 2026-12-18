namespace DndCharacterSheet;

public sealed record RolledPart(string Label, int Amount);
public sealed record EnemyRoll(string Move, bool Attack, int Total, RolledPart[] Parts);
internal record DmResult(PlayState Next, string Message, int Damage = 0, string Type = "");

internal static class DmEffects
{
    internal static DmResult Damage(SavedCharacter target, RolledPart[] parts, bool nonmagical)
    {
        var state = target.Play ?? PlayState.Start(target.Sheet);
        var rules = new HitRules(target, state);
        if (parts.Length == 0) throw new InvalidOperationException("Enter damage.");
        var total = 0;
        var breakdown = new List<string>();
        // Resolve each type once, then absorb the combined hit and queue one concentration check.
        foreach (var part in parts.GroupBy(p => p.Label))
        {
            var amount = part.Sum(p => p.Amount);
            if (!PlayRules.DamageTypes.Contains(part.Key) || amount is < 0 or > 99999)
                throw new InvalidOperationException("Check the damage amounts and types.");
            var hit = rules.Resolve(amount, part.Key, nonmagical);
            total = checked(total + hit.Damage);
            var reason = hit.Immune ? " · immune" :
                (hit.Resisted ? " · resisted" : "") + (hit.Vulnerable ? " · vulnerable" : "");
            breakdown.Add($"{part.Key} {amount} → {hit.Damage}{reason}");
        }
        var next = HitRules.Apply(state, total, out var absorbed);
        var stats = EquipmentItems.EffectiveSheet(target);
        var conditions = new Conditions(state);
        var bonus = CharacterStats.Modifier(stats, Ability.Constitution)
            + ItemEffectRules.SavingThrow(EquipmentItems.ActiveEffects(target).ToArray(), Ability.Constitution)
            + (target.Sheet.Saves.Contains("Constitution") ? CharacterStats.Proficiency(stats) : 0)
            + (ArtificerSorcererRules.Artificer(stats, state)?.Level >= 20 ? GearState.From(target).Attuned.Length : 0)
            + SubclassFeatureRules.BladesongBonus(stats, state);
        var mode = Conditions.Roll(stats.Feats.Contains("War Caster"), conditions.Level("Strife") >= 2 || conditions.Save(Ability.Constitution));
        next = rules.QueueSave(next, total, stats, bonus, mode);
        if (absorbed > 0) breakdown.Add($"{absorbed} absorbed by temporary HP");
        if (next.Checks.Length > state.Checks.Length) breakdown.Add($"Concentration save DC {next.Checks[^1].Dc}");
        if (TransformationRules.Active(state) != null && TransformationRules.Active(next) == null)
            breakdown.Add("Returned to normal form");
        return new(next, string.Join(" · ", breakdown), total, parts.First().Label);
    }

    internal static DmResult Heal(SavedCharacter target, int amount)
    {
        var state = target.Play ?? PlayState.Start(target.Sheet);
        if (!PlayRules.CanRegainHp(state)) throw new InvalidOperationException("Chill Touch prevents healing.");
        if (amount is < 1 or > 99999) throw new InvalidOperationException("Enter a positive healing amount.");
        var max = PlayRules.MaxHp(EquipmentItems.EffectiveSheet(target), state);
        var next = TransformationRules.Heal(state, amount, max);
        var gain = TransformationRules.CurrentHp(next) - TransformationRules.CurrentHp(state);
        if (gain <= 0) throw new InvalidOperationException("Already at maximum HP.");
        return new(next, $"Restored {gain} HP");
    }

    internal static DmResult Condition(SavedCharacter target, string name, int rounds, bool remove)
    {
        var state = target.Play ?? PlayState.Start(target.Sheet);
        if (!Conditions.Common.Contains(name) && !(target.Sheet.Advanced && Conditions.Advanced.Contains(name)))
            throw new InvalidOperationException("Choose a condition for this ruleset.");
        var existing = state.Effects.FirstOrDefault(e => e.AffectsSelf && (e.Name == name ||
            name == "Frightened" && e.Name == Conditions.HiddenFear));
        if (remove)
        {
            if (existing == null) throw new InvalidOperationException($"No active {name} condition.");
            return new(state with { Effects = state.Effects.Where(e => !ReferenceEquals(e, existing)).ToArray() }, $"End {name}");
        }
        if (new HitRules(target, state).ImmuneTo(name)) throw new InvalidOperationException($"Immune to {name}.");
        if (existing != null) throw new InvalidOperationException($"{name} is already active.");
        if (rounds < 0) throw new InvalidOperationException("Enter zero or more rounds.");
        var effect = new ActiveEffect(name, rounds, AffectsSelf: true, Summary: Conditions.Summary(name, target.Sheet.Advanced));
        var next = state with { Effects = [.. state.Effects, effect] };
        if (new Conditions(next).NoActions)
            next = next with { Effects = next.Effects.Where(e => !e.Concentration).ToArray() };
        return new(next, $"Apply {name} · " + (rounds == 0 ? "until removed" : $"{rounds} rounds"));
    }

    internal static SavedCharacter Record(SavedCharacter target, DmResult result, string source, bool areaResult = false)
    {
        var before = target.Play ?? PlayState.Start(target.Sheet);
        result = result with { Next = HitRules.CleanUp(result.Next) };
        var at = DateTimeOffset.UtcNow;
        var entry = new PlayEvent(at, $"{source} · {result.Message}",
            TransformationRules.CurrentHp(result.Next) - TransformationRules.CurrentHp(before)) { FromDm = true, AreaResult = areaResult };
        return target with
        {
            Play = result.Next, SavedAt = at,
            RecentActivity = [entry, .. (target.RecentActivity ?? []).Take(59)],
            Reminders = ReminderRules.Evaluate(target.Reminders, before, result.Next, at,
                result.Damage > 0 ? ReminderTrigger.Damage : null, result.Type)
        };
    }
}
