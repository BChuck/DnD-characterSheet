namespace DndCharacterSheet;

public sealed record StoredItemSpell(string Name, int Level, int? SaveDc = null, int? AttackBonus = null, Ability? CastingAbility = null)
{
    internal string CastingStats => string.Join(" · ", new[]
    {
        SaveDc is { } dc ? $"Save DC {dc}" : "",
        AttackBonus is { } attack ? $"Spell attack {CharacterStats.Signed(attack)}" : "",
        CastingAbility?.ToString() ?? ""
    }.Where(value => value.Length > 0));
}

internal static class ItemSpellRules
{
    internal const string StoringRing = "Ring of Spell Storing";
    internal sealed record Grant(string Name, int Level, int Cost = 1, int MaxLevel = 0, int? Dc = null,
        string? Note = null, bool OriginalTiming = false, int? AttackBonus = null,
        ItemActivationTiming Timing = ItemActivationTiming.Action, string Pool = "", int PoolLimit = 0,
        bool ReadOnly = false, bool NoConcentration = false, bool Consume = false, bool NeedsUnlock = false);
    internal sealed record Source(string Item, Grant Spell, int Capacity, int Remaining, bool Available, bool Held,
        int StoredIndex = -1, string CastingStats = "", bool Consumed = false, string Key = "");

    private static Grant Daily(string name, int level) => new(name, level, Pool: $"dawn:{name}", PoolLimit: 1);
    private static Grant RandomResult(string name, int level) => new(name, level, Dc: 15,
        Note: "Possible Wand of Wonder result. Use the wand’s d100 action.", ReadOnly: true);

    private static readonly Dictionary<string, Grant[]> Catalog = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Wand of Fireballs"] = [new("Fireball", 3, MaxLevel: 9, Dc: 15)],
        ["Wand of Lightning Bolts"] = [new("Lightning Bolt", 3, MaxLevel: 9, Dc: 15)],
        ["Wand of Magic Missile"] = [new("Magic Missile", 1, MaxLevel: 7)],
        ["Wand of Magic Detection"] = [new("Detect Magic", 1)],
        ["Wand of Binding"] = [new("Hold Person", 2, 2), new("Hold Monster", 5, 5)],
        ["Wand of Polymorph"] = [new("Polymorph", 4, Dc: 15)],
        ["Wand of Web"] = [new("Web", 2, Dc: 15)],
        ["Wand of Fear"] = [new("Command", 1, Dc: 15, Note: "Flee or grovel only.")],
        ["Bubble Wand"] = [new("Dancing Lights", 0, 2)],
        ["Wand of the Scribe"] = [new("Illusory Script", 1)],
        ["Wand of Wonder"] = [RandomResult("Slow", 3), RandomResult("Faerie Fire", 1), RandomResult("Gust of Wind", 2),
            RandomResult("Detect Thoughts", 2), RandomResult("Stinking Cloud", 3), RandomResult("Lightning Bolt", 3),
            RandomResult("Enlarge/Reduce", 2), RandomResult("Darkness", 2), RandomResult("Fireball", 3), RandomResult("Invisibility", 2)],
        ["Aegis of the Eternal Moon"] = [new("Moonbeam", 2, Note: "Project a 10-foot by 5-foot line of moonlight from the shield.")],
        ["Amulet of the Planes"] = [new("Plane Shift", 7, 0, Note: "Resolve the amulet’s Intelligence check and possible random destination.")],
        ["Boots of Levitation"] = [new("Levitate", 2, Note: "Self only.")],
        ["Bowl of Commanding Water Elementals"] = [new("Conjure Elemental", 5, Note: "Water elemental only.")],
        ["Brazier of Commanding Fire Elementals"] = [new("Conjure Elemental", 5, Note: "Fire elemental only.")],
        ["Cape of the Mountebank"] = [new("Dimension Door", 4)],
        ["Censer of Controlling Air Elementals"] = [new("Conjure Elemental", 5, Note: "Air elemental only.")],
        ["Cloak of Arachnida"] = [new("Web", 2, Dc: 13, Note: "Double the normal area.")],
        ["Cloak of the Bat"] = [new("Polymorph", 4, Note: "In dim light or darkness, transform yourself into a bat and retain your mental ability scores.")],
        ["Crystal Ball"] = [new("Scrying", 5, Dc: 17)],
        ["Crystal Ball of Mind Reading"] = [new("Scrying", 5, Dc: 17), new("Detect Thoughts", 2, 0, Dc: 17, Note: "Target a creature within 30 feet of the sensor. Ends with Scrying.", NoConcentration: true)],
        ["Crystal Ball of Telepathy"] = [new("Scrying", 5, Dc: 17), new("Suggestion", 2, 0, Dc: 17,
            Note: "Target a creature within 30 feet of the active sensor. Ends with Scrying.", NoConcentration: true)],
        ["Crystal Ball of True Seeing"] = [new("Scrying", 5, Dc: 17)],
        ["Eye of Elsewhere"] = [new("Arcane Eye", 4, 0, Note: "The eye must be orbiting your head.")],
        ["Eyes of Charming"] = [new("Charm Person", 1, Dc: 13, Note: "You and the target must see each other.")],
        ["Faerie Love Letter"] = [new("Druidcraft", 0), new("Mending", 0)],
        ["Focusing Eye"] = [new("Detect Thoughts", 2, Note: "Target a creature you communicated with telepathically in the last 24 hours."),
            new("Clairvoyance", 3, Note: "Center the spell on that creature’s location.")],
        ["Hat of Disguise"] = [new("Disguise Self", 1, 0, Note: "The spell ends if the hat is removed.")],
        ["Helm of Comprehending Languages"] = [new("Comprehend Languages", 1, 0)],
        ["Helm of Telepathy"] = [new("Detect Thoughts", 2, 0, Dc: 13),
            new("Suggestion", 2, Dc: 13, Note: "Target the creature you are focusing on with Detect Thoughts.")],
        ["Defending Drum"] = [Daily("Alter Self", 2), Daily("Feather Fall", 1), Daily("Misty Step", 2)],
        ["Flute of the Wind"] = [Daily("Fly", 3), Daily("Sleet Storm", 3), Daily("Stone Shape", 4), Daily("Wind Wall", 3)],
        ["Harp of Harmony"] = [Daily("Calm Emotions", 2), Daily("Charm Person", 1), Daily("Charm Monster", 4)],
        ["Triangle of Terror"] = [Daily("Fear", 3), Daily("Phantasmal Killer", 4)],
        ["Lute of Legends"] = [Daily("Conjure Celestial", 7), Daily("Contact Other Plane", 5), Daily("Delayed Blast Fireball", 7),
            Daily("Greater Invisibility", 4), new("Wish", 9, Pool: "manual:Wish", PoolLimit: 1)],
        ["Luck Blade"] = [new("Wish", 9, Note: "Record the rolled charge capacity before use.")],
        ["Memory Leaf"] = [new("Legend Lore", 5, Note: "Ask the imprint one question about the ancient world.")],
        ["Message Stones"] = [new("Sending", 3, Note: "The other creature must be holding or touching the paired stone.")],
        ["Mindrazor"] = [new("Modify Memory", 9, Note: "Target a restrained or incapacitated creature within 5 feet.")],
        ["Mirror Shield"] = [new("Counterspell", 3, Note: "Cast at your proficiency bonus (minimum level 3) when you are the sole target.", Timing: ItemActivationTiming.Reaction)],
        ["Orb of Dragonkind"] = [new("Detect Magic", 1, 0), new("Daylight", 3), new("Death Ward", 4, 2),
            new("Cure Wounds", 5, 3), new("Scrying", 5, 3, Dc: 18)],
        ["Perfect Disguise"] = [new("Disguise Self", 1, Dc: 14, Note: "The glasses themselves remain visible.")],
        ["Ring of Jumping"] = [new("Jump", 1, 0, Note: "Self only.", Timing: ItemActivationTiming.BonusAction)],
        ["Ring of Shooting Stars"] = [new("Dancing Lights", 0, 0), new("Light", 0, 0), new("Faerie Fire", 1, Dc: 15)],
        ["Ring of Telekinesis"] = [new("Telekinesis", 5, 0, Note: "Targets unattended objects only.")],
        ["Robe of Stars"] = [new("Magic Missile", 5)],
        ["Rod of Alertness"] = [new("Detect Evil and Good", 1, 0), new("Detect Magic", 1, 0),
            new("Detect Poison and Disease", 1, 0), new("See Invisibility", 2, 0)],
        ["Trident of Fish Command"] = [new("Dominate Beast", 4, Dc: 15, Note: "Target a beast with an innate swimming speed.")],
        ["Warpblade"] = [new("Misty Step", 2), new("Dimension Door", 4, 2), new("Teleport", 7, 3)],
        ["Whispering Stones"] = [new("Sending", 3, 0, Note: "Make the item’s d20 roll and resolve any contact with an extradimensional entity.")],
        ["Friendly Joybuzzer"] = [new("Shocking Grasp", 0, Note: "Destroy the buzzer during a handshake. Make the item’s melee spell attack with advantage and use maximum damage dice.", Consume: true)],
        ["Glasses of Rodentius"] = [new("Charm Monster", 4, Dc: 13, Note: "Snap the glasses. Targets up to 10 rats and lasts 1 minute.", Consume: true)],
        ["Archaic Creed"] = [new("Find Familiar", 1, Note: "The creed is destroyed. The familiar is an imp or a quasit and its creator can watch through it.", OriginalTiming: true, Consume: true)],
        ["Elemental Gem"] = [new("Conjure Elemental", 5, Note: "The gem determines which elemental appears.", Consume: true)],
        ["Fizzy Rocks"] = [new("Thunderwave", 2, Dc: 14, Note: "You are also a target. The rocks deal 2d8 thunder damage.", Consume: true)],
        ["Potion of Clairvoyance"] = [new("Clairvoyance", 3, NoConcentration: true, Consume: true)],
        ["Potion of Gaseous Form"] = [new("Gaseous Form", 3, Note: "Self only. Dismiss with a bonus action.", NoConcentration: true, Consume: true)],
        ["Potion of Mind Reading"] = [new("Detect Thoughts", 2, Dc: 13, NoConcentration: true, Consume: true)],
        ["Air Charm"] = [new("Fly", 3, Consume: true), new("Feather Fall", 1, Consume: true), new("Whirlwind Kick", 0, Dc: 15, AttackBonus: 7, Consume: true)],
        ["Earth Charm"] = [new("Stone Shape", 4, Consume: true), new("Meld into Stone", 3, Consume: true)],
        ["Fire Charm"] = [new("Lesser Restoration", 2, Consume: true), new("Protection from Energy", 3, Note: "Fire only.", Consume: true),
            new("Scorching Ray", 3, AttackBonus: 7, Consume: true)],
        ["Water Charm"] = [new("Water Breathing", 3, Consume: true), new("Cure Wounds", 3, AttackBonus: 3, Consume: true), new("Sleet Storm", 3, Dc: 15, Consume: true)],
        ["Message Whistle"] = [new("Message", 0, Pool: "manual:Message", PoolLimit: 1, Note: "Recharge this use after one week."),
            new("Sending", 3, Note: "Maximum 10 words. Resolve the 10% failure chance. The whistle is destroyed.", Consume: true)],
        ["Candle of Invocation"] = [new("Gate", 9, Note: "The candle must be unused.", Consume: true)],
        ["Veil of Fate"] = [new("Augury", 2, 0), new("Arcane Eye", 4), new("Clairvoyance", 3), new("Commune", 5), new("Divination", 4)],
        ["Wind Fan"] = [new("Gust of Wind", 2, Dc: 13, Pool: "dawn:Wind Fan", PoolLimit: 6,
            Note: "Successive uses before dawn risk destroying the fan.")],
        ["Barbed Devil’s Bracelet"] = [new("Produce Flame", 0, Note: "Record the remaining spines as the charge pool." )],
        ["Potion of Animal Friendship"] = [new("Animal Friendship", 1, Dc: 13, Note: "The potion grants at-will casting for 1 hour after drinking.", ReadOnly: true)],
        ["The Song of Creation"] = [Known("Astral Projection", 9), Known("Demiplane", 8), Known("Gate", 9), Known("Maze", 8), Known("True Resurrection", 9)],
        ["Circlet of Blasting"] = [new("Scorching Ray", 2, AttackBonus: 5)],
        ["Helm of Teleportation"] = [new("Teleport", 7)],
        ["Medallion of Thoughts"] = [new("Detect Thoughts", 2, Dc: 13)],
        ["Ring of Animal Influence"] = [new("Animal Friendship", 1, Dc: 13), new("Speak with Animals", 1),
            new("Fear", 3, Dc: 13, Note: "Targets only beasts with Intelligence 3 or lower.")],
        ["Ring of Three Wishes"] = [new("Wish", 9)],
        ["Cubic Gate"] = [new("Gate", 9, Note: "Open a portal to the plane keyed to the chosen side."),
            new("Plane Shift", 7, 2, Dc: 17, Note: "Use the plane keyed to the chosen side.")],
        ["Plate Armor of Etherealness"] = [new("Etherealness", 7, Note: "Ends after 10 minutes, when the armor is removed, or when you dismiss it as an action.")],
        ["Staff of Charming"] = [new("Charm Person", 1), new("Command", 1), new("Comprehend Languages", 1)],
        ["Staff of Fire"] = [new("Burning Hands", 1), new("Fireball", 3, 3), new("Wall of Fire", 4, 4)],
        ["Staff of Frost"] = [new("Fog Cloud", 1), new("Ice Storm", 4, 4), new("Wall of Ice", 6, 4), new("Cone of Cold", 5, 5)],
        ["Staff of Healing"] = [new("Cure Wounds", 1, MaxLevel: 4), new("Lesser Restoration", 2, 2), new("Mass Cure Wounds", 5, 5)],
        ["Staff of Gravity Bending"] = [new("Feather Fall", 1), new("Jump", 1), new("Levitate", 2, 2),
            new("Telekinesis", 5, 5), new("Reverse Gravity", 7, 7, Dc: 15)],
        ["Staff of Swarming Insects"] = [new("Giant Insect", 4, 4), new("Insect Plague", 5, 5)],
        ["Staff of the Web-Tender"] = [new("Animal Friendship", 1, MaxLevel: 8, Note: "Targets spiders only.")],
        ["Staff of Power"] = [new("Magic Missile", 1), new("Ray of Enfeeblement", 2), new("Levitate", 2, 2),
            new("Hold Monster", 5, 5), new("Lightning Bolt", 5, 5), new("Wall of Force", 5, 5),
            new("Cone of Cold", 5, 5), new("Fireball", 5, 5), new("Globe of Invulnerability", 6, 6)],
        ["Staff of the Magi"] = [new("Flaming Sphere", 2, 2), new("Invisibility", 2, 2), new("Knock", 2, 2), new("Web", 2, 2),
            new("Dispel Magic", 3, 3), new("Ice Storm", 4, 4), new("Wall of Fire", 4, 4), new("Passwall", 5, 5),
            new("Telekinesis", 5, 5), new("Conjure Elemental", 5, 7), new("Fireball", 7, 7),
            new("Lightning Bolt", 7, 7), new("Plane Shift", 7, 7), new("Arcane Lock", 2, 0), new("Detect Magic", 1, 0),
            new("Enlarge/Reduce", 2, 0), new("Light", 0, 0), new("Mage Hand", 0, 0), new("Protection from Evil and Good", 1, 0)],
        ["Staff of the Woodlands"] = [new("Pass without Trace", 2, 0), new("Animal Friendship", 1), new("Speak with Animals", 1),
            new("Barkskin", 2, 2), new("Locate Animals or Plants", 2, 2), new("Speak with Plants", 3, 3),
            new("Awaken", 5, 5), new("Wall of Thorns", 6, 6)]
    };

    internal static string CatalogName(string item) => StoreCatalog.FindMagicItem(item)?.Name ?? item;
    internal static bool IsStoringRing(string item) => CatalogName(item).Equals(StoringRing, StringComparison.OrdinalIgnoreCase);
    internal static bool HasSpells(string item) => Catalog.ContainsKey(CatalogName(item)) ||
        CatalogName(item) is "Cantrip Wand" or "Necklace of Prayer Beads" or "Magic Mirror" or "Ring of Elemental Command" ||
        item.StartsWith("Spell Scroll: ", StringComparison.OrdinalIgnoreCase);

    internal static int DestructionThreshold(string item) => CatalogName(item) is
        "Staff of Fire" or "Staff of Frost" or "Staff of Healing" or "Staff of Swarming Insects" ? 1 : WandActions.DestructionThreshold(item);

    private const string IndependentPrefix = "equipment-spell:";
    internal static string IndependentItemPrefix(string item) => $"{IndependentPrefix}{item.Length}:{item}:";
    internal static bool IsIndependentKey(string key) => key.StartsWith(IndependentPrefix, StringComparison.Ordinal);
    internal static string ElementalUnlockKey(string item) => IndependentItemPrefix(item) + "manual:Elemental mastery";
    internal static bool RechargesAtDawn(string key)
    {
        if (!IsIndependentKey(key)) return false;
        var start = key.IndexOf(':', IndependentPrefix.Length);
        return start >= 0 && int.TryParse(key.AsSpan(IndependentPrefix.Length, start - IndependentPrefix.Length), out var length) &&
            length >= 0 && length < key.Length - start - 1 && key.AsSpan(start + length + 2).StartsWith("dawn:", StringComparison.Ordinal);
    }

    private static string Choice(string item)
    {
        var separator = item.LastIndexOf(" · ", StringComparison.Ordinal);
        return separator < 0 ? "" : item[(separator + 3)..];
    }

    private static readonly Lazy<string[]> ImbuedCantrips = new(() =>
        new[] { false, true }.SelectMany(advanced =>
        {
            HashSet<string> books = ["tashas", "xanathars", "sword-coast", "mordenkainens", "eberron"];
            return SpellDetails.NamesFor(advanced, books).Where(name => SpellDetails.LevelFor(name, advanced, books) == 0);
        }).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray());

    internal static string[] CantripOptions() => ImbuedCantrips.Value;

    private static IEnumerable<Grant> Grants(SavedCharacter character, string item)
    {
        var stock = CatalogName(item);
        if (Catalog.TryGetValue(stock, out var fixedSpells))
            return fixedSpells;
        var books = PlayRules.Books(character.Sheet);
        var advanced = character.Sheet.Advanced;
        if (stock == "Cantrip Wand" && SpellDetails.LevelFor(Choice(item), advanced, books) == 0)
            return [new(Choice(item), 0, 0, OriginalTiming: true, Note: "The cantrip must be on your class spell list.")];
        if (item.StartsWith("Spell Scroll: ", StringComparison.OrdinalIgnoreCase) &&
            SpellDetails.LevelFor(item["Spell Scroll: ".Length..], advanced, books) is { } level)
        {
            var name = item["Spell Scroll: ".Length..];
            int[] dcs = [13, 13, 13, 15, 15, 17, 17, 18, 18, 19];
            int[] attacks = [5, 5, 5, 7, 7, 9, 9, 10, 10, 11];
            return [new(name, level, Dc: dcs[level], AttackBonus: attacks[level], OriginalTiming: true, Consume: true,
                Note: "Confirm the spell is on your class list. Resolve any higher-level scroll check before recording the casting.")];
        }
        return stock switch
        {
            "Magic Mirror" => Choice(item).ToLowerInvariant() switch
            {
                "pocket" => [new("Augury", 2, Pool: "dawn:Mirror", PoolLimit: 2)],
                "handheld" => [Daily("Augury", 2), Daily("Divination", 4)],
                "wall" => [new("Commune", 5, Pool: "dawn:Mirror", PoolLimit: 2), new("Contact Other Plane", 5, Pool: "dawn:Mirror", PoolLimit: 2),
                    new("Divination", 4, Pool: "dawn:Mirror", PoolLimit: 2)],
                _ => []
            },
            "Necklace of Prayer Beads" => Beads(Choice(item), advanced),
            "Ring of Elemental Command" => ElementalSpells(Choice(item)),
            _ => []
        };
    }

    private static Grant Known(string name, int level) =>
        new(name, level, Note: "Granted as a known spell by the artifact. Resolve its slot and component rules at the table.", ReadOnly: true);

    private static IEnumerable<Grant> ElementalSpells(string plane)
    {
        yield return new("Dominate Monster", 8, 2, Dc: 17, Note: $"Targets an elemental native to the linked {plane} plane.");
        (string name, int level, int cost)[] additional = plane.ToLowerInvariant() switch
        {
            "air" => [("Chain Lightning", 6, 3), ("Gust of Wind", 2, 2), ("Wind Wall", 3, 1)],
            "earth" => [("Stone Shape", 4, 2), ("Stoneskin", 4, 3), ("Wall of Stone", 5, 3)],
            "fire" => [("Burning Hands", 1, 1), ("Fireball", 3, 2), ("Wall of Fire", 4, 3)],
            "water" => [("Create or Destroy Water", 1, 1), ("Ice Storm", 4, 2), ("Control Water", 4, 3), ("Wall of Ice", 6, 3)],
            _ => []
        };
        foreach (var (name, level, cost) in additional)
            yield return new(name, level, cost, Dc: 17, NeedsUnlock: true,
                Note: $"Unlock by helping defeat a matching {plane} elemental while attuned.");
    }

    private static IEnumerable<Grant> Beads(string selection, bool advanced)
    {
        var beadNames = selection.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var group in beadNames.GroupBy(name => name.ToLowerInvariant()))
        {
            (string Name, int Level)[] spells = group.Key switch
            {
                "blessing" => [("Bless", 1)],
                "curing" => [("Cure Wounds", 2), ("Lesser Restoration", 2)],
                "favor" => [("Greater Restoration", 5)],
                "invigorating" when advanced => [("Invigorated Strikes", 2)],
                "smiting" when !advanced => [("Branding Smite", 2)],
                "summons" => [("Planar Ally", 6)],
                "wind" => [("Wind Walk", 6)],
                _ => []
            };
            foreach (var (spell, level) in spells)
                yield return new(spell, level, Timing: ItemActivationTiming.BonusAction, Pool: "dawn:Bead:" + group.Key, PoolLimit: group.Count());
        }
    }

    internal static IEnumerable<Source> Sources(SavedCharacter character)
    {
        var gear = GearState.From(character);
        var equipped = EquipmentItems.EquippedNames(character).ToHashSet();
        foreach (var item in character.Sheet.Equipment.Items.Distinct())
        {
            var held = gear.Right == item || gear.Left == item;
            var available = equipped.Contains(item) && EquipmentItems.IsAttuned(character, item) &&
                TransformationRules.CanUseEquipment(character.Play);
            var definition = EquipmentItems.Find(character.Sheet, item);
            if (IsStoringRing(item))
            {
                var stored = StoredSpells(character, item);
                for (var index = 0; index < stored.Length; index++)
                {
                    var spell = stored[index];
                    yield return new(item, new(spell.Name, spell.Level, OriginalTiming: true), 1, 1,
                        available && gear.WornItems?.Values.Contains(item) == true &&
                        character.Sheet.Equipment.Items.Count(name => name == item) == 1, false, index, spell.CastingStats);
                }
            }
            foreach (var spell in Grants(character, item))
            {
                var level = CatalogName(item) == "Mirror Shield" ? Math.Max(3, CharacterStats.Proficiency(character.Sheet)) : spell.Level;
                var key = spell.Consume || spell.Cost == 0 ? "" :
                    spell.Pool.Length > 0 ? IndependentItemPrefix(item) + spell.Pool : EquipmentItems.ChargeKey(item);
                var capacity = spell.Consume ? character.Sheet.Equipment.Items.Count(name => name == item) :
                    spell.Pool.Length > 0 ? spell.PoolLimit : MagicItemCharges.CastingCapacity(character, item, definition);
                var remaining = Math.Clamp(capacity - (character.Play?.Uses.GetValueOrDefault(key) ?? 0), 0, capacity);
                var usable = available && (definition?.Slot is not null || held || character.WornArmor == item);
                if (spell.Consume && definition?.Slot is null)
                    usable = EquipmentItems.IsAttuned(character, item) && TransformationRules.CanUseEquipment(character.Play);
                if (CatalogName(item) == "Cantrip Wand" || item.StartsWith("Spell Scroll: ", StringComparison.OrdinalIgnoreCase))
                    usable &= IsOnClassList(character, spell.Name);
                if (spell.NeedsUnlock && character.Play?.Uses.GetValueOrDefault(ElementalUnlockKey(item)) != 1)
                    usable = false;
                yield return new(item, spell with { Level = level }, capacity, remaining, usable && !spell.ReadOnly, held,
                    Consumed: spell.Consume, Key: key);
            }
        }
    }

    private static bool IsOnClassList(SavedCharacter character, string spell)
    {
        var classes = character.Play?.Classes.Select(entry => entry.Name) ?? [character.Sheet.ClassName];
        var books = PlayRules.Books(character.Sheet);
        return classes.Any(name => SpellCatalog.For(name, character.Sheet.Advanced, books)
            .Any(candidate => candidate.Name.Equals(spell, StringComparison.OrdinalIgnoreCase)));
    }

    internal static StoredItemSpell[] StoredSpells(SavedCharacter character, string item) =>
        EquipmentItems.Find(character.Sheet, item)?.StoredSpells ?? LegacyStoredSpells(character.Sheet, item);

    private static StoredItemSpell[] LegacyStoredSpells(CharacterReviewData sheet, string item)
    {
        var separator = item.LastIndexOf(" · ", StringComparison.Ordinal);
        if (separator < 0) return [];
        var books = PlayRules.Books(sheet);
        var stored = new List<StoredItemSpell>();
        foreach (var name in item[(separator + 3)..].Split([',', ';'], StringSplitOptions.TrimEntries))
            if (SpellDetails.LevelFor(name, sheet.Advanced, books) is >= 1 and <= 5 and var level &&
                stored.Sum(spell => spell.Level) + level <= 5)
                stored.Add(new(name, level));
        return stored.ToArray();
    }

    internal static SavedCharacter UpdateStored(SavedCharacter character, string item, StoredItemSpell[] spells)
    {
        var equipment = character.Sheet.Equipment;
        var definition = EquipmentItems.Find(character.Sheet, item) ?? new(ItemKind.MagicItem, Slot: EquipmentSlot.RingOne, Attunement: true);
        var definitions = new Dictionary<string, ItemDefinition>(equipment.Definitions ?? [])
        {
            [item] = definition with { StoredSpells = spells }
        };
        return character with { Sheet = character.Sheet with { Equipment = equipment with { Definitions = definitions } } };
    }
}
