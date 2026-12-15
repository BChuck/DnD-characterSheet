namespace DndCharacterSheet;

internal static class CharacterOptions
{
    internal record ClassOptions(string Name, int ArchetypeLevel, string CoreArchetypes,
        string AdvancedArchetypes, string Tashas = "", string Xanathars = "", string SwordCoast = "",
        int? AdvancedArchetypeLevel = null, string? AdvancedName = null, bool RequiresTashas = false)
    {
        public string DisplayName(bool advanced) => advanced ? AdvancedName ?? Name : Name;
        public int RequiredLevel(bool advanced) => advanced ? AdvancedArchetypeLevel ?? ArchetypeLevel : ArchetypeLevel;
    }

    internal static readonly ClassOptions[] Classes =
    [
        new("Artificer", 3, "", "", "Alchemist|Armorer|Artillerist|Battle Smith", RequiresTashas: true),
        new("Barbarian", 3, "Path of the Berserker|Path of the Totem Warrior", "Dreadnought|Rager|Tempest",
            "Path of the Beast|Path of Wild Magic", "Path of the Ancestral Guardian|Path of the Storm Herald|Path of the Zealot",
            AdvancedName: "Berserker"),
        new("Bard", 3, "College of Lore|College of Valor", "Loremaster|Minstrel|Mountebank|Warchanter",
            "College of Creation|College of Eloquence", "College of Glamour|College of Swords|College of Whispers"),
        new("Cleric", 1, "Knowledge Domain|Life Domain|Light Domain|Nature Domain|Tempest Domain|Trickery Domain|War Domain",
            "Healer|Oracle|Sun Priest|Warpriest", "Order Domain|Peace Domain|Twilight Domain", "Forge Domain|Grave Domain", "Arcana Domain"),
        new("Druid", 2, "Circle of the Land|Circle of the Moon", "Guardian|Skinchanger|Treespeaker",
            "Circle of Spores|Circle of Stars|Circle of Wildfire", "Circle of Dreams|Circle of the Shepherd"),
        new("Fighter", 3, "Battle Master|Champion|Eldritch Knight", "Brute|Duelist|Gladiator|Knight|Sharpshooter",
            "Psi Warrior|Rune Knight", "Arcane Archer|Cavalier|Samurai", "Purple Dragon Knight"),
        new("Monk", 3, "Way of the Open Hand|Way of Shadow|Way of the Four Elements", "Brawler|Exalted Athlete|Warrior Monk",
            "Way of Mercy|Way of the Astral Self", "Way of the Drunken Master|Way of the Kensei|Way of the Sun Soul",
            "Way of the Long Death|Way of the Sun Soul", AdvancedName: "Adept"),
        new("Paladin", 3, "Oath of Devotion|Oath of the Ancients|Oath of Vengeance", "Green Knight|Holy Champion|Inquisitor",
            "Oath of Glory|Oath of the Watchers", "Oath of Conquest|Oath of Redemption", "Oath of the Crown", AdvancedName: "Herald"),
        new("Ranger", 3, "Beast Master|Hunter", "Beastmaster|Warden|Wildborn",
            "Fey Wanderer|Swarmkeeper", "Gloom Stalker|Horizon Walker|Monster Slayer"),
        new("Rogue", 3, "Thief|Assassin|Arcane Trickster", "Burglar|Cutthroat|Investigator|Trapsmith",
            "Phantom|Soulknife", "Inquisitive|Mastermind|Scout|Swashbuckler", "Mastermind|Swashbuckler"),
        new("Sorcerer", 1, "Draconic Bloodline|Wild Magic", "Draconist|Enigma|Traveler",
            "Aberrant Mind|Clockwork Soul", "Divine Soul|Shadow Magic|Storm Sorcery", "Storm Sorcery"),
        new("Warlock", 1, "The Archfey|The Fiend|The Great Old One", "Alienist|Diabolist|Spellbound",
            "The Fathomless|The Genie", "The Celestial|The Hexblade", "The Undying"),
        new("Wizard", 2, "School of Abjuration|School of Conjuration|School of Divination|School of Enchantment|School of Evocation|School of Illusion|School of Necromancy|School of Transmutation",
            "Arcanist|Mage|Pyromancer", "Bladesinging|Order of Scribes", "War Magic", "Bladesinging"),
        new("Marshal", 3, "", "Gambling General|Swift Strategist|Talented Tactician")
    ];

    internal static string ClassLabel(string name, bool advanced)
    {
        if (!advanced)
            return name;

        var renamed = Classes.FirstOrDefault(option => option.AdvancedName == name);
        return renamed is null ? name : $"{name} ({renamed.Name})";
    }

    internal static IEnumerable<ClassOptions> AvailableClasses(bool advanced, HashSet<string> books) =>
        Classes.Where(option => option.RequiresTashas ? books.Contains("tashas")
            : advanced || option.CoreArchetypes.Length > 0).OrderBy(option => option.DisplayName(advanced));

    internal static IEnumerable<string> Archetypes(ClassOptions? option, bool advanced, int level, HashSet<string> books) =>
        option is null || level < option.RequiredLevel(advanced) ? [] : Choices(
            advanced ? option.AdvancedArchetypes : option.CoreArchetypes,
            books.Contains("tashas") ? option.Tashas : "",
            books.Contains("xanathars") ? option.Xanathars : "",
            books.Contains("sword-coast") ? option.SwordCoast : "");

    internal static IEnumerable<string> Backgrounds(bool advanced, HashSet<string> books) => Choices(
        advanced
            ? "Acolyte|Artisan|Charlatan|Criminal|Cultist|Entertainer|Exile|Farmer|Folk Hero|Gambler|Guard|Guildmember|Hermit|Marauder|Noble|Outlander|Sage|Sailor|Soldier|Trader|Urchin"
            : "Acolyte|Charlatan|Criminal|Entertainer|Folk Hero|Guild Artisan|Hermit|Noble|Outlander|Sage|Sailor|Soldier|Urchin",
        CustomBackground.Option,
        !advanced && books.Contains("curse-of-strahd") ? HauntedOneRules.Name : "",
        books.Contains("sword-coast")
            ? "City Watch|Clan Crafter|Cloistered Scholar|Courtier|Faction Agent|Far Traveler|Inheritor|Knight of the Order|Mercenary Veteran|Urban Bounty Hunter|Uthgardt Tribe Member|Waterdhavian Noble"
            : "");

    internal static IEnumerable<string> Origins(bool advanced, HashSet<string> books) => Choices(
        advanced ? "Dragonborn|Dwarf|Elf|Gnome|Halfling|Human|Orc|Planetouched"
            : "Dragonborn|Dwarf (Hill)|Dwarf (Mountain)|Elf (Drow)|Elf (High)|Elf (Wood)|Gnome (Forest)|Gnome (Rock)|Half-Elf|Half-Orc|Halfling (Lightfoot)|Halfling (Stout)|Human|Human (Variant)|Tiefling",
        books.Contains("sword-coast")
            ? "Dwarf (Duergar)|Gnome (Deep)|Half-Elf (Variant)|Halfling (Ghostwise)|Tiefling (Feral)|Tiefling (Variant)" : "",
        books.Contains("tashas") ? "Custom Lineage" : "",
        books.Contains("eberron") ? "Warforged" : "",
        books.Contains("mordenkainens")
            ? "Dwarf (Duergar)|Elf (Eladrin)|Elf (Sea)|Elf (Shadar-kai)|Githyanki|Githzerai|Gnome (Deep)|Tiefling (Baalzebul)|Tiefling (Dispater)|Tiefling (Fierna)|Tiefling (Glasya)|Tiefling (Levistus)|Tiefling (Mammon)|Tiefling (Mephistopheles)|Tiefling (Zariel)"
            : "");

    internal static readonly string[] Alignments =
    [
        "Lawful Good", "Neutral Good", "Chaotic Good", "Lawful Neutral", "True Neutral",
        "Chaotic Neutral", "Lawful Evil", "Neutral Evil", "Chaotic Evil"
    ];

    internal static readonly string[] Cultures = Choices(
        "Caravanner|Circusfolk|Collegiate|Cosmopolitan|Deep Dwarf|Deep Gnome|Dragonbound|Dragoncult|Eladrin|Forest Gnome|Forgotten Folx|Forsaken|Godbound|High Elf|Hill Dwarf|Imperial|Itinerant|Kithbáin Halfling|Lone Wanderer|Mountain Dwarf|Mustbairn Halfling|Nomad|Settler|Shadow Elf|Steamforged|Stoic Orc|Stoneworthy|Stout Halfling|Tinker Gnome|Tunnel Halfling|Tyrannized|Villager|Warhordling|Wildling|Wood Elf").ToArray();

    private static IEnumerable<string> Choices(params string[] lists) => lists
        .SelectMany(list => list.Split('|', StringSplitOptions.RemoveEmptyEntries))
        .Distinct().Order();
}
