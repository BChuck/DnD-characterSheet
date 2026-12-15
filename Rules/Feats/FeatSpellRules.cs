namespace DndCharacterSheet;

internal static class FeatSpellRules
{
    private static readonly string[] FeySpells =
        ("Animal Friendship|Bane|Bless|Charm Person|Command|Compelled Duel|Comprehend Languages|Detect Evil and Good|" +
         "Detect Magic|Detect Poison and Disease|Dissonant Whispers|Heroism|Hex|Hunter's Mark|Identify|Sleep|" +
         "Speak with Animals|Tasha's Hideous Laughter|Hideous Laughter|Beast Bond|Gift of Alacrity|" +
         "Silvery Barbs|Charm Animals").Split('|');
    private static readonly string[] ShadowSpells =
        "Cause Fear|Color Spray|Disguise Self|False Life|Illusory Script|Inflict Wounds|Ray of Sickness|Silent Image".Split('|');
    private static readonly string[] AdvancedLists = [.. SpellSniperRules.Classes, "Herald"];

    internal static LevelOneRules.Choice[] Choices(string feat, bool advanced, HashSet<string> books,
        IReadOnlyDictionary<string, string> selected)
    {
        var lists = advanced ? AdvancedLists : SpellSniperRules.Classes;
        var choices = new List<LevelOneRules.Choice>();
        string Id(string label) => label.StartsWith("cantrip", StringComparison.Ordinal)
            ? $"cantrip-{feat.Replace(' ', '-').ToLowerInvariant()}-{label.Replace(' ', '-')}"
            : $"feat-{feat.Replace(' ', '-').ToLowerInvariant()}-{label.Replace(' ', '-')}";
        void Add(string label, string[] options) => choices.Add(new(Id(label), $"{feat} {label}", options));
        string Value(string label) => selected.GetValueOrDefault(Id(label), "");
        string[] Options(string source, int level, Func<ChoiceInfo, bool>? matches = null) =>
            SpellCatalog.For(source, advanced, books).Where(spell => spell.Level == level &&
                (matches is null || matches(SpellDetails.For(spell.Name, spell, advanced, books))))
                .Select(spell => spell.Name).ToArray();
        bool Attack(ChoiceInfo info) => info.Description.Contains("spell attack", StringComparison.OrdinalIgnoreCase);

        switch (feat)
        {
            case "Magic Initiate":
            case "Mystical Talent":
            case "Ritual Caster":
            case "Rite Master":
            case "Power Caster":
                var ritual = feat is "Ritual Caster" or "Rite Master";
                var attack = feat == "Power Caster";
                var eligible = lists.Where(list => ritual ? Options(list, 1, RitualCastingRules.IsRitual).Length >= 2
                    : attack ? Options(list, 0, Attack).Length > 0
                    : Options(list, 0).Length >= 2 && Options(list, 1).Length > 0).Order().ToArray();
                Add("spell list", eligible);
                var source = Value("spell list");
                if (!eligible.Contains(source))
                    break;
                if (advanced && source == "Warlock")
                    Add("spellcasting ability", ["Intelligence", "Wisdom", "Charisma"]);
                if (ritual)
                {
                    var rituals = Options(source, 1, RitualCastingRules.IsRitual);
                    Add("ritual 1", rituals);
                    Add("ritual 2", rituals.Where(name => name != Value("ritual 1")).ToArray());
                }
                else if (attack)
                    Add("cantrip", Options(source, 0, Attack));
                else
                {
                    var cantrips = Options(source, 0);
                    Add("cantrip 1", cantrips);
                    Add("cantrip 2", cantrips.Where(name => name != Value("cantrip 1")).ToArray());
                    Add("level 1 spell", Options(source, 1));
                }
                break;
            case "Artificer Initiate":
                Add("cantrip", Options("Artificer", 0));
                Add("level 1 spell", Options("Artificer", 1));
                Add("artisan tool", ProficiencyRules.ArtisanTools);
                break;
            case "Wood Elf Magic":
                Add("cantrip", Options("Druid", 0));
                break;
            case "Fey Touched":
            case "Shadow Touched":
                var allowed = feat == "Fey Touched" ? FeySpells : ShadowSpells;
                Add("level 1 spell", lists.Concat(CharacterOptions.AvailableClasses(advanced, books)
                    .Select(option => option.DisplayName(advanced))).Distinct()
                    .SelectMany(list => Options(list, 1))
                    .Where(name => allowed.Contains(name, StringComparer.OrdinalIgnoreCase)).Distinct().Order().ToArray());
                break;
        }
        return choices.ToArray();
    }

    internal static bool IsSpellChoice(LevelOneRules.Choice choice) =>
        choice.Id.StartsWith("cantrip-", StringComparison.Ordinal) ||
        choice.Label.EndsWith("level 1 spell", StringComparison.Ordinal) ||
        choice.Label.EndsWith("ritual 1", StringComparison.Ordinal) ||
        choice.Label.EndsWith("ritual 2", StringComparison.Ordinal);

    private static IEnumerable<string> Selections(CharacterReviewData sheet, string feat, params string[] labels) =>
        sheet.Features.Where(pair => labels.Any(label => pair.Key == $"{feat} {label}") && pair.Value.Length > 0)
            .Select(pair => pair.Value);

    internal static (string Feat, ReviewSpell Spell)[] FreeSpells(CharacterReviewData sheet) =>
        sheet.Feats.SelectMany(feat => feat switch
        {
            "Magic Initiate" or "Mystical Talent" or "Artificer Initiate" =>
                Selections(sheet, feat, "level 1 spell").Select(name => (feat, new ReviewSpell(name, 1))),
            "Fey Touched" => Selections(sheet, feat, "level 1 spell").Select(name => (feat, new ReviewSpell(name, 1)))
                .Append((feat, new("Misty Step", 2))),
            "Shadow Touched" => Selections(sheet, feat, "level 1 spell").Select(name => (feat, new ReviewSpell(name, 1)))
                .Append((feat, new("Invisibility", 2))),
            "Wood Elf Magic" => [(feat, new ReviewSpell("Longstrider", 1)), (feat, new ReviewSpell(sheet.Advanced ? "Pass Without Trace" : "Pass without Trace", 2))],
            _ => Enumerable.Empty<(string, ReviewSpell)>()
        }).ToArray();

    internal static IEnumerable<ReviewSpell> SlotSpells(CharacterReviewData sheet, PlayState state)
    {
        foreach (var (feat, spell) in FreeSpells(sheet))
        {
            if (feat is "Fey Touched" or "Shadow Touched" or "Artificer Initiate" or "Mystical Talent")
                yield return spell;
            if (feat == "Magic Initiate" && CharacterStats.Feature(sheet, "Magic Initiate spell list") is { } source &&
                state.Classes.Any(entry => entry.Name == source && entry.Name is "Bard" or "Sorcerer" or "Warlock"))
                yield return spell;
        }
    }

    internal static ReviewSpell[] Rituals(CharacterReviewData sheet) => sheet.Feats
        .Where(feat => feat is "Ritual Caster" or "Rite Master")
        .SelectMany(feat => Selections(sheet, feat, "ritual 1", "ritual 2"))
        .Distinct().Select(name => new ReviewSpell(name, 1)).ToArray();

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet) => sheet with
    {
        Tools = sheet.Tools.Concat(sheet.Feats.Where(feat => feat == "Artificer Initiate")
            .SelectMany(feat => Selections(sheet, feat, "artisan tool"))).Distinct().ToArray(),
        Magic = sheet.Magic with
        {
            Cantrips = sheet.Magic.Cantrips.Concat(sheet.Feats
                .SelectMany(feat => Selections(sheet, feat, "cantrip", "cantrip 1", "cantrip 2"))
                .Select(name => new ReviewSpell(name, 0))).DistinctBy(spell => spell.Name).ToArray()
        }
    };
}
