namespace DndCharacterSheet;

public enum ItemEffectKind
{
    Enhancement, ArmorClass, SavingThrow, SkillCheck, AbilityFloor,
    Resistance, Immunity, Vulnerability, WalkingSpeed, MinimumSpeed,
    JumpMultiplier, IgnoreArmorSpeedPenalty, Initiative, PassiveTrait,
    SpellAttack, SpellSaveDc, Darkvision
}

public sealed record ItemEffect(ItemEffectKind Kind, int Amount = 0, string Target = "", bool UnarmoredOnly = false);

internal static class ItemEffectRules
{
    internal static IEnumerable<ItemEffect> Read(ItemEffects? effects)
    {
        if (effects is null) yield break;
        if (effects.Rows is { } rows)
        {
            foreach (var row in rows) yield return row;
            yield break;
        }

        var unarmored = effects.UnarmoredOnly;
        if (effects.Enhancement != 0) yield return new(ItemEffectKind.Enhancement, effects.Enhancement, UnarmoredOnly: unarmored);
        if (effects.ArmorClass != 0) yield return new(ItemEffectKind.ArmorClass, effects.ArmorClass, UnarmoredOnly: unarmored);
        if (effects.Saves != 0) yield return new(ItemEffectKind.SavingThrow, effects.Saves, UnarmoredOnly: unarmored);
        if (effects.Speed != 0) yield return new(ItemEffectKind.WalkingSpeed, effects.Speed, UnarmoredOnly: unarmored);
        if (effects.MinimumSpeed > 0) yield return new(ItemEffectKind.MinimumSpeed, effects.MinimumSpeed, UnarmoredOnly: unarmored);
        if (effects.JumpMultiplier > 1) yield return new(ItemEffectKind.JumpMultiplier, effects.JumpMultiplier, UnarmoredOnly: unarmored);
        if (effects.IgnoreArmorSpeedPenalty) yield return new(ItemEffectKind.IgnoreArmorSpeedPenalty, UnarmoredOnly: unarmored);
        if (effects.Resistance.Length > 0) yield return new(ItemEffectKind.Resistance, Target: effects.Resistance, UnarmoredOnly: unarmored);
        if (effects.AbilityFloor is { } floor) yield return new(ItemEffectKind.AbilityFloor, floor.Score, floor.Ability.ToString(), unarmored);
    }

    internal static bool SameDefinition(ItemDefinition? first, ItemDefinition? second) =>
        first is null || second is null ? first == second :
        first with { Effects = null, ExtraDamage = null, StoredSpells = null } == second with { Effects = null, ExtraDamage = null, StoredSpells = null } &&
        (first.StoredSpells is null) == (second.StoredSpells is null) &&
        (first.StoredSpells ?? []).SequenceEqual(second.StoredSpells ?? []) &&
        Read(first.Effects).SequenceEqual(Read(second.Effects)) &&
        (first.ExtraDamage ?? []).SequenceEqual(second.ExtraDamage ?? []);

    internal static int Total(IEnumerable<ItemEffect> effects, ItemEffectKind kind) =>
        effects.Where(effect => effect.Kind == kind).Sum(effect => effect.Amount);

    internal static int Maximum(IEnumerable<ItemEffect> effects, ItemEffectKind kind, int minimum) =>
        effects.Where(effect => effect.Kind == kind).Select(effect => effect.Amount).DefaultIfEmpty(minimum).Max();

    internal static int SavingThrow(IEnumerable<ItemEffect> effects, Ability ability) =>
        effects.Where(effect => effect.Kind == ItemEffectKind.SavingThrow &&
            (effect.Target.Length == 0 || effect.Target == ability.ToString())).Sum(effect => effect.Amount);

    internal static int SkillCheck(IEnumerable<ItemEffect> effects, string skill) =>
        effects.Where(effect => effect.Kind == ItemEffectKind.SkillCheck && effect.Target == skill).Sum(effect => effect.Amount);

    internal static bool HasDamageType(IEnumerable<ItemEffect> effects, ItemEffectKind kind, string type) =>
        effects.Any(effect => effect.Kind == kind && effect.Target.Equals(type, StringComparison.OrdinalIgnoreCase));

    internal static string Describe(ItemEffect row)
    {
        var signed = CharacterStats.Signed(row.Amount);
        var text = row.Kind switch
        {
            ItemEffectKind.Enhancement => $"Enhancement {signed}",
            ItemEffectKind.ArmorClass => $"{signed} AC",
            ItemEffectKind.SavingThrow => row.Target.Length == 0 ? $"{signed} to all saving throws" : $"{signed} to {row.Target} saving throws",
            ItemEffectKind.SkillCheck => $"{signed} to {row.Target} checks",
            ItemEffectKind.AbilityFloor => $"{row.Target} becomes {row.Amount} if lower while equipped",
            ItemEffectKind.Resistance => $"{row.Target} resistance",
            ItemEffectKind.Immunity => $"{row.Target} immunity",
            ItemEffectKind.Vulnerability => $"{row.Target} vulnerability",
            ItemEffectKind.WalkingSpeed => $"{signed} ft. walking speed",
            ItemEffectKind.MinimumSpeed => $"Base walking speed at least {row.Amount} ft.",
            ItemEffectKind.JumpMultiplier => $"Jump distance ×{row.Amount}",
            ItemEffectKind.IgnoreArmorSpeedPenalty => "Ignores armor Strength speed penalty",
            ItemEffectKind.Initiative => $"{signed} initiative",
            ItemEffectKind.SpellAttack => $"{signed} to spell attacks",
            ItemEffectKind.SpellSaveDc => $"{signed} to spell save DC",
            ItemEffectKind.Darkvision => $"Darkvision up to {row.Amount} ft.",
            _ => row.Target
        };
        return row.UnarmoredOnly ? $"{text} · only without armor or a shield" : text;
    }
}
