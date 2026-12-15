using DndCharacterSheet;

var empty = new CharacterReviewData("Test", false, "", 1, 1, 0, 0, "", "Human", "Sage", "", "", "", [],
    [], [14,14,14,14,14,14], [], [], [], [], [], [], [], [], [], [], [],
    new(null, null, null, "", [], [], [], [], [], [], [], [], 0), new([], 0, null), []);
var state = new PlayState(10, 0, 0, [], false, false, 0, false, false, false, 0, false, false, [], [], [], []);
var books = new[] { "tashas", "xanathars", "sword-coast" };
var titles = new[] { "Tasha’s Cauldron of Everything", "Xanathar’s Guide to Everything (Deluxe)", "Sword Coast Adventurer’s Guide" };
var paths = new HashSet<(bool, string, string)>();
var missing = new SortedSet<string>();
var failures = new SortedSet<string>();
// Fixed dice isolate rule changes from randomness in the sheet dialog.
var blessedRoll = SheetRoll.Check(5, Conditions.Roll(true, false), effects: With("Bless"));
var testFaces = new Queue<int>([3, 17, 2]);
Verify(blessedRoll.Resolve(blessedRoll.Mode, false, _ => testFaces.Dequeue()).Total == 24, "Advantage and Bless");
Verify(SheetRoll.Check(-1, effects: With("Bane")).Resolve("Normal", false, sides => sides).Total == 15, "Bane penalty");
Verify(SheetRoll.Check(4, expertise: 6).Resolve("Normal", false, sides => sides).Total == 30, "Expertise die");
var testDamage = SheetRoll.Weapon(new("Test", 7, [new("1d8", "slashing", 4), new("2d6", "fire")], true));
Verify(testDamage.Resolve("Normal", true, sides => sides).Total == 44, "Critical doubles damage dice only");
PlayState With(params string[] names) => state with { Effects = names.Select(name => new ActiveEffect(name, 0, AffectsSelf: true)).ToArray() };
void Verify(bool ok, string label)
{
    if (!ok) failures.Add(label);
}
foreach (var lower in new[] { CoinDenomination.CP, CoinDenomination.SP, CoinDenomination.GP })
{
    var higher = lower + 1;
    var start = new CoinPurse().Adjust(lower, 10);
    var converted = start.Exchange(lower, higher);
    Verify(converted == new CoinPurse().Adjust(higher, 1) && converted.TotalGold == start.TotalGold &&
        converted.Exchange(higher, lower) == start, $"Exchange {lower} and {higher}");
    Verify(start.Adjust(lower, -1).Exchange(lower, higher) is null &&
        start.Exchange(higher, lower) is null, $"Insufficient {lower} or {higher}");
}
Verify(new CoinPurse(Gold: 1.25m).Exchange(CoinDenomination.GP, CoinDenomination.SP) ==
    new CoinPurse(Silver: 10, Gold: .25m), "Preserve legacy fractional gold");
Verify(new CoinPurse(Silver: long.MaxValue, Gold: 1).Exchange(CoinDenomination.GP, CoinDenomination.SP)
    is null, "Prevent exchange overflow");
var bulkWallet = new CoinPurse(Gold: 507);
Verify(bulkWallet.ExchangeMaximum(CoinDenomination.GP, CoinDenomination.PP) == 500 &&
    bulkWallet.Exchange(CoinDenomination.GP, CoinDenomination.PP, 500) == new CoinPurse(Gold: 7, Platinum: 50),
    "Bulk exchange retains leftover coins");
Verify(new CoinPurse(Platinum: 50).Exchange(CoinDenomination.PP, CoinDenomination.GP, 50) == new CoinPurse(Gold: 500),
    "Bulk exchange breaks platinum");
foreach (var invalid in new long[] { -10, 0, 501, 510, long.MaxValue })
    Verify(bulkWallet.Exchange(CoinDenomination.GP, CoinDenomination.PP, invalid) is null, $"Reject invalid exchange {invalid}");
var prone = new Conditions(With("Prone"));
Verify(prone.Attack(Ability.Dexterity, false, false).Contains("Disadvantage") &&
    prone.Attack(Ability.Dexterity, false, true) == "" && prone.Attack(Ability.Strength, true, true).Contains("Disadvantage"), "prone rulesets");
var held = new Conditions(With("Hold Person"));
Verify(held.NoActions && held.NoReaction && held.AutoFail(Ability.Strength) &&
    held.AutoFail(Ability.Dexterity) && !held.AutoFail(Ability.Constitution), "paralysis");
Verify(!new Conditions(state with { Effects = [new("Hold Person", 10, true)] }).NoActions, "other target");
Verify(PlayRules.StatusSpeed(30, With("Haste", "Grappled")) == 0, "immobilized with haste");
Verify(PlayRules.StatusSpeed(30, With("Fatigue 3")) == 15 && PlayRules.StatusSpeed(30, With("Fatigue 6")) == 5, "fatigue");
Verify(new Conditions(With("Poisoned", "Invisible")).Attack(Ability.Strength, true, false).Contains("Straight"), "cancellation");
Verify(new Conditions(With("Restrained")).Save(Ability.Dexterity) && !new Conditions(With("Restrained")).Save(Ability.Strength), "restrained");
Verify(new Conditions(With("Rattled")).NoExpertise && new Conditions(With("Rattled")).NoReaction, "rattled");
var strife = new Conditions(With("Strife 4"));
Verify(strife.Check(Ability.Intelligence) && strife.Save(Ability.Charisma) && !strife.Save(Ability.Strength) &&
    strife.OneAction && !strife.NoReaction, "strife");
var fighter = empty with { ClassName = "Fighter", ClassLevel = 6, CharacterLevel = 6 };
Verify(PlayRules.MaxHp(fighter, With("Exhaustion 4")) == PlayRules.MaxHp(fighter, state) / 2, "exhaustion");
Verify(RestRules.HitDice(fighter, With("Fatigue 5") with { Classes = [new("Fighter", 6, "")] }).Single().Maximum == 3, "hit dice");
var math = new List<string>();
var testCharacter = new SavedCharacter(1, Guid.Empty, DateTimeOffset.MinValue, fighter, "", "", With("Haste", "Shield of Faith"));
foreach (var coin in Enum.GetValues<CoinDenomination>())
{
    var purse = new CoinPurse(5, 10, 20.25m, 3);
    var owner = testCharacter with { Sheet = fighter with { Equipment = fighter.Equipment.WithWallet(purse) } };
    var party = new GroupInventoryState([], new CoinPurse(1, 2, 3, 4), "Round trip");
    var deposit = InventoryTransfer.MoveCoins(owner, party, coin, 3, true);
    Verify(deposit.Character.Sheet.Equipment.Wallet == purse.Adjust(coin, -3) &&
        deposit.Group.Coins == party.Coins.Adjust(coin, 3), $"Deposit {coin}");
    var back = InventoryTransfer.MoveCoins(deposit.Character, deposit.Group, coin, 3, false);
    Verify(back.Character == owner && back.Group == party, $"Return {coin}");
    foreach (var invalid in new long[] { -1, 0, 100 })
    {
        try
        {
            InventoryTransfer.MoveCoins(owner, party, coin, invalid, false);
            Verify(false, $"Reject invalid withdrawal {invalid} {coin}");
        }
        catch (InvalidOperationException) { }
    }
}
Verify(CharacterStats.DisplayedArmorClass(fighter, new("Plate", "Heavy", 18), "Plate", "Shield", testCharacter, math) == 24 &&
    math.Contains("Shield +2") && math.Contains("Haste +2"), "armor math");
Verify(CharacterStats.DisplayedArmorClass(fighter with { Advanced = true }, null, "", "Medium shield") == 12, "A5E untrained shield");
var checks = 0;
foreach (var advanced in new[] { false, true })
{
    var core = new RuleIndex(advanced, []);
    Verify(core.Search("Graceful Fall", "Cleric choice").Any() == advanced, "A5E Sign of Faith");
    Verify(core.Search("Transmuted Spell", "Metamagic").Length == 0, "Metamagic book restriction");
    Verify(core.Search("Haunted One", "Background").Length == 0, "Curse of Strahd disabled");
    Verify(core.Search("Tower", "Stronghold").Length == 0, "Strongholds disabled");
    Verify(core.Search("Twilight Sanctuary", "Subclass feature").Length == 0, "Disabled Tasha's");
    Verify(core.Search("Prone", "Condition").First().Info.Title == "Prone", "Condition lookup");
    Verify(core.Search("Fireball", "Spell").First().Info.Source!.Contains(advanced ? "Advanced" : "Handbook"), "Base spell source");
    var all = new RuleIndex(advanced, ReferenceScope.Sourcebooks.Select(b => b.Id).ToHashSet());
    Verify(all.Search("Tower", "Stronghold").Any(), "Strongholds enabled");
    Verify(all.Search("Haunted One", "Background").Any() == !advanced, "Haunted One ruleset");
    Verify(all.Search("Twilight Sanctuary", "Subclass feature").Any(x => x.Info.Title == "Twilight Sanctuary"), "Enabled Tasha's");
    Verify(all.Search("Warforged", advanced ? "Heritage" : "Race").Length > 0, "Eberron origin");
}
// Load each bundled file with the same generated metadata as the portable app.
var json = CatalogContext.Default;
Verify(CatalogJson.Read("CharacterNames.json", json.CharacterNames).Count > 0, "Name pools");
Verify(CatalogJson.Read("ClassFeatureDetails.json", json.ClassFeatures).Count > 0, "Class descriptions");
Verify(CatalogJson.Read("CreatureForms.json", json.CreatureForms).Length > 0, "Creature forms");
Verify(CatalogJson.Read("FeatDetails.json", json.Feats).Length > 0, "Feats");
Verify(CatalogJson.Read("SpellDetails.json", json.Spells).Length > 0, "Spells");
Verify(CatalogJson.Read("StoreItems.json", json.StoreItems).Length > 0, "Store items");
foreach (var file in new[] { "AdvancedLevelFeatures.json", "LegacyLevelFeatures.json" })
{
    var levels = CatalogJson.Read(file, json.LevelFeatures);
    Verify(levels.Count > 0 && levels.Values.All(rows => rows.Length == 20), file);
}
var catalog = CatalogJson.Read("SubclassProgression.json", json.Subclasses).ToDictionary(x => x.Archetype);
Verify(catalog.Count > 0, "Subclass descriptions");

foreach (var advanced in new[] { false, true })
for (int mask = 0; mask < 8; mask++)
{
    bool Enabled(int index) => (mask & (1 << index)) != 0;
    var enabled = books.Where((_, index) => Enabled(index)).ToHashSet();
    var sources = titles.Where((_, index) => Enabled(index)).ToArray();
    foreach (var option in CharacterOptions.AvailableClasses(advanced, enabled))
    {
        var name = option.DisplayName(advanced);
        var first = option.RequiredLevel(advanced);
        var choices = CharacterOptions.Archetypes(option, advanced, 20, enabled).ToArray();
        if (choices.Length == 0) failures.Add($"No paths for {name} ({advanced}, {mask})");
        foreach (var path in choices)
        {
            paths.Add((advanced, name, path));
            for (int level = 1; level <= 20; level++)
            {
                checks++;
                var picked = level >= first ? path : "";
                var sheet = empty with { Advanced = advanced, ClassName = name, ClassLevel = level,
                    CharacterLevel = level, Archetype = picked, Books = sources };
                var play = state with { Classes = [new(name, level, picked)] };
                var key = $"{(advanced ? "A5E" : "2014")} {name}/{path} {level}";
                if (CharacterOptions.Archetypes(option, advanced, level, enabled).Contains(path) != (level >= first))
                    failures.Add($"{key} unlock");
                var grants = SubclassFeatureRules.For(sheet, play).ToArray();
                if (level >= first && grants.Length == 0) failures.Add($"{key} no grants");
                foreach (var grant in grants)
                {
                    if (grant.Feature.Level > level) failures.Add($"{key} early grant {grant.Feature.Name}");
                    if (string.IsNullOrWhiteSpace(grant.Info.Description) || grant.Info.Description.Contains("See the subclass rules"))
                        failures.Add($"{path} missing text for {grant.Feature.Name}");
                }
                if (catalog.TryGetValue(picked, out var entry))
                    foreach (var feature in entry.Features.Where(f => f.Level <= level))
                        if (!grants.Any(g => g.Feature.Name == feature.Name && g.Feature.Level == feature.Level))
                            failures.Add($"{key} missing {feature.Name} from {feature.Level}");
                foreach (var feature in LevelFeatureCatalog.For(advanced, name, level))
                    if (!SubclassProgression.IsPlaceholder(feature) &&
                        CharacterFeatureInfo.Automatic(sheet, feature).Description.Contains("comes from your class progression"))
                        missing.Add(feature);
                if (SpellcastingRules.For(advanced, name, picked, level)?.MaxSpellLevel > 9 ||
                    PlayRules.AttackCount(play, advanced) is < 1 or > 4) failures.Add($"{key} spell or attack range");
            }
        }
    }
}
var splits = 0;
foreach (var advanced in new[] { false, true })
{
    var entries = paths.Where(p => p.Item1 == advanced)
        .Select(p => (Name: p.Item2, Archetype: p.Item3, First: CharacterOptions.Classes
            .Single(c => c.DisplayName(advanced) == p.Item2).RequiredLevel(advanced))).ToArray();
    foreach (var a in entries)
    foreach (var b in entries.Where(b => string.CompareOrdinal(a.Name, b.Name) < 0))
    for (int i = a.First; i + b.First <= 20; i++)
    for (int j = b.First; i + j <= 20; j++)
    {
        splits++;
        var pair = new CharacterProgression(advanced, new(a.Name, i, a.Archetype), new(b.Name, j, b.Archetype));
        var pact = a.Name == "Warlock" ? i : b.Name == "Warlock" ? j : 0;
        if (pair.CharacterLevel != i + j || pair.PactMagicLevel != pact ||
            pair.CasterLevel < 0 || pair.CasterLevel > i + j - pact)
            failures.Add($"Invalid progression for {a} {i} + {b} {j}");
    }
}
Console.WriteLine($"{paths.Count} paths, {checks} level/book checks, {splits} two-class splits, {failures.Count} failures.");
foreach (var error in failures) Console.Error.WriteLine(error);
Console.WriteLine($"Unresolved base feature labels ({missing.Count}): {string.Join(" | ", missing)}");
return failures.Count == 0 && missing.Count == 0 ? 0 : 1;
