namespace DndCharacterSheet;

internal static class CharacterFeatureInfo
{
    private const string Guide = "Level Up: Adventurer’s Guide";
    private const string Handbook = "D&D 5e (2014) Player’s Handbook";

    internal static ChoiceInfo Selection(CharacterReviewData sheet, string label, string value) =>
        Selection(sheet.Advanced, PlayRules.Books(sheet), label, value);

    internal static ChoiceInfo Selection(bool advanced, HashSet<string> books, string label, string value)
    {
        if (label.Contains("Metamagic", StringComparison.OrdinalIgnoreCase) && MetamagicInfo.For(value, advanced) is { } metamagic)
            return metamagic;
        if (ClassMechanicsInfo.Selection(advanced, label, value) is { } mechanics)
            return mechanics;
        if (advanced)
        {
            if (label.StartsWith("Exploration Knack", StringComparison.Ordinal))
                return ClassKnackInfo.Describe("exploration-knack-1", value);
            if (label.StartsWith("Soldiering Knack", StringComparison.Ordinal))
                return ClassKnackInfo.Describe("soldiering-knack", value);
            if (label.StartsWith("Skill Trick", StringComparison.Ordinal))
                return ClassKnackInfo.Describe("skill-trick", value);

            if (label == "Expertise Training skill or tool")
                return ClassKnackInfo.DescribeExpertiseTraining(value);
            if (label == "Heritage Gift")
                return HeritageGiftInfo.Describe(value);
            if (label == "Acclimatized terrain")
                return HeritageGiftInfo.DescribeTerrain(value);
            if (label == "Destiny")
                return DestinyInfo.Describe(value);
            if (ClericRules.LevelOneInfo(value) is { } cleric)
                return cleric;
        }

        if (label.Contains("cantrip", StringComparison.OrdinalIgnoreCase) ||
            label.EndsWith(" level 1 spell", StringComparison.Ordinal) ||
            label is "Ritual Caster ritual 1" or "Ritual Caster ritual 2" or "Rite Master ritual 1" or "Rite Master ritual 2" ||
            label is "Favored Illumination" or "Rote Memorization cantrip" ||
            label.StartsWith("Signature Spell ", StringComparison.Ordinal) ||
            label.StartsWith("Spell Mastery", StringComparison.Ordinal) ||
            label.StartsWith("Arcane Mastery level", StringComparison.Ordinal) ||
            label.StartsWith("Sorcerer archetype spell", StringComparison.Ordinal))
            return SpellDetails.For(value, null, advanced, books);

        return Describe(advanced, value) ?? new(value,
            DescribeCategory(label, advanced) ?? $"This is the character’s choice for {label}. See the rules for that feature in the sourcebook.",
            [], advanced ? Guide : Handbook);
    }

    internal static ChoiceInfo Automatic(CharacterReviewData sheet, string name, PlayState? play = null)
    {
        if (play?.Classes.Length > 1)
        {
            foreach (var entry in play.Classes)
            {
                if (Enumerable.Range(1, entry.Level).Any(level =>
                    LevelFeatureCatalog.For(sheet.Advanced, entry.Name, level).Contains(name)))
                    return ForClass(sheet.Advanced, entry.Name, name) ?? Unlisted(name, sheet.Advanced);
            }
        }
        return ForClass(sheet.Advanced, sheet.ClassName, name) ?? Unlisted(name, sheet.Advanced);
    }

    internal static ChoiceInfo? ForClass(bool advanced, string className, string name) =>
        ClassMechanicsInfo.Gain(advanced, className, name) ?? Describe(advanced, name);

    private static ChoiceInfo Unlisted(string name, bool advanced) =>
        new(name, "This feature comes from your class progression. See its class or archetype entry for the complete rule.",
            [], advanced ? Guide : Handbook);

    private static ChoiceInfo? Describe(bool advanced, string name)
    {
        var text = name switch
        {
            "Exploration Knack" or "Exploration Knacks" => "Rangers learn specific techniques for travel, wilderness survival, or gathering information. Open your individual knacks to see their benefits and any limits.",
            "Soldiering Knack" or "Soldiering Knacks" => "Fighter training grants fieldcraft for situations such as climbing, traveling in bad weather, or organizing a camp. Each knack has its own rules.",
            "Skill Trick" or "Skill Tricks" => "Rogue skill tricks give you new uses for skills or grant expertise dice. Open each learned trick for its specific rules.",
            "Familiar Terrain" => "When you use a proficient skill for an Intelligence or Wisdom check related to natural terrain, add an expertise die. While traveling there, difficult terrain does not slow your group’s travel and the group cannot get lost except by magic.",
            "Studied Adversary" => "Choose a creature type or two humanoid groups to study. Your studies grant advantage on Survival checks to track your adversaries and help you recall information about them.",
            "Combat Maneuvers" => "Learn techniques from your combat traditions. A maneuver gives its timing, exertion cost, and any requirements.",
            "Exertion" => "Spend points from this pool to fuel maneuvers and other techniques that list an exertion cost. Check the feature for its recovery rule.",
            "Spellcasting" => "Cast spells with the ability determined by your class. Leveled spells usually require expending a slot of the spell’s level or higher. Cantrips don’t spend a slot.",
            "Pact Magic" when advanced => "Spend Pact Magic points to cast your Warlock spells at an eligible level. This pool is tracked separately from ordinary spell slots.",
            "Pact Magic" => "Your Warlock pact slots share a spell level and recover on a short or long rest.",
            "Bardic Inspiration" => "Give an ally an inspiration die they can spend to improve an eligible roll. Check the Bard rules for die size and recharge at your level.",
            "Battle Hymn" => "At the start of your turn, expend one use of Bardic Inspiration to begin a hymn. The hymn shapes the benefits you bring to allies in battle.",
            "Rage" => "Enter a rage to fight with increased ferocity and resist certain kinds of physical damage. Your class and archetype determine eligible attacks, duration, and uses.",
            "Unarmored Defense" => "While unarmored, use your class’s alternate Armor Class calculation. Check your class for the ability modifiers used and whether a shield is allowed.",
            "Martial Arts" => "With eligible weapons and unarmed strikes, your martial training can change your damage die, let you use Dexterity, and grant additional strikes under its conditions.",
            "Druidic" => "You know the Druids’ secret language and can use it to communicate or leave hidden messages.",
            "Magical Tinkering" => "Imbue a tiny nonmagical object with a small effect such as light, a recorded message, a sound, a smell, or a visible mark.",
            "Divine Sense" => "Sense certain supernatural creatures or places consecrated or desecrated by divine powers under the conditions of your class’s feature.",
            "Commanding Presence" when advanced => "While allies are within your Marshal’s presence, you can forgo an attack to let an ally attack at your command. The feature’s range grows with Marshal level.",
            "Rallying Surge" => "Use your leadership in a critical moment to rally nearby companions. Check the Marshal table for your available uses and current benefits.",
            "Extra Attack" => "Make more than one attack when you take the Attack action. Your class levels and features determine the number.",
            "Cunning Action" => "You can Dash, Disengage, or Hide as a bonus action.",
            "Action Surge" => "Take an additional action on your turn. It normally recharges after a short or long rest.",
            "Improved Critical" => "Your qualifying attacks can score a critical hit on a wider roll range.",
            "Ability Score Improvement" => "Raise one eligible ability by 2 or two by 1, or select an eligible feat. Normal ability increases are capped at 20.",
            "Arcane Recovery" => "After a short rest, recover eligible spent spell slots up to half your Wizard level rounded up. This feature is limited to once per day under the 2014 rules.",
            "Sneak Attack" => "Once per turn, deal extra damage when you hit with a qualifying attack and meet the Rogue’s Sneak Attack conditions.",
            "Juggernaut" => "Gain heavy armor proficiency, keep your speed in heavy armor, and benefit from rage while wearing it.",
            "Rugged Defense" => "This Berserker defense favors fighting without heavy armor. The sheet applies the alternate Armor Class calculation when eligible.",
            "Brutal Defense" => "Use Strength instead of Dexterity for your Armor Class while wearing light armor.",
            "Agile Defense" => "This Adept defense lets you add Wisdom to Armor Class while unarmored and without a shield.",
            "Aquatic Delver" => "Gain a swim speed equal to your Speed, add your Wisdom modifier to breath-holding minutes, and gain 10-foot blindsight while fully submerged.",
            "Herbal Apothecary" => "Gain an expertise die when using an herbalism kit or locating herbal ingredients. When you obtain medicinal or rare herbs with the kit, gain twice as many.",
            "Cavern Skulker" => "Know the true direction of sounds despite echoes. In complete darkness, gain 15-foot blindsight while you can hear.",
            "Desert Dweller" => "You are acclimatized to extreme heat. Once per long rest, spend an hour foraging and digging for water in an arid environment to produce 1 Supply.",
            "Eldritch Survivor" => "Use Survival in place of Arcana for magical environments, food, and creatures. Add an expertise die to checks made this way.",
            "Marshland Guide" => "Ignore extra movement from swampy or muddy difficult terrain, and you cannot become naturally lost in marshlands. Ignore roughing it when resting in wet environments.",
            "Master Forager" => "Gain advantage on checks to find or harvest edible plants and gather twice the normal Supply when doing so.",
            "Mountain Climber" => "Gain a climb speed equal to your Speed, an expertise die on Athletics checks to climb, and acclimatization to high altitude. Resting on rocky or uneven terrain does not count as roughing it.",
            "Tundra Explorer" => "Acclimatize to extreme cold, ignore blizzard disadvantage on Perception, and automatically pass concentration checks imposed by blizzards. Ignore roughing it when resting without warmth in extreme cold.",
            "Agile Sprinter" => "Gain an expertise die on Athletics and Acrobatics checks to climb, run, or swing. Requires Berserker level 5.",
            "Flock Step" => "Gain an expertise die on Stealth checks to hide or blend into a group of five or more creatures.",
            "Lead the Pack" => "Gain an expertise die on Athletics or Acrobatics checks to climb, jump, run, or swim. On a group check using either skill, you can use your roll for yourself and one ally.",
            "Mark of the Wilderness" => "Gain an expertise die on Intimidation checks. You can use Strength for Intimidation or Persuasion checks.",
            "Natural Tracker" => "After observing a creature for at least one minute, add an expertise die to checks to track that creature.",
            "Path of Blustery Autumns" => "Add 10 feet to Speed when calculating travel pace, and you can ignore difficult terrain outside combat.",
            "Path of Drowning Springs" => "Gain a swim speed equal to your Speed and hold your breath for 1 + twice your Constitution modifier minutes. While swimming, you can spend a Rage use and a bonus action to swim your Speed in a straight line.",
            "Path of Lean Winters" => "Gain advantage on saves against cold weather. Go without Supply for 3 + Constitution modifier days, minimum 1, before gaining fatigue.",
            "Path of Scorching Summers" => "Gain advantage on saves against hot weather and on saves against thirst.",
            "Sharpened Senses" => "Add an expertise die to Investigation, Perception, or Survival checks to follow a creature’s trail.",
            _ => LevelOneRules.Description(name)
        };
        return text.Length == 0 ? null : new(name, text, [], advanced ? Guide : Handbook);
    }

    private static string? DescribeCategory(string label, bool advanced)
    {
        if (label.StartsWith("Secret of Nature", StringComparison.Ordinal))
            return "A Druid’s Secret of Nature provides specialized ways to navigate, travel, or find resources in the wild. The selected secret defines the terrain and checks it affects.";
        if (label.Contains("language", StringComparison.OrdinalIgnoreCase))
            return "This language comes from a character feature. Knowing it allows you to communicate with speakers and understand written material where the language has a written form.";
        if (label is "Studied Adversary" or "First humanoid group" or "Second humanoid group")
            return "Your chosen adversary is a category you know how to track and study. See Studied Adversary for its checks and benefits.";
        if (label == "Favored Enemy")
            return "Your favored enemy is a creature type or group you know how to track and recall information about.";
        if (label.StartsWith("Dragon Breath", StringComparison.Ordinal))
            return "This choice sets your breath weapon’s damage type or shape. Use your heritage rules for the save, damage, and uses.";
        if (label is "Draconic Ancestry" or "Dragon Ancestor")
            return "Your dragon association determines which damage type or elemental benefits your lineage or Sorcerer feature grants.";
        if (label == "Developed Talent")
            return "This Berserker talent helps with travel, wilderness activity, or helping companions outside battle. Each talent applies in different circumstances.";
        if (label == "Starting Art Specialty")
            return "Your art specialty is the medium your Bard uses to express magical performances. Its benefits apply when using that medium.";
        if (label.Contains("expertise", StringComparison.OrdinalIgnoreCase))
            return advanced ? "Add an expertise die to checks when this training applies." : "Double your proficiency bonus for eligible checks with this expertise.";
        return null;
    }

    internal static ChoiceInfo Maneuver(CharacterReviewData sheet, string name) =>
        Maneuver(sheet.Advanced, PlayRules.Books(sheet), name);

    internal static ChoiceInfo Maneuver(bool advanced, HashSet<string> books, string name)
    {
        var entry = ManeuverRules.Options(advanced, books).FirstOrDefault(option => option.Name == name);
        if (advanced && entry is not null)
        {
            var detail = ManeuverRules.Summaries.GetValueOrDefault(name);
            return new(name, detail.Summary ?? "See the maneuver’s entry for its timing, target, and exact effect.",
                [$"{entry.Tradition} · degree {entry.Degree} · {entry.Exertion} exertion"],
                detail.Page > 0 ? $"{Guide} · p. {detail.Page}" : Guide + " · Combat Maneuvers");
        }
        return new(name, "This technique uses a superiority die. Its maneuver entry explains when to use it and what happens on a hit or save.",
            [], Handbook + " · Combat Superiority");
    }
}
