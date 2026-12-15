using System.Text.RegularExpressions;

namespace DndCharacterSheet.Pages.Sheet;

public partial class CharacterReview
{
    private record FeatureSection(string Name, FeatureEntry[] Entries);
    private record FeatureEntry(string Name, ChoiceInfo? Info, FeaturePick[] Picks);
    private record FeaturePick(string Level, FeaturePart[] Parts);
    private record FeaturePart(string Key, string Label, string Value, ChoiceInfo Info);
    private FeatureSection[] featureSections = [];
    private bool pinBusy;
    private string? pinError;
    private static string PinId(string group, string value) => $"{group}|{value}";
    private record Pin(string Id, string Name, ChoiceInfo Info);

    private Pin[] PinnedEntries(SavedCharacter character)
    {
        if (character.PinnedFeatures is not { Length: > 0 } pins) return [];
        var available = new Dictionary<string, Pin>();
        foreach (var section in featureSections)
        foreach (var entry in section.Entries)
        {
            if (entry.Info is { } overview)
            {
                var id = PinId(section.Name, entry.Name);
                available[id] = new(id, entry.Name, overview);
            }
            foreach (var part in entry.Picks.SelectMany(p => p.Parts))
            {
                var id = PinId(part.Key, part.Value);
                available[id] = new(id, part.Value, part.Info);
            }
        }
        return pins.Where(available.ContainsKey).Select(id => available[id]).ToArray();
    }

    private async Task TogglePin(SavedCharacter owner, string id)
    {
        if (pinBusy) return;
        pinBusy = true;
        pinError = null;
        var pins = owner.PinnedFeatures ?? [];
        try
        {
            await OnSheetChange.InvokeAsync(owner with
            {
                PinnedFeatures = pins.Contains(id) ? pins.Where(p => p != id).ToArray() : [.. pins, id]
            });
        }
        catch (Microsoft.JSInterop.JSException) { pinError = id; }
        finally { pinBusy = false; }
    }

    // Keep the original keys for rule lookups. Only the display groups level-specific
    // choices and their dependent details, e.g. Sign of Faith (Cleric 7) detail.
    private static readonly Regex LeveledFeature = new(@"^(.+?) \(([^()]+ \d+)\)(?: (.+))?$");

    private FeatureSection[] BuildFeatureSections()
    {
        var sections = new List<FeatureSection>();
        void Add(string name, IEnumerable<FeatureEntry> entries)
        {
            var rows = entries.ToArray();
            if (rows.Length > 0) sections.Add(new(name, rows));
        }

        var grants = SubclassFeatureRules.For(Data, SheetRecord?.Play).ToArray();
        var subclass = grants.Where(g => !g.IsClassFeature).Select(g => g.Info).ToArray();
        var origin = RaceSpellRules.Traits(Data).Concat(ElfBladesingerRules.ElfTraits(Data))
            .Concat(Data.Background == HauntedOneRules.Name ? [HauntedOneRules.Feature] : Array.Empty<ChoiceInfo>()).ToArray();
        var cleric = ClericRules.Features(Data, SheetRecord?.Play).ToArray();
        var choices = Data.Features.Where(pair => pair.Key != "Destiny").Distinct().Select(pair =>
        {
            var match = LeveledFeature.Match(pair.Key);
            // Caster choices use slot numbers, not character levels.
            var family = Regex.Replace(pair.Key, @" \d+$", "");
            if (family == pair.Key || !Data.Features.Any(f => f.Key == family + " 1"))
                family = pair.Key;
            return (Name: match.Success ? match.Groups[1].Value : family,
                Level: match.Groups[2].Value, Detail: match.Groups[3].Value, pair.Key, pair.Value);
        }).ToArray();

        // Cleric rules also emit the selected options as full feature descriptions.
        var selected = choices.Select(c => $"{c.Name} · {c.Value}").ToHashSet();
        var seen = new HashSet<string>();
        var families = new Dictionary<string, FeaturePick[]>();
        foreach (var family in choices.GroupBy(c => c.Name))
        {
            families[family.Key] = family.GroupBy(c => c.Level).SelectMany(level =>
            {
                FeaturePart Part(string key, string detail, string value) =>
                    new(key, detail, value, CharacterFeatureInfo.Selection(Data, key, value));
                var parts = level.OrderBy(c => c.Detail.Length == 0 ? 0 : 1)
                    .Select(c => Part(c.Key, c.Detail, c.Value)).ToArray();
                return level.Key == "" ? parts.Select(p => new FeaturePick("", [p]))
                    : new[] { new FeaturePick(level.Key, parts) };
            }).ToArray();
        }

        IEnumerable<FeatureEntry> Grants(IEnumerable<ChoiceInfo> infos)
        {
            foreach (var info in infos)
                if (!selected.Contains(info.Title) && seen.Add(info.Title))
                    yield return new(info.Title, info, families.GetValueOrDefault(info.Title) ?? []);
        }

        var domain = Grants(subclass).ToArray();
        var traits = Grants(origin).ToList();
        // Some older sheets store origin information only in the identity fields.
        void AddOrigin(string field, string value, ChoiceInfo? custom = null)
        {
            if (string.IsNullOrWhiteSpace(value) || !seen.Add(value)) return;
            traits.Add(new(value, custom ?? CharacterDetailInfo.For(field, value, Data.Advanced,
                null, Data.Culture, PlayRules.Books(Data)), []));
        }
        AddOrigin(Data.Advanced ? "Heritage" : "Race", Data.Origin);
        if (Data.Advanced)
        {
            AddOrigin("Culture", Data.Culture);
            AddOrigin("Culture trait", Data.CultureTrait);
        }
        AddOrigin("Background", Data.Background, Data.CustomBackground?.Info);

        var basics = Grants(cleric.Concat(grants.Where(g => g.IsClassFeature).Select(g => g.Info))).ToList();
        foreach (var name in Data.AutomaticFeatures)
        {
            if (name is "Additional Metamagic" or "Additional Metamagics" && families.ContainsKey("Metamagic")) continue;
            if (name == "Spellcasting" && Data.ClassLevel == Data.CharacterLevel && seen.Contains("Cleric Spellcasting")) continue;
            if (!seen.Add(name) || (subclass.Length > 0 &&
                (SubclassProgression.IsPlaceholder(name) || name.Equals("Sorcerous Origin feature", StringComparison.OrdinalIgnoreCase))) ||
                (name.StartsWith("Channel Divinity (") && seen.Contains("Channel Divinity"))) continue;
            basics.Add(new(name, CharacterFeatureInfo.Automatic(Data, name, SheetRecord?.Play),
                families.GetValueOrDefault(name) ?? []));
        }
        foreach (var (name, picks) in families)
        {
            if (seen.Contains(name)) continue;
            var isOrigin = Regex.IsMatch(name, @"\b(heritage|culture|racial|race|background|ancestry)\b", RegexOptions.IgnoreCase);
            (isOrigin ? traits : basics).Add(new(name, null, picks));
        }

        Add("Class features", basics);
        Add("Subclass features", domain);
        Add(Data.Advanced ? "Heritage, culture and background" : "Race and background", traits);
        Add("Feats", Data.Feats.Distinct().Select(name =>
        {
            var feat = FeatCatalog.For(Data.Advanced, PlayRules.Books(Data)).FirstOrDefault(f => f.Name == name);
            return new FeatureEntry(name, feat is null ? CharacterFeatureInfo.Automatic(Data, name) : FeatCatalog.Describe(feat), []);
        }));
        Add("Expertise", Data.Expertise.Distinct().Select(skill => new FeatureEntry(skill,
            CharacterDetailInfo.Skill(skill, Data.Advanced) with
            {
                Title = $"{skill} expertise",
                Benefits = [Data.Advanced ? "Add an expertise die when this expertise applies." : "Double your proficiency bonus on applicable checks."]
            }, [])));
        Add("Skill specialties", Data.Specialties.Distinct().Select(name => new FeatureEntry(name,
            new ChoiceInfo(name, "This specialty narrows your expertise to a particular use of a skill. Apply its expertise die when the specialty fits the check.", []), [])));
        return sections.ToArray();
    }
}
