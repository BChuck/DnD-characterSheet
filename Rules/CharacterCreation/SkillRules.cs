namespace DndCharacterSheet;

internal static class SkillRules
{
    internal record Grant(string Source, string[] Fixed, int Count, string[] Options, bool Optional);

    internal static string[] All(bool advanced) => Split(
        "Acrobatics|Animal Handling|Arcana|Athletics|Deception|History|Insight|Intimidation|Investigation|Medicine|Nature|Perception|Performance|Persuasion|Religion|Sleight of Hand|Stealth|Survival"
        + (advanced ? "|Culture|Engineering" : "")).Order().ToArray();

    internal static IEnumerable<Grant> Grants(bool advanced, string className, string origin, string background,
        string archetype, int level, bool customizeRace, string culture, string cultureTrait)
    {
        var all = All(advanced);
        Grant From(string source, string fixedSkills = "", int count = 0, string options = "", bool optional = false) =>
            new(source, Split(fixedSkills), count, options.Length == 0 ? all : Split(options), optional);

        var (classCount, classSkills) = ClassChoices(advanced, className);
        if (classCount > 0)
            yield return From($"Class · {className}", count: classCount, options: classSkills);

        var raceSource = $"{(advanced ? "Heritage" : "Race")} · {origin}";
        var raceSkill = origin switch
        {
            "Half-Orc" => "Intimidation",
            "Elf (Drow)" or "Elf (High)" or "Elf (Wood)" or "Elf (Eladrin)" or "Elf (Sea)" or "Elf (Shadar-kai)" => "Perception",
            _ => ""
        };
        if (raceSkill.Length > 0)
            yield return customizeRace ? From(raceSource, count: 1) : From(raceSource, raceSkill);
        if (origin is "Half-Elf" or "Half-Elf (Variant)" or "Human (Variant)")
            yield return From(raceSource, count: origin == "Human (Variant)" ? 1 : 2);
        if (origin == "Warforged")
            yield return From($"{raceSource} · Specialized Design", count: 1);
        if (origin == "Custom Lineage")
            yield return From($"{raceSource} (leave blank for Darkvision)", count: 1, optional: true);

        if (advanced)
        {
            foreach (var grant in CultureSkills(culture, cultureTrait, all))
                yield return grant;
        }

        var (fixedBackground, backgroundCount, backgroundOptions) = BackgroundChoices(advanced, background);
        if (fixedBackground.Length > 0 || backgroundCount > 0)
            yield return From($"Background · {background}", fixedBackground, backgroundCount, backgroundOptions);

        var archetypeSource = $"Archetype · {archetype}";
        switch (archetype)
        {
            case "College of Lore":
                yield return From(archetypeSource, count: 3);
                break;
            case "Scout":
                yield return From(archetypeSource, "Nature|Survival");
                break;
            case "Knowledge Domain":
                yield return From(archetypeSource, count: 2, options: "Arcana|History|Nature|Religion");
                break;
            case "Arcana Domain":
                yield return From(archetypeSource, "Arcana");
                break;
            case "Nature Domain":
                yield return From(archetypeSource, count: 1, options: "Animal Handling|Nature|Survival");
                break;
            case SupplementalClericDomains.Order:
            case SupplementalClericDomains.Peace:
                yield return From(archetypeSource, count: 1, options: string.Join("|", SupplementalClericDomains.Skills(archetype)));
                break;
            case "Fey Wanderer":
                yield return From(archetypeSource, count: 1, options: "Deception|Performance|Persuasion");
                break;
            case "Purple Dragon Knight" when level >= 7:
                yield return From(archetypeSource, count: 1, options: "Animal Handling|Insight|Intimidation|Performance|Persuasion");
                break;
            case "Cavalier":
                yield return From($"{archetypeSource} (skill or language)", count: 1,
                    options: "Animal Handling|History|Insight|Performance|Persuasion", optional: true);
                break;
            case "Samurai":
                yield return From($"{archetypeSource} (skill or language)", count: 1,
                    options: "History|Insight|Performance|Persuasion", optional: true);
                break;
        }
    }

    private static (int Count, string Options) ClassChoices(bool advanced, string name) => (advanced, name) switch
    {
        (_, "Artificer") => (2, "Arcana|History|Investigation|Medicine|Nature|Perception|Sleight of Hand"),
        (_, "Bard") => (3, ""),
        (_, "Barbarian") => (2, "Animal Handling|Athletics|Intimidation|Nature|Perception|Survival"),
        (_, "Berserker") => (4, "Animal Handling|Athletics|Intimidation|Nature|Perception|Stealth|Survival"),
        (true, "Cleric") => (2, "Culture|History|Insight|Medicine|Persuasion|Religion"),
        (_, "Cleric") => (2, "History|Insight|Medicine|Persuasion|Religion"),
        (true, "Druid") => (2, "Animal Handling|Arcana|Insight|Medicine|Perception|Religion|Survival"),
        (_, "Druid") => (2, "Animal Handling|Arcana|Insight|Medicine|Nature|Perception|Religion|Survival"),
        (_, "Fighter") => (2, "Acrobatics|Animal Handling|Athletics|History|Insight|Intimidation|Perception|Survival"),
        (_, "Adept") => (2, "Acrobatics|Athletics|History|Insight|Perception|Religion|Stealth"),
        (_, "Monk") => (2, "Acrobatics|Athletics|History|Insight|Religion|Stealth"),
        (_, "Herald") => (2, "Acrobatics|Athletics|History|Insight|Intimidation|Medicine|Persuasion|Religion"),
        (_, "Paladin") => (2, "Athletics|Insight|Intimidation|Medicine|Persuasion|Religion"),
        (_, "Marshal") => (2, "Athletics|History|Insight|Intimidation|Medicine|Perception|Persuasion"),
        (_, "Ranger") => (3, "Animal Handling|Athletics|Insight|Investigation|Nature|Perception|Stealth|Survival"),
        (true, "Rogue") => (4, "Acrobatics|Athletics|Culture|Deception|Engineering|Insight|Intimidation|Investigation|Perception|Performance|Persuasion|Sleight of Hand|Stealth"),
        (_, "Rogue") => (4, "Acrobatics|Athletics|Deception|Insight|Intimidation|Investigation|Perception|Performance|Persuasion|Sleight of Hand|Stealth"),
        (true, "Sorcerer") => (2, "Arcana|Deception|Insight|Intimidation|Performance|Persuasion|Religion"),
        (_, "Sorcerer") => (2, "Arcana|Deception|Insight|Intimidation|Persuasion|Religion"),
        (_, "Warlock") => (2, "Arcana|Deception|History|Intimidation|Investigation|Nature|Religion"),
        (_, "Wizard") => (2, "Arcana|History|Insight|Investigation|Medicine|Religion"),
        _ => (0, "")
    };

    private static (string Fixed, int Count, string Options) BackgroundChoices(bool advanced, string name) => (advanced, name) switch
    {
        (_, CustomBackground.Option) => ("", 2, ""),
        (true, "Acolyte") => ("Religion", 1, "Insight|Persuasion"),
        (true, "Artisan") => ("Persuasion", 1, "History|Insight"),
        (true, "Charlatan") => ("Deception", 1, "Culture|Insight|Sleight of Hand"),
        (true, "Criminal") => ("Stealth", 1, "Deception|Intimidation"),
        (true, "Cultist") => ("Religion", 1, "Arcana|Deception"),
        (true, "Entertainer") => ("Performance", 1, "Acrobatics|Culture|Persuasion"),
        (true, "Exile") => ("Survival", 1, "History|Performance"),
        (true, "Farmer") => ("Nature", 1, "Animal Handling|Survival"),
        (true, "Folk Hero") => ("Survival", 1, "Animal Handling|Nature"),
        (true, "Gambler") => ("Deception", 1, "Insight|Sleight of Hand"),
        (true, "Guard") => ("Intimidation", 1, "Athletics|Investigation"),
        (true, "Guildmember") => ("", 2, ""),
        (true, "Hermit") => ("Religion", 1, "Medicine|Survival"),
        (true, "Marauder") => ("Survival", 1, "Intimidation|Stealth"),
        (true, "Noble") => ("Culture|History", 1, "Animal Handling|Persuasion"),
        (true, "Outlander") => ("Survival", 1, "Athletics|Intimidation"),
        (true, "Sage") => ("History", 1, "Arcana|Culture|Engineering|Religion"),
        (true, "Sailor") => ("Athletics", 1, "Acrobatics|Perception"),
        (true, "Soldier") => ("Athletics", 1, "Animal Handling|Intimidation"),
        (true, "Trader") => ("Persuasion", 1, "Culture|Deception|Insight"),
        (true, "Urchin") => ("Sleight of Hand", 1, "Deception|Stealth"),
        (false, HauntedOneRules.Name) => ("", 2, "Arcana|Investigation|Religion|Survival"),
        (_, "Acolyte") => ("Insight|Religion", 0, ""),
        (_, "Charlatan") => ("Deception|Sleight of Hand", 0, ""),
        (_, "Criminal") => ("Deception|Stealth", 0, ""),
        (_, "Entertainer") => ("Acrobatics|Performance", 0, ""),
        (_, "Folk Hero") => ("Animal Handling|Survival", 0, ""),
        (_, "Guild Artisan") => ("Insight|Persuasion", 0, ""),
        (_, "Hermit") => ("Medicine|Religion", 0, ""),
        (_, "Noble") => ("History|Persuasion", 0, ""),
        (_, "Outlander") => ("Athletics|Survival", 0, ""),
        (_, "Sage") => ("Arcana|History", 0, ""),
        (_, "Sailor") => ("Athletics|Perception", 0, ""),
        (_, "Soldier") => ("Athletics|Intimidation", 0, ""),
        (_, "Urchin") => ("Sleight of Hand|Stealth", 0, ""),
        (_, "City Watch") => ("Athletics|Insight", 0, ""),
        (_, "Clan Crafter") => ("History|Insight", 0, ""),
        (_, "Cloistered Scholar") => ("History", 1, "Arcana|Nature|Religion"),
        (_, "Courtier") => ("Insight|Persuasion", 0, ""),
        (_, "Faction Agent") => ("Insight", 1, "Animal Handling|Arcana|Deception|History|Intimidation|Investigation|Medicine|Nature|Perception|Performance|Persuasion|Religion|Survival"),
        (_, "Far Traveler") => ("Insight|Perception", 0, ""),
        (_, "Inheritor") => ("Survival", 1, "Arcana|History|Religion"),
        (_, "Knight of the Order") => ("Persuasion", 1, "Arcana|History|Nature|Religion"),
        (_, "Mercenary Veteran") => ("Athletics|Persuasion", 0, ""),
        (_, "Urban Bounty Hunter") => ("", 2, "Deception|Insight|Persuasion|Stealth"),
        (_, "Uthgardt Tribe Member") => ("Athletics|Survival", 0, ""),
        (_, "Waterdhavian Noble") => ("History|Persuasion", 0, ""),
        _ => ("", 0, "")
    };

    private static string[] Split(string value) => value.Split('|', StringSplitOptions.RemoveEmptyEntries);

    internal static string[] CultureTraits(string culture) => culture switch
    {
        "Dragonbound" => ["Chromatic Dragon’s Boon", "Metallic Dragon’s Boon"],
        "Itinerant" => ["Homeland Seeker", "Labor Migrant", "Shadow Exile", "Refugee"],
        "Wood Elf" => ["Way with Animals", "Way with Plants"],
        _ => []
    };

    private static IEnumerable<Grant> CultureSkills(string culture, string trait, string[] all)
    {
        var source = $"Culture · {culture}";
        Grant From(string fixedSkills = "", int count = 0, string options = "", bool optional = false, string? label = null) =>
            new(label ?? source, Split(fixedSkills), count, options.Length == 0 ? all : Split(options), optional);

        switch (culture)
        {
            case "Caravanner": yield return From("Animal Handling|Survival"); break;
            case "Collegiate": yield return From(count: 1, options: "Arcana|Engineering|Medicine|Performance"); break;
            case "Cosmopolitan" or "High Elf": yield return From("Culture", 1); break;
            case "Dragonbound" when trait == "Metallic Dragon’s Boon":
                yield return From(count: 1, options: "Arcana|History|Medicine|Nature|Religion"); break;
            case "Dragoncult": yield return From(count: 2, options: "Arcana|Deception|Persuasion|Religion|Stealth"); break;
            case "Eladrin": yield return From(count: 1, options: "Arcana|Culture|Deception|History|Insight|Persuasion|Survival"); break;
            case "Godbound":
                yield return From("Religion", 1, "Performance", true, $"{source} (Performance or tools)");
                break;
            case "Hill Dwarf":
                yield return From("Survival", 1, "Deception|Persuasion");
                yield return From(count: 1, options: "Animal Handling", optional: true, label: $"{source} · Wagoner (skill or vehicles)");
                break;
            case "Imperial": yield return From("History", 1); break;
            case "Itinerant":
                if (trait == "Homeland Seeker") yield return From("Arcana|History");
                if (trait == "Labor Migrant") yield return From(count: 1);
                if (trait == "Shadow Exile") yield return From(count: 1, options: "Deception|Stealth");
                if (trait == "Refugee") yield return From("Survival");
                break;
            case "Lone Wanderer": yield return From(count: 4, optional: true, label: $"{source} (skills or tools)"); break;
            case "Mountain Dwarf": yield return From("Engineering"); break;
            case "Nomad": yield return From("Animal Handling|Survival", 1, "Medicine|Nature|Perception"); break;
            case "Settler": yield return From("Insight|Survival"); break;
            case "Steamforged": yield return From("Engineering", 1, "History|Investigation|Nature"); break;
            case "Stoneworthy": yield return From("Survival"); break;
            case "Stout Halfling": yield return From(count: 1, options: "Animal Handling|Nature"); break;
            case "Tunnel Halfling": yield return From("Sleight of Hand", 1, "Acrobatics|Deception|Nature|Stealth"); break;
            case "Villager": yield return From("Animal Handling"); break;
            case "Warhordling": yield return From("Intimidation"); break;
            case "Wildling": yield return From("Nature|Perception"); break;
            case "Wood Elf" when trait == "Way with Animals": yield return From("Animal Handling"); break;
            case "Wood Elf" when trait == "Way with Plants": yield return From("Nature"); break;
        }
    }
}
