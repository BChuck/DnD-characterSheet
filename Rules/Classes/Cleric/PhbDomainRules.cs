namespace DndCharacterSheet;

internal static class PhbDomainRules
{
    internal const string Source = "2014 Player’s Handbook · pp. 59–63";
    internal const string Knowledge = "Knowledge Domain";
    internal const string Life = "Life Domain";
    internal const string Light = "Light Domain";
    internal const string Nature = "Nature Domain";
    internal const string Tempest = "Tempest Domain";
    internal const string Trickery = "Trickery Domain";
    internal const string War = "War Domain";
    internal const string Trigger = "On trigger";
    internal const string WarPriest = "War Priest";
    internal const string Duplicity = "Invoke Duplicity";
    internal const string Cloak = "Cloak of Shadows";
    private const string Channel = SubclassFeatureRules.ChannelDivinity;

    internal static readonly string[] KnowledgeSkills = ["Arcana", "History", "Nature", "Religion"];
    internal static readonly string[] NatureSkills = ["Animal Handling", "Nature", "Survival"];
    internal static readonly string[] Elements = ["Acid", "Cold", "Fire", "Lightning", "Thunder"];
    internal static readonly string[] WeaponDamage = ["Bludgeoning", "Piercing", "Slashing"];

    private sealed record Domain(string[] SpellPairs, SubclassFeatureRules.Feature[] Features);

    private static readonly Dictionary<string, Domain> Domains = new()
    {
        [Knowledge] = new(["Command|Identify", "Augury|Suggestion", "Nondetection|Speak with Dead", "Arcane Eye|Confusion", "Legend Lore|Scrying"],
        [
            new("Blessings of Knowledge", 1, "Learn two languages and choose two skills from Arcana, History, Nature, and Religion. Gain proficiency in both and double your proficiency bonus on checks that use them.", []),
            new("Knowledge of the Ages", 2, "Choose one skill or tool. You gain proficiency with it for 10 minutes.", [], "Action", 100, Channel),
            new("Read Thoughts", 6, "Choose a visible creature within 60 feet. On a failed Wisdom save, read its surface thoughts while it stays within 60 feet. On success, you cannot try it on that creature again until a long rest. During the minute, use an action to end the effect and cast Suggestion on it without a slot or a saving throw.", [], "Action", 10, Channel, false),
            new("Potent Spellcasting", 8, "Add your Wisdom modifier to damage dealt by your Cleric cantrips.", []),
            new("Visions of the Past", 17, "Concentrate for at least 1 minute, up to your Wisdom score in minutes. For an object you hold, learn how its previous owner gained and lost it and a significant event involving them. For an area up to a 50-foot cube, learn one significant event per minute. Go back a number of days equal to your Wisdom score. Recharges on a short or long rest.", [], Resource: "Visions of the Past", Timing: Trigger)
        ]),
        [Life] = new(["Bless|Cure Wounds", "Lesser Restoration|Spiritual Weapon", "Beacon of Hope|Revivify", "Death Ward|Guardian of Faith", "Mass Cure Wounds|Raise Dead"],
        [
            HeavyArmor(),
            new("Disciple of Life", 1, "When a spell of 1st level or higher restores HP to a creature, add 2 + the spell's level to the healing it receives.", []),
            new("Preserve Life", 2, "Divide a pool of 5 × your Cleric level HP among creatures within 30 feet. It can raise each recipient only up to half its maximum HP and cannot heal undead or constructs.", [], "Action", Resource: Channel),
            new("Blessed Healer", 6, "When your spell of 1st level or higher restores HP to a creature other than you, you regain 2 + the spell's level HP.", []),
            Strike("radiant"),
            new("Supreme Healing", 17, "When a spell would roll dice to restore HP, use the maximum value of each die.", [])
        ]),
        [Light] = new(["Burning Hands|Faerie Fire", "Flaming Sphere|Scorching Ray", "Daylight|Fireball", "Guardian of Faith|Wall of Fire", "Flame Strike|Scrying"],
        [
            new("Bonus Cantrip", 1, "Learn Light if you do not already know it. It does not count toward your Cleric cantrips known.", []),
            new("Warding Flare", 1, "When a visible creature no farther than 30 feet attacks you, use your reaction before it hits or misses to impose disadvantage. Creatures immune to blindness are unaffected. Wisdom modifier uses per long rest, minimum one.", [], "Reaction", Resource: "Warding Flare"),
            new("Radiance of the Dawn", 2, "Dispel magical darkness within 30 feet. Hostile creatures in that radius without total cover make a Constitution save against 2d10 + Cleric level radiant damage, half on success.", [], "Action", Resource: Channel),
            new("Improved Flare", 6, "Warding Flare can also protect another creature against an attack by a visible attacker within 30 feet. It uses the same pool as Warding Flare.", []),
            new("Potent Spellcasting", 8, "Add your Wisdom modifier to damage dealt by your Cleric cantrips.", []),
            new("Corona of Light", 17, "Use an action to shed bright light to 60 feet and dim light for another 30 feet for 1 minute. Enemies in the bright light have disadvantage on saves against spells dealing fire or radiant damage. You can use an action to dismiss it.", [], "Action", 10)
        ]),
        [Nature] = new(["Animal Friendship|Speak with Animals", "Barkskin|Spike Growth", "Plant Growth|Wind Wall", "Dominate Beast|Grasping Vine", "Insect Plague|Tree Stride"],
        [
            HeavyArmor(),
            new("Acolyte of Nature", 1, "Learn one Druid cantrip as a Cleric cantrip and gain proficiency in Animal Handling, Nature, or Survival.", []),
            new("Charm Animals and Plants", 2, "Beast and plant creatures that see you within 30 feet make a Wisdom save. On failure they are charmed for 1 minute or until damaged, and are friendly to you and creatures you designate.", [], "Action", 10, Channel, false),
            new("Dampen Elements", 6, "When you or a creature within 30 feet takes acid, cold, fire, lightning, or thunder damage, use your reaction to grant resistance against that instance.", [], "Reaction"),
            Strike("cold, fire, or lightning"),
            new("Master of Nature", 17, "While creatures are charmed by Charm Animals and Plants, use a bonus action to tell them what to do on their next turns.", [], "Bonus action")
        ]),
        [Tempest] = new(["Fog Cloud|Thunderwave", "Gust of Wind|Shatter", "Call Lightning|Sleet Storm", "Control Water|Ice Storm", "Destructive Wave|Insect Plague"],
        [
            HeavyArmor(true),
            new("Wrath of the Storm", 1, "When a visible creature within 5 feet hits you, use a reaction to force a Dexterity save against 2d8 lightning or thunder damage (your choice), half on success. Wisdom modifier uses per long rest, minimum one.", [], "Reaction", Resource: "Wrath of the Storm"),
            new("Destructive Wrath", 2, "When you roll lightning or thunder damage, expend Channel Divinity to use maximum damage instead of rolling. No action required.", [], Trigger, Resource: Channel),
            new("Thunderbolt Strike", 6, "When you deal lightning damage to a creature that is Large or smaller, you may push it up to 10 feet away.", []),
            Strike("thunder"),
            new("Stormborn", 17, "You have a flying speed equal to your current walking speed outdoors and above ground.", [])
        ]),
        [Trickery] = new(["Charm Person|Disguise Self", "Mirror Image|Pass without Trace", "Blink|Dispel Magic", "Dimension Door|Polymorph", "Dominate Person|Modify Memory"],
        [
            new("Blessing of the Trickster", 1, "Touch another willing creature to grant advantage on Dexterity (Stealth) checks for 1 hour or until you bless someone else.", [], "Action", 600, Self: false),
            new(Duplicity, 2, "Create an illusory duplicate in a visible empty space within 30 feet. It lasts 1 minute with concentration. Cast from its space using your own senses. You have advantage against a creature that sees it when you and the duplicate are both within 5 feet of the creature.", [], "Action", 10, Channel),
            new(Cloak, 6, "Become invisible until the end of your next turn, or until you attack or cast a spell.", [], "Action", 2, Channel),
            Strike("poison"),
            new("Improved Duplicity", 17, "Invoke Duplicity can create up to four duplicates. Move any number of them with the same bonus action.", [])
        ]),
        [War] = new(["Divine Favor|Shield of Faith", "Magic Weapon|Spiritual Weapon", "Crusader's Mantle|Spirit Guardians", "Freedom of Movement|Stoneskin", "Flame Strike|Hold Monster"],
        [
            HeavyArmor(true),
            new(WarPriest, 1, "After taking the Attack action, make one weapon attack as a bonus action. Wisdom modifier uses per long rest, minimum one.", [], "Bonus action", Resource: WarPriest),
            new("Guided Strike", 2, "After seeing your attack roll and before the result is announced, expend Channel Divinity for +10 to the roll. No action required.", [], Trigger, Resource: Channel),
            new("War God's Blessing", 6, "Use a reaction and Channel Divinity to add +10 to an attack roll by a creature within 30 feet after seeing the roll but before the outcome.", [], "Reaction", Resource: Channel),
            Strike("the weapon’s damage type"),
            new("Avatar of Battle", 17, "Gain resistance to bludgeoning, piercing, and slashing damage from nonmagical weapons.", [])
        ])
    };

    private static SubclassFeatureRules.Feature HeavyArmor(bool martial = false) =>
        new(martial ? "Bonus Proficiencies" : "Bonus Proficiency", 1,
            martial ? "Gain heavy armor and martial weapon proficiency." : "Gain heavy armor proficiency.", []);

    private static SubclassFeatureRules.Feature Strike(string damage) => new("Divine Strike", 8,
        $"Once on each of your turns when you hit with a weapon attack, deal extra damage of {damage}. The dice increase from 1d8 to 2d8 at Cleric level 14.", []);

    internal static bool IsDomain(string name) => Domains.ContainsKey(name);

    internal static (string Name, int Level) DomainOf(CharacterReviewData sheet, PlayState? play) =>
        !sheet.Advanced && (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
            .FirstOrDefault(entry => entry.Name == "Cleric" && IsDomain(entry.Archetype)) is { } cleric
                ? (cleric.Archetype, cleric.Level) : ("", 0);

    internal static ReviewSpell[] Spells(string domain, int level) => Domains.TryGetValue(domain, out var entry)
        ? entry.SpellPairs.Take((level + 1) / 2).SelectMany((pair, index) =>
            pair.Split('|').Select(name => new ReviewSpell(name, index + 1))).ToArray() : [];

    internal static IEnumerable<SubclassFeatureRules.Grant> Features(string name, int level)
    {
        if (!Domains.TryGetValue(name, out var domain)) yield break;
        yield return new(new($"{name} Spells", 1, "These spells are always prepared, are Cleric spells for you, and do not count toward your preparation limit.",
            domain.SpellPairs.Select((pair, index) => $"Cleric {index * 2 + 1} · {pair.Replace("|", ", ")}").ToArray()), level, Source, false);
        foreach (var feature in domain.Features.Where(feature => feature.Level <= level))
            yield return new(feature, level, Source, false);
    }

    internal static string[] StrikeTypes(string domain) => domain switch
    {
        Life => ["Radiant"],
        Nature => ["Cold", "Fire", "Lightning"],
        Tempest => ["Thunder"],
        Trickery => ["Poison"],
        War => ["Weapon’s damage type"],
        _ => []
    };

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var (domain, level) = DomainOf(sheet, play);
        if (level == 0) return sheet;
        var hasOtherSource = play?.Classes.Any(entry => entry.Archetype != Life &&
            SpellcastingRules.AlwaysPrepared(entry.Archetype, entry.Level,
                SpellcastingRules.For(false, entry.Name, entry.Archetype, entry.Level)?.MaxSpellLevel ?? 0).Contains("Freedom of Movement")) == true;
        var oldLifeSpell = domain == Life && !hasOtherSource
            ? sheet.Magic.AlwaysPrepared.Where(name => name != "Freedom of Movement")
            : sheet.Magic.AlwaysPrepared;
        var spells = oldLifeSpell.Concat(Spells(domain, level).Select(spell => spell.Name)).Distinct().ToArray();
        return sheet with
        {
            Armor = domain is Life or Nature or Tempest or War ? sheet.Armor.Append("Heavy armor").Distinct().ToArray() : sheet.Armor,
            Weapons = domain is Tempest or War ? sheet.Weapons.Append("Martial weapons").Distinct().ToArray() : sheet.Weapons,
            Magic = sheet.Magic with
            {
                AlwaysPrepared = spells,
                Prepared = sheet.Magic.Prepared.Where(spell => !spells.Contains(spell.Name)).ToArray(),
                Cantrips = domain == Light ? sheet.Magic.Cantrips.Append(new("Light", 0)).DistinctBy(spell => spell.Name).ToArray() : sheet.Magic.Cantrips
            }
        };
    }
}
