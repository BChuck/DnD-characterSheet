namespace DndCharacterSheet;

internal static class ConcentrationRules
{
    internal const string Duality = "Duality";
    internal const string Overclocked = "Overclocked Concentration";
    internal const string Spellmaster = "Spellmaster";

    internal sealed record Option(string Key, string Label, int Uses = 0)
    {
        internal string Method => Uses > 0 ? Spellmaster : Key;
    }

    internal static ActiveEffect[] Active(PlayState state) => state.Effects.Where(effect => effect.Concentration).ToArray();

    internal static IEnumerable<Option> Options(CharacterReviewData sheet, PlayState state)
    {
        var wizardLevel = state.Classes.FirstOrDefault(entry => entry.Name == "Wizard")?.Level ?? 0;
        if (sheet.Advanced && wizardLevel >= 18 && CharacterStats.Feature(sheet, "Spell Intensity") == Duality)
            yield return new(Duality, Duality);
        if (CanRecordOverclocked(sheet, state) &&
            (state.OverclockedConcentrationKnown || sheet.Features.Any(choice => choice.Value == Overclocked)))
            yield return new(Overclocked, Overclocked);

        if (wizardLevel < 1)
            yield break;
        foreach (var hold in sheet.Strongholds ?? [])
        {
            var level = hold.Parts.FirstOrDefault(part => part.Type == StrongholdType.Tower)?.Level ?? 0;
            if (level > 0)
            {
                var key = SpellmasterKey(hold.Id);
                var left = Math.Max(0, level - state.Uses.GetValueOrDefault(key));
                yield return new(key, $"{Spellmaster} · {hold.Name} ({left}/{level} uses)", level);
            }
        }
    }

    internal static bool CanRecordOverclocked(CharacterReviewData sheet, PlayState state) => sheet.Advanced &&
        state.Classes.Any(entry => entry.Name == "Warlock" && entry.Level >= 15);

    internal static string SpellmasterKey(Guid id) => $"spellmaster:{id}";
    internal static bool IsSpellmasterKey(string key) => key.StartsWith("spellmaster:", StringComparison.Ordinal);

    internal static int? SpellLevel(CharacterReviewData sheet, ActiveEffect effect) => effect.ConcentrationSpellLevel ??
        SpellDetails.LevelFor(effect.Name, effect.AdvancedVersion ?? sheet.Advanced, PlayRules.Books(sheet));

    internal static string? CheckPair(CharacterReviewData sheet, PlayState state, ActiveEffect added, Option option)
    {
        var active = Active(state);
        if (active.Length != 1 || active[0].Name.Equals(added.Name, StringComparison.OrdinalIgnoreCase))
            return "Choose two different spells. End a concentration effect or select normal concentration.";
        if (SpellLevel(sheet, active[0]) is not { } current || SpellLevel(sheet, added) is not { } next)
            return "This benefit requires two spells with known spell levels.";
        if (option.Method == Overclocked && current + next > 5)
            return "Overclocked Concentration allows a combined spell level of 5 or lower. Choose another spell or select normal concentration.";
        if (option.Uses > 0 && state.Uses.GetValueOrDefault(option.Key) >= option.Uses)
            return "Spellmaster has no uses remaining at that tower.";
        return null;
    }

    internal static int SaveDc(CharacterReviewData sheet, PlayState state, int damage)
    {
        var active = Active(state);
        var minimum = active.Length == 2 && active.Any(effect => effect.ConcentrationMethod == Duality)
            ? 10 + active.Sum(effect => SpellLevel(sheet, effect) ?? 0) : 10;
        return Math.Max(minimum, damage / 2);
    }
}
