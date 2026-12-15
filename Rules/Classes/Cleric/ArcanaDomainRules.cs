namespace DndCharacterSheet;

internal static class ArcanaDomainRules
{
    internal const string Name = "Arcana Domain";
    internal const string Source = "Sword Coast Adventurer’s Guide · pp. 125–126";
    internal const string Abjuration = "Arcane Abjuration";

    private static readonly string[][] DomainSpells =
    [
        ["Detect Magic", "Magic Missile"],
        ["Magic Weapon", "Nystul's Magic Aura"],
        ["Dispel Magic", "Magic Circle"],
        ["Arcane Eye", "Leomund's Secret Chest"],
        ["Planar Binding", "Teleportation Circle"]
    ];

    private static readonly SubclassFeatureRules.Feature[] FeaturesByLevel =
    [
        new("Arcane Initiate", 1, "Gain Arcana proficiency and choose two Wizard cantrips. They count as Cleric cantrips and use Wisdom.", []),
        new(Abjuration, 2, "One celestial, elemental, fey, or fiend within 30 feet that can see or hear you makes a Wisdom save. On failure it flees and cannot take reactions for 1 minute or until damaged. It cannot willingly end its move within 30 feet of you. It can Dash, free itself, or Dodge if it has nowhere to move.", [], "Action", 10, SubclassFeatureRules.ChannelDivinity, false),
        new("Arcane Banishment", 5, "If a creature fails its save against Arcane Abjuration, is away from its home plane, and is at or below the CR threshold, banish it for 1 minute without concentration.", []),
        new("Spell Breaker", 6, "When a spell of 1st level or higher restores HP to an ally, you can end one spell affecting them. Its level must be no higher than the healing spell slot you used.", []),
        new("Potent Spellcasting", 8, "Add your Wisdom modifier to damage dealt by your Cleric cantrips, including the cantrips from Arcane Initiate.", []),
        new("Arcane Mastery", 17, "Choose one Wizard spell at each of levels 6, 7, 8, and 9. They become always-prepared Cleric spells and do not count toward your normal preparation limit.", [])
    ];

    internal static int Level(CharacterReviewData sheet, PlayState? play) =>
        (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
        .FirstOrDefault(entry => entry.Name == "Cleric" && entry.Archetype == Name)?.Level ?? 0;

    internal static ReviewSpell[] BaseSpells(int level, bool advanced) => DomainSpells.Take((level + 1) / 2)
        .SelectMany((tier, index) => tier.Select(name => new ReviewSpell(SpellName(name, advanced), index + 1))).ToArray();

    private static string SpellName(string name, bool advanced) => name switch
    {
        "Nystul's Magic Aura" or "Arcanist's Magic Aura" => advanced ? "Arcanist's Magic Aura" : "Nystul's Magic Aura",
        "Leomund's Secret Chest" or "Secret Chest" => advanced ? "Secret Chest" : "Leomund's Secret Chest",
        _ => name
    };

    internal static string Threshold(int level) => level switch
    {
        >= 17 => "4", >= 14 => "3", >= 11 => "2", >= 8 => "1", >= 5 => "½", _ => ""
    };

    internal static string AbjurationSummary(CharacterReviewData sheet, int level)
    {
        var threshold = Threshold(level);
        return $"Wisdom save DC {ClericRules.SaveDc(sheet)}. {FeaturesByLevel[1].Description}" +
            (threshold.Length == 0 ? "" : $" An eligible creature of CR {threshold} or lower on a different plane from its home is banished instead for 1 minute without concentration.");
    }

    internal sealed record Choice(string Label, int SpellLevel);
    internal static Choice[] Pending(CharacterReviewData sheet, int level)
    {
        if (level == 0) return [];
        var choices = new List<Choice> { new("Arcane Initiate cantrip 1", 0), new("Arcane Initiate cantrip 2", 0) };
        if (level >= 17)
            choices.AddRange(Enumerable.Range(6, 4).Select(rank => new Choice($"Arcane Mastery level {rank}", rank)));
        return choices.Where(choice => string.IsNullOrWhiteSpace(CharacterStats.Feature(sheet, choice.Label))).ToArray();
    }

    internal static SpellCatalog.Spell[] Options(CharacterReviewData sheet, Choice choice, IReadOnlyDictionary<string, string> values)
    {
        var chosen = sheet.Features.Where(entry => entry.Key.StartsWith("Arcane Initiate cantrip", StringComparison.Ordinal))
            .Select(entry => entry.Value).Concat(values.Where(entry => entry.Key != choice.Label && entry.Key.StartsWith("Arcane Initiate cantrip", StringComparison.Ordinal))
            .Select(entry => entry.Value)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return SpellCatalog.For("Wizard", sheet.Advanced, PlayRules.Books(sheet))
            .Where(spell => spell.Level == choice.SpellLevel && (spell.Level != 0 || !chosen.Contains(spell.Name))).ToArray();
    }

    internal static bool Complete(CharacterReviewData sheet, int level, IReadOnlyDictionary<string, string> values) =>
        Pending(sheet, level).All(choice => Options(sheet, choice, values).Any(spell => spell.Name == values.GetValueOrDefault(choice.Label)));

    internal static CharacterReviewData ApplyChoices(CharacterReviewData sheet, int level, IReadOnlyDictionary<string, string> values) =>
        sheet with { Features = [.. sheet.Features, .. Pending(sheet, level)
            .Where(choice => Options(sheet, choice, values).Any(spell => spell.Name == values.GetValueOrDefault(choice.Label)))
            .Select(choice => new KeyValuePair<string, string>(choice.Label, values[choice.Label]))] };

    internal static ReviewSpell[] Spells(CharacterReviewData sheet, int level) =>
        [.. BaseSpells(level, sheet.Advanced), .. (level >= 17 ? Enumerable.Range(6, 4) : Enumerable.Empty<int>())
            .Select(rank => new ReviewSpell(CharacterStats.Feature(sheet, $"Arcane Mastery level {rank}") ?? "", rank))
            .Where(spell => spell.Name.Length > 0)];

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var level = Level(sheet, play);
        if (level == 0) return sheet;
        var domainSpells = Spells(sheet, level).Select(spell => spell.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var initiate = sheet.Features.Where(entry => entry.Key.StartsWith("Arcane Initiate cantrip ", StringComparison.Ordinal))
            .Select(entry => new ReviewSpell(entry.Value, 0));
        return sheet with
        {
            Skills = sheet.Skills.Append("Arcana").Distinct().ToArray(),
            Magic = sheet.Magic with
            {
                AlwaysPrepared = sheet.Magic.AlwaysPrepared.Select(name => SpellName(name, sheet.Advanced)).Concat(domainSpells).Distinct().ToArray(),
                Prepared = sheet.Magic.Prepared.Where(spell => !domainSpells.Contains(SpellName(spell.Name, sheet.Advanced))).ToArray(),
                Cantrips = sheet.Magic.Cantrips.Concat(initiate).DistinctBy(spell => spell.Name).ToArray()
            }
        };
    }

    internal static IEnumerable<SubclassFeatureRules.Grant> Features(CharacterReviewData sheet, int level)
    {
        yield return new(new("Arcana Domain Spells", 1, "Domain spells count as Cleric spells and stay prepared without using your preparation allowance.",
            BaseSpells(20, sheet.Advanced).GroupBy(spell => spell.Level)
                .Select(tier => $"Cleric {2 * tier.Key - 1} · {string.Join(", ", tier.Select(spell => spell.Name))}").ToArray()), level, Source, false);
        foreach (var item in FeaturesByLevel.Where(feature => feature.Level <= level))
        {
            var feature = item.Name switch
            {
                Abjuration => item with { Description = AbjurationSummary(sheet, level) },
                "Arcane Banishment" => item with { Benefits = [$"Current threshold: CR {Threshold(level)} or lower"] },
                "Potent Spellcasting" => item with { Benefits = [$"Current Cleric cantrip damage modifier: {CharacterStats.Signed(CharacterStats.Modifier(sheet, Ability.Wisdom))}"] },
                "Arcane Mastery" => item with { Benefits = Spells(sheet, level).Where(spell => spell.Level >= 6)
                    .Select(spell => $"Level {spell.Level} · {spell.Name}").ToArray() },
                _ => item
            };
            yield return new(feature, level, Source, false);
        }
    }
}
