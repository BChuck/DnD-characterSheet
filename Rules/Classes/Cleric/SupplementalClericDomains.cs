namespace DndCharacterSheet;

internal static class SupplementalClericDomains
{
    internal const string Forge = "Forge Domain", Grave = "Grave Domain", Order = "Order Domain", Peace = "Peace Domain";
    internal const string ForgeBlessing = "Blessing of the Forge", Bond = "Emboldening Bond", Embodiment = "Embodiment of the Law";
    internal const string Keeper = "Keeper of Souls", Sentinel = "Sentinel at Death's Door", Eyes = "Eyes of the Grave";
    internal const string Xanathar = "Xanathar’s Guide to Everything · pp. 18–20";
    internal const string Tasha = "Tasha’s Cauldron of Everything · pp. 31–33";
    private const string Channel = SubclassFeatureRules.ChannelDivinity;
    private const string Trigger = PhbDomainRules.Trigger;

    private sealed record Domain(string Source, string[] Pairs, SubclassFeatureRules.Feature[] Features);
    private static readonly Dictionary<string, Domain> Domains = new()
    {
        [Forge] = new(Xanathar, ["Identify|Searing Smite", "Heat Metal|Magic Weapon", "Elemental Weapon|Protection from Energy", "Fabricate|Wall of Fire", "Animate Objects|Creation"],
        [
            new("Bonus Proficiencies", 1, "Gain heavy armor and smith’s tools proficiency.", []),
            new(ForgeBlessing, 1, "At the end of a long rest, touch one nonmagical suit of armor or simple or martial weapon. It becomes magical, granting +1 AC for armor or +1 to attack and damage rolls for a weapon until your next long rest ends or you die. Once per long rest.", []),
            new("Artisan's Blessing", 2, "Spend one hour and metal worth the full cost to create a nonmagical item containing metal worth at most 100 gp. You can copy an item such as a key if you have the original. The item appears on a surface within 5 feet.", [], Trigger, Resource: Channel),
            new("Soul of the Forge", 6, "Gain fire resistance and +1 AC while wearing heavy armor.", []),
            Strike("fire"),
            new("Saint of Forge and Fire", 17, "Gain fire immunity. While wearing heavy armor, gain resistance to bludgeoning, piercing, and slashing damage from nonmagical attacks.", [])
        ]),
        [Grave] = new(Xanathar, ["Bane|False Life", "Gentle Repose|Ray of Enfeeblement", "Revivify|Vampiric Touch", "Blight|Death Ward", "Antilife Shell|Raise Dead"],
        [
            new("Circle of Mortality", 1, "Use the maximum value of each healing spell die for a recipient at 0 HP. Gain Spare the Dying without using a Cleric cantrip choice. You can cast it as a bonus action and its range is 30 feet.", []),
            new(Eyes, 1, "Until the end of your next turn, sense the location of undead within 60 feet unless blocked by total cover or protected against divination. Wisdom modifier uses per long rest, minimum one.", [], "Action", 2, Eyes),
            new("Path to the Grave", 2, "Curse one visible creature within 30 feet until the end of your next turn. The next attack that hits it from you or an ally deals all its damage against vulnerability, then the curse ends.", [], "Action", 2, Channel, false),
            new(Sentinel, 6, "When you or a visible creature within 30 feet suffers a critical hit, use your reaction to turn it into a normal hit and cancel critical-hit riders. Wisdom modifier uses per long rest, minimum one.", [], "Reaction", Resource: Sentinel),
            Potent(),
            new(Keeper, 17, "When a visible enemy dies within 60 feet, heal yourself or one creature within 60 feet by the enemy’s number of Hit Dice. You must be able to act, and you can use this again at the start of your next turn.", [], Trigger, Resource: Keeper)
        ]),
        [Order] = new(Tasha, ["Command|Heroism", "Hold Person|Zone of Truth", "Mass Healing Word|Slow", "Compulsion|Locate Creature", "Commune|Dominate Person"],
        [
            new("Bonus Proficiencies", 1, "Gain heavy armor and choose Intimidation or Persuasion proficiency.", []),
            new("Voice of Authority", 1, "After you cast a spell using a slot of 1st level or higher that targets an ally, choose one targeted ally. They may immediately use their reaction to make a weapon attack against a creature you choose that you can see.", []),
            new("Order's Demand", 2, "Chosen creatures within 30 feet that see or hear you make a Wisdom save. On failure, they are charmed until the end of your next turn or until damaged. You may have them drop what they hold.", [], "Action", 2, Channel, false),
            new(Embodiment, 6, "Cast an enchantment spell that normally takes one action as a bonus action when using a spell slot. Wisdom modifier uses per long rest, minimum one.", []),
            Strike("psychic"),
            new("Order's Wrath", 17, "When your Divine Strike hits on your turn, you can curse its target until the start of your next turn. The next attack by an ally that hits it deals another 2d8 psychic damage and ends the curse.", [])
        ]),
        [Peace] = new(Tasha, ["Heroism|Sanctuary", "Aid|Warding Bond", "Beacon of Hope|Sending", "Aura of Purity|Otiluke's Resilient Sphere", "Greater Restoration|Rary's Telepathic Bond"],
        [
            new("Implement of Peace", 1, "Choose Insight, Performance, or Persuasion proficiency.", []),
            new(Bond, 1, "Bond a number of willing creatures within 30 feet equal to your proficiency bonus, optionally including yourself. For 10 minutes, each can add 1d4 to an attack, check, or save once per turn while near another bonded creature. A new bond replaces the old one. Proficiency bonus uses per long rest.", [], "Action", 100, Bond),
            new("Balm of Peace", 2, "Move up to your speed without provoking opportunity attacks. Each other creature you pass within 5 feet can regain 2d6 + Wisdom modifier HP, minimum 1, once per use.", [], "Action", Resource: Channel, Self: false),
            new("Protective Bond", 6, "When a bonded creature is about to take damage, another bonded creature within range may use its reaction to teleport to a free space within 5 feet and take all the damage instead.", [], "Reaction", Self: false),
            Potent(),
            new("Expansive Bond", 17, "Bonded creatures can benefit from Emboldening Bond and Protective Bond up to 60 feet apart. A creature that intercepts damage with Protective Bond has resistance to that damage.", [])
        ])
    };

    private static SubclassFeatureRules.Feature Potent() => new("Potent Spellcasting", 8, "Add your Wisdom modifier to damage dealt by Cleric cantrips.", []);
    private static SubclassFeatureRules.Feature Strike(string type) => new("Divine Strike", 8, $"Once on your turn, add 1d8 {type} damage to a weapon hit. This increases to 2d8 at Cleric level 14.", []);

    internal static bool Includes(string domain) => Domains.ContainsKey(domain);
    internal static (string Name, int Level) DomainOf(CharacterReviewData sheet, PlayState? play) =>
        (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
            .FirstOrDefault(entry => entry.Name == "Cleric" && Includes(entry.Archetype)) is { } owner
                ? (owner.Archetype, owner.Level) : ("", 0);

    internal static ReviewSpell[] Spells(string domain, int level, bool advanced) => Domains.TryGetValue(domain, out var data)
        ? data.Pairs.Take((level + 1) / 2).SelectMany((pair, index) => pair.Split('|')
            .Select(spell => new ReviewSpell(SpellName(spell, advanced), index + 1))).ToArray() : [];
    private static string SpellName(string name, bool advanced) => name switch
    {
        "Otiluke's Resilient Sphere" or "Resilient Sphere" => advanced ? "Resilient Sphere" : "Otiluke's Resilient Sphere",
        "Rary's Telepathic Bond" or "Telepathic Bond" => advanced ? "Telepathic Bond" : "Rary's Telepathic Bond",
        _ => name
    };
    internal static string[] Skills(string domain) => domain switch
    {
        Order => ["Intimidation", "Persuasion"],
        Peace => ["Insight", "Performance", "Persuasion"],
        _ => []
    };
    internal static string[] StrikeTypes(string domain) => domain switch { Forge => ["Fire"], Order => ["Psychic"], _ => [] };

    internal static IEnumerable<SubclassFeatureRules.Grant> Features(CharacterReviewData sheet, string name, int level)
    {
        if (!Domains.TryGetValue(name, out var domain)) yield break;
        yield return new(new($"{name} Spells", 1, "These spells count as Cleric spells and stay prepared without using your preparation allowance.",
            Spells(name, 20, sheet.Advanced).GroupBy(spell => spell.Level)
                .Select(tier => $"Cleric {2 * tier.Key - 1} · {string.Join(", ", tier.Select(spell => spell.Name))}").ToArray()), level, domain.Source, false);
        foreach (var feature in domain.Features.Where(feature => feature.Level <= level))
        {
            var details = feature.Name switch
            {
                Bond => feature with { Benefits = [$"{CharacterStats.Proficiency(sheet)} creatures per use. Range between bonded creatures: {(level >= 17 ? 60 : 30)} ft."] },
                "Potent Spellcasting" => feature with { Benefits = [$"Current Cleric cantrip damage modifier: {CharacterStats.Signed(CharacterStats.Modifier(sheet, Ability.Wisdom))}"] },
                _ => feature
            };
            yield return new(details, level, domain.Source, false);
        }
    }

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var (domain, level) = DomainOf(sheet, play);
        if (level == 0) return sheet;
        var spells = sheet.Magic.AlwaysPrepared.Select(name => SpellName(name, sheet.Advanced))
            .Concat(Spells(domain, level, sheet.Advanced).Select(spell => spell.Name)).Distinct().ToArray();
        return sheet with
        {
            Armor = domain is Forge or Order ? sheet.Armor.Append("Heavy armor").Distinct().ToArray() : sheet.Armor,
            Tools = domain == Forge ? sheet.Tools.Append("Smith’s tools").Distinct().ToArray() : sheet.Tools,
            Magic = sheet.Magic with
            {
                AlwaysPrepared = spells,
                Prepared = sheet.Magic.Prepared.Where(spell => !spells.Contains(SpellName(spell.Name, sheet.Advanced))).ToArray(),
                Cantrips = domain == Grave ? sheet.Magic.Cantrips.Append(new("Spare the Dying", 0)).DistinctBy(spell => spell.Name).ToArray() : sheet.Magic.Cantrips
            }
        };
    }

    internal static bool HeavyArmor(SavedCharacter character) => CharacterStats.OwnedArmor(character.Sheet)
        .Any(armor => armor.Name == character.WornArmor && armor.Category == "Heavy");

    internal static int ArmorBonus(CharacterReviewData sheet, PlayState? play, CharacterStats.Armor? armor) =>
        DomainOf(sheet, play) is (Forge, var level) && level > 0 && armor is not null
            ? (level >= 6 && armor.Category == "Heavy" ? 1 : 0) + (play?.ForgeBlessedItem == armor.Name ? 1 : 0) : 0;

    internal static bool IsEnchantment(string name) => Enchantments.Contains(name);
    private static readonly HashSet<string> Enchantments = new(
        ("Animal Friendship|Animal Messenger|Antipathy/Sympathy|Bane|Bless|Calm Emotions|Charm Monster|Charm Person|" +
        "Command|Compelled Duel|Compulsion|Confusion|Crown of Madness|Dissonant Whispers|Dominate Beast|Dominate Monster|" +
        "Dominate Person|Enemies Abound|Enthrall|Feeblemind|Geas|Heroism|Hideous Laughter|Hold Monster|Hold Person|" +
        "Mass Suggestion|Modify Memory|Otto's Irresistible Dance|Irresistible Dance|" +
        "Power Word Kill|Power Word Pain|Power Word Stun|Psychic Scream|Sleep|Suggestion|Synaptic Static|Tasha's Hideous Laughter|" +
        "Tasha's Mind Whip|Zone of Truth").Split('|'), StringComparer.OrdinalIgnoreCase);
}
