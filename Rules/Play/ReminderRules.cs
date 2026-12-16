namespace DndCharacterSheet;

internal static class ReminderRules
{
    internal static string Label(ReminderTrigger trigger) => trigger switch
    {
        ReminderTrigger.CombatStart => "Combat starts",
        ReminderTrigger.TurnStart => "My turn starts",
        ReminderTrigger.TurnEnd => "My turn ends",
        ReminderTrigger.Round => "Start of a specific round",
        ReminderTrigger.CombatEnd => "Combat ends",
        ReminderTrigger.Attack => "I make an attack",
        ReminderTrigger.Spell => "I cast a spell",
        ReminderTrigger.Damage => "I take damage",
        ReminderTrigger.LowHp => "HP drops to or below",
        ReminderTrigger.EffectStarted => "An effect starts",
        ReminderTrigger.EffectEnded => "An effect ends",
        ReminderTrigger.ShortRest => "Short rest completed",
        ReminderTrigger.LongRest => "Long rest completed",
        ReminderTrigger.Dawn => "Dawn recorded",
        _ => "Unknown trigger"
    };

    internal static string Describe(CustomReminder rule) => rule.Trigger switch
    {
        ReminderTrigger.Round => $"Round {rule.Number} starts",
        ReminderTrigger.LowHp => $"HP drops to {rule.Number} or less",
        _ => Label(rule.Trigger) + (string.IsNullOrWhiteSpace(rule.Filter) ? "" : $" · {rule.Filter}")
    };

    // Compare the committed states once. Opening the sheet or reconnecting cannot re-fire a rule.
    internal static CustomReminder[]? Evaluate(CustomReminder[]? rules, PlayState before, PlayState after,
        DateTimeOffset at, ReminderTrigger? action = null, string detail = "")
    {
        if (rules is not { Length: > 0 }) return rules;
        var start = after.InCombat && after.TurnActive &&
            (!before.InCombat || !before.TurnActive || before.Round != after.Round);
        return rules.Select(rule =>
        {
            if (!rule.Enabled) return rule;
            bool Matches(string name) => string.IsNullOrWhiteSpace(rule.Filter) ||
                name.Contains(rule.Filter, StringComparison.OrdinalIgnoreCase);
            bool Changed(PlayState from, PlayState to) => to.Effects.Any(effect => Matches(effect.Name) &&
                !from.Effects.Any(old => string.Equals(old.Name, effect.Name, StringComparison.OrdinalIgnoreCase)));
            var hit = rule.Trigger switch
            {
                ReminderTrigger.CombatStart => !before.InCombat && after.InCombat,
                ReminderTrigger.CombatEnd => before.InCombat && !after.InCombat,
                ReminderTrigger.TurnStart => start,
                ReminderTrigger.TurnEnd => before.InCombat && before.TurnActive && after.InCombat && !after.TurnActive,
                ReminderTrigger.Round => start && after.Round == rule.Number,
                ReminderTrigger.LowHp => TransformationRules.CurrentHp(before) > rule.Number &&
                    TransformationRules.CurrentHp(after) <= rule.Number,
                ReminderTrigger.EffectStarted => Changed(before, after),
                ReminderTrigger.EffectEnded => Changed(after, before),
                _ => rule.Trigger == action && Matches(detail)
            };
            return hit ? rule with { Pending = at, Enabled = rule.Repeat } : rule;
        }).ToArray();
    }
}
