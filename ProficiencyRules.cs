namespace DndCharacterSheet;

internal static class ProficiencyRules
{
    internal enum Kind { SavingThrows, Armor, Weapons, Tools, Languages }
    internal record Grant(Kind Kind, string Source, string[] Fixed, int Count, string[] Options);

    private const string Light = "Light armor";
    private const string LightMedium = "Light armor|Medium armor|Shields";
    private const string AllArmor = "Light armor|Medium armor|Heavy armor|Shields";
    private const string Simple = "Simple weapons";
    private const string AllWeapons = "Simple weapons|Martial weapons";
    private const string RogueWeapons = "Simple weapons|Hand crossbows|Longswords|Rapiers|Shortswords";
    private const string SorcererWeapons = "Daggers|Darts|Slings|Quarterstaffs|Light crossbows";
    private const string Herbalism = "Herbalism kit";
    private const string ThievesTools = "Thieves’ tools";
    private const string DwarfWeapons = "Battleaxes|Handaxes|Light hammers|Warhammers";

    internal static readonly string[] ArtisanTools = Split("Alchemist’s supplies|Brewer’s supplies|Calligrapher’s supplies|Carpenter’s tools|Cartographer’s tools|Cobbler’s tools|Cook’s utensils|Glassblower’s tools|Jeweler’s tools|Leatherworker’s tools|Mason’s tools|Painter’s supplies|Potter’s tools|Smith’s tools|Tinker’s tools|Weaver’s tools|Woodcarver’s tools");
    private static readonly string[] Instruments = Split("Bagpipes|Drum|Dulcimer|Flute|Horn|Lute|Lyre|Pan flute|Shawm|Viol");
    private static readonly string[] Games = Split("Dice set|Dragonchess set|Playing card set|Three-Dragon Ante set");
    private static readonly string[] Vehicles = ["Land vehicles", "Water vehicles"];
    internal static readonly string[] AllTools = ArtisanTools.Concat(Instruments).Concat(Games).Concat(Vehicles)
        .Concat(Split("Disguise kit|Forgery kit|Herbalism kit|Navigator’s tools|Poisoner’s kit|Thieves’ tools")).Order().ToArray();

    internal static string[] Languages(bool advanced) => Split(
        "Common|Dwarvish|Elvish|Giant|Gnomish|Goblin|Halfling|Orc|Abyssal|Celestial|Draconic|Deep Speech|Infernal|Primordial|Sylvan|Undercommon"
        + (advanced ? "|Aquan|Auran|Gnoll|Ignan|Terran" : "")).Order().ToArray();

    internal static IEnumerable<Grant> For(bool advanced, string className, string origin, string background,
        string culture, string cultureTrait, string archetype, int level, int customToolChoices = 0)
    {
        var grants = new List<Grant>();
        void Fixed(Kind kind, string source, string values)
        {
            if (values.Length > 0)
                grants.Add(new(kind, source, Split(values), 0, []));
        }
        void Choose(Kind kind, string source, int count, string[] options)
        {
            if (count > 0)
                grants.Add(new(kind, source, [], count, options));
        }

        var classSource = $"Class · {className}";
        var (armor, weapons, tools, saves) = ClassGrants(advanced, className);
        Fixed(Kind.Armor, classSource, armor);
        Fixed(Kind.Weapons, classSource, weapons);
        Fixed(Kind.Tools, classSource, tools);
        Fixed(Kind.SavingThrows, classSource, saves);
        switch (className)
        {
            case "Artificer":
                Choose(Kind.Tools, classSource, 1, ArtisanTools);
                break;
            case "Bard" when advanced:
                Choose(Kind.Tools, $"{classSource} · Instrument", 1, Instruments);
                Choose(Kind.Tools, classSource, 1, AllTools);
                break;
            case "Bard":
                Choose(Kind.Tools, classSource, 3, Instruments);
                break;
            case "Adept" or "Monk":
                Choose(Kind.Tools, classSource, 1, [.. ArtisanTools, .. Instruments]);
                break;
            case "Cleric" when advanced:
                Choose(Kind.Tools, classSource, 1, [Herbalism, .. ArtisanTools, .. Instruments]);
                Choose(Kind.SavingThrows, classSource, 1, ["Intelligence", "Charisma"]);
                break;
            case "Druid":
                Fixed(Kind.Languages, classSource, "Druidic");
                break;
            case "Ranger" when advanced:
                Choose(Kind.Tools, classSource, 1, [Herbalism, "Navigator’s tools", "Poisoner’s kit", .. Instruments]);
                break;
            case "Rogue" when !advanced:
                Fixed(Kind.Languages, classSource, "Thieves’ Cant");
                break;
            case "Warlock" when advanced:
                Choose(Kind.Tools, classSource, 1, Games);
                break;
            case "Wizard" when advanced:
                Choose(Kind.Tools, classSource, 1, ["Alchemist’s supplies", "Calligrapher’s supplies", "Cartographer’s tools"]);
                break;
        }

        var originSource = $"{(advanced ? "Heritage" : "Race")} · {origin}";
        if (origin == "Warforged")
            Choose(Kind.Tools, $"{originSource} · Specialized Design", 1, AllTools);
        var (originLanguages, originLanguageChoices) = OriginLanguages(advanced, origin);
        Fixed(Kind.Languages, originSource, originLanguages);
        Choose(Kind.Languages, originSource, originLanguageChoices, Languages(advanced));
        if (origin.StartsWith("Dwarf ("))
        {
            Fixed(Kind.Weapons, originSource, DwarfWeapons);
            Choose(Kind.Tools, originSource, 1, ["Smith’s tools", "Brewer’s supplies", "Mason’s tools"]);
        }
        if (origin == "Dwarf (Mountain)")
            Fixed(Kind.Armor, originSource, "Light armor|Medium armor");
        if (origin is "Elf (High)" or "Elf (Wood)" or "Elf (Eladrin)" or "Elf (Sea)" or "Elf (Drow)" or "Githyanki")
            Fixed(Kind.Weapons, originSource, origin switch
            {
                "Elf (Drow)" => "Rapiers|Shortswords|Hand crossbows",
                "Elf (Sea)" => "Spears|Tridents|Light crossbows|Nets",
                "Githyanki" => "Shortswords|Longswords|Greatswords",
                _ => "Longswords|Shortswords|Shortbows|Longbows"
            });
        if (origin == "Githyanki")
        {
            Fixed(Kind.Armor, originSource, "Light armor|Medium armor");
            Choose(Kind.Languages, $"{originSource} · Decadent Mastery", 1, Languages(advanced));
        }

        var backgroundSource = $"Background · {background}";
        var (backgroundTools, backgroundLanguages) = BackgroundGrants(advanced, background);
        AddToolGrants(backgroundSource, backgroundTools);
        if (background == CustomBackground.Option)
        {
            var toolChoices = Math.Clamp(customToolChoices, 0, 2);
            Choose(Kind.Tools, backgroundSource, toolChoices, AllTools);
            Choose(Kind.Languages, backgroundSource, 2 - toolChoices, Languages(advanced));
        }
        Choose(Kind.Languages, backgroundSource, backgroundLanguages, Languages(advanced));
        if (!advanced && background == HauntedOneRules.Name)
        {
            Choose(Kind.Languages, $"{backgroundSource} · Restricted language", 1, HauntedOneRules.RestrictedLanguages);
            Choose(Kind.Languages, backgroundSource, 1, Languages(false));
        }

        if (advanced && culture.Length > 0)
        {
            var cultureSource = $"Culture · {culture}";
            var (cultureLanguages, cultureLanguageChoices) = CultureLanguages(culture);
            Fixed(Kind.Languages, cultureSource, cultureLanguages);
            Choose(Kind.Languages, cultureSource, cultureLanguageChoices, Languages(true));
            AddToolGrants(cultureSource, CultureTools(culture, cultureTrait));
            Fixed(Kind.Weapons, cultureSource, culture switch
            {
                "Deep Dwarf" => "Hand crossbows|Shortswords|War picks",
                "Circusfolk" or "Villager" => "Improvised weapons",
                "Eladrin" or "High Elf" => "Longswords|Rapiers",
                "Imperial" => "Spears|Light crossbows",
                "Mountain Dwarf" => DwarfWeapons,
                "Shadow Elf" => "Rapiers|Hand crossbows",
                "Wood Elf" => "Longbows|Shortswords",
                _ => ""
            });
            Fixed(Kind.Armor, cultureSource, culture switch
            {
                "Mountain Dwarf" => "Light armor|Medium armor",
                "Imperial" or "Warhordling" => Light,
                _ => ""
            });
        }

        var archetypeSource = $"Archetype · {archetype}";
        if (archetype is "Life Domain" or "Nature Domain" or "Tempest Domain" or "War Domain" or "Forge Domain" or "Order Domain")
            Fixed(Kind.Armor, archetypeSource, "Heavy armor");
        if (archetype is "Tempest Domain" or "War Domain")
            Fixed(Kind.Weapons, archetypeSource, "Martial weapons");
        if (archetype == TwilightDomainRules.Name)
        {
            Fixed(Kind.Armor, archetypeSource, TwilightDomainRules.Armor);
            Fixed(Kind.Weapons, archetypeSource, TwilightDomainRules.Weapons);
        }
        if (advanced && archetype == AdvancedClericArchetypes.Warpriest)
        {
            Fixed(Kind.Armor, archetypeSource, "Light armor|Medium armor|Heavy armor|Shields");
            Fixed(Kind.Weapons, archetypeSource, AllWeapons);
        }
        if (archetype == "Forge Domain")
            Fixed(Kind.Tools, archetypeSource, "Smith’s tools");
        if (archetype == "Knowledge Domain")
            Choose(Kind.Languages, archetypeSource, 2, Languages(advanced));
        if (archetype == "Bladesinging" && level >= 2)
            Fixed(Kind.Armor, archetypeSource, Light);
        return grants;

        void AddToolGrants(string source, string entries)
        {
            foreach (var entry in Split(entries))
            {
                string[]? options = entry switch
                {
                    "Artisan tool" => ArtisanTools,
                    "Instrument" => Instruments,
                    "Gaming set" => Games,
                    "Vehicle" => Vehicles,
                    "Any tool" => AllTools,
                    "Artisan tool or vehicle" => [.. ArtisanTools, .. Vehicles],
                    "Artisan tool or instrument" => [.. ArtisanTools, .. Instruments],
                    "Gaming set or instrument" => [.. Games, .. Instruments],
                    "Bounty hunter tool" => [ThievesTools, .. Games, .. Instruments],
                    "Guild tool" => [.. ArtisanTools, .. Instruments, .. Vehicles],
                    _ => null
                };
                if (options is null)
                    Fixed(Kind.Tools, source, entry);
                else
                    Choose(Kind.Tools, source, 1, options);
            }
        }
    }

    private static (string Armor, string Weapons, string Tools, string Saves) ClassGrants(bool advanced, string name) => (advanced, name) switch
    {
        (_, "Artificer") => (LightMedium, Simple, $"{ThievesTools}|Tinker’s tools", "Constitution|Intelligence"),
        (_, "Barbarian" or "Berserker") => (LightMedium, AllWeapons, "", "Strength|Constitution"),
        (_, "Bard") => (Light, RogueWeapons, "", "Dexterity|Charisma"),
        (true, "Cleric") => ("", Simple, "", "Wisdom"),
        (_, "Cleric") => (LightMedium, Simple, "", "Wisdom|Charisma"),
        (true, "Druid") => ("Light armor (nonmetal)|Medium armor (nonmetal)|Shields (nonmetal)",
            "Blowguns|Clubs|Daggers|Darts|Javelins|Maces|Quarterstaffs|Scimitars|Scythes|Sickles|Slings|Spears", Herbalism, "Strength|Wisdom"),
        (_, "Druid") => ("Light armor (nonmetal)|Medium armor (nonmetal)|Shields (nonmetal)",
            "Clubs|Daggers|Darts|Javelins|Maces|Quarterstaffs|Scimitars|Sickles|Slings|Spears", Herbalism, "Intelligence|Wisdom"),
        (_, "Fighter") => (AllArmor, AllWeapons, "", "Strength|Constitution"),
        (_, "Paladin" or "Herald" or "Marshal") => (AllArmor, AllWeapons, "", "Wisdom|Charisma"),
        (_, "Monk") => ("", "Simple weapons|Shortswords", "", "Strength|Dexterity"),
        (_, "Adept") => ("", "Simple weapons|Punching daggers|Shortswords|Throwing daggers", "", "Strength|Dexterity"),
        (_, "Ranger") => (LightMedium, AllWeapons, "", "Strength|Dexterity"),
        (true, "Rogue") => (Light, "Simple weapons|Dueling daggers|Hand crossbows|Rapiers|Sabres|Shortbows|Shortswords|Throwing daggers",
            $"Disguise kit|Poisoner’s kit|{ThievesTools}", "Dexterity|Intelligence"),
        (_, "Rogue") => (Light, RogueWeapons, ThievesTools, "Dexterity|Intelligence"),
        (_, "Sorcerer") => ("", SorcererWeapons, "", "Constitution|Charisma"),
        (true, "Warlock") => (Light, Simple, "", "Intelligence|Wisdom"),
        (_, "Warlock") => (Light, Simple, "", "Wisdom|Charisma"),
        (true, "Wizard") => ("", "Daggers|Darts|Slings|Quarterstaffs", "", "Intelligence|Wisdom"),
        (_, "Wizard") => ("", SorcererWeapons, "", "Intelligence|Wisdom"),
        _ => ("", "", "", "")
    };

    private static (string Languages, int Choices) OriginLanguages(bool advanced, string origin) => origin switch
    {
        "Human" when !advanced => ("Common", 1),
        "Human (Variant)" or "Custom Lineage" or "Warforged" => ("Common", 1),
        "Dragonborn" when !advanced => ("Common|Draconic", 0),
        "Half-Orc" => ("Common|Orc", 0),
        "Half-Elf" or "Half-Elf (Variant)" => ("Common|Elvish", 1),
        "Elf (High)" => ("Common|Elvish", 1),
        "Elf (Sea)" => ("Common|Elvish|Aquan", 0),
        "Dwarf (Duergar)" => ("Common|Dwarvish|Undercommon", 0),
        "Githyanki" or "Githzerai" => ("Common|Gith", 0),
        "Gnome (Deep)" => ("Common|Gnomish|Undercommon", 0),
        _ when origin.StartsWith("Elf (") => ("Common|Elvish", 0),
        _ when origin.StartsWith("Dwarf (") => ("Common|Dwarvish", 0),
        _ when origin.StartsWith("Gnome (") => ("Common|Gnomish", 0),
        _ when origin.StartsWith("Halfling (") => ("Common|Halfling", 0),
        _ when origin.StartsWith("Tiefling") => ("Common|Infernal", 0),
        _ => ("", 0)
    };

    private static (string Tools, int Languages) BackgroundGrants(bool advanced, string background) => (advanced, background) switch
    {
        (true, "Acolyte" or "Cultist" or "Guard") => ("", 1),
        (true, "Artisan") => ("Artisan tool", 0),
        (true, "Entertainer") => ("Gaming set|Instrument", 0),
        (true, "Exile" or "Sage") => ("", 2),
        (true, "Farmer") => ("Land vehicles", 0),
        (true, "Folk Hero") => ("Artisan tool|Vehicle", 0),
        (true, "Gambler") => ("Dice set|Playing card set", 0),
        (true, "Guildmember") => ("Guild tool", 0),
        (true, "Hermit") => (Herbalism, 0),
        (true, "Marauder") => ("Artisan tool or vehicle", 0),
        (true, "Outlander") => (Herbalism, 1),
        (true, "Soldier") => ("Gaming set", 1),
        (true, "Trader") => ("Vehicle", 1),
        (true, "Urchin") => ($"Disguise kit|{ThievesTools}", 0),
        (_, "Acolyte" or "Sage") => ("", 2),
        (_, "Charlatan") => ("Disguise kit|Forgery kit", 0),
        (_, "Criminal") => ($"Gaming set|{ThievesTools}", 0),
        (_, "Entertainer") => ("Disguise kit|Instrument", 0),
        (_, "Folk Hero") => ("Artisan tool|Land vehicles", 0),
        (_, "Guild Artisan") => ("Artisan tool", 1),
        (_, "Hermit") => (Herbalism, 1),
        (_, "Noble") => ("Gaming set", 1),
        (_, "Outlander") => ("Instrument", 1),
        (_, "Sailor") => ("Navigator’s tools|Water vehicles", 0),
        (_, "Soldier") => ("Gaming set|Land vehicles", 0),
        (_, "Urchin") => ($"Disguise kit|{ThievesTools}", 0),
        (_, "City Watch" or "Cloistered Scholar" or "Courtier" or "Faction Agent") => ("", 2),
        (_, "Clan Crafter") => ("Artisan tool", 1),
        (_, "Far Traveler" or "Inheritor" or "Knight of the Order") => ("Gaming set or instrument", 1),
        (_, "Uthgardt Tribe Member") => ("Artisan tool or instrument", 1),
        (_, "Mercenary Veteran") => ("Gaming set|Land vehicles", 0),
        (_, "Urban Bounty Hunter") => ("Bounty hunter tool|Bounty hunter tool", 0),
        (_, "Waterdhavian Noble") => ("Gaming set or instrument", 1),
        _ => ("", 0)
    };

    private static (string Languages, int Choices) CultureLanguages(string culture) => culture switch
    {
        "Collegiate" or "Itinerant" => ("Common", 3),
        "Cosmopolitan" or "Forsaken" or "Lone Wanderer" or "Nomad" or "Settler" => ("Common", 2),
        "Deep Dwarf" => ("Common|Dwarvish|Undercommon", 0),
        "Deep Gnome" => ("Common|Gnomish|Undercommon", 0),
        "Dragonbound" or "Dragoncult" => ("Common|Draconic", 0),
        "Eladrin" => ("Common|Elvish|Sylvan", 0),
        "Forest Gnome" => ("Common|Gnomish", 0),
        "Forgotten Folx" or "Tinker Gnome" => ("Common|Gnomish", 1),
        "High Elf" => ("Common|Elvish", 1),
        "Hill Dwarf" => ("Common|Dwarvish", 2),
        "Kithbáin Halfling" => ("Common|Halfling|Sylvan", 0),
        "Mountain Dwarf" => ("Common|Dwarvish", 1),
        "Mustbairn Halfling" => ("Common|Halfling|Terran", 0),
        "Shadow Elf" => ("Common|Elvish|Undercommon", 0),
        "Stoic Orc" => ("Common|Orc", 0),
        "Stout Halfling" => ("Common|Halfling", 1),
        "Tunnel Halfling" => ("Common|Halfling", 0),
        "Wood Elf" => ("Common|Elvish", 0),
        "Circusfolk" => ("Common", 0),
        _ => ("Common", 1)
    };

    private static string CultureTools(string culture, string trait) => (culture, trait) switch
    {
        ("Caravanner", _) => "Land vehicles",
        ("Forest Gnome", _) or ("Itinerant", "Labor Migrant") => "Artisan tool",
        ("Nomad", _) => "Land vehicles|Tinker’s tools",
        ("Steamforged", _) => "Tinker’s tools|Artisan tool",
        ("Stout Halfling", _) => "Calligrapher’s supplies",
        ("Wood Elf", "Way with Animals") => "Land vehicles",
        ("Wood Elf", "Way with Plants") => Herbalism,
        _ => ""
    };

    private static string[] Split(string values) => values.Split('|', StringSplitOptions.RemoveEmptyEntries);
}
