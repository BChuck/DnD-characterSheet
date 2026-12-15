namespace DndCharacterSheet;

internal static class HitPointEffects
{
    internal const string Aid = "Aid";
    internal const string Feast = "Heroes’ Feast";
    internal const string Investments = "Wise Investments";
    internal const string Harm = "Harm";
    internal const string LifeDrain = "Life Drain";
    internal const string Restoration = "Greater Restoration";
    internal const string Homunculus = "Create Homunculus";
    internal const string HomunculusTransfer = "Homunculus Hit Dice";

    internal static string Source(string name) => name.Trim().Replace('’', '\'').ToUpperInvariant() switch
    {
        "AID" => Aid,
        "HEROES' FEAST" or "HERO'S FEAST" or "HEROES FEAST" => Feast,
        "WISE INVESTMENTS" => Investments,
        "HARM" => Harm,
        "LIFE DRAIN" => LifeDrain,
        "GREATER RESTORATION" => Restoration,
        "CREATE HOMUNCULUS" => Homunculus,
        _ => name.Trim()
    };

    internal static int AidBonus(int slot) => 5 * (Math.Clamp(slot, 2, 9) - 1);
    internal static int RollFeast() => Random.Shared.Next(1, 11) + Random.Shared.Next(1, 11);

    internal static int Bonus(ActiveEffect effect) => Source(effect.Name) == Aid
        ? AidBonus(effect.CastSlot) : Math.Clamp(effect.MaxHpBonus, -9999, 9999);

    internal static bool ChangesMaximum(ActiveEffect effect) => Bonus(effect) != 0 ||
        Source(effect.Name) is Feast or Investments or Harm or LifeDrain;

    internal static bool AuraProtects(PlayState play) =>
        play.Effects.Any(effect => effect.AffectsSelf && effect.Name == "Aura of Life" && effect.AdvancedVersion != true);

    internal static string? ReductionProtection(PlayState play) => AuraProtects(play) ? "Aura of Life" :
        (TransformationRules.Active(play) is not { } form || !TransformationRules.ReplacesFeatures(form)) &&
        play.Classes.Any(entry => entry is { Name: "Wizard", Archetype: "School of Necromancy", Level: >= 10 })
            ? "Inured to Undeath" : null;

    private static IEnumerable<ActiveEffect> StrongestEffects(PlayState play) => play.Effects
        .Where(effect => effect.AffectsSelf && Bonus(effect) != 0)
        .GroupBy(effect => Source(effect.Name), StringComparer.OrdinalIgnoreCase)
        .SelectMany(group => group.Key == LifeDrain ? group : group.OrderByDescending(effect => Math.Abs(Bonus(effect))).Take(1));

    internal static int MaximumBonus(PlayState play) => StrongestEffects(play).Sum(Bonus) -
        ItemCurseRules.Active(play).Sum(entry => Math.Clamp(entry.Curse.MaxHpReduction, 0, 9999));

    internal static PlayState Reconcile(PlayState previous, PlayState next, CharacterReviewData sheet)
    {
        var before = StrongestEffects(previous).ToArray();
        var after = StrongestEffects(next).ToArray();
        var aidChange = after.Where(effect => Source(effect.Name) == Aid).Sum(Bonus) -
            before.Where(effect => Source(effect.Name) == Aid).Sum(Bonus);
        var previousFeast = before.Where(effect => Source(effect.Name) == Feast).Sum(Bonus);
        var feastGain = Math.Max(0, after.Where(effect => Source(effect.Name) == Feast && effect.AdvancedVersion != true).Sum(Bonus) - previousFeast);
        var investmentsGain = Math.Max(0, after.Where(effect => Source(effect.Name) == Investments).Sum(Bonus) -
            before.Where(effect => Source(effect.Name) == Investments).Sum(Bonus));
        return next with { HitPoints = Math.Clamp(next.HitPoints + aidChange + feastGain + investmentsGain, 0, PlayRules.MaxHp(sheet, next)) };
    }
}
