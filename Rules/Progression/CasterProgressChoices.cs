namespace DndCharacterSheet;

public static class CasterProgressChoices
{
    public sealed record Choice(string Key, string Label, string Group, string[] Options);

    private static readonly string[] LegacyMeta = ["Careful Spell", "Distant Spell", "Empowered Spell", "Extended Spell",
        "Heightened Spell", "Quickened Spell", "Subtle Spell", "Twinned Spell"];
    private static readonly string[] MinorMeta = ["Delayed Spell", "Distant Spell", "Persistent Spell", "Reliable Spell", "Subdual Spell", "Subtle Spell", "Treacherous Spell"];
    private static readonly string[] ModerateMeta = ["Careful Spell", "Empowered Spell", "Heightened Spell", "Quickened Spell", "Reflexive Spell", "Refracting Spell", "Twinned Spell"];
    private static readonly string[] MajorMeta = ["Consumptive Spell", "Contingent Spell", "Echo Spell", "Intense Spell"];
    internal static string[] MetamagicOptions(bool advanced, HashSet<string> books) => advanced
        ? [.. MinorMeta, .. ModerateMeta, .. MajorMeta]
        : books.Contains("tashas") ? [.. LegacyMeta, "Seeking Spell", "Transmuted Spell"] : LegacyMeta;
    private static readonly string[] Manifestations = ["Blizzard", "Corrosion", "Hurricane", "Inferno", "Venom"];
    private static readonly string[] Innovations = ["Draw Nourishment", "Hot Air", "Lingering Touch", "Retrace", "Mage Hunter", "Magnetic Step", "Strange Traces", "Ominous Insight", "Wode Sense"];
    private static readonly string[] TerrainBoons = ["Ignore difficult terrain", "Ignore extreme conditions", "Swim speed", "Climb without checks", "Flight for 1 sorcery point"];
    private static readonly Dictionary<string, string[]> ArchetypeSpells = new()
    {
        ["Draconist"] = ["Animal Friendship|Burning Hands|Charm Person|Thunderwave", "Alter Self|Gust of Wind|Scorching Ray|Shatter",
            "Fear|Fireball|Fly|Lightning Bolt", "Dominate Beast|Ice Storm|Private Sanctum|Wall of Fire", "Cone of Cold|Dominate Person|Insect Plague|Legend Lore"],
        ["Enigma"] = ["Color Spray|Faerie Fire|Grease|Hideous Laughter", "Blindness/Deafness|Enlarge/Reduce|Levitate|Shatter",
            "Darklight|Fear|Hypnotic Pattern|Stinking Cloud", "Black Tentacles|Confusion|Hallucinatory Terrain|Phantasmal Killer", "Cloudkill|Flame Strike|Wall of Force|Wall of Stone"],
        ["Traveler"] = ["Comprehend Languages|Faerie Fire|Feather Fall|Longstrider", "Darkvision|Levitate|Misty Step|Pass without Trace",
            "Blink|Fly|Protection from Energy|Water Walk", "Banishment|Dimension Door|Freedom of Movement|Greater Invisibility", "Conjure Elemental|Mislead|Teleportation Circle|Tree Stride"]
    };

    private static readonly (int Level, string Features, string Items)[] InfusionTiers =
    [
        (2, "Armor of Magical Strength|Enhanced Arcane Focus|Enhanced Defense|Enhanced Weapon|Homunculus Servant|Mind Sharpener|Repeating Shot|Returning Weapon",
            "Alchemy Jug|Bag of Holding|Cap of Water Breathing|Goggles of Night|Rope of Climbing|Sending Stones|Wand of Magic Detection|Wand of Secrets"),
        (6, "Boots of the Winding Path|Radiant Weapon|Repulsion Shield|Resistant Armor",
            "Boots of Elvenkind|Cloak of Elvenkind|Cloak of the Manta Ray|Eyes of Charming|Gloves of Thievery|Lantern of Revealing|Pipes of Haunting|Ring of Water Walking"),
        (10, "Helm of Awareness", "Boots of Striding and Springing|Boots of the Winterlands|Bracers of Archery|Brooch of Shielding|Cloak of Protection|Eyes of the Eagle|Gauntlets of Ogre Power|Gloves of Missile Snaring|Gloves of Swimming and Climbing|Hat of Disguise|Headband of Intellect|Helm of Telepathy|Medallion of Thoughts|Necklace of Adaptation|Periapt of Wound Closure|Pipes of the Sewers|Quiver of Ehlonna|Ring of Jumping|Ring of Mind Shielding|Slippers of Spider Climbing|Winged Boots"),
        (14, "Arcane Propulsion Armor", "Amulet of Health|Belt of Hill Giant Strength|Boots of Levitation|Boots of Speed|Bracers of Defense|Cloak of the Bat|Dimensional Shackles|Gem of Seeing|Horn of Blasting|Ring of Free Action|Ring of Protection|Ring of the Ram")
    ];

    internal static string[] FirstArchetypeSpells(string archetype) =>
        ArchetypeSpells.TryGetValue(archetype, out var tiers) ? tiers[0].Split('|') : [];

    internal static IEnumerable<ReviewSpell> SelectedArchetypeSpells(CharacterReviewData sheet) =>
        sheet.Features.Where(feature => feature.Key == "Sorcerer archetype spell" || feature.Key.StartsWith("Sorcerer archetype spell ", StringComparison.Ordinal))
            .Select(feature => new ReviewSpell(feature.Value,
                SpellDetails.LevelFor(feature.Value, sheet.Advanced, PlayRules.Books(sheet)) ??
                ArchetypeSpells.Values.SelectMany(tiers => tiers.Select((tier, index) => (tier, index)))
                    .Where(entry => entry.tier.Split('|').Contains(feature.Value)).Select(entry => entry.index + 1).FirstOrDefault()))
            .Where(spell => spell.Level > 0).DistinctBy(spell => spell.Name);

    internal static int InfusionsKnown(int level) => level < 2 ? 0 : 4 + 2 * ((level - 2) / 4);

    internal static Choice[] Pending(CharacterReviewData sheet, string className, int level, string archetype)
    {
        var choices = new List<Choice>();
        void Add(string label, string[] options, string? group = null, int? index = null) =>
            choices.Add(new(index is { } number ? $"{label} {number}" : label, index is { } n ? $"{label} {n}" : label, group ?? label, options));
        void Slots(string label, int count, string[] options, string group)
        {
            for (var slot = 1; slot <= count; slot++) Add(label, options, group, slot);
        }

        if (className == "Wizard")
        {
            if (level >= 2 && archetype == ElfBladesingerRules.Bladesinging)
                Add("Bladesinger weapon proficiency", ElfBladesingerRules.TrainingWeapons);
            if (sheet.Advanced)
            {
                if (level >= 3) Add("Scholarly Excellence", RoteCantrips(sheet).Length > 0
                    ? ["Academic", "Ritual Efficiency", "Rote Memorization"] : ["Academic", "Ritual Efficiency"]);
                if (level >= 3 && CharacterStats.Feature(sheet, "Scholarly Excellence") == "Academic")
                    Add("Academic skill", ["Arcana", "History", "Nature", "Religion"]);
                if (level >= 3 && CharacterStats.Feature(sheet, "Scholarly Excellence") == "Rote Memorization")
                    Add("Rote Memorization cantrip", RoteCantrips(sheet));
                if (level >= 7) Add("Spell Study", ["Arcane Objects", "Detective Spell Study", "Fauna and Flora"]);
                if (level >= 9) Add("Wizard’s Flair", ["Awe and Wonder", "Terror", "Brilliance", "Warding"]);
                if (level >= 15) Add("Arcane Defenses", ["Mental Discipline", "Mystic Mantle", "Superior Countermagic"]);
                var studyOptions = new List<string> { "Air Lift", "Eidetic Memory", "Loremaster of Creatures", "Loremaster of Travel" };
                if (sheet.Magic.Spellbook.Any(spell => spell.Name == "Detect Magic")) studyOptions.Add("Detect Magic Savant");
                if (sheet.Magic.Spellbook.Any(spell => WizardSpellSchools.For(spell.Name) == "Illusion")) studyOptions.Add("Illusion Detective");
                if (sheet.Magic.Cantrips.Any(spell => spell.Name == "Mending")) studyOptions.Add("Persistent Mending");
                if (sheet.Magic.Cantrips.Any(spell => spell.Name == "Prestidigitation")) studyOptions.Add("Presto, Prestidigitation!");
                Slots("Elective Study", level < 4 ? 0 : level == 20 ? 5 : level / 4, studyOptions.ToArray(), "Elective Study");
                if (level >= 18) Add("Spell Intensity", ["Binding", "Burn", "Chain", "Duality", "Overchannel"]);
            }
            foreach (var choice in ElfBladesingerRules.WizardChoices(sheet.Advanced, level))
                Add(choice, sheet.Magic.Spellbook.Where(spell => spell.Level == ElfBladesingerRules.SpellRank(choice))
                    .Select(spell => spell.Name).ToArray(),
                    choice.StartsWith("Signature Spell ", StringComparison.Ordinal) ? "Wizard signatures" : choice);
        }
        if (className == "Artificer")
        {
            var infusions = InfusionTiers.Where(tier => tier.Level <= level).SelectMany(tier =>
                tier.Features.Split('|').Concat(tier.Items.Split('|').Select(item => $"Replicate Magic Item: {item}"))).ToArray();
            Slots("Artificer infusion", InfusionsKnown(level), infusions, "Infusions");
            if (level >= 3 && archetype == "Armorer") Add("Armor Model", ["Guardian", "Infiltrator"]);
        }
        if (className == "Sorcerer")
        {
            if (archetype == "Draconic Bloodline")
                Add("Dragon Ancestor", ["Black", "Blue", "Brass", "Bronze", "Copper", "Gold", "Green", "Red", "Silver", "White"]);
            if (archetype == "Divine Soul")
                Add("Divine Magic affinity", ["Good", "Evil", "Law", "Chaos", "Neutrality"]);
            if (!sheet.Advanced)
            {
                var options = MetamagicOptions(false, PlayRules.Books(sheet));
                Slots("Metamagic", level < 3 ? 0 : level < 10 ? 2 : level < 17 ? 3 : 4, options, "Metamagic");
            }
            else
            {
                if (ArchetypeSpells.TryGetValue(archetype, out var tiers))
                    foreach (var gained in new[] { 1, 3, 5, 7, 9 }.Where(gained => gained <= level))
                        Add("Sorcerer archetype spell", tiers.Take((gained + 1) / 2).SelectMany(tier => tier.Split('|')).ToArray(),
                            "Archetype spells", gained);
                if (level >= 2) Add("Manifestation", Manifestations);
                if (level >= 3) Add("Latent Power", ["All Eyes", "Daunting Energy", "Unsuspecting"]);
                if (level >= 6) Add("Arcane Refinement", ["Deep Font", "Patient Aptitude", "Prodigious Innovator"]);
                if (level >= 9) Add("Rapturous Presence", ["Larger Than Life", "Nobody’s Fool", "Otherworldly"]);
                if (level >= 12)
                {
                    var current = CharacterStats.Feature(sheet, "Manifestation");
                    Add("Evolving Manifestation", current is null ? [] : [.. Manifestations.Where(name => name != current), $"Evolving {current}"]);
                }
                Slots("Arcane Innovation", level < 4 ? 0 : level == 20 ? 5 : level / 4, Innovations, "Innovations");
                Slots("Minor Metamagic", level < 3 ? 0 : 2 + new[] { 5, 10, 15, 19 }.Count(gain => gain <= level), MinorMeta, "Minor Metamagic");
                Slots("Moderate Metamagic", level < 3 ? 0 : 1 + new[] { 10, 19 }.Count(gain => gain <= level), ModerateMeta, "Moderate Metamagic");
                Slots("Major Metamagic", level < 15 ? 0 : level < 20 ? 1 : 2, MajorMeta, "Major Metamagic");
                if (level >= 14 && archetype == "Traveler") Add("All Terrains", TerrainBoons);
            }
        }
        if (!sheet.Advanced && className is ("Paladin" or "Ranger") && level >= 2)
        {
            var styles = className == "Paladin" ? new[] { "Defense", "Dueling", "Great Weapon Fighting", "Protection" }
                : ["Archery", "Defense", "Dueling", "Two-Weapon Fighting"];
            if (PlayRules.Books(sheet).Contains("tashas"))
                styles = className == "Paladin" ? [.. styles, "Blind Fighting", "Blessed Warrior", "Interception"]
                    : [.. styles, "Blind Fighting", "Druidic Warrior", "Thrown Weapon Fighting"];
            Add("Fighting Style", styles);
            if (CharacterStats.Feature(sheet, "Fighting Style") is "Blessed Warrior" or "Druidic Warrior")
                Slots("Fighting Style cantrip", 2, SpellCatalog.For(className == "Paladin" ? "Cleric" : "Druid", false, PlayRules.Books(sheet))
                    .Where(spell => spell.Level == 0).Select(spell => spell.Name).ToArray(), "Fighting Style cantrip");
        }
        if (!sheet.Advanced && className == "Bard")
        {
            var books = PlayRules.Books(sheet);
            foreach (var gained in new[] { 6, 10, 14, 18 }.Where(gained => gained <= level && (gained != 6 || archetype == "College of Lore")))
            {
                var options = CharacterOptions.AvailableClasses(false, books).SelectMany(option => SpellCatalog.For(option.Name, false, books))
                    .Where(spell => spell.Level <= SpellcastingRules.FullCasterSpellLevel(gained) && !sheet.Magic.Cantrips.Concat(sheet.Magic.Known).Any(known => known.Name == spell.Name))
                    .Select(spell => spell.Name).Distinct().Order().ToArray();
                Add($"Magical Secrets at {gained}", options, "Magical Secrets", 1);
                Add($"Magical Secrets at {gained}", options, "Magical Secrets", 2);
            }
        }
        if (className == "Warlock")
        {
            if (sheet.Advanced && PatronSpellRules.NativePatron(archetype))
                Add("Patron spell list", PatronSpellRules.NativeLists);
            if (archetype == "The Genie") Add("Genie kind", ["Dao", "Djinni", "Efreeti", "Marid"]);
            if (archetype == "Alienist") Add("Starstruck", ["Alien Curse", "Psionic Awakening"]);
            if (archetype == "Diabolist") Add("Sanguine Contract", ["Dark Blessing", "Diabolical Curse"]);
            if (archetype == "Spellbound") Add("Rewoven With Magic", ["Quickling Sprint", "Spellbinder’s Curse"]);
            if (!sheet.Advanced)
                for (var spellLevel = 6; spellLevel <= 9 && level >= spellLevel * 2 - 1; spellLevel++)
                    Add($"Mystic Arcanum {spellLevel}", SpellCatalog.For("Warlock", false, PlayRules.Books(sheet))
                        .Concat(PatronSpellRules.For(archetype, false, PlayRules.Books(sheet), null, CharacterStats.Feature(sheet, "Genie kind")))
                        .Where(spell => spell.Level == spellLevel && !(sheet.PactMagicLevel == sheet.CharacterLevel && sheet.Magic.Known.Any(known => known.Level == spellLevel)))
                        .Select(spell => spell.Name).Distinct().Order().ToArray());
            if (level >= 3)
                Add("Pact Boon", PlayRules.Books(sheet).Contains("tashas") && !sheet.Advanced
                    ? ["Pact of the Blade", "Pact of the Chain", "Pact of the Tome", "Pact of the Talisman"]
                    : ["Pact of the Blade", "Pact of the Chain", "Pact of the Tome"]);
        }
        if (archetype == "Hunter")
        {
            if (level >= 3) Add("Hunter’s Prey", ["Colossus Slayer", "Giant Killer", "Horde Breaker"]);
            if (level >= 7) Add("Defensive Tactics", ["Escape the Horde", "Multiattack Defense", "Steel Will"]);
            if (level >= 11) Add("Hunter Multiattack", ["Volley", "Whirlwind Attack"]);
            if (level >= 15) Add("Superior Hunter’s Defense", ["Evasion", "Stand Against the Tide", "Uncanny Dodge"]);
        }
        if (archetype is "Gloom Stalker" or "Samurai" && level >= 7 && sheet.Saves.Contains(nameof(Ability.Wisdom)))
            Add("Iron Mind or Elegant Courtier save", new[] { "Intelligence", "Charisma" }.Except(sheet.Saves).ToArray());
        if (archetype == "Path of the Totem Warrior")
        {
            var totems = PlayRules.Books(sheet).Contains("sword-coast") ? new[] { "Bear", "Eagle", "Wolf", "Elk", "Tiger" } : ["Bear", "Eagle", "Wolf"];
            if (level >= 3) Add("Totem Spirit", totems);
            if (level >= 6) Add("Aspect of the Beast", totems);
            if (level >= 14) Add("Totemic Attunement", totems);
        }
        if (archetype == "Path of the Storm Herald" && level >= 3)
            Add("Storm Aura environment", ["Desert", "Sea", "Tundra"]);
        if (archetype == "Circle of the Land")
        {
            if (level >= 2) Add("Land bonus cantrip", SpellCatalog.For("Druid", sheet.Advanced, PlayRules.Books(sheet))
                .Where(spell => spell.Level == 0 && !sheet.Magic.Cantrips.Any(old => old.Name == spell.Name)).Select(spell => spell.Name).ToArray());
            if (level >= 3) Add("Land terrain", SubclassSpellRules.LandTerrains);
        }
        if (archetype == "School of Illusion" && level >= 2 && sheet.Magic.Cantrips.Any(spell => spell.Name == "Minor Illusion"))
            Add("Improved Minor Illusion bonus cantrip", SpellCatalog.For("Wizard", sheet.Advanced, PlayRules.Books(sheet))
                .Where(spell => spell.Level == 0 && !sheet.Magic.Cantrips.Any(old => old.Name == spell.Name)).Select(spell => spell.Name).ToArray());
        if (archetype == "College of Swords" && level >= 3)
            Add("Subclass Fighting Style", ["Dueling", "Two-Weapon Fighting"]);
        if (archetype is "Champion" or "Knight" && level >= 10)
            Add("Additional Fighting Style", FighterStyles(sheet.Advanced, PlayRules.Books(sheet))
                .Where(style => style != CharacterStats.Feature(sheet, "Fighting Style")).ToArray());
        if (archetype == "Skinchanger" && level >= 6)
            Add("Nature’s Wrath", ["Acid", "Cold", "Fire", "Lightning"]);
        if (archetype == "Guardian" && level >= 6)
            Add("Druidic Tradition", ["Harvest Boon", "Traditional Spells", "Transfer Vitality"]);
        if (archetype == "Wildborn")
        {
            if (level >= 7) Add("Nature’s Wellspring", ["Magical Intuition", "Magical Weapons", "Overcome Magic"]);
            if (level >= 15) Add("Naturally Attuned", ["Magical Abundance", "Magic Resistance"]);
        }
        if (archetype == "Talented Tactician")
        {
            if (level >= 7) Add("Student of War", ["Culture", "History", "Nature"]);
            if (level >= 15) Add("Superior Tactics", ["More Tactical", "Tactical Efficacy"]);
            if (level >= 18) Add("Hidden Resources", ["Dig Deeper", "Reach Further"]);
        }
        if (archetype == "Arcanist" && level >= 2)
        {
            Add("Scholarly Specialty", ["Abjuration", "Conjuration", "Divination", "Enchantment", "Evocation", "Illusion", "Necromancy", "Transmutation"]);
            Add("Esoteric Talent", ["Bend Magic", "Flash of Insight", "Quick Step"]);
            if (level >= 6) Add("Refined Learning", ["Arcane Armor", "Energy Retention", "War Magic"]);
            if (level >= 10) Add("Superior Talent", ["Perfect Control", "Secondary Learning", "Splinter Spell"]);
            if (level >= 14) Add("Specialized Mastery", ["Battle Hardiness", "Heightened Potency", "Precise Understanding"]);
        }
        return choices.Where(choice => choice.Options.Length > 0 && CharacterStats.Feature(sheet, ExistingKey(choice.Key)) is null).ToArray();
    }

    internal static string[] FighterStyles(bool advanced, HashSet<string> books) => advanced
        ? ["Archery", "Battle Ready", "Defense", "Dueling", "Great Weapon Fighting", "Mounted Combatant", "Protection",
            "Technical Fighting", "Thrown Weapon Fighting", "Tireless Fighting", "Two-Weapon Fighting", "Unarmed Fighting"]
        : books.Contains("tashas")
            ? ["Archery", "Defense", "Dueling", "Great Weapon Fighting", "Protection", "Two-Weapon Fighting",
                "Blind Fighting", "Interception", "Superior Technique", "Thrown Weapon Fighting", "Unarmed Fighting"]
            : ["Archery", "Defense", "Dueling", "Great Weapon Fighting", "Protection", "Two-Weapon Fighting"];

    internal static string[] RoteCantrips(CharacterReviewData sheet) => sheet.Magic.Cantrips
        .Where(spell =>
        {
            var info = SpellDetails.For(spell.Name, null, sheet.Advanced, PlayRules.Books(sheet));
            return info.Benefits.Any(fact => fact.StartsWith("Casting Time: 1 action", StringComparison.OrdinalIgnoreCase))
                && !info.Benefits.Any(fact => fact.StartsWith("Damage", StringComparison.OrdinalIgnoreCase));
        }).Select(spell => spell.Name).Distinct().Order().ToArray();

    internal static CharacterReviewData WithCurrentChoices(CharacterReviewData sheet, IReadOnlyDictionary<string, string> values) =>
        sheet with { Features = [.. sheet.Features, .. values.Where(entry => entry.Key is ("Scholarly Excellence" or "Fighting Style") &&
            entry.Value.Length > 0 && CharacterStats.Feature(sheet, entry.Key) is null)] };

    private static string ExistingKey(string key) => key == "Sorcerer archetype spell 1" ? "Sorcerer archetype spell" : key;

    internal static string[] Options(CharacterReviewData sheet, Choice choice, IReadOnlyDictionary<string,string> values)
    {
        var selected = sheet.Features.Where(feature => SharesGroup(choice, feature.Key)).Select(feature => feature.Value)
            .Concat(values.Where(pair => pair.Key != choice.Key && SharesGroup(choice, pair.Key)).Select(pair => pair.Value)).ToHashSet();
        if (choice.Key == "Evolving Manifestation" && choice.Options.Length == 0 && values.TryGetValue("Manifestation", out var original))
            return [.. Manifestations.Where(name => name != original), $"Evolving {original}"];
        return choice.Options.Where(option => !selected.Contains(option)).ToArray();
    }

    private static bool SharesGroup(Choice choice, string key) => choice.Group switch
    {
        "Wizard signatures" => key.StartsWith("Signature Spell ", StringComparison.Ordinal),
        "Archetype spells" => key.StartsWith("Sorcerer archetype spell", StringComparison.Ordinal),
        "Infusions" => key.StartsWith("Artificer infusion ", StringComparison.Ordinal),
        "Innovations" => key.StartsWith("Arcane Innovation ", StringComparison.Ordinal),
        _ => key.StartsWith($"{choice.Group} ", StringComparison.Ordinal)
    };

    internal static CharacterReviewData Apply(CharacterReviewData sheet, IEnumerable<Choice> choices, IReadOnlyDictionary<string,string> values) =>
        sheet with { Features = [.. sheet.Features, .. choices
            .Where(choice => values.TryGetValue(choice.Key, out var value) && Options(sheet, choice, values).Contains(value))
            .Select(choice => new KeyValuePair<string,string>(ExistingKey(choice.Key), values[choice.Key]))] };
}
