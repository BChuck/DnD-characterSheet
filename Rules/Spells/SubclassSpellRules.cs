namespace DndCharacterSheet;

internal static class SubclassSpellRules
{
    private static readonly Dictionary<string, string[]> RangerSpells = new()
    {
        ["Fey Wanderer"] = ["Charm Person", "Misty Step", "Dispel Magic", "Dimension Door", "Mislead"],
        ["Swarmkeeper"] = ["Faerie Fire", "Web", "Gaseous Form", "Arcane Eye", "Insect Plague"],
        ["Gloom Stalker"] = ["Disguise Self", "Rope Trick", "Fear", "Greater Invisibility", "Seeming"],
        ["Horizon Walker"] = ["Protection from Evil and Good", "Misty Step", "Haste", "Banishment", "Teleportation Circle"],
        ["Monster Slayer"] = ["Protection from Evil and Good", "Zone of Truth", "Magic Circle", "Banishment", "Hold Monster"]
    };

    private static readonly Dictionary<string, string[]> CircleSpells = new()
    {
        ["Arctic"] = ["Hold Person|Spike Growth", "Sleet Storm|Slow", "Freedom of Movement|Ice Storm", "Commune with Nature|Cone of Cold"],
        ["Coast"] = ["Mirror Image|Misty Step", "Water Breathing|Water Walk", "Control Water|Freedom of Movement", "Conjure Elemental|Scrying"],
        ["Desert"] = ["Blur|Silence", "Create Food and Water|Protection from Energy", "Blight|Hallucinatory Terrain", "Insect Plague|Wall of Stone"],
        ["Forest"] = ["Barkskin|Spider Climb", "Call Lightning|Plant Growth", "Divination|Freedom of Movement", "Commune with Nature|Tree Stride"],
        ["Grassland"] = ["Invisibility|Pass without Trace", "Daylight|Haste", "Divination|Freedom of Movement", "Dream|Insect Plague"],
        ["Mountain"] = ["Spider Climb|Spike Growth", "Lightning Bolt|Meld into Stone", "Stone Shape|Stoneskin", "Passwall|Wall of Stone"],
        ["Swamp"] = ["Darkness|Acid Arrow", "Water Walk|Stinking Cloud", "Freedom of Movement|Locate Creature", "Insect Plague|Scrying"],
        ["Underdark"] = ["Spider Climb|Web", "Gaseous Form|Stinking Cloud", "Greater Invisibility|Stone Shape", "Cloudkill|Insect Plague"]
    };

    internal static string[] LandTerrains => CircleSpells.Keys.ToArray();

    internal static IEnumerable<string> Prepared(string archetype, int level, string? terrain)
    {
        if (archetype == "Circle of the Wildfire")
            return new[] { "Burning Hands|Cure Wounds", "Flaming Sphere|Scorching Ray", "Plant Growth|Revivify", "Aura of Life|Fire Shield", "Flame Strike|Mass Cure Wounds" }
                .Take(level < 2 ? 0 : (level + 1) / 2).SelectMany(tier => tier.Split('|'));
        if (archetype == "Circle of Spores")
            return new[] { "Blindness/Deafness|Gentle Repose", "Animate Dead|Gaseous Form", "Blight|Confusion", "Cloudkill|Contagion" }
                .Take(Math.Max(0, (level - 1) / 2)).SelectMany(tier => tier.Split('|'));
        if (archetype == "Circle of Stars")
            return level >= 2 ? ["Guiding Bolt"] : [];
        if (archetype == "Circle of the Land" && terrain is not null && CircleSpells.TryGetValue(terrain, out var spells))
            return spells.Take(Math.Max(0, (level - 1) / 2)).SelectMany(tier => tier.Split('|'));
        return [];
    }

    internal static IEnumerable<string> RangerGranted(string archetype, int level) =>
        RangerSpells.TryGetValue(archetype, out var spells) ? spells.Take((level + 1) / 4) : [];

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var always = sheet.Magic.AlwaysPrepared.AsEnumerable();
        var granted = sheet.Magic.GrantedSpells.AsEnumerable();
        var cantrips = sheet.Magic.Cantrips.AsEnumerable();
        var saves = sheet.Saves.AsEnumerable();
        var armor = sheet.Armor.AsEnumerable();
        var weapons = sheet.Weapons.AsEnumerable();
        var skills = sheet.Skills.AsEnumerable();
        var tools = sheet.Tools.AsEnumerable();
        foreach (var entry in play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
        {
            always = always.Concat(Prepared(entry.Archetype, entry.Level, CharacterStats.Feature(sheet, "Land terrain")));
            if (entry is { Name: "Ranger", Level: >= 3 })
                granted = granted.Concat(RangerGranted(entry.Archetype, entry.Level));
            var bonusCantrips = (entry.Archetype, entry.Level) switch
            {
                ("Circle of Spores", >= 2) => new[] { "Chill Touch" },
                ("Circle of Stars", >= 2) => ["Guidance"],
                ("Treespeaker", >= 2) => ["Thorn Whip"],
                ("Swarmkeeper", >= 3) => ["Mage Hand"],
                ("The Celestial", >= 1) => ["Light", "Sacred Flame"],
                ("Circle of the Land", >= 2) when CharacterStats.Feature(sheet, "Land bonus cantrip") is { } cantrip => [cantrip],
                ("School of Illusion", >= 2) => [CharacterStats.Feature(sheet, "Improved Minor Illusion bonus cantrip") ?? "Minor Illusion"],
                _ => []
            };
            cantrips = cantrips.Concat(bonusCantrips.Select(name => new ReviewSpell(name, 0)));
            if (entry is { Archetype: "Gloom Stalker" or "Samurai", Level: >= 7 })
            {
                var fallback = CharacterStats.Feature(sheet, "Iron Mind or Elegant Courtier save");
                saves = saves.Append(fallback ?? nameof(Ability.Wisdom));
            }
            if (entry is { Archetype: "College of Valor", Level: >= 3 })
            {
                armor = armor.Concat(["Medium armor", "Shields"]);
                weapons = weapons.Append("Martial weapons");
            }
            if (entry is { Archetype: "College of Swords", Level: >= 3 })
            {
                armor = armor.Append("Medium armor");
                weapons = weapons.Append("Scimitars");
            }
            if (entry is { Archetype: "The Hexblade", Level: >= 1 })
            {
                armor = armor.Concat(["Medium armor", "Shields"]);
                weapons = weapons.Append("Martial weapons");
            }
            if (entry is { Archetype: "Assassin", Level: >= 3 })
                tools = tools.Concat(["Disguise kit", "Poisoner’s kit"]);
            if (entry is { Archetype: "Way of Mercy", Level: >= 3 })
            {
                skills = skills.Concat(["Insight", "Medicine"]);
                tools = tools.Append("Herbalism kit");
            }
            if (entry is { Archetype: "Scout", Level: >= 3 })
                skills = skills.Concat(["Nature", "Survival"]);
        }
        var books = PlayRules.Books(sheet);
        foreach (var choice in sheet.Features.Where(entry => entry.Key.StartsWith("Mystic Arcanum ", StringComparison.Ordinal) ||
                entry.Key.StartsWith("Magical Secrets ", StringComparison.Ordinal) ||
                entry.Key.StartsWith("Fighting Style cantrip ", StringComparison.Ordinal)))
        {
            if (SpellDetails.LevelFor(choice.Value, sheet.Advanced, books) == 0)
                cantrips = cantrips.Append(new ReviewSpell(choice.Value, 0));
            else
                granted = granted.Append(choice.Value);
        }
        var expertise = (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
            .Any(entry => entry is { Archetype: "Scout", Level: >= 3 }) ? sheet.Expertise.Concat(["Nature", "Survival"]) : sheet.Expertise;
        return sheet with
        {
            Magic = sheet.Magic with { AlwaysPrepared = always.Distinct().ToArray(), GrantedSpells = granted.Distinct().ToArray(),
                Cantrips = cantrips.DistinctBy(spell => spell.Name).ToArray() },
            Armor = armor.Distinct().ToArray(), Weapons = weapons.Distinct().ToArray(), Tools = tools.Distinct().ToArray(),
            Saves = saves.Distinct().ToArray(), Skills = skills.Distinct().ToArray(), Expertise = expertise.Distinct().ToArray()
        };
    }
}
