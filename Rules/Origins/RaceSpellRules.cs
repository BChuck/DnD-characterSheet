namespace DndCharacterSheet;

internal static class RaceSpellRules
{
    internal const string RavenQueen = "Blessing of the Raven Queen";
    internal const string ShadarKai = "Elf (Shadar-kai)";
    internal const string Warforged = "Warforged";

    internal static IEnumerable<ChoiceInfo> Traits(CharacterReviewData sheet)
    {
        if (sheet.Origin == ShadarKai)
        {
            const string source = "Mordenkainen’s Tome of Foes · Shadar-kai traits";
            yield return new("Necrotic Resistance", "You resist necrotic damage.", [], source);
            yield return new(RavenQueen, "Teleport up to 30 feet to an empty space you can see as a bonus action, once per long rest. From character level 3, resist all damage until the start of your next turn.", [], source);
            yield return new("Fey Ancestry and Trance", "Advantage on saves against charm. Magic cannot put you to sleep. You can rest by meditating for four hours.", ["60-foot darkvision", "Perception proficiency"], source);
        }
        if (sheet.Origin == Warforged)
        {
            const string source = "Eberron: Rising from the Last War · Warforged traits";
            yield return new("Constructed Resilience", "Resist poison damage, have advantage on saves against being poisoned, and are immune to disease. You don’t need to eat, drink, or breathe, and magic cannot put you to sleep.", [], source);
            yield return new("Integrated Protection", "Gain +1 AC. Incorporating or removing armor other than a shield takes one hour. You must be proficient with it and it cannot be removed against your will while you live.", [], source);
            yield return new("Specialized Design and Sentry’s Rest", "Choose one skill, one tool, and one extra language. During a long rest, spend at least six hours inactive while remaining conscious.", [], source);
        }
    }

    internal const string Duergar = "Dwarf (Duergar)";
    internal const string EnlargeEffect = "Enlarge (Duergar Magic)";
    internal const string InvisibilityEffect = "Invisibility (Duergar Magic)";
    private const string Source = "Duergar Magic · Sword Coast Adventurer’s Guide p. 104 / Mordenkainen’s Tome of Foes p. 81";
    internal sealed record Grant(string Name, int UnlockLevel, int SpellLevel, string Label, string EffectName, int Rounds, string Summary)
    {
        internal string Resource => $"Duergar Magic: {Label}";
        internal ActiveEffect Effect => new(EffectName, Rounds, Concentration: true, AffectsSelf: true, Summary: Summary);
    }

    private static readonly Grant[] DuergarMagic =
    [
        new("Enlarge/Reduce", 3, 2, "Enlarge (self)", EnlargeEffect, 10,
            "Increase by one size category if space allows. Advantage on Strength checks and saves, and +1d4 damage with enlarged weapons."),
        new("Invisibility", 5, 2, "Invisibility (self)", InvisibilityEffect, 600,
            "You and your carried gear become invisible. Ends early if you attack, cast a spell, or lose concentration.")
    ];

    internal static Grant[] For(string origin, int level) =>
        origin == Duergar ? DuergarMagic.Where(spell => level >= spell.UnlockLevel).ToArray() : [];

    internal static ChoiceInfo Describe(Grant grant) => new(grant.Label, grant.Summary,
        ["Casting time: 1 action", "Target: self", "Components: verbal and somatic", "Casting ability: Intelligence",
         $"Duration: concentration, up to {(grant.Rounds == 10 ? "1 minute" : "1 hour")}",
         $"Unlocked at character level {grant.UnlockLevel}", "Once per long rest, with no spell slot or material components",
         "Cannot cast in direct sunlight. Sunlight does not end an active casting."], Source);
}
