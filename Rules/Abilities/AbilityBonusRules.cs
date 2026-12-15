using static DndCharacterSheet.Ability;

namespace DndCharacterSheet;

public enum Ability { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma }

public record BaseAbilityScore(int Score, bool IsPhysical = false);

internal static class AbilityBonusRules
{
    internal record Increase(int Amount, Ability? Target = null);

    internal static Increase[] RacialIncreases(string race) => race switch
    {
        "Dragonborn" or "Half-Orc" => [new(2, Strength), new(1, race == "Dragonborn" ? Charisma : Constitution)],
        "Dwarf (Hill)" => [new(2, Constitution), new(1, Wisdom)],
        "Dwarf (Mountain)" => [new(2, Constitution), new(2, Strength)],
        "Dwarf (Duergar)" => [new(2, Constitution), new(1, Strength)],
        "Elf (Drow)" or "Elf (Eladrin)" => [new(2, Dexterity), new(1, Charisma)],
        "Elf (High)" or "Elf (Sea)" or "Elf (Shadar-kai)" or "Elf (Wood)" =>
            [new(2, Dexterity), new(1, race switch
            {
                "Elf (High)" => Intelligence,
                "Elf (Wood)" => Wisdom,
                _ => Constitution
            })],
        "Gnome (Forest)" or "Gnome (Deep)" => [new(2, Intelligence), new(1, Dexterity)],
        "Gnome (Rock)" => [new(2, Intelligence), new(1, Constitution)],
        "Half-Elf" or "Half-Elf (Variant)" => [new(2, Charisma), new(1), new(1)],
        "Halfling (Lightfoot)" => [new(2, Dexterity), new(1, Charisma)],
        "Halfling (Stout)" => [new(2, Dexterity), new(1, Constitution)],
        "Halfling (Ghostwise)" => [new(2, Dexterity), new(1, Wisdom)],
        "Human" => Enum.GetValues<Ability>().Select(ability => new Increase(1, ability)).ToArray(),
        "Human (Variant)" => [new(1), new(1)],
        "Warforged" => [new(2, Constitution), new(1)],
        "Custom Lineage" => [new(2)],
        "Githyanki" => [new(2, Strength), new(1, Intelligence)],
        "Githzerai" => [new(2, Wisdom), new(1, Intelligence)],
        "Tiefling (Feral)" => [new(2, Dexterity), new(1, Intelligence)],
        "Tiefling" or "Tiefling (Variant)" or "Tiefling (Baalzebul)" or "Tiefling (Mephistopheles)" =>
            [new(2, Charisma), new(1, Intelligence)],
        "Tiefling (Dispater)" or "Tiefling (Glasya)" => [new(2, Charisma), new(1, Dexterity)],
        "Tiefling (Fierna)" => [new(2, Charisma), new(1, Wisdom)],
        "Tiefling (Levistus)" => [new(2, Charisma), new(1, Constitution)],
        "Tiefling (Mammon)" => [new(2, Charisma), new(1, Intelligence)],
        "Tiefling (Zariel)" => [new(2, Charisma), new(1, Strength)],
        _ => []
    };

    internal static Increase[] BackgroundIncreases(string background) => background == CustomBackground.Option
        ? [new(1), new(1)] : (background switch
    {
        "Guard" or "Noble" or "Soldier" => Strength,
        "Criminal" or "Marauder" or "Urchin" => Dexterity,
        "Folk Hero" or "Guildmember" or "Outlander" or "Sailor" => Constitution,
        "Artisan" or "Cultist" or "Sage" => Intelligence,
        "Acolyte" or "Exile" or "Farmer" or "Hermit" => Wisdom,
        "Charlatan" or "Entertainer" or "Gambler" or "Trader" => Charisma,
        _ => (Ability?)null
    }) is Ability ability ? [new(1, ability), new(1)] : [];
}
