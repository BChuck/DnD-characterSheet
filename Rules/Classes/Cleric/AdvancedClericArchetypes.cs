namespace DndCharacterSheet;

internal static class AdvancedClericArchetypes
{
    internal const string Healer = "Healer", Oracle = "Oracle", SunPriest = "Sun Priest", Warpriest = "Warpriest";
    internal const string Source = "Level Up: Adventurer’s Guide · pp. 159–164";
    internal const string Flash = "Flash Fight", Stars = "Summon the Stars", Fate = "Unfickle Fate", Blessed = "Blessed Proficiency";
    internal const string Balance = "Balance in All Things", Fury = "Boon of Fury", Better = "Better Than Cure";
    internal static readonly string[] Illumination = ["Dancing Lights", "Light", "Produce Flame"];
    internal static readonly string[] BlessedWeapons = ["Improvised weapons", "Assassin’s gauntlet", "Boot dagger", "Ring blade", "Double weapon",
        "Sword pistol", "Spiked chain", "Mercurial maul", "Geared slingshot", "Pistol", "Shotgun", "Carbine", "Ratcheting crossbow", "Revolver", "Musket"];
    internal static readonly string[] HarnessTypes = ["Fire", "Radiant"];
    internal static readonly string[] ResistanceChoices = ["All three", .. PhbDomainRules.WeaponDamage];
    private const string Channel = SubclassFeatureRules.ChannelDivinity;

    private sealed record Archetype(string[] Pairs, SubclassFeatureRules.Feature[] Features);

    private static readonly Dictionary<string, Archetype> Archetypes = new()
    {
        [Healer] = new(["Cure Wounds|Healing Word", "Lesser Restoration|Prayer of Healing", "Beacon of Hope|Mass Healing Word", "Flame Strike|Greater Restoration", "Regenerate|Resurrection"],
        [
            new("Heal Up", 1, "You may add your Wisdom modifier to the HP restored by healing spells of 1st level or higher.", []),
            new("Small Mercy", 1, "Learn Spare the Dying without using one of your Cleric cantrip choices.", []),
            new(Better, 2, "When an ally within 30 feet is hit by an attack dealing nonmagical bludgeoning, piercing, or slashing damage, react to halve the damage. At Cleric level 8, you can negate all of it. Proficiency bonus uses per long rest.", [], "Reaction", Resource: Better),
            new("Healing Aura", 6, "Allies short resting within 30 feet of you regain the maximum HP possible from each Hit Die they spend.", []),
            new(Balance, 8, "When you hit with a spell attack, you and allies within 30 feet regain HP equal to your Wisdom modifier plus the spell’s level. Each creature can benefit once per short rest.", []),
            new("Divine Protection", 17, "When one or more allies within 30 feet would take damage from an attack, spell, or effect, spend your reaction and Channel Divinity to negate that damage.", [], "Reaction", Resource: Channel)
        ]),
        [Oracle] = new(["Comprehend Languages|Identify", "Augury|Detect Thoughts", "Clairvoyance|Nondetection", "Divination|Locate Creature", "Commune with Nature|Contact Other Plane"],
        [
            new(Fate, 1, "Touch a willing creature to give it a premonition. Within 1 hour, it may reroll one ability check, attack roll, or saving throw, ending the premonition. Once per long rest.", [], "Action", 600, Fate),
            new("All Seeing Oracle", 2, "Name a living creature on your plane. Briefly see exactly what it sees in a single moment instead of your surroundings. A blinded, unconscious, dead, or divination-protected target yields nothing.", [], "Action", Resource: Channel),
            new("Aural Oracle", 6, "Name a creature on the same plane. On a failed Wisdom save, see and hear through it for 1 minute. You are blind to your surroundings. Unconscious targets fail and only hear. Deafened or blinded targets block that sense. Dead or divination-protected targets are unaffected. A successful save grants 24-hour immunity.", [], "Action", 10, Channel),
            new("Potent Premonitions", 8, "Unfickle Fate lasts up to 8 hours. Each long rest, also roll a d20 and use it once on an attack roll, ability check, or saving throw by a creature you see within 30 feet.", []),
            new("All Powerful Oracle", 17, "Name a living creature on your plane. On a failed Wisdom save, see and hear through it for up to Wisdom modifier minutes and access its memories about one specific subject, person, object, or place. You are blind and deaf to your own surroundings. Respect sensory and divination restrictions. Successful saves grant 24-hour immunity.", [], "Action", 10, Channel)
        ]),
        [SunPriest] = new(["Burning Hands|Faerie Fire", "Continual Flame|Scorching Ray", "Darklight|Fireball", "Fire Shield|Wall of Fire", "Creation|Wall of Force"],
        [
            new("Favored Illumination", 1, "Choose Dancing Lights, Light, or Produce Flame. It is a bonus cantrip.", []),
            new(Flash, 1, "Touch a foe to grant advantage on attacks against it or touch an ally to impose disadvantage on attacks against it until your next turn starts. Wisdom modifier uses per long rest.", [], "Action", Resource: Flash),
            new("Radiant Burst", 2, "Dispel magical darkness within 30 feet. Choose either to blind enemies on a failed Constitution save for 1 minute (repeat saves at turn end), or deal 2d10 + Cleric level radiant damage, half on success.", [], "Action", Resource: Channel),
            new("Fierce Flash", 6, "Flash Fight can target creatures up to 30 feet away.", []),
            new("Harness the Flame", 8, "Choose fire or radiant as part of a long rest. Add Wisdom modifier damage of that type when you deal damage with a weapon or a Cleric cantrip.", []),
            new(Stars, 17, "Choose an object or creature within 60 feet. For 1 minute it sheds bright light to 60 feet and dim light for another 30 feet. Creatures starting a turn or first entering within 30 feet on their turn make a Constitution save against blindness with repeat saves at turn end. The first use per long rest also deals 12d6 radiant damage (half on success), reveals magical auras, and reveals invisible creatures that fail the save for 1 hour.", [], "Action", 10, Channel, false)
        ]),
        [Warpriest] = new(["Divine Favor|Inflict Wounds", "Blur|Spiritual Weapon", "Crushing Haymaker|Spirit Guardians", "Fire Shield|Stoneskin", "Antilife Shell|Warrior's Instincts"],
        [
            new("Boon of the Protector", 1, "When a creature within reach hits you or an ally with a melee weapon attack, you can react with a melee weapon attack against it.", [], "Reaction"),
            new("Fighting Fit", 1, "Gain proficiency with all armor and common weapons. Rare weapons require separate proficiency.", []),
            new(Blessed, 2, "Spend Channel Divinity to gain proficiency with improvised weapons or one rare weapon until the end of your next long rest.", [], Resource: Channel, Timing: PhbDomainRules.Trigger),
            new("Clerical Precision", 6, "After missing with a melee weapon or melee spell attack, gain advantage on your next melee weapon or melee spell attack.", []),
            new(Fury, 8, "Add your Wisdom modifier to weapon damage. You can also add 1d8 radiant damage to a weapon attack, up to your Wisdom modifier times per long rest.", [], Resource: Fury, Timing: PhbDomainRules.Trigger),
            new("Boon of Resistance", 17, "After a long rest choose resistance to all three physical damage types from nonmagical weapons or to a single one of those types.", [])
        ])
    };

    internal static bool Includes(string name) => Archetypes.ContainsKey(name);
    internal static (string Name, int Level) Of(CharacterReviewData sheet, PlayState? play) =>
        sheet.Advanced && (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)])
            .FirstOrDefault(entry => entry.Name == "Cleric" && Includes(entry.Archetype)) is { } cleric
                ? (cleric.Archetype, cleric.Level) : ("", 0);

    internal static ReviewSpell[] Spells(string name, int level) => Archetypes.TryGetValue(name, out var entry)
        ? entry.Pairs.Take((level + 1) / 2).SelectMany((pair, index) => pair.Split('|').Select(spell => new ReviewSpell(spell, index + 1))).ToArray() : [];

    internal static IEnumerable<SubclassFeatureRules.Grant> Features(CharacterReviewData sheet, string name, int level)
    {
        if (!Archetypes.TryGetValue(name, out var archetype)) yield break;
        yield return new(new($"{name} Archetype Spells", 1, "These spells count as Cleric spells and are always prepared.",
            archetype.Pairs.Select((pair, index) => $"Cleric {2 * index + 1} · {pair.Replace("|", ", ")}").ToArray()), level, Source, false);
        foreach (var feature in archetype.Features.Where(feature => feature.Level <= level))
        {
            var detail = feature.Name switch
            {
                Better => feature with { Benefits = [level >= 8 ? "Negate eligible damage" : "Halve eligible damage"] },
                Fate => feature with { Rounds = level >= 8 ? 4800 : 600 },
                Flash => feature with { Benefits = [level >= 6 ? "Range 30 feet" : "Range touch"] },
                Fury or "Heal Up" => feature with { Benefits = [$"Wisdom modifier: {CharacterStats.Signed(CharacterStats.Modifier(sheet, Ability.Wisdom))}"] },
                _ => feature
            };
            yield return new(detail, level, Source, false);
        }
    }

    internal static bool NeedsIllumination(CharacterReviewData sheet, string name) =>
        sheet.Advanced && name == SunPriest && !Illumination.Contains(CharacterStats.Feature(sheet, "Favored Illumination"));

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var (domain, level) = Of(sheet, play);
        if (level == 0) return sheet;
        var spells = Spells(domain, level).Select(spell => spell.Name).ToArray();
        var staleHealerSpells = domain == Healer ? new[] { "Rage of the Meek", "Tearful Sonnet" } : [];
        var cantrip = domain switch { Healer => "Spare the Dying", SunPriest => CharacterStats.Feature(sheet, "Favored Illumination"), _ => null };
        return sheet with
        {
            Armor = domain == Warpriest ? sheet.Armor.Concat(["Light armor", "Medium armor", "Heavy armor", "Shields"]).Distinct().ToArray() : sheet.Armor,
            Weapons = domain == Warpriest ? sheet.Weapons.Concat(["Simple weapons", "Martial weapons"]).Distinct().ToArray() : sheet.Weapons,
            Magic = sheet.Magic with
            {
                AlwaysPrepared = sheet.Magic.AlwaysPrepared.Except(staleHealerSpells).Concat(spells).Distinct().ToArray(),
                Prepared = sheet.Magic.Prepared.Where(spell => !spells.Contains(spell.Name)).ToArray(),
                Cantrips = cantrip is null ? sheet.Magic.Cantrips : sheet.Magic.Cantrips.Append(new(cantrip, 0)).DistinctBy(spell => spell.Name).ToArray()
            }
        };
    }
}
