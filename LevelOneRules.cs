namespace DndCharacterSheet;

internal static class LevelOneRules
{
    internal record Choice(string Id, string Label, string[] Options);

    private const string Dragons = "Black|Blue|Brass|Bronze|Copper|Gold|Green|Red|Silver|White";
    private const string Terrains = "Arctic|Coast|Desert|Forest|Grassland|Mountain|Swamp|Underdark";
    private const string Adversaries = "Aberrations|Beasts|Celestials|Constructs|Dragons|Elementals|Fey|Fiends|Giants|Monstrosities|Oozes|Plants|Undead";

    internal static IEnumerable<Choice> Choices(bool advanced, string className, string origin, string culture,
        string archetype, HashSet<string> books, string[] skills, string[] languages,
        IReadOnlyDictionary<string, string> selected)
    {
        var choices = new List<Choice>();
        var tashas = books.Contains("tashas");
        string Value(string id) => selected.TryGetValue(id, out var value) ? value : "";
        void Pick(string id, string label, string options) => choices.Add(new(id, label, options.Split('|')));
        void Spell(string id, string label, string spellClass, int level = 0) =>
            choices.Add(new(id, label, SpellCatalog.For(spellClass, advanced, books)
                .Where(spell => spell.Level == level).Select(spell => spell.Name).ToArray()));
        void Language(string id, string label) => choices.Add(new(id, label,
            ProficiencyRules.Languages(advanced).Where(language => !languages.Contains(language)).ToArray()));

        if (className == "Fighter")
        {
            choices.Add(new("fighting-style", "Fighting Style", CasterProgressChoices.FighterStyles(advanced, books)));
        }

        if (className == "Ranger")
        {
            if (!advanced && tashas)
            {
                Pick("enemy-feature", "Ranger enemy feature", "Favored Enemy|Favored Foe");
                Pick("exploration-feature", "Ranger exploration feature", "Natural Explorer|Deft Explorer");
            }
            if (!advanced && (!tashas || Value("exploration-feature") == "Natural Explorer"))
                Pick("terrain", "Favored Terrain", Terrains);
            if (!advanced && Value("exploration-feature") == "Deft Explorer" && skills.Length > 0)
            {
                choices.Add(new("canny", "Canny expertise", skills));
                Language("language-canny-1", "Canny language 1");
                Language("language-canny-2", "Canny language 2");
            }
            if (advanced || !tashas || Value("enemy-feature") == "Favored Enemy")
            {
                Pick("adversary", advanced ? "Studied Adversary" : "Favored Enemy", Adversaries + "|Two humanoid groups");
                if (Value("adversary") == "Two humanoid groups")
                {
                    const string humanoids = "Dragonborn|Dwarves|Elves|Gnolls|Gnomes|Goblinoids|Halflings|Humans|Kobolds|Lizardfolk|Orcs";
                    Pick("humanoid-1", "First humanoid group", humanoids);
                    Pick("humanoid-2", "Second humanoid group", humanoids);
                }
                if (!advanced && Value("adversary").Length > 0)
                    choices.Add(new("language-enemy", "Favored Enemy language",
                        ["No language granted", .. ProficiencyRules.Languages(false).Where(language => !languages.Contains(language))]));
            }
        }

        if (className == "Warlock")
        {
            if (advanced && PatronSpellRules.NativePatron(archetype))
                choices.Add(new("patron-list", "Patron spell list", PatronSpellRules.NativeLists));
            if (archetype == "The Genie")
                Pick("genie-kind", "Genie kind", "Dao|Djinni|Efreeti|Marid");
            if (archetype == "Alienist")
                Pick("starstruck", "Starstruck", "Alien Curse|Psionic Awakening");
            if (archetype == "Diabolist")
                Pick("sanguine-contract", "Sanguine Contract", "Dark Blessing|Diabolical Curse");
            if (archetype == "Spellbound")
                Pick("rewoven-with-magic", "Rewoven With Magic", "Quickling Sprint|Spellbinder’s Curse");
        }

        if (advanced && className == "Sorcerer" && CasterProgressChoices.FirstArchetypeSpells(archetype) is { Length: > 0 } originSpells)
            choices.Add(new("sorcerer-archetype-spell", "Sorcerer archetype spell", originSpells));
        if (className == "Cleric" && archetype == ArcanaDomainRules.Name)
        {
            Spell("cantrip-class", "Arcane Initiate cantrip 1", "Wizard");
            Spell("cantrip-class-2", "Arcane Initiate cantrip 2", "Wizard");
        }

        if (origin == "Elf (High)")
            Spell("cantrip-origin", "High Elf Wizard cantrip", "Wizard");
        if (archetype == "Draconic Bloodline")
            Pick("dragon-sorcerer", "Dragon Ancestor", Dragons);
        if (archetype == "Divine Soul")
            Pick("divine-affinity", "Divine Magic affinity", "Good|Evil|Law|Chaos|Neutrality");

        if (!advanced)
        {
            if (origin == "Dragonborn")
                Pick("dragon-heritage", "Draconic Ancestry", Dragons);
            if (archetype == "Nature Domain")
                Spell("cantrip-class", "Acolyte of Nature cantrip", "Druid");
            return choices;
        }

        Pick("destiny", "Destiny", string.Join("|", DestinyInfo.Names));
        var gifts = HeritageGiftInfo.Options(origin);
        if (gifts.Length > 0)
            choices.Add(new("heritage-gift", "Heritage Gift", gifts));
        if (origin == "Dragonborn")
        {
            Pick("breath-damage", "Dragon Breath damage", "Acid|Cold|Fire|Force|Lightning|Necrotic|Poison|Psychic|Radiant|Thunder");
            Pick("breath-shape", "Dragon Breath area", "15-foot cone|30-foot line");
        }
        if (origin == "Orc" && Value("heritage-gift") == "Acclimatized")
            Pick("orc-terrain", "Acclimatized terrain", "Arctic|Desert|Mountain|Swamp");
        if (origin == "Orc" && Value("heritage-gift") == "Magic Adept")
            Spell("cantrip-origin", "Magic Adept Wizard cantrip", "Wizard");
        if (culture == "High Elf")
            choices.Add(new("cantrip-culture", "Magical Versatility cantrip",
                new[] { "Bard", "Cleric", "Druid", "Herald", "Sorcerer", "Warlock", "Wizard" }
                    .SelectMany(name => SpellCatalog.For(name, true, books)).Where(spell => spell.Level == 0)
                    .Select(spell => spell.Name).Distinct().Order().ToArray()));
        if (culture == "Godbound")
        {
            Pick("godbound-list", "Religious Education spell list", "Cleric|Druid|Herald");
            if (Value("godbound-list").Length > 0)
                Spell("cantrip-culture", "Religious Education cantrip", Value("godbound-list"));
        }

        switch (className)
        {
            case "Adept":
                Pick("adroit-defense", "Adroit Defense", "Agile Defense|Brutal Defense");
                break;
            case "Bard":
                Pick("art-specialty", "Starting Art Specialty", "Percussion|String Instruments|Visual|Voice|Wind Instruments");
                break;
            case "Berserker":
                Pick("battle-defense", "Battle Defense", "Juggernaut|Rugged Defense");
                Pick("talent", "Developed Talent", "Agile Sprinter|Flock Step|Lead the Pack|Mark of the Wilderness|Natural Tracker|Path of Blustery Autumns|Path of Drowning Springs|Path of Lean Winters|Path of Scorching Summers|Sharpened Senses");
                break;
            case "Cleric":
                if (archetype == AdvancedClericArchetypes.SunPriest)
                    choices.Add(new("cantrip-class", "Favored Illumination", AdvancedClericArchetypes.Illumination));
                Pick("defensive-blessing", "Defensive Blessing", "Armor of Conviction|Sacred Archery|Spirit Soldier");
                Pick("sacred-call", "Sacred Call", "Clerical Charisma|Ordination|Zeal of the Convert");
                if (Value("sacred-call") == "Clerical Charisma" && skills.Contains("Performance"))
                    choices.Add(new("sacred-call-skill", "Replacement for Performance",
                        SkillRules.All(true).Where(skill => !skills.Contains(skill)).ToArray()));
                break;
            case "Druid":
                const string secrets = "Aquatic Delver|Cavern Skulker|Desert Dweller|Eldritch Survivor|Herbal Apothecary|Marshland Guide|Master Forager|Mountain Climber|Tundra Explorer";
                Pick("nature-secret-1", "Secret of Nature 1", secrets);
                Pick("nature-secret-2", "Secret of Nature 2", secrets);
                break;
            case "Fighter":
                choices.Add(new("soldiering-knack", "Soldiering Knack", ClassKnackInfo.Options("soldiering-knack")));
                break;
            case "Ranger":
                var knacks = ClassKnackInfo.Options("exploration-knack-1");
                choices.Add(new("exploration-knack-1", "Exploration Knack 1", knacks));
                choices.Add(new("exploration-knack-2", "Exploration Knack 2", knacks));
                break;
            case "Rogue":
                choices.Add(new("skill-trick", "Skill Trick", ClassKnackInfo.Options("skill-trick")));
                if (Value("skill-trick") == "Expertise Training")
                    Pick("expertise-training", "Expertise Training skill or tool", "Acrobatics|Athletics|Investigation|Perception|Stealth|Thieves’ tools");
                break;
        }
        return choices;
    }

    internal static string[] Automatic(bool advanced, string className) => (advanced, className) switch
    {
        (_, "Artificer") => ["Magical Tinkering", "Spellcasting"],
        (false, "Barbarian") => ["Rage", "Unarmored Defense"],
        (true, "Berserker") => ["Rage"],
        (false, "Bard") => ["Bardic Inspiration", "Spellcasting"],
        (true, "Bard") => ["Bardic Inspiration", "Battle Hymn", "Spellcasting"],
        (_, "Cleric") => ["Spellcasting"],
        (_, "Druid") => ["Druidic", "Spellcasting"],
        (false, "Fighter") => ["Second Wind"],
        (true, "Fighter") => ["Combat Maneuvers"],
        (false, "Monk") => ["Unarmored Defense", "Martial Arts"],
        (true, "Adept") => ["Martial Arts"],
        (false, "Paladin") => ["Divine Sense", "Lay on Hands"],
        (true, "Herald") => ["Divine Sense", "Lay on Hands", "Spellcasting"],
        (true, "Marshal") => ["Commanding Presence", "Rallying Surge"],
        (true, "Ranger") => ["Familiar Terrain"],
        (_, "Rogue") => ["Sneak Attack"],
        (_, "Sorcerer") => ["Spellcasting"],
        (false, "Warlock") => ["Pact Magic"],
        (true, "Warlock") => ["Pact Magic", "Eldritch Blast"],
        (_, "Wizard") => ["Spellcasting", "Arcane Recovery"],
        _ => []
    };

    internal static string Description(string option) => option switch
    {
        "Archery" => "+2 to attack rolls with ranged weapons.",
        "Defense" => "+1 to Armor Class while wearing armor.",
        "Dueling" => "+2 to damage when wielding a melee weapon in one hand with no other weapon.",
        "Protection" => "Use your shield and reaction to protect a nearby ally from an attack.",
        "Two-Weapon Fighting" => "Add your ability modifier to the damage of your additional attack.",
        "Superior Technique" => "Learn one Battle Master maneuver and gain a d6 superiority die.",
        "Armor of Conviction" => "While unarmored and without a shield, AC is 10 + Dexterity modifier + Wisdom modifier. Shield of Faith is always prepared.",
        "Sacred Archery" => "Gain light armor, medium armor, and ranged martial weapon proficiency.",
        "Spirit Soldier" => "Gain light armor, medium armor, and shield proficiency.",
        "Clerical Charisma" => "Gain Performance proficiency.",
        "Second Wind" => "As a bonus action, regain 1d10 + your Fighter level hit points once per short or long rest.",
        "Sneak Attack" => "Deal an extra 1d6 damage once per turn when you meet your ruleset’s Sneak Attack conditions.",
        "Arcane Recovery" => "Once per day after a short rest, a level-1 Wizard can recover one expended 1st-level spell slot.",
        "Lay on Hands" => "At level 1, you have a pool of 5 hit points of healing.",
        "Deft Explorer" => "At level 1, Canny doubles your proficiency bonus for one skill and grants two languages.",
        "Favored Foe" => "Mark a creature you hit. The first hit on each of your turns deals an extra 1d4 while you maintain concentration.",
        _ => ""
    };
}
