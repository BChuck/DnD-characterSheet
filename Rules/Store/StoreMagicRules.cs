namespace DndCharacterSheet;

internal static class StoreMagicRules
{
    internal sealed record Choice(string Label, string[] Options, bool FreeText = false)
    {
        internal bool Accepts(string value) => FreeText ? value.Trim().Length is > 0 and <= 60 : Options.Contains(value);
    }

    private static readonly string[] Energy = ["Acid", "Cold", "Fire", "Force", "Lightning", "Necrotic", "Poison", "Psychic", "Radiant", "Thunder"];
    private static readonly Dictionary<string, string> DragonResistance = new()
    {
        ["Amethyst"] = "Force", ["Black"] = "Acid", ["Blue"] = "Lightning", ["Brass"] = "Fire", ["Bronze"] = "Lightning",
        ["Copper"] = "Acid", ["Earth"] = "Slashing", ["Emerald"] = "Thunder", ["Gold"] = "Fire", ["Green"] = "Poison",
        ["Red"] = "Fire", ["River"] = "Bludgeoning", ["Sapphire"] = "Psychic", ["Shadow"] = "Necrotic",
        ["Silver"] = "Cold", ["Spirit"] = "Radiant", ["White"] = "Cold"
    };

    internal static Choice? Configuration(string name) => name switch
    {
        "Armor of Resistance" or "Ring of Resistance" => new("Resistance type", Energy),
        "Potion of Resistance" => new("Resistance type", PlayRules.DamageTypes),
        "Armor of Vulnerability" => new("Resistance type", PhbDomainRules.WeaponDamage),
        "Dragon Scale Mail" => new("Dragon scales", DragonResistance.Keys.ToArray()),
        "Ring of Elemental Command" => new("Elemental plane", ["Air", "Earth", "Fire", "Water"]),
        "Ioun Stones" => new("Stone type", ["Absorption", "Agility", "Awareness", "Fortitude", "Greater Absorption", "Insight",
            "Intellect", "Leadership", "Mastery", "Protection", "Regeneration", "Reserve", "Strength", "Sustenance"]),
        "Arrow of Slaying" => new("Creature kind, heritage, or group", [], FreeText: true),
        "Amulet of the Pleasing Bouquet" => new("Scent", [], FreeText: true),
        "Cubic Gate" => new("Linked planes", [], FreeText: true),
        "Necklace of Prayer Beads" => new("Bead types, separated by commas", [], FreeText: true),
        "Cantrip Wand" => new("Imbued cantrip", ItemSpellRules.CantripOptions()),
        "Magic Mirror" => new("Mirror type", ["Pocket", "Handheld", "Wall"]),
        "Robe of Useful Items" => new("Additional patches", [], FreeText: true),
        "Manual of Guardians" => new("Guardian type", [], FreeText: true),
        "Transforming Cloak" => new("Elemental form", ["Gnome", "Salamander", "Sylph", "Undine"]),
        "Iron Flask" => new("Contents (enter Empty if none)", [], FreeText: true),
        "Ring of Spell Storing" => new("Stored spells (enter Empty if none)", [], FreeText: true),
        "Schooled Weapon" => new("Combat tradition", [], FreeText: true),
        _ => null
    };

    private static ItemEffect Resist(string type) => new(ItemEffectKind.Resistance, Target: type);
    private static ItemEffect Ac(int amount) => new(ItemEffectKind.ArmorClass, amount);
    private static ItemEffect WeaponBonus(int amount) => new(ItemEffectKind.Enhancement, amount);
    private static ItemEffect SpellAttack(int amount) => new(ItemEffectKind.SpellAttack, amount);
    private static ItemEffect Saves(int amount) => new(ItemEffectKind.SavingThrow, amount);
    private static ItemEffect Note(string rule) => new(ItemEffectKind.PassiveTrait, Target: rule);

    internal static IEnumerable<ItemEffect> Effects(string name, string choice) => name switch
    {
        "Armor of Resistance" or "Ring of Resistance" or "Potion of Resistance" when Configuration(name)!.Accepts(choice) => [Resist(choice)],
        "Armor of Vulnerability" when Configuration(name)!.Accepts(choice) => [Resist(choice)],
        "Demon Armor" => [Ac(1)],
        "Dragon Scale Mail" => DragonResistance.TryGetValue(choice, out var resistance)
            ? [Ac(1), Resist(resistance), Note("Advantage on saves against a dragon’s Frightful Presence and breath weapons.")] : [Ac(1)],
        "Ring of Elemental Command" when choice == "Fire" => [Resist("Fire")],
        "Transforming Cloak" when choice == "Gnome" => [Resist("Acid")],
        "Transforming Cloak" when choice == "Salamander" => [Resist("Fire")],
        "Transforming Cloak" when choice == "Sylph" => [Resist("Lightning")],
        "Transforming Cloak" when choice == "Undine" => [Resist("Cold")],
        "Ioun Stones" when choice == "Protection" => [Ac(1)],
        "Brooch of Shielding" => [Resist("Force"), Note("Immune to Magic Missile.")],
        "Belt of Dwarvenkind" => [Resist("Poison"), Note("Constitution increases by 2, up to 20. Apply the ability increase and ancestry-dependent benefits at the table.")],
        "Cloak of Arachnida" => [Resist("Poison")],
        "Mirror Shield" => [Resist("Radiant")],
        "Ring of Warmth" => [Resist("Cold")],
        "Robe of Stars" => [Saves(1)],
        "Osseous Plate" => [Resist("Poison"), Resist("Necrotic"), new(ItemEffectKind.Vulnerability, Target: "Bludgeoning")],
        "Frost Giant’s Plate" => [Ac(2), Resist("Cold")],
        "Subtle Mage Gloves" => [Ac(1)],
        "Red Cloak of Riding" => [Ac(2), Note("Disadvantage on Insight and Perception checks.")],
        "Periapt of Proof Against Poison" => [new(ItemEffectKind.Immunity, Target: "Poison")],
        "Celestial Aegis" or "Infernal Carapace" => [Ac(2), new(ItemEffectKind.AbilityFloor, 20, "Strength")],
        "Staff of Fire" => [Resist("Fire")],
        "Staff of Frost" or "Frost Brand" => [Resist(name == "Frost Brand" ? "Fire" : "Cold")],
        "Vekeshi Blade" => [WeaponBonus(2), Resist("Fire")],
        "Luck Blade" => [WeaponBonus(1), Saves(1)],
        "Staff of Power" => [WeaponBonus(2), Ac(2), Saves(2), SpellAttack(2)],
        "Staff of Gravity Bending" or "Staff of the Magi" or "Staff of the Web-Tender" or "Staff of the Woodlands" => [WeaponBonus(2), SpellAttack(2)],
        "Staff of Thunder and Lightning" or "Scimitar of Speed" or "Nine Lives Stealer" => [WeaponBonus(2)],
        "Defender" => [WeaponBonus(3), Note("If you transfer part of this bonus to AC, resolve the temporary allocation at the table.")],
        "Dragon Slayer" or "Dragonslaying Lance" or "Dwarven Thrower" or "Harvest" or "Holy Avenger" or "Long Fang of the Moon" or
            "Mindrazor" or "Staff of Striking" or "Vorpal Sword" or "Warpblade" or "Skrivena Moc, Whispering Blade" => [WeaponBonus(3)],
        "Excalibur" => [WeaponBonus(4)],
        "Berserker Axe" or "Dagger of Venom" or "Giant Slayer" or "Hammer of Thunderbolts" or "Mace of Smiting" or
            "Obsidian Butterfly Knife" or "Schooled Weapon" or "Sonic Staff" => [WeaponBonus(1)],
        "Gloves of Thievery" => [new(ItemEffectKind.SkillCheck, 5, "Sleight of Hand"), Note("+5 to Dexterity checks to pick locks.")],
        "Mantle of Spell Resistance" or "Spellguard Shield" => [Note("Advantage on saving throws against spells.")],
        _ => []
    };

    internal static WeaponDamageComponent[]? ExtraDamage(string name) => name switch
    {
        "Frost Brand" => [new("1d6", "cold")],
        "Mindrazor" => [new("2d6", "psychic")],
        "Warpblade" => [new("2d6", "force")],
        "Skrivena Moc, Whispering Blade" => [new("3d6", "fire")],
        _ => null
    };
}
