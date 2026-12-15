namespace DndCharacterSheet;

internal static class MetamagicInfo
{
    internal static bool UsesSpellRank(string name) => name is "Twinned Spell" or "Echo Spell" or "Intense Spell";

    internal static int PointCost(string name, int rank) => name switch
    {
        "Twinned Spell" or "Intense Spell" => Math.Max(1, rank),
        "Echo Spell" => rank switch { <= 1 => 2, 2 => 3, 3 => 5, 4 => 6, _ => 7 },
        "Quickened Spell" or "Seeking Spell" or "Reflexive Spell" or "Refracting Spell" => 2,
        "Heightened Spell" => 3,
        "Consumptive Spell" => 4,
        "Contingent Spell" => 6,
        "" => 0,
        _ => 1
    };

    internal static ChoiceInfo? For(string name, bool advanced)
    {
        var rule = name switch
        {
            "Careful Spell" when advanced => ("1 point", "For an area spell, choose up to your Charisma modifier in creatures (minimum one). The chosen creatures are unaffected."),
            "Careful Spell" => ("1 point", "Choose up to your Charisma modifier in creatures (minimum one). They automatically pass their saves against the spell."),
            "Distant Spell" => ("1 point", $"Double a range of at least 5 feet, or turn Touch into a range of {(advanced ? 20 : 30)} feet."),
            "Empowered Spell" => ("1 point", "Reroll damage dice up to your Charisma modifier (minimum one) and keep the new rolls. You can combine this with another Metamagic."),
            "Extended Spell" or "Persistent Spell" => ("1 point", "Double a spell duration of at least one minute, up to 24 hours."),
            "Heightened Spell" => ("3 points", "Give one target disadvantage on its first save against the spell."),
            "Quickened Spell" => ("2 points", "Cast a one-action spell as a bonus action."),
            "Subtle Spell" => ("1 point", "Cast without verbal or somatic components."),
            "Twinned Spell" => ("Points equal to spell level (1 for a cantrip)", "Add a second target in range to a spell that can only target one creature at the level cast and does not have a range of Self."),
            "Seeking Spell" => ("2 points", "Reroll a missed spell attack and use the new roll. You can combine this with another Metamagic."),
            "Transmuted Spell" => ("1 point", "Swap the spell’s acid, cold, fire, lightning, poison, or thunder damage for another type from that list."),
            "Delayed Spell" => ("1 point", "Hold a readied spell for up to one minute."),
            "Reliable Spell" => ("1 point", "Reroll a spell attack when the die shows 4 or less. You can combine this with another Metamagic."),
            "Subdual Spell" => ("1 point and your reaction", "Stabilize one creature that your spell knocked unconscious by dealing damage."),
            "Treacherous Spell" => ("1 point", "Disguise the spell’s components as those of a spell of the same level or lower. Attempts to counterspell it are made at disadvantage."),
            "Reflexive Spell" => ("2 points", "Before initiative, cast a spell of level 3 or lower with a casting time of one action or bonus action. It uses your action on your first turn."),
            "Refracting Spell" => ("2 points", "When your single-target spell attack hits, a creature within 5 feet of the target takes half the spell’s damage."),
            "Consumptive Spell" => ("4 points", "You or a creature within 10 feet regains HP equal to half the spell’s first damage roll."),
            "Contingent Spell" => ("6 points", "Set a trigger and use your reaction to cast when it occurs before your next long rest. Only one spell can be contingent at a time."),
            "Echo Spell" => ("Spell slot conversion cost", "Repeat a spell of level 5 or lower next turn from the same point toward the same target."),
            "Intense Spell" => ("Points equal to spell level", "Choose before any dice are resolved. The spell deals maximum damage to one target."),
            _ => default
        };
        return rule.Item1 is { } cost ? new(name, rule.Item2, [$"Sorcery cost · {cost}"], advanced
            ? "Level Up Adventurer’s Guide" : name is "Seeking Spell" or "Transmuted Spell"
                ? "Tasha’s Cauldron of Everything" : "Player’s Handbook (2014)") : null;
    }
}
