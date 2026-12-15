namespace DndCharacterSheet;

internal static class ClericRules
{
    internal const string Source = "Level Up: Adventurer’s Guide · Cleric, pp. 150–159";
    private const string Phb = "2014 Player’s Handbook · Cleric, pp. 56–59";
    internal const string Intervention = "Divine Intervention";
    internal const string Prayer = "Prayer of Protection";
    internal const string Destroy = "Destroy Undead";
    internal const string Command = "Command Undead";
    internal const string RighteousPath = "Righteous Path";
    internal static readonly string[] ProtectionTypes = ["Cold", "Fire", "Force", "Lightning", "Necrotic", "Psychic", "Radiant", "Thunder"];
    private static readonly string[] Alignments = ["Chaotic", "Evil", "Good", "Lawful"];
    private static readonly string[] Creatures = ["Celestial", "Elemental", "Fey", "Fiend"];
    private static readonly string[] DestroyThresholds = ["", "½", "1", "2", "3", "4"];

    internal sealed record Pick(string Name, string Description, string[]? Details = null, int SpecialtyCount = 0);
    internal sealed record Choice(string Label, int Level, Pick[] Options)
    {
        internal string Key => Level == 1 ? Label : $"{Label} (Cleric {Level})";
        internal string DetailKey => $"{Key} detail";
    }

    private static Pick[] StartingChoices(params string[] names) => names.Select(name => new Pick(name, LevelOneInfo(name)!.Description)).ToArray();
    private static readonly Choice Blessing = new("Defensive Blessing", 1, StartingChoices("Armor of Conviction", "Sacred Archery", "Spirit Soldier"));
    private static readonly Choice Calling = new("Sacred Call", 1, StartingChoices("Clerical Charisma", "Ordination", "Zeal of the Convert"));

    private static readonly Pick[] Principles =
    [
        new("Chaste", "Abstain from romantic and physical pleasures. Add Wisdom to saves against being charmed and choose one specialty.",
            ["Insight", "Persuasion", "Religion"], 1),
        new("Destitute", "Forsake material luxury. Vendors who do not oppose your faith offer up to 20% off, and innkeepers offer free lodging."),
        new("Devotional Integrity", "Follow a strict moral code. An honest, nonviolent action grants immunity to rattled until the end of your turn and shields mental ability checks made as part of that action from disadvantage and penalties."),
        new("Image of the Divine", "Wear a visible mark of your faith. Others have advantage to identify it. You have advantage on saves against fear and checks made against Intimidation. Choose one specialty.",
            ["Insight", "Intimidation", "Persuasion"], 1),
        new("Merciful", "Renounce torture, attacks on unconscious creatures, and lethal blows against creatures you reduce to 0 HP. You have advantage on death saves once you have succeeded on two."),
        new("Rule of Ritual", "Spend an hour on observances during a long rest to need only four hours of sleep. Learn Guidance and increase the expertise die granted by your spells of 1st level or higher by one step."),
        new("Secrecy", "Maintain a secret identity and avoid deep relationships. Gain an expertise die on Deception checks."),
        new("Severity", "Help or protect others only when it serves you. Add Wisdom to Perception checks for valuables and checks opposed by someone’s Persuasion."),
        new("Silence", "Speak only to cast spells. You may add your Wisdom modifier to another creature’s Persuasion check within 10 feet.")
    ];

    private static readonly Pick[] Signs =
    [
        new("Ancestral Guidance", "Speak with Dead is always prepared. Once per long rest, cast it without a slot and optionally address a grave marker or likeness of a real deceased creature."),
        new("Compassionate Nurse", "Gain an expertise die on Medicine checks. You may use Wisdom for those checks."),
        new("Faithful Historian", "Gain an expertise die on History checks. You may use Wisdom for those checks."),
        new("Gentle Healer", "During a short rest, spend uses from your healer’s satchel so an ally can roll spent Hit Dice twice and take the higher results. You forgo spending your own Hit Dice when you do this."),
        new("Graceful Fall", "When you fall more than 30 feet, you receive the protection of Feather Fall without using a reaction."),
        new("Monastic Austerity", "Prevent the first level of fatigue you would gain each day."),
        new("Numinous Awareness", "Recognize celestials, fiends, and fey that look like beasts. Gain advantage on Arcana and Medicine checks concerning magical ailments they caused."),
        new("Premonition", "After a long rest, the Narrator gives useful information or lets you roll a d20 to replace one roll by a visible creature within 30 feet before your next long rest."),
        new("Preservation", "Sense poison or disease in consumables after touching them or their container."),
        new(RighteousPath, "Once per day, sense enemies within 60 feet for an hour while navigating settled or constructed areas, and sense whether another route avoids them. Use an action to sense nearby traps without locating them."),
        new("Soothing Words", "Once per long rest, reduce one ally’s strife by one level."),
        new("Supernal Intuition", "Sense the presence of a chosen creature type within 60 feet, without learning its location. Nondetection blocks this sense. Each repeat choice must pick a new type.",
            [.. Creatures, "Undead"]),
        new("Theologian", "Gain an expertise die on Religion checks. You may use Wisdom for those checks."),
        new("Voice of Doom", "Gain an expertise die on Intimidation checks. You may use Wisdom for those checks.")
    ];

    private static readonly Pick[] Offices =
    [
        new("Auspicious Collaborator", "People are more willing to help you. Gain an expertise die on Persuasion checks to seek aid and choose one specialty.", ["Culture", "Persuasion"], 1),
        new("Divine Authority", "Local contacts of your faith recommend you to leaders. Gain an expertise die on Culture, Insight, and Persuasion against otherwise indifferent leaders you were referred to, and choose one specialty.",
            ["Culture", "Insight", "Persuasion"], 1),
        new("Engaging Proclaimer", "Gain an expertise die on Performance checks to hold the attention of two or more people. Choose two specialties from Performance or Religion.", ["Performance", "Religion"], 2),
        new("Reputation", "Common folk often recognize you and start friendly. People they introduce you to are one disposition step friendlier."),
        new("Symbol of Might", "Gain an Intimidation specialty and an expertise die to get people to comply with demands. Doing so costs you their friendliness.", ["Intimidation"], 1)
    ];

    private static readonly Pick[] Turning =
    [
        new(Command, "You can make creatures you turn obey you for the duration. Use an action to issue a short command. They refuse obviously self-harming orders."),
        new(Destroy, "Destroy creatures at or below your CR threshold when they fail the Turn Undead save. Each time you choose this, increase the threshold through ½, 1, 2, 3, and 4."),
        new("Turn Ideology", "You may include creatures with the chosen alignment trait when you use Turn Undead. You can choose this again for a different trait.", Alignments),
        new("Turn Supernatural", "You may include creatures of the chosen type when you use Turn Undead. You can choose this again for a different type.", Creatures)
    ];

    private static readonly Pick[] Presences =
    [
        new("Cosmic Idealist", "Gain the selected alignment traits. Identify creatures that share them, gain advantage on mental checks against those creatures, and ignore harmful planar effects on planes that share a trait.",
            [.. Alignments, "Chaotic and Evil", "Chaotic and Good", "Lawful and Evil", "Lawful and Good"]),
        new("Eyes of the Heart", "After winning an opposed Insight check against a creature whose Charisma score is no higher than your Cleric DC, recognize its lies, truths, and omissions for 24 hours."),
        new("Spiritual Salve", "An ally within 30 feet may reroll a failed Constitution check or save, excluding concentration saves. They must keep the reroll and can benefit once per long rest.")
    ];

    private static readonly Pick[] Providences =
    [
        new(Intervention, "Call for divine aid as an action. Succeed on percentile dice at or below your Cleric level plus consecutive failures. A failure recharges after a long rest, success after seven days. Success is automatic at Cleric level 20."),
        new("Imminent Turning", "Increase Turn Undead’s range to 60 feet."),
        new("Master Ritualist", "Cast any Cleric ritual of a level you can cast, even when it is unprepared."),
        new(Prayer, "After each long rest, choose a damage type and gain resistance to it until the end of your next long rest.")
    ];

    internal static int Level(CharacterReviewData sheet, PlayState? play) =>
        play?.Classes.FirstOrDefault(entry => entry.Name == "Cleric")?.Level ??
        (sheet.ClassName == "Cleric" ? sheet.ClassLevel : 0);

    internal static string? ExpertiseDie(CharacterReviewData sheet, string skill)
    {
        if (!sheet.Advanced) return null;
        return skill switch
        {
            "Deception" when Has(sheet, "Secrecy") => "Expertise die from Secrecy.",
            "Medicine" when Has(sheet, "Compassionate Nurse") => "Expertise die from Compassionate Nurse. You may use Wisdom.",
            "History" when Has(sheet, "Faithful Historian") => "Expertise die from Faithful Historian. You may use Wisdom.",
            "Religion" when Has(sheet, "Theologian") => "Expertise die from Theologian. You may use Wisdom.",
            "Intimidation" when Has(sheet, "Voice of Doom") => "Expertise die from Voice of Doom. You may use Wisdom.",
            _ => null
        };
    }

    internal static int ChannelUses(int level) => level >= 18 ? 3 : level >= 6 ? 2 : level >= 2 ? 1 : 0;
    internal static int SaveDc(CharacterReviewData sheet) => 8 + CharacterStats.Proficiency(sheet) + CharacterStats.Modifier(sheet, Ability.Wisdom);

    internal static IEnumerable<Choice> Choices(int level)
    {
        if (level >= 1)
        {
            yield return Blessing;
            yield return Calling;
        }
        if (level >= 2) yield return new("Principle of Devotion", 2, Principles);
        foreach (var gainedAt in new[] { 3, 7, 11, 15, 20 }.Where(gainedAt => gainedAt <= level))
            yield return new("Sign of Faith", gainedAt, Signs);
        if (level >= 4) yield return new("Sacred Office", 4, Offices);
        foreach (var gainedAt in new[] { 5, 8, 11, 14, 17 }.Where(gainedAt => gainedAt <= level))
            yield return new("Empowered Turning", gainedAt, Turning);
        if (level >= 9) yield return new("Sacred Presence", 9, Presences);
        if (level >= 10) yield return new("Providence", 10, Providences);
    }

    internal static Choice[] Pending(CharacterReviewData sheet, int level) =>
        sheet.Advanced ? Choices(level).Where(choice => CharacterStats.Feature(sheet, choice.Key) is null).ToArray() : [];

    private static IEnumerable<string> OtherSelections(CharacterReviewData sheet, Choice choice, IReadOnlyDictionary<string, string> values, string option)
    {
        foreach (var other in Choices(20).Where(entry => entry.Label == choice.Label && entry.Level != choice.Level))
            if ((CharacterStats.Feature(sheet, other.Key) ?? values.GetValueOrDefault(other.Key)) == option)
                yield return CharacterStats.Feature(sheet, other.DetailKey) ?? values.GetValueOrDefault(other.DetailKey) ?? "";
    }

    internal static Pick[] Available(CharacterReviewData sheet, Choice choice, IReadOnlyDictionary<string, string> values) =>
        choice.Options.Where(option => option.Name == Destroy || (option.Name is "Supernal Intuition" or "Turn Ideology" or "Turn Supernatural"
            ? Details(sheet, choice, option, values).Length > 0 : !OtherSelections(sheet, choice, values, option.Name).Any())).ToArray();

    internal static string[] Details(CharacterReviewData sheet, Choice choice, Pick option, IReadOnlyDictionary<string, string> values) =>
        option.Name is "Supernal Intuition" or "Turn Ideology" or "Turn Supernatural"
            ? (option.Details ?? []).Except(OtherSelections(sheet, choice, values, option.Name)).ToArray() : option.Details ?? [];

    internal static string? Validate(CharacterReviewData sheet, int level, IReadOnlyDictionary<string, string> values)
    {
        foreach (var choice in Pending(sheet, level))
        {
            var pick = Available(sheet, choice, values).FirstOrDefault(option => option.Name == values.GetValueOrDefault(choice.Key));
            if (pick is null) return $"Choose {choice.Label} for Cleric level {choice.Level}.";
            var details = Details(sheet, choice, pick, values);
            if (pick.SpecialtyCount == 0 && pick.Details is not null && !details.Contains(values.GetValueOrDefault(choice.DetailKey)))
                return $"Complete the choice for {pick.Name}.";
            var specialties = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 1; i <= pick.SpecialtyCount; i++)
            {
                var skill = values.GetValueOrDefault($"{choice.Key} skill {i}") ?? "";
                var focus = values.GetValueOrDefault($"{choice.Key} focus {i}") ?? "";
                if (!details.Contains(skill) || focus.Length is 0 or > 60 || !specialties.Add($"{skill} · {focus}") ||
                    sheet.Specialties.Contains($"{skill} · {focus}", StringComparer.OrdinalIgnoreCase))
                    return $"Choose a valid, distinct skill specialty for {pick.Name}.";
            }
        }
        return null;
    }

    internal static CharacterReviewData ApplyChoices(CharacterReviewData sheet, int level, IReadOnlyDictionary<string, string> values)
    {
        var features = sheet.Features.ToList();
        var specialties = sheet.Specialties.ToList();
        foreach (var choice in Pending(sheet, level))
        {
            var pick = choice.Options.FirstOrDefault(option => option.Name == values.GetValueOrDefault(choice.Key));
            if (pick is null) continue;
            features.Add(new(choice.Key, pick.Name));
            if (pick.SpecialtyCount == 0 && pick.Details?.Contains(values.GetValueOrDefault(choice.DetailKey)) == true)
                features.Add(new(choice.DetailKey, values[choice.DetailKey]));
            for (var i = 1; i <= pick.SpecialtyCount; i++)
            {
                var skill = values.GetValueOrDefault($"{choice.Key} skill {i}");
                var focus = values.GetValueOrDefault($"{choice.Key} focus {i}");
                if (string.IsNullOrEmpty(skill) || string.IsNullOrEmpty(focus)) continue;
                var specialty = $"{skill} · {focus}";
                features.Add(new($"{choice.Key} specialty", specialty));
                specialties.Add(specialty);
            }
        }
        return ApplyGrants(sheet with { Features = features.ToArray(), Specialties = specialties.Distinct().ToArray() }, level);
    }

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, int level)
    {
        if (!sheet.Advanced || level == 0) return sheet;
        var armor = sheet.Armor.AsEnumerable();
        var weapons = sheet.Weapons.AsEnumerable();
        var skills = sheet.Skills.AsEnumerable();
        var cantrips = sheet.Magic.Cantrips.Append(new("Thaumaturgy", 0));
        var alwaysPrepared = sheet.Magic.AlwaysPrepared.AsEnumerable();
        switch (CharacterStats.Feature(sheet, "Defensive Blessing"))
        {
            case "Armor of Conviction": alwaysPrepared = alwaysPrepared.Append("Shield of Faith"); break;
            case "Sacred Archery":
                armor = armor.Concat(["Light armor", "Medium armor"]);
                weapons = weapons.Append("Ranged martial weapons");
                break;
            case "Spirit Soldier": armor = armor.Concat(["Light armor", "Medium armor", "Shields"]); break;
        }
        if (CharacterStats.Feature(sheet, "Sacred Call") == "Clerical Charisma") skills = skills.Append("Performance");
        if (Has(sheet, "Rule of Ritual")) cantrips = cantrips.Append(new("Guidance", 0));
        if (Has(sheet, "Ancestral Guidance")) alwaysPrepared = alwaysPrepared.Append("Speak with Dead");
        var always = alwaysPrepared.Distinct().ToArray();
        return sheet with
        {
            Armor = armor.Distinct().ToArray(), Weapons = weapons.Distinct().ToArray(), Skills = skills.Distinct().ToArray(),
            Magic = sheet.Magic with { Cantrips = cantrips.DistinctBy(spell => spell.Name).ToArray(), AlwaysPrepared = always,
                Prepared = sheet.Magic.Prepared.Where(spell => !always.Contains(spell.Name)).ToArray() }
        };
    }

    internal static bool Has(CharacterReviewData sheet, string name) => sheet.Advanced &&
        sheet.Features.Any(entry => entry.Key.Contains("(Cleric ", StringComparison.Ordinal) && entry.Value == name);

    internal static string Threshold(CharacterReviewData sheet, int level)
    {
        var tiers = sheet.Advanced
            ? sheet.Features.Count(entry => entry.Key.StartsWith("Empowered Turning (Cleric ", StringComparison.Ordinal) && entry.Value == Destroy)
            : new[] { 5, 8, 11, 14, 17 }.Count(gainedAt => level >= gainedAt);
        return DestroyThresholds[Math.Min(tiers, 5)];
    }

    internal static string TurnDescription(CharacterReviewData sheet, int level, bool command = false)
    {
        var range = Has(sheet, "Imminent Turning") ? 60 : 30;
        var targets = sheet.Features.Where(entry => entry.Key.StartsWith("Empowered Turning (Cleric ", StringComparison.Ordinal) &&
            entry.Key.EndsWith(" detail", StringComparison.Ordinal)).Select(entry => entry.Value).ToArray();
        var extraTargets = targets.Length == 0 ? "" : $" You may also include {string.Join(", ", targets)} creatures.";
        var threshold = Threshold(sheet, level);
        return $"Undead within {range} feet that see or hear you make a DC {SaveDc(sheet)} Wisdom save.{extraTargets} " +
            (command ? "On failure, they obey brief commands for up to 1 minute or until damaged. They refuse obviously self-harming orders."
                : "On failure, they are turned for 1 minute or until damaged. They flee, cannot take reactions or willingly approach within 30 feet, and can only Dash or escape confinement. If unable to move, they can Dodge.") +
            (threshold.Length > 0 ? $" A creature that fails and is CR {threshold} or lower is destroyed." : "") +
            (!command && Has(sheet, Command) ? " You may command affected creatures instead. They refuse obviously harmful orders." : "");
    }

    internal static bool CanIntervene(CharacterReviewData sheet, int level) =>
        level >= 10 && (!sheet.Advanced || Has(sheet, Intervention));

    internal static ChoiceInfo? LevelOneInfo(string name) => name switch
    {
        "Armor of Conviction" => Info(name, "While unarmored and without a shield your AC is 10 + Dexterity + Wisdom. Shield of Faith is always prepared.", Source),
        "Sacred Archery" => Info(name, "Gain proficiency in light and medium armor and ranged martial weapons.", Source),
        "Spirit Soldier" => Info(name, "Gain proficiency in light and medium armor and shields.", Source),
        "Clerical Charisma" => Info(name, "Gain Performance proficiency. In a town or city, a sermon or holy song draws a crowd at least as large as your spell save DC, even on a failed check other than a natural 1.", Source),
        "Ordination" => Info(name, "Perform ceremonies for your faith. Its members provide food, lodging, modest living, and can send news or letters of introduction.", Source),
        "Zeal of the Convert" => Info(name, "Invoke your faith while talking to a pious person for advantage on Persuasion. If they oppose your faith, you have disadvantage instead.", Source),
        _ => null
    };

    internal static ChoiceInfo? SelectionInfo(string label, string value)
    {
        foreach (var choice in Choices(20))
        {
            if (label == choice.Key && choice.Options.FirstOrDefault(option => option.Name == value) is { } option)
                return Info(value, option.Description, Source);

            if (label == choice.DetailKey)
            {
                var rule = choice.Label switch
                {
                    "Sign of Faith" => $"Supernal Intuition senses {value} within 60 feet without pinpointing their location. Nondetection blocks this sense.",
                    "Empowered Turning" => $"When you use Turn Undead, you can also affect creatures with the selected type or alignment trait: {value}. They follow the same turning save and duration.",
                    "Sacred Presence" => $"Cosmic Idealist gives you these alignment traits: {value}. Identify creatures sharing them, gain advantage on mental checks against them, and ignore harmful planar effects on planes sharing a trait.",
                    _ => null
                };
                return rule is null ? null : Info(value, rule, Source);
            }

            if (label == $"{choice.Key} specialty")
                return Info(value, "When this specialty applies to your skill check, add an expertise die. The Narrator determines whether the specialty fits the situation.", Source);
        }
        return null;
    }

    internal static IEnumerable<ChoiceInfo> Features(CharacterReviewData sheet, PlayState? play)
    {
        var level = Level(sheet, play);
        if (level == 0) yield break;
        var source = sheet.Advanced ? Source : Phb;
        yield return Info("Cleric Spellcasting", $"Wisdom governs your spells (save DC {SaveDc(sheet)}). Prepare Cleric level + Wisdom modifier spells (minimum one) after a long rest. Use a holy symbol as a focus. You can cast prepared Cleric rituals." +
            (sheet.Advanced ? " You also know Thaumaturgy and may cast Ceremony as a ritual even when unprepared." : ""), source);
        yield return Info(sheet.Advanced ? "Cleric Archetype" : "Divine Domain", "Your level 1 archetype grants additional features. Its always-prepared spells do not use your Cleric preparation allowance.", source);
        if (level >= 2)
        {
            yield return Info("Channel Divinity", $"{ChannelUses(level)} use(s) per short or long rest, shared by Turn Undead and your archetype’s Channel Divinity options.", source);
            yield return Info("Turn Undead", TurnDescription(sheet, level), source);
        }
        if (!sheet.Advanced && level >= 5)
            yield return Info(Destroy, $"Undead that fail the Turn Undead saving throw are destroyed at CR {Threshold(sheet, level)} or lower.", source);
        if (CanIntervene(sheet, level))
            yield return Info(Intervention, level >= 20 ? "Your divine appeal automatically succeeds. The GM determines the effect. After a success, wait seven in-game days."
                : sheet.Advanced ? Providences[0].Description : "Use an action to ask for divine aid. Roll at or below your Cleric level on percentile dice. The DM decides the effect. Try again after a long rest on failure, or after seven days on success.", source);
        if (level >= 4)
            yield return Info("Ability Score Improvement", "At Cleric levels 4, 8, 12, 16, and 19, increase one ability by 2 or two by 1 (maximum 20), or choose an eligible feat when feats are allowed.", source);
        if (!sheet.Advanced) yield break;
        foreach (var key in new[] { "Defensive Blessing", "Sacred Call" })
            if (LevelOneInfo(CharacterStats.Feature(sheet, key) ?? "") is { } info)
                yield return info with { Title = $"{key} · {info.Title}" };
        foreach (var choice in Choices(level).Where(choice => choice.Level > 1))
        {
            var value = CharacterStats.Feature(sheet, choice.Key);
            if (choice.Options.FirstOrDefault(option => option.Name == value) is { } pick)
            {
                var detail = CharacterStats.Feature(sheet, choice.DetailKey);
                var specialties = sheet.Features.Where(entry => entry.Key == $"{choice.Key} specialty").Select(entry => entry.Value);
                yield return new($"{choice.Label} · {pick.Name}", pick.Description,
                    [.. (detail is null ? Array.Empty<string>() : new[] { detail }), .. specialties], Source);
            }
        }
        if (level >= 20)
        {
            yield return Info("Manifest Faith (Avatar of Faith)", "Each energy option costs an action and a Channel Divinity use. Each option can be used once per long rest.", source);
            yield return Info("Channel Positive Energy", "Split 200 healing among visible creatures other than undead or constructs. Creatures healed lose one level each of exhaustion and strife, plus blinded, charmed, confused, deafened, doomed, frightened, paralyzed, petrified, poisoned, rattled, slowed, and stunned.", source);
            yield return Info("Channel Negative Energy", $"Chosen visible creatures make a DC {SaveDc(sheet)} Charisma save against 5d10 force plus 5d10 necrotic damage (half on success). On failure they also gain your choice of blinded, confused, deafened, frightened, poisoned, rattled, or slowed. They repeat the save at each turn’s end to end the condition. Chosen visible creatures with the Evil trait heal 5d10 HP.", source);
        }
    }

    private static ChoiceInfo Info(string title, string description, string source) => new(title, description, [], source);
}
