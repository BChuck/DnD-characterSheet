namespace DndCharacterSheet;

internal static class ElfBladesingerRules
{
    internal const string Bladesinging = "Bladesinging", FeyStep = "Fey Step";
    internal static readonly string[] Seasons = ["Autumn", "Winter", "Spring", "Summer"];
    internal static readonly string[] TrainingWeapons =
        ["Battleaxe", "Club", "Dagger", "Flail", "Handaxe", "Javelin", "Light hammer", "Longsword", "Mace", "Morningstar", "Quarterstaff", "Rapier", "Scimitar", "Shortsword", "Sickle", "Spear", "Trident", "War pick", "Warhammer", "Whip"];

    internal static PlayedClass? Wizard(CharacterReviewData sheet, PlayState? play) =>
        (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)]).FirstOrDefault(entry => entry.Name == "Wizard");
    internal static int BladesingerLevel(CharacterReviewData sheet, PlayState? play) =>
        Wizard(sheet, play) is { Archetype: Bladesinging } wizard ? wizard.Level : 0;
    internal static bool SwordCoastOnly(HashSet<string> books) => books.Contains("sword-coast") && !books.Contains("tashas");
    internal static bool EligibleForSwordCoast(string origin) =>
        origin == "Elf" || origin.StartsWith("Elf (", StringComparison.Ordinal) || origin == "Half-Elf" || origin.StartsWith("Half-Elf (", StringComparison.Ordinal);

    internal static ChoiceInfo[] ElfTraits(CharacterReviewData sheet)
    {
        var origin = sheet.Origin;
        if (sheet.Advanced && origin == "Elf")
            return
            [
                new("A5E Elf Heritage", "You have 60-foot darkvision. Add an expertise die to saves against being charmed. Magic cannot put you to sleep. During an eight-hour long rest, spend four hours in trance and the rest in light activity.",
                    ["30-foot Speed"], "Level Up: Adventurer’s Guide · pp. 32–33"),
                HeritageGiftInfo.Describe(CharacterStats.Feature(sheet, "Heritage Gift") ?? "")
            ];
        if (origin != "Elf" && !origin.StartsWith("Elf (", StringComparison.Ordinal)) return [];
        var core = new ChoiceInfo("Fey Ancestry and Trance", "Advantage on saves against charm. Magic cannot put you to sleep. Trance replaces sleep.", ["Perception proficiency for 2014 elf subraces"], "2014 Player’s Handbook · Elf");
        return origin switch
        {
            "Elf (High)" => [core, new("High Elf Cantrip", "Learn one Wizard cantrip using Intelligence.", ["One extra language", "Elf Weapon Training"], "2014 Player’s Handbook · High Elf")],
            "Elf (Wood)" => [core, new("Fleet of Foot and Mask of the Wild", "Your base walking speed is 35 feet. You can try to hide while lightly obscured by natural phenomena.", ["Elf Weapon Training"], "2014 Player’s Handbook · Wood Elf")],
            "Elf (Drow)" => [core, new("Drow Magic and Sunlight Sensitivity", "Dancing Lights at level 1, Faerie Fire at 3, and Darkness at 5, using Charisma. Direct sunlight imposes disadvantage on attacks and sight-based Perception in the trait’s conditions.", ["120-foot darkvision"], "2014 Player’s Handbook · Drow")],
            "Elf (Eladrin)" => [core, new(FeyStep, "Teleport 30 feet to a visible unoccupied space as a bonus action. Recharge on a short or long rest. At character level 3 your season adds an effect.", [], "Mordenkainen’s Tome of Foes · Eladrin")],
            "Elf (Sea)" => [core, new("Child of the Sea and Friend of the Sea", "You have a 30-foot swim speed, breathe air and water, and can communicate simple ideas to beasts with a swimming speed.", ["Speak Aquan", "Sea Elf Training"], "Mordenkainen’s Tome of Foes · Sea Elf")],
            RaceSpellRules.ShadarKai => [],
            _ => [core]
        };
    }

    internal static ReviewSpell[] DrowSpells(string origin, int level) => origin != "Elf (Drow)" ? [] :
        new[] { new ReviewSpell("Dancing Lights", 0), new("Faerie Fire", 1), new("Darkness", 2) }
            .Take(level >= 5 ? 3 : level >= 3 ? 2 : 1).ToArray();

    internal static string SeasonEffect(string? season) => season switch
    {
        "Autumn" => "Up to two creatures you see within 10 feet make Wisdom saves against being charmed for 1 minute or until damaged.",
        "Winter" => "One creature you see within 5 feet before teleporting makes a Wisdom save or is frightened until the end of your next turn.",
        "Spring" => "You may teleport a willing creature you touch instead.",
        "Summer" => "Chosen creatures you see within 5 feet take fire damage equal to your Charisma modifier (minimum 1).",
        _ => "Choose a season to see its extra effect."
    };

    internal static string[] WizardChoices(bool advanced, int level)
    {
        if (advanced)
            return level >= 17 ? ["Signature Spell (1st)", "Signature Spell (2nd)", "Signature Spell (3rd)"] :
                level >= 11 ? ["Signature Spell (1st)", "Signature Spell (2nd)"] : level >= 5 ? ["Signature Spell (1st)"] : [];
        return level >= 20 ? ["Spell Mastery (1st)", "Spell Mastery (2nd)", "Signature Spell 1", "Signature Spell 2"] :
            level >= 18 ? ["Spell Mastery (1st)", "Spell Mastery (2nd)"] : [];
    }

    internal static int SpellRank(string choice) => choice.EndsWith("(1st)", StringComparison.Ordinal) ? 1 :
        choice.EndsWith("(2nd)", StringComparison.Ordinal) ? 2 : 3;

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        if (sheet.Advanced && sheet.Origin == "Elf")
        {
            var proficiency = CharacterStats.Feature(sheet, "Heritage Gift") switch
            {
                "Mystic Rapport" => "Arcana",
                "Preternatural Awareness" => "Perception",
                _ => null
            };
            if (proficiency is not null && !sheet.Skills.Contains(proficiency))
                sheet = sheet with { Skills = sheet.Skills.Append(proficiency).ToArray() };
        }
        var wizard = Wizard(sheet, play);
        if (wizard is null) return sheet;
        var bladesinger = wizard is { Archetype: Bladesinging, Level: >= 2 };
        var weapon = CharacterStats.Feature(sheet, "Bladesinger weapon proficiency");
        var signature = WizardChoices(sheet.Advanced, wizard.Level).Where(choice => choice.StartsWith("Signature Spell", StringComparison.Ordinal))
            .Select(choice => CharacterStats.Feature(sheet, choice)).OfType<string>();
        var always = sheet.Magic.AlwaysPrepared.Concat(signature).Distinct().ToArray();
        var book = CharacterStats.Feature(sheet, "Spell Study") == "Detective Spell Study"
            ? sheet.Magic.Spellbook.Concat([new("Detect Magic", 1), new("Detect Thoughts", 2)]).DistinctBy(spell => spell.Name).ToArray()
            : sheet.Magic.Spellbook;
        return sheet with
        {
            Armor = bladesinger ? sheet.Armor.Append("Light armor").Distinct().ToArray() : sheet.Armor,
            Skills = bladesinger ? sheet.Skills.Append("Performance").Distinct().ToArray() : sheet.Skills,
            Weapons = bladesinger && weapon is not null ? sheet.Weapons.Append(weapon).Distinct().ToArray() : sheet.Weapons,
            Magic = sheet.Magic with { Spellbook = book, AlwaysPrepared = always, Prepared = sheet.Magic.Prepared.Where(spell => !always.Contains(spell.Name)).ToArray() }
        };
    }
}

