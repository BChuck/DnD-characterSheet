using System.Text.RegularExpressions;

namespace DndCharacterSheet.Pages.Play;

public partial class PlayControls
{
    private static readonly Regex SaveAbility = new(
        @"\b(Strength|Dexterity|Constitution|Intelligence|Wisdom|Charisma)(?=\s+(?:saving throw|save)\b|\s+(?:halves|negates|partial)\b|\s*$)",
        RegexOptions.IgnoreCase);
    private static readonly Regex DamageDice = new(
        @"\b(?<count>\d+)d(?<sides>\d+)(?<flat>\s*[+−-]\s*\d+)?\s+(?<type>acid|bludgeoning|cold|fire|force|lightning|necrotic|piercing|poison|psychic|radiant|slashing|thunder)\b",
        RegexOptions.IgnoreCase);
    private static readonly Regex DamageScaling = new(
        @"damage increases by\s+(?<count>\d+)d(?<sides>\d+)\s+for each slot level", RegexOptions.IgnoreCase);

    private string RollReminder(Move move)
    {
        var (roll, damage) = SpellReminders(move);
        return JoinReminders(roll, damage);
    }

    private static string JoinReminders(string roll, string damage) =>
        string.Join(" · ", new[] { roll, damage }.Where(text => text.Length > 0));

    private (string Roll, string Damage) SpellReminders(Move move)
    {
        if (move.SpellLevel < 0)
            return ("", "");
        var name = move.ItemSpell?.Spell.Name ?? SpellRowName(move);
        var info = customSpells.FirstOrDefault(spell => spell.Name == name)?.ToInfo() ??
            SpellDetails.For(name, null, Sheet.Advanced, PlayRules.Books(Sheet));
        var saveFact = info.Benefits.FirstOrDefault(fact => fact.StartsWith("Saving Throw:", StringComparison.OrdinalIgnoreCase) ||
            fact.StartsWith("Save:", StringComparison.OrdinalIgnoreCase));
        var savingThrow = SaveAbility.Match(saveFact ?? info.Description);
        var hasAttack = Regex.IsMatch(info.Description, @"\b(?:melee|ranged) spell attack\b", RegexOptions.IgnoreCase);
        var dc = Stats.Magic.SaveDc;
        var attack = Stats.Magic.AttackBonus;
        if (move.ItemSpell is { } source)
        {
            if (source.StoredIndex >= 0)
            {
                var stored = ItemSpellRules.StoredSpells(Character, source.Item).ElementAtOrDefault(source.StoredIndex);
                dc = stored?.SaveDc;
                attack = stored?.AttackBonus;
            }
            else
            {
                dc = source.Spell.Dc ?? dc;
                attack = source.Spell.AttackBonus ?? attack;
            }
        }
        else if (move.Label.EndsWith(" · Drow Magic", StringComparison.Ordinal))
        {
            attack = CharacterStats.Proficiency(Sheet) + CharacterStats.Modifier(Stats, Ability.Charisma);
            dc = 8 + attack;
        }

        var parts = new List<string>();
        if (hasAttack)
            parts.Add((attack is { } bonus ? $"{CharacterStats.Signed(bonus)} spell attack" : "Spell attack") +
                ConditionsNow.Attack(Enum.TryParse<Ability>(Stats.Magic.Ability, true, out var casting) ? casting : Ability.Charisma,
                    info.Description.Contains("melee spell attack", StringComparison.OrdinalIgnoreCase), Sheet.Advanced));
        if (savingThrow.Success)
        {
            var ability = savingThrow.Value[..3].ToUpperInvariant();
            parts.Add(dc is { } difficulty ? $"DC {difficulty} {ability} save" : $"{ability} save");
        }
        return (string.Join(" · ", parts), SpellDamageReminder(name, move, info));
    }

    private string SpellDamageReminder(string name, Move move, ChoiceInfo info)
    {
        var rank = CastRank(move);
        if (name == "Magic Missile")
            return $"{rank + 2} darts, 1d4+1 force each";
        var description = info.Description;
        var baseText = Regex.Split(description, @"(?:Cast at|At) Higher Levels", RegexOptions.IgnoreCase)[0];
        var hits = DamageDice.Matches(baseText).DistinctBy(match => match.Value, StringComparer.OrdinalIgnoreCase).ToArray();
        if (hits.Length == 0)
            return "";
        var hit = hits[0];
        var count = int.Parse(hit.Groups["count"].Value);
        var sides = hit.Groups["sides"].Value;
        var flat = hit.Groups["flat"].Value.Replace(" ", "");
        var type = hit.Groups["type"].Value.ToLowerInvariant();
        var tier = Sheet.CharacterLevel >= 17 ? 4 : Sheet.CharacterLevel >= 11 ? 3 : Sheet.CharacterLevel >= 5 ? 2 : 1;
        if (name == "Eldritch Blast")
            return $"{tier} {(tier == 1 ? "beam" : "beams")}, {count}d{sides}{flat} {type} each";
        if (name == "Scorching Ray")
            return $"{rank + 1} rays, {count}d{sides}{flat} {type} each";
        if (name == "Toll the Dead")
            return $"{tier}d8 necrotic, or {tier}d12 if target is missing HP";
        if (move.SpellLevel == 0 && Regex.IsMatch(description, @"damage increases.{0,70}\b5th level\b", RegexOptions.IgnoreCase))
            count *= tier;
        var scaling = DamageScaling.Match(description);
        var baseRank = move.ItemSpell is null ? move.SpellLevel : SpellDetails.LevelFor(name, Sheet.Advanced, PlayRules.Books(Sheet));
        if (scaling.Success && scaling.Groups["sides"].Value == sides && baseRank is > 0 && rank > baseRank)
            count += int.Parse(scaling.Groups["count"].Value) * (rank - baseRank.Value);
        return string.Join(" · ", new[] { $"{count}d{sides}{flat} {type}" }.Concat(hits.Skip(1).Take(2).Select(match => match.Value)));
    }
}
