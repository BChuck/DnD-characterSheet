namespace DndCharacterSheet;

internal static class MulticlassRules
{
    internal static bool MeetsScores(string name, bool advanced, int[] scores)
    {
        bool Has(Ability ability) => scores[(int)ability] >= 13;
        return name switch
        {
            "Barbarian" or "Berserker" => Has(Ability.Strength),
            "Adept" or "Monk" or "Ranger" => Has(Ability.Dexterity) && Has(Ability.Wisdom),
            "Rogue" => Has(Ability.Dexterity),
            "Cleric" or "Druid" => Has(Ability.Wisdom),
            "Fighter" => Has(Ability.Strength) || Has(Ability.Dexterity),
            "Paladin" or "Herald" => Has(Ability.Strength) && Has(Ability.Charisma),
            "Warlock" when advanced => Has(Ability.Intelligence) || Has(Ability.Wisdom) || Has(Ability.Charisma),
            "Bard" or "Marshal" or "Sorcerer" or "Warlock" => Has(Ability.Charisma),
            "Artificer" or "Wizard" => Has(Ability.Intelligence),
            _ => false
        };
    }

    internal static string[] Armor(string name, bool advanced) => name switch
    {
        "Bard" or "Rogue" or "Warlock" => ["Light armor"],
        "Artificer" or "Druid" or "Fighter" or "Paladin" or "Herald" or "Ranger" or "Marshal" or "Berserker" or "Cleric"
            => ["Light armor", "Medium armor", "Shields"],
        "Barbarian" => ["Shields"],
        _ => []
    };

    internal static string[] Weapons(string name, bool advanced) => name switch
    {
        "Adept" or "Monk" => ["Simple weapons", "Shortswords"],
        "Barbarian" or "Berserker" or "Fighter" or "Paladin" or "Herald" or "Ranger" or "Marshal"
            => ["Simple weapons", "Martial weapons"],
        "Warlock" when advanced => ["Simple weapons"],
        _ => []
    };

    internal static string[] Tools(string name) => name switch
    {
        "Rogue" or "Artificer" => ["Thieves’ tools"],
        _ => []
    };
}
