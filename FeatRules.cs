namespace DndCharacterSheet;

internal static class FeatRules
{
    internal static IEnumerable<int> ImprovementLevels(bool advanced, string className, int level)
    {
        int[] levels = className switch
        {
            "Fighter" when !advanced => [4, 6, 8, 12, 14, 16, 19],
            "Rogue" when !advanced => [4, 8, 10, 12, 16, 19],
            _ => [4, 8, 12, 16, 19]
        };
        return levels.Where(value => value <= level);
    }

    internal static IEnumerable<string> Available(bool advanced, string origin, int level, int[] scores,
        string[] skills, HashSet<string> books, string className, string archetype, string[] proficiencies)
    {
        bool HasScore(Ability ability) => scores[(int)ability] >= 13;
        bool Has(string proficiency) => proficiencies.Contains(proficiency, StringComparer.OrdinalIgnoreCase);
        var casting = SpellcastingRules.For(advanced, className, archetype, level);
        var martialWeapon = Has("Martial weapons") || proficiencies.Any(weapon =>
            weapon is "Longswords" or "Shortswords" or "Rapiers" or "Battleaxes" or "Warhammers"
                or "Hand crossbows" or "Longbows" or "Whips" or "Scimitars");

        return FeatCatalog.For(advanced, books).Where(feat => feat.Requirement is null || feat.Name switch
        {
            "Grappler" => HasScore(Ability.Strength),
            "Inspiring Leader" or "Rallying Speaker" => HasScore(Ability.Charisma),
            "Ritual Caster" or "Rite Master" => HasScore(Ability.Intelligence) || HasScore(Ability.Wisdom),
            "Defensive Duelist" or "Deflector" or "Skulker" or "Stealth Expert" => HasScore(Ability.Dexterity),
            "Deadeye" or "Swift Combatant" => level >= 8,
            "Monster Hunter" => level >= 8 && skills.Contains("Survival"),
            "Heavily Armored" or "Heavily Outfitted" or "Medium Armor Master" or "Medium Armor Expert" => Has("Medium armor"),
            "Heavy Armor Master" or "Heavy Armor Expertise" => Has("Heavy armor"),
            "Moderately Armored" or "Moderately Outfitted" => Has("Light armor"),
            "Vengeful Protector" => Has("Shields"),
            "Ace Driver" => Has("Land vehicles") || Has("Water vehicles") || Has("Air vehicles"),
            "Fighting Initiate" or "Martial Scholar" => martialWeapon,
            "Battle Caster" => casting is { MaxSpellLevel: >= 1 },
            "Elemental Adept" or "Spell Sniper" or "War Caster" or "Eldritch Adept" or "Metamagic Adept"
                or "Power Caster" or "Primordial Caster" => casting is not null,
            "Dragon Fear" or "Dragon Hide" => origin.StartsWith("Dragonborn", StringComparison.Ordinal),
            "Dwarven Fortitude" => origin.StartsWith("Dwarf", StringComparison.Ordinal),
            "Squat Nimbleness" => origin.StartsWith("Dwarf", StringComparison.Ordinal) ||
                origin.StartsWith("Gnome", StringComparison.Ordinal) || origin.StartsWith("Halfling", StringComparison.Ordinal),
            "Elven Accuracy" => origin.StartsWith("Elf", StringComparison.Ordinal) || origin.StartsWith("Half-Elf", StringComparison.Ordinal),
            "Fey Teleportation" => origin == "Elf (High)",
            "Wood Elf Magic" => origin == "Elf (Wood)",
            "Drow High Magic" => origin == "Elf (Drow)",
            "Fade Away" => origin.StartsWith("Gnome", StringComparison.Ordinal),
            "Bountiful Luck" or "Second Chance" => origin.StartsWith("Halfling", StringComparison.Ordinal),
            "Prodigy" => origin.StartsWith("Human", StringComparison.Ordinal) ||
                origin.StartsWith("Half-Elf", StringComparison.Ordinal) || origin == "Half-Orc",
            "Orcish Fury" => origin == "Half-Orc",
            "Flames of Phlegethos" or "Infernal Constitution" => origin.StartsWith("Tiefling", StringComparison.Ordinal),
            "Svirfneblin Magic" => origin == "Gnome (Deep)",
            _ => false
        }).Select(feat => feat.Name);
    }

    internal static int ClassExpertiseCount(string className, int level) => className switch
    {
        "Rogue" => level >= 6 ? 4 : 2,
        "Bard" when level >= 3 => level >= 10 ? 4 : 2,
        _ => 0
    };
}
