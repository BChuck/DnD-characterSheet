namespace DndCharacterSheet;

internal static class RestRules
{
    internal sealed record HitDicePool(int Sides, int Maximum, int Spent)
    {
        internal int Available => Maximum - Spent;
    }

    internal static HitDicePool[] HitDice(CharacterReviewData sheet, PlayState? play)
    {
        var classes = play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)];
        return classes.GroupBy(entry => CharacterStats.HitDie(sheet with { ClassName = entry.Name }))
            .OrderByDescending(group => group.Key)
            .Select(group =>
            {
                var maximum = group.Sum(entry => entry.Level);
                // Halve the combined pool, carrying odd dice between die sizes.
                if (new Conditions(play).Level("Fatigue") >= 5)
                {
                    var prior = classes.Where(c => CharacterStats.HitDie(sheet with { ClassName = c.Name }) > group.Key).Sum(c => c.Level);
                    maximum = (maximum + prior % 2) / 2;
                }
                return new HitDicePool(group.Key, maximum, Math.Clamp(play?.SpentHitDice?.GetValueOrDefault(group.Key) ?? 0, 0, maximum));
            }).ToArray();
    }

    internal static Dictionary<int, int> RecoverHitDice(CharacterReviewData sheet, PlayState play)
    {
        var remainingRecovery = Math.Max(1, sheet.CharacterLevel / 2);
        var spentHitDice = new Dictionary<int, int>();
        foreach (var pool in HitDice(sheet, play with { Effects = [] }))
        {
            var recovered = Math.Min(pool.Spent, remainingRecovery);
            remainingRecovery -= recovered;
            if (pool.Spent > recovered)
                spentHitDice.Add(pool.Sides, pool.Spent - recovered);
        }
        return spentHitDice;
    }

    internal static bool CanSpendHitDie(CharacterReviewData sheet, PlayState play, int sides) =>
        !play.InCombat && play.HitPoints < PlayRules.MaxHp(sheet, play) &&
        PlayRules.CanRegainHp(play) && HitDice(sheet, play).Any(pool => pool.Sides == sides && pool.Available > 0);

    internal static PlayState? SpendHitDie(CharacterReviewData sheet, PlayState play, int sides, int roll)
    {
        if (roll < 1 || roll > sides || !CanSpendHitDie(sheet, play, sides))
            return null;
        var spent = new Dictionary<int, int>(play.SpentHitDice ?? []);
        spent[sides] = Math.Max(0, spent.GetValueOrDefault(sides)) + 1;
        var healing = Math.Max(0, roll + CharacterStats.Modifier(sheet, Ability.Constitution));
        return play with
        {
            SpentHitDice = spent,
            HitPoints = Math.Min(PlayRules.MaxHp(sheet, play), play.HitPoints + healing)
        };
    }
}
