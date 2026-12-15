namespace DndCharacterSheet;

internal static class ArtificerSorcererRules
{
    private const string Tasha = "Tasha’s Cauldron of Everything";
    private const string Phb = "2014 Player’s Handbook";
    private const string Xanathar = "Xanathar’s Guide to Everything";
    private const string A5e = "Level Up: Adventurer’s Guide";
    private sealed record Progression(string Source, (int Level, string Name, string Text)[] Features);
    private static readonly Dictionary<string, Progression> Subclasses = new()
    {
        ["Alchemist"] = new(Tasha, [
            (3,"Tools of the Trade","Gain alchemist’s supplies proficiency or another artisan’s tool if already proficient."),
            (3,"Experimental Elixir","After a long rest, create random elixirs in empty flasks. Create one at level 3, two at 6, and three at 15. Spend a spell slot as an action for an extra elixir with a chosen effect."),
            (5,"Alchemical Savant","Add Intelligence (minimum +1) to one healing roll or one acid, fire, necrotic, or poison damage roll for a spell cast using alchemist’s supplies."),
            (9,"Restorative Reagents","Your elixirs also grant 2d6 + Intelligence temporary HP (minimum 1). Cast Lesser Restoration without a slot using your supplies, Intelligence modifier times per long rest (minimum one)."),
            (15,"Chemical Mastery","Resist acid and poison damage and become immune to poisoned. Cast Heal and Greater Restoration once each per long rest without slots or material components using alchemist’s supplies.")]),
        ["Armorer"] = new(Tasha, [
            (3,"Tools of the Trade","Gain heavy armor and smith’s tools proficiency. If you already know smith’s tools, choose another artisan’s tool."),
            (3,"Arcane Armor","Use an action with smith’s tools to turn worn armor into Arcane Armor. Ignore its Strength requirement, use it as a focus, and don or doff it as an action."),
            (3,"Armor Model","Choose Guardian or Infiltrator. You can change the model after a short or long rest using smith’s tools. The model grants a weapon that can use Intelligence for its attack and damage rolls."),
            (5,"Extra Attack","Attack twice when taking the Attack action."),
            (9,"Armor Modifications","Arcane Armor counts as separate chest, boots, helmet, and weapon items for infusions. Two extra active infusions must be on Arcane Armor."),
            (15,"Perfected Armor","Guardian can react to pull a Huge or smaller creature and potentially attack it, proficiency bonus times per long rest. Infiltrator’s Lightning Launcher marks a target, hinders its attacks against you, and boosts the next hit against it.")]),
        ["Artillerist"] = new(Tasha, [
            (3,"Tools of the Trade","Gain woodcarver’s tools proficiency or another artisan’s tool if already proficient."),
            (3,"Eldritch Cannon","Create a Small or Tiny cannon as an action with smith’s or woodcarver’s tools. Choose Flamethrower, Force Ballista, or Protector. It lasts one hour and activates with a bonus action within 60 feet. Create one free per long rest or spend a spell slot."),
            (5,"Arcane Firearm","Turn a wand, staff, or rod into a focus with woodcarver’s tools after a long rest. Add 1d8 to one damage roll of an Artificer spell cast through it."),
            (9,"Explosive Cannon","Cannon damage increases by 1d8. As an action, detonate a cannon within 60 feet for 3d8 force damage within 20 feet, Dexterity save for half."),
            (15,"Fortified Position","You and allies gain half cover within 10 feet of a cannon. You can maintain two cannons and activate both with the same bonus action.")]),
        ["Battle Smith"] = new(Tasha, [
            (3,"Tools of the Trade","Gain smith’s tools proficiency or another artisan’s tool if already proficient."),
            (3,"Battle Ready","Gain martial weapon proficiency and use Intelligence instead of Strength or Dexterity for attacks and damage with magic weapons."),
            (3,"Steel Defender","Create a defender that shares your initiative and acts immediately after you. It Dodges unless commanded with your bonus action. Mending restores 2d6 HP. Rebuild after a long rest or revive it with smith’s tools and a spell slot."),
            (5,"Extra Attack","Attack twice when taking the Attack action."),
            (9,"Arcane Jolt","When you hit with a magic weapon or the defender hits, deal 2d6 extra force damage or heal a creature or object within 30 feet of the target by 2d6. Once per turn and Intelligence modifier uses per long rest (minimum one)."),
            (15,"Improved Defender","Arcane Jolt becomes 4d6. Your defender gains +2 AC and its Deflect Attack deals 1d4 + Intelligence force damage to the attacker.")]),
        ["Draconic Bloodline"] = new(Phb, [
            (1,"Dragon Ancestor","Choose a dragon ancestry and its damage type. You know Draconic and double your proficiency bonus on applicable Charisma checks with dragons."),
            (1,"Draconic Resilience","+1 max HP per Sorcerer level. Unarmored AC is 13 + Dexterity modifier."),
            (6,"Elemental Affinity","Add Charisma to one damage roll of a spell dealing your ancestry’s damage type. You may spend one sorcery point for resistance to that type for an hour."),
            (14,"Dragon Wings","Manifest or dismiss wings as a bonus action for a flying speed equal to your walking speed. Armor must accommodate the wings."),
            (18,"Draconic Presence","Spend five sorcery points as an action for a 60-foot aura of awe or fear. It requires concentration for up to one minute.")]),
        ["Wild Magic"] = new(Phb, [
            (1,"Wild Magic Surge","The DM can call for a d20 after a leveled Sorcerer spell. On 1, roll on the Wild Magic Surge table."),
            (1,"Tides of Chaos","Gain advantage on one attack, check, or save. Recharge on a long rest or when the DM has you trigger a surge following a leveled Sorcerer spell."),
            (6,"Bend Luck","Use a reaction and two sorcery points to add or subtract 1d4 from another creature’s attack, check, or save before the outcome is announced."),
            (14,"Controlled Chaos","Roll twice on the Wild Magic Surge table and choose either result."),
            (18,"Spell Bombardment","Once per turn, if a spell damage die rolls its maximum, roll one such die again and add it.")]),
        ["Divine Soul"] = new(Xanathar, [
            (1,"Divine Magic","Your spell learning options include the Cleric list. Your chosen affinity grants an extra spell outside your known-spell limit."),
            (1,"Favored by the Gods","When you miss or fail a saving throw, add 2d4 to the result. Recharge on a short or long rest."),
            (6,"Empowered Healing","Spend one sorcery point to reroll any number of dice for healing rolled by you or an ally within 5 feet. Once per turn."),
            (14,"Otherworldly Wings","Manifest or dismiss spectral wings as a bonus action. The wings grant a flying speed of 30 feet."),
            (18,"Unearthly Recovery","When below half HP, use a bonus action to regain half your maximum HP. Once per long rest.")]),
        ["Shadow Magic"] = new(Xanathar, [
            (1,"Eyes of the Dark","Gain 120-foot darkvision. At Sorcerer level 3, learn Darkness without using a spell choice. Cast it with a slot or two sorcery points. You can see through the darkness only when using points."),
            (1,"Strength of the Grave","When reduced to 0 HP, make a Charisma save (DC 5 + damage) to remain at 1 HP, except against a critical hit or radiant damage. Recharge on a long rest after success."),
            (6,"Hound of Ill Omen","Spend three sorcery points as a bonus action to summon a hound targeting a creature you see within 120 feet. It hinders saving throws against your spells when within 5 feet of its target."),
            (14,"Shadow Walk","As a bonus action, teleport up to 120 feet between visible spaces in dim light or darkness."),
            (18,"Umbral Form","Spend six sorcery points as a bonus action to resist all damage except force and radiant and move through creatures or objects for one minute.")]),
        ["Storm Sorcery"] = new(Xanathar, [
            (1,"Wind Speaker","Learn Primordial."),
            (1,"Tempestuous Magic","Immediately before or after a leveled spell, use a bonus action to fly up to 10 feet without provoking opportunity attacks."),
            (6,"Heart of the Storm","Resist lightning and thunder. When starting a leveled spell that deals either type, chosen creatures within 10 feet take that type of damage equal to half your Sorcerer level."),
            (6,"Storm Guide","Use an action to stop rainfall in a 20-foot-radius sphere centered on you. End it as a bonus action. In windy conditions, use a bonus action to choose the wind direction within 100 feet until the end of your next turn. Wind speed stays the same."),
            (14,"Storm’s Fury","When hit by a melee attack, react to deal lightning damage equal to your Sorcerer level. The attacker makes a Strength save or is pushed up to 20 feet."),
            (18,"Wind Soul","Gain immunity to lightning and thunder and 60-foot flight. Once per short or long rest, reduce your fly speed to 30 feet for an hour to grant up to 3 + Charisma modifier creatures 30-foot flight.")]),
        ["Aberrant Mind"] = new(Tasha, [
            (1,"Psionic Spells","Gain extra spells at Sorcerer levels 1, 3, 5, 7, and 9. On gaining a Sorcerer level you can replace one with an eligible same-level divination or enchantment spell from the Sorcerer, Warlock, or Wizard list."),
            (1,"Telepathic Speech","As a bonus action link to a visible creature within 30 feet for Sorcerer level minutes. Use a shared language within Charisma modifier miles (minimum one)."),
            (6,"Psionic Sorcery","Cast a leveled Psionic Spell with points equal to its level instead of a slot. When casting this way, omit verbal, somatic, and unconsumed material components."),
            (6,"Psychic Defenses","Resist psychic damage and gain advantage on saves against charmed and frightened."),
            (14,"Revelation in Flesh","As a bonus action, spend points to gain one adaptation per point for 10 minutes, such as flight, swimming, seeing invisible creatures, or passing through small spaces."),
            (18,"Warping Implosion","As an action teleport up to 120 feet. Creatures within 30 feet of your starting point make Strength saves against 3d10 force damage and being pulled inward. Once per long rest or spend five sorcery points.")]),
        ["Clockwork Soul"] = new(Tasha, [
            (1,"Clockwork Magic","Gain additional spells at Sorcerer levels 1, 3, 5, 7, and 9. On gaining a Sorcerer level you can replace one with an eligible same-level abjuration or transmutation spell from the Sorcerer, Warlock, or Wizard list."),
            (1,"Restore Balance","React to cancel advantage or disadvantage on one roll by a creature you see within 60 feet. Proficiency bonus uses per long rest."),
            (6,"Bastion of Law","Spend one to five sorcery points as an action to create that many d8 ward dice. The target spends dice to reduce damage taken."),
            (14,"Trance of Order","As a bonus action enter a one-minute trance. Attacks against you cannot have advantage and your d20 rolls of 9 or less count as 10. Once per long rest or spend five sorcery points."),
            (18,"Clockwork Cavalcade","Summon spirits in a 30-foot cube. Distribute 100 healing HP, repair objects, and end spells of 6th level or lower of your choice. Once per long rest or spend seven points.")]),
        ["Draconist"] = new(A5e, [
            (1,"Draconic Resilience","+1 max HP per Sorcerer level. Unarmored AC is 13 + Dexterity modifier."),
            (1,"Voice of the Dragon","Learn Draconic. Gain advantage on Charisma checks to communicate with dragons in Draconic."),
            (6,"Lord Among Beasts and Mortals","Communing with land outside settlements protects your camp against beasts and aids detection and intimidation. It can become a permanent lair after a year."),
            (14,"Soaring Wings","Manifest or dismiss wings as a bonus action to fly at your Speed. Armor must accommodate the wings."),
            (18,"Draconic Presence","Spend five sorcery points as an action for a 60-foot aura of awe or fear for one minute. Hostiles save against it at turn start and can try again at turn end.")]),
        ["Enigma"] = new(A5e, [
            (1,"Deeper Understanding","Gain an expertise die to identify spellcasting or lingering magic."),
            (1,"Reach Beyond","Use a bonus action to attempt a temporary archetype-spell swap with a Charisma save (DC 10 + spell level). Failure discharges the spell under Narrator control and removes it until a long rest."),
            (6,"Retributive Surge","After a visible creature damages you, react with a spell targeting it or centered on it. Spend a slot and points equal to spell level. Maximum spell level is 2, increasing to 3 at 14 and 4 at 18."),
            (14,"Tenuous Serenity","Spend one point to add or reroll an expertise die on a Charisma save. Once per long rest, reclaim a spell removed by a class feature after a short rest."),
            (18,"Erupting Nova","Cast two one-action, non-concentration spells totaling below level 6 together on a Charisma save (DC 12 + their total levels). Failure removes both from your spell list until a long rest.")]),
        ["Traveler"] = new(A5e, [
            (1,"Beyond the Boundary","Learn Primordial. You can use Charisma to navigate, survive, or recall information about other planes."),
            (1,"Flutter","After casting a leveled spell, teleport to a visible free space within 5 feet plus 5 feet per spell level."),
            (6,"Gift of Impermanence","Once per round, spend one sorcery point to reroll one d20 on a failed save against a qualifying movement or action restriction."),
            (14,"All Terrains","Choose a boon at a long rest: ignore difficult terrain or extreme conditions, gain swimming, climb without checks, or spend one point for one hour of flight."),
            (18,"Touch the Void","Once per long rest, meditate for an hour to cast one spell. Astral Projection needs no materials and only affects you. In Dream, you are the messenger and detach from your body. After Etherealness ends, return to your starting space.")])
    };

    private static readonly Dictionary<string,string[]> BonusSpells = new()
    {
        ["Aberrant Mind"] = ["Arms of Hadar|Dissonant Whispers", "Calm Emotions|Detect Thoughts", "Hunger of Hadar|Sending", "Evard's Black Tentacles|Summon Aberration", "Rary's Telepathic Bond|Telekinesis"],
        ["Clockwork Soul"] = ["Alarm|Protection from Evil and Good", "Aid|Lesser Restoration", "Dispel Magic|Protection from Energy", "Freedom of Movement|Summon Construct", "Greater Restoration|Wall of Force"]
    };

    private static readonly (int Level, string Name, string Text)[] ArtificerBase =
    [
        (1,"Magical Tinkering","Use thieves’ or artisan’s tools to add a small magical property to a Tiny nonmagical object. Maintain a number equal to your Intelligence modifier, minimum one."),
        (1,"Artificer Spellcasting","Use Intelligence and a qualifying tool or infused item as a focus. Prepare half your Artificer level rounded down plus Intelligence modifier, minimum one. Prepared rituals can be cast without a slot."),
        (2,"Infuse Item","After a long rest apply infusions you know to eligible nonmagical items. An item can carry one infusion. Each infusion normally applies to one item, and the active limit is separate from infusions known."),
        (3,"The Right Tool for the Job","With thieves’ or artisan’s tools, spend one hour creating a set of artisan’s tools in an unoccupied space within 5 feet."),
        (6,"Tool Expertise","Double your proficiency bonus on checks using a tool you are proficient with."),
        (7,"Flash of Genius","React to add Intelligence modifier to an ability check or save by you or a creature you can see within 30 feet. Intelligence modifier uses per long rest, minimum one."),
        (10,"Magic Item Adept","Attune to four items at once. Craft common or uncommon magic items in a quarter of the usual time for half the usual gold."),
        (11,"Spell-Storing Item","After a long rest, store a 1st- or 2nd-level Artificer spell with a one-action casting time in an eligible weapon or focus. A holder can produce it up to twice your Intelligence modifier times, minimum twice."),
        (14,"Magic Item Savant","Attune to five items at once and ignore class, race, spell, and level requirements when attuning to or using a magic item."),
        (18,"Magic Item Master","Attune to six items at once."),
        (20,"Soul of Artifice","Add +1 to saves per item you are attuned to. React to end one of your infusions and drop to 1 HP instead of 0 when you are not killed outright.")
    ];

    internal static int InfusionBonus(CharacterReviewData sheet, PlayState? play, string item, bool armor)
    {
        if (Artificer(sheet, play) is not { } artificer || play?.ActiveInfusions is not { } infusions ||
            !sheet.Equipment.Items.Contains(item, StringComparer.OrdinalIgnoreCase))
            return 0;
        var enhanced = armor ? "Enhanced Defense" : "Enhanced Weapon";
        if (infusions.TryGetValue(enhanced, out var enhancedItem) && enhancedItem == item)
            return artificer.Level >= 10 ? 2 : 1;
        if (!armor && infusions.Any(entry => entry.Value == item &&
            entry.Key is "Radiant Weapon" or "Repeating Shot" or "Returning Weapon"))
            return 1;
        return 0;
    }

    internal static int ActiveInfusionLimit(int level, string archetype) =>
        level < 2 ? 0 : 2 + (level - 2) / 4 + (archetype == "Armorer" && level >= 9 ? 2 : 0);

    internal static IEnumerable<SubclassFeatureRules.Grant> Features(bool advanced, PlayedClass entry)
    {
        if (entry.Name == "Artificer")
            foreach (var (level, name, text) in ArtificerBase.Where(row => row.Level <= entry.Level))
                yield return new(new(name, level, text, name == "Infuse Item" ?
                    [$"{CasterProgressChoices.InfusionsKnown(entry.Level)} known", $"Up to {ActiveInfusionLimit(entry.Level, entry.Archetype)} active"] : []), entry.Level, Tasha, false) { IsClassFeature = true };
        if (entry.Name == "Sorcerer" && entry.Level >= 2)
        {
            yield return new(new("Font of Magic", 2, ClassMechanicsInfo.Gain(advanced, "Sorcerer", "Font of Magic")!.Description,
                [$"{entry.Level} sorcery points"]), entry.Level, advanced ? A5e : Phb, false) { IsClassFeature = true };
            if (entry.Level >= 3)
                yield return new(new("Metamagic", 3, "Spend sorcery points to modify a spell with one of your selected options. Check the option’s prerequisites and cost when casting.", []), entry.Level, advanced ? A5e : Phb, false) { IsClassFeature = true };
        }
        if (entry.Name is not ("Artificer" or "Sorcerer") || !Subclasses.TryGetValue(entry.Archetype, out var progression)) yield break;
        var source = entry.Archetype == "Storm Sorcery" ? "Sword Coast Adventurer’s Guide / Xanathar’s Guide to Everything" : progression.Source;
        foreach (var (level, name, text) in progression.Features.Where(feature => feature.Level <= entry.Level))
            yield return new(new(name, level, text, []), entry.Level, source, false);
    }

    internal static ReviewSpell[] GrantedSpells(string archetype, int level, bool advanced)
    {
        var spells = BonusSpells.TryGetValue(archetype, out var tiers)
            ? tiers.Take((level + 1) / 2).SelectMany((tier, index) => tier.Split('|').Select(name => new ReviewSpell(advanced ? name switch
                {
                    "Evard's Black Tentacles" => "Black Tentacles", "Rary's Telepathic Bond" => "Telepathic Bond", _ => name
                } : name, index + 1))) : Enumerable.Empty<ReviewSpell>();
        return archetype == "Shadow Magic" && level >= 3 ? [new("Darkness", 2)] : spells.ToArray();
    }

    internal static PlayedClass? Artificer(CharacterReviewData sheet, PlayState? play) =>
        (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)]).FirstOrDefault(entry => entry.Name == "Artificer");

    internal static PlayedClass? Sorcerer(CharacterReviewData sheet, PlayState? play) =>
        (play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)]).FirstOrDefault(entry => entry.Name == "Sorcerer");

    internal static ReviewSpell[] CombatGrants(CharacterReviewData sheet, PlayState? play) =>
        Sorcerer(sheet, play) is { } entry
            ? GrantedSpells(entry.Archetype, entry.Level, sheet.Advanced)
                .Concat(CasterProgressChoices.SelectedArchetypeSpells(sheet))
                .Concat(entry.Archetype == "Divine Soul" && DivineAffinitySpell(CharacterStats.Feature(sheet, "Divine Magic affinity")) is { } affinity
                    ? new[] { new ReviewSpell(affinity, 1) } : [])
                .DistinctBy(spell => spell.Name).ToArray() : [];

    internal static string? DivineAffinitySpell(string? affinity) => affinity switch
    {
        "Good" => "Cure Wounds", "Evil" => "Inflict Wounds", "Law" => "Bless", "Chaos" => "Bane",
        "Neutrality" => "Protection from Evil and Good", _ => null
    };

    internal static CharacterReviewData ApplyGrants(CharacterReviewData sheet, PlayState? play)
    {
        var classes = play?.Classes ?? [new(sheet.ClassName, sheet.ClassLevel, sheet.Archetype)];
        if (!classes.Any(entry => entry.Name is "Artificer" or "Sorcerer")) return sheet;
        var always = sheet.Magic.AlwaysPrepared.AsEnumerable();
        var granted = sheet.Magic.GrantedSpells.AsEnumerable();
        var cantrips = sheet.Magic.Cantrips.AsEnumerable();
        var armor = sheet.Armor.AsEnumerable();
        var tools = sheet.Tools.AsEnumerable();
        var weapons = sheet.Weapons.AsEnumerable();
        var languages = sheet.Languages.AsEnumerable();
        foreach (var entry in classes)
        {
            if (entry.Name == "Artificer" && entry.Level >= 3)
            {
                always = always.Concat(SpellcastingRules.AlwaysPrepared(entry.Archetype, entry.Level,
                    SpellcastingRules.For(sheet.Advanced, entry.Name, entry.Archetype, entry.Level)?.MaxSpellLevel ?? 0));
                if (entry.Archetype == "Armorer") armor = armor.Append("Heavy armor");
                if (entry.Archetype == "Battle Smith") weapons = weapons.Append("Martial weapons");
                tools = tools.Concat(entry.Archetype switch
                {
                    "Alchemist" => ["Alchemist’s supplies"], "Armorer" or "Battle Smith" => ["Smith’s tools"],
                    "Artillerist" => ["Woodcarver’s tools"], _ => Array.Empty<string>()
                });
            }
            if (entry.Name == "Sorcerer")
            {
                granted = granted.Concat(CombatGrants(sheet, play).Select(spell => spell.Name));
                if (entry.Archetype == "Aberrant Mind") cantrips = cantrips.Append(new("Mind Sliver", 0));
                if (entry.Archetype is "Draconic Bloodline" or "Draconist") languages = languages.Append("Draconic");
                if (entry.Archetype is "Traveler" or "Storm Sorcery") languages = languages.Append("Primordial");
            }
        }
        var alwaysNames = always.Distinct().ToArray();
        return sheet with
        {
            Armor = armor.Distinct().ToArray(), Weapons = weapons.Distinct().ToArray(), Tools = tools.Distinct().ToArray(), Languages = languages.Distinct().ToArray(),
            Magic = sheet.Magic with { AlwaysPrepared = alwaysNames, GrantedSpells = granted.Distinct().ToArray(),
                Known = sheet.Magic.Known.Where(spell => !granted.Contains(spell.Name)).ToArray(),
                Cantrips = cantrips.DistinctBy(spell => spell.Name).ToArray(), Prepared = sheet.Magic.Prepared.Where(spell => !alwaysNames.Contains(spell.Name)).ToArray() }
        };
    }
}
