using System.Text.RegularExpressions;

namespace DndCharacterSheet;

internal static partial class SpellStatusRules
{
    // Some instantaneous spells impose a condition that lasts beyond the cast.
    private static readonly Dictionary<string, (int Rounds, string Summary)> Riders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ray of Frost"] = (1, "On a hit, the target’s Speed is reduced by 10 feet until the start of the caster’s next turn."),
        ["Chill Touch"] = (1, "On a hit, the target can’t regain HP until the start of the caster’s next turn. An undead target also has disadvantage on attacks against the caster until the end of that turn."),
        ["Vicious Mockery"] = (1, "An affected target has disadvantage on its next attack roll before the end of its next turn."),
        ["Mind Sliver"] = (1, "On a failed save, subtract 1d4 from the target’s next saving throw before the end of the caster’s next turn."),
        ["Shocking Grasp"] = (1, "On a hit, the target can’t take reactions until the start of its next turn."),
        ["Frostbite"] = (1, "On a failed save, the target has disadvantage on its next weapon attack before the end of its next turn."),
        ["Power Word Stun"] = (0, "An eligible target is stunned. It can repeat its Constitution save at the end of each of its turns."),
        ["Feeblemind"] = (0, "On a failed save, Intelligence and Charisma become 1 and the spell restricts speech and magic. End it when the target recovers."),
        ["Contagion"] = (0, "Track the ongoing disease or saving throws and end the effect when the target recovers.")
    };

    internal static ActiveEffect? FromSpell(string name, ChoiceInfo info, bool advanced)
    {
        if (advanced && name == "Mass Heal")
            return new(name, 10, Summary: "Distribute any remaining healing over the next minute.", AdvancedVersion: true);
        switch (HitPointEffects.Source(name))
        {
            case HitPointEffects.Aid:
                return new(HitPointEffects.Aid, 4800, Summary: "Increases current and maximum HP by 5 per slot level above 1st.", AdvancedVersion: advanced, CastSlot: 2);
            case HitPointEffects.Feast:
                return new(HitPointEffects.Feast, 14400, Summary: "After eating, each participant gains a 2d10 increase to maximum HP for 24 hours.", AdvancedVersion: advanced);
            case HitPointEffects.Investments:
                return new(HitPointEffects.Investments, 14400, Summary: "The Wealth destiny grants 2d10 current and maximum HP. Resolve the cost and other benefits at the table.", AdvancedVersion: true);
            case HitPointEffects.Harm:
                return new(HitPointEffects.Harm, 600, Summary: "Record the maximum HP reduction after resolving the damage and saving throw.", AdvancedVersion: advanced);
            case HitPointEffects.LifeDrain:
                return new(HitPointEffects.LifeDrain, 0, Summary: "Use the duration specified by the attack. Common 2014 life drains end at the next long rest.", AdvancedVersion: advanced) { EndsOnLongRest = true };
            case HitPointEffects.Restoration:
                return new(HitPointEffects.Restoration, 0, Summary: "Choose one maximum HP reduction on the recipient’s sheet to end.", AdvancedVersion: advanced);
            case HitPointEffects.Homunculus:
                return new(HitPointEffects.Homunculus, 0, Summary: "Your homunculus is active. After a short rest, you can spend Hit Dice to increase its HP until your next long rest.", AdvancedVersion: advanced);
        }
        var duration = info.Benefits.FirstOrDefault(fact => fact.StartsWith("Duration:", StringComparison.OrdinalIgnoreCase));
        var concentration = duration?.Contains("concentration", StringComparison.OrdinalIgnoreCase) == true ||
            duration?.Contains("coneentration", StringComparison.OrdinalIgnoreCase) == true;
        if (Riders.TryGetValue(name, out var rider))
            return new(name, rider.Rounds, concentration, Summary: rider.Summary, AdvancedVersion: advanced);

        var match = Duration().Match(duration ?? "");
        if (match.Success)
        {
            var digits = match.Groups[1].Value;
            if (digits is "I" or "l")
                digits = "1";
            if (int.TryParse(digits, out var count) && count is > 0 and <= 1000)
            {
                var multiplier = match.Groups[2].Value.ToLowerInvariant() switch
                {
                    "minute" => 10, "hour" => 600, "day" => 14400, "week" => 100800,
                    "month" => 432000, "year" => 5256000, _ => 1
                };
                var rounds = (int)Math.Min((long)count * multiplier, int.MaxValue);
                return new(name, rounds, concentration, Summary: Summary(name, info, advanced), AdvancedVersion: advanced);
            }
        }
        if (concentration || duration?.Contains("until", StringComparison.OrdinalIgnoreCase) == true ||
            duration?.Contains("special", StringComparison.OrdinalIgnoreCase) == true)
            return new(name, 0, concentration, Summary: Summary(name, info, advanced), AdvancedVersion: advanced);

        // Instantaneous summons can remain in play after casting, until dismissed at the table.
        if (CompanionTurns.Reminder(name, advanced) is { } reminder)
            return new(name, 0, Summary: reminder, AdvancedVersion: advanced);
        if (TurnRider().IsMatch(info.Description ?? ""))
            return new(name, 1, Summary: Summary(name, info, advanced), AdvancedVersion: advanced);
        return null;
    }

    private static string Summary(string name, ChoiceInfo info, bool advanced) => name switch
    {
        "Bless" => "Affected targets add 1d4 to attack rolls and saving throws.",
        "Bane" => "Affected targets subtract 1d4 from attack rolls and saving throws.",
        "Shield of Faith" => "+2 AC at base spell level while the effect lasts.",
        "Slow" when advanced => "On a failed save: half Speed, −2 AC and Dexterity saves, no reactions, either an action or a bonus action, and at most one attack per turn. Action spells may be delayed. On a successful save the target is rattled until the end of its next turn instead.",
        "Slow" => "Half Speed, −2 AC and Dexterity saves, no reactions, either an action or a bonus action, and at most one attack per turn. Action spells may be delayed.",
        "Hold Person" or "Hold Monster" => "An affected target is paralyzed. Follow the spell’s repeated saving throw rules.",
        "Blindness/Deafness" => "The affected target is blinded or deafened. It can repeat its save at the end of each turn.",
        "Faerie Fire" => "An outlined target can’t benefit from invisibility, and visible outlined targets grant advantage to attackers.",
        "Haste" => "+2 AC, double Speed, advantage on Dexterity saves, and one restricted extra action per turn. Lethargy follows when it ends.",
        _ => info.Description?.Trim() is { Length: > 0 } description
             ? description : info.Benefits.FirstOrDefault(fact => fact.StartsWith("Effect:", StringComparison.OrdinalIgnoreCase)) ?? ""
    };

    [GeneratedRegex(@"(?:\b(\d+|I|l)\s*[- ]?\s*(round|minute|hour|day|week|month|year))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Duration();

    [GeneratedRegex(@"\b(?:until|before) the (?:start|end) of (?:your|its|the target.s|their) next turn", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TurnRider();
}

