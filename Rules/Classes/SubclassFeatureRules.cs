namespace DndCharacterSheet;

internal static class SubclassFeatureRules
{
    internal const string Bladesong = "Bladesong";
    internal const string ChannelDivinity = "Channel Divinity";
    internal const string VigilantBlessing = "Vigilant Blessing";

    internal sealed record Feature(string Name, int Level, string Description, string[] Benefits,
        string? Timing = null, int Rounds = 0, string? Resource = null, bool Self = true)
    {
        internal ChoiceInfo Info(string source) => new(Name, Description, Benefits, source);
    }

    internal sealed record Grant(Feature Feature, int ClassLevel, string Source, bool SwordCoast)
    {
        internal bool IsClassFeature { get; init; }
        internal int Limit(CharacterReviewData sheet) => Feature.Resource switch
        {
            ChannelDivinity => ClericRules.ChannelUses(ClassLevel),
            Bladesong when SwordCoast => 2,
            Bladesong or TwilightDomainRules.Flight or SupplementalClericDomains.Bond or AdvancedClericArchetypes.Better => CharacterStats.Proficiency(sheet),
            "Warding Flare" or "Wrath of the Storm" or PhbDomainRules.WarPriest or SupplementalClericDomains.Eyes or SupplementalClericDomains.Sentinel =>
                Math.Max(1, CharacterStats.Modifier(sheet, Ability.Wisdom)),
            AdvancedClericArchetypes.Flash or AdvancedClericArchetypes.Fury => Math.Max(0, CharacterStats.Modifier(sheet, Ability.Wisdom)),
            _ => 1
        };

        internal ChoiceInfo Info => Feature.Info(SwordCoast ? "Sword Coast Adventurer's Guide · Bladesinging" : Source);

        internal string Summary => Feature.Name == TwilightDomainRules.Sanctuary
            ? $"30-foot aura. At the end of a creature's turn inside it, grant 1d6 + {ClassLevel} temporary HP or end one effect charming or frightening that creature."
            : string.Join(" ", Feature.Benefits);
    }

    private static readonly Feature[] Twilight =
    [
        new("Twilight Domain Spells", 1, "Domain spells are always prepared, count as Cleric spells, and don’t count against your preparation limit.",
            []),
        new("Bonus Proficiencies", 1, "Training in the Twilight Domain grants martial weapons and heavy armor.",
            [TwilightDomainRules.Weapons, TwilightDomainRules.Armor]),
        new("Eyes of Night", 1, "As an action, share your darkvision with visible, willing creatures within 10 feet. Choose up to your Wisdom modifier in creatures (minimum one). After the free use, spend a spell slot of any level to share it again before a long rest.",
            ["300-foot darkvision", "Shared darkvision lasts 1 hour"], "Action", 600, "Eyes of Night", Self: false),
        new(VigilantBlessing, 1, "Touch a creature, including yourself, to give it advantage on its next initiative roll. The blessing ends when that creature rolls initiative or you use the feature again.",
            ["Advantage on the next initiative roll"], "Action"),
        new(TwilightDomainRules.Sanctuary, 2, "Present your holy symbol to create a sphere of dim light centered on you. It moves with you and ends if you become incapacitated or die. Choose whether to grant temporary HP or end one charm or fear effect for each creature that ends its turn in the sphere.",
            ["30-foot radius", "1 minute", "1d6 + Cleric level temporary HP or an end to one charm or fear effect"], "Action", 10, ChannelDivinity),
        new(TwilightDomainRules.Flight, 6, "While in dim light or darkness, you can take flight as a bonus action. You can do so a number of times equal to your proficiency bonus per long rest.",
            ["Flying speed equal to walking speed for 1 minute"], "Bonus action", 10, TwilightDomainRules.Flight),
        new("Divine Strike", 8, "Once on each of your turns, add radiant damage when you hit with a weapon. The damage increases at Cleric level 14.",
            ["1d8 radiant damage, increasing to 2d8 at Cleric level 14"]),
        new("Twilight Shroud", 17, "You and your allies have half cover while inside your Twilight Sanctuary.", ["Half cover within Twilight Sanctuary"])
    ];

    private static readonly Feature[] Bladesinging =
    [
        new("Training in War and Song", 2, "Gain proficiency with light armor, one type of one-handed melee weapon of your choice, and Performance.",
            ["Light armor", "One type of one-handed melee weapon", "Performance"]),
        new(Bladesong, 2, "Start as a bonus action. It ends early if you are incapacitated, don medium or heavy armor or a shield, or attack using two hands. You can also end it voluntarily. Intelligence bonuses have a minimum of +1.",
            ["Intelligence bonus to AC and saves to maintain concentration", "+10 feet walking speed", "Advantage on Acrobatics checks"],
            "Bonus action", 10, Bladesong),
        new("Extra Attack", 6, "Attack twice when taking the Attack action. You may replace one of those attacks with a cantrip.", ["Two attacks with the Attack action"]),
        new("Song of Defense", 10, "When you take damage while Bladesong is active, you can use your reaction and expend a spell slot to reduce that damage.",
            ["Damage reduction equal to five times the slot level"]),
        new("Song of Victory", 14, "During Bladesong, add your Intelligence modifier (minimum +1) to the damage of melee weapon attacks.", ["Bonus melee weapon damage during Bladesong"])
    ];

    internal static IEnumerable<Grant> For(CharacterReviewData sheet, PlayState? play)
    {
        var books = PlayRules.Books(sheet);
        var swordCoast = ElfBladesingerRules.SwordCoastOnly(books);
        foreach (var entry in play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
        {
            if (entry is { Name: "Cleric", Archetype: TwilightDomainRules.Name })
                foreach (var feature in Twilight.Where(feature => feature.Level <= entry.Level))
                {
                    var detail = feature.Name switch
                    {
                        "Twilight Domain Spells" => feature with
                        {
                            Benefits = TwilightDomainRules.Spells(20, sheet.Advanced).GroupBy(spell => spell.Level)
                                .Select(group => $"Cleric {group.Key * 2 - 1} · {string.Join(", ", group.Select(spell => spell.Name))}").ToArray()
                        },
                        "Divine Strike" => feature with { Benefits = [$"Current bonus damage: {TwilightDomainRules.DivineStrikeDice(entry.Level)}d8 radiant"] },
                        _ => feature
                    };
                    yield return new(detail, entry.Level, TwilightDomainRules.Source, false);
                }
            if (entry is { Name: "Cleric", Archetype: ArcanaDomainRules.Name })
                foreach (var grant in ArcanaDomainRules.Features(sheet, entry.Level))
                    yield return grant;
            if (entry.Name == "Cleric" && SupplementalClericDomains.Includes(entry.Archetype))
                foreach (var grant in SupplementalClericDomains.Features(sheet, entry.Archetype, entry.Level))
                    yield return grant;
            if (sheet.Advanced && entry.Name == "Cleric" && AdvancedClericArchetypes.Includes(entry.Archetype))
                foreach (var grant in AdvancedClericArchetypes.Features(sheet, entry.Archetype, entry.Level))
                    yield return grant;
            if (!sheet.Advanced && entry.Name == "Cleric")
                foreach (var grant in PhbDomainRules.Features(entry.Archetype, entry.Level))
                    yield return grant.Feature.Name == "Potent Spellcasting"
                        ? grant with { Feature = grant.Feature with
                            { Benefits = [$"Current Cleric cantrip damage modifier: {CharacterStats.Signed(CharacterStats.Modifier(sheet, Ability.Wisdom))}"] } }
                        : grant;
            foreach (var grant in SubclassProgression.For(sheet.Advanced, entry))
                yield return grant;
            foreach (var grant in ArtificerSorcererRules.Features(sheet.Advanced, entry))
                yield return grant;
            if (entry is { Name: "Wizard", Archetype: "Bladesinging" })
                foreach (var feature in Bladesinging.Where(feature => feature.Level <= entry.Level))
                {
                    var version = swordCoast && feature.Name == "Extra Attack"
                        ? feature with { Description = "Attack twice when you take the Attack action on your turn." }
                        : feature;
                    yield return new(version, entry.Level, "Tasha's Cauldron of Everything · Bladesinging", swordCoast);
                }
        }
    }

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        sheet = TwilightDomainRules.ApplyGrants(sheet, play);
        sheet = PhbDomainRules.ApplyGrants(sheet, play);
        sheet = ArcanaDomainRules.ApplyGrants(sheet, play);
        sheet = SupplementalClericDomains.ApplyGrants(sheet, play);
        sheet = AdvancedClericArchetypes.ApplyGrants(sheet, play);
        sheet = ArtificerSorcererRules.ApplyGrants(sheet, play);
        return FeatSpellRules.ApplyGrants(SubclassSpellRules.ApplyGrants(ElfBladesingerRules.ApplyGrants(sheet, play), play));
    }

    internal static bool AllowsBladesong(SavedCharacter character) =>
        GearRules.Shield(character).Length == 0 &&
        !CharacterStats.OwnedArmor(character.Sheet).Any(armor => armor.Name == character.WornArmor && armor.Category is "Medium" or "Heavy");

    internal static int BladesongBonus(CharacterReviewData sheet, PlayState? play) =>
        PlayRules.HasSelfEffect(play, Bladesong) ? Math.Max(1, CharacterStats.Modifier(sheet, Ability.Intelligence)) : 0;
}
