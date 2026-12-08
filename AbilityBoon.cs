namespace DndCharacterSheet;

public sealed record AbilityBoon(Guid Id, Ability Ability, int Increase, string Source);

internal static class AbilityBoonRules
{
    internal static SavedCharacter Apply(SavedCharacter character, AbilityBoon boon, bool remove)
    {
        var sheet = character.Sheet;
        var scores = sheet.Scores.ToArray();
        scores[(int)boon.Ability] = checked(scores[(int)boon.Ability] + (remove ? -boon.Increase : boon.Increase));
        var updated = sheet with
        {
            Scores = scores,
            AbilityBoons = remove ? sheet.Boons.Where(entry => entry.Id != boon.Id).ToArray() : [.. sheet.Boons, boon]
        };
        if (Enum.TryParse<Ability>(sheet.Magic.Ability, out var spellAbility) && spellAbility == boon.Ability)
        {
            var attack = ReviewRules.Proficiency(updated) + ReviewRules.Modifier(updated, spellAbility);
            updated = updated with { Magic = sheet.Magic with { AttackBonus = attack, SaveDc = 8 + attack } };
        }

        var play = character.Play;
        if (boon.Ability == Ability.Constitution && play is not null)
        {
            var maxHp = PlayRules.MaxHp(updated, play.HitPointsFromLevels);
            var change = maxHp - PlayRules.MaxHp(sheet, play.HitPointsFromLevels);
            if (play.HitPoints > 0)
                play = play with { HitPoints = Math.Clamp(play.HitPoints + change, 1, maxHp) };
        }

        return character with { Sheet = updated, Play = play, SavedAt = DateTimeOffset.UtcNow };
    }
}
