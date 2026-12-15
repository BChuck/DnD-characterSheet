namespace DndCharacterSheet;

internal sealed class RuleIndex
{
    internal sealed record Result(string Category, ChoiceInfo Info, string Context = "")
    {
        private readonly string title = Normalize(Info.Title);
        private readonly string text = Normalize(string.Join(" ", Category, Context, Info.Description, string.Join(" ", Info.Benefits)));

        internal int Rank(string query, string[] terms)
        {
            if (title == query) return 0;
            if (title.StartsWith(query, StringComparison.Ordinal)) return 1;
            if (title.Contains(query)) return 2;
            return terms.All(word => title.Contains(word) || text.Contains(word)) ? 3 : -1;
        }
    }

    private static string Normalize(string s) => s.ToLowerInvariant().Replace("’", "").Replace("'", "").Replace('-', ' ');
    private readonly Result[] entries;
    internal string[] Categories { get; }

    internal RuleIndex(bool advanced, HashSet<string> books)
    {
        entries = Build(advanced, books).OrderBy(e => e.Info.Title).ToArray();
        Categories = entries.Select(e => e.Category).Distinct().Order().ToArray();
    }

    internal Result[] Search(string input, string category)
    {
        var query = Normalize(input.Trim());
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return entries.Where(e => category.Length == 0 || e.Category == category)
            .Select(e => (Entry: e, Rank: e.Rank(query, terms)))
            .Where(hit => hit.Rank >= 0).OrderBy(hit => hit.Rank).Select(hit => hit.Entry).ToArray();
    }

    private static IEnumerable<Result> Build(bool advanced, HashSet<string> books)
    {
        var source = advanced ? "A5E Adventurer’s Guide" : "2014 Player’s Handbook";
        Result Combat(string name, string rule) => new("Combat", new(name, rule, [], source));
        yield return Combat("Dash", "Spend an action to gain extra movement equal to your speed after applying modifiers this turn.");
        yield return Combat("Disengage", "Spend an action to move without provoking opportunity attacks for the rest of this turn.");
        yield return Combat("Opportunity attack", "When a hostile creature you can see moves out of reach, spend your reaction for one melee attack immediately before it leaves. Disengage, teleportation and forced movement that uses none of the target’s movement, action or reaction normally avoid this.");
        yield return Combat("Ready", "Use an action to specify an observable trigger and your response. When the trigger occurs, spend your reaction immediately afterward or let it pass. Readying a spell requires a one-action casting time and concentration while holding it. You spend the slot when readying it.");
        yield return Combat("Help", "Grant advantage on the next check for the task you assist with before your next turn. In combat you can instead give an ally advantage on their first attack against a target before your next turn. " +
            (advanced ? "You must be able to attack or otherwise threaten that target." : "The target must be within 5 feet of you."));
        yield return Combat("Hide", "When you can conceal yourself, make a Dexterity (Stealth) check against an observer’s passive Perception. An observer actively searching can make a Wisdom (Perception) check.");
        yield return Combat("Concentration", "Taking damage requires a Constitution save for each damage source. The usual DC is 10 or half the damage taken, whichever is higher. Incapacitation ends concentration. Starting another concentration spell normally ends the first unless a specific feature allows both.");
        yield return Combat("Resistance and vulnerability", "Apply other damage adjustments first. Resistance halves qualifying damage, rounding down. Vulnerability doubles it. Multiple sources of the same resistance or vulnerability apply only once.");
        yield return Combat("Temporary hit points", "Damage depletes temporary HP before normal HP. Temporary HP do not stack. When gaining a new pool, choose which pool to keep. They cannot bring an unconscious creature at 0 HP back to consciousness.");
        if (advanced)
        {
            yield return Combat("Press the Attack", "When taking the Attack action without disadvantage, spend a bonus action to attack with advantage. Attacks against you have advantage until your next turn starts. Your target can react to Fall Back.");
            yield return Combat("Sprint", "Move in a straight line at four times speed, or three times if encumbered or wearing heavy armor. No other actions, bonus actions or reactions that turn. Attackers have advantage until your next turn. You cannot sprint with fatigue. After a number of turns equal to your Constitution modifier, check Constitution (Athletics) each further turn at DC 10 + previous checks in the last minute. Failure adds one fatigue, recovered one minute after stopping.");
        }
        yield return Combat("Dodge", "Until your next turn starts, visible attackers have disadvantage against you and you have advantage on Dexterity saves. " +
            (advanced ? "You cannot Dodge at speed 0." : "You lose these benefits if incapacitated or reduced to speed 0."));
        yield return Combat("Cover", "Half cover grants +2 and three-quarters cover grants +5 to " +
            (advanced ? "AC, saving throws and checks to hide." : "AC and Dexterity saves. Use only the strongest cover."));
        yield return Combat("Advantage and disadvantage", "Roll two d20s. Use the higher result for advantage or the lower for disadvantage. If both apply, roll normally regardless of how many sources grant each.");
        foreach (var name in Conditions.Common.Concat(advanced ? Conditions.Advanced : []))
            yield return new("Condition", new(name, Conditions.Summary(name, advanced), [], source));
        if (advanced)
            yield return new("Condition", new("Bloodied", "At or below half your maximum hit points.", [], source));
        foreach (var track in Conditions.Tracks(advanced))
        {
            var levels = Conditions.TrackSummary(track, advanced ? 7 : 6).Split(" · ");
            yield return new("Condition", new(track, "The effects are cumulative.",
                levels.Select((effect, i) => $"Level {i + 1} · {effect}").ToArray(), source));
        }

        foreach (var spell in SpellDetails.ReferenceEntries(advanced, books)) yield return new("Spell", spell);
        foreach (var skill in SkillRules.All(advanced))
            yield return new("Skill", CharacterDetailInfo.Skill(skill, advanced));
        foreach (var name in CasterProgressChoices.MetamagicOptions(advanced, books))
            if (MetamagicInfo.For(name, advanced) is { } meta)
                yield return new("Metamagic", meta, "Sorcerer");
        foreach (var feat in FeatCatalog.For(advanced, books)) yield return new("Feat", FeatCatalog.Describe(feat));
        foreach (var move in ManeuverRules.Options(advanced, books))
            yield return new("Maneuver", CharacterFeatureInfo.Maneuver(advanced, books, move.Name), move.Tradition);

        foreach (var origin in CharacterOptions.Origins(advanced, books))
        {
            var field = advanced ? "Heritage" : "Race";
            yield return new(field, CharacterDetailInfo.For(field, origin, advanced, null, "", books));
            if (advanced)
                foreach (var gift in HeritageGiftInfo.Options(origin))
                    yield return new("Heritage gift", HeritageGiftInfo.Describe(gift), origin);
        }
        foreach (var name in CharacterOptions.Backgrounds(advanced, books).Where(n => n != CustomBackground.Option))
            yield return new("Background", CharacterDetailInfo.For("Background", name, advanced, null, "", books));
        if (advanced)
        {
            foreach (var name in CharacterOptions.Cultures)
                yield return new("Culture", CharacterDetailInfo.For("Culture", name, true, null, "", books));
            foreach (var name in DestinyInfo.Names)
                yield return new("Destiny", DestinyInfo.Describe(name));
            foreach (var (id, label) in new[] { ("skill-trick", "Skill trick"), ("soldiering-knack", "Soldiering knack"), ("exploration-knack-1", "Exploration knack") })
                foreach (var name in ClassKnackInfo.Options(id))
                    yield return new(label, ClassKnackInfo.Describe(id, name));
            foreach (var choice in ClericRules.Choices(20).DistinctBy(c => c.Label))
                foreach (var pick in choice.Options)
                    yield return new("Cleric choice", new(pick.Name, pick.Description, pick.Details ?? [], ClericRules.Source), choice.Label);
        }

        if (books.Contains("strongholds"))
            foreach (var type in Enum.GetValues<StrongholdType>())
                yield return new("Stronghold", new(type.ToString(), "Benefits by stronghold level",
                    Enumerable.Range(1, StrongholdRules.MaxLevel).Select(level => $"Level {level} · {StrongholdRules.Benefit(type, level)}").ToArray(),
                    "Strongholds & Followers"));

        // Use the wizard's allowed paths. A neutral preview supplies the class context
        // required by specialized grants without reading or changing a player's save.
        var titles = ReferenceScope.Sourcebooks.Where(b => books.Contains(b.Id)).Select(b => b.Title).ToArray();
        foreach (var option in CharacterOptions.AvailableClasses(advanced, books))
        {
            var name = option.DisplayName(advanced);
            yield return new("Class", CharacterDetailInfo.For("Class", name, advanced, option, "", books),
                CharacterOptions.ClassLabel(name, advanced));
            var seen = new HashSet<string>();
            for (var level = 1; level <= 20; level++)
                foreach (var feature in LevelFeatureCatalog.For(advanced, name, level))
                    if (!SubclassProgression.IsPlaceholder(feature) && seen.Add(feature) &&
                        CharacterFeatureInfo.ForClass(advanced, name, feature) is { } info)
                        yield return new("Class feature", info, $"{name} · Level {level}");

            foreach (var path in CharacterOptions.Archetypes(option, advanced, 20, books))
            {
                yield return new("Subclass", CharacterDetailInfo.For("Archetype", path, advanced, option, "", books), name);
                var preview = new CharacterReviewData("", advanced, name, 20, 20, 0, 0, path, "", "", "", "", "", titles,
                    [], [10,10,10,10,10,10], [], [], [], [], [], [], [], [], [], [], [],
                    new(null, null, null, "", [], [], [], [], [], [], [], [], 0), new([], 0, null), []);
                foreach (var grant in SubclassFeatureRules.For(preview, null))
                {
                    var info = grant.Info;
                    yield return new("Subclass feature", info with
                    {
                        Benefits = info.Benefits.Where(b => !b.StartsWith("Current ", StringComparison.OrdinalIgnoreCase)).ToArray()
                    }, $"{name} · {path} · Level {grant.Feature.Level}");
                }
            }
        }
    }
}
