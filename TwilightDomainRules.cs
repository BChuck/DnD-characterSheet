namespace DndCharacterSheet;

internal static class TwilightDomainRules
{
    internal const string Name = "Twilight Domain";
    internal const string Sanctuary = "Twilight Sanctuary";
    internal const string Flight = "Steps of Night";
    internal const string Source = "Tasha’s Cauldron of Everything · pp. 34–35";
    internal const string Armor = "Heavy armor";
    internal const string Weapons = "Martial weapons";
    private const string LegacyHut = "Leomund's Tiny Hut";
    private const string AdvancedHut = "Tiny Hut";

    private static readonly (int ClericLevel, string First, string Second)[] DomainSpells =
    [
        (1, "Faerie Fire", "Sleep"),
        (3, "Moonbeam", "See Invisibility"),
        (5, "Aura of Vitality", LegacyHut),
        (7, "Aura of Life", "Greater Invisibility"),
        (9, "Circle of Power", "Mislead")
    ];

    internal static int Level(CharacterReviewData sheet, PlayState? play) => play is null
        ? ClassLevel(sheet.ClassName, sheet.Archetype, sheet.ClassLevel)
        : play.Classes.Where(entry => entry.Name == "Cleric" && entry.Archetype == Name)
            .Select(entry => entry.Level).FirstOrDefault();

    private static int ClassLevel(string className, string archetype, int level) =>
        className == "Cleric" && archetype == Name ? level : 0;

    internal static ReviewSpell[] Spells(int clericLevel, bool advanced) => DomainSpells
        .Where(tier => tier.ClericLevel <= clericLevel)
        .SelectMany(tier => new ReviewSpell[]
        {
            new(tier.First, (tier.ClericLevel + 1) / 2),
            new(advanced && tier.Second == LegacyHut ? AdvancedHut : tier.Second, (tier.ClericLevel + 1) / 2)
        }).ToArray();

    internal static string SpellName(string name, bool advanced) =>
        name is LegacyHut or AdvancedHut ? (advanced ? AdvancedHut : LegacyHut) : name;

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var level = Level(sheet, play);
        if (level == 0) return sheet;
        var domainNames = Spells(level, sheet.Advanced).Select(spell => spell.Name).ToArray();
        var alwaysPrepared = sheet.Magic.AlwaysPrepared.Select(name => SpellName(name, sheet.Advanced))
            .Concat(domainNames).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return sheet with
        {
            Armor = sheet.Armor.Append(Armor).Distinct().ToArray(),
            Weapons = sheet.Weapons.Append(Weapons).Distinct().ToArray(),
            Magic = sheet.Magic with
            {
                AlwaysPrepared = alwaysPrepared,
                Prepared = sheet.Magic.Prepared.Where(spell => !domainNames.Contains(SpellName(spell.Name, sheet.Advanced),
                    StringComparer.OrdinalIgnoreCase)).ToArray()
            }
        };
    }

    internal static int DivineStrikeDice(int level) => level >= 14 ? 2 : level >= 8 ? 1 : 0;
    internal static bool HasShroud(CharacterReviewData sheet, PlayState? play) =>
        Level(sheet, play) >= 17 && PlayRules.HasSelfEffect(play, Sanctuary);
}
