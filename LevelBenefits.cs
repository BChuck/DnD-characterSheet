namespace DndCharacterSheet;

internal static class LevelBenefits
{
    internal static Ability[] NewSaveFeatAbilities(IEnumerable<string> saves)
    {
        var proficient = saves.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Enum.GetValues<Ability>().Where(ability => !proficient.Contains(ability.ToString())).ToArray();
    }

    internal static bool GrantsSave(string feat) => feat is "Resilient" or "Tenacious";

    internal static Ability[] FeatAbilities(string feat) => feat switch
    {
        "Resilient" or "Tenacious" or "Skill Expert" => Enum.GetValues<Ability>(),
        "Actor" or "Thespian" => [Ability.Charisma],
        "Athlete" or "Athletic" or "Lightly Armored" or "Lightly Outfitted" or "Moderately Armored" or "Moderately Outfitted" or "Weapon Master" or "Weapons Specialist" or "Piercer" or "Slasher"
            => [Ability.Strength, Ability.Dexterity],
        "Durable" or "Stalwart" or "Dwarven Fortitude" or "Infernal Constitution" => [Ability.Constitution],
        "Gunner" => [Ability.Dexterity],
        "Heavily Armored" or "Heavily Outfitted" or "Heavy Armor Master" or "Heavy Armor Expertise" => [Ability.Strength],
        "Keen Mind" or "Keen Intellect" or "Linguist" or "Linguistics Expert" => [Ability.Intelligence],
        "Chef" => [Ability.Constitution, Ability.Wisdom],
        "Crusher" or "Tavern Brawler" or "Street Fighter" or "Orcish Fury" => [Ability.Strength, Ability.Constitution],
        "Observant" or "Intuitive" => [Ability.Intelligence, Ability.Wisdom],
        "Fey Touched" or "Shadow Touched" or "Telekinetic" or "Telepathic" => [Ability.Intelligence, Ability.Wisdom, Ability.Charisma],
        _ => []
    };

    internal static int ExpertisePicks(bool advanced, string className, int level) => advanced ? 0 : (className, level) switch
    {
        ("Rogue", 1 or 6) or ("Bard", 3 or 10) => 2,
        _ => 0
    };

    internal static (string Id, string Label, int Count)? ClassChoice(bool advanced, string className, int level)
    {
        if (!advanced)
            return null;

        return className switch
        {
            "Fighter" when level % 4 == 1 && level <= 17 => ("soldiering-knack", "Soldiering Knack", 1),
            "Ranger" when level == 1 => ("exploration-knack-1", "Exploration Knack", 2),
            "Ranger" when level % 2 == 0 => ("exploration-knack-1", "Exploration Knack", 1),
            "Rogue" when level % 2 == 1 => ("skill-trick", "Skill Trick", 1),
            _ => null
        };
    }

    internal static IEnumerable<string> TrickExpertise(string trick) => trick switch
    {
        "Agile Athlete" or "Loot Runner" => ["Athletics"],
        "Analysis" => ["Poisoner’s kit"],
        "Boobytrapper" => ["Sleight of Hand"],
        "Cat’s Eyes" or "Observer" => ["Perception"],
        "Delay Trap" or "Locksmith" => ["Thieves’ tools"],
        "Hide in the Shadows" => ["Stealth"],
        "Kip Up" => ["Acrobatics"],
        "Quick Scan" => ["Investigation"],
        _ => []
    };

    internal static IEnumerable<string> AutomaticSaves(bool advanced, string className, int level)
    {
        if (!advanced && (className, level) == ("Rogue", 15))
            return [nameof(Ability.Wisdom)];
        if (!advanced && (className, level) == ("Monk", 14))
            return Enum.GetNames<Ability>();
        return [];
    }
}
