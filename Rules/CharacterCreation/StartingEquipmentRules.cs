namespace DndCharacterSheet;

internal static class StartingEquipmentRules
{
    internal record Choice(string Label, string[] Options);
    internal record Package(string Name, decimal Cost, string[] Items);
    internal record Item(string Name, decimal Cost);

    private const string Explorer = "Explorer’s pack";
    private const string Dungeon = "Dungeoneer’s pack";
    private const string Priest = "Priest’s pack";
    private const string Scholar = "Scholar’s pack";
    private const string Burglar = "Burglar’s pack";
    private const string Entertainer = "Entertainer’s pack";
    private const string Diplomat = "Diplomat’s pack";

    private static readonly string[] SimpleMelee = Split("Club|Dagger|Greatclub|Handaxe|Javelin|Light hammer|Mace|Quarterstaff|Sickle|Spear");
    private static readonly string[] SimpleRanged = Split("Light crossbow|Dart|Shortbow|Sling");
    private static readonly string[] MartialMelee = Split("Battleaxe|Flail|Glaive|Greataxe|Greatsword|Halberd|Lance|Longsword|Maul|Morningstar|Pike|Rapier|Scimitar|Shortsword|Trident|War pick|Warhammer|Whip");
    private static readonly string[] MartialRanged = Split("Blowgun|Hand crossbow|Heavy crossbow|Longbow|Net");
    private static readonly string[] Instruments = Split("Bagpipes|Drum|Dulcimer|Flute|Horn|Lute|Lyre|Pan flute|Shawm|Viol");
    private static readonly string[] Artisans = Split("Alchemist’s supplies|Brewer’s supplies|Calligrapher’s supplies|Carpenter’s tools|Cartographer’s tools|Cobbler’s tools|Cook’s utensils|Glassblower’s tools|Jeweler’s tools|Leatherworker’s tools|Mason’s tools|Painter’s supplies|Potter’s tools|Smith’s tools|Tinker’s tools|Weaver’s tools|Woodcarver’s tools");

    internal static string[] OptionsFor(string token) => token switch
    {
        "@simple" => [.. SimpleMelee, .. SimpleRanged],
        "@simple-melee" => SimpleMelee,
        "@martial" => [.. MartialMelee, .. MartialRanged],
        "@martial-melee" => MartialMelee,
        "@weapon" => [.. SimpleMelee, .. SimpleRanged, .. MartialMelee, .. MartialRanged],
        "@instrument" => Instruments,
        "@artisan" => Artisans,
        _ => []
    };

    internal static (string[] Items, Choice[] Choices) ClassKit(string name, bool heavyArmor, bool warhammer)
    {
        static Choice Pick(string label, params string[] options) => new(label, options);
        return name switch
        {
            "Artificer" => (["Light crossbow", "Crossbow bolts (20)", "Thieves’ tools", Dungeon],
                [Pick("First simple weapon", "@simple"), Pick("Second simple weapon", "@simple"), Pick("Armor", "Studded leather", "Scale mail")]),
            "Barbarian" => ([Explorer, "Javelin", "Javelin", "Javelin", "Javelin"],
                [Pick("Primary weapon", "Greataxe", "@martial-melee"), Pick("Secondary weapons", "Handaxe|Handaxe", "@simple")]),
            "Bard" => (["Leather armor", "Dagger"],
                [Pick("Weapon", "Rapier", "Longsword", "@simple"), Pick("Pack", Diplomat, Entertainer), Pick("Instrument", "Lute", "@instrument")]),
            "Cleric" => (["Shield", "Holy symbol"],
                [Pick("Melee weapon", warhammer ? ["Mace", "Warhammer"] : ["Mace"]),
                 Pick("Armor", heavyArmor ? ["Scale mail", "Leather armor", "Chain mail"] : ["Scale mail", "Leather armor"]),
                 Pick("Secondary weapon", "Light crossbow|Crossbow bolts (20)", "@simple"), Pick("Pack", Priest, Explorer)]),
            "Druid" => (["Leather armor", Explorer, "Druidic focus"],
                [Pick("Shield or weapon", "Wooden shield", "@simple"), Pick("Melee weapon", "Scimitar", "@simple-melee")]),
            "Fighter" => ([],
                [Pick("Armor", "Chain mail", "Leather armor|Longbow|Arrows (20)"),
                 Pick("Weapons", "@martial|Shield", "@martial|@martial"),
                 Pick("Ranged weapons", "Light crossbow|Crossbow bolts (20)", "Handaxe|Handaxe"), Pick("Pack", Dungeon, Explorer)]),
            "Monk" => (Enumerable.Repeat("Dart", 10).ToArray(),
                [Pick("Weapon", "Shortsword", "@simple"), Pick("Pack", Dungeon, Explorer)]),
            "Paladin" => (["Chain mail", "Holy symbol"],
                [Pick("Weapons", "@martial|Shield", "@martial|@martial"),
                 Pick("Secondary weapon", "Javelin|Javelin|Javelin|Javelin|Javelin", "@simple-melee"), Pick("Pack", Priest, Explorer)]),
            "Ranger" => (["Longbow", "Arrows (20)"],
                [Pick("Armor", "Scale mail", "Leather armor"), Pick("Melee weapons", "Shortsword|Shortsword", "@simple-melee|@simple-melee"),
                 Pick("Pack", Dungeon, Explorer)]),
            "Rogue" => (["Leather armor", "Dagger", "Dagger", "Thieves’ tools"],
                [Pick("First weapon", "Rapier", "Shortsword"), Pick("Second weapon", "Shortbow|Arrows (20)", "Shortsword"),
                 Pick("Pack", Burglar, Dungeon, Explorer)]),
            "Sorcerer" => (["Dagger", "Dagger"],
                [Pick("Weapon", "Light crossbow|Crossbow bolts (20)", "@simple"),
                 Pick("Spellcasting supplies", "Component pouch", "Arcane focus"), Pick("Pack", Dungeon, Explorer)]),
            "Warlock" => (["Leather armor", "Dagger", "Dagger"],
                [Pick("First weapon", "Light crossbow|Crossbow bolts (20)", "@simple"), Pick("Second weapon", "@simple"),
                 Pick("Spellcasting supplies", "Component pouch", "Arcane focus"), Pick("Pack", Scholar, Dungeon)]),
            "Wizard" => (["Spellbook"],
                [Pick("Weapon", "Quarterstaff", "Dagger"), Pick("Spellcasting supplies", "Component pouch", "Arcane focus"),
                 Pick("Pack", Scholar, Explorer)]),
            _ => ([], [])
        };
    }

    internal static (decimal Gold, string[] Items) BackgroundKit(string name) => name switch
    {
        HauntedOneRules.Name => (0.1m, Split("Chest|Crowbar|Hammer|Wooden stake|Wooden stake|Wooden stake|Holy symbol|Holy water|Manacles|Steel mirror|Oil (flask)|Tinderbox|Torch|Torch|Torch|Horror trinket|Common clothes")),
        "Acolyte" => (15, Split("Holy symbol|Prayer book or prayer wheel|Incense (5 sticks)|Vestments|Common clothes|Pouch")),
        "Charlatan" => (15, Split("Fine clothes|Disguise kit|Con tools|Pouch")),
        "Criminal" => (15, Split("Crowbar|Dark common clothes with hood|Pouch")),
        "Entertainer" => (15, Split("Musical instrument|Admirer’s favor|Costume|Pouch")),
        "Folk Hero" => (10, Split("Artisan’s tools|Shovel|Iron pot|Common clothes|Pouch")),
        "Guild Artisan" => (15, Split("Artisan’s tools|Letter of introduction|Traveler’s clothes|Pouch")),
        "Hermit" => (5, Split("Case with study notes|Winter blanket|Common clothes|Herbalism kit|Pouch")),
        "Noble" => (25, Split("Fine clothes|Signet ring|Scroll of pedigree|Purse")),
        "Outlander" => (10, Split("Staff|Hunting trap|Animal trophy|Traveler’s clothes|Pouch")),
        "Sage" => (10, Split("Black ink|Quill|Small knife|Letter from a dead colleague|Common clothes|Pouch")),
        "Sailor" => (10, Split("Belaying pin (club)|Silk rope (50 feet)|Lucky charm|Common clothes|Pouch")),
        "Soldier" => (10, Split("Insignia of rank|Trophy from a fallen enemy|Gaming set|Common clothes|Pouch")),
        "Urchin" => (10, Split("Small knife|City map|Pet mouse|Parents’ token|Common clothes|Pouch")),
        "City Watch" => (10, Split("Uniform|Horn|Manacles|Pouch")),
        "Clan Crafter" => (5, Split("Artisan’s tools|Maker’s mark chisel|Traveler’s clothes|Clan gem (10 gp)|Pouch")),
        "Cloistered Scholar" => (10, Split("Scholar’s robes|Writing kit|Borrowed book|Pouch")),
        "Courtier" => (5, Split("Fine clothes|Pouch")),
        "Faction Agent" => (15, Split("Faction badge|Faction documents|Common clothes|Pouch")),
        "Far Traveler" => (5, Split("Traveler’s clothes|Musical instrument or gaming set|Maps|Jewelry (10 gp)|Pouch")),
        "Inheritor" => (15, Split("Inheritance|Traveler’s clothes|Relevant gaming set or instrument|Pouch")),
        "Knight of the Order" => (10, Split("Traveler’s clothes|Insignia of the order|Pouch")),
        "Mercenary Veteran" => (10, Split("Uniform|Gaming set|Pouch")),
        "Urban Bounty Hunter" => (20, Split("Clothes suited to your duties|Pouch")),
        "Uthgardt Tribe Member" => (10, Split("Hunting trap|Tribal totem|Traveler’s clothes|Pouch")),
        "Waterdhavian Noble" => (20, Split("Fine clothes|Signet ring|Family pedigree|Purse")),
        _ => (0, [])
    };

    internal static (int Dice, int Multiplier) WealthDice(string name) => name switch
    {
        "Barbarian" or "Druid" or "Sorcerer" => (2, 10),
        "Monk" => (5, 1),
        "Warlock" or "Wizard" => (4, 10),
        "Rogue" => (4, 10),
        _ => (5, 10)
    };

    internal static (int Gold, Package[] Packages) AdvancedKit(string name)
    {
        static Package Set(string label, int cost, string items) => new(label, cost, Split(items));
        return name switch
        {
            "Adept" => (30, [Set("Dungeoneer’s Set", 18, $"Quarterstaff|Darts (10)|{Dungeon}"), Set("Explorer’s Set", 25, $"Shortsword|Darts (10)|{Explorer}")]),
            "Bard" => (135, [Set("Agitator Set", 110, $"Dagger|Hand crossbow|Crossbow bolts (20)|Padded cloth|{Entertainer}|Flute"), Set("Ambassador Set", 91, $"Longsword|Shortbow|Arrows (20)|Padded leather|{Diplomat}|Violin")]),
            "Berserker" => (120, [Set("Rugged Explorer’s Set", 118, $"Greatsword|Javelins (4)|Spear|Hide armor|Medium shield|Climbing gear|{Explorer}"), Set("Tracker’s Set", 116, $"Greataxe|Shortbow|Arrows (20)|Chain shirt|{Explorer}")]),
            "Cleric" => (125, [Set("Holy Warrior’s Set", 122, $"Longbow|Arrows (20)|Mace|Scale mail|{Explorer}|Reliquary divine focus"), Set("Righteous Combat Set", 87, $"Javelins (4)|Warhammer|Wooden stakes (5)|Chain shirt|Medium shield|Emblem divine focus|{Explorer}"), Set("Spiritual Protector’s Set", 90, $"Quarterstaff|Holy water (2 flasks)|Padded leather|Healer’s satchel|Amulet divine focus|{Priest}")]),
            "Druid" => (115, [Set("Hermit’s Set", 107, $"Quarterstaff|Hide armor|Light shield|Herbalism kit|{Priest}|Focus tattoo|One-person tent|Healer’s satchel"), Set("Forager’s Set", 98, $"Blowgun|Needles (50)|Sickle|Padded leather|{Explorer}|Healer’s satchel|Herbalism kit|Ironwood acorn|Poisoner’s kit|Staff nature focus"), Set("Survivor’s Set", 114, $"Javelins (4)|Spear|Bone breastplate|Medium shield|{Explorer}|Hunting trap|Totem nature focus")]),
            "Fighter" => (140, [Set("Brigand’s Set", 114, $"Dueling daggers (2)|Garrotte|Rapier|Throwing daggers (5)|Leather brigandine|{Burglar}|Basic poison"), Set("Guard’s Set", 107, "Longbow|Arrows (20)|Pike|Shortsword|Medium shield|Padded leather|Backpack|Bell|Standard lantern|Manacles|Signal whistle"), Set("Scout’s Set", 117, $"Greatsword|Javelins (4)|Hide armor|Medium shield|Climbing gear|{Explorer}")]),
            "Herald" => (200, [Set("Blessed Explorer’s Set", 189, $"Handaxes (4)|Hauberk|{Priest}"), Set("Divine Warrior’s Set", 200, $"Longsword|Hauberk|Medium shield|{Explorer}")]),
            "Marshal" => (200, [Set("Skirmisher’s Set", 193, $"Javelins (6)|Longsword|Hauberk|Light shield|{Explorer}"), Set("Soldier’s Set", 110, $"Battleaxe|Scimitar|Spears (2)|Longbow|Arrows (20)|Padded leather|{Dungeon}")]),
            "Ranger" => (150, [Set("Deep Delver’s Set", 143, $"Longbow|Arrows (20)|Scimitar|Shortsword|Scale mail|{Dungeon}"), Set("Marksman’s Set", 106, $"Battleaxe|Longbow|Arrows (20)|Scimitar|Padded leather|{Explorer}")]),
            "Rogue" => (125, [Set("Skulker’s Set", 90, $"Daggers (2)|Shortbow|Arrows (20)|Shortsword|Padded leather|{Explorer}|Thieves’ tools"), Set("Swashbuckler’s Set", 92, $"Saber|Sling|Sling bullets (20)|Throwing daggers (2)|Padded leather|{Burglar}|Thieves’ tools")]),
            "Sorcerer" => (100, [Set("Light Traveler’s Set", 36, $"Quarterstaff|Sling|Sling bullets (20)|Component pouch|{Explorer}"), Set("Troublemaker’s Set", 70, $"Daggers (2)|Light crossbow|Crossbow bolts (20)|{Explorer}|Wand arcane focus")]),
            "Warlock" => (110, [Set("Heretical Scholar’s Set", 73, $"Dagger|Sickle|Padded cloth|Grimoire arcane focus|{Scholar}"), Set("Inconspicuous Civilian’s Set", 61, $"Quarterstaff|Padded cloth|Crystal arcane focus|Dice set|{Explorer}|Laudanum"), Set("Shadowy Scoundrel’s Set", 102, $"Daggers (2)|Light crossbow|Crossbow bolts (20)|Padded leather|Component pouch|{Dungeon}")]),
            "Wizard" => (100, [Set("Arcane Investigator’s Set", 81, "Dagger|Backpack|Candles (4)|Chalk|Common clothes|Component pouch|Spellbook|Vials (2)"), Set("Mage Scholar’s Set", 89, "Quarterstaff|Abacus|Fine clothes|Ink|Ink pen|Orb arcane focus|Parchment (10 sheets)|Sack|Spellbook"), Set("Traveling Mage’s Set", 86, "Quarterstaff|Backpack|Bedroll|Traveler’s clothes|Component pouch|Oil flask|Hooded lantern|Mess tin|Spellbook")]),
            "Artificer" => (0, []),
            _ => (0, [])
        };
    }

    internal static Package? BackgroundPackage(string name)
    {
        var (cost, items) = name switch
        {
            "Acolyte" => (7, "Holy symbol|Common clothes|Robe|Prayer book, wheel, or beads"),
            "Charlatan" => (41, "Common clothes|Disguise kit|Forgery kit"),
            "Criminal" => (26, "Common clothes|Dark cloak|Thieves’ tools"),
            "Cultist" => (7, "Holy symbol|Common clothes|Robes|Torches (5)"),
            "Exile" => (7, "Traveler’s clothes|Rations (10 days)"),
            "Farmer" => (17, "Common clothes|Shovel|Mule with saddlebags|Supply (5)"),
            "Gambler" => (16, "Fine clothes|Dice set|Playing card set"),
            "Guard" => (26, "Common clothes|Halberd|Uniform"),
            "Hermit" => (13, "Healer’s satchel|Herbalism kit|Common clothes|Rations (7 days)|Prayer book, wheel, or beads"),
            "Marauder" => (4, "Traveler’s clothes|Signal whistle|One-person tent"),
            "Noble" => (16, "Fine clothes|Signet ring|Writ with family tree"),
            "Outlander" => (11, "Traveler’s clothes|Waterskin|Healer’s kit|Rations (7 days)"),
            "Sage" => (16, "Ink bottle|Ink pen|Parchment (50 sheets)|Common clothes"),
            "Sailor" => (27, "Common clothes|Navigator’s tools|Rope (50 feet)"),
            "Soldier" => (5, "Uniform|Common clothes|Rations (7 days)"),
            "Trader" => (9, "Traveler’s clothes|Abacus|Merchant’s scale"),
            "Urchin" => (26, "Common clothes|Disguise kit"),
            _ => (0, "")
        };
        return cost == 0 ? null : new(name, cost, Split(items));
    }

    internal static Item[] Shop(bool advanced) => ParseItems(advanced
        ? "Dagger:2|Handaxe:5|Javelin:0.5|Mace:5|Quarterstaff:0.2|Sickle:1|Spear:1|Shortsword:10|Longsword:20|Rapier:25|Scimitar:20|Battleaxe:10|Greataxe:30|Greatsword:50|Warhammer:15|Sling:0.2|Dart:0.5|Shortbow:25|Longbow:50|Hand crossbow:60|Padded cloth:5|Padded leather:15|Leather brigandine:20|Hide armor:10|Chain shirt:50|Scale mail:50|Bone breastplate:100|Hauberk:150|Splint:450|Full plate:550|Light shield:10|Medium shield:20|Heavy shield:35|Tower shield:75|Explorer’s pack:10|Dungeoneer’s pack:12|Burglar’s pack:16|Diplomat’s pack:39|Entertainer’s pack:40|Priest’s pack:19|Scholar’s pack:40"
        : "Club:0.1|Dagger:2|Greatclub:0.2|Handaxe:5|Javelin:0.5|Light hammer:2|Mace:5|Quarterstaff:0.2|Sickle:1|Spear:1|Light crossbow:25|Dart:0.05|Shortbow:25|Sling:0.1|Battleaxe:10|Flail:10|Glaive:20|Greataxe:30|Greatsword:50|Halberd:20|Lance:10|Longsword:15|Maul:10|Morningstar:15|Pike:5|Rapier:25|Scimitar:25|Shortsword:10|Trident:5|War pick:5|Warhammer:15|Whip:2|Blowgun:10|Hand crossbow:75|Heavy crossbow:50|Longbow:50|Net:1|Padded armor:5|Leather armor:10|Studded leather:45|Hide armor:10|Chain shirt:50|Scale mail:50|Breastplate:400|Half plate:750|Ring mail:30|Chain mail:75|Splint:200|Plate:1500|Shield:10|Arrows (20):1|Crossbow bolts (20):1|Sling bullets (20):0.04|Backpack:2|Bedroll:1|Component pouch:25|Arcane focus (staff):5|Druidic focus (sprig):1|Holy symbol (emblem):5|Spellbook:50|Thieves’ tools:25|Herbalism kit:5|Rations (1 day):0.5|Hempen rope (50 feet):1|Torch:0.01|Waterskin:0.2|Healer’s kit:5|Oil flask:0.1|Crowbar:2|Climber’s kit:25|Explorer’s pack:10|Dungeoneer’s pack:12|Burglar’s pack:16|Diplomat’s pack:39|Entertainer’s pack:40|Priest’s pack:19|Scholar’s pack:40");

    private static Item[] ParseItems(string entries) => Split(entries).Select(entry =>
    {
        var pieces = entry.Split(':');
        return new Item(pieces[0], decimal.Parse(pieces[1], System.Globalization.CultureInfo.InvariantCulture));
    }).OrderBy(item => item.Name).ToArray();

    internal static string[] Split(string entries) => entries.Split('|', StringSplitOptions.RemoveEmptyEntries);
}
