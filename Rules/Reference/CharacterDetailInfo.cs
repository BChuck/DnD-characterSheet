namespace DndCharacterSheet;

public sealed record ChoiceInfo(string Title, string Description, string[] Benefits, string? Source = null, string? Url = null)
{
    internal SpellVersions? Versions { get; init; }
}

internal sealed record SpellVersions(ChoiceInfo Legacy, ChoiceInfo Advanced, bool DefaultToAdvanced);

internal static class CharacterDetailInfo
{
    private const string AdvancedGuide = "https://a5e.tools/rules/adventurers-guide";
    private const string BasicRules = "https://www.dndbeyond.com/sources/dnd/basic-rules-2014/";

    internal static ChoiceInfo For(string field, string value, bool advanced, CharacterOptions.ClassOptions? selectedClass,
        string culture, HashSet<string> books)
    {
        var category = field == "Culture trait" ? "Culture" : field;
        var source = advanced ? "Level Up: Advanced 5e Adventurer’s Guide" : "Player’s Handbook (2014)";
        var url = advanced ? AdvancedGuide : BasicRules + (field switch
        {
            "Class" or "Archetype" => "classes",
            "Race" => "races",
            _ => "personality-and-background"
        });
        var description = field switch
        {
            "Class" => "Your class determines how you adventure. It grants hit dice, proficiencies, and features such as spellcasting or combat techniques.",
            "Archetype" => selectedClass is null ? "An archetype is a specialization within a class. Choose a class to see when its archetype becomes available."
                : $"{selectedClass.DisplayName(advanced)} chooses an archetype at class level {selectedClass.RequiredLevel(advanced)}. It adds specialized features as you gain levels.",
            "Background" => advanced ? "Your background describes your life before adventuring. It provides ability increases, proficiencies, and personal connections."
                : "Your background describes your life before adventuring and grants proficiencies and a background feature.",
            "Race" => "Your race grants inherited traits such as ability increases, senses, movement, and sometimes proficiencies.",
            "Heritage" => "Your heritage represents inherited traits. Your upbringing is represented separately by culture.",
            "Culture" => "Your culture represents the community that raised you and the languages, training, and customs you learned there.",
            "Culture trait" => "When a culture offers multiple traits, this choice determines which of those benefits you gain.",
            _ => "Alignment is a shorthand for your character’s ethical outlook and attitude toward order. It can help guide roleplaying."
        };
        if (value.Length == 0)
            return new(field, description, [], source, url);

        if (field == "Archetype" && selectedClass?.Name == "Cleric" && ClericDomainInfo.Find(value) is { } domain)
            return domain;

        var sourceName = $"{category} · {(field == "Culture trait" ? culture : value)}";
        var className = field == "Class" ? value : "";
        var origin = field is "Race" or "Heritage" ? value : "";
        var background = field == "Background" ? value : "";
        var archetype = field == "Archetype" ? value : "";
        var selectedCulture = category == "Culture" ? (field == "Culture" ? value : culture) : "";
        var trait = field == "Culture trait" ? value : "";
        var benefits = new List<string>();
        var increases = field switch
        {
            "Background" when advanced => AbilityBonusRules.BackgroundIncreases(background),
            "Race" => AbilityBonusRules.RacialIncreases(origin),
            _ => []
        };
        if (increases.Length > 0)
            benefits.Add("Ability increases: " + string.Join(", ", increases.Select(bonus =>
                $"+{bonus.Amount} {(bonus.Target?.ToString() ?? "to an eligible ability of your choice")}")));
        if (field == "Race" && increases.Length > 0 && books.Contains("tashas"))
            benefits.Add("Tasha’s optional reassignment is available on the Ability bonuses step.");

        foreach (var grant in SkillRules.Grants(advanced, className, origin, background, archetype, 1, false, selectedCulture, trait)
                     .Where(grant => Matches(grant.Source, sourceName)))
        {
            benefits.AddRange(DescribeGrant("Skills", grant.Fixed, grant.Count, grant.Options, grant.Optional));
        }
        foreach (var grant in ProficiencyRules.For(advanced, className, origin, background, selectedCulture, trait, archetype, 1)
                     .Where(grant => Matches(grant.Source, sourceName)))
        {
            var label = grant.Kind == ProficiencyRules.Kind.SavingThrows ? "Saving throws" : grant.Kind.ToString();
            benefits.AddRange(DescribeGrant(label, grant.Fixed, grant.Count, grant.Options));
        }

        if (field == "Class")
        {
            var automatic = LevelOneRules.Automatic(advanced, value);
            if (automatic.Length > 0)
                benefits.Add("Starting features: " + string.Join(", ", automatic));
            if (selectedClass is not null)
                benefits.Add($"Archetype unlocks at level {selectedClass.RequiredLevel(advanced)}.");
        }
        if (field == "Culture" && SkillRules.CultureTraits(value) is { Length: > 0 } traits)
            benefits.Add("Choose a culture trait: " + string.Join(", ", traits));
        if (field == "Culture trait" && LevelOneRules.Description(value) is { Length: > 0 } detail)
            benefits.Add(detail);

        var originInfo = field is "Race" or "Heritage" ? OriginInfo.Find(value, advanced) : null;
        if (originInfo is not null)
            benefits.AddRange(originInfo.Traits);
        if (field == "Heritage" && advanced && HeritageGiftInfo.Options(value) is { Length: > 0 } gifts)
            benefits.Add("Heritage gift options: " + string.Join(", ", gifts));

        if (field == "Background" && value == HauntedOneRules.Name)
            return new(value,
                "A curse, a terrible encounter, or a choice you regret still follows you. Choose the event that haunts you and a trinket that ties you to it.",
                [.. benefits, "Heart of Darkness: commoners offer help and may stand with you when you face an enemy alone.",
                    "Starting kit: monster hunter’s pack, a horror trinket, common clothes, and 1 sp."],
                HauntedOneRules.Source, HauntedOneRules.Url);
        var summary = originInfo?.Description ?? Summary(field, value, advanced);
        if (field == "Class" && !advanced && value != "Artificer")
            url += "#" + value;
        if (advanced && field == "Class" && value != "Artificer")
            url = "https://a5e.tools/rules/" + value.ToLowerInvariant();
        if (field == "Background" && value == "Acolyte")
        {
            url = advanced ? "https://a5e.tools/node/4080" : url + "#Acolyte";
            benefits.Add(advanced ? "Ordination: your faith can provide food and lodging in exchange for performing rites." : "Shelter of the Faithful: your religious community can provide support.");
        }

        foreach (var (book, title) in new[]
        {
            ("tashas", "Tasha’s Cauldron of Everything"), ("xanathars", "Xanathar’s Guide to Everything"),
            ("sword-coast", "Sword Coast Adventurer’s Guide"), ("mordenkainens", "Mordenkainen’s Tome of Foes")
        })
        {
            if (books.Contains(book) && !IsAvailable([]) && IsAvailable([book]))
            {
                source = title;
                url = null;
                break;
            }
        }

        if (field == "Archetype" && ArchetypeInfo.Find(value, source, books) is { } archetypeInfo)
            return archetypeInfo;

        if (originInfo?.Source is { } originSource)
        {
            if (originSource != "Level Up: Adventurer’s Guide")
                url = null;
            source = originSource;
        }
        var optionTitle = field == "Class" ? CharacterOptions.ClassLabel(value, advanced) : value;
        return new(optionTitle, summary ?? description, benefits.ToArray(), source, url);

        bool IsAvailable(HashSet<string> enabled) => field switch
        {
            "Class" => CharacterOptions.AvailableClasses(advanced, enabled).Any(option => option.DisplayName(advanced) == value),
            "Archetype" => CharacterOptions.Archetypes(selectedClass, advanced, selectedClass?.RequiredLevel(advanced) ?? 1, enabled).Contains(value),
            "Background" => CharacterOptions.Backgrounds(advanced, enabled).Contains(value),
            "Race" or "Heritage" => CharacterOptions.Origins(advanced, enabled).Contains(value),
            _ => true
        };
    }

    internal static ChoiceInfo Skill(string skill, bool advanced)
    {
        var description = skill switch
        {
            "Acrobatics" => "Keep your footing, balance, or tumble through a difficult situation.",
            "Animal Handling" => "Calm, control, or understand an animal.",
            "Arcana" => "Recall lore about magic, magical creatures, and the planes.",
            "Athletics" => "Climb, jump, swim, or put your strength to use in a physical contest.",
            "Culture" => "Recognize the customs, etiquette, and traditions of a community.",
            "Deception" => "Mislead others or conceal the truth convincingly.",
            "Engineering" => "Understand how machines, mechanisms, and structures work.",
            "History" => "Recall past events, people, and civilizations.",
            "Insight" => "Read intentions, emotions, or behavior.",
            "Intimidation" => "Pressure someone through threats or a show of force.",
            "Investigation" => "Examine clues and draw conclusions from evidence.",
            "Medicine" => "Diagnose ailments and care for the injured.",
            "Nature" => "Recall lore about terrain, plants, animals, and weather.",
            "Perception" => "Notice details using your senses.",
            "Performance" => "Entertain an audience with music, acting, or another art.",
            "Persuasion" => "Influence someone through tact, negotiation, or good faith.",
            "Religion" => "Recall lore about deities, rites, and religious traditions.",
            "Sleight of Hand" => "Palm, conceal, or manipulate objects without drawing attention.",
            "Stealth" => "Move quietly, hide, or avoid being noticed.",
            "Survival" => "Track creatures, find your way, or survive in the wilderness.",
            _ => "Choose a skill to see what kinds of checks it covers."
        };
        return new(skill.Length == 0 ? "Skill proficiency" : skill, description,
            ["Add your proficiency bonus to checks using a skill you are proficient in."],
            advanced ? "Advanced 5e skill rules" : "D&D 5e (2014) ability checks",
            advanced ? "https://a5e.tools/rules/skills" : BasicRules + "using-ability-scores");
    }

    private static bool Matches(string actual, string expected) =>
        actual == expected || actual.StartsWith(expected + " (", StringComparison.Ordinal)
            || actual.StartsWith(expected + " · ", StringComparison.Ordinal);

    private static IEnumerable<string> DescribeGrant(string label, string[] fixedValues, int count, string[] options,
        bool optional = false)
    {
        if (fixedValues.Length > 0)
            yield return label + ": " + string.Join(", ", fixedValues);
        if (count > 0)
            yield return $"{label}: choose {(optional ? "up to " : "")}{count}"
                + (options.Length > 0 ? " from " + string.Join(", ", options) : "");
    }

    private static string? Summary(string field, string value, bool advanced) => (field, value) switch
    {
        ("Class", "Cleric") => advanced
            ? "A divine calling makes you an agent of a greater power. Your miracles can protect and heal allies or bring divine judgment against enemies."
            : "You channel the power of a deity through prayer, healing allies and overcoming enemies. Your divine domain reflects the part of that deity’s influence you serve.",
        ("Class", "Artificer") => "You use tools and ingenuity to turn magical theory into useful inventions.",
        ("Class", "Barbarian" or "Berserker") => "You draw on rage to withstand danger and strike harder in close combat.",
        ("Class", "Bard") => "You weave magic through performance and use your talents to inspire allies and improvise solutions.",
        ("Class", "Druid") => "You draw magic from the natural world and can learn to take animal forms.",
        ("Class", "Fighter") => "You specialize in weapons and battlefield technique, with room to develop a style of your own.",
        ("Class", "Monk" or "Adept") => "You train your body and mind for martial arts, mobility, and disciplined combat.",
        ("Class", "Paladin" or "Herald") => "You wield martial skill and divine power in service of a cause, protecting allies and confronting threats.",
        ("Class", "Marshal") => "You lead from the battlefield, using commands and tactics to help your allies act together.",
        ("Class", "Ranger") => "You track threats, move through dangerous terrain, and bring practical wilderness skills to the party.",
        ("Class", "Rogue") => "You rely on precision, stealth, and specialized training to exploit openings and solve tricky problems.",
        ("Class", "Sorcerer") => "Your magic comes from an innate or transformative source that shapes the spells you wield.",
        ("Class", "Warlock") => "A pact with a powerful patron gives you magic and an ongoing connection to the source of that power.",
        ("Class", "Wizard") => "You study arcane magic, record spells in a spellbook, and prepare a selection for the challenges ahead.",
        ("Background", "Acolyte") => advanced
            ? "Your life in a religious community taught you its rituals and brought you into contact with people who share your faith."
            : "You served a temple or religious order, learning sacred rites and building ties with other worshippers.",
        ("Background", "Artisan" or "Guild Artisan" or "Clan Crafter") => "You learned a craft and earned a living producing skilled work.",
        ("Background", "Charlatan") => "You made a living through false identities, persuasion, or carefully staged cons.",
        ("Background", "Criminal") => "You have experience operating outside the law and know how to work with people who do the same.",
        ("Background", "Entertainer") => "You earned your living by performing and learned how to hold an audience’s attention.",
        ("Background", "Farmer") => "Years of working the land taught you the rhythms of growing seasons and caring for livestock.",
        ("Background", "Folk Hero") => "An extraordinary deed earned you the loyalty of ordinary people.",
        ("Background", "Hermit") => "You spent a significant period in seclusion, with time to study, reflect, or make a discovery.",
        ("Background", "Noble" or "Waterdhavian Noble") => "Your upbringing among the privileged exposed you to high society and its obligations.",
        ("Background", "Outlander") => "You lived away from settled society and learned to travel and survive in the wilderness.",
        ("Background", "Sage" or "Cloistered Scholar") => "You pursued knowledge through study, research, and relationships with other scholars.",
        ("Background", "Sailor") => "Life aboard a vessel taught you seamanship and how to work as part of a crew.",
        ("Background", "Soldier" or "Mercenary Veteran") => "Military service gave you training, comrades, and firsthand experience of conflict.",
        ("Background", "Urchin") => "You grew up making your own way through city streets, learning where to go and whom to trust.",
        ("Culture", "Villager") => "You grew up in a small community where neighbors rely on one another and daily life often involves working with animals.",
        ("Alignment", "True Neutral") => "You make decisions without a strong commitment to good, evil, law, or chaos.",
        ("Alignment", _) => $"Your character’s usual outlook is {value.ToLowerInvariant()}. Use it as a roleplaying cue when weighing difficult decisions.",
        _ => null
    };
}
