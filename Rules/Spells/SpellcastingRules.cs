using static DndCharacterSheet.Ability;

namespace DndCharacterSheet;

internal static class SpellcastingRules
{
    internal enum SpellSelection { Prepared, Spellbook, Known }
    internal record Profile(Ability Ability, SpellSelection Selection, int Cantrips, int MaxSpellLevel,
        int SpellCount, int PreparationLevel, string SpellList, string? BonusCantrip = null,
        string[]? RestrictedSchools = null, int UnrestrictedSpells = 0, int[]? SpellSlots = null);

    private static readonly int[] BardKnown = [4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 15, 15, 16, 18, 19, 19, 20, 22, 22, 22];
    private static readonly int[] SorcererKnown = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 12, 13, 13, 14, 14, 15, 15, 15, 15];
    private static readonly int[] AdvancedSorcererKnown = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 12, 13, 13, 14, 14, 15, 15, 16, 16];
    private static readonly int[] WarlockKnown = [2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 15, 15];
    private static readonly int[] AdvancedWarlockKnown = [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 11, 12, 12, 13, 13, 14, 14, 15, 15, 16];
    private static readonly int[] RangerKnown = [0, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11];
    private static readonly int[] WildbornKnown = [0, 0, 3, 4, 4, 4, 5, 6, 6, 7, 8, 8, 9, 10, 10, 11, 11, 11, 12, 13];
    private static readonly int[] ThirdCasterKnown = [0, 0, 3, 4, 4, 4, 5, 6, 6, 7, 8, 8, 9, 10, 10, 11, 11, 11, 12, 13];

    internal static PlayedClass? PreparationClass(CharacterReviewData sheet, PlayState play) =>
        play.Classes.FirstOrDefault(entry => For(sheet.Advanced, entry.Name, entry.Archetype, entry.Level)?.Selection
            is SpellSelection.Prepared or SpellSelection.Spellbook);

    internal static int ThirdCasterLevel(bool advanced, string name, string archetype, int classLevel) =>
        !advanced && (name, archetype) is ("Fighter", "Eldritch Knight") or ("Rogue", "Arcane Trickster")
            ? classLevel / 3 : 0;

    internal static Profile? For(bool advanced, string name, string archetype, int level)
    {
        if (ThirdCasterLevel(advanced, name, archetype, level) > 0)
            return ThirdCaster(archetype, level);

        var full = FullCasterSpellLevel(level);
        var half = Math.Min(5, (level + 3) / 4);
        var step = (level >= 4 ? 1 : 0) + (level >= 10 ? 1 : 0);
        return name switch
        {
            "Cleric" => new(Wisdom, SpellSelection.Prepared, 3 + step, full, 0, level, name, advanced ? "Thaumaturgy" : null),
            "Druid" => new(Wisdom, SpellSelection.Prepared, 2 + step, full, 0, level, name),
            "Wizard" => new(Intelligence, SpellSelection.Spellbook, 3 + step, full, 6 + 2 * (level - 1), level, name,
                advanced ? "Prestidigitation" : null),
            "Bard" => new(Charisma, SpellSelection.Known, 2 + step, full, advanced ? level + 3 : BardKnown[level - 1], 0, name),
            "Sorcerer" => new(Charisma, SpellSelection.Known, 4 + step, full,
                (advanced ? AdvancedSorcererKnown : SorcererKnown)[level - 1], 0, name),
            "Warlock" => new(Charisma, SpellSelection.Known, 2 + step, Math.Min(full, 5),
                (advanced ? AdvancedWarlockKnown : WarlockKnown)[level - 1], 0, name, advanced ? "Eldritch Blast" : null),
            "Paladin" when level >= 2 => new(Charisma, SpellSelection.Prepared, 0, half, 0, level / 2, name),
            "Herald" => new(Charisma, SpellSelection.Prepared, level >= 9 ? 4 : level >= 5 ? 3 : 2, half, 0, level / 2, name),
            "Ranger" when !advanced && level >= 2 => new(Wisdom, SpellSelection.Known, 0, half, RangerKnown[level - 1], 0, name),
            "Ranger" when advanced && archetype == "Wildborn" && level >= 3 => new(Wisdom, SpellSelection.Known,
                level >= 10 ? 3 : 2, level >= 19 ? 4 : level >= 13 ? 3 : level >= 7 ? 2 : 1, WildbornKnown[level - 1], 0, "Druid"),
            "Artificer" => new(Intelligence, SpellSelection.Prepared, level >= 14 ? 4 : level >= 10 ? 3 : 2, half, 0, level / 2, name),
            _ => null
        };
    }

    private static Profile ThirdCaster(string archetype, int level)
    {
        var trickster = archetype == "Arcane Trickster";
        int[] slots = level switch
        {
            >= 19 => [4, 3, 3, 1],
            >= 16 => [4, 3, 3],
            >= 13 => [4, 3, 2],
            >= 10 => [4, 3],
            >= 7 => [4, 2],
            >= 4 => [3],
            _ => [2]
        };
        var unrestricted = 1 + (level >= 8 ? 1 : 0) + (level >= 14 ? 1 : 0) + (level >= 20 ? 1 : 0);
        return new(Intelligence, SpellSelection.Known, level >= 10 ? 3 : 2, slots.Length,
            ThirdCasterKnown[level - 1], 0, "Wizard", trickster ? "Mage Hand" : null,
            trickster ? ["Enchantment", "Illusion"] : ["Abjuration", "Evocation"], unrestricted, slots);
    }

    internal static int FullCasterSpellLevel(int level) => Math.Min(9, (level + 1) / 2);

    internal static int Modifier(int score) => (int)Math.Floor((score - 10) / 2d);

    internal static string[] AlwaysPrepared(string archetype, int classLevel, int maxSpellLevel, bool advanced = false)
    {
        if (archetype == TwilightDomainRules.Name)
            return TwilightDomainRules.Spells(classLevel, advanced).Select(spell => spell.Name).ToArray();
        if (archetype == ArcanaDomainRules.Name)
            return ArcanaDomainRules.BaseSpells(classLevel, advanced).Select(spell => spell.Name).ToArray();
        if (PhbDomainRules.IsDomain(archetype))
            return PhbDomainRules.Spells(archetype, classLevel).Select(spell => spell.Name).ToArray();
        if (SupplementalClericDomains.Includes(archetype))
            return SupplementalClericDomains.Spells(archetype, classLevel, advanced).Select(spell => spell.Name).ToArray();
        if (advanced && AdvancedClericArchetypes.Includes(archetype))
            return AdvancedClericArchetypes.Spells(archetype, classLevel).Select(spell => spell.Name).ToArray();
        string[] spells = archetype switch
        {
            "Oath of Devotion" => ["Protection from Evil and Good|Sanctuary", "Lesser Restoration|Zone of Truth", "Beacon of Hope|Dispel Magic", "Freedom of Movement|Guardian of Faith", "Commune|Flame Strike"],
            "Oath of the Ancients" => ["Ensnaring Strike|Speak with Animals", "Moonbeam|Misty Step", "Plant Growth|Protection from Energy", "Ice Storm|Stoneskin", "Commune with Nature|Tree Stride"],
            "Oath of Vengeance" => ["Bane|Hunter's Mark", "Hold Person|Misty Step", "Haste|Protection from Energy", "Banishment|Dimension Door", "Hold Monster|Scrying"],
            "Oath of the Crown" => ["Command|Compelled Duel", "Warding Bond|Zone of Truth", "Aura of Vitality|Spirit Guardians", "Banishment|Guardian of Faith", "Circle of Power|Geas"],
            "Oath of Conquest" => ["Armor of Agathys|Command", "Hold Person|Spiritual Weapon", "Bestow Curse|Fear", "Dominate Beast|Stoneskin", "Cloudkill|Dominate Person"],
            "Oath of Redemption" => ["Sanctuary|Sleep", "Calm Emotions|Hold Person", "Counterspell|Hypnotic Pattern", "Otiluke's Resilient Sphere|Stoneskin", "Hold Monster|Wall of Force"],
            "Oath of Glory" => ["Guiding Bolt|Heroism", "Enhance Ability|Magic Weapon", "Haste|Protection from Energy", "Compulsion|Freedom of Movement", "Commune|Flame Strike"],
            "Oath of the Watchers" => ["Alarm|Detect Magic", "Moonbeam|See Invisibility", "Counterspell|Nondetection", "Aura of Purity|Banishment", "Hold Monster|Scrying"],
            "Alchemist" => ["Healing Word|Ray of Sickness", "Flaming Sphere|Melf's Acid Arrow", "Gaseous Form|Mass Healing Word", "Blight|Death Ward", "Cloudkill|Raise Dead"],
            "Armorer" => ["Magic Missile|Thunderwave", "Mirror Image|Shatter", "Hypnotic Pattern|Lightning Bolt", "Fire Shield|Greater Invisibility", "Passwall|Wall of Force"],
            "Artillerist" => ["Shield|Thunderwave", "Scorching Ray|Shatter", "Fireball|Wind Wall", "Ice Storm|Wall of Fire", "Cone of Cold|Wall of Force"],
            "Battle Smith" => ["Heroism|Shield", "Branding Smite|Warding Bond", "Aura of Vitality|Conjure Barrage", "Aura of Purity|Fire Shield", "Banishing Smite|Mass Cure Wounds"],
            _ => []
        };
        return classLevel < 3 && archetype.StartsWith("Oath of") ? []
            : spells.Take(maxSpellLevel).SelectMany(list => list.Split('|')).ToArray();
    }
}
